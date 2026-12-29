[CmdletBinding()]
param([string]$RepositoryRoot)
# The reader's saddle rules (scripts/runtime/BarebackSeatChecks.ps1) on made-up rows: the right ones pass, each wrong one is refused for its own reason.
# Offline; says nothing about the game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
if (-not $RepositoryRoot) { $RepositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')) }
function Get-KmcPlanField($Value, [string]$Name) { if ($null -ne $Value -and $null -ne $Value.PSObject.Properties[$Name]) { return $Value.$Name } return $null }
function Assert-KmcPlanEqual($Actual, $Expected, [string]$Name) { if ([string]$Actual -cne [string]$Expected) { throw "$Name is $Actual, not $Expected." } }
. (Join-Path $RepositoryRoot 'scripts/runtime/BarebackSeatChecks.ps1')
$script:pass = 0; $script:fail = 0
function New-Row([string]$Rider = 'Medium') {
    $size = $(if ($Rider -ceq 'Small') { 0.55 } else { 0.90 })
    return ConvertFrom-Json (@{ riderOriginalSize = $Rider; saddleWaitSeconds = 0.31; saddleSize = $size
        companion = @{ size = 'Large'; saddle = @{ worn = $true; settled = $true; size = $size; vertices = 750; brightness = 61.2; drawnWithAnimal = $true; enabled = $true
            drawn = @{ length = 0.8065 * $size; seatHeight = 0.2993 * $size; askewDegrees = 0.0; width = 0.8; coat = 0.01; blanket = -0.08 * $size; mountScale = 1.515 } } } } | ConvertTo-Json -Depth 6)
}
function Check([string]$Name, $Row, [bool]$Due, [string]$Refusal) {
    $said = $null; try { Assert-BarebackSaddle $Row 'step' $Due } catch { $said = $_.Exception.Message }
    $good = $(if ($Refusal) { $null -ne $said -and $said -clike "*$Refusal*" } else { $null -eq $said })
    if ($good) { $script:pass++; "PASS $Name" } else { $script:fail++; "FAIL ${Name}: said '$said'" }
}
Check 'a Medium rider''s saddle' (New-Row) $true ''
Check 'a Small rider''s saddle' (New-Row 'Small') $true ''
$r = New-Row; $r.companion.saddle.worn = $false; $r.companion.saddle.drawn = $null; Check 'an animal too small, without one' $r $false ''
Check 'an animal too small, with one' (New-Row) $false 'saddle is wrong'
$r = New-Row; $r.companion.saddle.worn = $false; Check 'a missing saddle' $r $true 'saddle is wrong'
$r = New-Row; $r.companion.PSObject.Properties.Remove('saddle'); Check 'a row that does not say' $r $true 'does not say'
$r = New-Row; $r.companion.saddle.settled = $false; Check 'the saddle of an earlier size' $r $true 'not settled'
$r = New-Row; $r.saddleWaitSeconds = 1.0; Check 'a late saddle' $r $true 'not settled'
$r = New-Row; $r.companion.saddle.drawnWithAnimal = $false; Check 'a saddle outside the view''s renderers' $r $true 'not drawn'
$r = New-Row; $r.companion.saddle.enabled = $false; Check 'a hidden saddle' $r $true 'not drawn'
$r = New-Row; $r.companion.saddle.brightness = 0; Check 'a black saddle' $r $true 'not drawn'
$r = New-Row; $r.companion.saddle.drawn = $null; Check 'a saddle nobody measured' $r $true 'not measured'
$r = New-Row; $r.companion.saddle.drawn.length = 0.8065 * 0.90 * 1.515; Check 'a saddle drawn half again too large' $r $true 'm long'
$r = New-Row 'Small'; $r.companion.saddle.drawn.length = 0.8065 * 0.90; Check 'a Medium saddle under a Small rider' $r $true 'm long'
$r = New-Row; $r.companion.saddle.drawn.seatHeight = 0.02; Check 'a sunken saddle' $r $true 'over the back'
$r = New-Row; $r.companion.saddle.drawn.askewDegrees = -5.8; Check 'a saddle turned by the Boar''s 7 degrees' $r $true 'askew'
$r = New-Row; $r.companion.saddle.drawn.coat = -0.055 * 1.515 - 0.02; Check 'saddle and rider floating together' $r $true 'from the place the saddle was made for'
$r = New-Row; $r.companion.saddle.drawn.coat = 0.12; Check 'a saddle sunk into the live coat' $r $true 'from the place the saddle was made for'
$r = New-Row; $r.companion.saddle.drawn.coat = $null; Check 'a coat nobody measured' $r $true 'coat under the saddle was not measured'
$r = New-Row; $r.companion.saddle.drawn.blanket = 0.08 * 0.90; Check 'a saddle put on back to front' $r $true 'back to front'
$r = New-Row; $r.companion.saddle.drawn.blanket = 'NaN'; Check 'a blanket that is no number' $r $true 'back to front'
$r = New-Row; $r.companion.saddle.drawn.askewDegrees = 'NaN'; Check 'a direction that is no number' $r $true 'askew'
foreach ($case in @(@('a Riding Dog''s saddle', 0.025, 0.0, 0.403, $false), @('a dog''s saddle buried in its coat', 0.025, 0.04, 0.403, $true), @('a dog''s saddle floating', 0.025, -0.07, 0.403, $true), @('a dog''s saddle of a wrong size', 0.025, 0.0, 0.61, $true), @('a dog''s saddle on a twisting dog', 0.0246, -0.011, 0.464, $false), @('a dog''s saddle a tenth too large', 0.0275, 0.0, 0.443, $true, -0.044), @('a dog''s saddle a tenth too large by its blanket alone', 0.025, 0.0, 0.443, $true, -0.044), @('a dog''s saddle back to front', 0.025, 0.0, 0.403, $true, 0.04), @('a dog''s older pad', $null, 0, 0, $true))) {
    $said = $null; $drawn = $(if ($null -eq $case[1]) { $null } else { ConvertFrom-Json (@{ length = $case[3]; seatHeight = $case[1]; coat = $case[2]; askewDegrees = 0.1; blanket = $(if ($case.Count -gt 5) { $case[5] } else { -0.04 }); mountScale = 1.0 } | ConvertTo-Json) })
    try { Assert-DogSaddle $drawn 'step' } catch { $said = $_.Exception.Message }
    if (($null -ne $said) -eq $case[4]) { $script:pass++; "PASS $($case[0])" } else { $script:fail++; "FAIL $($case[0]): said '$said'" }
}
# The same seat on level ground and on a slope: the rise follows the back, the rider's own clearance does not.
function New-Seat([double]$Tilt, [double]$Slip = 0, [double]$Ahead = 0, [double]$Scale = 1.515) {
    $sin = [Math]::Sin($Tilt * [Math]::PI / 180); $cos = [Math]::Cos($Tilt * [Math]::PI / 180); $rise = 0.30 * 0.90 / $Scale; $behind = 0.06 * 0.90 / $Scale
    return ConvertFrom-Json (@{ saddleSize = 0.90; seat = @{ riderRoot = @{ x = 0; y = 1; z = -0.3 }; mountWorldScale = @{ x = $Scale; y = $Scale; z = $Scale }; backUp = @{ x = 0; y = $cos; z = $sin }; backForward = @{ x = 0; y = -$sin; z = $cos }
        declaredSeatTop = @{ x = 0; y = 1.25; z = -0.74 }; hips = @{ x = $Slip; y = 1.25 + $rise * $cos + $behind * $sin + 0.085; z = -0.74 + $rise * $sin - $behind * $cos + $Ahead } } } | ConvertTo-Json -Depth 5)
}
# Distances in the world: 8 mm in the measure of an animal drawn 1.5 times are 12, and 8 mm on each of two axes are 11.3.
foreach ($case in @(@('one seat on two slopes', 9, 28, 0, $false), @('a seat that slipped 2 cm', 9, 28, 0.02, $true),
    @('a seat 4 mm to one side and then 4 mm to the other, on an animal drawn 1.5 times', 9, 9, 0.004, $true, 0, 1.5, -0.004), @('a seat that slipped 8 mm on two axes', 9, 9, 0.008, $true, 0.008, 1.0), @('a seat that slipped 8 mm on one axis', 9, 9, 0.008, $false, 0, 1.0),
    @('a seat that slipped 4 mm on an animal drawn 1.5 times', 9, 28, 0.004, $false, 0, 1.5), @('a seat that is no number', 9, 9, [double]::NaN, $true, 0, 1.0))) {
    $ahead = $(if ($case.Count -gt 5) { $case[5] } else { 0 }); $scale = $(if ($case.Count -gt 6) { $case[6] } else { 1.515 }); $before = $(if ($case.Count -gt 7) { $case[7] } else { 0 })
    $said = $null; try { Assert-BarebackSameSeat (New-Seat $case[1] $before 0 $scale) (New-Seat $case[2] $case[3] $ahead $scale) } catch { $said = $_.Exception.Message }
    if (($null -ne $said) -eq $case[4]) { $script:pass++; "PASS $($case[0])" } else { $script:fail++; "FAIL $($case[0]): said '$said'" }
}
# The landing of a rider whose mount went down, as recorded in run 52119143424, and falsified in every part. $e[0] is its die, $e[1] the check.
function New-Landing([int]$D20 = 20) { return @([pscustomobject]@{ n = 5; step = 'collapse'; k = 'die'; rule = 2; roll = 'skill'; by = 'rider'; rolls = 1; die = 20; value = $D20 },
    [pscustomobject]@{ n = 6; step = 'collapse'; k = 'skill'; id = 2; by = 'rider'; stat = 'SkillMobility'; dc = 15; value = 1; modifiers = @(); d20 = $D20; total = $D20 + 1; passed = ($D20 + 1 -ge 15) }) }
foreach ($case in @(@('a safe landing', 20, { }, $true, ''), @('another skill', 20, { $e[1].stat = 'SkillAthletics' }, $true, '0 landing check(s)'), @('another difficulty', 20, { $e[1].dc = 10 }, $true, 'against DC 10'),
    @('a failed landing without a scratch', 5, { }, $true, 'the plan sets the other'), @('a landing that does not say how it went', 20, { $e[1].PSObject.Properties.Remove('passed') }, $true, 'does not say'), @('a landing without a total', 20, { $e[1].total = $null }, $true, 'does not say'),
    @('an outcome that its total denies', 13, { $e[1].passed = $true }, $true, 'calls a landing with 14'), @('two landings', 20, { $script:e += $e[1] }, $true, '2 landing check(s)'), @('no landing', 20, { $script:e = @() }, $true, '0 landing check(s)'),
    @('a landing of another step', 20, { $e[1].step = 'earlier' }, $true, 'not one in each'), @('a second landing as the mount recovers', 20, { $second = $e[1].PSObject.Copy(); $second.step = 'recovered'; $script:e += $second }, $true, 'not one in each'),
    @('another skill rolled besides', 20, { $lore = $e[1].PSObject.Copy(); $lore.stat = 'SkillLoreNature'; $script:e += $lore }, $true, ''), @('a die other than the thrown one', 20, { $e[1].d20 = 1 }, $true, 'never rolled'), @('a die of another check', 20, { $e[0].rule = 9 }, $true, 'never rolled'),
    @('a total that its die denies', 20, { $e[1].total = 25 }, $true, 'makes 25'), @('a landing with a named bonus', 12, { $e[1].modifiers = @([pscustomobject]@{ v = 2 }); $e[1].total = 15; $e[1].passed = $true }, $true, ''),
    @('a landing with its declared die', 20, { $e[0] | Add-Member forced 1 }, $true, ''),
    @('a declared die that another check took', 20, { $lost = $e[0].PSObject.Copy(); $lost.rule = 9; $lost | Add-Member forced 1; $script:e += $lost }, $true, 'gave its declared die to another check'), @('a bad landing that was asked for', 5, { }, $false, ''), @('a safe landing where a bad one was asked for', 20, { }, $false, 'the plan sets the other'))) {
    $script:e = New-Landing $case[1]; . $case[2]
    $said = $null; try { Assert-BarebackLanding ([pscustomobject]@{ events = $e }) 'collapse' $case[3] } catch { $said = $_.Exception.Message }
    if ($(if ($case[4]) { $said -clike "*$($case[4])*" } else { $null -eq $said })) { $script:pass++; "PASS landing: $($case[0])" } else { $script:fail++; "FAIL landing: $($case[0]): said '$said'" }
}
# The hips on the drawn saddle, on a level back and on one as steep as a Boar's running uphill.
function New-Hips([double]$Tilt, [double]$Up = 0, [double]$Ahead = 0, [double]$Aside = 0) {
    $sin = [Math]::Sin($Tilt * [Math]::PI / 180); $cos = [Math]::Cos($Tilt * [Math]::PI / 180); $h = 0.2694 + $Up; $f = -0.054 + $Ahead; $k = 1.515
    return ConvertFrom-Json (@{ saddleSize = 0.90; rig = @{ thigh = 0.251 }; companion = @{ saddle = @{ drawn = @{ seatHeight = 0.2694 } } }; seat = @{ backTiltDegrees = $Tilt; mountWorldScale = @{ x = $k; y = $k; z = $k }
        backUp = @{ x = 0; y = $cos; z = -$sin }; backForward = @{ x = 0; y = $sin; z = $cos }; declaredSeatTop = @{ x = 0; y = 1.25; z = -0.74 }
        hips = @{ x = $Aside / $k; y = 1.25 + ($h * $cos + $f * $sin + 0.0753) / $k; z = -0.74 + (-$h * $sin + $f * $cos) / $k } } } | ConvertTo-Json -Depth 6)
}
foreach ($case in @(@('hips in the saddle on a level back', 0, 0, 0, 0, $false), @('hips in the saddle on a back at 35 degrees', 35, 0, 0, 0, $false), @('hips 2 cm too high', 35, 0.02, 0, 0, $true), @('hips 2 cm too low', 0, -0.02, 0, 0, $true),
    @('hips against the pommel', 10, 0, 0.108, 0, $true), @('hips 2 cm to one side', 5, 0, 0, 0.02, $true))) {
    $said = $null; try { Assert-BarebackSaddleSeat (New-Hips $case[1] $case[2] $case[3] $case[4]) 'step' } catch { $said = $_.Exception.Message }
    if ($(if ($case[5]) { $said -clike '*off their place on the saddle*' } else { $null -eq $said })) { $script:pass++; "PASS $($case[0])" } else { $script:fail++; "FAIL $($case[0]): said '$said'" }
}
$r = New-Hips 0; $r.seat.PSObject.Properties.Remove('backForward'); $said = $null; try { Assert-BarebackSaddleSeat $r 'step' } catch { $said = $_.Exception.Message }
if ($said -clike '*does not say where the hips are*') { $script:pass++; 'PASS a row without the back''s direction' } else { $script:fail++; "FAIL a row without the back's direction: said '$said'" }
# Reduce Person lets a Medium owner ride a Medium Bear. The saddle still follows the owner's original size.
function New-ReducedSeat {
    $profile = 'medium-humanoid-bear-v1'; $scale = @{ x = 0.66; y = 0.66; z = 0.66 }
    return ConvertFrom-Json (@{ mounted = $true; riderOriginalSize = 'Medium'; riderSize = 'Small'; saddleWaitSeconds = 0.2; saddleSize = 0
        companion = @{ blueprint = 'a207eff7953731b44acf1a3fa4354c2d'; species = 'Bear'; size = 'Medium'; pairProfile = $profile; saddle = @{ worn = $false; settled = $true; size = 0; drawn = $null } }
        poseHealthy = $true; poseFailure = $null; poseProfile = $profile; presentation = 'seatCalibration=bareback;'; footClamps = 0; riderEntityDistance = 0.1
        rig = @{ thigh = 0.2666; shin = 0.2845; worldScale = $scale }
        seat = @{ riderWorldScale = $scale; mountWorldScale = @{ x = 1; y = 1; z = 1 }; backTiltDegrees = 0; backUp = @{ x = 0; y = 1; z = 0 }; backForward = @{ x = 0; y = 0; z = 1 }
            declaredSeatTop = @{ x = 0; y = 1.17; z = 0.1 }; hips = @{ x = 0; y = 1.218; z = 0.1 }; hipsAboveSurface = 0.048; declaredTopMinusSurface = 0; surfacePoints = 3200
            hipsInside = 0; thighInside = 0; kneeInside = 0; shinInside = 0; footInside = 0; legsOnOneSide = $false; leftKneeBendDegrees = 137; rightKneeBendDegrees = 137
            leftFoot = @{ x = -0.43; y = 0.98 }; rightFoot = @{ x = 0.43; y = 0.98 }; headToTrunk = 0.48
            riderMesh = @{ vertices = 4300; mountTriangles = 2400; skinCheck = @{ spineBoneDepth = 0.2; underBellyDepth = 0 }; bakeCheck = @{ nearestToHead = 0.05; nearestToKnee = 0.03; nearestToFoot = 0.02 }
                bodyCheck = @{ skinned = $true; farthestFromBaked = 0.002 }; byNearest = 0; pointsBelowKnee = @(120, 120); shin = @{ deepest = 0.01; over5cm = 0 }; boot = @{ deepest = 0.02; over5cm = 0 } } } } | ConvertTo-Json -Depth 6)
}
foreach ($case in @(@('a reduced rider on a Medium Bear', { }, ''), @('a saddle still worn', { $r.companion.saddle.worn = $true }, 'saddle is wrong'),
    @('the same bare seat as the mount shrinks', { $r.seat.mountWorldScale = [pscustomobject]@{ x = 1.5; y = 1.5; z = 1.5 }; $r.seat.hips.y = 1.202; $r.seat.hipsAboveSurface = 0.032 }, ''),
    @('the same rider on a saddled Large Bear', { $r.companion.size = 'Large'; $r.companion.saddle = (New-Row).companion.saddle; $r.saddleSize = 0.90; $r.seat.mountWorldScale = [pscustomobject]@{ x = 1.515; y = 1.515; z = 1.515 }
            $r.seat.hips.y = 1.4006; $r.seat.hips.z = 0.0644; $r.seat.hipsAboveSurface = 0.2306 }, ''),
    @('a missing saddle on a Large Bear', { $r.companion.size = 'Large' }, 'saddle is wrong'), @('the old saddle height', { $r.saddleSize = 0.9 }, 'saddle size'),
    @('a drawn saddle on a bare animal', { $r.companion.saddle.drawn = (New-Row).companion.saddle.drawn }, 'saddle size'),
    @('a saddle size on the bare animal', { $r.companion.saddle.size = 0.9 }, 'saddle size'), @('hips 2 cm too high bareback', { $r.seat.hips.y += 0.02 }, 'off their place'),
    @('a reduced rider at full scale', { $r.seat.riderWorldScale.x = 1 }, 'changed the rider'), @('equal sizes without a saddle', { $r.riderSize = 'Medium' }, 'against the rule'),
    @('a boot buried in the coat', { $r.seat.riderMesh.boot.deepest = 0.12; $r.seat.riderMesh.boot.over5cm = 15 }, 'drawn boot'))) {
    $r = New-ReducedSeat; . $case[1]; $said = $null
    try {
        [void](Test-BarebackRule $r 'rest' 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'Medium')
        Assert-BarebackSeated $r 'rest' 'medium-humanoid-bear-v1' 0.66
    } catch { $said = $_.Exception.Message }
    if ($(if ($case[2]) { $said -clike "*$($case[2])*" } else { $null -eq $said })) { $script:pass++; "PASS $($case[0])" } else { $script:fail++; "FAIL $($case[0]): said '$said'" }
}
# The Bear's Rend, the one delivery without an attack of its own (Test-KmcPlanRend in CavalierPlan.ps1), as recorded in run 51867660732, and falsified in every part.
foreach ($name in 'Get-KmcPlanGuid','Test-KmcPlanRend','Test-KmcPlanFall','Get-KmcPlanField','Get-KmcPlanRow') {
    $tree = [Management.Automation.Language.Parser]::ParseFile((Join-Path $RepositoryRoot 'scripts/runtime/CavalierPlan.ps1'), [ref]$null, [ref]$null)
    . ([scriptblock]::Create($tree.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq $name }, $true).Extent.Text))
}
# Keep the saddle and hips fitted to the animal even when a test changes its drawn size.
function Set-EnlargedMountScale($Row, [double]$Scale) {
    $Row.companion.viewScale = @{ x = $Scale; y = $Scale; z = $Scale }
    $Row.seat.mountWorldScale = $Row.companion.viewScale.Clone()
    $Row.companion.saddle.drawn.mountScale = $Scale
    $Row.seat.hipsAboveSurface = ($Row.companion.saddle.drawn.seatHeight + 0.30 * $Row.rig.thigh) / $Scale
    $Row.seat.hips.y = $Row.seat.declaredSeatTop.y + $Row.seat.hipsAboveSurface
    $Row.seat.hips.z = $Row.seat.declaredSeatTop.z - 0.06 * $Row.saddleSize / $Scale
}
# Exercise both enlargements with a Bear whose ordinary view has a non-unit scale.
function New-EnlargedRide {
    $r = New-ReducedSeat; $r.riderOriginalSize = 'Small'; $r.riderSize = 'Medium'
    $r.poseProfile = $r.companion.pairProfile = 'small-halfling-male-bear-v1'
    $r.saddleSize = 0.55; $r.companion.size = 'Large'; $r.companion.saddle = (New-Row 'Small').companion.saddle
    $large = @{ x = 1.515; y = 1.515; z = 1.515 }; $normal = @{ x = 1; y = 1; z = 1 }
    $r.rig.worldScale = $r.seat.riderWorldScale = $large
    $r.seat | Add-Member -NotePropertyName riderRoot -NotePropertyValue @{ x = 0; y = 0; z = -0.1 }
    $pair = @{ id = 'pair'; generation = 2; rider = 'owner'; mount = 'pet' }
    $r | Add-Member -NotePropertyMembers @{ unit = 'rider'; pair = $pair }
    $r.rig | Add-Member -NotePropertyName skeleton -NotePropertyValue 'MaleHalfling'
    $r.companion | Add-Member -NotePropertyMembers @{ id = 'pet'; viewScale = $null }
    Set-EnlargedMountScale $r (0.7 / 0.66)
    $foot = @{ unit = 'rider'; mounted = $false; riderOriginalSize = 'Small'; riderSize = 'Medium'; companion = $r.companion; rig = $r.rig
        saddleWaitSeconds = 0.1; mountControl = @{ enabled = $true; visible = $true } }
    $watch = @{ frames = 20; moving = 0; fault = $null; headFrames = 20; headBoneFrames = 0; minimumHeadToTrunk = 0.4; framesHeadUnclear = 0
        framesLegsOnOneSide = 0; maximumHipsInside = 0; maximumHipsAboveSurface = 0.24; maximumThighInside = 0; maximumKneeInside = 0; maximumShinInside = 0
        maximumFootInside = 0; meshFrames = 20; meshFault = $null; meshDeepest = @{ shin = 0; boot = 0 }; maximumDeclaredTopError = 0.01; maximumRiderEntityDistance = 0.5 }
    $shots = @(1..4 | ForEach-Object { @{ file = "movement-visuals/sprint5-bareback-$_-leg.png"; sha256 = ('a' * 64); error = $null } })
    $run = ConvertFrom-Json (@{ units = @{ rider = @{ id = 'owner' } }; events = @(); steps = @(
        @{ id = 'large'; result = @{ seat = @($r) } }, @{ id = 'both-grown'; result = @{ seat = @($r); shots = $shots; sinceLast = $watch } },
        @{ id = 'rider-back'; result = @{ seat = @($r); shots = $shots; sinceLast = $watch } },
        @{ id = 'grown-foot'; result = @{ seat = @($foot) } }, @{ id = 'grown-on'; result = @{ pair = $pair } },
        @{ id = 'grown-seat'; result = @{ seat = @($r); shots = $shots; sinceLast = $watch } }, @{ id = 'grown-off'; result = @{ dismounted = $true } },
        @{ id = 'grown-landed'; result = @{ seat = @($foot); sinceLast = $watch } }, @{ id = 'both-normal'; result = @{ seat = @($foot) } }) } | ConvertTo-Json -Depth 15)
    foreach ($step in 'large','rider-back') {
        $small = (Get-KmcPlanRow $run $step).result.seat[0]
        $small.riderSize = 'Small'; $small.rig.worldScale = $normal.Clone(); $small.seat.riderWorldScale = $normal.Clone()
        $small.rig.thigh *= 0.66; $small.rig.shin *= 0.66
        Set-EnlargedMountScale $small (0.7 / 0.66)
    }
    $back = (Get-KmcPlanRow $run 'both-normal').result.seat[0]
    $back.riderSize = 'Small'; $back.companion.size = 'Medium'; $back.rig.worldScale = $normal
    $back.companion.viewScale = @{ x = 0.7; y = 0.7; z = 0.7 }; $back.companion.saddle.drawn.mountScale = 0.7
    $run.steps += [pscustomobject]@{ id = 'foot'; result = [pscustomobject]@{ seat = @((ConvertFrom-Json ($back | ConvertTo-Json -Depth 15))) } }
    return $run
}
function Test-EnlargedRide($Run) {
    function Case([string]$Name, [scriptblock]$Body) { if ($Name -cin 'the same pair while the rider grows and returns on a Large companion','an already enlarged rider mounts a Large companion') { & $Body; 'checked' } }
    $read = & (Join-Path $RepositoryRoot 'scripts/runtime/cavalier-plans/bearboar-bear-small.assert.ps1') $Run
    if (($read -join ',') -cne 'checked,checked') { throw 'Both enlarged rides must be checked.' }
}
foreach ($case in @(@('both effects last through dismount', { }, ''), @('a different animal after mounting', { $seat.seat[0].companion.id = 'other' }, 'another pair'),
    @('a pet shrinking as the seated rider grows', { Set-EnlargedMountScale (Get-KmcPlanRow $run 'both-grown').result.seat[0] 0.7 }, 'both-grown changed the companion scale'),
    @('a pet stretched when the rider returns', { (Get-KmcPlanRow $run 'rider-back').result.seat[0].companion.viewScale.z = 1.515 }, 'rider-back changed the companion scale on z'),
    @('a pet drawn at normal scale only while mounted', { Set-EnlargedMountScale $seat.seat[0] 0.7 }, 'grown-seat changed the companion scale'),
    @('a mounted seat measured on a narrower pet', { $seat.seat[0].seat.mountWorldScale.x = 0.7 }, 'grown-seat changed the companion scale on x'),
    @('a missing watch', { $seat.sinceLast = $null }, 'measured'), @('a fault while settling', { $seat.sinceLast.fault = 'no live surface' }, 'no live surface'),
    @('both legs on one side while settling', { $seat.sinceLast.framesLegsOnOneSide = 3 }, 'both legs were on one side'),
    @('a fault just before dismount', { (Get-KmcPlanRow $run 'grown-landed').result.sinceLast.fault = 'no live surface' }, 'no live surface'),
    @('no sampled frame before dismount', { (Get-KmcPlanRow $run 'grown-landed').result.sinceLast = $null }, ''),
    @('a rider dismounted at normal scale', { $landed.rig.worldScale.y = 1 }, 'rider scale'),
    @('a rider still drawn enlarged after expiry', { $back.rig.worldScale.z = 1.515 }, 'rider scale'),
    @('a pet still drawn enlarged after expiry', { $back.companion.viewScale.x = 0.7 / 0.66 }, 'companion scale'))) {
    $run = New-EnlargedRide; $seat = (Get-KmcPlanRow $run 'grown-seat').result
    $landed = (Get-KmcPlanRow $run 'grown-landed').result.seat[0]; $back = (Get-KmcPlanRow $run 'both-normal').result.seat[0]
    . $case[1]; $said = $null
    try { Test-EnlargedRide $run } catch { $said = $_.Exception.Message }
    if ($(if ($case[2]) { $said -clike "*$($case[2])*" } else { $null -eq $said })) { $script:pass++; "PASS $($case[0])" } else { $script:fail++; "FAIL $($case[0]): said '$said'" }
}
function New-Rend {
    return ConvertFrom-Json (@{ units = @{ pet = @{ blueprint = 'AnimalCompanionUnitBear:a207eff7953731b44acf1a3fa4354c2d' } }; events = @(
        @{ n = 1; k = 'roll'; id = 17; attack = 16; by = 'pet'; to = 'foe'; step = 'hit'; hit = $true }, @{ n = 2; k = 'attack'; id = 16; roll = 17; by = 'pet'; to = 'foe'; step = 'hit'; order = 14; full = $true; category = 'Claw'; number = 0 },
        @{ n = 3; k = 'roll'; id = 23; attack = 22; by = 'pet'; to = 'foe'; step = 'hit'; hit = $true }, @{ n = 4; k = 'attack'; id = 22; roll = 23; by = 'pet'; to = 'foe'; step = 'hit'; order = 14; full = $true; category = 'Claw'; number = 1 },
        @{ n = 5; k = 'calc'; id = 27; deal = 28; by = 'pet'; to = 'foe'; step = 'hit'; chunks = @(@{ dice = '1d6'; type = 'Physical'; weapon = $false; precision = $false }) },
        @{ n = 6; k = 'deal'; id = 28; calc = 27; parent = 22; attack = 0; roll = 0; source = 'RuleAttackWithWeapon'; by = 'pet'; to = 'foe'; step = 'hit'; fake = $false }) } | ConvertTo-Json -Depth 6)
}
foreach ($case in @(@('the Bear''s own Rend', { }, $true), @('Rend of fire', { $e[4].chunks[0].type = 'Fire' }, $false), @('Rend with another die', { $e[4].chunks[0].dice = '1d8' }, $false), @('Rend with a weapon', { $e[4].chunks[0].weapon = $true }, $false),
    @('Rend with precision', { $e[4].chunks[0].precision = $true }, $false), @('a Boar''s Rend', { $run.units.pet.blueprint = 'AnimalCompanionUnitBoar:3eb6ad60c8b9fe34fafa32e1f429ff5b' }, $false), @('Rend after a miss', { $e[0].hit = $false }, $false),
    @('Rend with both claws on one roll', { $e[0].hit = $false; $e[1].roll = 23 }, $false), @('Rend with a bite', { $e[3].category = 'Bite' }, $false), @('Rend under the first claw', { $e[5].parent = 16 }, $false), @('Rend without a full attack', { $e[1].full = $false }, $false),
    @('Rend on another target', { $e[1].to = 'other' }, $false), @('Rend before its second hit', { $e[2].n = 7 }, $false), @('Rend before its second hit, numbered in words', { $e[2].n = '100'; $e[4].n = 98; $e[5].n = 99 }, $false), @('Rend dealt before it was calculated', { $e[5].n = 4 }, $false), @('Rend with a hit of another step', { $e[0].step = 'earlier' }, $false))) {
    $run = New-Rend; $e = $run.events; . $case[1]
    if ((Test-KmcPlanRend $run $e[5]) -eq $case[2]) { $script:pass++; "PASS $($case[0])" } else { $script:fail++; "FAIL $($case[0])" }
}
# The fall itself, the other delivery without an attack (Test-KmcPlanFall), as MountedRiderFallService deals it.
foreach ($case in @(@('a rider''s own fall', { }, $true), @('a fall after a safe landing', { $e[0].passed = $true }, $false), @('a fall without a check', { $e[0].stat = 'SkillAthletics' }, $false), @('a fall against another difficulty', { $e[0].dc = 10 }, $false),
    @('a fall of another die', { $e[1].chunks[0].dice = '2d6' }, $false), @('a fall with a weapon', { $e[1].chunks[0].weapon = $true }, $false), @('a fall of fire', { $e[1].chunks[0].type = 'Fire' }, $false), @('a fall dealt by another', { $e[2].by = 'foe' }, $false), @('a fall of an attack', { $e[2].attack = 4 }, $false),
    @('a fall that was not real', { $e[2].fake = $true }, $false), @('a fall before its check', { $e[0].n = 9 }, $false), @('a fall in another step than its check', { $e[0].step = 'earlier' }, $false), @('two falls for one check', { $run.events += $e[2] }, $false), @('a fall without its calculation', { $e[1].deal = 5 }, $false),
    @('a fall without a fallen mount', { $e[3].state = 'Conscious' }, $false), @('a fall while the mount goes down in another frame', { $e[3].f = 90 }, $false), @('a fall as another''s mount goes down', { $e[3].unit = 'friendMount' }, $false))) {
    $run = ConvertFrom-Json (@{ events = @(@{ n = 1; f = 77; k = 'skill'; id = 2; by = 'rider'; step = 'collapse'; stat = 'SkillMobility'; dc = 15; d20 = 1; total = 2; passed = $false },
        @{ n = 3; k = 'calc'; id = 6; deal = 5; by = 'rider'; to = 'rider'; step = 'collapse'; chunks = @(@{ dice = '1d6'; type = 'Physical'; weapon = $false; precision = $false }) },
        @{ n = 4; k = 'deal'; id = 5; calc = 6; attack = 0; roll = 0; by = 'rider'; to = 'rider'; step = 'collapse'; fake = $false; damage = 3 },
        @{ n = 5; f = 77; k = 'life'; unit = 'riderMount'; step = 'collapse'; state = 'Unconscious' }) } | ConvertTo-Json -Depth 6)
    if ($case[0] -ceq 'a fall without its calculation') { $run.events[1].deal = 77 } else { $e = $run.events; . $case[1] }
    if ((Test-KmcPlanFall $run $run.events[2]) -eq $case[2]) { $script:pass++; "PASS $($case[0])" } else { $script:fail++; "FAIL $($case[0])" }
}
# The Mammoth's fixed place, with the places recorded in runs 52160319971 (the human's, 0.17 ahead) and 51853677589.
. (Join-Path $RepositoryRoot 'scripts/runtime/ShortLegSeatChecks.ps1')
function New-Place($At) { if ($null -eq $At) { return $null }; return [pscustomobject]@{ x = $At[0]; y = $At[1]; z = $At[2] } }
$rest = @(0.0, 1.054, -0.15); $gone = '*does not say*'; $off = "*not at the Mammoth's resting place*"
foreach ($case in @(@('at rest', $rest, $rest, $null), @('mounted while its back swung forward', @(0.0173, 1.058, 0.0225), @(0.0173, 1.058, 0.0225), $off), @('ahead only', @(0.0, 1.054, 0.0225), $rest, $off),
    @('mounted while its back was low', @(0.0, 1.0219, -0.15), $rest, $off), @('a little off on two axes', @(0.004, 1.054, -0.146), $rest, $off), @('only the place for the rules is off', $rest, @(0.0, 1.054, 0.0225), "*for the rules*$off"),
    @('no number', @(0.0, 1.054, [double]::NaN), $rest, $off), @('an empty side', @($null, 1.054, -0.15), $rest, $gone), @('an empty text for a side', @('', 1.054, -0.15), $rest, $gone), @('a false for a side', @($false, 1.054, -0.15), $rest, $gone), @('no place', $null, $rest, $gone), @('no place for the rules', $rest, $null, $gone))) {
    $row = [pscustomobject]@{ seat = [pscustomobject]@{ riderRoot = (New-Place $case[1]) }; riderEntityFromMount = (New-Place $case[2]) }
    $said = $null; try { Assert-MammothPlace $row 'step' } catch { $said = $_.Exception.Message }
    if ($(if ($null -eq $case[3]) { $null -eq $said } else { $null -ne $said -and $said -clike $case[3] })) { $script:pass++; "PASS Mammoth: $($case[0])" } else { $script:fail++; "FAIL Mammoth: $($case[0]): said '$said'" }
}
"SADDLE READER PASS=$($script:pass) FAIL=$($script:fail) (offline)"
if ($script:fail) { exit 1 }
