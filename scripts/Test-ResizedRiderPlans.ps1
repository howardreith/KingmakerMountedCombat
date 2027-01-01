[CmdletBinding()]
param()
# The readers of the plans with a rider or a companion of changed size (runtime/cavalier-plans: bearboar-bear-reduced, small-enlarged, bearboar-bear-saveboth, bearboar-bear-savepairs with its load, mount-refusals, horse-rear-large, mammoth-rear-large) on made-up
# records: a sound one passes, and one with a single deliberate defect is refused for that defect. Offline; says nothing about the game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'; $script:pass = 0; $script:fail = 0; $grown = 1 / 0.66
$bear = 'a207eff7953731b44acf1a3fa4354c2d'; $horse = '4016c7db400ab721ff125aef9e65e202'; $over = 'This {0} is {1} now. The mount must be at least one size category larger than its rider. It can carry this {2} rider once it is {3} or larger.'
$ranCases = New-Object 'System.Collections.Generic.List[string]'
function Case([string]$Name, [scriptblock]$Body) { $ranCases.Add($Name); & $Body }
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
# Every drawn frame of both sizes changing at once, at sixty a second: the bodies grow and shrink over about a second, the seat crosses in a quarter of one.
function New-Together([bool]$Down, [int]$Rate = 60) {
    $rows = @(); $a = 0.7; $big = 1 / 0.66
    for ($i = 0; $i -lt 160; $i++) {
        $t = [Math]::Max(0, $i - 24) / [double]$Rate; $done = $(if ($i -lt 25) { 0.0 } else { 1 - [Math]::Exp(-4 * $t) }); $new = $i -ge 25; $share = [Math]::Min(1.0, $t / 0.25); if (-not $Down) { $done = 1 - $done; $share = 1 - $share }
        $rider = 1 - 0.34 * $done; $mount = $big - ($big - 1) * $done; $back = 1.17 * $a * $mount; $thigh = 0.404 * $rider; $over = (1 - $share) * (0.2993 * 0.90 + 0.30 * $thigh) + $share * 0.18 * $thigh; $small = $new -eq $Down
        $rows += ,@((1000 + $i), [Math]::Round(1.0 / $Rate, 4), $(if ($small) { 'Small' } else { 'Medium' }), $(if ($small) { 'Medium' } else { 'Large' }), $rider, $mount, (-not $small), 'pair', 2, @(0.0, ($back + $over), 0.05), @(0.0, $back, 0.1), @(0.0, (0.4 * $a * $mount), (0.1 * $mount)), @((-0.3 * $mount), (0.3 * $mount), (-0.3 * $mount), (0.3 * $mount)))
    }
    return @{ injected = $true; looked = $true; fault = $null; changedAt = 1025; frames = $rows; sizes = @{ rider = $(if ($Down) { 'Small' } else { 'Medium' }); mount = $(if ($Down) { 'Medium' } else { 'Large' }); riderDrawn = $(if ($Down) { 1.0 } else { 0.66 }); mountDrawn = $(if ($Down) { $big } else { 1.0 }) } }
}
function New-Reduced {
    return @{ units = @{ rider = @{ id = 'owner' } }; events = @(); finish = @{ mounted = 0 }; steps = @(@{ id = 'reduce'; result = (New-Together $true) }, @{ id = 'regrow'; result = (New-Together $false) }, (New-Step 'rest' (New-BearSeat 'Medium' 'Large' $true)), (New-Step 'less' (New-BearSeat 'Small' 'Medium' $true)), (New-Step 'walked' (New-BearSeat 'Small' 'Medium' $true) 30),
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
# The Dog looks round twice while it stands, once from beginning to end; each look: step, frame, clip, time, covered and all points of the left and the right boot.
function New-BootWatch([string]$On, [bool]$Alert, [int]$Moving) {
    $looks = New-Object 'System.Collections.Generic.List[object]'; $frame = 100; for ($i = 0; $i -lt 12; $i++) { $frame += 6; $looks.Add(@($On, $frame, '_idle00', [Math]::Round(0.2 * $i, 3), 3, 81, 0, 82)) }
    if ($Alert) { $On = $On -creplace '^stood-(.+)$','stand-$1-one'; foreach ($t in 1.9,2.0) { $frame++; $looks.Add(@($On, $frame, '_alert', $t, 0, 81, 0, 82)) }; for ($i = 0; $i -lt 20; $i++) { $frame++; $looks.Add(@($On, $frame, '_alert', [Math]::Round(0.02 + 0.08 * $i, 3), 9, 81, 0, 82)) } }
    $w = New-Watch $Moving; $w.frames = $looks.Count; $w.meshFrames = $looks.Count; $w.headFrames = $looks.Count; $w.bootCover.frames = $looks.Count; $w.bootCover.byFrame = $looks.ToArray(); $w.bootCover.byFrameLost = 0; return $w
}
function New-DogAlert {
    $steps = @((New-Step 'foot-own' (New-HalflingSeat 'dog' 'Small' $false $true)))
    foreach ($key in 'own','both') { $own = $key -ceq 'own'; $size = $(if ($own) { 'Small' } else { 'Medium' })
        $steps += @{ id = "on-$key"; result = @{ pair = @{ id = 'pair-dog'; generation = 3; rider = 'owner'; mount = 'pet-dog' } } }
        foreach ($at in 'seat','stood','rode') { $step = New-Step "$at-$key" (New-HalflingSeat 'dog' $size $true $own); $step.result.sinceLast = $(if ($at -ceq 'seat') { $null } else { New-BootWatch "$at-$key" ($at -ceq 'stood') $(if ($at -ceq 'rode') { 9 } else { 0 }) }); $steps += $step }
        $steps += @{ id = "off-$key"; result = @{ dismounted = $true } } }
    $steps += (New-Step 'foot-both' (New-HalflingSeat 'dog' 'Medium' $false))
    return @{ units = @{ rider = @{ id = 'owner' } }; events = @(); finish = @{ mounted = 0 }; steps = $steps }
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
# Two pairs in one save: the Horse beside the Bear, the state of each pair, the save of both and a load in which the Bear lost its growth.
$riderId = '11111111-1111-4111-8111-111111111111'; $bearId = '22222222-2222-4222-8222-222222222222'; $twoId = '33333333-3333-4333-8333-333333333333'; $horseId = '44444444-4444-4444-8444-444444444444'
$pairOne = '55555555-5555-4555-8555-555555555555'; $pairTwo = '66666666-6666-4666-8666-666666666666'; $sha = 'a' * 64
# A human on the Horse as OLD LAPTOP run 52783866633 recorded it twice: at the save, and later, with the breathing Horse 1.4 cm higher. This seat hangs on the Horse's Chest and
# has no measured back, so the record has no declaredSeatTop.
function New-PartnerSeat([bool]$Later = $false) {
    $at = $(if ($Later) { @{ hips = @{ x = 0.0183; y = 2.1867; z = 0.2835 }; pelvis = '(0.0201, 2.2314, 0.2799)'; chest = '(0.0000, 1.5209, 0.4745)'; above = 0.3614; head = 0.4705 } } else { @{ hips = @{ x = 0.0183; y = 2.1723; z = 0.2778 }; pelvis = '(0.0201, 2.2170, 0.2743)'; chest = '(0.0000, 1.5065, 0.4689)'; above = 0.3642; head = 0.4825 } })
    $row = @{ unit = 'second'; mounted = $true; riderOriginalSize = 'Medium'; riderSize = 'Medium'; mountControl = @{ visible = $true; enabled = $true; reason = '' }; pair = @{ id = $pairTwo; generation = 2 }; poseHealthy = $true; poseFailure = $null; poseProfile = 'medium-humanoid-horse-v1'; footClamps = 0; riderEntityDistance = 0.468
        rig = @{ skeleton = 'MaleHuman'; mirror = $false }; presentation = "relationship=Mounted;poseLease=True;animatedSeatObservedResidual=0;seatGeometry={pelvisMountLocal=$($at.pelvis);chestMountLocal=$($at.chest);mountRightWorld=(1.0000, 0.0000, 0.0000)};seatCalibration=settled;settleFrames=107"
        riderEntityFromMount = @{ x = 0.0; y = 1.425; z = 0.468 }; companion = @{ id = $horseId; blueprint = $horse; species = 'Horse'; size = 'Large'; pairProfile = 'medium-humanoid-horse-v1' }
        seat = @{ riderWorldScale = (Axes 1); surfacePoints = 3841; surfaceCentre = 0.0; hipsAboveSurface = $at.above; hips = $at.hips; riderRoot = @{ x = 0.0; y = 1.425; z = 0.468 }; besideBack = @{ leftKnee = -0.3368; rightKnee = 0.3735; leftFoot = -0.2476; rightFoot = 0.2842 }; legsOnOneSide = $false; headToTrunk = $at.head } }
    return $row
}
function New-PairUnit([string]$Id, [string]$Blueprint, [string]$Size, [string]$Own, [double]$Y, [double]$Z) { return @{ id = $Id; name = "unit $($Id[0])"; customName = $null; blueprint = $Blueprint; size = $Size; originalSize = $Own; level = 3; hp = 20; conscious = $true; dead = $false; inGame = $true; actions = @(0.0, 0.0, 0.0); reactionWait = 0.0; reactions = 1; position = @{ x = 10.0; y = $Y; z = $Z } } }
function New-PairState([bool]$First, [bool]$On, [string]$Mount, [int]$Owned, [int]$Frame) {
    $rider = $(if ($First) { $riderId } else { $twoId }); $pet = $(if ($First) { $bearId } else { $horseId }); $legal = $Mount -ceq 'Large'; $id = $(if ($First) { $pairOne } else { $pairTwo })
    $state = @{ frame = $Frame; gameSeconds = 100.0; paused = $false; inCombat = $false; mode = 'Default'; granted = $null; petOfRider = $pet; masterOfMount = $rider; activePair = $On; pairState = $(if ($On) { 'Mounted' } else { $null }); mounted = $On; pairId = $(if ($On) { $id } else { $null }); pairGeneration = $(if ($On) { 2 } else { $null }); pairRider = $(if ($On) { $rider } else { $null }); pairMount = $(if ($On) { $pet } else { $null })
        profile = $(if (-not $First) { 'medium-humanoid-horse-v1' } elseif ($legal) { 'medium-humanoid-bear-v1' } else { $null }); refusal = $(if ($First -and -not $legal) { $over -f 'Bear', $Mount, 'Medium', 'Large' } else { $null }); flatDistance = $(if ($On) { 0.1 } else { 1.4 })
        rider = (New-PairUnit $rider ('b' * 32) 'Medium' 'Medium' $(if ($On) { 6.2 } else { 5.0 }) 21.4); mount = (New-PairUnit $pet $(if ($First) { $bear } else { $horse }) $Mount $(if ($First) { 'Medium' } else { 'Large' }) 5.0 20.0)
        residue = @{ views = $true; poses = [int]$On; carried = $On; points = $(if ($Owned) { 2 } else { 0 }); owned = $Owned; held = $Owned -gt 0 } }
    return $state
}
$public = '26151090ad4744ea96dbb7e0537a4a7f'; $slotsOne = @(, @{ index = 3; id = $public; live = $true }); $slotsTwo = @(, @{ index = 1; id = $public; live = $true }); $none = @{ shells = 0; bindings = 0; requests = 0; accepted = 0; rejected = 0; refused = 0 }
function New-PairShots([string]$Look, [string[]]$Views, [int]$From) { $n = $From; return @(foreach ($view in $Views) { $n++; @{ error = $null; file = "movement-visuals/sprint5-bareback-$Look-$view.png"; sha256 = ('{0:x64}' -f $n); frame = $n } }) }
function New-PairSave {
    $other = New-PairState $false $true 'Large' 2 90; $other.slots = $slotsTwo; $saved = @{ riderId = $riderId; mountId = $bearId; profile = 'medium-humanoid-bear-v1'; pairId = $pairOne; gameSeconds = 100.0; riderSize = 'Medium'; mountSize = 'Large'; mounted = $true; manual = @{ sha256 = $sha } }
    $rest = New-BearSeat 'Medium' 'Large' $true; $rest.companion.id = $bearId; $rest.pair.id = $pairOne
    return @{ units = @{ rider = @{ id = $riderId }; second = @{ id = $twoId } }; events = @(); finish = @{ mounted = 2 }; steps = @(@{ id = 'rest'; do = 'observe'; result = @{ seat = @($rest, (New-PartnerSeat)); shots = (New-Shots) } }
        @{ id = 'bar'; do = 'shortcut'; result = @{ injected = $true; before = @(); place = 3; after = $slotsOne } }
        @{ id = 'save'; do = 'save'; result = @{ saved = $saved; atSave = (New-PairState $true $true 'Large' 2 90); committed = (New-PairState $true $true 'Large' 2 95); othersAtSave = @($other); othersCommitted = @($other); slotsAtSave = $slotsOne } }) }
}
function New-PairLoad {
    $foot = { param([string]$Look, [int]$From) $row = New-BearSeat 'Medium' 'Medium' $false; $row.companion.id = $bearId; @{ state = (New-PairState $true $false 'Medium' 1 $From); stateAfterRenders = (New-PairState $true $false 'Medium' 1 ($From + 20)); seat = @($row); shots = (New-PairShots "cold-$Look-rig-rider" @('side','other','front','rear','play') $From) } }
    $beside = { param([string]$Look, [int]$From) $p = New-PairState $false $true 'Large' 1 $From; $p.slots = $slotsTwo; @{ pairs = @($p); pairsAfterRenders = @($p); seat = @(New-PartnerSeat $true); shots = (New-PairShots "cold-other-$Look-quick-second" @('side','other','front','rear') $From) } }
    $watch = { param([int]$From, [int]$Party, [int]$Units) $seen = { param([string]$Id, [int]$At) @{ id = $Id; from = $At; most = @(0.0, 0.0, 0.0, 0.0); reactions = 1; mostReactions = 1; first = @(0.0, 0.0, 0.0, 0.0); at = 100.1; looks = 900 - ($At - $From) } }
        @{ from = $From; until = $From + 899; gap = 1; unrestored = 99; missed = 0; semanticRestores = $Units; rider = (& $seen $riderId $From); mount = (& $seen $bearId $From); party = @((& $seen $twoId $Party), (& $seen $horseId $Party)) } }
    $settled = @{ semanticRestores = 4; presentationRestores = 1; nativeLoadFailures = 0; nativeLoadFailure = $null; loadInFlight = $false }; $last = New-BearSeat 'Medium' 'Medium' $false; $last.companion.id = $bearId; $off = New-PairState $false $false 'Large' 0 1010
    return @{ owner = @{ id = 'foundation' }; bearBoarCold = @{ producer = 'cav08-plan-bearboar-bear-savepairs-01'; expect = 'on-foot'; waitSeconds = 10; riderId = $riderId; mountId = $bearId; profileId = 'medium-humanoid-bear-v1'; finished = $true; admitted = $true; riderFound = $true; mountFound = $true; loadedGameSeconds = 100.0
        restoration = $settled; restorationLater = $settled; restorationAfter = $settled; waitedGameSeconds = 10.1; transferMode = 'lapse'; dismountOrdered = $false; slots = $slotsOne; heardFrom = 50; heard = @{ until = 1040; rows = @(@{ n = 1; f = 60; k = 'prepared'; unit = 'somebody else' }) }; spent = (& $watch 100 101 2); ordered = (& $watch 1000 1000 4)
        lapse = @{ forced = $true; held = $true; frame = 100; phase = 'x'; semanticRestores = 4; presentationRestores = 0; owners = 0; loading = $true; riderSize = 'Medium'; sizeBefore = 'Large'; sizeAfter = 'Medium'; controls = $none }
        first = (& $foot 'first' 300); later = (& $foot 'later' 700); other = @{ first = (& $beside 'first' 400); later = (& $beside 'later' 800); off = @{ controlsBefore = $none; dismounted = $true; state = $off } }
        final = @{ state = (New-PairState $true $false 'Medium' 0 1030); row = $last }; controls = @{ shells = 1; bindings = 1; requests = 1; accepted = 1; rejected = 0; refused = 0 } } }
}
# The whole verdict of the load, on copies with one thing changed.
function Try-Load([string]$What, [string]$Why, [scriptblock]$Change) {
    $c = ConvertFrom-Json (ConvertTo-Json (New-PairLoad) -Depth 15); $b = $c.bearBoarCold; $f = ConvertFrom-Json (ConvertTo-Json @{ plan = (New-PairSave) } -Depth 15); $save = @($f.plan.steps | Where-Object { $_.id -ceq 'save' })[0].result
    $q = ConvertFrom-Json (ConvertTo-Json @{ scenario = 'bearboar-cold'; runId = 'cav08-bearboar-cold-bear-savepairs-01'; cavalierCold = @{ producerRunId = 'cav08-plan-bearboar-bear-savepairs-01'; mainId = 'm'; ownerId = 'o'; petId = 'p'; manual = @{ sha256 = $sha; area = ('c' * 32) } }
        bearBoarCold = @{ riderId = $riderId; mountId = $bearId; profileId = 'medium-humanoid-bear-v1'; waitSeconds = 10; expect = 'on-foot'; transfer = 'lapse'; roof = $false } } -Depth 6)
    $game = [pscustomobject]@{ cavalierIsolatedCold = $c; registeredRelationshipShellCount = 1; relationshipProcessBindingCount = 1; nativeCastRequestCount = 1; dispatchAcceptedCount = 1; dispatchRejectedCount = 0 }; $said = $null
    . $Change
    try { Assert-KmcBearBoarColdRequest $q; $null = Assert-KmcBearBoarColdEvidence $q $c -PassThru; $null = Assert-KmcBearBoarCold $q $c $f 6>$null; Assert-KmcBearBoarColdFinalControls $game
        if ((@(Get-KmcBearBoarColdControlOwners $c) -join ',') -cne "foundation,$twoId,$riderId") { throw 'owners' } } catch { $said = $_.Exception.Message }
    if ($(if ($Why) { $said -clike "*$Why*" } else { $null -eq $said })) { $script:pass++; Write-Output "PASS load of two pairs: $What" } else { $script:fail++; Write-Output "FAIL load of two pairs: $What, said '$said'" }
}
# Whom a rider cannot mount.
function New-Refusals {
    $click = { param([string]$Id, [string]$Rider, [string]$Mount, $Target, $Said, [string]$Reason) @{ id = $Id; result = @{ inCombat = $false; clicked = $false; ordered = $false; mounted = $false; riderSize = $Rider; mountSize = $Mount; reason = $Reason; warnings = @($Said); target = $Target } } }
    $ride = { param([string]$Id, [int]$N) @{ id = $Id; result = @{ pair = @{ id = "ride-$N"; generation = $N; rider = $riderId; mount = $bearId } } } }; $off = { param([string]$Id) @{ id = $Id; result = @{ dismounted = $true } } }
    $seated = New-BearSeat 'Medium' 'Large' $true; $seated.companion.id = $bearId; $small = New-BearSeat 'Large' 'Medium' $false; $small.companion.id = $bearId; $why = $over -f 'Bear', 'Medium', 'Large', 'Huge'; $small.mountControl.reason = $why; $small.companion.pairRefusal = $why; $body = 'A rider with a native Medium body has no seat on a Riding Dog.'
    return @{ units = @{ rider = @{ id = $riderId }; second = @{ id = $twoId } }; events = @(); finish = @{ mounted = 0 }; steps = @(@{ id = 'companion'; result = @{ companion = @{ id = $bearId } } }, @{ id = 'centipede'; result = @{ companion = @{ id = 'centipede' } } }
        (& $click 'strange' 'Medium' 'Large' @{ id = $horseId; blueprint = $horse; name = 'Horse'; master = $twoId; ownPet = $bearId; supported = 'horse'; polymorphed = $false; offered = $true; ownReady = $true } @("Mount target rejected: click the selected rider's exact active Bear.") '')
        (& $ride 'own' 2); (New-Step 'seated' $seated); (& $off 'off')
        (& $click 'smaller' 'Large' 'Medium' @{ id = $bearId; blueprint = $bear; name = 'Bear'; master = $riderId; ownPet = $bearId; supported = 'bear'; polymorphed = $false; offered = $true; ownReady = $false } @($why) $why)
        (New-Step 'smaller-seen' $small); (& $ride 'own-again' 3); (& $off 'off-again')
        (& $click 'seatless' 'Small' 'Medium' @{ id = 'centipede'; blueprint = ('d' * 32); name = 'AnimalCompanionUnitCentipede'; master = $twoId; ownPet = 'centipede'; supported = $null; polymorphed = $false; offered = $false; ownReady = $false } @() 'No supported companion.')
        (& $ride 'own-third' 4); (& $off 'off-third'); @{ id = 'dog'; result = @{ companion = @{ id = 'dog' } } }
        (& $click 'wrong-body' 'Small' 'Medium' @{ id = 'dog'; blueprint = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'; name = 'RidingDog'; master = $twoId; riderOriginalSize = 'Medium'; ownPet = 'dog'; supported = 'riding-dog'; polymorphed = $false; offered = $true; ownReady = $false } @($body) $body)
        @{ id = 'right-body'; result = @{ pair = @{ id = 'ride-5'; generation = 5; rider = $twoId; mount = 'dog' } } }; (& $off 'off-two'); (& $ride 'own-last' 6); (& $off 'off-last')) }
}
# The cases as the plan declares them, compared as the reader of a game compares them.
function Get-Declared([string]$Plan) { return @((ConvertFrom-Json ([IO.File]::ReadAllText((Join-Path $plans "$Plan.json")))).cases) }
function Try-Plan([string]$Plan, [string]$What, [string]$Why, [scriptblock]$Change, [string[]]$Without = @()) {
    $made = switch ($Plan) { 'bearboar-bear-reduced' { New-Reduced } 'small-enlarged' { New-Enlarged $Without } 'dog-alert' { New-DogAlert } 'horse-rear-large' { New-Edge (0.9 / 0.66) } 'mammoth-rear-large' { New-Edge (0.7 / 0.66 / 0.66) } 'bearboar-bear-savepairs' { New-PairSave } 'mount-refusals' { New-Refusals } default { New-Saved } }
    $run = ConvertFrom-Json (ConvertTo-Json $made -Depth 15); $of = { param($Step) @($run.steps | Where-Object { $_.id -ceq $Step })[0].result }; $row = { param($Step) @($run.steps | Where-Object { $_.id -ceq $Step })[0] }; $said = $null
    $blow = { param($Step) @($run.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq 'attack' })[0] }
    # The enemy $By metres nearer at the blow and after it, with the game's own distance; from the click on when $Click. Its place before the step and by the plan stays.
    $near = { param([string]$Step, [bool]$Click, [double]$By = 0.1) $e = (& $of $Step).edge; foreach ($at in @($(if ($Click) { $e.before }), $e.after)) { if ($null -ne $at) { $at.target = @($at.target[0], $at.target[1], ($at.target[2] + $By)); $at.pair -= $By } }
        $b = & $blow $Step; $b.standing.($b.to)[1] += $By; $last = (& $row $Step).after[2]; $last.at[2] += $By }
    . $Change; $ranCases.Clear(); try { $null = & (Join-Path $plans "$Plan.assert.ps1") $run; Assert-KmcPlanCases $ranCases.ToArray() @(Get-Declared $Plan) } catch { $said = $_.Exception.Message }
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
    @('a drop of the hips from one frame to the next', 'jump -0.224 m over the back within one frame', { foreach ($at in (& $of 'reduce').frames[60..159]) { $at[9][1] -= 0.224 } }),
    @('the old seat: down at once with the saddle', 'jump', { foreach ($at in (& $of 'reduce').frames[25..45]) { $at[9][1] = $at[10][1] + 0.18 * 0.404 * $at[4] } }),
    @('up at once with the saddle', 'jump', { foreach ($at in (& $of 'regrow').frames[25..45]) { $at[9][1] = $at[10][1] + 0.27 + 0.12 * $at[4] } }),
    @('hips and back that jump together', "moved the rider's hips 0.295 m", { foreach ($at in (& $of 'reduce').frames[50..159]) { $at[9][1] += 0.3; $at[10][1] += 0.3 } }),
    @('a leg across the back for one frame', 'drew a leg across the back in frame 1040', { (& $of 'reduce').frames[40][12][0] = 0.05 }),
    @('a foot across the back for one frame', 'drew a leg across the back in frame 1031', { (& $of 'regrow').frames[31][12][3] = -0.01 }),
    @('a leg thrown out for one frame', 'threw a leg', { (& $of 'reduce').frames[40][12][1] += 0.2 }),
    @('the place for the rules gone for one frame', 'place for the rules -1.', { (& $of 'reduce').frames[33][11][2] -= 1.4 }),
    @('the place for the rules that wanders off', "where the animal's drawn size puts it", { $i = 0; foreach ($at in (& $of 'reduce').frames[30..159]) { $i++; $at[11][2] -= [Math]::Min(1.0, 0.03 * $i) } }),
    @('the place for the rules in the middle of the grown animal for one frame', "place for the rules 0 m ahead", { (& $of 'reduce').frames[24][11][2] = 0.0 }),
    @('the same after the change', "place for the rules 0 m ahead", { (& $of 'reduce').frames[150][11][2] = 0.0 }),
    @('the place for the rules left as far ahead as on the grown animal', "where the animal's drawn size puts it", { foreach ($at in (& $of 'reduce').frames[25..159]) { $at[11][2] = 0.1515 } }),
    @('the place for the rules a hand aside for one frame', '0.1 m aside', { (& $of 'regrow').frames[70][11][0] = 0.1 }),
    @('the place for the rules in the middle all the time', 'not 0.1 m', { foreach ($at in (& $of 'reduce').frames) { $at[11][2] = 0.0 } }),
    @('thirty frames a second', '', { $slow = ConvertFrom-Json (ConvertTo-Json (New-Together $true 30) -Depth 8); (& $row 'reduce').result = $slow }),
    @('thirty frames a second, in the middle for one', "place for the rules 0 m ahead", { $slow = ConvertFrom-Json (ConvertTo-Json (New-Together $true 30) -Depth 8); $slow.frames[24][11][2] = 0.0; (& $row 'reduce').result = $slow }),
    @('a frame left out', 'missed the frames between 1033 and 1035', { $r = & $of 'reduce'; $r.frames = @($r.frames[0..33]) + @($r.frames[35..159]) }),
    @('only the seat at rest before and after', 'missed the frames between', { $r = & $of 'reduce'; $r.frames = @($r.frames[0..24]) + @($r.frames[60..159]) }),
    @('one size a frame before the other', 'one body with its new size and the other with its old one', { (& $of 'reduce').frames[25][3] = 'Large' }),
    @('the sizes changed when the bodies had already moved', 'already drawn', { (& $of 'reduce').sizes.riderDrawn = 0.8 }),
    @('a saddle that comes off later', '5 frames after the sizes', { foreach ($at in (& $of 'reduce').frames[25..29]) { $at[6] = $true } }),
    @('a saddle that never comes', 'never', { foreach ($at in (& $of 'regrow').frames) { $at[6] = $false } }),
    @('another pair for one frame', 'drew another pair or none in frame 1026', { (& $of 'reduce').frames[26][7] = 'other' }),
    @('no pair for one frame', 'drew another pair or none in frame 1026', { (& $of 'reduce').frames[26][7] = $null }),
    @('a long frame', 'has a frame of 0.3 s', { (& $of 'reduce').frames[26][1] = 0.3 }),
    @('long frames before the change and long after it', '', { foreach ($at in 4, 13, 24, 70, 120) { (& $of 'reduce').frames[$at][1] = 0.24 }; (& $of 'regrow').frames[60][1] = 0.24 }),
    @('a long frame that is the change', 'has a frame of 0.12 s (1025)', { (& $of 'reduce').frames[25][1] = 0.12 }),
    @('a long frame on the way back into the saddle', 'has a frame of 0.12 s (1040)', { (& $of 'regrow').frames[40][1] = 0.12 }),
    @('a long frame just within half a second', 'has a frame of 0.12 s (1053)', { (& $of 'reduce').frames[53][1] = 0.12 }),
    @('a frame too long even at rest', 'has a frame of 0.31 s', { (& $of 'reduce').frames[120][1] = 0.31 }),
    @('a small drop hidden in a long frame at rest', 'jump -0.03 m over the back', { $r = & $of 'reduce'; $r.frames[120][1] = 0.24; foreach ($at in $r.frames[120..159]) { $at[9][1] -= 0.03 } }),
    @('a leg moved in a long frame at rest', 'threw a leg 0.04 m', { $r = & $of 'reduce'; $r.frames[120][1] = 0.24; foreach ($at in $r.frames[120..159]) { $at[12][1] += 0.04 } }),
    @('hips and back moved together in a long frame at rest', "moved the rider's hips 0.06 m", { $r = & $of 'reduce'; $r.frames[120][1] = 0.24; foreach ($at in $r.frames[120..159]) { $at[9][1] += 0.06; $at[10][1] += 0.06 } }),
    @('a small drop hidden in a long frame before the change', 'jump', { $r = & $of 'reduce'; $r.frames[12][1] = 0.24; foreach ($at in $r.frames[0..11]) { $at[9][1] += 0.03 } }),
    @('an end before the bodies are at their size', 'ends with bodies drawn', { $r = & $of 'reduce'; $r.frames = @($r.frames[0..71]) }),
    @('an end right after the change', 'drawn frames', { $r = & $of 'reduce'; $r.frames = @($r.frames[0..40]) }),
    @('no frames before the change', 'with ten before it', { $r = & $of 'reduce'; $r.frames = @($r.frames[20..159]) }),
    @('a watch that broke', 'was not watched to its end', { (& $of 'regrow').fault = 'x' }),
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
$twist = { param($Watch) , @($Watch.bootCover.byFrame | Where-Object { [string]$_[2] -ceq '_alert' -and [double]$_[3] -ge 0.7 -and [double]$_[3] -lt 0.78 })[0] }
foreach ($c in @(
    @('a sound record', '', { }),
    @('the left boot at the worst frame of run 52913095104', 'left boot at rest, own, was covered to 0.337', { $w = (& $of 'stood-own').sinceLast; $look = & $twist $w; $look[4] = 34; $look[5] = 101 }),
    @('the same for one frame of the grown pair', 'left boot at rest, both, was covered', { $w = (& $of 'stood-both').sinceLast; (& $twist $w)[4] = 21 }),
    @('the right boot for one frame', 'right boot at rest, own, was covered', { $w = (& $of 'stood-own').sinceLast; (& $twist $w)[6] = 21 }),
    @('a covered boot under way', 'left boot under way, both, was covered', { (& $of 'rode-both').sinceLast.bootCover.byFrame[3][4] = 40 }),
    @('a peak that no look shows', 'was covered to 0.3', { (& $of 'stood-own').sinceLast.bootCover.left = 0.3 }),
    @('a quarter exactly', '', { $w = (& $of 'stood-own').sinceLast; $look = & $twist $w; $look[4] = 20; $look[5] = 80 }),
    @('a Dog that never looks round', 'was not seen looking round on the alert at rest, own', { foreach ($look in (& $of 'stood-own').sinceLast.bootCover.byFrame) { $look[2] = '_idle00' } }),
    @('an alert seen from its middle on', 'was not seen looking round', { foreach ($look in (& $of 'stood-both').sinceLast.bootCover.byFrame) { if ([string]$look[2] -ceq '_alert' -and [double]$look[3] -lt 0.5) { $look[2] = '_idle02' } } }),
    @('an alert that broke off', 'was not seen looking round', { foreach ($look in (& $of 'stood-both').sinceLast.bootCover.byFrame) { if ([string]$look[2] -ceq '_alert' -and [double]$look[3] -gt 0.6 -and [double]$look[3] -lt 1.8) { $look[2] = '_idle02' } } }),
    @('an alert with one drawn frame missing', 'was not seen looking round', { $cover = (& $of 'stood-own').sinceLast.bootCover; foreach ($look in $cover.byFrame) { if ([string]$look[2] -ceq '_alert' -and [double]$look[3] -ge 0.5) { $look[1] = [int]$look[1] + 1 } } }),
    @('an alert first seen within the twist', 'was not seen looking round', { foreach ($look in (& $of 'stood-own').sinceLast.bootCover.byFrame) { if ([string]$look[2] -ceq '_alert' -and [double]$look[3] -lt 0.25) { $look[2] = '_idle02' } } }),
    @('an alert seen while the Dog rode', 'was not seen looking round', { foreach ($look in (& $of 'stood-own').sinceLast.bootCover.byFrame) { $look[0] = 'ride-own' } }),
    @('a look that was counted and not measured', 'were written down', { $watch = (& $of 'stood-own').sinceLast; $watch.frames++; $watch.headFrames++ }),
    @('an alert with too few looks in the twist', 'was not seen looking round', { foreach ($look in (& $of 'stood-own').sinceLast.bootCover.byFrame) { if ([string]$look[2] -ceq '_alert' -and [double]$look[3] -gt 0.4 -and [double]$look[3] -lt 0.8) { $look[3] = 0.95 } } }),
    @('a look that was not written down', 'were written down', { $w = (& $of 'stood-own').sinceLast; $w.bootCover.byFrame = @($w.bootCover.byFrame | Select-Object -Skip 1) }),
    @('a look counted as lost', 'were written down', { (& $of 'stood-own').sinceLast.bootCover.byFrameLost = 1 }),
    @('a record without the looks', 'were written down', { (& $of 'stood-own').sinceLast.bootCover.PSObject.Properties.Remove('byFrameLost') }),
    @('a look at half a boot', 'too few points', { (& $of 'stood-own').sinceLast.bootCover.byFrame[2][5] = 39 }),
    @('a look without the saddle', 'faces of a saddle', { (& $of 'stood-own').sinceLast.bootCover.leather = 0 }),
    @('nobody asked for the boots', 'whether the boots were covered', { (& $of 'stood-own').sinceLast.bootCover = $null }),
    @('a fault while it was measured', 'was measured on', { (& $of 'rode-own').sinceLast.meshFault = 'x' }),
    @('both legs on one side', 'on one side', { (& $of 'stood-both').sinceLast.framesLegsOnOneSide = 1 }),
    @('a Dog that moved while it should have stood', 'The Dog moved in 3 looks', { (& $of 'stood-own').sinceLast.moving = 3 }),
    @('a Dog that never moved', 'was seen moving in 2 looks', { (& $of 'rode-own').sinceLast.moving = 2 }),
    @('a pair replaced under way', 'replaced the pair', { (& $of 'stood-both').seat[0].pair.generation = 4 }),
    @('another Dog', 'attached another pair', { (& $of 'on-both').pair.mount = 'pet-other' }),
    @('a Dog that did not grow', 'times its own size', { foreach ($at in 'seat','stood','rode') { $c = (& $of "$at-both").seat[0].companion; foreach ($axis in 'x','y','z') { $c.viewScale.$axis = 0.9 } } }),
    @('a still look with a covered boot', 'has its left boot covered', { (& $of 'seat-both').seat[0].seat.riderMesh.bootCover.left.covered = 21 }),
    @('no dismount', 'did not dismount', { (& $of 'off-both').dismounted = $false }),
    @('still mounted at the end', 'still mounted', { $run.finish.mounted = 1 }))) { Try-Plan 'dog-alert' $c[0] $c[1] $c[2] }
$missed = @(foreach ($name in @('dog','wolf','elk','smilodon','leopard','monitorlizard' | ForEach-Object { "bearboar-$_-halforc" }) + 'bearboar-wolf-tall' + 'bearboar-leopard-tall') {
    $up = $false; $held = 0
    foreach ($step in ([IO.File]::ReadAllText((Join-Path $plans "$name.json")) | ConvertFrom-Json).steps) {
        if ($step.do -ceq 'dismount') { $up = $false }
        if ($code::LookedAtThroughout($name, [string]$step.id) -ne $up) { "$name $($step.id)" }
        if ($up) { $held++ }
        if ($step.do -ceq 'mount') { $up = $true }
    }
    if ($held -lt 14) { "$name has only $held mounted steps" }
})
Test-That "a look is due in every step between Mount and dismount of those eight plans, and in no other$(if ($missed) { ': ' + ($missed -join ', ') })" ($missed.Count -eq 0)
$sound = { param([hashtable]$Other) $v = @{ vertices = 2922; triangles = 2894; spine = 0.139; belly = 0.0; head = 0.074; knee = 0.086; foot = 0.082; coat = $true; still = $true }; foreach ($k in $Other.Keys) { $v[$k] = $Other[$k] }; $code::Unsound($v.vertices, $v.triangles, $v.spine, $v.belly, $v.head, $v.knee, $v.foot, $v.coat, $v.still) }
Test-That 'a look counts as measured only when its own measure can be trusted' ($null -eq (& $sound @{}) -and (& $sound @{ vertices = 1999 }) -clike '1999 points*' -and (& $sound @{ triangles = 999 }) -clike '*999 faces*' -and (& $sound @{ spine = 0.049 }) -clike 'the skin test*' -and (& $sound @{ spine = $null }) -clike 'the skin test*' -and
    (& $sound @{ belly = 0.02 }) -clike 'the skin test*' -and $null -eq (& $sound @{ belly = 0.02; still = $false }) -and (& $sound @{ belly = $null; still = $false }) -clike 'the skin test*' -and (& $sound @{ head = 0.21 }) -clike '*off its own bones*' -and (& $sound @{ knee = $null }) -clike '*off its own bones*' -and
    (& $sound @{ foot = 0.3 }) -clike '*off its own bones*' -and (& $sound @{ coat = $false }) -clike 'no live coat*')
Test-That 'two shins that cross are no seat' ($code::Crossed(-0.2, 0.2, 0.2, -0.2) -and -not $code::OneSide(-0.2, 0.2, 0.2, -0.2) -and $code::Crossed(0.2, -0.2, 0.2, 0.1) -and -not $code::Crossed(-0.2, 0.2, -0.3, 0.3) -and -not $code::Crossed(0.2, -0.2, 0.3, -0.3))
Test-That 'crossed legs count from the first frame after the Mount order on, and in every look of the older plans' ($code::LegsAreDue('bearboar-wolf-tall', 'hit-pair') -and $code::LegsAreDue('bearboar-wolf-tall', 'settle') -and $code::LegsAreDue('bearboar-elk-halforc', 'settle-elf-female-0') -and
    -not $code::LegsAreDue('bearboar-wolf-tall', 'up') -and -not $code::LegsAreDue('bearboar-elk-halforc', 'on-elf-female-0') -and $code::LegsAreDue('bearboar-wolf-bodies', 'on') -and $code::LegsAreDue('bearboar-smilodon-tall', 'up'))
Test-That 'a watch ends where another rider or another rule begins, in those plans alone' ($code::EndsWatch('bearboar-wolf-tall', 'dismount', 'off') -and $code::EndsWatch('bearboar-wolf-tall', 'mount', 'up') -and $code::EndsWatch('bearboar-wolf-tall', 'inject', 'release') -and $code::EndsWatch('bearboar-wolf-tall', 'observe', 'rest') -and $code::EndsWatch('bearboar-elk-halforc', 'mount', 'on-elf-female-0') -and $code::EndsWatch('bearboar-elk-halforc', 'dismount', 'off-elf-female-0') -and
    -not $code::EndsWatch('bearboar-elk-halforc', 'wait', 'settle-elf-female-0') -and -not $code::EndsWatch('bearboar-wolf-tall', 'wait', 'settle') -and -not $code::EndsWatch('bearboar-elk-halforc', 'wait', 'still-elf-female-0') -and -not $code::EndsWatch('bearboar-wolf-tall', 'observe', 'ran') -and -not $code::EndsWatch('bearboar-wolf-bodies', 'dismount', 'off') -and -not $code::EndsWatch('bearboar-wolf-bodies', 'mount', 'on') -and -not $code::EndsWatch('bearboar-smilodon-tall', 'observe', 'rest'))
Test-That 'a missing look is told in those plans alone' (-not $code::LookedAtThroughout('bearboar-wolf-bodies', 'stand') -and -not $code::LookedAtThroughout('bearboar-dog-bodies', 'settle-x') -and -not $code::LookedAtThroughout('bearboar-dog-bodies', 'still-x') -and -not $code::LookedAtThroughout('bearboar-smilodon-tall', 'run') -and -not $code::LookedAtThroughout($null, 'run') -and -not $code::LookedAtThroughout('bearboar-dog-halforc', $null))
Test-That 'a drawn rider counts as measured only when whole' ($null -eq $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(60, 55), @(60, 55)) -and $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(60, 0), @(60, 0)) -clike '60 and 0 points were drawn on the shins, 60 and 0 on the boots' -and $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(60, 40), @(60, 40)) -clike '120 and 80*' -and $code::Unmeasured($false, 0.01, 0, 0, 0, 0, @(60, 60), @(60, 60)) -clike '*merged*' -and $code::Unmeasured($true, $null, 0, 0, 0, 0, @(60, 60), @(60, 60)) -clike '*merged*' -and $code::Unmeasured($true, 0.03, 0, 0, 0, 0, @(60, 60), @(60, 60)) -clike '*merged*' -and $code::Unmeasured($true, 0.01, 1, 0, 0, 0, @(60, 60), @(60, 60)) -clike '1 drawn*' -and $code::Unmeasured($true, 0.01, 0, 1, 0, 0, @(60, 60), @(60, 60)) -clike '1 covers*' -and $code::Unmeasured($true, 0.01, 0, 0, 1, 0, @(60, 60), @(60, 60)) -clike '*1 unread*' -and $code::Unmeasured($true, 0.01, 0, 0, 0, 1, @(60, 60), @(60, 60)) -clike '*1 of the mount' -and
    $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(120, 120), @(0, 0)) -clike '120 and 120 points were drawn on the shins, 0 and 0 on the boots' -and $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(120, 120), @(1, 0)) -clike '*1 and 0 on the boots' -and
    $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(0, 1), @(120, 120)) -clike '0 and 1 points*' -and $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(1, 0), @(120, 120)) -clike '1 and 0 points*' -and $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(120, 120), @(0, 1)) -clike '*0 and 1 on the boots' -and
    $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(30, 60), @(29, 60)) -clike '59 and 120 points*' -and $null -eq $code::Unmeasured($true, 0.01, 0, 0, 0, 0, @(119, 1), @(1, 119)))
Test-That 'one drawn frame counts once in the plans of the riders nobody had seated, and elsewhere as before' ($code::OncePerFrame('bearboar-wolf-tall') -and $code::OncePerFrame('bearboar-leopard-tall') -and $code::OncePerFrame('bearboar-dog-halforc') -and -not $code::OncePerFrame('bearboar-dog-tall') -and -not $code::OncePerFrame('bearboar-dog-bodies') -and -not $code::OncePerFrame('halforc') -and -not $code::OncePerFrame($null))
Test-That 'every frame of the alert counts, in its own plan alone' ($code::EveryFrameOfAClip('dog-alert', '_alert') -and -not $code::EveryFrameOfAClip('dog-alert', '_idle00') -and -not $code::EveryFrameOfAClip('dog-alert', $null) -and -not $code::EveryFrameOfAClip('small-enlarged', '_alert') -and $code::WatchesBoots('dog-alert') -and -not $code::WatchesBoots('small-saddles'))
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
foreach ($c in @(
    @('a sound record', '', { }),
    @('the first pair alone', 'saw 0 others', { (& $of 'save').othersAtSave = @() }),
    @('the other pair not mounted', 'not the one measured', { (& $of 'save').othersCommitted[0].mounted = $false }),
    @('another pair at the save', 'not the one measured', { (& $of 'save').othersAtSave[0].pairId = 'x' }),
    @('a Bear without its growth', 'does not hold the first pair at its sizes', { (& $of 'save').saved.mountSize = 'Medium' }),
    @('a bar without controls', 'The first rider at the save holds the public Mount control 0 time(s)', { (& $of 'save').slotsAtSave = @() }),
    @('a control that did not stay', 'after the drag holds the public Mount control 0 time(s)', { (& $of 'bar').after = @() }),
    @('a control elsewhere than dragged', 'did not stay where it was dragged', { (& $of 'bar').place = 5 }),
    @('a control there before the drag', 'did not stay where it was dragged', { (& $of 'bar').before = @([pscustomobject]@{ index = 0; id = $public; live = $true }) }),
    @('a control moved before the save', 'moved before the save', { (& $of 'save').slotsAtSave[0].index = 0 }),
    @('a bar with the hidden Mount instead of the public control', 'holds the public Mount control 0 time(s) and 1 other', { (& $of 'save').slotsAtSave[0].id = 'x' }),
    @('the public control twice', 'holds the public Mount control 2 time(s)', { (& $of 'save').othersAtSave[0].slots = @((& $of 'save').othersAtSave[0].slots) + @([pscustomobject]@{ index = 5; id = $public; live = $true }) }),
    @('a dead control', 'dead Mount control', { (& $of 'save').othersAtSave[0].slots[0].live = $false }))) { Try-Plan 'bearboar-bear-savepairs' $c[0] $c[1] $c[2] }
foreach ($c in @(
    @('a sound record', '', { }),
    @('the growth never taken', 'not taken during the load', { $b.lapse = $null }),
    @('the growth taken too late', 'not between the two halves', { $b.lapse.presentationRestores = 1 }),
    @('the growth taken before all four were back', 'not between the two halves', { $b.lapse.semanticRestores = 2 }),
    @('a pair already live when it was taken', 'not between the two halves', { $b.lapse.owners = 2 }),
    @('a Bear that kept its size', 'went from Large to Large', { $b.lapse.sizeAfter = 'Large' }),
    @('both pairs lost', 'other pairs, not one', { $b.other.first.pairs = @() }),
    @('both pairs shown', 'showed 2 pair(s)', { foreach ($r in $b.restoration, $b.restorationLater, $b.restorationAfter) { $r.presentationRestores = 2 } }),
    @('only one pair given back', 'restored 2 unit(s)', { foreach ($r in $b.restoration, $b.restorationLater, $b.restorationAfter) { $r.semanticRestores = 2 } }),
    @('the first pair still held', 'holds not exactly the other pair', { $b.first.state.residue.owned = 2 }),
    @('a pose left on the rider on foot', 'left something of the lost pair behind', { $b.later.state.residue.poses = 1 }),
    @('the rider left in the air', 'over its companion''s ground', { foreach ($s in $b.first.state, $b.first.stateAfterRenders) { $s.rider.position.y = 6.3 } }),
    @('no reason for the refusal', 'gives no reason', { $b.first.state.refusal = '' }),
    @('refused for another reason', 'another reason than its size', { $b.first.state.refusal = 'Polymorphed.' }),
    @('the other pair under a new identity', 'saved was', { foreach ($l in $b.other.first, $b.other.later) { foreach ($p in @($l.pairs) + @($l.pairsAfterRenders)) { $p.pairId = '77777777-7777-4777-8777-777777777777' }; $l.seat[0].pair.id = '77777777-7777-4777-8777-777777777777' } }),
    @('the other pair replaced during the wait', 'changed its pairGeneration', { $b.other.later.pairs[0].pairGeneration = 3 }),
    @('an unhealthy seat of the other pair', 'not a healthy seat', { $b.other.later.seat[0].poseHealthy = $false }),
    @('the other pair higher in its seat', "0.05 m from the saved seat", { $b.other.later.seat[0].seat.hips.y += 0.05 }),
    @('the other pair a hand further back', "from the saved seat, measured from the Horse's Chest", { $b.other.later.seat[0].seat.hips.z -= 0.03 }),
    @('the other seat right for the ground and wrong for the Horse', "from the saved seat, measured from the Horse's Chest", { $b.other.later.seat[0].presentation = $b.other.later.seat[0].presentation.Replace('(0.0000, 1.5209, 0.4745)', '(0.0000, 1.4700, 0.4745)') }),
    @('the other rider''s place for the rules moved', "place for the rules is", { $b.other.later.seat[0].riderEntityFromMount.z = 0.44 }),
    @('the other body off its place for the rules', "place for the rules is", { $b.other.later.seat[0].seat.riderRoot.z = 0.44 }),
    @('the other seat not settled', 'before its seat had settled', { $b.other.later.seat[0].presentation = $b.other.later.seat[0].presentation.Replace('=settled', '=provisional') }),
    @('no word of the Horse''s Chest', "does not say where the Horse's Chest is", { $b.other.later.seat[0].presentation = $b.other.later.seat[0].presentation.Replace('chestMountLocal', 'x') }),
    @('the other rider in another body', 'came back with another body', { $b.other.later.seat[0].rig.skeleton = 'FemaleHuman' }),
    @('a paid move action of the other rider', 'less of its actions', { $b.spent.party[0].most[1] = 3.0 }),
    @('a lost reaction of the other animal', 'lost a reaction', { $b.ordered.party[1].reactions = 0 }),
    @('the other pair not watched', 'was not watched', { $b.spent.party = @() }),
    @('holes in the watch', 'has holes', { $b.spent.party[0].looks = 40 }),
    @('a watch that began late', 'has holes', { $b.spent.party[0].from = 200; $b.spent.party[0].looks = 800 }),
    @('the other bar rearranged', "The other rider's Mount control moved", { $b.other.first.pairs[0].slots[0].index = 7 }),
    @('the other control dead', 'dead Mount control', { $b.other.later.pairs[0].slots[0].live = $false }),
    @('the other control twice', 'holds the public Mount control 2 time(s)', { $b.other.first.pairs[0].slots = @($b.other.first.pairs[0].slots) + @([pscustomobject]@{ index = 5; id = $public; live = $true }) }),
    @('the bar of the rider on foot emptied', 'The rider on foot holds the public Mount control 0', { $b.slots = @() }),
    @('the control of the rider on foot moved', 'rider on foot moved', { $b.slots[0].index = 4 }),
    @('the control of the rider on foot dead', 'dead Mount control', { $b.slots[0].live = $false }),
    @('a preparation with nothing owed, of the surviving rider', "prepared a saved unit or let it act (prepared of $twoId", { $b.heard.rows += [pscustomobject]@{ n = 2; f = 120; k = 'prepared'; unit = $twoId } }),
    @('a preparation of the rider on foot', "prepared of $riderId", { $b.heard.rows += [pscustomobject]@{ n = 2; f = 120; k = 'prepared'; unit = $riderId } }),
    @('a preparation of a mount', "prepared of $horseId", { $b.heard.rows += [pscustomobject]@{ n = 2; f = 120; k = 'prepared'; unit = $horseId } }),
    @('nobody listening', 'Nobody listened', { $b.heard = $null }),
    @('listening from after the load', 'Nobody listened', { $b.heardFrom = 100 }),
    @('listening that ended early', 'Nobody listened', { $b.heard.until = 900 }),
    @('listening that broke', 'listening for preparations broke', { $b.heard.rows += [pscustomobject]@{ n = 2; k = 'fault'; error = 'x' } }),
    @('a reaction given to the rider on foot', 'The first rider had 1 to 2 reactions', { $b.spent.rider.mostReactions = 2 }),
    @('a reaction given to the surviving mount', 'The other mount had 1 to 2 reactions', { $b.spent.party[1].mostReactions = 2 }),
    @('a reaction given later on', 'The other rider was given a reaction later on', { $b.ordered.party[0].mostReactions = 2 }),
    @('a move action owed and given back', 'The other rider was given an action back', { $save.othersCommitted[0].rider.actions[1] = 3.0 }),
    @('an action of the rider on foot given back', 'The first rider was given an action back', { $save.committed.rider.actions[0] = 6.0 }),
    @('an action run off with the clock', '', { foreach ($s in $save.othersCommitted[0], $save.othersAtSave[0]) { $s.rider.actions[1] = 3.0 }; $b.spent.party[0].first[1] = 2.9; $b.spent.party[0].most[1] = 2.9 }),
    @('no word of what came back', 'was not recorded', { $b.spent.mount.first = $null }),
    @('an order before the first one', 'before the first order', { $b.other.off.controlsBefore.requests = 1 }),
    @('no dismount of the other pair', 'did not get off', { $b.other.off.dismounted = $false }),
    @('a second order', 'native control count', { $b.controls.requests = 2 }),
    @('the first rider dismounted by an order', 'did not come off by itself', { $b.dismountOrdered = $true }),
    @('pictures of the other pair missing', 'usable pictures', { $b.other.first.shots = @() }),
    @('an ordinary request for this run', 'cold selection', { $q.bearBoarCold.transfer = 'none' }),
    @('a pair expected back', 'cold selection', { $q.bearBoarCold.expect = 'restored' }))) { Try-Load $c[0] $c[1] $c[2] }
foreach ($c in @(
    @('a sound record', '', { }),
    @('the own animal clicked', "is not the other rider's", { (& $of 'strange').target.ownPet = $horseId }),
    @('another''s animal that is too small as well', 'the size alone would refuse it', { (& $of 'strange').mountSize = 'Medium' }),
    @('another''s animal without a seat', 'has no seat either', { (& $of 'strange').target.supported = $null }),
    @('a rider whose own control was off', 'not what refused the click', { (& $of 'strange').target.ownReady = $false }),
    @('a refusal without a word', 'strange told the player', { (& $of 'strange').warnings = @() }),
    @('equal sizes instead of a smaller mount', 'not smaller', { (& $of 'smaller').riderSize = 'Medium' }),
    @('a smaller mount refused for its body', 'smaller told the player', { (& $of 'smaller').warnings = @('Mount body rig needs seat calibration.') }),
    @('a Mount control still ready on the smaller mount', 'its Mount control was ready', { (& $of 'smaller').target.ownReady = $true }),
    @('a transformed body', 'two natural bodies', { (& $of 'smaller').target.polymorphed = $true }),
    @('a seatless animal of the rider''s size', 'the size alone would refuse it', { (& $of 'seatless').mountSize = 'Small' }),
    @('a seatless animal offered', 'Mount was offered', { (& $of 'seatless').target.offered = $true }),
    @('a Centipede with a seat', "with the seat 'x'", { (& $of 'seatless').target.supported = 'x' }),
    @('a natively Small body refused', 'by nature Small', { (& $of 'wrong-body').target.riderOriginalSize = 'Small' }),
    @('a Medium body on a Dog of its size', 'the size alone would refuse it', { (& $of 'wrong-body').riderSize = 'Medium' }),
    @('the wrong body refused for its size', 'wrong-body told the player', { (& $of 'wrong-body').warnings = @($why) }),
    @('another''s Dog', "not the rider's own Riding Dog", { (& $of 'wrong-body').target.master = $riderId }),
    @('a Dog without a seat', "not the rider's own Riding Dog", { (& $of 'wrong-body').target.supported = $null }),
    @('no control for the wrong body', 'had no Mount control for the Dog', { (& $of 'wrong-body').target.offered = $false }),
    @('the right body on another Dog', 'did not ride the same Dog', { (& $of 'right-body').pair.mount = 'x' }),
    @('the same ride counted twice', 'not a new ride', { (& $of 'own-again').pair.id = 'ride-2' }),
    @('a blow while refused', 'rule event', { $run.events = @([pscustomobject]@{ k = 'attack'; step = 'smaller' }) }))) { Try-Plan 'mount-refusals' $c[0] $c[1] $c[2] }
# The order of the cases, compared as the reader of a game compares it: swapped or missing ones fail, for every plan here.
foreach ($plan in 'bearboar-bear-reduced','small-enlarged','dog-alert','bearboar-bear-saveboth','bearboar-bear-savepairs','mount-refusals','horse-rear-large','mammoth-rear-large') {
    Try-Plan $plan 'its cases in the declared order' '' { }
    $ran = $ranCases.ToArray(); $most = $ran.Count - 1; $wrong = [ordered]@{ 'nothing run' = @(); 'the last case missing' = @($ran | Select-Object -SkipLast 1); 'a case run twice' = @($ran) + @($ran[$most]) }
    if ($most -gt 0) { $wrong['the first two swapped'] = @($ran[1], $ran[0]) + @($ran | Select-Object -Skip 2) }
    foreach ($name in $wrong.Keys) { $said = $null; try { Assert-KmcPlanCases ([string[]]$wrong[$name]) @(Get-Declared $plan) } catch { $said = $_.Exception.Message }
        if ($said -clike '*the plan declares in order*') { $script:pass++; "PASS ${plan}: $name" } else { $script:fail++; "FAIL ${plan}: $name, said '$said'" } }
}
# Refused at the click: only a step the plan declares seatless may lack the refusal of the game.
function New-Click([bool]$Seatless) {
    $counted = [pscustomobject]@{ shells = 0; bindings = 0; requests = 0; accepted = 0; rejected = 0; refused = [int](-not $Seatless) }; $left = { [pscustomobject]@{ rider = @(0.0, 0.0, 0.0); mount = @(0.0, 0.0, 0.0) } }
    return [pscustomobject]@{ id = 'refused'; result = [pscustomobject]@{ clicked = $false; ordered = $false; mounted = $false; counted = $counted; had = (& $left); has = (& $left); target = [pscustomobject]@{ id = 'x'; offered = -not $Seatless; ownReady = $false; supported = $(if ($Seatless) { $null } else { 'seat' }) } } }
}
foreach ($c in @(
    @('an ordinary refusal', $false, '', { }),
    @('a record of before the target was written down', $false, '', { $r.PSObject.Properties.Remove('target') }),
    @('no Mount control and no refusal', $false, 'had no Mount control to click', { $r.target.offered = $false; $r.counted.refused = 0 }),
    @('no refusal although Mount was there', $false, 'native count of refused', { $r.counted.refused = 0 }),
    @('no refusal, in a record without a target', $false, 'native count of refused', { $r.PSObject.Properties.Remove('target'); $r.counted.refused = 0 }),
    @('two refusals', $false, 'native count of refused', { $r.counted.refused = 2 }),
    @('an action paid', $false, 'took an action from the rider', { $r.has.rider[1] = 3.0 }),
    @('an animal without a seat', $true, '', { }),
    @('an animal with a seat, declared without', $true, 'is declared without a seat', { $r.target.supported = 'seat' }),
    @('Mount offered on an animal without a seat', $true, 'is declared without a seat', { $r.target.offered = $true }),
    @('no word of the animal without a seat', $true, 'is declared without a seat', { $r.PSObject.Properties.Remove('target') }),
    @('a refusal where nothing was to click', $true, 'native count of refused', { $r.counted.refused = 1 }))) {
    foreach ($plan in $(if ($c[1]) { @('mount-refusals') } else { 'chosen-dogs','chosen-smilodon','mount-refusals' })) {
        $want = @((ConvertFrom-Json ([IO.File]::ReadAllText((Join-Path $plans "$plan.json")))).steps | Where-Object { $_.do -ceq 'mount' -and $null -ne $_.PSObject.Properties['refuse'] -and $null -eq $_.PSObject.Properties['target'] -and ($null -ne $_.PSObject.Properties['seatless']) -eq $c[1] })[0]
        $at = New-Click $c[1]; $r = $at.result; $said = $null; . $c[3]; try { Assert-KmcPlanRefusedMount $at $want '' } catch { $said = $_.Exception.Message }
        if ($(if ($c[2]) { $said -clike "*$($c[2])*" } else { $null -eq $said })) { $script:pass++; "PASS refused click in ${plan}: $($c[0])" } else { $script:fail++; "FAIL refused click in ${plan}: $($c[0]), said '$said'" }
    }
}
# The loading run holds a rider to the drawn size that goes with the saved one (BearBoarCold.ps1), at every size.
foreach ($c in @(@('own size', 'Medium', 'Large', 1.0, $true), @('enlarged', 'Large', 'Huge', $grown, $true), @('reduced', 'Small', 'Medium', 0.66, $true), @('enlarged, drawn at the own size', 'Large', 'Huge', 1.0, $false), @('own size, drawn enlarged', 'Medium', 'Large', $grown, $false))) {
    $row = ConvertFrom-Json (ConvertTo-Json (New-BearSeat $c[1] $c[2] $true) -Depth 12); foreach ($axis in 'x','y','z') { $row.seat.riderWorldScale.$axis = $c[3]; $row.rig.worldScale.$axis = $c[3] }
    $said = $null; try { Assert-KmcSavedSeat $row 'loaded' 'medium-humanoid-bear-v1' } catch { $said = $_.Exception.Message }
    if ($(if ($c[4]) { $null -eq $said } else { $said -clike "*changed the rider's scale*" })) { $script:pass++; "PASS a loaded rider of $($c[0])" } else { $script:fail++; "FAIL a loaded rider of $($c[0]), said '$said'" }
}
"RESIZED RIDER PLANS PASS=$($script:pass) FAIL=$($script:fail) (offline)"
if ($script:fail) { exit 1 }
