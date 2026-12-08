$ErrorActionPreference='Stop'
$f=Join-Path (Split-Path $PSScriptRoot -Parent) 'fixtures'
$lines=Get-Content "$f/economy-edge.txt"
$pending=@{};$counts=@{};$total=0;$seq=0;$deaths=@();$balances=@();$rounds=@()
foreach($l in $lines){
 if($l -match '^alias tick=(\d+) uid=(\d+) item=(\S+) depth=1$'){
  $k=$Matches[2];if($pending.ContainsKey($k)){throw 'Overlapping alias'};$pending[$k]=@($Matches[1],$Matches[3]);continue
 }
 if($l -match '^buy seq=(\d+) tick=(\d+) uid=(\d+) item=(\S+) before=(\d+) after=(\d+) delta=(-?\d+) result=(\d+)$'){
  $m=$Matches;$seq++;$k=$m[3];$cost=[int]$m[7];$code=$m[8]
  if([int]$m[1] -ne $seq -or !$pending.ContainsKey($k) -or $pending[$k][0] -ne $m[2] -or $pending[$k][1] -ne $m[4]){throw 'Sequence or alias mismatch'}
  $pending.Remove($k)
  if([int]$m[5]-[int]$m[6] -ne $cost -or ($code -eq '0' -and $cost -le 0) -or ($code -ne '0' -and $cost -ne 0)){throw 'Unexpected debit'}
  $counts[$code]=1+[int]$counts[$code];$total+=$cost;continue
 }
 if($l -match '^death tick=(\d+) attacker=(\d+) victim=(\d+)$'){$deaths+= [pscustomobject]@{Tick=[int]$Matches[1];Uid=[int]$Matches[2]};continue}
 if($l -match '^balance tick=(\d+) uid=(\d+) team=(\d+) known=(\d+) before=(\d+) after=(\d+)$'){$balances+= [pscustomobject]@{Tick=[int]$Matches[1];Uid=[int]$Matches[2];Team=[int]$Matches[3];Known=[int]$Matches[4];Delta=([int]$Matches[6]-[int]$Matches[5])};continue}
 if($l -match '^round_end tick=(\d+) winner=(\d+) reason=(\d+)$'){$rounds+= [pscustomobject]@{Tick=[int]$Matches[1];Winner=[int]$Matches[2];Reason=[int]$Matches[3]};continue}
 throw "Unrecognized record: $l"
}
if($pending.Count -or $seq -ne 176 -or $total -ne 22150){throw 'Fixture totals'}
foreach($pair in @(@('0',22),@('1',26),@('2',93),@('3',15),@('4',20))){if($counts[$pair[0]] -ne $pair[1]){throw 'Result count mismatch'}}
if($deaths.Count -ne 5){throw 'Death count'}
foreach($d in $deaths){if(@($balances|Where-Object {$_.Tick -eq ($d.Tick+1) -and $_.Uid -eq $d.Uid -and $_.Known -eq 1 -and $_.Delta -eq 300}).Count -ne 1){throw 'Kill reward mismatch'}}
foreach($r in ($rounds|Where-Object {$_.Winner -in 2,3})){
 $rewardTick=if($r.Tick -eq 2166){2556}elseif($r.Tick -eq 3522){3861}else{throw 'Unexpected round'}
 $b=@($balances|Where-Object {$_.Tick -eq $rewardTick -and $_.Known -eq 1})
 if(@($b|Where-Object {$_.Team -eq $r.Winner -and $_.Delta -eq 3250}).Count -ne 2 -or @($b|Where-Object {$_.Team -ne $r.Winner -and $_.Delta -eq 1400}).Count -ne 2){throw 'Round reward mismatch'}
}
if(@($rounds|Where-Object {$_.Winner -in 2,3}).Count -ne 2){throw 'Round count'}
'PASS: 176 buy calls; 22150 debit; five kill rewards; two round reward groups'
