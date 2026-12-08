$ErrorActionPreference='Stop'
$f=Join-Path (Split-Path $PSScriptRoot -Parent) 'fixtures'
$c=Get-Content "$f/economy-catalog.json" -Raw|ConvertFrom-Json
if($c.Items.Count -ne 32 -or @($c.Items.Id|Sort-Object -Unique).Count -ne 32){throw 'Catalogue cardinality'}
$prices=@{};foreach($p in $c.Items){$prices[$p.Item]=$p.DefaultPrice}
foreach($p in $c.SeparatelyObserved){$prices[$p.Item]=$p.Cost}
$prices['vesthelm']=$prices['assaultsuit'];$prices['elites']=$prices['elite']
$pending=@{};$count=0;$paid=0;$zero=0;$total=0
foreach($l in Get-Content "$f/economy-buy-boundary.txt"){
 if($l -match '^alias tick=(\d+) uid=(\d+) item=(\S+) depth=1$'){
  $k=$Matches[2];if($pending.ContainsKey($k)){throw 'Overlapping alias'}
  $pending[$k]=@($Matches[1],$Matches[3]);continue
 }
 if($l -notmatch '^buy seq=(\d+) tick=(\d+) uid=(\d+) item=(\S+) before=(\d+) after=(\d+) delta=(-?\d+) result=(\d+)$'){throw "Unrecognized record: $l"}
 $m=$Matches;$count++;$k=$m[3];$cost=[int]$m[7]
 if([int]$m[1] -ne $count -or !$pending.ContainsKey($k) -or $pending[$k][0] -ne $m[2] -or $pending[$k][1] -ne $m[4]){throw 'Sequence or alias mismatch'}
 $pending.Remove($k)
 if([int]$m[5]-[int]$m[6] -ne $cost){throw 'Balance mismatch'}
 if($cost -gt 0 -and $m[8] -eq '0'){
  $paid++;$total+=$cost
  if(!$prices.ContainsKey($m[4]) -or $prices[$m[4]] -ne $cost){throw "Unexpected debit: $l"}
 }elseif($cost -eq 0 -and $m[8] -eq '1'){$zero++}else{throw "Unexpected result: $l"}
}
if($pending.Count -or $count -ne 35 -or $paid -ne 17 -or $zero -ne 18){throw 'Fixture totals'}
"PASS: 32 default prices; 35 buy boundaries; 17 paid; 18 zero-debit; total debit $total"
