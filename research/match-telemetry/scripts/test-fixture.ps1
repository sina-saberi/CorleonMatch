param([string]$OutputPath=(Join-Path ([IO.Path]::GetTempPath()) 'corleon-damage-test.json'))
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
& "$PSScriptRoot\validate-damage.ps1" -LogPath "$root\fixtures\combat-events.txt" -OutputPath $OutputPath
$r=Get-Content -LiteralPath $OutputPath -Raw | ConvertFrom-Json
if($r.Unparsed -ne 0 -or $r.UnknownEffective -ne 0 -or $r.Attacks.Count -ne 19){throw 'Unexpected attack coverage'}
foreach($pair in @(@('Raw',575),@('Effective',472),@('Overkill',103))){
    if(($r.Attacks|Measure-Object -Property $pair[0] -Sum).Sum -ne $pair[1]){throw "Unexpected $($pair[0]) total"}
}
$e=Get-Content "$root\fixtures\demo-events.json" -Raw | ConvertFrom-Json
$kills=@($e|Where-Object {$_.event -eq 'player_death'})
$logKills=@(Get-Content "$root\fixtures\combat-events.txt"|Where-Object {$_ -match ' killed '})
if($kills.Count -ne 3 -or $logKills.Count -ne 3){throw 'Unexpected kill count'}
for($i=0;$i -lt $kills.Count;$i++){
    if($logKills[$i] -notmatch '"[^"<]+<(?<a>\d+)><[^>]*><[^>]*>" killed "[^"<]+<(?<v>\d+)><[^>]*><[^>]*>" with "(?<w>[^"]+)"'){throw 'Unparsed kill'}
    if($kills[$i].attacker -ne [int]$Matches.a -or $kills[$i].userid -ne [int]$Matches.v -or $kills[$i].weapon -ne $Matches.w -or [bool]$kills[$i].headshot -ne ($logKills[$i] -match '\(headshot\)')){throw 'Kill mismatch'}
}
$armor=@($r.Attacks|Where-Object {$_.ReportedArmor -eq 3 -and $_.ObservedArmorLoss -eq 4})
if($armor.Count -ne 3){throw 'Armor discrepancy regression'}
'PASS: 19 hits; 575 raw; 472 effective; 103 overkill; 3/3 ordered kills; 3 armor discrepancies'
