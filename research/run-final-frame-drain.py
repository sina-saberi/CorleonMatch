"""Isolated CS:S native final-frame acceptance; no backend/Agent interaction."""
import argparse
import importlib.util
import json
import os
import re
import secrets
import shutil
import subprocess
import time
import uuid
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument('--map', default='de_inferno', choices=['de_dust2', 'de_inferno'])
parser.add_argument('--delay', type=int, default=30, choices=[0, 30])
args = parser.parse_args()
repo = Path(__file__).resolve().parents[1]
game = Path(os.environ['LOCALAPPDATA'], 'CorleonMatch/game-path.txt').read_text().strip()
root = repo / 'artifacts/final-frame-drain' / (args.map + '-' + str(args.delay) + '-' + uuid.uuid4().hex[:8])
root.mkdir(parents=True)
mod = root / 'cstrike'
base = repo / 'artifacts/agent-bug-regression/cstrike'
shutil.copytree(base / 'addons', mod / 'addons', ignore=lambda path, names: ['plugins'] if Path(path).name == 'sourcemod' else [])
(mod / 'addons/sourcemod/plugins').mkdir()
shutil.copy2(repo / 'artifacts/final-frame-drain.smx', mod / 'addons/sourcemod/plugins/final_frame_fixture.smx')
shutil.copy2(base / 'gameinfo.txt', mod / 'gameinfo.txt')
shutil.copy2(repo / 'src/CorleonMatch.Agent/ServerPlugin/corleon_match.games.txt', mod / 'addons/sourcemod/gamedata/corleon_match.games.txt')
(mod / 'cfg').mkdir()
(mod / 'logs').mkdir()
password = secrets.token_hex(24)
secret = root / 'rcon-private.txt'
secret.write_text(password)
(mod / 'cfg/ff.cfg').write_text(f'''rcon_password "{password}"
sv_lan 1
sv_hibernate_when_empty 0
hostname "Corleon isolated final-frame fixture"
con_logfile logs/ff-console.log
log on
mp_logdetail 3
sv_logflush 1
tv_enable 1
tv_transmitall 1
tv_delay {args.delay}
sv_cheats 1
bot_quota 0
bot_stop 1
mp_autoteambalance 0
mp_limitteams 0
''')
run = str(uuid.uuid4())
roster = '\n'.join(f'"{i}" {{ "id" "ff-bot-{i}" "name" "FrameBot{i}" "bot" "1" "team" "{3 if i < 2 else 2}" }}' for i in range(4))
config = mod / 'addons/sourcemod/configs/corleon/ff.cfg'
config.parent.mkdir(exist_ok=True)
config.write_text(f'''"CorleonMatch" {{ "run" "{run}" "mapIndex" "0" "sequence" "0" "rounds" "4" "switchAfter" "2"
"warmupEnabled" "1" "warmupFriendlyFire" "0" "friendlyFire" "0" "roundTime" "180" "buyTime" "5" "freezeTime" "1" "bombTime" "35" "startMoney" "800"
"allowed" "glock,usp" "banned" "" "roster" {{ {roster} }} }}''')
spec = importlib.util.spec_from_file_location('fixture_rcon', repo / 'research/capture-reliability/rcon.py')
rcon = importlib.util.module_from_spec(spec)
spec.loader.exec_module(rcon)
port = 27175
startup = subprocess.STARTUPINFO()
startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
startup.wShowWindow = 0
process = subprocess.Popen([str(Path(game) / 'srcds_win64.exe'), '-console', '-ip', '127.0.0.1', '-game', str(mod), '-port', str(port),
                           '+servercfgfile', 'ff.cfg', '+maxplayers', '8', '+tv_enable', '1', '+tv_port', str(port + 1), '+map', args.map],
                          cwd=game, startupinfo=startup, creationflags=subprocess.CREATE_NEW_CONSOLE)
(root / 'server.json').write_text(json.dumps({'pid': process.pid, 'run': run, 'map': args.map, 'delay': args.delay, 'mod': str(mod)}))
print('FIXTURE', str(root), 'pid', process.pid, flush=True)

def command(text):
    value = rcon.command(secret, text, port)
    if 'CM_ERROR' in value:
        raise RuntimeError(value)
    return value

def wait_state(predicate, seconds=65):
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        if process.poll() is not None:
            raise RuntimeError('Fixture server exited before acceptance')
        response = command('cm_status')
        found = re.search(r'CM_STATE (\{[^\r\n]+\})', response)
        if found:
            state = json.loads(found.group(1))
            if predicate(state):
                return state
        time.sleep(0.25)
    raise TimeoutError('Fixture state did not reach expected condition')

try:
    end = time.monotonic() + 55
    ready = False
    while time.monotonic() < end:
        try:
            response = command('status')
            if args.map in response:
                ready = True
                break
        except (OSError, EOFError):
            pass
        if process.poll() is not None:
            raise RuntimeError('Fixture server failed to start')
        time.sleep(1)
    if not ready:
        raise TimeoutError('Fixture RCON readiness unavailable')
    time.sleep(5)
    print(command('sm plugins list'), flush=True)
    command('cm_load ff')
    end = time.monotonic() + 40
    while time.monotonic() < end:
        if command('cm_roster').count('CM_PLAYER ') == 4:
            break
        time.sleep(1)
    else:
        raise TimeoutError('Four fixture bots did not join')
    command('cm_warmup')
    command('ff_commence')
    end = time.monotonic() + 35
    while time.monotonic() < end:
        if 'FF_READY commenced=1 alive=4 expected=4' in command('ff_ready'):
            break
        time.sleep(0.5)
    else:
        raise TimeoutError('Initial native Game Commencing did not settle')
    time.sleep(8)
    command('cm_start')
    state = wait_state(lambda s: s['phase'] == 'Live')
    time.sleep(2)
    for score in range(1, 5):
        serial = state['roundSerial']
        if 'FF_WIN tick=' not in command('ff_win'):
            raise RuntimeError('Fixture kill command did not find a living attacker')
        state = wait_state(lambda s: s['alpha'] + s['bravo'] == score)
        print('ROUND', score, state['phase'], 'tick', state['snapshotTick'], flush=True)
        if score < 4:
            state = wait_state(lambda s: s['roundSerial'] > serial and s['phase'] == 'Live')
            time.sleep(1.5)
    probe_output = command('ff_probe')
    print(probe_output, flush=True)
    state = wait_state(lambda s: s['phase'] == 'MapComplete', args.delay + 15)
    complete_output = command('ff_complete')
    print(complete_output, flush=True)
    (root / 'assertions.log').write_text(probe_output + complete_output)
    checks = re.findall(r'FF_CHECK (PASS|FAIL) ([^\r\n]+)', probe_output + complete_output)
    summary = {'run': run, 'map': args.map, 'delay': args.delay, 'checks': checks, 'state': state,
               'demo': str(mod / f'corleon_{run}_0.dem'), 'root': str(root)}
    (root / 'summary.json').write_text(json.dumps(summary, indent=2))
    if len(checks) != 14 or any(status != 'PASS' for status, _ in checks):
        raise AssertionError('Native final-frame checks failed; inspect summary/logs')
    print('ACCEPTANCE PASS', len(checks), flush=True)
finally:
    if process.poll() is None:
        try:
            command('quit')
        except (OSError, EOFError):
            pass
        try:
            process.wait(timeout=12)
        except subprocess.TimeoutExpired:
            process.terminate()
            process.wait(timeout=12)
    (root / 'exit.json').write_text(json.dumps({'pid': process.pid, 'exitCode': process.returncode}))
