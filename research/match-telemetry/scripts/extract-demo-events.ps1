param([Parameter(Mandatory=$true)][string]$HtmlPath,[Parameter(Mandatory=$true)][string]$OutputPath)
$ErrorActionPreference='Stop'
$s=[IO.File]::ReadAllText((Resolve-Path -LiteralPath $HtmlPath).Path)
$m=[regex]::Match($s,'(?m)^const EVENTS = (.*);\r?$')
if(!$m.Success){throw 'Demoscope EVENTS array not found'}
$null=ConvertFrom-Json -InputObject $m.Groups[1].Value
$m.Groups[1].Value | Set-Content -LiteralPath $OutputPath -Encoding UTF8
