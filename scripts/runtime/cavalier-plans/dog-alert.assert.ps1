param($Run)
# A Halfling on the Riding Dog while it looks round on the alert (cavalier-plans/dog-alert.json). No boot may lie to more than a quarter two centimetres or deeper in coat or leather, in no
# look at all: the worst frame is judged, never a mean. A record in which the Dog never looked round, or in which that stretch was not seen whole, says nothing and is refused.
. (Join-Path $PSScriptRoot '../BarebackSeatChecks.ps1')
$covered = 0.25; $large = 1 / 0.66
# Each look: step, frame, the Dog's clip and its time, covered points and all points of the left and of the right boot.
function Assert-BootLooks($Watch, [string]$On, [bool]$Alert) {
    if ($null -eq $Watch) { throw "Nobody looked at the seat $On." }
    if ($Watch.fault -or $Watch.meshFault -or $Watch.frames -lt 8 -or $Watch.meshFrames -lt 8) { throw "The seat $On was measured on $($Watch.frames) frames: $($Watch.fault) $($Watch.meshFault)" }
    if ($Alert -and [int]$Watch.moving -ne 0) { throw "The Dog moved in $($Watch.moving) looks $On while it should have stood." }
    if ($null -eq (Get-KmcPlanField $Watch 'framesLegsOnOneSide') -or $Watch.framesLegsOnOneSide -ne 0) { throw "Both legs $On were on one side in $($Watch.framesLegsOnOneSide) frames." }
    $cover = Get-KmcPlanField $Watch 'bootCover'; if ($null -eq $cover) { throw "Nobody asked $On whether the boots were covered." }
    if (-not ([int]$cover.leather -ge 300 -and [int]$cover.coat -ge 1000)) { throw "A look $On had only $($cover.leather) faces of a saddle and $($cover.coat) of a coat." }
    $looks = @(Get-KmcPlanField $cover 'byFrame'); $lost = Get-KmcPlanField $cover 'byFrameLost'
    if ($null -eq $lost -or $lost -ne 0 -or $looks.Count -ne $cover.frames -or $cover.frames -ne $Watch.meshFrames -or $Watch.frames -ne $Watch.meshFrames) { throw "Of $($Watch.meshFrames) looks $On only $($looks.Count) were written down." }
    $worst = 0.0; $run = @(); $whole = 0; $last = -1.0; $frame = 0
    foreach ($look in $looks) {
        if (@($look).Count -ne 8 -or -not ([int]$look[5] -ge 40 -and [int]$look[7] -ge 40 -and [int]$look[4] -ge 0 -and [int]$look[6] -ge 0)) { throw "A look $On asked too few points of a boot: $($look -join ', ')." }
        foreach ($side in @('left', 4), @('right', 6)) { $share = [int]$look[$side[1]] / [double]$look[$side[1] + 1]; $worst = [Math]::Max($worst, $share)
            if (-not ($share -le $covered)) { throw "The $($side[0]) boot $On was covered to $([Math]::Round($share, 3)) at $($look[0])@$($look[1]), $($look[2]) $($look[3])." } }
        # One pass of the clip while the Dog stands: its time only grows, and no drawn frame of it is missing. Whole is one seen from before the twist, which lies between 0.2 and
        # 0.8 seconds, until after it, with at least five looks in between.
        $time = [double]$look[3]; if ([string]$look[2] -cne '_alert' -or [string]$look[0] -cnotlike 'stand-*') { $run = @(); $last = -1.0; continue }
        if ($time -lt $last -or [int]$look[1] -ne $frame + 1) { $run = @() }; $last = $time; $frame = [int]$look[1]; $run += $time
        if ($run[0] -le 0.2 -and $time -ge 0.9 -and @($run | Where-Object { $_ -ge 0.2 -and $_ -le 0.9 }).Count -ge 5) { $whole++; $run = @(9.0) }
    }
    foreach ($side in 'left','right') { if (-not ([double]$cover.$side -le $covered)) { throw "The $side boot $On was covered to $($cover.$side) ($($cover."${side}At"))." } }
    if ($Alert -and $whole -lt 1) { throw "The Dog was not seen looking round on the alert $On, not once from beginning to end: $(@($looks | Where-Object { [string]$_[2] -ceq '_alert' }).Count) looks in that clip." }
}
function Assert-BootsNow($Row, [string]$Step) {
    $cover = Get-KmcPlanField $Row.seat.riderMesh 'bootCover'; if ($null -eq $cover -or -not ([int]$cover.leather -ge 300 -and [int]$cover.coat -ge 1000)) { throw "$Step does not say whether the boots are covered." }
    foreach ($side in 'left','right') { $boot = Get-KmcPlanField $cover $side; if ($null -eq $boot -or -not ([int]$boot.points -ge 40) -or $null -eq $boot.covered -or -not ([int]$boot.covered -ge 0 -and [int]$boot.covered -le $covered * [int]$boot.points)) { throw "$Step has its $side boot covered: $($boot.covered) of $($boot.points) points." } }
}
$ordinary = Get-BarebackSeat $Run 'foot-own' 'rider'
foreach ($where in @(@('own','Small','Medium',1.0,'a Halfling on the Riding Dog on the alert'), @('both','Medium','Large',$large,'an enlarged Halfling on a grown Riding Dog on the alert'))) {
    $key = $where[0]
    Case $where[4] {
        $foot = Get-BarebackSeat $Run "foot-$key" 'rider'; $pet = [string]$ordinary.companion.id; $pair = (Get-KmcPlanRow $Run "on-$key").result.pair
        if ($foot.mounted -ne $false) { throw "The rider of $key is mounted on foot." }
        if ([string]$pair.mount -cne $pet -or [string]$pair.rider -cne [string]$Run.units.rider.id) { throw 'The Mount order attached another pair.' }
        foreach ($step in "seat-$key","stood-$key","rode-$key") {
            $row = Get-BarebackSeat $Run $step 'rider'; if ([string](Get-KmcPlanField $row.seat 'legsFrom') -cne 'saddle of the Riding Dog') { throw "$step judges the legs from the $(Get-KmcPlanField $row.seat 'legsFrom')." }
            if ($row.pair.id -cne $pair.id -or $row.pair.generation -ne $pair.generation) { throw "$step replaced the pair." }
            if ([string]$row.companion.id -cne $pet -or [string]$row.companion.size -cne $where[2]) { throw "$step rides $($row.companion.id), $($row.companion.size)." }
            foreach ($axis in 'x','y','z') { $times = [double]$row.companion.viewScale.$axis / [double]$ordinary.companion.viewScale.$axis; if (-not ([Math]::Abs($times - $where[3]) -le 0.01)) { throw "At $step the Dog is drawn $([Math]::Round($times, 3)) times its own size on $axis." } }
            Assert-SmallSaddle $row $step 'RidingDog' $where[1]; Assert-BootsNow $row $step
        }
        Assert-BootLooks (Get-KmcPlanRow $Run "stood-$key").result.sinceLast "at rest, $key," $true
        $rode = (Get-KmcPlanRow $Run "rode-$key").result.sinceLast; Assert-BootLooks $rode "under way, $key," $false
        if (-not ([int]$rode.moving -ge 5)) { throw "The Dog of $key was seen moving in $($rode.moving) looks only." }
        if ((Get-KmcPlanRow $Run "off-$key").result.dismounted -ne $true) { throw "$key did not dismount by the ordinary control." }
    }
}
if ($Run.finish.mounted -ne 0) { throw 'A rider was still mounted at the end.' }
