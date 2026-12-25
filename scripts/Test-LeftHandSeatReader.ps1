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
    return [pscustomobject]@{ rig = [pscustomobject]@{ mirror = $Mirror }; presentation = $Chest; seat = $seat }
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
        right = Row $false @(0,0,0) 'chestMountLocal=(-0.0002, 1.4862, 0.4768)' @{ pelvis = @(0.0199,2.1967,0.2823); hips = @(0.02,2.157,0.2838); leftKnee = @(-0.337,1.9383,0.5337); rightKnee = @(0.3771,1.9383,0.5159); leftFoot = @(-0.2478,1.537,0.4027); rightFoot = @(0.2879,1.537,0.3849) }
        left = Row $true @(0,0,0) 'chestMountLocal=(0.0002, 1.5027, 0.4168)' @{ pelvis = @(0.3602,2.2133,0.222); hips = @(0.3599,2.1737,0.2251); leftKnee = @(0.2386,1.9549,0.475); rightKnee = @(0.4813,1.9549,0.4572); leftFoot = @(0.3278,1.5537,0.3441); rightFoot = @(0.3921,1.5537,0.3262) }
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
Write-Output "Left-handed seat reader: PASS=$script:pass FAIL=0"
