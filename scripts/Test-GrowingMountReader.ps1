# The reader of the growing-mount plans (runtime/Assert-GrowingMount.ps1: horse-grows, horse-held, mammoth-grows, mammoth-held) through the plans' own
# assert files, on made-up evidence with the numbers of jobs 52345637020 (Horse) and 52347267013 (Mammoth). Offline; needs no game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$script:passed = 0
function Case([string]$Name, [scriptblock]$Body) { & $Body }
function Copy-Json($Value) { return (ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $Value -Depth 20 -Compress)) }
function V($x, $y, $z) { return @{ x = [double]$x; y = [double]$y; z = [double]$z } }
$animals = @{
    Horse = @{ usual = 1.0; huge = 1.5152; place = @{ Large = (V 0 1.425 0.468); Huge = (V 0 1.5457 0.3089) }; ahead = @{ Large = 2.0764; Huge = 2.0764 }; behind = @{ Large = 1.1405; Huge = 1.1405 }; hips = @{ Large = 0.365; Huge = 0.231 }; high = @{ Large = 2.182; Huge = 2.045 } }
    Mammoth = @{ usual = 1.5152; huge = 2.2957; place = @{ Large = (V 0 1.054 -0.15); Huge = (V 0 1.1308 -0.1602) }; ahead = @{ Large = 1.3822; Huge = 1.2412 }; behind = @{ Large = 1.8361; Huge = 1.9771 }; hips = @{ Large = 0.3719; Huge = 0.2389 }; high = @{ Large = 1.6564; Huge = 1.5283 } }
}
$courses = @{ held = @('already:Huge:1','shrunk:Large:1','grew:Huge:1','normal:Large:1'); grows = @('normal:Large:1','grew:Huge:1','rode:Huge:1','shrunk:Large:1','already:Huge:2','returned:Huge:3') }
function New-Run([string]$Animal, [string]$Course) {
    $a = $animals[$Animal]; $steps = @(); $first = $true
    $landed = @{ unit = 'rider'; mounted = $false; riderSize = 'Medium'; rig = @{ worldScale = (V 1 1 1) } }
    foreach ($look in $courses[$Course]) {
        $step, $size, $pair = $look.Split(':'); $scale = $(if ($size -ceq 'Huge') { $a.huge } else { $a.usual })
        $row = @{ unit = 'rider'; mounted = $true; riderSize = 'Medium'; poseHealthy = $true; poseFailure = $null; pair = @{ id = "pair-$pair" }; companion = @{ species = $Animal; size = $size }; rig = @{ worldScale = (V 1 1 1) }; riderEntityFromMount = $a.place[$size]
            seat = @{ mountWorldScale = (V $scale $scale $scale); hips = (V 0 $a.high[$size] 0.1); hipsAboveSurface = $a.hips[$size]; hipsInside = 0.0; kneeInside = 0.0; leftKneeOutside = 0.09; rightKneeOutside = 0.09; legsOnOneSide = $false } }
        if ($Course -ceq 'grows') { $row.companion.id = 'pet' }
        $row.seat.riderMesh = @{ mountMeshes = 1 }
        if ($step -ceq 'returned') {
            $row.riderOriginalSize = 'Medium'; $row.pair.generation = 3
            $row.poseProfile = $row.companion.pairProfile = "medium-humanoid-$($Animal.ToLowerInvariant())-v1"
            $row.companion.viewScale = $row.seat.mountWorldScale
            $landed.companion = $row.companion
            $large = Copy-Json $row; $large.riderSize = 'Large'; $large.rig.worldScale = V 1.5152 1.5152 1.5152
            # Both models grew one category. Their relative proportions match the normal seat.
            $large.seat.hips.y = $a.high.Large; $large.seat.hipsAboveSurface = $a.hips.Large
            $foot = @{ unit = 'rider'; mounted = $false; riderSize = 'Large'; riderOriginalSize = 'Medium'; companion = $large.companion; rig = $large.rig; mountControl = @{ visible = $true; enabled = $true } }
            $steps += @{ id = 'large-foot'; result = @{ seat = @($foot); sinceLast = @{ frames = 2; fault = $null; meshFault = $null; framesLegsOnOneSide = 0 } } }
            $steps += @{ id = 'large-on'; result = @{ pair = @{ id = 'pair-3'; generation = 3; rider = 'owner'; mount = 'pet' } } }
            $steps += @{ id = 'large-seat'; result = @{ seat = @($large); sinceLast = @{ frames = 2; fault = $null; meshFault = $null; framesLegsOnOneSide = 0 } } }
        }
        $steps += @{ id = $step; do = 'observe'; result = @{ seat = @($row); sinceLast = $(if ($first) { $null } else { @{ frames = 23; fault = $null; meshFault = $null; framesLegsOnOneSide = 0 } }) } }
        $steps += @{ id = "$step-rules"; do = 'observe'; result = @{ rules = @{ threatAhead = $a.ahead[$size]; threatBehind = $a.behind[$size] } } }; $first = $false
    }
    if ($Course -ceq 'grows') { $steps += @{ id = 'returned-off'; result = @{ dismounted = $true } } }
    $steps += @{ id = 'foot'; do = 'observe'; result = @{ seat = @($landed); sinceLast = @{ frames = 2; fault = $null; meshFault = $null; framesLegsOnOneSide = 0 } } }
    return Copy-Json @{ steps = $steps; finish = @{ mounted = 0 }; units = @{ rider = @{ id = 'owner' } } }
}
function Read-Growth([string]$Animal, [string]$Course, [scriptblock]$Change = { }) {
    $run = New-Run $Animal $Course; $at = { param($Step) @($run.steps | Where-Object { $_.id -ceq $Step })[0].result }
    & $Change; & (Join-Path $PSScriptRoot "runtime/cavalier-plans/$($Animal.ToLowerInvariant())-$Course.assert.ps1") $run
}
function Good([string]$What, [scriptblock]$Body) { try { $null = & $Body } catch { throw "FAIL ${What}: $($_.Exception.Message)" }; $script:passed++; Write-Output "PASS $What" }
function Refused([string]$What, [string]$Reason, [scriptblock]$Body) {
    $said = $null; try { $null = & $Body } catch { $said = $_.Exception.Message }
    if ($null -eq $said -or $said -cnotlike "*$Reason*") { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS refused: $What"
}
foreach ($animal in 'Horse','Mammoth') { foreach ($course in 'held','grows') {
    $n = "$animal, $course"; $huge = 'grew'
    Good "$n" { Read-Growth $animal $course }
    Refused "$n`: drawn 1.5 times too large after the growth" 'times their own size' { Read-Growth $animal $course { (& $at $huge).seat[0].rig.worldScale = [pscustomobject](V 1.515 1.515 1.515) } }
    Refused "$n`: shrunk with the animal" 'times their own size' { Read-Growth $animal $course { (& $at 'shrunk').seat[0].rig.worldScale = [pscustomobject](V 0.66 0.66 0.66) } }
    Refused "$n`: the place that grows with the animal" "puts the rider's point at" { Read-Growth $animal $course { (& $at $huge).seat[0].riderEntityFromMount = Copy-Json $animals[$animal].place.Large } }
    Refused "$n`: a place beside the declared one at the ordinary size" "puts the rider's point at" { Read-Growth $animal $course { $p = (& $at 'normal').seat[0].riderEntityFromMount; $p.z = $p.z + 0.006 } }
    Refused "$n`: threatens 5 cm less behind" 'has threatBehind at' { Read-Growth $animal $course { $r = (& $at "$huge-rules").rules; $r.threatBehind = $r.threatBehind - 0.05 } }
    Refused "$n`: a knee in the animal" 'a knee' { Read-Growth $animal $course { (& $at $huge).seat[0].seat.kneeInside = 0.05 } }
    Refused "$n`: hips 15 cm lower" 'has the hips' { Read-Growth $animal $course { $s = (& $at $huge).seat[0].seat; $s.hipsAboveSurface = $s.hipsAboveSurface - 0.1 } }
    Refused "$n`: both legs on one side" 'both legs on one side of the animal' { Read-Growth $animal $course { (& $at $huge).seat[0].seat.legsOnOneSide = $true } }
    Refused "$n`: both legs on one side on the way" 'both legs were on one side in 3 frames' { Read-Growth $animal $course { (& $at 'shrunk').sinceLast.framesLegsOnOneSide = 3 } }
    Refused "$n`: nothing measured on the way" 'Nothing was measured' { Read-Growth $animal $course { (& $at 'shrunk').sinceLast = $null } }
    Refused "$n`: an animal that did not grow" 'Not exercised' { Read-Growth $animal $course { (& $at $huge).seat[0].companion.size = 'Large' } }
    Refused "$n`: another pair" 'The pair changed' { Read-Growth $animal $course { (& $at 'shrunk').seat[0].pair.id = 'pair-9' } }
    Refused "$n`: still mounted at the end" 'did not end on foot' { Read-Growth $animal $course { $run.finish.mounted = 1 } }
}
    # Seen in job 52368786330 (Mammoth, its back sunk while it trumpets) and never on the Horse, whose rider follows the back.
    if ($animal -ceq 'Mammoth') {
        Good 'Mammoth, grows: the back sinks under a rider who stays in place' { Read-Growth $animal 'grows' { (& $at 'grew').seat[0].seat.hipsAboveSurface = 0.3199 } }
        Refused 'Mammoth, grows: 30 cm too high, as until 0.3.3' 'm over the ground' { Read-Growth $animal 'grows' { (& $at 'grew').seat[0].seat.hips.y = 3.804 / 2.2957 } }
        Refused 'Mammoth, grows: 18 cm too low, as until 0.3.3' 'm over the ground' { Read-Growth $animal 'grows' { (& $at 'already').seat[0].seat.hips.y = 3.333 / 2.2957 } }
    } else { Refused 'Horse, grows: 15 cm higher over the coat' 'has the hips' { Read-Growth $animal 'grows' { (& $at 'grew').seat[0].seat.hipsAboveSurface = 0.34 } } }
    if ($animal -ceq 'Mammoth') {
        Good 'Mammoth, held: the coat sinks only on the second growth' { Read-Growth 'Mammoth' 'held' { (& $at 'grew').seat[0].seat.hipsAboveSurface = 0.3199 } }
        Good 'Mammoth, held: the coat sinks only on the first mounting' { Read-Growth 'Mammoth' 'held' { (& $at 'already').seat[0].seat.hipsAboveSurface = 0.3199 } }
        # Each observation is within 3 cm of its expected height, yet the two differ by over 4 cm.
        Refused 'Mammoth, held: real drift with equal coat readings' 'm apart on one Huge' {
            Read-Growth 'Mammoth' 'held' {
                (& $at 'already').seat[0].seat.hips.y = 1.5193
                (& $at 'grew').seat[0].seat.hips.y = 1.5373
            }
        }
    } else {
        Refused 'Horse, held: real drift above the coat' 'm apart on one Huge' {
            Read-Growth 'Horse' 'held' { (& $at 'grew').seat[0].seat.hipsAboveSurface = 0.261 }
        }
    }
    Good "$animal, held: no frame between the last look and the dismount" { Read-Growth $animal 'held' { (& $at 'foot').sinceLast = $null } }
    Refused "$animal, held: a fault in the last measurement" 'frames were measured' { Read-Growth $animal 'held' { (& $at 'foot').sinceLast.fault = 'x' } }
    Refused "$animal, held: another size on foot" 'On foot the rider is drawn' { Read-Growth $animal 'held' { (& $at 'foot').seat[0].rig.worldScale.y = 0.66 } }
    foreach ($look in 'large-foot','large-seat') {
        Good "$animal, enlarged: no watch before $look" { Read-Growth $animal 'grows' { (& $at $look).sinceLast = $null } }
        Good "$animal, enlarged: no sampled frame before $look" { Read-Growth $animal 'grows' { (& $at $look).sinceLast.frames = 0 } }
        Refused "$animal, enlarged: a fault before $look" 'frames were measured' { Read-Growth $animal 'grows' { (& $at $look).sinceLast.fault = 'no live surface under the seat' } }
        Refused "$animal, enlarged: both legs on one side before $look" 'both legs were on one side in 2 frames' { Read-Growth $animal 'grows' { (& $at $look).sinceLast.framesLegsOnOneSide = 2 } }
    }
    Refused "$animal, enlarged: no watch across expiry" 'Nothing was measured' { Read-Growth $animal 'grows' { (& $at 'returned').sinceLast = $null } }
    foreach ($look in 'large-foot','large-seat','returned','foot') {
        Refused "$animal, enlarged: mesh fault before $look" 'no mount skin could be baked' { Read-Growth $animal 'grows' { (& $at $look).sinceLast.meshFault = 'no mount skin could be baked' } }
    }
    foreach ($look in 'large-seat','returned') {
        Refused "$animal, enlarged: no mesh at $look" 'measured no mount meshes' { Read-Growth $animal 'grows' { (& $at $look).seat[0].seat.riderMesh.mountMeshes = 0 } }
        Refused "$animal, enlarged: mesh fault at $look" 'no mount skin could be baked' { Read-Growth $animal 'grows' {
            if ($look -ceq 'large-seat') { (& $at $look).sinceLast = $null }
            (& $at $look).seat[0].seat.riderMesh = [pscustomobject]@{ fault = 'no mount skin could be baked' }
        } }
    }
    Refused "$animal, enlarged: disabled button" 'Mount was unavailable' { Read-Growth $animal 'grows' { (& $at 'large-foot').seat[0].mountControl.enabled = $false } }
    Refused "$animal, enlarged: another mount" 'same animal' { Read-Growth $animal 'grows' { (& $at 'large-on').pair.mount = 'other' } }
    Refused "$animal, enlarged: no rider growth" 'lost the Large rider' { Read-Growth $animal 'grows' { (& $at 'large-seat').seat[0].riderSize = 'Medium' } }
    Refused "$animal, enlarged: inherited animal scale" 'drew the rider' { Read-Growth $animal 'grows' { (& $at 'large-seat').seat[0].rig.worldScale.y = 2.2957 } }
    Refused "$animal, enlarged: animal shrank too" "changed the Huge companion" { Read-Growth $animal 'grows' { (& $at 'returned').seat[0].companion.viewScale.y = $animals[$animal].usual } }
    Refused "$animal, enlarged: wrong pose" 'lost the original seat' { Read-Growth $animal 'grows' { (& $at 'large-seat').seat[0].poseProfile = 'other' } }
    Refused "$animal, enlarged: anchor moves with the rider" "puts the rider's point at" { Read-Growth $animal 'grows' { (& $at 'large-seat').seat[0].riderEntityFromMount.z += 0.01 } }
    Refused "$animal, enlarged: knee buried before expiry" 'a knee' { Read-Growth $animal 'grows' { (& $at 'large-seat').seat[0].seat.kneeInside = 0.05 } }
    Refused "$animal, enlarged: sits at the smaller rider's height" 'has the hips' { Read-Growth $animal 'grows' {
        $s = (& $at 'large-seat').seat[0].seat; $s.hipsAboveSurface = $animals[$animal].hips.Huge; $s.hips.y = $animals[$animal].high.Huge
    } }
    Refused "$animal, enlarged: scale at mounting restored on dismount" 'On foot the rider is drawn' { Read-Growth $animal 'grows' { (& $at 'foot').seat[0].rig.worldScale.y = 1.5152 } }
    Good "$animal, enlarged: no sampled frame before the final dismount" { Read-Growth $animal 'grows' { (& $at 'foot').sinceLast = $null } }
    Refused "$animal, enlarged: lost companion on dismount" 'foot lost the Huge' { Read-Growth $animal 'grows' { (& $at 'foot').seat[0].companion = $null } }
    Refused "$animal, enlarged: another companion on dismount" 'foot lost the Huge' { Read-Growth $animal 'grows' { (& $at 'foot').seat[0].companion.id = 'other' } }
    Refused "$animal, enlarged: another species on dismount" 'foot lost the Huge' { Read-Growth $animal 'grows' { (& $at 'foot').seat[0].companion.species = 'Bear' } }
    Refused "$animal, enlarged: companion shrank on dismount" 'foot lost the Huge' { Read-Growth $animal 'grows' { (& $at 'foot').seat[0].companion.size = 'Large' } }
    foreach ($axis in 'x','y','z') {
        Refused "$animal, enlarged: companion scale reset on $axis on dismount" "changed the Huge companion's scale on $axis" { Read-Growth $animal 'grows' { (& $at 'foot').seat[0].companion.viewScale.$axis = $animals[$animal].usual } }
    }
    Refused "$animal, enlarged: rider still Large" 'lost the Medium rider' { Read-Growth $animal 'grows' { (& $at 'returned').seat[0].riderSize = 'Large' } }
    Refused "$animal, enlarged: another generation" 'replaced the mounted pair' { Read-Growth $animal 'grows' { (& $at 'returned').seat[0].pair.generation++ } }
    Refused "$animal, enlarged: no dismount" 'Dismount after' { Read-Growth $animal 'grows' { (& $at 'returned-off').dismounted = $false } }
}
Write-Output "Growing mount reader: $script:passed checks passed."
