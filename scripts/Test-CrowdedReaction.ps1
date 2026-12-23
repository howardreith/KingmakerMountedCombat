# Distinct from the ordinary-only plan. Exercise the simultaneous ordinary and reaction paths.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/CrowdedReaction.ps1')
function New-CrowdedReactionControl {
    [pscustomobject]@{ steps=@(@{id='move'});events=@(
        @{n=1; step='move'; k='aoo'; unit='foe'; to='rider'; left=1}
        @{n=2; step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='start'; command=23}
        @{n=3; step='move'; k='weapon'; by='foe'; attack=14; weapon='Gore'}
        @{n=4; step='move'; k='roll'; by='foe'; to='rider'; id=15; attack=14; result='Miss'}
        @{n=5; step='move'; k='attack'; by='foe'; to='rider'; order=23; id=14; roll=15; weapon='Gore'; opportunity=$true; standing=@{foe=@(2,0,0,0,0,0)}}
        @{n=6; step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='act'; command=23; result='Success'}
        @{n=7; step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='end'; command=23; result='Success'}
        @{n=8; step='move'; k='attack'; by='rider'; to='other'; order=24; id=19; roll=17; weapon='Sword'; opportunity=$false}
        @{n=9; step='move'; k='attack'; by='horse'; to='other'; order=25; id=20; roll=18; weapon='Bite'; opportunity=$false}
    ) } | ConvertTo-Json -Depth 10 | ConvertFrom-Json
}
$answered = Get-KmcCrowdedReaction (New-CrowdedReactionControl) move foe rider
if ($answered.rule -ne 14 -or $answered.remaining -ne 0 -or $answered.result -cne 'Miss') { throw 'Wrong reaction.' }
$count = 0
foreach ($change in @(
    { $e[0].unit='horse' }, { $e[0].to='horse' }, { $e[0].left=0 }, { $e[1].command=24 },
    { $e[2].attack=19 }, { $e[2].weapon='Bite' }, { $e[3].attack=19 },
    { $e[3].id=17 }, { $e[3].to='other' }, { $e[4].opportunity=$false }, { $e[4].by='rider' },
    { $e[4].standing.foe[5]=1 }, { $e[4].standing.foe[5]=$null }, { $e[5].phase='start' },
    { $e[6].result='Interrupt' }, { $e[7].order=23 }, { $e[4].n=1 }, { $e[6].step='other' },
    { $sample.events += $e[0] }
)) {
    $sample = New-CrowdedReactionControl
    $e = $sample.events
    & $change
    try { [void](Get-KmcCrowdedReaction $sample move foe rider) } catch { $count++; continue }
    throw "False positive for $change"
}
Write-Output "PASS one resolved opportunity, ordinary rider and horse kept separate, $count negatives."
