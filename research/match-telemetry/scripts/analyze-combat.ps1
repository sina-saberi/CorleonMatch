param(
 [Parameter(Mandatory=$true)][string]$LogPath,
 [Parameter(Mandatory=$true)][string]$OutputPath,
 [ValidateRange(1,100)][int]$AssistThreshold=40
)
$ErrorActionPreference='Stop'
$tmp=[IO.Path]::GetTempFileName()
try {
 & "$PSScriptRoot\validate-damage.ps1" -LogPath $LogPath -OutputPath $tmp
 $damage=Get-Content $tmp -Raw|ConvertFrom-Json
} finally {Remove-Item $tmp}
$byLine=@{}; foreach($a in $damage.Attacks){$byLine[[int]$a.Line]=$a}
$round=0;$active=$false;$started=$false;$ledger=@{};$invalid=@{};$dead=@{};$rounds=@();$candidates=@();$kills=@();$line=0
foreach($l in Get-Content -LiteralPath $LogPath){
 $line++
 if($l -match 'World triggered "Game_Commencing"'){$started=$true;$active=$false;$ledger=@{};continue}
 if($l -match 'World triggered "Round_Start"'){$round++;$active=$true;$ledger=@{};$invalid=@{};$dead=@{};continue}
 if($l -match 'World triggered "Round_End"'){if($active -and $started){$rounds+= $round};$active=$false;continue}
 if(!$active -or !$started){continue}
 if($l -match '"[^"<]+<(?<id>\d+)><[^>]*><[^>]*>" (connected|disconnected|joined team)'){
   $id=$Matches.id;$invalid[$id]=$true;$ledger.Remove($id)
   foreach($v in @($ledger.Keys)){$ledger[$v].Remove($id)}
   continue
 }
 if($byLine.ContainsKey($line)){
   $a=$byLine[$line];$v=[string]$a.VictimId;$id=[string]$a.AttackerId
   if($a.Kind -ne 'enemy'){continue}
   if($null -eq $a.Effective -or $invalid.ContainsKey($id) -or $dead.ContainsKey($v)){$invalid[$v]=$true;continue}
   if(!$ledger.ContainsKey($v)){$ledger[$v]=@{}}
   if(!$ledger[$v].ContainsKey($id)){$ledger[$v][$id]=[pscustomobject]@{Id=$id;Name=$a.Attacker;Damage=0}}
   $ledger[$v][$id].Damage += $a.Effective
   continue
 }
 if($l -match '"(?<a>[^"<]+)<(?<aid>\d+)><[^>]*><(?<at>[^>]*)>" killed "(?<v>[^"<]+)<(?<vid>\d+)><[^>]*><(?<vt>[^>]*)>" with "(?<w>[^"]+)"'){
   $m=$Matches;$v=$m.vid;$killer=$m.aid
   $enemy=$killer -ne $v -and $m.at -in 'CT','TERRORIST' -and $m.vt -in 'CT','TERRORIST' -and $m.at -ne $m.vt
   $kills += [pscustomobject]@{Round=$round;Line=$line;Killer=$m.a;Victim=$m.v;Enemy=$enemy}
   if($enemy -and !$invalid.ContainsKey($v) -and !$invalid.ContainsKey($killer) -and !$dead.ContainsKey($v) -and $ledger.ContainsKey($v)){
      foreach($x in $ledger[$v].Values){
        if($x.Id -ne $killer -and !$invalid.ContainsKey($x.Id) -and $x.Damage -ge $AssistThreshold){
          $candidates += [pscustomobject]@{Round=$round;KillLine=$line;Assistant=$x.Name;AssistantId=$x.Id;Killer=$m.a;Victim=$m.v;Damage=$x.Damage}
        }
      }
   }
   $ledger.Remove($v);$dead[$v]=$true
 }
}
$eligible=@($damage.Attacks|Where-Object {$_.ActiveRound -and $_.Round -in $rounds -and $_.Kind -eq 'enemy'})
$assists=@($candidates|Where-Object {$_.Round -in $rounds})
$players=@($eligible|Group-Object Attacker|ForEach-Object {
 $unknown=@($_.Group|Where-Object {$null -eq $_.Effective}).Count
 [pscustomobject]@{Player=$_.Name;EnemyDamage=if(!$unknown){($_.Group|Measure-Object Effective -Sum).Sum}else{$null};CompletedRoundCount=$rounds.Count;Assists=0}
})
# Match player names outside nested pipeline scope.
foreach($p in $players){$p.Assists=@($assists|Where-Object {$_.Assistant -eq $p.Player}).Count}
[pscustomobject]@{Policy='Experimental: Game_Commencing then completed rounds; not authoritative tournament phase. All qualifying contributors, no flash assists. Player summary grouped by display name for this bot fixture only.';Threshold=$AssistThreshold;CompletedRounds=$rounds;UnparsedAttacks=$damage.Unparsed;EnemyKills=@($kills|Where-Object {$_.Enemy -and $_.Round -in $rounds}).Count;Assists=$assists;Players=$players}|ConvertTo-Json -Depth 7|Set-Content -LiteralPath $OutputPath -Encoding UTF8
