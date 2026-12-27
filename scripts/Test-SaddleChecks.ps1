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
# The same, read in the frame it was put on: a later step must show that very saddle among the renderers, and the recorder must have waited for it.
function New-Joined([double]$Waited, $Then, [int]$Made = 7, [string]$Animal = 'a') {
    $rows = @(foreach ($drawn in $false, $true) { $r = New-Row; $r.saddleWaitSeconds = $Waited; $r | Add-Member -NotePropertyName unit -NotePropertyValue 'rider'; $r.companion | Add-Member -NotePropertyName id -NotePropertyValue 'a'
        $r.companion.saddle | Add-Member -NotePropertyName made -NotePropertyValue 7; $r.companion.saddle.drawnWithAnimal = $drawn; $r })
    $rows[1].companion.saddle.drawnWithAnimal = $Then; $rows[1].companion.saddle.made = $Made; $rows[1].companion.id = $Animal
    return [pscustomobject]@{ steps = @([pscustomobject]@{ id = 'step'; result = [pscustomobject]@{ seat = @($rows[0]) } }, [pscustomobject]@{ id = 'pause'; result = [pscustomobject]@{ } }, [pscustomobject]@{ id = 'later'; result = [pscustomobject]@{ seat = @($rows[1]) } }) }
}
function Get-KmcPlanRow($Run, [string]$Step) { return @($Run.steps | Where-Object { $_.id -ceq $Step })[0] }
Check 'a saddle read in the frame it was put on' (Get-BarebackSeat (New-Joined 0.2 $true) 'step') $true ''
Check 'the same without a wait' (Get-BarebackSeat (New-Joined 0 $true) 'step') $true 'not drawn'
Check 'the same, never among the renderers' (Get-BarebackSeat (New-Joined 0.2 $false) 'step') $true 'not drawn'
Check 'the same, but another saddle later' (Get-BarebackSeat (New-Joined 0.2 $true 8) 'step') $true 'not drawn'
Check 'the same, but another animal later' (Get-BarebackSeat (New-Joined 0.2 $true 7 'b') 'step') $true 'not drawn'
$r = New-Joined 0.2 $true; $r.steps = @($r.steps[2], $r.steps[1], $r.steps[0]); Check 'the same, seen among the renderers only before' (Get-BarebackSeat $r 'step') $true 'not drawn'
$r = New-Joined 0.2 $true; $r.steps[0].result.seat[0].companion.saddle.enabled = $false; Check 'the same, hidden' (Get-BarebackSeat $r 'step') $true 'not drawn'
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
function New-Seat([double]$Tilt, [double]$Slip = 0) {
    $sin = [Math]::Sin($Tilt * [Math]::PI / 180); $cos = [Math]::Cos($Tilt * [Math]::PI / 180); $rise = 0.30 * 0.90 / 1.515; $behind = 0.06 * 0.90 / 1.515
    return ConvertFrom-Json (@{ saddleSize = 0.90; seat = @{ riderRoot = @{ x = 0; y = 1; z = -0.3 }; mountWorldScale = @{ x = 1.515; y = 1.515; z = 1.515 }; backUp = @{ x = 0; y = $cos; z = $sin }; backForward = @{ x = 0; y = -$sin; z = $cos }
        declaredSeatTop = @{ x = 0; y = 1.25; z = -0.74 }; hips = @{ x = $Slip; y = 1.25 + $rise * $cos + $behind * $sin + 0.085; z = -0.74 + $rise * $sin - $behind * $cos } } } | ConvertTo-Json -Depth 5)
}
foreach ($case in @(@('one seat on two slopes', 9, 28, 0, $false), @('a seat that slipped 2 cm', 9, 28, 0.02, $true))) {
    $said = $null; try { Assert-BarebackSameSeat (New-Seat $case[1]) (New-Seat $case[2] $case[3]) } catch { $said = $_.Exception.Message }
    if (($null -ne $said) -eq $case[4]) { $script:pass++; "PASS $($case[0])" } else { $script:fail++; "FAIL $($case[0]): said '$said'" }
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
# The Bear's Rend, the one delivery without an attack of its own (Test-KmcPlanRend in CavalierPlan.ps1), as recorded in run 51867660732, and falsified in every part.
foreach ($name in 'Get-KmcPlanGuid','Test-KmcPlanRend') {
    $tree = [Management.Automation.Language.Parser]::ParseFile((Join-Path $RepositoryRoot 'scripts/runtime/CavalierPlan.ps1'), [ref]$null, [ref]$null)
    . ([scriptblock]::Create($tree.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -ceq $name }, $true).Extent.Text))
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
"SADDLE READER PASS=$($script:pass) FAIL=$($script:fail) (offline)"
if ($script:fail) { exit 1 }
