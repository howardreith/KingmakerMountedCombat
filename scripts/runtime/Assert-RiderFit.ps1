param($Run)
# The riders nobody had seated (KI11B3, docs/evidence/known-issues-2/rider-fit.md): bearboar-*-halforc, bearboar-wolf-tall and bearboar-leopard-tall. Read after the shared reader of
# the plan, which judges each seat: that every seat carries exactly the body the plan had made, by race, sex, hand and preset; that one companion and the pair of the last Mount
# order are looked at throughout, and that this companion is the one released; and, in the sweeps, that the seat was still sound for two seconds after it had settled for two.
$races = @{ halforc = 'HalfOrcRace'; elf = 'ElfRace'; human = 'HumanRace' }
# What the host kept as a step began, where one watch ends and the next begins (PlanSeatSampling.EndsWatch). Nothing was due if it is empty; a record without the field is of another build.
function Get-RiderFitWatched($Run, [string]$Step) {
    $result = (Get-KmcPlanRow $Run $Step).result; if ($null -eq $result -or $result.PSObject.Properties.Name -cnotcontains 'watched') { throw "$Step does not say what was watched before it." }
    return $result.watched
}
# The rider on its seat, in every frame after it had settled: the hips within 3 cm of their place on the saddle, which the live back carries. A posed look is held to one (Assert-BarebackSaddleSeat).
function Assert-RiderFitOnSeat($Watch, [string]$Step) {
    $off = Get-KmcPlanField $Watch 'maximumHipsOffSeat'; if ($null -eq $off -or -not ([double]$off -le 0.03)) { throw "Before $Step the hips were $off m off their place on the saddle ($(Get-KmcPlanField $Watch 'worstHipsOffSeat'))." }
}
# The columns of a look, in the order in which the host writes them (PlanLookFields).
$lookColumns = @(
    'step','frame','moving','acting','striking','hipsOffSeat','saddleSize','thigh','ruleDistance','untrusted','hips','declaredSeatTop','backUp','backForward','leftKnee','rightKnee',
    'leftFoot','rightFoot','riderRoot','mountWorldScale','hipsAboveSurface','hipsInside','thighInside','kneeInside','shinInside','footInside','besideBack.leftKnee','besideBack.rightKnee',
    'besideBack.leftFoot','besideBack.rightFoot','legsOnOneSide','declaredTopMinusSurface','backTiltDegrees','leftKneeBendDegrees','rightKneeBendDegrees','headToTrunk','headBoneToTrunk',
    'headContact.gap','headContact.line','headContact.touching','headContact.headTriangles','headContact.riderTriangles','headContact.unread','headContact.part','headContact.fault',
    'riderMesh.thigh.deepest','riderMesh.shin.deepest','riderMesh.boot.deepest','riderMesh.upper.deepest','riderMesh.carried.deepest','riderMesh.shinPoints','riderMesh.bootPoints',
    'riderMesh.vertices','riderMesh.mountTriangles','riderMesh.skinCheck.spineBoneDepth','riderMesh.skinCheck.underBellyDepth','riderMesh.bakeCheck.nearestToHead',
    'riderMesh.bakeCheck.nearestToKnee','riderMesh.bakeCheck.nearestToFoot','riderMesh.fault')
$lookFrames = @{}
# Every look by itself, so that the run can be judged again: one line for each frame that was measured, each with all its columns, of the steps the watch counts, and no frame twice in a run.
function Assert-RiderFitLooks($Watch, [string]$Step) {
    $looks = Get-KmcPlanField $Watch 'looks'; $fields = @(Get-KmcPlanField $Watch 'lookFields')
    if ($null -eq $looks -or @($looks).Count -ne [int]$Watch.frames -or [int](Get-KmcPlanField $Watch 'looksLost') -ne 0) { throw "Before $Step $(if ($null -eq $looks) { 0 } else { @($looks).Count }) of $($Watch.frames) looks were kept by themselves." }
    if (($fields -join '|') -cne ($lookColumns -join '|')) { throw "Before $Step the looks do not name their columns: $(@($lookColumns | Where-Object { $fields -cnotcontains $_ }) -join ', ')." }
    $steps = @{}
    foreach ($line in @($looks)) {
        $one = ConvertFrom-Json $line
        if (@($one).Count -ne $lookColumns.Count -or -not $one[0] -or -not (Test-KmcPlanInteger $one[1]) -or $lookFrames.ContainsKey([string]$one[1])) { throw "Before $Step a look is not whole or was kept twice: $(([string]$line).Substring(0, [Math]::Min(60, ([string]$line).Length)))" }
        $lookFrames[[string]$one[1]] = $true; $steps[[string]$one[0]] = 1 + [int]$steps[[string]$one[0]]
    }
    $counted = Get-KmcPlanField $Watch 'framesByStep'; $due = @(if ($null -ne $counted) { $counted.PSObject.Properties | Where-Object { $_.MemberType -eq 'NoteProperty' } | ForEach-Object { "$($_.Name)=$($_.Value)" } })
    $kept = @($steps.Keys | ForEach-Object { "$_=$($steps[$_])" })
    if ((@($due | Sort-Object) -join ', ') -cne (@($kept | Sort-Object) -join ', ')) { throw "Before $Step the looks are of the steps $($kept -join ', '), not of $($due -join ', ')." }
}
# The frames of the dismount itself, which the next Mount order or the release closes: the pair comes apart there, so no bound is asked, contact included, but what was due was measured.
function Assert-RiderFitApart($Watch, [string]$Step) {
    if ($null -eq $Watch) { return }
    foreach ($name in 'fault','meshFault') { $said = Get-KmcPlanField $Watch $name; if ($null -ne $said) { throw "The dismount before $Step could not be measured: $said" } }
    if ([int]$Watch.frames -eq 0) { return }
    Assert-RiderFitLooks $Watch $Step; $fault = [Array]::IndexOf($lookColumns, 'headContact.fault'); $unread = [Array]::IndexOf($lookColumns, 'headContact.unread')
    foreach ($line in @($Watch.looks)) { $one = ConvertFrom-Json $line; if ($one[$fault] -or [int]$one[$unread] -ne 0) { throw "The dismount before $Step could not be measured: the animal's head at $($one[0])@$($one[1]): $($one[$fault]), $($one[$unread]) unread." } }
}
# What was seen of a settled rider beside the watches of the plan's own reader: the pictures of the first look at a tall one, and whatever came between the last look and the dismount.
function Assert-RiderFitLeft($Watch, [string]$Step, [bool]$Antlers) {
    if ($null -eq $Watch -or ([int]$Watch.frames -eq 0 -and $null -eq $Watch.fault)) { return }
    Assert-BarebackWatched $Watch $Step 1 0 $Antlers; Assert-RiderFitOnSeat $Watch $Step; Assert-RiderFitLooks $Watch $Step
    if ([int]$Watch.meshFrames -ne [int]$Watch.frames) { throw "Before $Step the drawn rider was measured in $($Watch.meshFrames) of $($Watch.frames) frames." }
}
# The way into the pose, before the seat is judged: how deep a limb lay there is not held to a bound, but it must have been watched, and the whole rider measured in every frame of it.
# It begins with the Mount order: a frame of that order counts for the animal's head and the seat's own bounds, but the settling must have been measured itself.
function Assert-RiderFitEntry($Watch, [string]$Step, [string]$Settling, [bool]$Antlers) {
    if ($null -eq $Watch -or [int](Get-KmcPlanField $Watch 'frames') -lt 1) { throw "Nobody watched the way into the pose before $Step." }
    if ($null -ne (Get-KmcPlanField $Watch 'fault')) { throw "The way into the pose before $Step could not be measured: $($Watch.fault)" }
    $own = Get-KmcPlanField (Get-KmcPlanField $Watch 'framesByStep') $Settling; if (-not (Test-KmcPlanInteger $own) -or $own -lt 1) { throw "Before $Step this rider was measured on no frame of $Settling." }
    # Nor may both legs ever lie on one side of the back, however little the rider has settled.
    $sides = Get-KmcPlanField $Watch 'legsOnOneSideByStep'; if ($null -eq $sides) { throw "Before $Step nothing says whether both legs lay on one side." }
    $crossed = Get-KmcPlanField $sides $Settling; if ($null -ne $crossed -and $crossed -ne 0) { throw "Before $Step both legs were on one side in $crossed frames of $Settling." }
    # The seat itself is there from the first frame: height over the coat, the declared seat on it and the rider's place for the rules, within the bounds of every watch.
    if ([double]$Watch.maximumHipsInside -gt 0.03 -or [double]$Watch.maximumHipsAboveSurface -gt 0.35 -or [double]$Watch.maximumDeclaredTopError -gt 0.08 -or [double]$Watch.maximumRiderEntityDistance -gt 0.70) { throw "While the rider settled before $Step the hips were up to $($Watch.maximumHipsInside) under the skin and $($Watch.maximumHipsAboveSurface) above the coat, the seat point erred $($Watch.maximumDeclaredTopError) and the rule position reached $($Watch.maximumRiderEntityDistance) m." }
    if ($null -ne (Get-KmcPlanField $Watch 'meshFault') -or [int](Get-KmcPlanField $Watch 'meshFrames') -ne [int]$Watch.frames) { throw "On the way into the pose before $Step the drawn rider was measured in $(Get-KmcPlanField $Watch 'meshFrames') of $($Watch.frames) frames: $(Get-KmcPlanField $Watch 'meshFault')" }
    # The hips were on the saddle from the first frame after the Mount order, and the animal's head, an Elk's antlers in every frame, clear of the rider.
    Assert-RiderFitOnSeat $Watch $Step; Assert-RiderFitLooks $Watch $Step; Assert-BarebackHeadClear $Watch $Step $Antlers
}
$body = $null; $pair = $null; $pet = $null; $skeleton = $null; $seats = 0; $antlers = $false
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
        Assert-RiderFitApart (Get-RiderFitWatched $Run $id) $id
        $pair = Get-KmcPlanField (Get-KmcPlanRow $Run $id).result 'pair'
        if ($null -eq $pair -or [string]$pair.rider -cne [string]$Run.units.rider.id -or [string]::IsNullOrEmpty([string]$pair.mount) -or [string]::IsNullOrEmpty([string]$pair.id)) { throw "$id attached another pair." }
        if ($null -eq $pet) { $pet = [string]$pair.mount } elseif ([string]$pair.mount -cne $pet) { throw "$id mounted $($pair.mount), not the companion $pet." }
    }
    elseif ($step.do -ceq 'dismount') { Assert-RiderFitLeft (Get-RiderFitWatched $Run $id) $id $antlers }
    elseif ($step.do -ceq 'observe') {
        $row = Get-BarebackSeat $Run $id; $rig = $row.rig; $seats++; $antlers = [string](Get-KmcPlanField $row.companion 'blueprint') -ceq '8e43d402ca1a2ad44ac9d2c9fe99f32c'
        if ([string]$rig.race -cne $body.race -or [string]$rig.gender -cne $body.gender -or [bool]$rig.mirror -ne $body.mirror -or [string]$rig.preset -cne $body.preset) { throw "$id seats $($rig.race) $($rig.gender) $($rig.preset), mirror $($rig.mirror), not the body that was made: $($body.race) $($body.gender) $($body.preset), mirror $($body.mirror)." }
        if ([string]$rig.skeleton -cne $skeleton) { throw "$id seats the skeleton $($rig.skeleton), on foot it was $skeleton." }
        if ([string]$row.companion.id -cne $pet) { throw "$id rides $($row.companion.id), not the companion $pet." }
        $now = Get-KmcPlanField $row 'pair'; if ($null -eq $now -or [string]$now.id -cne [string]$pair.id -or [int]$now.generation -ne [int]$pair.generation) { throw "$id looks at another pair than the one that mounted." }
        # Every skin of both and every cover of a leg was read, or the depths of this look are not the whole rider's.
        $mesh = Get-KmcPlanField $row.seat 'riderMesh'
        foreach ($name in 'unweightedLegs','unreadSkins','lostMountSkins') { $count = Get-KmcPlanField $mesh $name; if (-not (Test-KmcPlanInteger $count) -or $count -ne 0) { throw "$id did not measure the drawn rider whole: $name $count." } }
        # A shin and a boot on each side had points of their own: a part without any is reported as zero deep.
        foreach ($name in 'shinPoints','bootPoints') { $count = @(Get-KmcPlanField $mesh $name); if ($count.Count -ne 2 -or @($count | Where-Object { -not (Test-KmcPlanInteger $_) -or $_ -lt 1 }).Count) { throw "$id did not measure both legs: $name $($count -join ' and ')." } }
        # Nor does a foot lie across the back from its own knee.
        $at = Get-KmcPlanField $row.seat 'besideBack'; foreach ($side in 'left','right') { $knee = Get-KmcPlanField $at "${side}Knee"; $foot = Get-KmcPlanField $at "${side}Foot"; if ($null -eq $knee -or $null -eq $foot -or [double]$knee * [double]$foot -lt 0) { throw "$id the $side foot lies $foot and its knee $knee beside the back." } }
        $seen = (Get-KmcPlanRow $Run $id).result.sinceLast
        if ($id -ceq 'rest') {
            Assert-RiderFitEntry (Get-RiderFitWatched $Run $id) $id 'settle' $antlers
            # Its pictures are of a rider that has settled.
            Assert-RiderFitLeft $seen $id $antlers; if ($null -ne $seen -and [int]$seen.frames -gt 0) { Assert-BarebackStood $seen $id 'rest' 0 }
        }
        # Two seconds or a minute and a half in which nobody moves or acts: measured in every frame, and in none of them did somebody act.
        $stands = $id.StartsWith('seat-', [StringComparison]::Ordinal)
        if ($stands -or $id -ceq 'stood') {
            $watch = (Get-KmcPlanRow $Run $id).result.sinceLast; if ($null -eq $watch) { throw "$id was measured on no frame after settling." }
            if ([int]$watch.acting -ne 0) { throw "Before $id somebody still acted in $($watch.acting) frames after the seat should have settled." }
            if ([int]$watch.meshFrames -ne [int]$watch.frames) { throw "Before $id the drawn rider was measured in $($watch.meshFrames) of $($watch.frames) frames." }
        }
        if ($id -cne 'rest') { Assert-RiderFitOnSeat $seen $id; Assert-RiderFitLooks $seen $id }
        if (-not $stands) { continue }
        # The way into the pose was watched by itself: of it the animal's head counts, as everywhere, and of an Elk its antlers in every frame. Then two seconds in which nobody moves or acts.
        $key = $id.Substring(5); $still = (Get-KmcPlanRow $Run "still-$key").result
        Assert-RiderFitEntry (Get-KmcPlanField $still 'before') "still-$key" "settle-$key" $antlers
        Assert-BarebackWatch $Run $id 5 0
        Assert-BarebackStood $watch $id "still-$key" 0
    }
}
Assert-RiderFitApart (Get-RiderFitWatched $Run 'release') 'release'
if ($seats -lt 5) { throw "Only $seats seats were looked at." }
if ([string](Get-KmcPlanRow $Run 'release').result.released -cne $pet) { throw "The plan released $((Get-KmcPlanRow $Run 'release').result.released), not its companion $pet." }
