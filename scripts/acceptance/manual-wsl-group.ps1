$ErrorActionPreference='Stop'
$dir = 'C:\Users\sinac\AppData\Local\Temp\corleon-manual-wsl-group'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$wslDir = '/mnt/c/Users/sinac/AppData/Local/Temp/corleon-manual-wsl-group'
$pidFile = Join-Path $dir 'extractor.pid'
$input = Join-Path $dir 'match.dem'
$output = Join-Path $dir 'native.json'
@'
echo $$ > '/mnt/c/Users/sinac/AppData/Local/Temp/corleon-manual-wsl-group/extractor.pid'
while :; do :; done
'@ | Set-Content -Path $input -NoNewline
$psi = [Diagnostics.ProcessStartInfo]::new((Join-Path $env:SystemRoot 'System32\wsl.exe'))
$psi.UseShellExecute = $false
$psi.ArgumentList.Add('--distribution'); $psi.ArgumentList.Add('Ubuntu')
$psi.ArgumentList.Add('--cd'); $psi.ArgumentList.Add($wslDir)
$psi.ArgumentList.Add('--exec')
$psi.ArgumentList.Add('/usr/bin/setsid')
$psi.ArgumentList.Add('--wait')
$psi.ArgumentList.Add('/bin/sh')
$psi.ArgumentList.Add('-c')
$psi.ArgumentList.Add('echo $$ > "$1"; shift; exec "$@"')
$psi.ArgumentList.Add('--')
$psi.ArgumentList.Add("$wslDir/extractor.pid")
$psi.ArgumentList.Add('/usr/bin/prlimit')
$psi.ArgumentList.Add('--as=805306368')
$psi.ArgumentList.Add('--cpu=120')
$psi.ArgumentList.Add('--fsize=67108864')
$psi.ArgumentList.Add('--nproc=1')
$psi.ArgumentList.Add('--')
$psi.ArgumentList.Add('/bin/sh')
$psi.ArgumentList.Add("$wslDir/match.dem")
$psi.ArgumentList.Add('--output')
$psi.ArgumentList.Add("$wslDir/native.json")
$process = [Diagnostics.Process]::Start($psi)
Start-Sleep -Seconds 2
Write-Output "PID file: $(Get-Content $pidFile)"
$pidValue = (Get-Content $pidFile).Trim()
wsl.exe --distribution Ubuntu --exec ps -p $pidValue -o pid,pgid,stat,cmd
wsl.exe --distribution Ubuntu --exec sh -lc "ps -eo pid,pgid,stat,cmd | grep 'corleon-manual-wsl-group' | grep -v grep"
wsl.exe --distribution Ubuntu --exec /bin/kill -KILL -- "-$pidValue"
Start-Sleep -Milliseconds 500
wsl.exe --distribution Ubuntu --exec sh -lc "ps -eo pid,pgid,stat,cmd | grep 'corleon-manual-wsl-group' | grep -v grep"
if (-not $process.HasExited) { $process.Kill($true); $process.WaitForExit() }
Remove-Item -Recurse -Force $dir -ErrorAction SilentlyContinue
