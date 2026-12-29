[CmdletBinding()]
param()
# The readers of the plans with a rider or a companion of changed size (runtime/cavalier-plans: bearboar-bear-reduced, small-enlarged, bearboar-bear-saveboth) on made-up
# records: a sound one passes, and one with a single deliberate defect is refused for that defect. Offline; says nothing about the game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'; $script:pass = 0; $script:fail = 0; $grown = 1 / 0.66
$bear = 'a207eff7953731b44acf1a3fa4354c2d'; $horse = '4016c7db400ab721ff125aef9e65e202'; $over = 'This {0} is {1} now. The mount must be at least one size category larger than its rider. It can carry this {2} rider once it is {3} or larger.'
function Case([string]$Name, [scriptblock]$Body) { & $Body }
function Axes([double]$Of) { return @{ x = $Of; y = $Of; z = $Of } }
function New-Mesh { return @{ vertices = 4300; mountTriangles = 2400; skinCheck = @{ spineBoneDepth = 0.2; underBellyDepth = 0 }; bakeCheck = @{ nearestToHead = 0.05; nearestToKnee = 0.03; nearestToFoot = 0.02 }
    bodyCheck = @{ skinned = $true; farthestFromBaked = 0.002 }; byNearest = 0; pointsBelowKnee = @(120, 120); shin = @{ deepest = 0.01; over5cm = 0 }; boot = @{ deepest = 0.02; over5cm = 0 } } }
function New-Watch([int]$Moving) { return @{ frames = 40; moving = $Moving; fault = $null; headFrames = 40; headBoneFrames = 0; minimumHeadToTrunk = 0.4; framesHeadUnclear = 0; framesLegsOnOneSide = 0; maximumHipsInside = 0; maximumHipsAboveSurface = 0.24
    maximumThighInside = 0; maximumKneeInside = 0; maximumShinInside = 0; maximumFootInside = 0; meshFrames = 40; meshFault = $null; meshDeepest = @{ shin = 0; boot = 0 }; meshWorst = @{ shin = 'a'; boot = 'b' }; maximumDeclaredTopError = 0.01; maximumRiderEntityDistance = 0.5 } }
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
function New-HalflingSeat([string]$Key, [string]$Rider, [bool]$Mounted) {
    $body = $(if ($Rider -ceq 'Medium') { $grown } else { 1.0 }); $dog = $Key -ceq 'dog'; $scale = $(if ($Key -ceq 'horse') { 1.1 } elseif ($dog) { 0.9 * $grown } else { 1.1 * $grown }); $profile = $(if ($dog) { 'small-halfling-male-ridingdog-v1' } else { 'small-halfling-male-horse-v1' })
    $row = @{ unit = $(if ($dog) { 'rider' } else { 'second' }); mounted = $Mounted; riderOriginalSize = 'Small'; riderSize = $Rider; mountControl = @{ visible = $true; enabled = $true; reason = '' }
        companion = @{ id = "pet-$Key"; blueprint = $(if ($dog) { 'dogunit' } else { $horse }); blueprintName = 'x'; size = $(if ($Key -ceq 'grown') { 'Huge' } else { 'Large' }); pairProfile = $profile; viewScale = (Axes $scale) }; rig = @{ worldScale = (Axes $body) } }
    if ($dog) { $row.companion.tack = @{ horseSaddle = $true; drawnWithAnimal = $true; vertices = 750; drawn = @{ length = 0.403 * $scale; seatHeight = 0.0246 * $scale; coat = -0.01; askewDegrees = 0.1; blanket = -0.04 * $scale; mountScale = $scale } } }
    if ($Mounted) { $row.pair = @{ id = "pair-$Key"; generation = 3 }; $row.poseHealthy = $true; $row.poseFailure = $null; $row.poseProfile = $profile; $row.footClamps = 0
        $row.seat = @{ riderWorldScale = (Axes $body); surfacePoints = 3000; hipsAboveSurface = 0.2 * $body; hips = @{ x = 0.0; y = 1; z = 0 }; surfaceCentre = 0.0; legsOnOneSide = $false; riderMesh = (New-Mesh) } }
    return $row
}
function New-Enlarged {
    $steps = @(foreach ($key in 'dog','horse','grown') {
        New-Step "foot-$key" (New-HalflingSeat $key 'Medium' $false); @{ id = "on-$key"; result = @{ pair = @{ id = "pair-$key"; generation = 3; rider = $(if ($key -ceq 'dog') { 'owner' } else { 'two' }); mount = "pet-$key" } } }
        New-Step "seat-$key" (New-HalflingSeat $key 'Medium' $true); New-Step "back-$key" (New-HalflingSeat $key 'Small' $true); @{ id = "off-$key"; result = @{ dismounted = $true } }; New-Step "landed-$key" (New-HalflingSeat $key 'Small' $false)
        if ($key -ceq 'dog') { @{ id = 'on-plain'; result = @{ pair = @{ id = 'pair-dog'; generation = 3; rider = 'owner'; mount = 'pet-dog' } } }; New-Step 'plain-dog' (New-HalflingSeat 'dog' 'Small' $true); @{ id = 'off-plain'; result = @{ dismounted = $true } } } })
    return @{ units = @{ rider = @{ id = 'owner' }; second = @{ id = 'two' } }; events = @(); finish = @{ mounted = 0 }; steps = $steps }
}
function New-Saved {
    $saved = @{ mounted = $true; profile = 'medium-humanoid-bear-v1'; riderSize = 'Large'; mountSize = 'Huge'; mountId = 'pet'; pairId = 'pair' }
    return @{ units = @{ rider = @{ id = 'owner' } }; events = @(); finish = @{ mounted = 1 }; steps = @((New-Step 'rest' (New-BearSeat 'Large' 'Huge' $true)), @{ id = 'save'; result = @{ saved = $saved } }) }
}
function Try-Plan([string]$Plan, [string]$What, [string]$Why, [scriptblock]$Change) {
    $made = switch ($Plan) { 'bearboar-bear-reduced' { New-Reduced } 'small-enlarged' { New-Enlarged } default { New-Saved } }
    $run = ConvertFrom-Json (ConvertTo-Json $made -Depth 15); $of = { param($Step) @($run.steps | Where-Object { $_.id -ceq $Step })[0].result }; $said = $null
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
    @('a boot as deep in the grown Dog as its size makes it', '', { (& $of 'back-dog').sinceLast.meshDeepest.boot = 0.1206; (& $of 'plain-dog').sinceLast.meshDeepest.boot = 0.12 }),
    @('a boot deeper than that', 'the drawn boot lay 0.16', { (& $of 'back-dog').sinceLast.meshDeepest.boot = 0.16 }),
    @('the same depth in a Horse of its own size', 'the drawn boot lay 0.1206', { (& $of 'back-horse').sinceLast.meshDeepest.boot = 0.1206 }),
    @('no word of the boots', 'the drawn boot lay', { (& $of 'back-dog').sinceLast.meshDeepest.PSObject.Properties.Remove('boot') }),
    @('both legs on one side on the Dog', 'both legs were on one side in 5', { (& $of 'back-dog').sinceLast.framesLegsOnOneSide = 5 }),
    @('the same in the control', 'On the control both legs', { (& $of 'plain-dog').sinceLast.framesLegsOnOneSide = 5 }),
    @('a control on a Dog that shrank', 'The control rides pet-dog, Medium', { (& $of 'plain-dog').seat[0].companion.size = 'Medium' }),
    @('a control still enlarged', "plain-dog rider size is 'Medium'", { (& $of 'plain-dog').seat[0].riderSize = 'Medium'; foreach ($a in 'x','y','z') { (& $of 'plain-dog').seat[0].seat.riderWorldScale.$a = $grown } }),
    @('a control that stayed up', 'The control did not dismount', { (& $of 'off-plain').dismounted = $false }),
    @('a fault as the effect ended', 'was measured on 40 frames: no live surface', { (& $of 'back-dog').sinceLast.fault = 'no live surface' }),
    @('the dog without the saddle', "does not wear the Horse's saddle", { (& $of 'seat-dog').seat[0].companion.tack.horseSaddle = $false }),
    @('the grown Horse shrinks', 'the companion is pet-grown, Large', { (& $of 'landed-grown').seat[0].companion.size = 'Large' }),
    @('the Horse drawn smaller at the dismount', "drawn size changed", { (& $of 'landed-grown').seat[0].companion.viewScale.y = 1.1 }),
    @('no ordinary dismount', 'did not dismount', { (& $of 'off-horse').dismounted = $false }),
    @('still enlarged on the ground', 'After dog the rider is Medium', { (& $of 'landed-dog').seat[0].riderSize = 'Medium' }))) { Try-Plan 'small-enlarged' $c[0] $c[1] $c[2] }
foreach ($c in @(
    @('a sound record', '', { }),
    @('a rider who was not enlarged', "changed the rider's scale", { (& $of 'rest').seat[0] = ConvertFrom-Json (ConvertTo-Json (New-BearSeat 'Medium' 'Huge' $true) -Depth 12) }),
    @('a Bear of one size less', 'seated against the rule', { (& $of 'rest').seat[0].companion.size = 'Large' }),
    @('a save with the rider at the own size', 'The save holds Medium on Huge', { (& $of 'save').saved.riderSize = 'Medium' }),
    @('a save with the Bear shrunk', 'The save holds Large on Large', { (& $of 'save').saved.mountSize = 'Large' }),
    @('a save on foot', 'mounted=False', { (& $of 'save').saved.mounted = $false }))) { Try-Plan 'bearboar-bear-saveboth' $c[0] $c[1] $c[2] }
# The loading run holds a rider to the drawn size that goes with the saved one (BearBoarCold.ps1), at every size.
foreach ($c in @(@('own size', 'Medium', 'Large', 1.0, $true), @('enlarged', 'Large', 'Huge', $grown, $true), @('reduced', 'Small', 'Medium', 0.66, $true), @('enlarged, drawn at the own size', 'Large', 'Huge', 1.0, $false), @('own size, drawn enlarged', 'Medium', 'Large', $grown, $false))) {
    $row = ConvertFrom-Json (ConvertTo-Json (New-BearSeat $c[1] $c[2] $true) -Depth 12); foreach ($axis in 'x','y','z') { $row.seat.riderWorldScale.$axis = $c[3]; $row.rig.worldScale.$axis = $c[3] }
    $said = $null; try { Assert-KmcSavedSeat $row 'loaded' 'medium-humanoid-bear-v1' } catch { $said = $_.Exception.Message }
    if ($(if ($c[4]) { $null -eq $said } else { $said -clike "*changed the rider's scale*" })) { $script:pass++; "PASS a loaded rider of $($c[0])" } else { $script:fail++; "FAIL a loaded rider of $($c[0]), said '$said'" }
}
"RESIZED RIDER PLANS PASS=$($script:pass) FAIL=$($script:fail) (offline)"
if ($script:fail) { exit 1 }
