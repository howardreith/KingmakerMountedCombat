param($Run)
# A Smilodon in full plate uses its own Pounce in its rider's charge: the same strikes and the same payment as without armor (chosen-pounce, pounce-cases), and the drawn plate through it.
. (Join-Path $PSScriptRoot '../MountedPounceChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
# Written here apart from the product: the kind of animal, the suit, its look and the room a rider needs on a Smilodon.
$cat = '8a6986e17799d7d4b90f0c158b31c5b9'; $plate = '9ed54d2df18439da00c29efdca719e9a'; $room = 0.65
function Stands([string]$Id) {
    $r = Bard $Id; $d = $r.drawn; One $d 'Heavy/Plate' $Id; Whom $d $Run.units.riderMount $cat $plate $Id; Lies $r $Id; Same 'Large' $d.size "$Id, its size"; Same $true $d.saddle.own "$Id, a saddle"
    if ([Math]::Abs([double]$d.open - $room) -gt 0.006) { throw "$Id`: the opening on the back is $($d.open) wide, not $room." }; foreach ($f in 'parts','renderers') { Same 1 $r.service.$f "$Id, armors in the whole game" }; Apart $r $Id
}
# One charge: the animal in plate, a rider of this size on it, the five blows and the one, each paid once by its own unit, after a real ride and at a foe that lives.
function Pounced([string]$Step, [string]$RiderSize) {
    foreach ($when in $true, $false) { Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step 'rider' -Before:$when).size $RiderSize "$Step, the rider's size"; Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step 'riderMount' -Before:$when).size 'Large' "$Step, the Smilodon's size" }
    $row = (Get-KmcPlanRow $Run $Step).result; Assert-KmcPlanEqual $row.mountPounce $true "$Step, the Smilodon has Pounce"
    Assert-PounceCharge $Run $Step $PounceSmilodon $true $true; Assert-KmcPlanEqual @(Assert-KmcPlanChargePaid $Run $Step).Count 1 "$Step, the rider's blows"
    $before = Get-KmcPlanState $Run $Step 'riderMount' -Before; $after = Get-KmcPlanState $Run $Step 'riderMount'; $metres = [Math]::Sqrt([Math]::Pow($after.at[0] - $before.at[0], 2) + [Math]::Pow($after.at[2] - $before.at[2], 2))
    if ($metres -le 3) { throw "The Smilodon moved only $metres m in $Step." }; Assert-KmcPlanEqual $before.actions[0] 0 "$Step, the mount's Standard action before"
    # Paid once for five blows: the game's own plan and payment of that one command are bound by the generic reader; here, that no second command of the mount struck.
    $orders = @(Get-PounceSwings $Run $Step 'riderMount' | ForEach-Object { $_.order } | Sort-Object -Unique); Assert-KmcPlanEqual $orders.Count 1 "$Step, the commands by which the mount struck"; Assert-KmcPlanEqual $orders[0] $row.alsoOrder "$Step, the mount's command"
}
Case 'in real time a Smilodon in plate bites once and claws four times, and its rider strikes once' { Pounced 'charge-own' 'Small' }
Case 'the same with a rider whom Enlarge Person has made larger in the saddle' {
    Pounced 'charge-tall' 'Medium'; $pair = (Bard 'mount').pair; Assert-KmcPlanEqual $pair.mount $Run.units.riderMount.id 'the mounted companion'; Assert-KmcPlanEqual $pair.rider $Run.units.rider.id 'the mounted rider'
}
Case 'in turns both pay once, on the rider''s own turn' {
    Assert-PounceInitiative $Run 'charge-turns' $false; Pounced 'charge-turns' 'Medium'; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'charge-turns' 'riderMount').actions[0] 6 'the mount''s Standard action after Pounce'
    $turn = @(@(Get-PounceSwings $Run 'charge-turns' 'rider')[0].turn); if ($turn.Count -ne 3 -or $turn[1] -cne 'rider') { throw 'The rider did not charge on their own turn.' }
    foreach ($hit in @(Get-PounceSwings $Run 'charge-turns' 'riderMount')) { if ((@($hit.turn) -join '|') -cne ($turn -join '|')) { throw 'The mount struck outside the turn of the charge.' } }
}
Case 'on the next turn both have their actions back and the rider strikes again' {
    foreach ($unit in 'rider','riderMount') { $now = Get-KmcPlanState $Run 'strike-next' $unit -Before; foreach ($i in 0,1) { Assert-KmcPlanEqual $now.actions[$i] 0 "$unit, action $i on the next turn" } }
    Assert-PounceTurns $Run 'charge-turns' 'strike-next'; $next = @(Get-PounceSwings $Run 'strike-next' 'rider'); if ($next.Count -lt 1 -or $next[0].to -cne 't-turns' -or $next[0].charge -ne $false) { throw 'The rider did not strike by an ordinary order on the next turn.' }
}
Case 'the plate stays whole, on the animal and out of the rider through all of it' {
    foreach ($t in 'own','tall','turns') { foreach ($id in "watch-$t", "after-$t") { Stands $id }; Moves "after-$t" @('riderBlow','mountBlow','charge') "the Smilodon at the charge '$t'"; Same (Bard 'watch-own').drawn.mesh (Bard "after-$t").drawn.mesh "after-$t, the same armor all the way" }
    None (Bard 'draw-off').drawn 'draw-off'; $s = (Bard 'draw-off').service; foreach ($f in 'parts','renderers') { Same 0 $s.$f "draw-off, $f in the whole game" }; Same 0 $s.refusals 'armors refused'
}
