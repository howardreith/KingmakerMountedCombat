param($Run)
# A Halfling enlarged to Medium on the released mounts (cavalier-plans/small-enlarged.json): a grown Riding Dog, the Horse at its own size, and a grown Horse,
# two sizes larger once the spell ends. Enlarge Person runs out by itself under way; the pair stays and both bodies get off at their own size.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$large = 1 / 0.66
# How deep a drawn boot or shin may lie under the skin while the animal moves: metres in the world, on an animal of any size (0.05 to 0.09 in ten recorded rides on the Riding Dog).
# On the Dog the depth alone is not enough: a boot between the flaps of its saddle is out of sight and hardly in the coat (cav08-plan-small-enlarged-01: 0.0518). There no more
# than a quarter of either boot may be covered, by coat or leather, two centimetres or more. $Dog asks for that; the Horses' boots are measured, not judged by it.
$covered = 0.25
function Assert-EnlargedWatch($Watch, [string]$On, [bool]$Dog = $false) {
    if ($null -eq $Watch) { throw "Nobody looked at the seat on $On while it was ridden." }
    if ($Watch.fault -or $Watch.meshFault -or $Watch.frames -lt 8 -or $Watch.meshFrames -lt 1) { throw "The change on $On was measured on $($Watch.frames) frames: $($Watch.fault) $($Watch.meshFault)" }
    if ($null -eq (Get-KmcPlanField $Watch 'framesLegsOnOneSide') -or $Watch.framesLegsOnOneSide -ne 0) { throw "On $On both legs were on one side in $($Watch.framesLegsOnOneSide) frames." }
    foreach ($part in 'shin','boot') { $deep = Get-KmcPlanField $Watch.meshDeepest $part; if ($null -eq $deep -or -not ([double]$deep -le 0.10)) { throw "On $On the drawn $part lay $deep m under the skin ($($Watch.meshWorst.$part))." } }
    if ($Dog) {
        $cover = Get-KmcPlanField $Watch 'bootCover'; if ($null -eq $cover) { throw "On $On nobody asked whether the boots were covered." }
        if (-not ($cover.frames -ge 1 -and $cover.frames -eq $Watch.meshFrames)) { throw "On $On nobody asked whether the boots were covered in every look ($($cover.frames) of $($Watch.meshFrames))." }
        $least = @{}; foreach ($part in 'leather','coat','leftPoints','rightPoints') { $least[$part] = Get-KmcPlanField $cover $part; if ($null -eq $least[$part]) { throw "On $On nobody wrote down what the boots were asked against: no $part." } }
        if (-not ([int]$least.leather -ge 300 -and [int]$least.coat -ge 1000 -and [int]$least.leftPoints -ge 40 -and [int]$least.rightPoints -ge 40)) { throw "On $On a look had only $($least.leather) faces of a saddle, $($least.coat) of a coat, $($least.leftPoints) and $($least.rightPoints) points of the boots." }
        foreach ($side in 'left','right') { $share = Get-KmcPlanField $cover $side; if ($null -eq $share -or -not ([double]$share -ge 0 -and [double]$share -le $covered)) { throw "On $On the $side boot was covered to $share ($($cover."${side}At"))." } }
    }
}
function Assert-BootsSeen($Row, [string]$Step) {
    $cover = Get-KmcPlanField $Row.seat.riderMesh 'bootCover'; if ($null -eq $cover) { throw "$Step does not say whether the boots are covered." }
    if (-not ([int]$cover.leather -ge 300 -and [int]$cover.coat -ge 1000)) { throw "$Step does not say whether the boots are covered: $($cover.leather) faces of a saddle, $($cover.coat) of a coat." }
    foreach ($side in 'left','right') { $boot = Get-KmcPlanField $cover $side; if ($null -eq $boot -or -not ([int]$boot.points -ge 40) -or $null -eq $boot.covered -or -not ([int]$boot.covered -ge 0 -and [int]$boot.covered -le $covered * [int]$boot.points)) { throw "$Step has its $side boot covered: $($boot.covered) of $($boot.points) points, $($boot.deepest) m." } }
}
# Both legs are judged from the live saddle, in every frame: another reference is another measurement.
function Assert-EnlargedLegs($Row, [string]$Step, [string]$From) { if ([string](Get-KmcPlanField $Row.seat 'legsFrom') -cne $From) { throw "$Step judges the legs from the $(Get-KmcPlanField $Row.seat 'legsFrom'), not from the $From." } }
Case 'a Halfling never enlarged on the grown Riding Dog' {
    $own = Get-BarebackSeat $Run 'own-dog' 'rider'; $pair = (Get-KmcPlanRow $Run 'on-plain').result.pair; $pet = [string]$own.companion.id
    if ($own.mounted -ne $false -or $own.riderSize -cne 'Small' -or [string]$own.companion.size -cne 'Medium') { throw "Before it grows the Dog is $($own.companion.size), the rider $($own.riderSize)." }
    if ([string]$pair.mount -cne $pet -or [string]$pair.rider -cne [string]$Run.units.rider.id) { throw 'The control attached another pair.' }
    foreach ($step in 'seat-plain','plain-dog') {
        $row = Get-BarebackSeat $Run $step 'rider'; Assert-EnlargedLegs $row $step 'saddle of the Riding Dog'
        if ($row.pair.id -cne $pair.id -or $row.pair.generation -ne $pair.generation) { throw "$step replaced the pair." }
        if ([string]$row.companion.id -cne $pet -or [string]$row.companion.size -cne 'Large') { throw "The control rides $($row.companion.id), $($row.companion.size)." }
        foreach ($axis in 'x','y','z') { $times = [double]$row.companion.viewScale.$axis / [double]$own.companion.viewScale.$axis
            if (-not ([Math]::Abs($times - $large) -le 0.01)) { throw "At $step the grown Dog is drawn $([Math]::Round($times, 3)) times its own size on $axis." } }
        Assert-SmallSaddle $row $step 'RidingDog' 'Small'; Assert-BootsSeen $row $step
    }
    Assert-EnlargedWatch (Get-KmcPlanRow $Run 'plain-dog').result.sinceLast 'the control' $true
    if ((Get-KmcPlanRow $Run 'off-plain').result.dismounted -ne $true) { throw 'The control did not dismount by the ordinary control.' }
}
foreach ($where in @(@('dog','RidingDog','rider','Large','an enlarged Halfling on a grown Riding Dog'), @('horse','4016c7db400ab721ff125aef9e65e202','second','Large','an enlarged Halfling on the Horse'), @('grown','4016c7db400ab721ff125aef9e65e202','second','Huge','an enlarged Halfling on a grown Horse'))) {
    $key = $where[0]; $mount = $where[1]; $who = $where[2]; $size = $where[3]
    Case $where[4] {
        $foot = Get-BarebackSeat $Run "foot-$key" $who; $pet = [string]$foot.companion.id; $drawn = $foot.companion.viewScale
        if ($foot.mounted -ne $false -or $foot.riderSize -cne 'Medium' -or $foot.riderOriginalSize -cne 'Small' -or $foot.mountControl.visible -ne $true -or $foot.mountControl.enabled -ne $true) { throw "The enlarged Halfling cannot choose Mount: $($foot.riderSize), $($foot.mountControl.reason)" }
        $pair = (Get-KmcPlanRow $Run "on-$key").result.pair
        if ($pair.mount -cne $pet -or $pair.rider -cne $Run.units.$who.id) { throw 'The Mount order attached another pair.' }
        if ($key -ceq 'dog') { $control = Get-BarebackSeat $Run 'plain-dog' 'rider'; if ([string]$control.companion.id -cne $pet) { throw 'The control rode another Dog.' }
            foreach ($axis in 'x','y','z') { if (-not ([Math]::Abs([double]$drawn.$axis - [double]$control.companion.viewScale.$axis) -le 0.01)) { throw "The control's Dog was drawn at another size on $axis." } } }
        foreach ($step in "seat-$key","back-$key") {
            $row = Get-BarebackSeat $Run $step $who; $grown = $step -clike 'seat-*'; Assert-EnlargedLegs $row $step $(if ($key -ceq 'dog') { 'saddle of the Riding Dog' } else { 'saddle of the Horse' })
            Assert-SmallSaddle $row $step $mount $(if ($grown) { 'Medium' } else { 'Small' }); if ($key -ceq 'dog') { Assert-BootsSeen $row $step }
            if ($row.pair.id -cne $pair.id -or $row.pair.generation -ne $pair.generation) { throw "$step replaced the pair." }
        }
        Assert-EnlargedWatch (Get-KmcPlanRow $Run "back-$key").result.sinceLast $key ($key -ceq 'dog')
        if ($key -ceq 'dog') { $during = Get-KmcPlanField (Get-KmcPlanRow $Run 'back-dog').result.sinceLast 'framesResizing'
            if ($null -eq $during -or -not ([int]$during -ge 10)) { throw "The change of size on the Dog was looked at in $([int]$during) frames only; every one of them is wanted." } }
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
