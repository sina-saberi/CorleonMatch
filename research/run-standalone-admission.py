"""Disposable native standalone regression; no Agent or panel data mutations."""
import argparse
import importlib.util
import json
import os
from pathlib import Path
import re
import secrets
import shutil
import subprocess
import sys
import time
import uuid

parser = argparse.ArgumentParser()
parser.add_argument('--plugin', required=True)
parser.add_argument('--map', choices=['de_dust2', 'de_mirage'], default='de_dust2')
parser.add_argument('--cssdm', help='Optional installation cstrike directory containing CSS:DM')
parser.add_argument('--addons', help='Optional SourceMod/MetaMod addons directory for the disposable server')
parser.add_argument('--kind', choices=['Casual', 'Deathmatch'], default='Casual')
args = parser.parse_args()
if args.kind == 'Deathmatch' and not args.cssdm:
    parser.error('--kind Deathmatch requires --cssdm pointing to an existing CSS:DM installation')
repo = Path(__file__).resolve().parents[1]
game = Path(os.environ['LOCALAPPDATA'], 'CorleonMatch/game-path.txt').read_text().strip()
root = repo / 'artifacts/standalone-admission' / uuid.uuid4().hex[:8]
mod = root / 'cstrike'
base = repo / 'artifacts/agent-bug-regression/cstrike'
shutil.copytree(Path(args.addons) if args.addons else base / 'addons', mod / 'addons', ignore=lambda path, names: ['plugins'] if Path(path).name == 'sourcemod' else [])
core = mod / 'addons/sourcemod/configs/core.cfg'
core.write_text(re.sub(r'("DisableAutoUpdate"\s+)"no"', r'\1"yes"', core.read_text()))
plugins = mod / 'addons/sourcemod/plugins'
plugins.mkdir()
shutil.copy2(args.plugin, plugins / 'corleon_match.smx')
shutil.copy2(repo / 'artifacts/warmup-score-probe.smx', plugins / 'warmup_score_probe.smx')
shutil.copy2(base / 'gameinfo.txt', mod / 'gameinfo.txt')
shutil.copy2(repo / 'src/CorleonMatch.Agent/ServerPlugin/corleon_match.games.txt', mod / 'addons/sourcemod/gamedata/corleon_match.games.txt')
if args.cssdm:
    dm = Path(args.cssdm)
    for folder in ['extensions', 'gamedata', 'translations']:
        source = dm / 'addons/sourcemod' / folder
        for item in source.glob('*cssdm*'):
            shutil.copy2(item, mod / 'addons/sourcemod' / folder / item.name)
    shutil.copytree(dm / 'cfg/cssdm', mod / 'cfg/cssdm')
    source = dm / 'addons/sourcemod/plugins'
    for plugin in source.rglob('dm_*.smx'):
        shutil.copy2(plugin, plugins / plugin.name)
(mod / 'cfg').mkdir(exist_ok=True)
(mod / 'logs').mkdir()
(mod / 'maps').mkdir()
nav = Path(game) / ('cstrike/maps/' + args.map + '.nav')
if nav.exists():
    shutil.copy2(nav, mod / 'maps' / nav.name)
secret = root / 'rcon-private.txt'
secret.write_text(secrets.token_hex(24))
(mod / 'cfg/standalone.cfg').write_text(f'''rcon_password "{secret.read_text()}"
sv_lan 1
sv_cheats 1
sv_hibernate_when_empty 0
hostname "Corleon disposable standalone test"
con_logfile logs/standalone-console.log
log on
mp_logdetail 3
sv_logflush 1
tv_enable 1
bot_quota 0
bot_stop 1
mp_autoteambalance 0
mp_limitteams 0
''')
run = str(uuid.uuid4())
configs = mod / 'addons/sourcemod/configs/corleon'
configs.mkdir(exist_ok=True)
roster = '\n'.join(f'"{i}" {{ "id" "bot-{i}" "name" "StandaloneBot{i}" "bot" "1" "team" "{3 if i < 2 else 2}" }}' for i in range(4))
# This required human deliberately never connects: standalone start must proceed.
roster += '\n"4" { "id" "late-human" "name" "Late human" "bot" "0" "team" "3" }'
for kind in ['Casual', 'Deathmatch', 'Tournament']:
    (configs / (kind.lower() + '.cfg')).write_text(f'''"CorleonMatch" {{ "run" "{run}" "kind" "{kind}"
"mapIndex" "0" "sequence" "0" "rounds" "4" "switchAfter" "2" "deathmatchMinutes" "5"
"warmupEnabled" "{1 if kind == 'Tournament' else 0}" "warmupCombat" "0" "roundTime" "180" "freezeTime" "0"
"buyTime" "5" "bombTime" "35" "startMoney" "800" "roster" {{ {roster} }} }}''')
spec = importlib.util.spec_from_file_location('standalone_rcon', repo / 'research/capture-reliability/rcon.py')
sys.dont_write_bytecode = True
rcon = importlib.util.module_from_spec(spec)
spec.loader.exec_module(rcon)
port = 27195
startup = subprocess.STARTUPINFO()
startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
startup.wShowWindow = 0
process = subprocess.Popen([str(Path(game) / 'srcds_win64.exe'), '-console', '-ip', '127.0.0.1', '-game', str(mod), '-port', str(port),
    '+servercfgfile', 'standalone.cfg', '+maxplayers', '10', '+tv_enable', '1', '+tv_port', str(port + 1), '+map', args.map],
    cwd=game, startupinfo=startup, creationflags=subprocess.CREATE_NEW_CONSOLE)
output = []
checks = []
print('FIXTURE', str(root), 'PID', process.pid, flush=True)

def command(text, allow_error=False):
    response = rcon.command(secret, text, port)
    output.append({'command': text, 'response': response})
    if not allow_error and ('CM_ERROR' in response or 'SA_ERROR' in response):
        raise RuntimeError(response)
    return response

def wait_for(check, seconds=45):
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        if process.poll() is not None:
            raise RuntimeError('Test server exited')
        try:
            value = check()
            if value:
                return value
        except (OSError, EOFError):
            pass
        time.sleep(.25)
    raise TimeoutError('Test condition not reached')

def state():
    reply = command('cm_status')
    line = next(line for line in reply.splitlines() if line.startswith('CM_STATE '))
    return json.loads(line[9:])

def check(condition, message):
    if not condition:
        raise AssertionError(message)
    checks.append(message)
    print('PASS', message, flush=True)

def reset_attempt():
    command('cm_stop')
    command('cm_reset')

try:
    wait_for(lambda: args.map in command('status'))
    wait_for(lambda: 'CM_MAP_SERIAL' in command('cm_map_serial'))
    command('sm plugins list')
    time.sleep(2)
    command('cm_load ' + args.kind.lower())
    wait_for(lambda: command('cm_roster').count('CM_PLAYER ') == 4)
    if args.kind == 'Casual':
        command('cm_start')
        wait_for(lambda: state()['phase'] == 'Live')
        check(state()['phase'] == 'Live', 'Casual starts with a missing roster human')
        wait_for(lambda: 'aliveCt=2 aliveT=2' in command('wp_probe'))
        command('sa_late')
        wait_for(lambda: 'alive=1' in command('sa_probe'))
        check(True, 'First late admission supplies a spawn')
        command('sa_death')
        time.sleep(1.2)
        check('alive=0' in command('sa_probe'), 'Normal Casual death does not trigger a respawn loop')
        command('wp_killteam 2')
        wait_for(lambda: 'aliveCt=2 aliveT=2' in command('wp_probe'))
        check(state()['alpha'] + state()['bravo'] > 0, 'Next Casual round spawns players and advances score')
        command('wp_killteam 2')
        wait_for(lambda: state()['alpha'] + state()['bravo'] == 2)
        wait_for(lambda: any(json.loads(row[10:])['playerId'] == 'bot-0' and json.loads(row[10:])['team'] == 2
                             for row in command('cm_roster').splitlines() if row.startswith('CM_PLAYER ')))
        command('cm_pause')
        reset_attempt()
        check(state()['alpha'] == state()['bravo'] == 0, 'Reset clears the discarded round score')
        roster_rows = [json.loads(row[10:]) for row in command('cm_roster').splitlines() if row.startswith('CM_PLAYER ')]
        check(all(row['team'] == (3 if row['playerId'] in ['bot-0', 'bot-1'] else 2) for row in roster_rows), 'Reset after halftime restores the original sides')
        check('deaths=0 played=0' in command('sa_probe'), 'Reset clears player statistics and participation')
        command('cm_start')
        wait_for(lambda: state()['phase'] == 'Live')
        check(state()['recording'], 'Standalone restart records detailed match evidence')
        for attempt in range(2):
            reset_attempt()
            command('cm_start')
            wait_for(lambda: state()['phase'] == 'Live')
        check(True, 'Repeated resets keep the same server alive')
        for _ in range(4):
            wait_for(lambda: 'aliveCt=2 aliveT=2' in command('wp_probe'))
            command('wp_killteam 2')
            wait_for(lambda: state()['alpha'] + state()['bravo'] >= _ + 1)
        wait_for(lambda: state()['phase'] == 'MapComplete')
        check(not state()['recording'], 'Casual capture is finalized before publication')
        score_reply = command('cm_scores')
        check('CM_SCORES_END 4' in score_reply, 'Final scores contain only the played roster')
        score_rows = [json.loads(row[9:]) for row in score_reply.splitlines() if row.startswith('CM_SCORE ')]
        check(sum(row['deaths'] for row in score_rows) == 8 and sum(row['kills'] for row in score_rows) == 0,
              'Final totals exclude discarded deaths and startup initialization')
    else:
        check('remaining=300.0' in command('sa_probe'), 'Deathmatch defaults to five minutes')
        command('cm_start')
        wait_for(lambda: state()['phase'] == 'Live')
        wait_for(lambda: 'aliveCt=2 aliveT=2' in command('wp_probe'))
        command('sa_late')
        wait_for(lambda: 'alive=1' in command('sa_probe'))
        command('sa_death')
        wait_for(lambda: 'alive=1' in command('sa_probe'))
        check(True, 'CSS:DM respawns after subsequent deaths')
        time.sleep(2)
        command('cm_pause')
        check('remaining=300.0' not in command('sa_probe'), 'Live Deathmatch consumes its time budget')
        reset_attempt()
        check('remaining=300.0' in command('sa_probe'), 'Deathmatch reset restores its full five-minute budget')
        check(state()['alpha'] == state()['bravo'] == 0, 'Deathmatch reset returns zero scores')
        command('cm_start')
        wait_for(lambda: state()['phase'] == 'Live')
        time.sleep(3)
        check('SA_FFA counted=1' in command('sa_ffa'), 'Same-team kill counts in free-for-all')
        check('SA_SPAWN moved=1' in command('sa_spawn'), 'Random placement moves away from native team spawn')
        command('cm_pause')
        command('cm_finish')
        wait_for(lambda: state()['phase'] == 'MapComplete')
        check(True, 'Deathmatch completes after a reset')
    print('PASSED', len(checks), flush=True)
finally:
    (root / 'results.json').write_text(json.dumps({'checks': checks, 'commands': output, 'exitCode': process.poll()}, indent=2))
    if process.poll() is None:
        try:
            command('quit')
            process.wait(timeout=10)
        except Exception:
            process.terminate()
            process.wait(timeout=10)
