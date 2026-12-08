param(
    [Parameter(Mandatory=$true)][string]$LogPath,
    [Parameter(Mandatory=$true)][string]$OutputPath
)
$ErrorActionPreference='Stop'
$hp=@{}; $armor=@{}; $round=0; $line=0
$rows=@(); $unparsed=0; $active=$false
foreach($l in Get-Content -LiteralPath $LogPath){
    $line++
    if($l -match 'World triggered "Round_Start"'){$round++;$hp=@{};$armor=@{};$active=$true}
    if($l -match 'World triggered "(Round_End|Game_Commencing)"'){$active=$false}
    if($l -match ' (connected|disconnected|joined team)'){
        if($l -match '"[^"<]+<(?<id>\d+)><[^>]*><[^>]*>"'){$hp.Remove($Matches.id);$armor.Remove($Matches.id)}
    }
    if($l -notmatch ' attacked '){continue}
    if($l -notmatch '"(?<a>[^"<]+)<(?<aid>\d+)><[^>]*><(?<at>[^>]*)>" attacked "(?<v>[^"<]+)<(?<vid>\d+)><[^>]*><(?<vt>[^>]*)>" with "(?<w>[^"]+)" \(damage "(?<d>\d+)"\) \(damage_armor "(?<da>\d+)"\) \(health "(?<h>\d+)"\) \(armor "(?<ar>\d+)"\)'){$unparsed++;continue}
    $m=$Matches;$id=$m.vid;$d=[int]$m.d;$h=[int]$m.h;$ar=[int]$m.ar
    $before=if($hp.ContainsKey($id)){$hp[$id]}elseif($active){100}else{$null}
    $effective=if($null -ne $before -and $h -eq [Math]::Max(0,$before-$d)){$before-$h}else{$null}
    $al=if($armor.ContainsKey($id) -and $armor[$id] -ge $ar){$armor[$id]-$ar}else{$null}
    $kind=if($m.aid -eq $id){'self'}elseif($m.at -notin 'CT','TERRORIST' -or $m.vt -notin 'CT','TERRORIST'){'unknown'}elseif($m.at -eq $m.vt){'friendly'}else{'enemy'}
    $rows += [pscustomobject]@{Line=$line;Round=$round;ActiveRound=$active;Attacker=$m.a;AttackerId=$m.aid;Victim=$m.v;VictimId=$id;Kind=$kind;Weapon=$m.w;Raw=$d;Before=$before;After=$h;Effective=$effective;Overkill=if($null -ne $effective){$d-$effective}else{$null};ReportedArmor=[int]$m.da;ObservedArmorLoss=$al;ArmorAfter=$ar}
    $hp[$id]=$h;$armor[$id]=$ar
}
$result=[pscustomobject]@{Unparsed=$unparsed;Attacks=@($rows);UnknownEffective=@($rows|Where-Object {$null -eq $_.Effective}).Count}
$result|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $OutputPath -Encoding UTF8
