"""Reconcile additional campaign metrics directly from retained CMCAP rows."""
import collections, json, pathlib, struct, sys

base = pathlib.Path(__file__).resolve().parents[1] / 'artifacts/fresh-validation-20261219'
audit = pathlib.Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else base / 'campaign-audit'
history = json.loads((audit / 'history-rows.json').read_text())
summary = []
category_discrepancies = []
for historical in history:
    game = historical['result']
    evidence = base / 'first-evidence' if historical['tournamentName'].endswith('01') else base / 'campaign-audit' / historical['tournamentId']
    folder = evidence / game['name']
    manifest = json.loads((folder / 'manifest.json').read_text())
    rows = {}
    for path in sorted(folder.glob('native-*.log')):
        for line in path.read_text().splitlines():
            if 'CMCAP ' not in line: continue
            row = dict(p.split('=', 1) for p in line.split('CMCAP ', 1)[1].split() if '=' in p)
            if row['run'] == manifest['runId'] and row['map'] == str(game['mapIndex']):
                seq = int(row['seq'])
                assert seq not in rows or rows[seq] == row
                rows[seq] = row
    ordered = [rows[k] for k in sorted(rows)]
    identities = {(r['uid'], r['serial']): r['player'] for r in ordered if r['kind'] == 'identity'}
    players = {p['userId']: p for p in game['players']}
    advanced = {p['matchPlayerId']: p for p in game['statistics']['players']}
    def owner(row, who='uid', serial='serial'):
        return identities[(row[who], row[serial])]
    header = (folder / 'match.dem').read_bytes()[:1072]
    duration, ticks = struct.unpack_from('<fi', header, 1056)
    assert duration > 0 and ticks > 0
    trade_window = 5 * ticks / duration
    counts = collections.defaultdict(collections.Counter)
    side_counts = collections.defaultdict(collections.Counter)
    weapon_counts = collections.defaultdict(collections.Counter)
    previous = 0
    for index, end in enumerate(r for r in ordered if r['kind'] == 'round_end'):
        start = max(int(r['seq']) for r in ordered if previous < int(r['seq']) < int(end['seq']) and r['kind'] == 'round_start' and r['phase'] == 'Live')
        active = [r for r in ordered if start < int(r['seq']) < int(end['seq']) and r['phase'] == 'Live']
        boundary = game['rounds'][index]
        opening = False
        recent_kills = {}
        spending = collections.Counter()
        categories = collections.defaultdict(collections.Counter)
        health = collections.defaultdict(lambda: 100)
        for row in active:
            kind = row['kind']
            if kind == 'purchase_debit':
                uid = owner(row); amount = int(row['debit']); spending[uid] += amount
                item = row['item'].removeprefix('weapon_')
                if item in 'glock usp p228 deagle elite elites fiveseven fn57'.split(): category = 'secondary'
                elif item in 'ak47 m4a1 galil famas aug sg552 awp scout g3sg1 sg550 mac10 tmp mp5navy ump45 p90 m3 xm1014 m249'.split(): category = 'primary'
                elif item in ('vest', 'vesthelm', 'kevlar', 'assaultsuit'): category = 'armor'
                elif item in ('hegrenade', 'flashbang', 'smokegrenade'): category = 'grenades'
                elif item in ('defuser', 'nvgs', 'primammo', 'secammo'): category = 'equipment'
                else: category = 'other'
                categories[uid][category] += amount
            if kind == 'player_spawn': health[owner(row)] = 100
            if kind == 'player_hurt':
                victim = owner(row); remaining = int(row['health'])
                effective = max(0, health[victim] - remaining); health[victim] = remaining
                if row['attacker'] != '0':
                    attacker = owner(row, 'attacker', 'attackerSerial')
                    if attacker != victim and players[attacker]['team'] == players[victim]['team']:
                        counts[attacker]['friendlyFireDamage'] += effective
            if kind == 'bomb_defused': counts[owner(row)]['bombDefuses'] += 1
            if kind == 'player_death':
                victim = owner(row)
                side = 'ct' if players[victim]['team'] == boundary['counterTerroristTeam'] else 't'
                side_counts[victim][side, 'deaths'] += 1
                if row['attacker'] == '0': continue
                attacker = owner(row, 'attacker', 'attackerSerial')
                if players[attacker]['team'] == players[victim]['team']: continue
                tick = int(row['tick'])
                if victim in recent_kills and tick-recent_kills[victim] <= trade_window: counts[attacker]['tradeKills'] += 1
                recent_kills[attacker] = tick
                if not opening:
                    counts[attacker]['openingKills'] += 1; counts[victim]['openingDeaths'] += 1; opening = True
                side = 'ct' if players[attacker]['team'] == boundary['counterTerroristTeam'] else 't'
                weapon = row['weapon'].removeprefix('weapon_')
                weapon_counts[attacker][weapon, 'kills'] += 1
                weapon_counts[attacker][weapon, 'headshots'] += int(row['headshot'])
                side_counts[attacker][side, 'kills'] += 1
                side_counts[attacker][side, 'headshots'] += int(row['headshot'])
        for uid, player in players.items():
            reported = next(r for r in advanced[player['matchPlayerId']]['roundPurchases'] if r['roundSequence'] == boundary['sequence'])
            assert reported['spending'] == spending[uid]
            assert reported['side'] == ('ct' if player['team'] == boundary['counterTerroristTeam'] else 't')
            assert reported['won'] == (player['team'] == boundary['winner'])
            if collections.Counter({c['category']: c['spending'] for c in reported['categories']}) != +categories[uid]:
                category_discrepancies.append({'tournament': historical['tournamentName'], 'map': game['name'], 'player': player['name'], 'round': boundary['sequence'], 'reported': reported['categories'], 'expected': dict(+categories[uid])})
        previous = int(end['seq'])
    for uid, player in players.items():
        stats = advanced[player['matchPlayerId']]
        for key in ('openingKills', 'openingDeaths', 'tradeKills', 'friendlyFireDamage', 'bombDefuses'):
            assert stats[key] == counts[uid][key], (game['name'], uid, key, stats[key], counts[uid][key])
        for w in player['combatBreakdown']['weapons']:
            for k in ('kills', 'headshots'): assert w[k] == weapon_counts[uid][w['weapon'], k]
        for side in player['combatBreakdown']['sides']:
            for k in ('kills', 'deaths', 'headshots'): assert side[k] == side_counts[uid][side['side'], k]
    summary.append({'tournament': historical['tournamentName'], 'map': game['name'], 'status': 'PASS', 'openingPairs': sum(c['openingKills'] for c in counts.values()), 'tradeKills': sum(c['tradeKills'] for c in counts.values())})
result = {'status': 'DISCREPANCIES' if category_discrepancies else 'PASS', 'maps': summary, 'categoryDiscrepancies': category_discrepancies, 'checks': 'Original journal opening kills/deaths, five-second trade kills using demo clock, effective friendly fire, defuses, weapon/headshot and side totals, every player-round spending/side/winner; category differences listed separately.'}
(audit / 'journal-audit.json').write_text(json.dumps(result, indent=2))
print(json.dumps(result, indent=2))
