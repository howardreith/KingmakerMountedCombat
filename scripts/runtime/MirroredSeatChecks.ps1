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
    # The Horse's seat settles once per mounting on the standing pose of that moment. For one and the same right-handed human it settled
    # between 0.014 and 0.025 m behind the Chest in fifteen stored mountings; sideways it never varied by more than 0.0003 m.
    $places['settled'] = 0.0
    if ($Species -ceq 'Horse') {
        if ([string]$Row.presentation -cnotmatch 'appliedSeatFromSource=\((-?[0-9.]+),(-?[0-9.]+),(-?[0-9.]+)\)') { throw "$Step names no settled seat." }
        $places['settled'] = [double]$Matches[3]
    }
    return $places
}
# One centimetre, sideways, up and along the animal. Along the animal the two mountings' own settling difference is taken out first, and
# is itself bounded: with it the two may lie 2 cm apart there, never more.
# Side: -1 where the second rider must be the first one's mirror image, 1 where it must be the same.
function Assert-SamePlaces($First, $Second, [double]$Side, [string]$What) {
    $settled = $Second['settled'] - $First['settled']
    foreach ($part in $script:MirrorParts) {
        $off = @(($Second[$part][0] - $Side * $First[$part][0]), ($Second[$part][1] - $First[$part][1]), ($Second[$part][2] - $First[$part][2]))
        if ([Math]::Abs($off[2]) -gt 0.02) { throw "$What $part is $([Math]::Round($off[2], 4)) m off on z, settling included." }
        $off[2] -= $settled
        for ($axis = 0; $axis -lt 3; $axis++) { if ([Math]::Abs($off[$axis]) -gt 0.01) { throw "$What $part is $([Math]::Round($off[$axis], 4)) m off on $('xyz'[$axis])." } }
    }
}
function Assert-Astride($Row, [string]$Species, [string]$Step) {
    $s = $Row.seat
    foreach ($limb in 'Knee','Foot') { if ([double]$s."left$limb".x * [double]$s."right$limb".x -ge 0) { throw "$Step has both legs on one side." } }
    # A mirrored body's L_ bones are on the right, an ordinary one's on the left: crossed legs would also be one on each side.
    $side = if ([bool]$Row.rig.mirror) { 1 } else { -1 }
    if ($side * [double]$s.leftFoot.x -le 0) { throw "$Step has its legs crossed." }
    $beside = [double]$s.hips.x - (Get-MirrorBase $Row $Species $Step)[0]
    if ([Math]::Abs($beside) -gt 0.06) { throw "$Step hips are $([Math]::Round($beside, 4)) beside the middle." }
}
function Assert-MirrorOf($Right, $Left, [string]$Species, [string]$Step) {
    if ([bool]$Right.rig.mirror -or -not [bool]$Left.rig.mirror) { throw "$Step does not compare a right-handed with a left-handed body." }
    foreach ($field in 'race','thigh','shin') { if ($null -eq (Get-MirrorField $Right.rig $field) -or $null -eq (Get-MirrorField $Left.rig $field)) { throw "$Step does not say whose body it is ($field)." } }
    if ([string]$Right.rig.race -cne [string]$Left.rig.race -or [Math]::Abs([double]$Right.rig.thigh - [double]$Left.rig.thigh) -gt 0.002 -or [Math]::Abs([double]$Right.rig.shin - [double]$Left.rig.shin) -gt 0.002) { throw "$Step compares two different bodies." }
    Assert-Astride $Left $Species $Step
    Assert-SamePlaces (Get-MirrorPlaces $Right $Species $Step) (Get-MirrorPlaces $Left $Species $Step) -1 "$Step, mirrored,"
}
# Where the released seat holds a right-handed male human (runs 51758744157 and 51758767354, build c464c06a, whose seat is the released one).
$script:ReleasedHuman = @{
    Horse = @{ settled = -0.0144; pelvis = @(0.0201, 0.7105, -0.1945); hips = @(0.0202, 0.6708, -0.1930); leftKnee = @(-0.3368, 0.4521, 0.0569); rightKnee = @(0.3773, 0.4521, 0.0391); leftFoot = @(-0.2476, 0.0508, -0.0741); rightFoot = @(0.2881, 0.0508, -0.0919) }
    Mammoth = @{ settled = 0.0; pelvis = @(0.0264, 0.6283, -0.0325); hips = @(0.0264, 0.6021, -0.0326); leftKnee = @(-0.2414, 0.5345, 0.1476); rightKnee = @(0.2942, 0.5345, 0.1359); leftFoot = @(-0.2626, 0.2721, 0.0393); rightFoot = @(0.3154, 0.2721, 0.0275) }
}
function Assert-ReleasedHuman($Row, [string]$Species, [string]$Step) {
    Assert-Astride $Row $Species $Step
    Assert-SamePlaces $script:ReleasedHuman[$Species] (Get-MirrorPlaces $Row $Species $Step) 1 "$Step, against the released seat,"
}
# How deep both hands' legs lie, judged on the same instants. Every sampled frame of a watch holds the rider's own drawn shin and boot and the
# same legs mirrored to the other side, against the same drawn skin (riderMesh.otherHand): a left-handed body is the exact mirror image, which
# the places above prove for the pair. So each frame of either rider's watch is a frame of both hands, and what the animal and the rider
# happened to do in one watch and not in the other cannot decide. Rows: step, frame, animal clip, its time, rider clip, its time, own shin,
# own boot, other shin, other boot (metres).
function Get-HandFrames($Watch, [bool]$Left, [int]$Least, [string]$What) {
    if ($null -eq $Watch -or (Get-MirrorField $Watch 'fault') -or (Get-MirrorField $Watch 'meshFault')) { throw "$What was not measured: $(Get-MirrorField $Watch 'fault') $(Get-MirrorField $Watch 'meshFault')" }
    $rows = @(Get-MirrorField $Watch 'hands'); if ($rows.Count -eq 1 -and $null -eq $rows[0]) { $rows = @() }
    if ($rows.Count -lt $Least -or $rows.Count -ne [Math]::Min(400, [int]$Watch.meshFrames)) { throw "$What has $($rows.Count) frames of both hands, $($Watch.meshFrames) measured, $Least wanted." }
    $seen = @{}
    foreach ($row in $rows) {
        if (@($row).Count -ne 10 -or $seen.ContainsKey([string]$row[1])) { throw "$What has a broken or repeated frame ($($row -join ','))." }
        $seen[[string]$row[1]] = $true
        $depths = @(6..9 | ForEach-Object { if ($null -eq $row[$_]) { throw "$What has a frame without a depth." }; [double]$row[$_] })
        if (@($depths | Where-Object { -not ($_ -ge 0 -and $_ -lt 1) }).Count) { throw "$What has an impossible depth ($($row -join ','))." }
        $own = @{ shin = $depths[0]; boot = $depths[1] }; $other = @{ shin = $depths[2]; boot = $depths[3] }
        [pscustomobject]@{ where = "$($row[0])@$($row[1]) $($row[2])/$($row[4])"; left = $(if ($Left) { $own } else { $other }); right = $(if ($Left) { $other } else { $own }) }
    }
}
function Get-MirrorField($Of, [string]$Name) { if ($null -eq $Of -or $null -eq $Of.PSObject.Properties[$Name]) { return $null }; return $Of.PSObject.Properties[$Name].Value }
# The deepest any hand of the released seat was ever measured (ten runs, 51810963076 to 51850507070), rounded up to a centimetre: no rider may lie
# deeper than that and the margin, so that two equally sunken riders do not pass as a pair.
$script:ReleasedDepth = @{
    Horse = @{ rest = @{ shin = 0.10; boot = 0.14 }; motion = @{ shin = 0.11; boot = 0.16 } }
    Mammoth = @{ rest = @{ shin = 0.01; boot = 0.08 }; motion = @{ shin = 0.13; boot = 0.22 } }
}
function Assert-HandsAlike($RightRider, $LeftRider, [string]$Species, [string]$Phase, [string]$What) {
    $margin = $(if ($Phase -ceq 'rest') { 0.01 } else { 0.02 }); $frames = @($RightRider) + @($LeftRider)
    if (@($RightRider).Count -eq 0 -or @($LeftRider).Count -eq 0) { throw "$What lacks one rider's frames." }
    foreach ($part in 'shin','boot') {
        $most = @{}; $at = @{}
        foreach ($hand in 'left','right') { $most[$hand] = 0.0; foreach ($frame in $frames) { if ($frame.$hand[$part] -ge $most[$hand]) { $most[$hand] = $frame.$hand[$part]; $at[$hand] = $frame.where } } }
        "    $What ${part}: left-handed $([Math]::Round(100 * $most.left, 1)) cm ($($at.left)), right-handed $([Math]::Round(100 * $most.right, 1)) cm ($($at.right)), same $($frames.Count) frames"
        if ($most.left -gt $most.right + $margin) { throw "$What has the left-handed $part $($most.left) m deep, the right-handed one $($most.right) m, in the same frames ($($at.left))." }
        foreach ($hand in 'left','right') { if ($most[$hand] -gt $script:ReleasedDepth[$Species][$Phase][$part] + $margin) { throw "$What has the $hand-handed $part $($most[$hand]) m deep, more than the released seat ever had ($($at[$hand]))." } }
    }
}
# Complete pairs only: each body once per hand and turn (human-right, human-left; with several turns human-right-2 and human-left-2).
function Get-HandPairs([string[]]$Keys) {
    $twins = @{}
    foreach ($key in $Keys) {
        if ($key -cnotmatch '^(human|elf|halfling)-(right|left)(-[1-9])?$') { continue }
        $twin = $Matches[1] + [string]$Matches[3]; if (-not $twins.ContainsKey($twin)) { $twins[$twin] = @{} }
        if ($twins[$twin].ContainsKey($Matches[2])) { throw "$key is there twice." }
        $twins[$twin][$Matches[2]] = $key
    }
    foreach ($twin in @($twins.Keys | Sort-Object)) {
        foreach ($hand in 'right','left') { if (-not $twins[$twin].ContainsKey($hand)) { throw "$twin has no $hand-handed twin." } }
        [pscustomobject]@{ name = $twin; right = $twins[$twin].right; left = $twins[$twin].left }
    }
}
