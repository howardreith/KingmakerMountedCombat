[CmdletBinding()]
param()
# The readers of the plans with a rider or a companion of changed size (runtime/cavalier-plans: bearboar-bear-reduced, small-enlarged, bearboar-bear-saveboth, horse-rear-large, mammoth-rear-large) on made-up
# records: a sound one passes, and one with a single deliberate defect is refused for that defect. Offline; says nothing about the game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'; $script:pass = 0; $script:fail = 0; $grown = 1 / 0.66
$bear = 'a207eff7953731b44acf1a3fa4354c2d'; $horse = '4016c7db400ab721ff125aef9e65e202'; $over = 'This {0} is {1} now. The mount must be at least one size category larger than its rider. It can carry this {2} rider once it is {3} or larger.'
function Case([string]$Name, [scriptblock]$Body) { & $Body }
function Axes([double]$Of) { return @{ x = $Of; y = $Of; z = $Of } }
function New-Mesh { return @{ vertices = 4300; mountTriangles = 2400; skinCheck = @{ spineBoneDepth = 0.2; underBellyDepth = 0 }; bakeCheck = @{ nearestToHead = 0.05; nearestToKnee = 0.03; nearestToFoot = 0.02 }
    bodyCheck = @{ skinned = $true; farthestFromBaked = 0.002 }; byNearest = 0; pointsBelowKnee = @(120, 120); bootCover = @{ leather = 900; coat = 3672; left = @{ points = 81; covered = 4; deepest = 0.03 }; right = @{ points = 82; covered = 0; deepest = 0.01 } }; shin = @{ deepest = 0.01; over5cm = 0 }; boot = @{ deepest = 0.02; over5cm = 0 } } }
function New-Watch([int]$Moving) { return @{ frames = 40; framesResizing = 30; moving = $Moving; fault = $null; headFrames = 40; headBoneFrames = 0; minimumHeadToTrunk = 0.4; framesHeadUnclear = 0; framesLegsOnOneSide = 0; maximumHipsInside = 0; maximumHipsAboveSurface = 0.24
    maximumThighInside = 0; maximumKneeInside = 0; maximumShinInside = 0; maximumFootInside = 0; meshFrames = 40; meshFault = $null; meshDeepest = @{ shin = 0; boot = 0 }; meshWorst = @{ shin = 'a'; boot = 'b' }; bootCover = @{ frames = 40; leather = 900; coat = 3672; leftPoints = 81; rightPoints = 82; left = 0.1; right = 0.05; leftAt = 'l'; rightAt = 'r' }; maximumDeclaredTopError = 0.01; maximumRiderEntityDistance = 0.5 } }
# A Medium rider on the stock Bear. $Rider and $Mount are the sizes now; the Bear is Medium by nature and drawn 0.7, larger by 1/0.66 for each size.
function New-BearSeat([string]$Rider, [string]$Mount, [bool]$Mounted) {
    $sizes = @{ Small = 0; Medium = 1; Large = 2; Huge = 3 }; $body = [Math]::Pow(0.66, 1 - $sizes[$Rider]); $scale = 0.7 * [Math]::Pow(0.66, 1 - $sizes[$Mount]); $due = $sizes[$Mount] -gt 1; $legal = $sizes[$Mount] -gt $sizes[$Rider]
    $thigh = 0.404 * $body; $profile = 'medium-humanoid-bear-v1'; $size = $(if ($due) { 0.90 } else { 0 }); $hips = $(if ($due) { (0.2993 * 0.90 + 0.30 * $thigh) / $scale } else { 0.18 * $thigh / $scale })
    $drawn = $null; if ($due) { $drawn = @{ length = 0.8065 * 0.90; seatHeight = 0.2993 * 0.90; askewDegrees = 0.0; width = 0.8; coat = 0.01; blanket = -0.08 * 0.90; mountScale = $scale } }
    $reason = $over -f 'Bear', $Mount, $Rider, 'Large'
    $row = @{ unit = 'rider'; mounted = $Mounted; riderOriginalSize = 'Medium'; riderSize = $Rider; saddleWaitSeconds = 0.2; saddleSize = $size; mountControl = @{ visible = $true; enabled = $legal; reason = $(if ($legal) { '' } else { $reason }) }
        companion = @{ id = 'pet'; blueprint = $bear; species = 'Bear'; size = $Mount; originalSize = 'Medium'; level = 3; viewScale = (Axes $scale); pairProfile = $(if ($legal) { $profile } else { $null }); pairRefusal = $(if ($legal) { $null } else { $reason })
            saddle = @{ worn = $due; settled = $true; size = $size; vertices = 750; brightness = 61.2; drawnWithAnimal = $true; enabled = $true; drawn = $drawn } }
        rig = @{ thigh = $thigh; shin = 0.431 * $body; worldScale = (Axes $body); skeleton = 'MaleHuman'; race = 'Human' } }
    if ($Mounted) {
        $row.pair = @{ id = 'pair'; generation = 2 }; $row.poseHealthy = $true; $row.poseFailure = $null; $row.poseProfile = $profile; $row.presentation = 'seatCalibration=bareback;'; $row.footClamps = 0; $row.riderEntityDistance = 0.1
        $row.seat = @{ riderWorldScale = (Axes $body); mountWorldScale = (Axes $scale); riderRoot = @{ x = 0; y = 0.4; z = -0.1 }; backTiltDegrees = 0; backUp = @{ x = 0; y = 1; z = 0 }; backForward = @{ x = 0; y = 0; z = 1 }; declaredSeatTop = @{ x = 0; y = 1.17; z = 0.1 }
            hips = @{ x = 0; y = 1.17 + $hips; z = 0.1 - 0.06 * $size / $scale }; hipsAboveSurface = $hips; declaredTopMinusSurface = 0; surfacePoints = 3200; hipsInside = 0; thighInside = 0; kneeInside = 0; shinInside = 0; footInside = 0; legsOnOneSide = $false
            leftKneeBendDegrees = 137; rightKneeBendDegrees = 137; leftFoot = @{ x = -0.43; y = 0.98 }; rightFoot = @{ x = 0.43; y = 0.98 }; headToTrunk = 0.48; riderMesh = (New-Mesh) }
    }
    return $row
}
function New-Shots { return @(1..8 | ForEach-Object { @{ file = "movement-visuals/sprint5-bareback-$_-leg.png"; sha256 = ('a' * 64); error = $null } }) }
function New-Step([string]$Id, $Seat, [int]$Moving = 0) { return @{ id = $Id; result = @{ seat = @($Seat); shots = (New-Shots); sinceLast = $(if ($Seat.mounted) { New-Watch $Moving }) } } }
function New-Reduced {
    return @{ units = @{ rider = @{ id = 'owner' } }; events = @(); finish = @{ mounted = 0 }; steps = @((New-Step 'rest' (New-BearSeat 'Medium' 'Large' $true)), (New-Step 'less' (New-BearSeat 'Small' 'Medium' $true)), (New-Step 'walked' (New-BearSeat 'Small' 'Medium' $true) 30),
        (New-Step 'more' (New-BearSeat 'Medium' 'Large' $true)), (New-Step 'last' (New-BearSeat 'Small' 'Medium' $true)), @{ id = 'off'; result = @{ dismounted = $true } }, (New-Step 'landed' (New-BearSeat 'Small' 'Medium' $false)), (New-Step 'equal' (New-BearSeat 'Medium' 'Medium' $false))) }
}
# A Halfling, enlarged or at its own size, on the Riding Dog or the Horse.
function New-HalflingSeat([string]$Key, [string]$Rider, [bool]$Mounted, [bool]$Ungrown = $false) {
    $body = $(if ($Rider -ceq 'Medium') { $grown } else { 1.0 }); $dog = $Key -ceq 'dog'; $scale = $(if ($Key -ceq 'horse') { 1.1 } elseif ($dog) { 0.9 * $grown } else { 1.1 * $grown }); if ($Ungrown) { $scale = 0.9 }; $profile = $(if ($dog) { 'small-halfling-male-ridingdog-v1' } else { 'small-halfling-male-horse-v1' })
    $row = @{ unit = $(if ($dog) { 'rider' } else { 'second' }); mounted = $Mounted; riderOriginalSize = 'Small'; riderSize = $Rider; mountControl = @{ visible = $true; enabled = $true; reason = '' }
        companion = @{ id = "pet-$Key"; blueprint = $(if ($dog) { 'dogunit' } else { $horse }); blueprintName = 'x'; size = $(if ($Ungrown) { 'Medium' } elseif ($Key -ceq 'grown') { 'Huge' } else { 'Large' }); pairProfile = $profile; viewScale = (Axes $scale) }; rig = @{ worldScale = (Axes $body) } }
    if ($dog) { $row.companion.tack = @{ horseSaddle = $true; drawnWithAnimal = $true; vertices = 750; drawn = @{ length = 0.403 * $scale; seatHeight = 0.0246 * $scale; coat = -0.01; askewDegrees = 0.1; blanket = -0.04 * $scale; mountScale = $scale } } }
    if ($Mounted) { $row.pair = @{ id = "pair-$Key"; generation = 3 }; $row.poseHealthy = $true; $row.poseFailure = $null; $row.poseProfile = $profile; $row.footClamps = 0
        $row.seat = @{ riderWorldScale = (Axes $body); surfacePoints = 3000; hipsAboveSurface = 0.2 * $body; hips = @{ x = 0.0; y = 1; z = 0 }; surfaceCentre = 0.0; hipsBesideSeat = 0.0; kneeInside = 0.0; shinInside = 0.0; footInside = 0.0; legsOnOneSide = $false; legsFrom = $(if ($dog) { 'saddle of the Riding Dog' } else { 'saddle of the Horse' }); riderMesh = (New-Mesh) } }
    return $row
}
# Which frames each observation of the plan reports: the plan's own steps, played with the code of the run itself (Diagnostics/PlanSeatSampling.cs). A second of waiting is five looks.
$script:seatCode = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/PlanSeatSampling.cs')) -creplace '\binternal\b', 'public'
if (-not ('KingmakerMountedCombat.Diagnostics.PlanSeatSampling' -as [type])) { Add-Type -TypeDefinition $script:seatCode -ReferencedAssemblies 'System.Core', 'System' }
function Get-Looks([string[]]$Without = @()) {
    $seats = New-Object KingmakerMountedCombat.Diagnostics.PlanSeatSampling; $up = @(); $frames = $null; $looks = @{}; $steps = (ConvertFrom-Json ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/cavalier-plans/small-enlarged.json')))).steps
    foreach ($step in $steps) { if ($Without -ccontains $step.id) { continue }
        switch -CaseSensitive ([string]$step.do) {
            'mount' { $up = @($up) + [string]$step.actor } 'dismount' { $up = @($up | Where-Object { $_ -cne $step.actor }) }
            'wait' { if ($up.Count -and $seats.Samples($false)) { $frames = [int]$frames + $(if ($step.for -ceq 'seconds') { 5 * $step.count } else { 40 }) } }
            'observe' { $looks[[string]$step.id] = $frames; $frames = $null; $seats.Observed([bool[]]@(@($step.units) | Where-Object { $up -ccontains $_ } | ForEach-Object { $false })) }
        } }
    return $looks
}
function New-Enlarged([string[]]$Without = @()) {
    $looks = Get-Looks $Without
    $steps = @((New-Step 'own-dog' (New-HalflingSeat 'dog' 'Small' $false $true)), @{ id = 'on-plain'; result = @{ pair = @{ id = 'pair-dog'; generation = 3; rider = 'owner'; mount = 'pet-dog' } } }
        (New-Step 'seat-plain' (New-HalflingSeat 'dog' 'Small' $true)); (New-Step 'plain-dog' (New-HalflingSeat 'dog' 'Small' $true)); @{ id = 'off-plain'; result = @{ dismounted = $true } }
        foreach ($key in 'dog','horse','grown') {
        New-Step "foot-$key" (New-HalflingSeat $key 'Medium' $false); @{ id = "on-$key"; result = @{ pair = @{ id = "pair-$key"; generation = 3; rider = $(if ($key -ceq 'dog') { 'owner' } else { 'two' }); mount = "pet-$key" } } }
        New-Step "seat-$key" (New-HalflingSeat $key 'Medium' $true); New-Step "back-$key" (New-HalflingSeat $key 'Small' $true); @{ id = "off-$key"; result = @{ dismounted = $true } }; New-Step "landed-$key" (New-HalflingSeat $key 'Small' $false) })
    foreach ($step in $steps) { if ($step.result.ContainsKey('sinceLast')) { $n = $looks[$step.id]; $step.result.sinceLast = $(if ($null -eq $n) { $null } else { $w = New-Watch 0; $w.frames = $n; $w.meshFrames = $n; $w.bootCover.frames = $n; $w.headFrames = $n; $w }) } }
    return @{ units = @{ rider = @{ id = 'owner' }; second = @{ id = 'two' } }; events = @(); finish = @{ mounted = 0 }; steps = $steps }
}
function New-Saved {
    $saved = @{ mounted = $true; profile = 'medium-humanoid-bear-v1'; riderSize = 'Large'; mountSize = 'Huge'; mountId = 'pet'; pairId = 'pair' }
    return @{ units = @{ rider = @{ id = 'owner' } }; events = @(); finish = @{ mounted = 1 }; steps = @((New-Step 'rest' (New-BearSeat 'Large' 'Huge' $true)), @{ id = 'save'; result = @{ saved = $saved } }) }
}
# A Large rider on a Huge animal at (0, 0) that first looks along z; the enemy is put behind it, and the animal turns to it during the windup of the first strike. Shapes as recorded by run 52741502047.
function New-Edge([double]$Body) {
    $reach = $Body + 0.7 + 0.6096; $far = $reach + 0.045; $place = @(0, 6.59, (-$far)); $steps = @(); $events = @(); $order = 10
    foreach ($mode in 'rt','tb') { $foe = "t-$mode"; $tb = $mode -ceq 'tb'; $steps += @{ id = "rear-$mode"; result = @{ injected = $true; to = $place } }
        foreach ($way in 'rear','front') { $id = "hit-$way-$mode"; $order++; $heading = $(if ($way -ceq 'rear') { 0.0 } else { 180.0 })
            $units = { param([double]$Paid) @(@{ unit = 'rider'; size = 'Large'; at = @(0, 8.9, 0.468); actions = @($Paid, 0.0, 0.0, 1) }, @{ unit = 'riderMount'; size = 'Huge'; at = @(0, 6.589, 0); actions = @(0.0, 0.0, 0.0, 1) }, @{ unit = $foe; size = 'Medium'; at = @(0, 7.25, [Math]::Round(-$far, 3)); actions = @(0.0, 0.0, 0.0, 1) }) }
            $edge = { param([double]$Heading) @{ mount = @(0, 6.589, 0); heading = $Heading; reach = $reach; pair = $far; target = $place; turnOf = $(if ($tb) { 'owner' } else { $null }); movement = $(if ($tb) { @(0.0, 0.0, 0.0, 0.0) } else { @(0.0, 0.0, $null, $null) }) } }
            $steps += @{ id = "look-$way-$mode"; result = @{ rules = @{ ahead = 0.468; range = 0.6096 } } }
            $steps += @{ id = $id; before = @(& $units 0.0); after = @(& $units 5.168); result = @{ attacks = 1; acted = $true; order = $order
                edge = @{ before = (& $edge $heading); gates = @(@{ gate = 'Unavailable'; moved = 0.0 }, @{ gate = 'Admitted'; moved = 0.0 }); after = (& $edge 180.0) } } }
            $blow = @{ step = $id; k = 'attack'; by = 'rider'; to = $foe; order = $order; opportunity = $false; standing = @{ rider = @(0, -0.468, 0.0, 0.0, 0.0, 1); riderMount = @(0, 0, 0.0, 0.0, 0.0, 1); $foe = @(0, [Math]::Round(-$far, 3), 0.0, 0.0, 0.0, 1) } }
            if ($tb) { $blow.turn = @(1, 'rider', 43232.0) }
            $events += @{ step = $id; k = 'command'; unit = 'rider'; type = 'MountedPairAttackCommand' }, $blow } }
    $steps += @{ id = 'off'; result = @{ dismounted = $true } }
    return @{ units = @{ rider = @{ id = 'owner' }; 't-rt' = @{ body = 0.7 }; 't-tb' = @{ body = 0.7 } }; events = $events; finish = @{ mounted = 0 }; steps = $steps }
}
function Try-Plan([string]$Plan, [string]$What, [string]$Why, [scriptblock]$Change, [string[]]$Without = @()) {
    $made = switch ($Plan) { 'bearboar-bear-reduced' { New-Reduced } 'small-enlarged' { New-Enlarged $Without } 'horse-rear-large' { New-Edge (0.9 / 0.66) } 'mammoth-rear-large' { New-Edge (0.7 / 0.66 / 0.66) } default { New-Saved } }
    $run = ConvertFrom-Json (ConvertTo-Json $made -Depth 15); $of = { param($Step) @($run.steps | Where-Object { $_.id -ceq $Step })[0].result }; $row = { param($Step) @($run.steps | Where-Object { $_.id -ceq $Step })[0] }; $said = $null
    $blow = { param($Step) @($run.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq 'attack' })[0] }
    # The enemy $By metres nearer at the blow and after it, with the game's own distance; from the click on when $Click. Its place before the step and by the plan stays.
    $near = { param([string]$Step, [bool]$Click, [double]$By = 0.1) $e = (& $of $Step).edge; foreach ($at in @($(if ($Click) { $e.before }), $e.after)) { if ($null -ne $at) { $at.target = @($at.target[0], $at.target[1], ($at.target[2] + $By)); $at.pair -= $By } }
        $b = & $blow $Step; $b.standing.($b.to)[1] += $By; $last = (& $row $Step).after[2]; $last.at[2] += $By }
    . $Change; try { $null = & (Join-Path $plans "$Plan.assert.ps1") $run } catch { $said = $_.Exception.Message }
    if ($(if ($Why) { $said -clike "*$Why*" } else { $null -eq $said })) { $script:pass++; Write-Output "PASS ${Plan}: $What" } else { $script:fail++; Write-Output "FAIL ${Plan}: $What, said '$said'" }
}
foreach ($c in @(
    @('a sound record', '', { }),
    @('the pair ends as both shrink', 'less is mounted False', { (& $of 'less').seat[0].mounted = $false; (& $of 'less').seat[0].mountControl.enabled = $true }),
    @('another pair after the change', 'replaced the pair', { (& $of 'less').seat[0].pair.generation = 3 }),
    @('the rider not reduced', 'seated against the rule: Medium on Medium', { (& $of 'less').seat[0].riderSize = 'Medium' }),
    @('the Bear not smaller', "companion size is 'Large'", { (& $of 'less').seat[0].companion.size = 'Large'; (& $of 'less').seat[0].companion.saddle.worn = $true; (& $of 'less').seat[0].companion.saddle = (& $of 'rest').seat[0].companion.saddle }),
    @('a saddle left on the small Bear', 'saddle is wrong', { (& $of 'less').seat[0].companion.saddle.worn = $true }),
    @('the reduced rider drawn at full size', 'draws the rider', { (& $of 'less').seat[0].rig.worldScale.y = 1.0 }),
    @('the Bear drawn large on one axis', 'draws the companion', { (& $of 'less').seat[0].companion.viewScale.z = 0.7 * $grown }),
    @('hips dropped into the bare back', 'hips are', { (& $of 'less').seat[0].seat.hips.y -= 0.03; (& $of 'less').seat[0].seat.hipsAboveSurface -= 0.03 }),
    @('both legs on one side', 'legs are on one side', { (& $of 'less').seat[0].seat.legsOnOneSide = $true }),
    @('legs crossed over for a few frames of the change', 'both legs were on one side in 3', { (& $of 'less').sinceLast.framesLegsOnOneSide = 3 }),
    @('the place for the rules jumps during the change', 'rule position reached 1.4', { (& $of 'less').sinceLast.maximumRiderEntityDistance = 1.4 }),
    @('a watch without frames', 'was measured on 0 frames', { (& $of 'less').sinceLast.frames = 0; (& $of 'less').sinceLast.headFrames = 0 }),
    @('a walk that never moved', '0 moving', { (& $of 'walked').sinceLast.moving = 0 }),
    @('a fall during the change', 'raised 1 rule event', { $run.events = @([pscustomobject]@{ k = 'prone'; step = 'shrunk' }) }),
    @('the second seat elsewhere', 'second rule position differs', { (& $of 'more').seat[0].seat.riderRoot.z = 0.3 }),
    @('no ordinary dismount', 'ordinary dismount failed', { (& $of 'off').dismounted = $false }),
    @('the rider drawn at full size on the ground', 'landed draws the rider', { (& $of 'landed').seat[0].rig.worldScale.x = 1.0 }),
    @('another animal on the ground', 'landed shows another animal', { (& $of 'landed').seat[0].companion.id = 'other' }),
    @('two equal sizes offered a mount', 'control against the sizes', { (& $of 'equal').seat[0].mountControl.enabled = $true }),
    @('equal sizes refused for the body', 'refuses with', { (& $of 'equal').seat[0].mountControl.reason = 'Mount body rig needs seat calibration.'; (& $of 'equal').seat[0].companion.pairRefusal = 'Mount body rig needs seat calibration.' }),
    @('somebody still mounted', 'still mounted at the end', { $run.finish.mounted = 1 }))) { Try-Plan 'bearboar-bear-reduced' $c[0] $c[1] $c[2] }
foreach ($c in @(
    @('a sound record', '', { }),
    @('Mount refused to the enlarged Halfling', 'cannot choose Mount', { (& $of 'foot-dog').seat[0].mountControl.enabled = $false }),
    @('a Halfling who was not enlarged', 'cannot choose Mount: Small', { (& $of 'foot-horse').seat[0].riderSize = 'Small' }),
    @('another companion mounted', 'attached another pair', { (& $of 'on-dog').pair.mount = 'other' }),
    @('the effect ended before the seat was seen', "seat-dog rider size is 'Small'", { (& $of 'seat-dog').seat[0].riderSize = 'Small' }),
    @('the effect outlived the ride', "back-grown rider size is 'Medium'", { (& $of 'back-grown').seat[0].riderSize = 'Medium' }),
    @('the enlarged rider drawn at its own size', "changed the rider's size", { (& $of 'seat-horse').seat[0].seat.riderWorldScale.y = 1.0 }),
    @('the rider still drawn large afterwards', "changed the rider's size", { (& $of 'back-horse').seat[0].seat.riderWorldScale.y = $grown }),
    @('a pair replaced as the effect ended', 'back-grown replaced the pair', { (& $of 'back-grown').seat[0].pair.generation = 4 }),
    @('hips far above a Small rider''s seat', 'above the back', { (& $of 'back-dog').seat[0].seat.hipsAboveSurface = 0.4 }),
    @('hips far above an enlarged rider''s seat', 'above the back', { (& $of 'seat-dog').seat[0].seat.hipsAboveSurface = 0.5 }),
    @('a boot buried as the effect ended', 'the drawn boot lay 0.2', { (& $of 'back-dog').sinceLast.meshDeepest.boot = 0.2 }),
    @('the same depth in a Horse of its own size', 'the drawn boot lay 0.1206', { (& $of 'back-horse').sinceLast.meshDeepest.boot = 0.1206 }),
    @('no word of the boots', 'the drawn boot lay', { (& $of 'back-dog').sinceLast.meshDeepest.PSObject.Properties.Remove('boot') }),
    @('both legs on one side on the Dog', 'both legs were on one side in 5', { (& $of 'back-dog').sinceLast.framesLegsOnOneSide = 5 }),
    @('the same in the control', 'On the control both legs', { (& $of 'plain-dog').sinceLast.framesLegsOnOneSide = 5 }),
    @('the middle of the Dog''s coat wandering under a rider in place, as recorded', '', { $x = (& $of 'seat-plain').seat[0].seat; $x.hips.x = -0.035; $x.surfaceCentre = 0.0305; $x.hipsBesideSeat = -0.0256 }),
    @('a rider set aside on the Dog, as recorded', 'back-dog hips are 0.0703 beside the middle', { (& $of 'back-dog').seat[0].seat.hipsBesideSeat = 0.0703 }),
    @('the same with the coat under him', 'back-dog hips are -0.0897 beside the middle', { $x = (& $of 'back-dog').seat[0].seat; $x.hips.x = -0.09; $x.surfaceCentre = -0.09; $x.hipsBesideSeat = -0.0897 }),
    @('no word of his place on the seat', 'does not say where the hips are beside the seat', { (& $of 'back-dog').seat[0].seat.hipsBesideSeat = $null }),
    @('the hips beside the Horse, by the old rule', 'seat-horse hips are 0.11 beside the middle', { (& $of 'seat-horse').seat[0].seat.hips.x = 0.11 }),
    @('a boot deep in the coat of the grown Dog on the ride', 'the drawn boot lay 0.12', { (& $of 'back-dog').sinceLast.meshDeepest.boot = 0.12 }),
    @('the control as recorded, its right boot in the coat and the flap', 'plain-dog drawn boot lies 0.0889 m', { $x = (& $of 'plain-dog').seat[0].seat.riderMesh; $x.boot.deepest = 0.0889; $x.bootCover.right.covered = 60 }),
    @('the rider as recorded after the spell, hardly in the coat and buried in the flap', 'back-dog has its right boot covered: 60 of 82', { $x = (& $of 'back-dog').seat[0].seat.riderMesh; $x.boot.deepest = 0.0518; $x.bootCover.right.covered = 60; $x.bootCover.right.deepest = 0.07 }),
    @('the other boot of the control', 'seat-plain has its left boot covered: 21 of 81', { (& $of 'seat-plain').seat[0].seat.riderMesh.bootCover.left.covered = 21 }),
    @('a toe in the fur', '', { (& $of 'back-dog').seat[0].seat.riderMesh.bootCover.left.covered = 20 }),
    @('a record from before the boots were asked', 'seat-plain does not say whether the boots are covered', { foreach ($id in 'seat-plain','plain-dog','seat-dog','back-dog') { (& $of $id).seat[0].seat.riderMesh.PSObject.Properties.Remove('bootCover') } }),
    @('boots measured without the saddle', 'back-dog does not say whether the boots are covered: 0 faces', { (& $of 'back-dog').seat[0].seat.riderMesh.bootCover.leather = 0 }),
    @('a boot without points', 'back-dog has its right boot covered: 0 of 0', { $x = (& $of 'back-dog').seat[0].seat.riderMesh.bootCover.right; $x.points = 0; $x.covered = 0 }),
    @('a boot covered for a moment of the change', 'On dog the right boot was covered to 0.6 (r)', { (& $of 'back-dog').sinceLast.bootCover.right = 0.6 }),
    @('the same on the control', 'On the control the left boot was covered to 0.3', { (& $of 'plain-dog').sinceLast.bootCover.left = 0.3 }),
    @('a word of the shares alone', 'nobody wrote down what the boots were asked against: no leather', { (& $of 'back-dog').sinceLast.bootCover.PSObject.Properties.Remove('leather') }),
    @('the Horses, whose boots are not judged by it', '', { foreach ($step in 'back-horse','back-grown') { $x = (& $of $step).sinceLast.bootCover; $x.leather = 0; $x.left = 1 } }),
    @('a change of size between the looks', 'looked at in 3 frames only', { (& $of 'back-dog').sinceLast.framesResizing = 3 }),
    @('a record that does not count them', 'looked at in 0 frames only', { (& $of 'back-dog').sinceLast.PSObject.Properties.Remove('framesResizing') }),
    @('no change on the control and few looks at the Horses', '', { (& $of 'plain-dog').sinceLast.framesResizing = 0; (& $of 'back-horse').sinceLast.framesResizing = 0 }),
    @('looks in which nobody asked', 'nobody asked whether the boots were covered in every look', { (& $of 'back-dog').sinceLast.bootCover.frames = 3 }),
    @('no such word of the ride', 'On the control nobody asked whether the boots were covered.', { (& $of 'plain-dog').sinceLast.bootCover = $null }),
    @('that depth in the grown Horse', 'back-grown drawn boot lies 0.0889 m', { (& $of 'back-grown').seat[0].seat.riderMesh.boot.deepest = 0.0889 }),
    @('the legs judged from the standing place', 'judges the legs from the standing place', { (& $of 'back-dog').seat[0].seat.legsFrom = 'standing place' }),
    @('the same on the grown Horse', 'judges the legs from the standing place', { (& $of 'seat-grown').seat[0].seat.legsFrom = 'standing place' }),
    @('a Dog already grown at the first look', 'Before it grows the Dog is Large', { (& $of 'own-dog').seat[0].companion.size = 'Large' }),
    @('another Dog for the control', 'The control rode another Dog', { foreach ($id in 'foot-dog','seat-dog','back-dog','landed-dog') { (& $of $id).seat[0].companion.id = 'other' }; (& $of 'on-dog').pair.mount = 'other' }),
    @('another pair at the first look of the control', 'seat-plain replaced the pair', { (& $of 'seat-plain').seat[0].pair.id = 'other' }),
    @('a control on a Dog that shrank', 'The control rides pet-dog, Medium', { (& $of 'plain-dog').seat[0].companion.size = 'Medium' }),
    @('a control still enlarged', "plain-dog rider size is 'Medium'", { (& $of 'plain-dog').seat[0].riderSize = 'Medium'; foreach ($a in 'x','y','z') { (& $of 'plain-dog').seat[0].seat.riderWorldScale.$a = $grown } }),
    @('a control that stayed up', 'The control did not dismount', { (& $of 'off-plain').dismounted = $false }),
    @('a fault as the effect ended', 'was measured on 60 frames: no live surface', { (& $of 'back-dog').sinceLast.fault = 'no live surface' }),
    @('the dog without the saddle', "does not wear the Horse's saddle", { (& $of 'seat-dog').seat[0].companion.tack.horseSaddle = $false }),
    @('the grown Horse shrinks', 'the companion is pet-grown, Large', { (& $of 'landed-grown').seat[0].companion.size = 'Large' }),
    @('the Horse drawn smaller at the dismount', "drawn size changed", { (& $of 'landed-grown').seat[0].companion.viewScale.y = 1.1 }),
    @('no ordinary dismount', 'did not dismount', { (& $of 'off-horse').dismounted = $false }),
    @('still enlarged on the ground', 'After dog the rider is Medium', { (& $of 'landed-dog').seat[0].riderSize = 'Medium' }))) { Try-Plan 'small-enlarged' $c[0] $c[1] $c[2] }
# The control waited unseen when nothing looked at its seat first, and a landing in between ends the looks (Codex, walk-fix round 9).
Try-Plan 'small-enlarged' 'a plan without the first look at the control' 'Nobody looked at the seat on the control' { } 'seat-plain'
Try-Plan 'small-enlarged' 'a plan without the wait of the control' 'Nobody looked at the seat on the control' { } 'ride-plain'
Try-Plan 'small-enlarged' 'a plan without the first look at the enlarged rider' 'Nobody looked at the seat on dog' { } 'seat-dog'
function Test-That([string]$What, [bool]$Is) { if ($Is) { $script:pass++; "PASS $What" } else { $script:fail++; "FAIL $What" } }
$looks = Get-Looks; Test-That 'the first look at each pair reports nothing, the next one its own ride only' ($null -eq $looks['seat-plain'] -and $looks['plain-dog'] -eq 125 -and $null -eq $looks['seat-dog'] -and $looks['back-dog'] -eq 60 -and $null -eq $looks['foot-dog'] -and $looks['back-horse'] -eq 60)
$code = [KingmakerMountedCombat.Diagnostics.PlanSeatSampling]
# The looks of a ride as the run itself puts them together (Diagnostics/BootCover.cs), read by the reader: between sound looks, one look by itself.
$coverCode = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/BootCover.cs')) -creplace '\binternal\b', 'public'
if (-not ('KingmakerMountedCombat.Diagnostics.BootCoverWatch' -as [type])) { Add-Type -TypeDefinition $coverCode -ReferencedAssemblies 'System.Core', 'System' }
foreach ($c in @(
    @('a whole one, a quarter of the boot covered', '', 900, 3672, 80, 80, 20), @('one a point over a quarter', 'the right boot was covered to 0.2625 (odd)', 900, 3672, 80, 80, 21),
    @('one without the saddle', 'only 0 faces of a saddle', 0, 3672, 80, 80, 0), @('one with a piece of the coat', '999 of a coat', 900, 999, 80, 80, 0),
    @('one with too little of the left boot', '39 and 80 points', 900, 3672, 39, 80, 0), @('one without the right boot', '80 and 0 points', 900, 3672, 80, 0, 0))) {
    foreach ($place in 0, 2, 4) {
        $made = New-Object KingmakerMountedCombat.Diagnostics.BootCoverWatch
        for ($i = 0; $i -lt 5; $i++) { if ($i -eq $place) { $made.Add($c[2], $c[3], [int[]]@($c[4], $c[5]), [int[]]@(0, $c[6]), 'odd') } else { $made.Add(900, 3672, [int[]]@(80, 80), [int[]]@(4, 0), 'sound') } }
        $cover = [pscustomobject]@{ frames = $made.Frames; leather = $made.LeastLeather; coat = $made.LeastCoat; leftPoints = $made.LeastPoints[0]; rightPoints = $made.LeastPoints[1]; left = $made.Covered[0]; right = $made.Covered[1]; leftAt = $made.At[0]; rightAt = $made.At[1] }
        foreach ($at in @(@('back-dog', "$($c[1])"), @('plain-dog', "$($c[1])"), @('back-horse', ''), @('back-grown', ''))) {
            Try-Plan 'small-enlarged' "between sound looks and sound still ones, look $($place + 1) of $($at[0]): $($c[0])" $at[1] { $w = (& $of $at[0]).sinceLast; $w.meshFrames = 5; $w.bootCover = $cover }
        }
    }
}
Test-That 'the live saddle is asked in this plan alone' ($code::LegsFrom('small-enlarged', $false, $true, $false) -ceq 'saddle of the Riding Dog' -and $code::LegsFrom('small-enlarged', $false, $false, $true) -ceq 'saddle of the Horse' -and
    $code::LegsFrom('small-saddles', $false, $true, $false) -ceq 'standing place' -and $code::LegsFrom('small-saddles', $false, $false, $true) -ceq 'standing place' -and $code::LegsFrom('small-enlarged', $true, $false, $false) -ceq 'measured back' -and $code::LegsFrom('bearboar-dog-late', $true, $false, $false) -ceq 'measured back')
Test-That 'every frame of a change of size counts, in this plan alone' ($code::EveryFrameOfAChange('small-enlarged', 0.02, 0) -and $code::EveryFrameOfAChange('small-enlarged', 0, 0.5) -and -not $code::EveryFrameOfAChange('small-enlarged', 0.01, 0.01) -and -not $code::EveryFrameOfAChange('small-saddles', 0.5, 0.5) -and -not $code::EveryFrameOfAChange($null, 0.5, 0.5))
$said = $null; try { [void]$code::LegsFrom('small-enlarged', $false, $false, $false) } catch { $said = "$_" }; Test-That 'another fixed seat in this plan is refused' ($said -clike '*No live saddle is known*')
# A back moved $Aside and rolled by $Roll degrees about its own length, and the legs that hang $Left and $Right of it, at the knee and at the foot; judged from the back itself and from the standing place.
function Get-Sides([double]$Aside, [double]$Roll, [double]$Left, [double]$Right) {
    $r = $Roll * [Math]::PI / 180; $across = @([Math]::Cos($r), [Math]::Sin($r)); $up = [single[]]@((-$across[1]), $across[0], 0); $ahead = [single[]]@(0, 0, 1); $middle = [single[]]@($Aside, 1.1, 0.2)
    $at = { param($Beside, $Below) [single[]]@(($Aside + $Beside * $across[0] - $Below * $up[0]), (1.1 + $Beside * $across[1] - $Below * $up[1]), 0.3) }; $points = @((& $at $Left 0.2), (& $at $Right 0.2), (& $at $Left 0.5), (& $at $Right 0.5))
    $live = @($points | ForEach-Object { $code::Beside($_, $middle, $up, $ahead) }); $still = @($points | ForEach-Object { $code::Beside($_, [single[]]@(0, 0, 0), [single[]]@(0, 1, 0), $ahead) })
    return @($code::OneSide($live[0], $live[1], $live[2], $live[3]), $code::OneSide($still[0], $still[1], $still[2], $still[3]), [Math]::Round($live[0], 4), [Math]::Round($live[1], 4))
}
$level = Get-Sides 0 0 -0.11 0.11; Test-That 'a still back: both ways say the same' (-not $level[0] -and -not $level[1] -and $level[2] -eq -0.11 -and $level[3] -eq 0.11)
foreach ($c in @(@('the swaying back of the grown Dog', -0.14, 0), @('a back swayed and rolled', 0.10, 30), @('a back rolled the other way', -0.05, -40))) {
    $astride = Get-Sides $c[1] $c[2] -0.11 0.11; $aside = Get-Sides $c[1] $c[2] 0.04 0.20
    Test-That "$($c[0]): legs astride are astride, legs on one side are not" (-not $astride[0] -and $aside[0] -and $astride[2] -eq -0.11 -and $astride[3] -eq 0.11)
}
Test-That 'the standing place alone would misjudge the swaying Dog' ((Get-Sides -0.14 0 -0.11 0.11)[1])
foreach ($c in @(
    @('a sound record', '', { }),
    @('a rider who was not enlarged', "changed the rider's scale", { (& $of 'rest').seat[0] = ConvertFrom-Json (ConvertTo-Json (New-BearSeat 'Medium' 'Huge' $true) -Depth 12) }),
    @('a Bear of one size less', 'seated against the rule', { (& $of 'rest').seat[0].companion.size = 'Large' }),
    @('a save with the rider at the own size', 'The save holds Medium on Huge', { (& $of 'save').saved.riderSize = 'Medium' }),
    @('a save with the Bear shrunk', 'The save holds Large on Large', { (& $of 'save').saved.mountSize = 'Large' }),
    @('a save on foot', 'mounted=False', { (& $of 'save').saved.mounted = $false }))) { Try-Plan 'bearboar-bear-saveboth' $c[0] $c[1] $c[2] }
foreach ($plan in 'horse-rear-large','mammoth-rear-large') { foreach ($c in @(
    @('a sound record, the animal turning during the windup', '', { }),
    @('a rider of the own size', 'hit-rear-rt has a rider Medium on an animal Huge', { (& $row 'hit-rear-rt').before[0].size = 'Medium' }),
    @('Enlarge Person over by the end of a strike', 'hit-front-tb has a rider Medium', { (& $row 'hit-front-tb').after[0].size = 'Medium' }),
    @('an animal that is only Large', 'on an animal Large', { (& $row 'hit-rear-tb').before[1].size = 'Large' }),
    @('an order that was not measured', 'hit-rear-rt was not measured at its order', { (& $of 'hit-rear-rt').PSObject.Properties.Remove('edge') }),
    @('an enemy that walked in while the order waited, in front in real time', 'at the click of hit-front-rt the enemy no longer stands where rear-rt put it', { & $near 'hit-front-rt' $true }),
    @('the same behind in real time', 'at the click of hit-rear-rt the enemy no longer stands', { & $near 'hit-rear-rt' $true }),
    @('the same behind in a turn', 'at the click of hit-rear-tb the enemy no longer stands', { & $near 'hit-rear-tb' $true }),
    @('the same in front in a turn', 'at the click of hit-front-tb the enemy no longer stands', { & $near 'hit-front-tb' $true }),
    @('an enemy that walked in between click and blow', 'the enemy of hit-front-rt moved 0.1 m at the blow', { & $near 'hit-front-rt' $false }),
    @('an enemy that walked in after the blow', 'the enemy of hit-front-tb moved 0.1 m after the blow', { (& $of 'hit-front-tb').edge.after.target[2] += 0.1 }),
    @('an enemy put 10 cm inside the reach', 'the enemy is -0.1 m beyond the reach at the click', { (& $of 'rear-rt').to[2] += 0.145; & $near 'hit-rear-rt' $true 0.145 }),
    @('an enemy put out of reach', 'the enemy is 0.1 m beyond the reach at the click', { (& $of 'rear-tb').to[2] -= 0.055; & $near 'hit-rear-tb' $true -0.055 }),
    @('a weapon of another range', 'm beyond the reach at the click', { (& $of 'look-front-rt').rules.range = 1.2 }),
    @('a reach of the game that is another', 'hit-rear-tb gives a reach of 9', { (& $of 'hit-rear-tb').edge.before.reach = 9 }),
    @('an animal that has not turned', 'at the click of hit-front-rt the enemy stands 180 degrees off the line ahead', { (& $of 'hit-front-rt').edge.before.heading = 0.0 }),
    @('an animal that turned to the enemy before the click', 'at the click of hit-rear-tb the enemy stands 180 degrees off the line behind', { (& $of 'hit-rear-tb').edge.before.heading = 180.0 }),
    @('an enemy at the side', 'degrees off the line behind', { (& $of 'hit-rear-rt').edge.before.heading = 40.0 }),
    @('no word of the direction', 'heading is no number', { (& $of 'hit-rear-rt').edge.before.heading = $null }),
    @('no strike', 'hit-front-rt made 0 attacks', { (& $of 'hit-front-rt').attacks = 0; (& $of 'hit-front-rt').acted = $false }),
    @('two strikes', 'hit-rear-rt holds 2 strikes', { $run.events += (& $blow 'hit-rear-rt') }),
    @('a strike of the animal alone', 'hit-rear-tb holds 0 strikes of the rider', { (& $blow 'hit-rear-tb').by = 'riderMount' }),
    @('a strike at somebody else', 'hit-front-tb holds 0 strikes', { (& $blow 'hit-front-tb').to = 'other' }),
    @('a strike of another order', 'The strike of hit-rear-rt is not that of its order', { (& $blow 'hit-rear-rt').order = 99 }),
    @('a strike out of turn as an opportunity', 'The strike of hit-front-tb is not that of its order', { (& $blow 'hit-front-tb').opportunity = $true }),
    @('a strike that does not say where they stood', 'does not say where the two stood', { (& $blow 'hit-rear-tb').PSObject.Properties.Remove('standing') }),
    @('an order never taken', 'hit-rear-rt does not say that its order was taken', { (& $of 'hit-rear-rt').edge.gates[1].gate = 'Unavailable' }),
    @('a step before the order was taken', 'The animal went 0.18 m before the order of hit-rear-tb', { (& $of 'hit-rear-tb').edge.gates[1].moved = 0.18 }),
    @('a step before the blow', 'The animal went 0.18 m in hit-rear-tb: at the blow', { (& $blow 'hit-rear-tb').standing.riderMount[1] = -0.18 }),
    @('a step after it', 'The animal went 0.18 m in hit-rear-tb: after the blow', { (& $of 'hit-rear-tb').edge.after.mount[2] = -0.18 }),
    @('a walk ordered for it', 'The pair was sent walking in hit-rear-rt', { $run.events += [pscustomobject]@{ step = 'hit-rear-rt'; k = 'command'; unit = 'riderMount'; type = 'UnitMoveTo' } }),
    @('a walk of a bystander', '', { $run.events += [pscustomobject]@{ step = 'hit-rear-rt'; k = 'command'; unit = 'owner'; type = 'UnitMoveTo' } }),
    @('a move action spent by the rider', 'hit-front-tb cost movement: 3', { (& $of 'hit-front-tb').edge.after.movement[0] = 3.0 }),
    @('a move action spent by the animal', 'hit-rear-rt cost movement: 0, 3', { (& $of 'hit-rear-rt').edge.after.movement[1] = 3.0 }),
    @('a five-foot step of the animal', 'hit-rear-tb cost movement: 0, 0, 0, 0.18', { (& $of 'hit-rear-tb').edge.after.movement[3] = 0.18 }),
    @('steps nobody counted in a turn', 'hit-rear-tb movement is no number', { (& $of 'hit-rear-tb').edge.before.movement[3] = $null }),
    @('a move action spent at the blow', 'At the blow of hit-front-rt riderMount had spent', { (& $blow 'hit-front-rt').standing.riderMount[3] = 3.0 }),
    @('a blow in somebody else''s turn', 'the blow of hit-rear-tb fell in the turn', { (& $blow 'hit-rear-tb').turn[1] = 'owner' }),
    @('an order in somebody else''s turn', 'hit-front-tb was ordered or ended in the turn of', { (& $of 'hit-front-tb').edge.before.turnOf = 'two' }),
    @('a fight in turns where real time was meant', 'the blow of hit-rear-rt fell in the turn', { (& $blow 'hit-rear-rt') | Add-Member turn @(1, 'rider', 1.0) }),
    @('somebody still mounted', 'did not end on foot', { $run.finish.mounted = 1 }))) { Try-Plan $plan $c[0] $c[1] $c[2] } }
Try-Plan 'mammoth-rear-large' 'the distance of the narrower Horse' 'the enemy is -0.198 m beyond the reach' { (& $of 'rear-rt').to[2] += 0.2433; & $near 'hit-rear-rt' $true 0.2433 }
# The loading run holds a rider to the drawn size that goes with the saved one (BearBoarCold.ps1), at every size.
foreach ($c in @(@('own size', 'Medium', 'Large', 1.0, $true), @('enlarged', 'Large', 'Huge', $grown, $true), @('reduced', 'Small', 'Medium', 0.66, $true), @('enlarged, drawn at the own size', 'Large', 'Huge', 1.0, $false), @('own size, drawn enlarged', 'Medium', 'Large', $grown, $false))) {
    $row = ConvertFrom-Json (ConvertTo-Json (New-BearSeat $c[1] $c[2] $true) -Depth 12); foreach ($axis in 'x','y','z') { $row.seat.riderWorldScale.$axis = $c[3]; $row.rig.worldScale.$axis = $c[3] }
    $said = $null; try { Assert-KmcSavedSeat $row 'loaded' 'medium-humanoid-bear-v1' } catch { $said = $_.Exception.Message }
    if ($(if ($c[4]) { $null -eq $said } else { $said -clike "*changed the rider's scale*" })) { $script:pass++; "PASS a loaded rider of $($c[0])" } else { $script:fail++; "FAIL a loaded rider of $($c[0]), said '$said'" }
}
"RESIZED RIDER PLANS PASS=$($script:pass) FAIL=$($script:fail) (offline)"
if ($script:fail) { exit 1 }
