# A left-handed rider against the same body right-handed (Assert-LeftHandSeat.ps1, and offline scripts/Test-LeftHandSeatReader.ps1).
# The game draws a left-handed body as an exact mirror, its bones named L_ on the right: every named bone of one hand must lie at the
# mirrored place of the same named bone of the other. Lengths are in the mount's own frame, which is a metre at the Horse's and the
# Mammoth's own size.
$script:MirrorParts = 'pelvis','hips','leftKnee','rightKnee','leftFoot','rightFoot'
# The point the seat hangs from. The Horse's idle moves its whole back by several centimetres, and the seat with it: there it is the live
# Chest bone of the same frame. On the Mammoth a rider hangs from its own root.
function Get-MirrorBase($Row, [string]$Species, [string]$Step) {
    if ($Species -cne 'Horse') { return @([double]$Row.seat.riderRoot.x, [double]$Row.seat.riderRoot.y, [double]$Row.seat.riderRoot.z) }
    if ([string]$Row.presentation -cnotmatch 'chestMountLocal=\((-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)\)') { throw "$Step names no Chest place." }
    return @([double]$Matches[1], [double]$Matches[2], [double]$Matches[3])
}
function Get-MirrorPlaces($Row, [string]$Species, [string]$Step) {
    $base = Get-MirrorBase $Row $Species $Step; $places = @{}
    foreach ($part in $script:MirrorParts) {
        $at = $Row.seat.$part; if ($null -eq $at) { throw "$Step has no $part." }
        $places[$part] = @(([double]$at.x - $base[0]), ([double]$at.y - $base[1]), ([double]$at.z - $base[2]))
    }
    return $places
}
# Side: -1 where the second rider must be the first one's mirror image, 1 where it must be the same.
function Assert-SamePlaces($First, $Second, [double]$Side, [string]$What) {
    foreach ($part in $script:MirrorParts) {
        $off = @(($Second[$part][0] - $Side * $First[$part][0]), ($Second[$part][1] - $First[$part][1]), ($Second[$part][2] - $First[$part][2]))
        for ($axis = 0; $axis -lt 3; $axis++) { if ([Math]::Abs($off[$axis]) -gt 0.01) { throw "$What $part is $([Math]::Round($off[$axis], 4)) m off on $('xyz'[$axis])." } }
    }
}
function Assert-Astride($Row, [string]$Step) {
    $s = $Row.seat
    foreach ($limb in 'Knee','Foot') { if ([double]$s."left$limb".x * [double]$s."right$limb".x -ge 0) { throw "$Step has both legs on one side." } }
    # A mirrored body's L_ bones are on the right, an ordinary one's on the left: crossed legs would also be one on each side.
    $side = if ([bool]$Row.rig.mirror) { 1 } else { -1 }
    if ($side * [double]$s.leftFoot.x -le 0) { throw "$Step has its legs crossed." }
    if ([Math]::Abs([double]$s.hips.x) -gt 0.06) { throw "$Step hips are $($s.hips.x) beside the middle." }
}
function Assert-MirrorOf($Right, $Left, [string]$Species, [string]$Step) {
    if ([bool]$Right.rig.mirror -or -not [bool]$Left.rig.mirror) { throw "$Step does not compare a right-handed with a left-handed body." }
    Assert-Astride $Left $Step
    Assert-SamePlaces (Get-MirrorPlaces $Right $Species $Step) (Get-MirrorPlaces $Left $Species $Step) -1 "$Step, mirrored,"
}
# Where the released seat holds a right-handed male human (runs 51758744157 and 51758767354, build c464c06a, whose seat is the released one).
$script:ReleasedHuman = @{
    Horse = @{ pelvis = @(0.0201, 0.7105, -0.1945); hips = @(0.0202, 0.6708, -0.1930); leftKnee = @(-0.3368, 0.4521, 0.0569); rightKnee = @(0.3773, 0.4521, 0.0391); leftFoot = @(-0.2476, 0.0508, -0.0741); rightFoot = @(0.2881, 0.0508, -0.0919) }
    Mammoth = @{ pelvis = @(0.0264, 0.6283, -0.0325); hips = @(0.0264, 0.6021, -0.0326); leftKnee = @(-0.2414, 0.5345, 0.1476); rightKnee = @(0.2942, 0.5345, 0.1359); leftFoot = @(-0.2626, 0.2721, 0.0393); rightFoot = @(0.3154, 0.2721, 0.0275) }
}
function Assert-ReleasedHuman($Row, [string]$Species, [string]$Step) {
    Assert-Astride $Row $Step
    Assert-SamePlaces $script:ReleasedHuman[$Species] (Get-MirrorPlaces $Row $Species $Step) 1 "$Step, against the released seat,"
}
