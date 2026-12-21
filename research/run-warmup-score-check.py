"""Disposable all-bot native tournament; no database, Agent or Telegram mutations."""
import argparse, importlib.util, json, os, re, secrets, shutil, subprocess, time, uuid
from pathlib import Path

parser=argparse.ArgumentParser()
parser.add_argument('--plugin',required=True)
parser.add_argument('--leave-running',action='store_true')
parser.add_argument('--map',default='de_dust2',choices=['de_dust2','de_inferno','aim_warmup'])
parser.add_argument('--spawn-acceptance',action='store_true')
parser.add_argument('--official-map',default='de_dust2',choices=['de_dust2','de_inferno'])
parser.add_argument('--late-admission',action='store_true')
parser.add_argument('--coverage',action='store_true')
args=parser.parse_args()
repo=Path(__file__).resolve().parents[1]
game=Path(os.environ['LOCALAPPDATA'],'CorleonMatch/game-path.txt').read_text().strip()
root=repo/'artifacts/warmup-score'/uuid.uuid4().hex[:8]
root.mkdir(parents=True)
mod=root/'cstrike'
base=repo/'artifacts/agent-bug-regression/cstrike'
shutil.copytree(base/'addons',mod/'addons',ignore=lambda path,names:['plugins'] if Path(path).name=='sourcemod' else [])
core=mod/'addons/sourcemod/configs/core.cfg'
core.write_text(re.sub(r'("DisableAutoUpdate"\s+)"no"',r'\1"yes"',core.read_text()))
plugins=mod/'addons/sourcemod/plugins'
plugins.mkdir()
shutil.copy2(args.plugin,plugins/'corleon_match.smx')
shutil.copy2(repo/'artifacts/warmup-score-probe.smx',plugins/'warmup_score_probe.smx')
shutil.copy2(base/'gameinfo.txt',mod/'gameinfo.txt')
shutil.copy2(repo/'src/CorleonMatch.Agent/ServerPlugin/corleon_match.games.txt',mod/'addons/sourcemod/gamedata/corleon_match.games.txt')
(mod/'cfg').mkdir()
(mod/'logs').mkdir()
(mod/'maps').mkdir()
loose_nav=Path(game)/'cstrike/maps'/(args.map+'.nav')
if loose_nav.exists():shutil.copy2(loose_nav,mod/'maps'/loose_nav.name)
password=secrets.token_hex(24)
secret=root/'rcon-private.txt'
secret.write_text(password)
(mod/'cfg/warmup.cfg').write_text(f'''rcon_password "{password}"
sv_lan 1
sv_cheats 1
sv_hibernate_when_empty 0
hostname "Corleon disposable warmup-score test"
con_logfile logs/warmup-console.log
log on
sv_logflush 1
tv_enable 1
tv_delay 0
bot_quota 0
bot_stop 1
mp_autoteambalance 0
mp_limitteams 0
''')
run=str(uuid.uuid4())
roster='\n'.join(f'"{i}" {{ "id" "score-bot-{i}" "name" "ScoreBot{i}" "bot" "1" "team" "{3 if i<2 else 2}" }}' for i in range(4))
config=mod/'addons/sourcemod/configs/corleon/score.cfg'
config.parent.mkdir(exist_ok=True)
config.write_text(f'''"CorleonMatch" {{ "run" "{run}" "mapIndex" "0" "sequence" "0" "rounds" "4" "switchAfter" "2"
"warmupEnabled" "1" "warmupFriendlyFire" "0" "friendlyFire" "0" "roundTime" "180" "buyTime" "5" "freezeTime" "1" "bombTime" "35" "startMoney" "800"
"allowed" "glock,usp" "banned" "" "roster" {{ {roster} }} }}''')
spec=importlib.util.spec_from_file_location('score_rcon',repo/'research/capture-reliability/rcon.py')
rcon=importlib.util.module_from_spec(spec);spec.loader.exec_module(rcon)
port=27195
startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
process=subprocess.Popen([str(Path(game)/'srcds_win64.exe'),'-console','-ip','127.0.0.1','-game',str(mod),'-port',str(port),'+servercfgfile','warmup.cfg','+maxplayers','8','+tv_enable','1','+tv_port',str(port+1),'+map',args.map],cwd=game,startupinfo=startup,creationflags=subprocess.CREATE_NEW_CONSOLE)
info={'pid':process.pid,'run':run,'port':port,'mod':str(mod),'plugin':str(Path(args.plugin).resolve()),'secretFile':str(secret)}
(root/'server.json').write_text(json.dumps(info,indent=2))
print('FIXTURE',str(root),'PID',process.pid,flush=True)
output=[]
scores=[]
def command(text):
    response=rcon.command(secret,text,port)
    output.append({'command':text,'response':response})
    if 'CM_ERROR' in response:raise RuntimeError(response)
    return response
def wait_for(check,seconds=45):
    end=time.monotonic()+seconds
    while time.monotonic()<end:
        if process.poll() is not None:raise RuntimeError('Test server exited')
        try:
            value=check()
            if value:return value
        except (OSError,EOFError):pass
        time.sleep(.5)
    raise TimeoutError('Test condition not reached')
def probe(label):
    state=command('cm_status')
    score=command('wp_probe')
    found=re.search(r'ct=(\d+) t=(\d+) engineCt=(\d+) engineT=(\d+)',score)
    if not found:raise RuntimeError('Native score observation missing')
    scores.append({'label':label,'values':[int(x) for x in found.groups()]})
    print(label,score.strip(),flush=True)
    return score
try:
    wait_for(lambda:args.map in command('status'))
    print(command('sm plugins list'),flush=True)
    command('cm_load score')
    def roster_ready():
        # First-time bot NAV generation can reload an unfamiliar map.
        if '"phase":"Idle"' in command('cm_status'):command('cm_load score')
        return command('cm_roster').count('CM_PLAYER ')==4
    wait_for(roster_ready,120)
    command('cm_warmup')
    time.sleep(4)
    probe('INITIAL')
    command('wp_killteam 2')
    time.sleep(.08)
    probe('BEFORE_COMMENCING_EARLY')
    time.sleep(1)
    probe('BEFORE_COMMENCING_LATE')
    wait_for(lambda:'aliveCt=2 aliveT=2' in command('wp_probe'))
    command('wp_commence')
    wait_for(lambda:'aliveCt=2 aliveT=2' in command('wp_probe'))
    time.sleep(4)
    probe('COMMENCED')
    if args.coverage:
        print(command('ws_nav_files'),flush=True)
        checks=command('ws_badnav')+command('ws_coverage');print(checks,flush=True)
        if 'WS_CHECK FAIL' in checks:raise RuntimeError('Map-wide spawn coverage failed')
        if not args.spawn_acceptance:raise SystemExit(0)
    if args.late_admission:
        command('ws_late_admission');time.sleep(1)
        checks=command('ws_late_check')
        if 'WS_CHECK FAIL' not in checks:
            command('ws_ready_death');time.sleep(1);checks+=command('ws_ready_death_check')
        print(checks,flush=True)
        if 'WS_CHECK FAIL' in checks:raise RuntimeError('Late-admission regression failed')
        raise SystemExit(0)
    if args.spawn_acceptance:
        checks=command('ws_spawns')+command('ws_inputs')+command('ws_arm')
        time.sleep(5.5)
        checks+=command('ws_expired')
        print(checks,flush=True)
        if 'WS_CHECK FAIL' in checks:raise RuntimeError('Warmup spawn/protection acceptance failed')
    for team in [2,2,3,2]:
        command(f'wp_killteam {team}')
        time.sleep(.08)
        probe(f'KILLED_{team}_EARLY')
        time.sleep(1)
        probe(f'KILLED_{team}_LATE')
        wait_for(lambda:'aliveCt=2 aliveT=2' in command('wp_probe'))
    command('cm_attendance score-bot-3 1')
    time.sleep(2)
    probe('ABSENT')
    command('cm_attendance score-bot-3 0')
    time.sleep(3)
    probe('RETURNED')
    command('bot_stop 0')
    for i in range(10):
        time.sleep(2)
        probe(f'BOT_PLAY_{i}')
    if not args.leave_running:command('bot_stop 1')
    if args.spawn_acceptance:
        command('changelevel '+args.official_map)
        wait_for(lambda:args.official_map in command('status') and '"phase":"Idle"' in command('cm_status'))
        config.write_text(config.read_text().replace('"warmupEnabled" "1"','"warmupEnabled" "1" "warmupCombat" "0"'))
        command('cm_load score');wait_for(lambda:command('cm_roster').count('CM_PLAYER ')==4)
        command('cm_warmup');command('wp_commence')
        wait_for(lambda:command('cm_status').count('"ready":true')==4)
        command('cm_start');wait_for(lambda:'"phase":"Live"' in command('cm_status'))
        official=command('cm_status')
        if f'"map":"{args.official_map}"' not in official or '"recording":true' not in official:raise RuntimeError('Official map/recording mismatch')
        print('WS_CHECK PASS separate warmup map changes to official map before recording',flush=True)
finally:
    (root/'observations.json').write_text(json.dumps(output,indent=2))
    (root/'score-summary.json').write_text(json.dumps({'samples':scores,'allZero':bool(scores) and all(not any(s['values']) for s in scores)},indent=2))
    if process.poll() is None and not args.leave_running:
        try:command('quit')
        except (OSError,EOFError):pass
    print('EVIDENCE',str(root/'observations.json'),flush=True)
