$dir='C:\Users\sinac\AppData\Local\Temp\corleon-wsl-cancel-test-5lmu5kkm.yms'
Write-Output "exists: $(Test-Path $dir)"
Get-ChildItem -Force $dir -ErrorAction SilentlyContinue | Select-Object Name,Length
Get-Content (Join-Path $dir 'extractor.pid') -ErrorAction SilentlyContinue
