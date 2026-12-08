param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=[IO.Path]::GetTempFileName()
$log=[IO.Path]::GetTempFileName()
try {
 & "$PSScriptRoot\analyze-combat.ps1" -LogPath "$root\fixtures\original-bot-combat\combat-log-snapshot.log" -OutputPath $out
 $r=Get-Content $out -Raw|ConvertFrom-Json
 if($r.CompletedRounds.Count -ne 22 -or $r.EnemyKills -ne 55 -or $r.Assists.Count -ne 14 -or $r.UnparsedAttacks -ne 0){throw 'Original fixture counts differ'}
 if(($r.Players|Measure-Object EnemyDamage -Sum).Sum -ne 6736){throw 'Original fixture damage differs'}
 foreach($expected in @(@('Victor',2103,6),@('Zane',1736,2),@('Joe',1574,1),@('Dan',1323,5))){
   $p=@($r.Players|Where-Object {$_.Player -eq $expected[0]})
   if($p.Count -ne 1 -or $p[0].EnemyDamage -ne $expected[1] -or $p[0].Assists -ne $expected[2]){throw "Player regression: $($expected[0])"}
 }
 # Construct synthetic cases, not captured gameplay.
 $lines=New-Object 'System.Collections.Generic.List[string]'
 function Add-Line([string]$body){$lines.Add('L 12/08/2026 - 12:00:00: '+$body)}
 function Hit([string]$a,[string]$v,[int]$d,[int]$h){Add-Line ('"{0}" attacked "{1}" with "ak47" (damage "{2}") (damage_armor "0") (health "{3}") (armor "0") (hitgroup "chest")' -f $a,$v,$d,$h)}
 function Add-Kill([string]$a,[string]$v){Add-Line ('"{0}" killed "{1}" with "ak47"' -f $a,$v)}
 $a='Alpha<1><BOT><TERRORIST>';$b='Bravo<2><BOT><TERRORIST>';$c='Charlie<3><BOT><CT>';$e='Echo<4><BOT><CT>'
 # Warmup contribution excluded.
 Add-Line 'World triggered "Round_Start"';Hit $a $c 40 60;Hit $b $c 60 0;Add-Kill $b $c;Add-Line 'World triggered "Round_End"'
 Add-Line 'World triggered "Game_Commencing"'
 # Exact threshold qualifies, killer excluded, friendly/self damage excluded.
 Add-Line 'World triggered "Round_Start"';Hit $a $c 20 80;Hit $a $c 20 60;Hit $c $c 10 50;Hit $e $c 10 40;Hit $b $c 80 0;Add-Kill $b $c;Add-Line 'World triggered "Round_End"'
 # Below threshold and no carry-over.
 Add-Line 'World triggered "Round_Start"';Hit $a $c 39 61;Hit $b $c 61 0;Add-Kill $b $c;Add-Line 'World triggered "Round_End"'
 # Team transition invalidates prior contribution.
 Add-Line 'World triggered "Round_Start"';Hit $a $c 50 50;Add-Line ('"{0}" joined team "CT"' -f $a);Hit $b $c 50 0;Add-Kill $b $c;Add-Line 'World triggered "Round_End"'
 # Unfinished round is not eligible.
 Add-Line 'World triggered "Round_Start"';Hit $a $c 60 40;Hit $b $c 40 0;Add-Kill $b $c
 $lines|Set-Content $log -Encoding ASCII
 & "$PSScriptRoot\analyze-combat.ps1" -LogPath $log -OutputPath $out
 $r=Get-Content $out -Raw|ConvertFrom-Json
 if($r.CompletedRounds.Count -ne 3 -or $r.EnemyKills -ne 3 -or $r.Assists.Count -ne 1 -or $r.Assists[0].Damage -ne 40 -or $r.Assists[0].Assistant -ne 'Alpha'){throw 'Synthetic assist boundary regression'}
 'PASS: original fixture 14 assists, 55 eligible kills, 6736 enemy HP; synthetic threshold, warmup, round reset, friendly/self exclusion, transition and incomplete round cases'
} finally {Remove-Item $out,$log}
