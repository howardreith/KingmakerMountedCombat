[CmdletBinding()] param()
# The mirrored seat's own checks (scripts/runtime/MirroredSeatChecks.ps1) on the measurements of the released seat: runs 51758744157 (Horse)
# and 51758767354 (Mammoth), OLD LAPTOP, 25 December 2026. They must refuse the released left-handed rider, accept its right-handed twin and
# a true mirror image, and refuse each single fault. Offline; reads nothing else.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/MirroredSeatChecks.ps1')
$script:pass = 0
function Row([bool]$Mirror, [double[]]$Base, [string]$Chest, [hashtable]$Places) {
    $seat = [pscustomobject]@{ riderRoot = [pscustomobject]@{ x = $Base[0]; y = $Base[1]; z = $Base[2] } }
    foreach ($part in $Places.Keys) { $seat | Add-Member $part ([pscustomobject]@{ x = $Places[$part][0]; y = $Places[$part][1]; z = $Places[$part][2] }) }
    return [pscustomobject]@{ rig = [pscustomobject]@{ mirror = $Mirror; race = 'HumanRace'; gender = 'Male'; skeleton = 'MaleHuman'; preset = 'Human_Standard_VisualPreset'; originalSize = 'Medium'; thigh = 0.404; shin = 0.431 }; presentation = $Chest; seat = $seat; pair = [pscustomobject]@{ id = '9911ebe7-2f75-4678-ad49-26ec70dd50fd' } }
}
function Mirrored($Row) {
    $copy = ConvertFrom-Json (ConvertTo-Json $Row -Depth 6); $copy.rig.mirror = $true
    foreach ($part in $script:MirrorParts) { $copy.seat.$part.x = -$copy.seat.$part.x }
    return $copy
}
function Expect([string]$Name, [string]$Want, [scriptblock]$Body) {
    $got = 'accepted'; try { & $Body } catch { $got = $_.Exception.Message }
    if ($got -cnotlike $Want) { throw "FAIL ${Name}: wanted '$Want', got '$got'." }
    $script:pass++; Write-Output "  PASS $Name => $got"
}
$seats = @{
    Horse = @{
        right = Row $false @(0,0,0) 'chestMountLocal=(-0.0002, 1.4862, 0.4768);appliedSeatFromSource=(-0.1699,0.8705,-0.0144)' @{ pelvis = @(0.0199,2.1967,0.2823); hips = @(0.02,2.157,0.2838); leftKnee = @(-0.337,1.9383,0.5337); rightKnee = @(0.3771,1.9383,0.5159); leftFoot = @(-0.2478,1.537,0.4027); rightFoot = @(0.2879,1.537,0.3849) }
        left = Row $true @(0,0,0) 'chestMountLocal=(0.0002, 1.5027, 0.4168);appliedSeatFromSource=(0.1700,0.8706,-0.0148)' @{ pelvis = @(0.3602,2.2133,0.222); hips = @(0.3599,2.1737,0.2251); leftKnee = @(0.2386,1.9549,0.475); rightKnee = @(0.4813,1.9549,0.4572); leftFoot = @(0.3278,1.5537,0.3441); rightFoot = @(0.3921,1.5537,0.3262) }
        fault = '*legs on one side*' }
    Mammoth = @{
        right = Row $false @(0,1.0588,-0.1483) '' @{ pelvis = @(0.0264,1.6871,-0.1808); hips = @(0.0264,1.6609,-0.1809); leftKnee = @(-0.2414,1.5933,-0.0007); rightKnee = @(0.2942,1.5933,-0.0124); leftFoot = @(-0.2626,1.3309,-0.109); rightFoot = @(0.3154,1.3309,-0.1208) }
        left = Row $true @(0,1.0625,-0.1471) '' @{ pelvis = @(-0.0264,1.6903,-0.1781); hips = @(-0.0264,1.664,-0.1785); leftKnee = @(-0.1387,1.5965,0.0017); rightKnee = @(0.0859,1.5965,-0.0101); leftFoot = @(-0.1598,1.334,-0.1066); rightFoot = @(0.107,1.334,-0.1184) }
        fault = '*legs crossed*' }
}
foreach ($species in 'Horse','Mammoth') {
    $s = $seats[$species]; $good = Mirrored $s.right
    Expect "$species, the released left-handed human" $s.fault { Assert-MirrorOf $s.right $s.left $species 'before' }
    Expect "$species, the released right-handed human" 'accepted' { Assert-ReleasedHuman $s.right $species 'right' }
    Expect "$species, a true mirror image" 'accepted' { Assert-MirrorOf $s.right $good $species 'mirror' }
    foreach ($part in $script:MirrorParts) { foreach ($axis in 'x','y','z') {
        $bad = ConvertFrom-Json (ConvertTo-Json $good -Depth 6); $bad.seat.$part.$axis += 0.012
        Expect "$species, $part 1.2 cm off on $axis" "*$part is 0.01* m off on $axis*" { Assert-MirrorOf $s.right $bad $species 'moved' }
    } }
    $moved = ConvertFrom-Json (ConvertTo-Json $s.right -Depth 6); $moved.seat.hips.x += 0.012
    Expect "$species, a right-handed human 1.2 cm from the released seat" '*against the released seat, hips is*' { Assert-ReleasedHuman $moved $species 'moved' }
    Expect "$species, a right-handed rider taken for a left-handed one" '*does not compare*' { Assert-MirrorOf $s.right $s.right $species 'same' }
}
# The same right-handed human in another passing run (51761788305): its Horse seat had settled 1.0 cm further back. Not a fault.
$settled = Row $false @(0,0,0) 'chestMountLocal=(-0.0080, 1.5060, 0.4830);appliedSeatFromSource=(-0.1701,0.8738,-0.0248)' @{}
foreach ($part in $script:MirrorParts) { $r = $script:ReleasedHuman.Horse[$part]; $settled.seat | Add-Member $part ([pscustomobject]@{ x = $r[0] - 0.008; y = $r[1] + 0.0033 + 1.506; z = $r[2] - 0.0102 + 0.483 }) }
Expect 'Horse, the same human settled 1 cm further back' 'accepted' { Assert-ReleasedHuman $settled 'Horse' 'settled' }
$far = ConvertFrom-Json (ConvertTo-Json $settled -Depth 6); $far.presentation = $far.presentation.Replace('-0.0248', '-0.0400'); foreach ($part in $script:MirrorParts) { $far.seat.$part.z -= 0.0152 }
Expect 'Horse, settled 2.5 cm further back' '*settling included*' { Assert-ReleasedHuman $far 'Horse' 'far' }

# Twins and frames.
$right = $seats.Mammoth.right; $other = Mirrored $right; $other.rig.race = 'ElfRace'
Expect 'another body for a twin' '*two different bodies*' { Assert-MirrorOf $right $other 'Mammoth' 'body' }
$other = Mirrored $right; $other.rig.thigh = 0.465
Expect 'a longer leg for a twin' '*two different bodies*' { Assert-MirrorOf $right $other 'Mammoth' 'leg' }
$other = Mirrored $right; $other.rig.thigh = 0.406
Expect 'a leg exactly 2 mm longer' 'accepted' { Assert-MirrorOf $right $other 'Mammoth' 'limit' }
$other = Mirrored $right; $other.rig.PSObject.Properties.Remove('race')
Expect 'a body without its race' '*whose body it is (race)*' { Assert-MirrorOf $right $other 'Mammoth' 'nameless' }
foreach ($field in 'gender','skeleton','preset','originalSize') {
    $other = Mirrored $right; $other.rig.$field = 'Other'
    Expect "a twin of another $field" "*two different bodies ($field*" { Assert-MirrorOf $right $other 'Mammoth' $field }
}
$other = Mirrored $right; $other.rig.mirror = 'true'
Expect 'a hand given as a text' '*which hand it is*' { Assert-MirrorOf $right $other 'Mammoth' 'text' }
$later = ConvertFrom-Json (ConvertTo-Json $right -Depth 6)
Expect 'the same rider looked at again' 'accepted' { Assert-SameRider $right $later 'later' }
$later.pair.id = '74d0a62b-bfa3-4d02-ad4f-a54ba3fb6bcf'
Expect 'another pair looked at later' '*not the pair that was mounted*' { Assert-SameRider $right $later 'later' }
Expect 'another hand looked at later' "*changed its rider's hand*" { Assert-SameRider $right (Mirrored $right) 'later' }
Expect 'pairs in either order' 'accepted' {
    $pairs = @(Get-HandPairs @('human-left','human-right','human-right-2','human-left-2','dwarf-left'))
    if ($pairs.Count -ne 2 -or $pairs[1].left -cne 'human-left-2' -or $pairs[1].right -cne 'human-right-2') { throw 'wrong pairs' }
}
Expect 'a missing right-handed twin' '*human has no right-handed twin*' { [void]@(Get-HandPairs @('human-left','elf-right','elf-left')) }
Expect 'a missing left-handed twin' '*human-2 has no left-handed twin*' { [void]@(Get-HandPairs @('human-left','human-right','human-right-2')) }
Expect 'the same body twice' '*human-left is there twice*' { Get-HandPairs @('human-left','human-right','human-left') }
# Frames of one watch: count, own and other depths of shin and boot, and the number of the first frame.
$legs = @(0.0264) + @(-0.2678,-0.0676,0.18, 0.2678,-0.0676,0.1685, -0.289,-0.33,0.0719, 0.289,-0.33,0.0601, -0.30,-0.36,0.19, 0.30,-0.36,0.18)
$mirroredPlaces = @(for ($n = 0; $n -lt 19; $n++) { if ($n -eq 0 -or $n % 3 -eq 1) { -$legs[$n] } else { $legs[$n] } })
function Watch([int]$Count, [double[]]$Depths, [hashtable]$Set = @{}, [int]$First = 1000) {
    $rows = @(for ($n = 0; $n -lt $Count; $n++) { ,@('still-human', ($First + 6 * $n), 'idle', (0.1 * $n), 'IdleClip', (0.1 * $n), $Depths[0], $Depths[1], $Depths[2], $Depths[3]) })
    $hands = [pscustomobject]@{ rows = $rows; dropped = 0; broken = 0; legsLeast = @($legs); legsMost = @($legs) }
    $watch = [pscustomobject]@{ fault = $null; meshFault = $null; frames = $Count; meshFrames = $Count; hands = $hands }
    foreach ($name in $Set.Keys) { if ($null -ne $hands.PSObject.Properties[$name]) { $hands.$name = $Set[$name] } else { $watch.$name = $Set[$name] } }
    return $watch
}
$spans = @{ 'still-human' = @(1000, 1900) }
function LeftWatch([int]$Count, [double[]]$Depths, [hashtable]$Set = @{}) { return Watch $Count $Depths $Set 1401 }
function Judge($R, $L, [string]$Species = 'Mammoth', [string]$Phase = 'motion') {
    $seen = @{}; [void]@(Assert-HandsAlike @(Get-HandFrames $R $false 40 'right' $spans $seen) @(Get-HandFrames $L $true 40 'left' $spans $seen) $Species $Phase 'pair')
}
$even = 0.05,0.15,0.05,0.15
Expect 'two hands equally deep' 'accepted' { Judge (Watch 50 $even) (LeftWatch 50 $even) }
Expect 'one watch that saw a deeper moment than the other, for both hands alike' 'accepted' { Judge (Watch 50 @(0.03,0.10,0.03,0.10)) (LeftWatch 50 @(0.10,0.20,0.10,0.20)) }
Expect 'a left-handed shin deeper in the same frames' '*left-handed shin 0.1* m deep*' { Judge (Watch 50 $even) (LeftWatch 50 @(0.10,0.15,0.05,0.15)) }
Expect 'the same fault seen from the right-handed rider alone' '*left-handed boot 0.18 m deep*' { Judge (Watch 50 @(0.05,0.15,0.05,0.18)) (LeftWatch 50 $even) }
Expect 'a deeper right-handed leg, which is no fault of the left hand' 'accepted' { Judge (Watch 50 @(0.10,0.15,0.05,0.15)) (LeftWatch 50 $even) }
Expect 'the narrower limit at rest' '*left-handed boot 0.065 m deep*' { Judge (Watch 50 @(0,0.05,0,0.05)) (LeftWatch 50 @(0,0.065,0,0.05)) 'Mammoth' 'rest' }
Expect 'exactly 1 cm at rest' 'accepted' { Judge (Watch 50 @(0,0.06,0,0.06)) (LeftWatch 50 @(0,0.07,0,0.06)) 'Mammoth' 'rest' }
Expect 'a tenth of a millimetre more' '*left-handed boot 0.0701 m deep*' { Judge (Watch 50 @(0,0.06,0,0.06)) (LeftWatch 50 @(0,0.0701,0,0.06)) 'Mammoth' 'rest' }
Expect 'both hands sunk alike' '*more than the released seat ever had*' { Judge (Watch 50 @(0.05,0.30,0.05,0.30)) (LeftWatch 50 @(0.05,0.30,0.05,0.30)) }
Expect 'a short watch' '*39 frames of both hands*' { Judge (Watch 39 $even) (LeftWatch 50 $even) }
Expect 'a watch without the other hand' '*0 frames of both hands*' { Judge (Watch 50 $even) (LeftWatch 50 $even @{ hands = $null }) }
Expect 'fewer frames than were measured' '*50 frames of both hands, 60 measured*' { Judge (Watch 50 $even @{ meshFrames = 60 }) (LeftWatch 50 $even) }
Expect 'frames the observer had no room for' '*50 frames of both hands*' { Judge (Watch 50 $even @{ dropped = 1 }) (LeftWatch 50 $even) }
Expect 'two hands measured on different vertices' '*1 frames whose two hands*' { Judge (Watch 50 $even @{ broken = 1 }) (LeftWatch 50 $even) }
Expect 'a watch with a fault' '*was not measured: no rider mesh*' { Judge (Watch 50 $even @{ fault = 'no rider mesh' }) (LeftWatch 50 $even) }
Expect 'one watch given for both riders' '*left has a repeated frame*' { Judge (Watch 50 $even) (Watch 50 $even) }
$twice = Watch 50 $even; $twice.hands.rows[7][1] = 1000
Expect 'one frame counted twice' '*repeated frame*' { Judge $twice (LeftWatch 50 $even) }
$late = Watch 50 $even; $late.hands.rows[49][1] = 1901
Expect 'a frame after the watch' '*outside its own steps*' { Judge $late (LeftWatch 50 $even) }
$late = Watch 50 $even; $late.hands.rows[3][0] = 'rode-human'
Expect 'a frame of another step' '*outside its own steps*' { Judge $late (LeftWatch 50 $even) }
$text = Watch 50 $even; $text.hands.rows[7][1] = '1042'
Expect 'a frame number given as a text' '*without its number*' { Judge $text (LeftWatch 50 $even) }
foreach ($bad in @('no depth', $null), @('an empty depth', ''), @('false for a depth', $false), @('a depth that is no number', [double]::NaN)) {
    $hole = Watch 50 $even; $hole.hands.rows[7][8] = $bad[1]
    Expect $bad[0] '*a depth of frame 1042, is no number*' { Judge $hole (LeftWatch 50 $even) }
}
Expect 'a negative depth' '*impossible depth*' { Judge (Watch 50 @(0.05,-0.1,0.05,0.15)) (LeftWatch 50 $even) }
Expect 'no frames of one rider' '*lacks one rider*' { [void]@(Assert-HandsAlike @() @(Get-HandFrames (LeftWatch 50 $even) $true 40 'left' $spans @{}) 'Mammoth' 'motion' 'pair') }
# The one frame of an observation counts as well.
function Look([double[]]$Depths, $Whole = $true) {
    $row = ConvertFrom-Json (ConvertTo-Json $right -Depth 6)
    $row.seat | Add-Member riderMesh ([pscustomobject]@{ shin = [pscustomobject]@{ deepest = $Depths[0] }; boot = [pscustomobject]@{ deepest = $Depths[1] }; otherHand = [pscustomobject]@{ whole = $Whole; shin = $Depths[2]; boot = $Depths[3] } })
    return $row
}
Expect 'an observation with a boot 25 cm deep' '*more than the released seat ever had (seat-human-right)*' { [void]@(Assert-HandsAlike @(@(Get-HandFrames (Watch 50 @(0,0.1,0,0.1)) $false 40 'right' $spans @{}) + @(Get-HandLook (Look @(0,0.25,0,0.25)) 'seat-human-right')) @(Get-HandFrames (LeftWatch 50 @(0,0.1,0,0.1)) $true 40 'left' $spans @{}) 'Horse' 'rest' 'pair') }
Expect 'an observation of different vertices' '*on different vertices*' { Get-HandLook (Look $even $false) 'seat-human-right' }
Expect 'an observation without the other hand' '*no second hand*' { Get-HandLook $right 'seat-human-right' }
# The leg bones, apart from every depth.
Expect 'two riders whose legs are mirror images' 'accepted' { [void]@(Assert-LegsAlike (Watch 50 $even) (LeftWatch 50 $even @{ legsLeast = $mirroredPlaces; legsMost = $mirroredPlaces }) 'pair') }
Expect 'a left-handed rider whose legs are not mirrored' '*moves the hips x*' { [void]@(Assert-LegsAlike (Watch 50 $even) (LeftWatch 50 $even) 'pair') }
foreach ($n in 1..18) {
    $bent = @($mirroredPlaces); $bent[$n] += 0.03
    Expect "a left leg bent 3 cm for one frame, $($script:MirrorLegs[$n])" "*moves the $($script:MirrorLegs[$n]) to*" { [void]@(Assert-LegsAlike (Watch 50 $even) (LeftWatch 50 $even @{ legsLeast = $mirroredPlaces; legsMost = $bent }) 'pair') }
}
# The review's own case: the depths alone take the bent leg's bent mirror image for a fair comparison; the bones do not.
$deep = LeftWatch 50 @(0.13,0.15,0.13,0.15) @{ legsLeast = $mirroredPlaces; legsMost = $bent }; $deep.hands.rows[7][6] = 0.14; $deep.hands.rows[7][8] = 0.05
Expect 'a deformed left leg that brings its own mirror image: by depth' 'accepted' { Judge (Watch 50 $even) $deep }
Expect 'a deformed left leg that brings its own mirror image: by its bones' '*moves the right toe z to*' { [void]@(Assert-LegsAlike (Watch 50 $even) $deep 'pair') }
Expect 'a watch that does not say where the legs were' '*does not say where*' { [void]@(Assert-LegsAlike (Watch 50 $even) (LeftWatch 50 $even @{ legsMost = $null }) 'pair') }
Write-Output "Left-handed seat reader: PASS=$script:pass FAIL=0"
