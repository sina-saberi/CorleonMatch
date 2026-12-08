$ErrorActionPreference='Stop'
$f=Join-Path (Split-Path $PSScriptRoot -Parent) 'fixtures/economy-reward.txt'
$l=Get-Content $f
foreach($uid in 2,5){$actual=@(foreach($line in $l){if($line -match "^balance tick=\d+ uid=$uid team=2 known=\d+ before=\d+ after=(\d+)$"){[int]$Matches[1]}});if(($actual -join ',') -ne '800,2200,4100,6500,9400,12800,16000'){throw 'Loss streak or cap mismatch'}}
foreach($uid in 3,4){$actual=@(foreach($line in $l){if($line -match "^balance tick=\d+ uid=$uid team=3 known=\d+ before=\d+ after=(\d+)$"){[int]$Matches[1]}});if(($actual -join ',') -ne '800,2300,4300'){throw 'Post-switch loss mismatch'}}
if(@($l|Select-String '^force ').Count -ne 9){throw 'Forced outcome count'}
'PASS: six consecutive losses; 16000 cap; post-switch loss observations; nine forced outcomes'
