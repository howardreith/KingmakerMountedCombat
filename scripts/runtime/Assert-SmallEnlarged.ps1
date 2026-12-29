param($Run)
# A Halfling enlarged to Medium on the released mounts (cavalier-plans/small-enlarged.json): a grown Riding Dog, the Horse at its own size, and a grown Horse,
# two sizes larger once the spell ends. Enlarge Person runs out by itself under way; the pair stays and both bodies get off at their own size.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$large = 1 / 0.66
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
        $w = (Get-KmcPlanRow $Run "back-$key").result.sinceLast
        if ($null -eq $w -or $w.fault -or $w.meshFault -or $w.frames -lt 8 -or $w.meshFrames -lt 1) { throw "The change on $key was measured on $($w.frames) frames: $($w.fault) $($w.meshFault)" }
        if ($null -eq (Get-KmcPlanField $w 'framesLegsOnOneSide') -or $w.framesLegsOnOneSide -ne 0) { throw "On $key both legs were on one side in $($w.framesLegsOnOneSide) frames." }
        foreach ($part in 'shin','boot') { if ([double](Get-KmcPlanField $w.meshDeepest $part) -gt 0.10) { throw "On $key the drawn $part lay $($w.meshDeepest.$part) m under the skin ($($w.meshWorst.$part))." } }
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
if ($Run.finish.mounted -ne 0) { throw 'A rider was still mounted at the end.' }
