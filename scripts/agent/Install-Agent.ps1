param(
    [string]$SourcePath = $PSScriptRoot,
    [string]$InstallPath = (Join-Path $env:LOCALAPPDATA 'Programs/CorleonMatchAgent'),
    [Parameter(Mandatory)][uri]$ApiUrl
)
$ErrorActionPreference = 'Stop'
if ($ApiUrl.Scheme -ne 'https' -and !($ApiUrl.Scheme -eq 'http' -and $ApiUrl.IsLoopback)) {
    throw 'Use an HTTPS backend URL (HTTP allowed only on loopback).'
}
if ($ApiUrl.UserInfo) { throw 'Credentials must not be included in the backend URL.' }
$source = [IO.Path]::GetFullPath($SourcePath)
$target = [IO.Path]::GetFullPath($InstallPath)
if ($source.TrimEnd('\') -eq $target.TrimEnd('\')) { throw 'Source and install folders must differ.' }
if (!(Test-Path -LiteralPath (Join-Path $source 'CorleonMatch.Agent.exe'))) { throw 'Publish the Agent first.' }
if (Get-Process -Name CorleonMatch.Agent -ErrorAction SilentlyContinue) { throw 'Exit the Agent before updating.' }
New-Item -ItemType Directory -Force -Path $target | Out-Null
# Copy only published files. Never clean the destination or touch settings/result storage.
Get-ChildItem -LiteralPath $source -File | Copy-Item -Destination $target -Force
Get-ChildItem -LiteralPath $source -Directory | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination $target -Recurse -Force
}
[Environment]::SetEnvironmentVariable('CORLEONMATCH_API_URL', $ApiUrl.AbsoluteUri, 'User')
$desktop = [Environment]::GetFolderPath('Desktop')
$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut((Join-Path $desktop 'CorleonMatch Agent.lnk'))
$link.TargetPath = Join-Path $target 'CorleonMatch.Agent.exe'
$link.WorkingDirectory = $target
$link.IconLocation = $link.TargetPath
$link.Save()
$provision = Start-Process -FilePath (Join-Path $target 'CorleonMatch.Agent.exe') -ArgumentList '--provision-server-dependencies' -WindowStyle Hidden -Wait -PassThru
if ($provision.ExitCode -eq 2) {
    Write-Host 'Server dependencies are bundled. They will be provisioned automatically when a game installation is selected in Agent settings.'
} elseif ($provision.ExitCode -ne 0) {
    Write-Warning 'Server dependency provisioning is pending. See %LOCALAPPDATA%/CorleonMatch/Logs/agent.log. The Agent retries before the next server startup.'
} else {
    Write-Host 'Bundled server dependencies provisioned and verified.'
}
Write-Host 'Installed. Start from the desktop shortcut after opening a fresh Windows session to load the endpoint environment setting.'
