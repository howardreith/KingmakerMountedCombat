param($Run)
# A Halfling enlarged to Medium on the released mounts (cavalier-plans/small-enlarged.json): a grown Riding Dog, the Horse at its own size, and a grown Horse,
# two sizes larger once the spell ends. Enlarge Person runs out by itself under way; the pair stays and both bodies get off at their own size.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$large = 1 / 0.66
# How deep a drawn boot or shin may lie under the skin while the animal moves: metres in the world, 0.10 on an animal of its own size (0.05 to 0.09 in ten recorded rides on the
# Riding Dog). All of that Dog is drawn 1/0.66 times as large here, and so is the depth. A Halfling who was never enlarged rides the same grown Dog as the control.
function Assert-EnlargedWatch($Watch, [string]$On, [double]$Most) {
    if ($null -eq $Watch -or $Watch.fault -or $Watch.meshFault -or $Watch.frames -lt 8 -or $Watch.meshFrames -lt 1) { throw "The change on $On was measured on $($Watch.frames) frames: $($Watch.fault) $($Watch.meshFault)" }
    if ($null -eq (Get-KmcPlanField $Watch 'framesLegsOnOneSide') -or $Watch.framesLegsOnOneSide -ne 0) { throw "On $On both legs were on one side in $($Watch.framesLegsOnOneSide) frames." }
    foreach ($part in 'shin','boot') { $deep = Get-KmcPlanField $Watch.meshDeepest $part; if ($null -eq $deep -or [double]$deep -gt $Most) { throw "On $On the drawn $part lay $deep m under the skin ($($Watch.meshWorst.$part))." } }
}
foreach ($where in @(@('dog','RidingDog','rider','Large','an enlarged Halfling on a grown Riding Dog'), @('horse','4016c7db400ab721ff125aef9e65e202','second','Large','an enlarged Halfling on the Horse'), @('grown','4016c7db400ab721ff125aef9e65e202','second','Huge','an enlarged Halfling on a grown Horse'))) {
    $key = $where[0]; $mount = $where[1]; $who = $where[2]; $size = $where[3]
    Case $where[4] {
        $foot = Get-BarebackSeat $Run "foot-$key" $who; $pet = [string]$foot.companion.id; $drawn = $foot.companion.viewScale
        if ($foot.mounted -ne $false -or $foot.riderSize -cne 'Medium' -or $foot.riderOriginalSize -cne 'Small' -or $foot.mountControl.visible -ne $true -or $foot.mountControl.enabled -ne $true) { throw "The enlarged Halfling cannot choose Mount: $($foot.riderSize), $($foot.mountControl.reason)" }
        $pair = (Get-KmcPlanRow $Run "on-$key").result.pair
        if ($pair.mount -cne $pet -or $pair.rider -cne $Run.units.$who.id) { throw 'The Mount order attached another pair.' }
        foreach ($step in "seat-$key","back-$key") {
            $row = Get-BarebackSeat $Run $step $who; $grown = $step -clike 'seat-*'
            Assert-SmallSaddle $row $step $mount $(if ($grown) { 'Medium' } else { 'Small' })
            if ($row.pair.id -cne $pair.id -or $row.pair.generation -ne $pair.generation) { throw "$step replaced the pair." }
        }
        Assert-EnlargedWatch (Get-KmcPlanRow $Run "back-$key").result.sinceLast $key $(if ($key -ceq 'dog') { 0.10 * $large } else { 0.10 })
        if ((Get-KmcPlanRow $Run "off-$key").result.dismounted -ne $true) { throw "$key did not dismount by the ordinary control." }
        $landed = Get-BarebackSeat $Run "landed-$key" $who
        if ($landed.mounted -ne $false -or $landed.riderSize -cne 'Small') { throw "After $key the rider is $($landed.riderSize), mounted $($landed.mounted)." }
        foreach ($row in $foot, (Get-BarebackSeat $Run "seat-$key" $who), (Get-BarebackSeat $Run "back-$key" $who), $landed) {
            if ([string]$row.companion.id -cne $pet -or [string]$row.companion.size -cne $size) { throw "On $key the companion is $($row.companion.id), $($row.companion.size)." }
            foreach ($axis in 'x','y','z') {
                if (-not ([Math]::Abs([double]$row.companion.viewScale.$axis - [double]$drawn.$axis) -le 0.01)) { throw "On $key the companion's drawn size changed on $axis." }
                $own = $(if ($row.riderSize -ceq 'Medium') { $large } else { 1 })
                if (-not ([Math]::Abs([Math]::Abs([double]$row.rig.worldScale.$axis) - $own) -le 0.01)) { throw "On $key a $($row.riderSize) Halfling is drawn $($row.rig.worldScale.$axis) times on $axis." }
            }
        }
    }
}
Case 'a Halfling at its own size on the same grown Riding Dog' {
    $before = Get-BarebackSeat $Run 'landed-dog' 'rider'; $row = Get-BarebackSeat $Run 'plain-dog' 'rider'; $pair = (Get-KmcPlanRow $Run 'on-plain').result.pair
    if ([string]$pair.mount -cne [string]$before.companion.id -or [string]$pair.rider -cne [string]$Run.units.rider.id -or [string]$row.companion.id -cne [string]$before.companion.id -or [string]$row.companion.size -cne 'Large') { throw "The control rides $($row.companion.id), $($row.companion.size)." }
    foreach ($axis in 'x','y','z') { if (-not ([Math]::Abs([double]$row.companion.viewScale.$axis - [double]$before.companion.viewScale.$axis) -le 0.01)) { throw "The control's Dog is drawn at another size on $axis." } }
    Assert-SmallSaddle $row 'plain-dog' 'RidingDog' 'Small'
    if ($row.pair.id -cne $pair.id -or $row.pair.generation -ne $pair.generation) { throw 'plain-dog replaced the pair.' }
    Assert-EnlargedWatch (Get-KmcPlanRow $Run 'plain-dog').result.sinceLast 'the control' (0.10 * $large)
    if ((Get-KmcPlanRow $Run 'off-plain').result.dismounted -ne $true) { throw 'The control did not dismount by the ordinary control.' }
}
if ($Run.finish.mounted -ne 0) { throw 'A rider was still mounted at the end.' }
