param($Run)
# The riders nobody had seated (KI11B3, docs/evidence/known-issues-2/rider-fit.md): bearboar-*-halforc, bearboar-wolf-tall and bearboar-leopard-tall. Read after the shared reader of
# the plan, which judges each seat: that every seat carries exactly the body the plan had made, by race, sex, hand and preset; that one companion and the pair of the last Mount
# order are looked at throughout, and that this companion is the one released; and, in the sweeps, that the seat was still sound for two seconds after it had settled for two.
$races = @{ halforc = 'HalfOrcRace'; elf = 'ElfRace'; human = 'HumanRace' }
# The way into the pose, before the seat is judged: how deep a limb lay there is not held to a bound, but it must have been watched, and the whole rider measured in every frame of it.
# A watch can begin with a frame of the rider before: frames of the settling itself are this rider's, for they come after the Mount order.
function Assert-RiderFitEntry($Watch, [string]$Step, [string]$Settling) {
    if ($null -eq $Watch -or [int](Get-KmcPlanField $Watch 'frames') -lt 1) { throw "Nobody watched the way into the pose before $Step." }
    if ($null -ne (Get-KmcPlanField $Watch 'fault')) { throw "The way into the pose before $Step could not be measured: $($Watch.fault)" }
    $own = Get-KmcPlanField (Get-KmcPlanField $Watch 'framesByStep') $Settling; if (-not (Test-KmcPlanInteger $own) -or $own -lt 1) { throw "Before $Step this rider was measured on no frame of $Settling." }
    # Nor may both legs ever lie on one side of the back, however little the rider has settled.
    $sides = Get-KmcPlanField $Watch 'legsOnOneSideByStep'; if ($null -eq $sides) { throw "Before $Step nothing says whether both legs lay on one side." }
    $crossed = Get-KmcPlanField $sides $Settling; if ($null -ne $crossed -and $crossed -ne 0) { throw "Before $Step both legs were on one side in $crossed frames of $Settling." }
    if ($null -ne (Get-KmcPlanField $Watch 'meshFault') -or [int](Get-KmcPlanField $Watch 'meshFrames') -ne [int]$Watch.frames) { throw "On the way into the pose before $Step the drawn rider was measured in $(Get-KmcPlanField $Watch 'meshFrames') of $($Watch.frames) frames: $(Get-KmcPlanField $Watch 'meshFault')" }
}
$body = $null; $pair = $null; $pet = $null; $skeleton = $null; $seats = 0
foreach ($step in @($Run.plan.steps)) {
    $id = [string]$step.id
    if ($null -ne (Get-KmcPlanField $step 'body')) {
        $part = ([string]$step.body).Split(':'); $made = (Get-KmcPlanRow $Run $id).result; $preset = Get-KmcPlanField $made 'preset'
        if ($part.Count -lt 3 -or $part[2] -cne '0' -or $null -eq $preset -or [int]$preset.index -ne 0 -or [string]::IsNullOrEmpty([string]$preset.name)) { throw "$id did not make the first body of its race and sex." }
        $body = @{ race = $races[$part[0]]; gender = $part[1]; mirror = $part[-1] -ceq 'left'; preset = [string]$preset.name }
        # The skeleton the new body has on foot is the one it is seated with.
        $skeleton = [string](Get-KmcPlanField (Get-KmcPlanField $made 'body') 'skeleton'); if (-not $skeleton) { throw "$id does not say which skeleton it made." }
    }
    elseif ($step.do -ceq 'mount') {
        $pair = Get-KmcPlanField (Get-KmcPlanRow $Run $id).result 'pair'
        if ($null -eq $pair -or [string]$pair.rider -cne [string]$Run.units.rider.id -or [string]::IsNullOrEmpty([string]$pair.mount) -or [string]::IsNullOrEmpty([string]$pair.id)) { throw "$id attached another pair." }
        if ($null -eq $pet) { $pet = [string]$pair.mount } elseif ([string]$pair.mount -cne $pet) { throw "$id mounted $($pair.mount), not the companion $pet." }
    }
    elseif ($step.do -ceq 'observe') {
        $row = Get-BarebackSeat $Run $id; $rig = $row.rig; $seats++
        if ([string]$rig.race -cne $body.race -or [string]$rig.gender -cne $body.gender -or [bool]$rig.mirror -ne $body.mirror -or [string]$rig.preset -cne $body.preset) { throw "$id seats $($rig.race) $($rig.gender) $($rig.preset), mirror $($rig.mirror), not the body that was made: $($body.race) $($body.gender) $($body.preset), mirror $($body.mirror)." }
        if ([string]$rig.skeleton -cne $skeleton) { throw "$id seats the skeleton $($rig.skeleton), on foot it was $skeleton." }
        if ([string]$row.companion.id -cne $pet) { throw "$id rides $($row.companion.id), not the companion $pet." }
        $now = Get-KmcPlanField $row 'pair'; if ($null -eq $now -or [string]$now.id -cne [string]$pair.id -or [int]$now.generation -ne [int]$pair.generation) { throw "$id looks at another pair than the one that mounted." }
        # Every skin of both and every cover of a leg was read, or the depths of this look are not the whole rider's.
        $mesh = Get-KmcPlanField $row.seat 'riderMesh'
        foreach ($name in 'unweightedLegs','unreadSkins','lostMountSkins') { $count = Get-KmcPlanField $mesh $name; if (-not (Test-KmcPlanInteger $count) -or $count -ne 0) { throw "$id did not measure the drawn rider whole: $name $count." } }
        # A shin and a boot on each side had points of their own: a part without any is reported as zero deep.
        foreach ($name in 'shinPoints','bootPoints') { $count = @(Get-KmcPlanField $mesh $name); if ($count.Count -ne 2 -or @($count | Where-Object { -not (Test-KmcPlanInteger $_) -or $_ -lt 1 }).Count) { throw "$id did not measure both legs: $name $($count -join ' and ')." } }
        if ($id -ceq 'rest') { Assert-RiderFitEntry (Get-KmcPlanRow $Run $id).result.sinceLast $id 'settle' }
        # Two seconds or a minute and a half in which nobody moves or acts: measured in every frame, and in none of them did somebody act.
        $stands = $id.StartsWith('seat-', [StringComparison]::Ordinal)
        if ($stands -or $id -ceq 'stood') {
            $watch = (Get-KmcPlanRow $Run $id).result.sinceLast; if ($null -eq $watch) { throw "$id was measured on no frame after settling." }
            if ([int]$watch.acting -ne 0) { throw "Before $id somebody still acted in $($watch.acting) frames after the seat should have settled." }
            if ([int]$watch.meshFrames -ne [int]$watch.frames) { throw "Before $id the drawn rider was measured in $($watch.meshFrames) of $($watch.frames) frames." }
        }
        if (-not $stands) { continue }
        # The way into the pose was watched by itself: of it the animal's head counts, as everywhere, and of an Elk its antlers in every frame. Then two seconds in which nobody moves or acts.
        $key = $id.Substring(5); $still = (Get-KmcPlanRow $Run "still-$key").result
        Assert-RiderFitEntry (Get-KmcPlanField $still 'before') "still-$key" "settle-$key"
        Assert-BarebackHeadClear $still.before "still-$key" ([string](Get-KmcPlanField $row.companion 'blueprint') -ceq '8e43d402ca1a2ad44ac9d2c9fe99f32c')
        Assert-BarebackWatch $Run $id 5 0
        Assert-BarebackStood $watch $id "still-$key" 0
    }
}
if ($seats -lt 5) { throw "Only $seats seats were looked at." }
if ([string](Get-KmcPlanRow $Run 'release').result.released -cne $pet) { throw "The plan released $((Get-KmcPlanRow $Run 'release').result.released), not its companion $pet." }
