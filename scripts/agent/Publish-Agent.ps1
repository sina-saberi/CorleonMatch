param(
    [string]$OutputPath = (Join-Path $PSScriptRoot '../../artifacts/agent/win-x64')
)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../../src/CorleonMatch.Agent/CorleonMatch.Agent.csproj'
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $OutputPath
if ($LASTEXITCODE -ne 0) { throw 'Agent publish failed.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Install-Agent.ps1') -Destination $OutputPath
Write-Host "Published Agent to $OutputPath"
