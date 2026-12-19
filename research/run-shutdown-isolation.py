"""Loopback-only shutdown isolation using a separate copied server installation."""
import argparse, hashlib, importlib.util, json, os, pathlib, secrets, shutil, socket, subprocess, time

parser=argparse.ArgumentParser()
parser.add_argument('label')
parser.add_argument('--mode',choices=['full','no-corleon','minimal-sm','only-corleon','no-sm','no-mm'],default='full')
parser.add_argument('--tv',type=int,choices=[0,1],default=1)
parser.add_argument('--before-quit',action='append',default=[])
parser.add_argument('--plugin-binary',type=pathlib.Path)
parser.add_argument('--preload-dhooks',action='store_true')
parser.add_argument('--loader',choices=['both','default','explicit'],default='both')
parser.add_argument('--map',default='de_dust2',choices=['de_dust2','de_inferno','de_nuke'])
args=parser.parse_args()
repo=pathlib.Path(__file__).resolve().parents[1]
lab=repo/'artifacts/shutdown-isolation-20261220'
server=lab/'server'
assert server.resolve().is_relative_to(lab.resolve()) and server!=pathlib.Path('E:/Counter-Strike Source')
out=lab/args.label
out.mkdir(exist_ok=False)
plugins=server/'cstrike/addons/sourcemod/plugins'
for path in plugins.glob('*.smx.isolation-off'):path.rename(path.with_suffix(''))
if args.plugin_binary:shutil.copy2(args.plugin_binary,plugins/'corleon_match.smx')
for relative in ['cstrike/addons/metamod/sourcemod.vdf','cstrike/addons/metamod.vdf','cstrike/addons/metamod_x64.vdf']:
    path=server/relative
    disabled=path.with_suffix(path.suffix+'.isolation-off')
    if disabled.exists():disabled.rename(path)
if args.loader!='both':
    path=server/('cstrike/addons/metamod_x64.vdf' if args.loader=='default' else 'cstrike/addons/metamod.vdf')
    path.rename(path.with_suffix('.vdf.isolation-off'))
if args.mode in ('no-corleon','minimal-sm','only-corleon'):
    for path in plugins.glob('*.smx'):
        if args.mode=='minimal-sm' or (args.mode=='no-corleon' and path.name=='corleon_match.smx') or (args.mode=='only-corleon' and path.name!='corleon_match.smx'):path.rename(path.with_suffix('.smx.isolation-off'))
if args.mode=='no-sm':
    path=server/'cstrike/addons/metamod/sourcemod.vdf';path.rename(path.with_suffix('.vdf.isolation-off'))
if args.mode=='no-mm':
    path=server/'cstrike/addons/metamod.vdf';path.rename(path.with_suffix('.vdf.isolation-off'))
autoload=server/'cstrike/addons/sourcemod/extensions/dhooks.autoload'
if args.preload_dhooks:autoload.touch()
else:autoload.unlink(missing_ok=True)
port=27155
with socket.socket() as check:check.bind(('127.0.0.1',port))
secret=out/'rcon-private.txt';password=secrets.token_hex(32);secret.write_text(password)
config=server/'cstrike/cfg/isolation.cfg'
config.write_text(f'rcon_password "{password}"\nsv_lan 1\nsv_hibernate_when_empty 0\nhostname "Corleon isolated shutdown validation"\ncon_logfile logs/{args.label}-console.log\nsv_logsdir logs/{args.label}\nlog on\nmp_logdetail 3\nsv_logflush 1\nbot_quota 0\nmp_autoteambalance 0\nmp_limitteams 0\ntv_enable {args.tv}\n')
spec=importlib.util.spec_from_file_location('shutdown_rcon',repo/'research/capture-reliability/rcon.py');rcon=importlib.util.module_from_spec(spec);spec.loader.exec_module(rcon)
startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
process=subprocess.Popen([str(server/'srcds_win64.exe'),'-console','-ip','127.0.0.1','-game','cstrike','-port',str(port),'+servercfgfile','isolation.cfg','+maxplayers','14','+tv_enable',str(args.tv),'+tv_port',str(port+1),'+map',args.map],cwd=server,startupinfo=startup,creationflags=subprocess.CREATE_NEW_CONSOLE)
(out/'process.json').write_text(json.dumps({'pid':process.pid,'mode':args.mode,'tv':args.tv,'map':args.map,'loader':args.loader,'preloadDhooks':args.preload_dhooks,'pluginSha256':hashlib.sha256((plugins/'corleon_match.smx').read_bytes()).hexdigest() if (plugins/'corleon_match.smx').exists() else None,'startedUtc':time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime())},indent=2))
print('STARTED',args.label,'PID',process.pid,flush=True)
try:
    deadline=time.monotonic()+70
    while True:
        if process.poll() is not None:raise RuntimeError('Isolated server exited before readiness: '+hex(process.returncode & 0xffffffff))
        try:
            status=rcon.command(secret,'status',port)
            if args.map in status:break
        except (OSError,EOFError,ValueError):pass
        if time.monotonic()>deadline:raise TimeoutError('Isolated RCON readiness timeout')
        time.sleep(0.5)
    (out/'status.txt').write_text(status)
    verified=True
    for command in ['meta list','sm version','sm plugins list','sm exts list']+(['cm_status'] if args.mode in ('full','only-corleon') else [])+args.before_quit:
        with (out/'commands.txt').open('a') as log:log.write(command+'\n')
        response=rcon.command(secret,command,port)
        with (out/'commands.txt').open('a') as log:log.write(response+'\n')
        if command=='sm version' and args.mode not in ('no-sm','no-mm') and 'SourceMod Version:' not in response:verified=False
        if command=='sm plugins list' and args.mode=='full' and '"CorleonMatch Operations"' not in response:verified=False
        if command=='cm_status' and ('CM_STATE {' not in response):verified=False
        time.sleep(0.3)
    time.sleep(2)
    try:rcon.command(secret,'quit',port)
    except (OSError,EOFError):pass
    code=process.wait(timeout=25)
    result={'label':args.label,'mode':args.mode,'tv':args.tv,'pid':process.pid,'exitCode':code,'hex':hex(code & 0xffffffff),'cleanExit':code==0,'expectedRuntimeVerified':verified,'accepted':code==0 and verified}
    (out/'result.json').write_text(json.dumps(result,indent=2));print(json.dumps(result),flush=True)
    with (repo/'PROJECT.md').open('a',encoding='utf-8') as journal:
        journal.write(f"\n- Isolated shutdown step {args.label} ({time.strftime('%Y-%m-%d %H:%M:%S')} local): mode={args.mode}, SourceTV={args.tv}, DHooks preload={args.preload_dhooks}, exit={result['hex']}, expected runtime verified={verified}, accepted={result['accepted']}. Evidence: `artifacts/shutdown-isolation-20261220/{args.label}/`.\n")
except Exception as error:
    code=process.poll()
    (out/'failure.json').write_text(json.dumps({'type':type(error).__name__,'message':str(error),'pid':process.pid,'exitCode':code,'hex':hex(code & 0xffffffff) if code is not None else None},indent=2))
    with (repo/'PROJECT.md').open('a',encoding='utf-8') as journal:
        journal.write(f"\n- Isolated shutdown step {args.label}: incomplete ({type(error).__name__}); inspect saved failure/process files. No acceptance claimed.\n")
    raise
finally:
    # Never kill on failure: retain process identity and diagnostics for inspection.
    secret.unlink(missing_ok=True)
    if process.poll() is None:print('SERVER STILL RUNNING; inspect isolated PID',process.pid,flush=True)
