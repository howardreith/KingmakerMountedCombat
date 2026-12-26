# A left-handed rider against the same body right-handed (Assert-LeftHandSeat.ps1, and offline scripts/Test-LeftHandSeatReader.ps1).
# The game draws a left-handed body as an exact mirror, its bones named L_ on the right: every named bone of one hand must lie at the
# mirrored place of the same named bone of the other. Lengths are in the mount's own frame, which is a metre at the Horse's and the
# Mammoth's own size.
$script:MirrorParts = 'pelvis','hips','leftKnee','rightKnee','leftFoot','rightFoot'
# The point the seat hangs from. The Horse's idle moves its whole back by several centimetres, and the seat with it: there it is the live
# Chest bone of the same frame. On the Mammoth a rider hangs from its own root.
function Get-MirrorBase($Row, [string]$Species, [string]$Step) {
    if ($Species -cne 'Horse') { return @(foreach ($axis in 'x','y','z') { Get-MirrorNumber $Row.seat.riderRoot.$axis "$Step riderRoot $axis" }) }
    if ([string]$Row.presentation -cnotmatch 'chestMountLocal=\((-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)\)') { throw "$Step names no Chest place." }
    return @([double]$Matches[1], [double]$Matches[2], [double]$Matches[3])
}
function Get-MirrorPlaces($Row, [string]$Species, [string]$Step) {
    $base = Get-MirrorBase $Row $Species $Step; $places = @{}
    foreach ($part in $script:MirrorParts) {
        $at = $Row.seat.$part; if ($null -eq $at) { throw "$Step has no $part." }
        $places[$part] = @(((Get-MirrorNumber $at.x "$Step $part x") - $base[0]), ((Get-MirrorNumber $at.y "$Step $part y") - $base[1]), ((Get-MirrorNumber $at.z "$Step $part z") - $base[2]))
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
        if (Test-MirrorOver ([Math]::Abs($off[2])) 0.02) { throw "$What $part is $([Math]::Round($off[2], 4)) m off on z, settling included." }
        $off[2] -= $settled
        for ($axis = 0; $axis -lt 3; $axis++) { if (Test-MirrorOver ([Math]::Abs($off[$axis])) 0.01) { throw "$What $part is $([Math]::Round($off[$axis], 4)) m off on $('xyz'[$axis])." } }
    }
}
function Assert-Astride($Row, [string]$Species, [string]$Step) {
    $s = $Row.seat
    foreach ($limb in 'Knee','Foot') { if ([double]$s."left$limb".x * [double]$s."right$limb".x -ge 0) { throw "$Step has both legs on one side." } }
    # A mirrored body's L_ bones are on the right, an ordinary one's on the left: crossed legs would also be one on each side.
    $side = if (Get-MirrorHand $Row $Step) { 1 } else { -1 }
    if ($side * [double]$s.leftFoot.x -le 0) { throw "$Step has its legs crossed." }
    $beside = [double]$s.hips.x - (Get-MirrorBase $Row $Species $Step)[0]
    if (Test-MirrorOver ([Math]::Abs($beside)) 0.06) { throw "$Step hips are $([Math]::Round($beside, 4)) beside the middle." }
}
# Strict values: PowerShell would turn '', $false and $null into 0, and the text 'false' into true.
function Get-MirrorNumber($Value, [string]$What) {
    if (-not ($Value -is [int] -or $Value -is [long] -or $Value -is [double] -or $Value -is [decimal] -or $Value -is [single])) { throw "$What is no number." }
    if ([double]::IsNaN([double]$Value) -or [double]::IsInfinity([double]$Value)) { throw "$What is no number." }
    return [double]$Value
}
# The observer writes four decimals: a difference is compared at that precision, so that a value exactly on its limit is within it.
function Test-MirrorOver([double]$Value, [double]$Limit) { return [Math]::Round($Value, 4) -gt $Limit }
function Get-MirrorHand($Row, [string]$Step) { $mirror = $Row.rig.PSObject.Properties['mirror']; if ($null -ne $mirror) { $mirror = $mirror.Value }; if ($mirror -isnot [bool]) { throw "$Step does not say which hand it is." }; return $mirror }
# The body a row seats: everything that decides its shape, but the hand.
function Assert-SameBody($First, $Second, [string]$Step) {
    foreach ($field in 'race','gender','skeleton','preset','originalSize') {
        $one = Get-MirrorField $First.rig $field; $two = Get-MirrorField $Second.rig $field
        if ([string]::IsNullOrEmpty([string]$one) -or [string]::IsNullOrEmpty([string]$two)) { throw "$Step does not say whose body it is ($field)." }
        if ([string]$one -cne [string]$two) { throw "$Step compares two different bodies ($field $one and $two)." }
    }
    foreach ($field in 'thigh','shin') {
        $one = Get-MirrorNumber (Get-MirrorField $First.rig $field) "$Step $field"; $two = Get-MirrorNumber (Get-MirrorField $Second.rig $field) "$Step $field"
        if (Test-MirrorOver ([Math]::Abs($one - $two)) 0.002) { throw "$Step compares two different bodies ($field $one and $two)." }
    }
}
# A later look at the same mounting: the same body, the same hand and the same pair.
function Assert-SameRider($First, $Later, [string]$Step) {
    Assert-SameBody $First $Later $Step
    if ((Get-MirrorHand $First $Step) -ne (Get-MirrorHand $Later $Step)) { throw "$Step changed its rider's hand." }
    $one = [string](Get-MirrorField (Get-MirrorField $First 'pair') 'id'); $two = [string](Get-MirrorField (Get-MirrorField $Later 'pair') 'id')
    if ($one -cnotmatch '^[0-9a-f-]{36}$' -or $one -cne $two) { throw "$Step is not the pair that was mounted ($one and $two)." }
}
function Assert-MirrorOf($Right, $Left, [string]$Species, [string]$Step) {
    if ((Get-MirrorHand $Right $Step) -or -not (Get-MirrorHand $Left $Step)) { throw "$Step does not compare a right-handed with a left-handed body." }
    Assert-SameBody $Right $Left $Step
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
# same legs mirrored to the other side, against the same drawn skin (riderMesh.otherHand). A left-handed body is the exact mirror image, so each
# frame of either rider's watch is a frame of both hands, and what the animal happened to do in one watch and not in the other cannot decide.
# That holds only while the two riders really are each other's mirror image: the places above prove it at rest, and Assert-LegsAlike through every
# recorded pose, by the leg bones and not by any depth. A leg bent on one hand alone would otherwise bring its own bent mirror image along.
# Rows: step, frame, animal clip, its time, rider clip, its time, own shin, own boot, other shin, other boot (metres).
# Spans: the steps this watch may hold and the first and last frame of each. Seen: the frames of the whole run counted so far.
function Get-HandFrames($Watch, [bool]$Left, [int]$Least, [string]$What, [hashtable]$Spans, [hashtable]$Seen) {
    if ($null -eq $Watch -or (Get-MirrorField $Watch 'fault') -or (Get-MirrorField $Watch 'meshFault')) { throw "$What was not measured: $(Get-MirrorField $Watch 'fault') $(Get-MirrorField $Watch 'meshFault')" }
    $hands = Get-MirrorField $Watch 'hands'; if ($null -eq $hands) { throw "$What has 0 frames of both hands." }
    $rows = @(Get-MirrorField $hands 'rows'); if ($rows.Count -eq 1 -and $null -eq $rows[0]) { $rows = @() }
    $measured = Get-MirrorNumber (Get-MirrorField $Watch 'meshFrames') "$What meshFrames"
    if ((Get-MirrorNumber (Get-MirrorField $hands 'broken') "$What broken") -ne 0) { throw "$What has $($hands.broken) frames whose two hands were not measured on the same vertices." }
    if ($rows.Count -lt $Least -or $rows.Count -ne $measured -or (Get-MirrorNumber (Get-MirrorField $hands 'dropped') "$What dropped") -ne 0) { throw "$What has $($rows.Count) frames of both hands, $measured measured, $Least wanted." }
    foreach ($row in $rows) {
        if (@($row).Count -ne 10) { throw "$What has a broken frame ($($row -join ','))." }
        if (-not ($row[1] -is [int] -or $row[1] -is [long])) { throw "$What has a frame without its number ($($row -join ','))." }
        $frame = [long]$row[1]
        if ($Seen.ContainsKey($frame)) { throw "$What has a repeated frame ($($row -join ','))." }
        $Seen[$frame] = $What
        if ($row[0] -isnot [string] -or -not $Spans.ContainsKey($row[0]) -or $frame -lt $Spans[$row[0]][0] -or $frame -gt $Spans[$row[0]][1]) { throw "$What has a frame outside its own steps ($($row -join ','))." }
        $depths = @(6..9 | ForEach-Object { Get-MirrorNumber $row[$_] "$What, a depth of frame $frame," })
        if (@($depths | Where-Object { -not ($_ -ge 0 -and $_ -lt 1) }).Count) { throw "$What has an impossible depth ($($row -join ','))." }
        Get-HandFrame $Left $depths "$($row[0])@$frame $($row[2])/$($row[4])" $frame
    }
}
function Get-HandFrame([bool]$Left, [double[]]$Depths, [string]$Where, [long]$Frame) {
    $own = @{ shin = $Depths[0]; boot = $Depths[1] }; $other = @{ shin = $Depths[2]; boot = $Depths[3] }
    return [pscustomobject]@{ where = $Where; frame = $Frame; left = $(if ($Left) { $own } else { $other }); right = $(if ($Left) { $other } else { $own }) }
}
# The one frame an observation itself measured. The watch before it may hold the same one: the count below takes it once.
function Get-HandLook($Row, [string]$What, [long]$Frame) {
    $mesh = Get-MirrorField $Row.seat 'riderMesh'; $other = Get-MirrorField $mesh 'otherHand'
    if ($null -eq $other -or (Get-MirrorField $mesh 'fault')) { throw "$What measured no second hand: $(Get-MirrorField $mesh 'fault')" }
    if ((Get-MirrorField $other 'whole') -isnot [bool] -or -not $other.whole) { throw "$What measured its two hands on different vertices." }
    $depths = @((Get-MirrorNumber $mesh.shin.deepest "$What shin"), (Get-MirrorNumber $mesh.boot.deepest "$What boot"), (Get-MirrorNumber $other.shin "$What other shin"), (Get-MirrorNumber $other.boot "$What other boot"))
    if (@($depths | Where-Object { -not ($_ -ge 0 -and $_ -lt 1) }).Count) { throw "$What has an impossible depth ($($depths -join ','))." }
    return Get-HandFrame (Get-MirrorHand $Row $What) $depths $What $Frame
}
# The leg bones of both riders, apart from every depth, on every second frame and in every observation: the middle of the hips from the place the seat
# hangs from, then left and right knee, foot and toe from the middle of the hips (x, y, z). Each pose of either rider must be the mirror image of a
# pose its twin had in the same animation of the rider. The least and the greatest of a whole watch would hide a leg that is wrong at one
# moment and within the range of another, and would call two sound watches unlike when only one of them met the deepest moment.
# Knees and feet 1 cm; the toes, which the rider's own animation turns, 2 cm; the hips 2 cm up and along the animal, where the seat settles once
# per mounting (see above), and 1 cm sideways.
$script:MirrorLegs = @(foreach ($joint in 'hips','left knee','right knee','left foot','right foot','left toe','right toe') { foreach ($axis in 'x','y','z') { "$joint $axis" } })
$script:MirrorLegLimit = @(foreach ($name in $script:MirrorLegs) { if ($name -cin 'hips y','hips z' -or $name -clike '*toe*') { 0.02 } else { 0.01 } })
function New-LegPose($Legs, [bool]$Left, [string]$Clip, [string]$Step, [long]$Frame, [string]$What) {
    $values = @($Legs); if ($values.Count -ne 21) { throw "$What does not say where its rider's legs were ($Step@$Frame)." }
    $places = New-Object 'double[]' 21
    for ($n = 0; $n -lt 21; $n++) { $places[$n] = Get-MirrorNumber $values[$n] "$What, a leg of $Step@$Frame,"; if ($Left -and $n % 3 -eq 0) { $places[$n] = -$places[$n] } }
    return [pscustomobject]@{ places = $places; clip = $Clip; step = $Step; frame = $Frame }
}
# Every recorded pose of a watch. Measured: the frames whose depths were taken; each must have its pose.
function Get-LegPoses($Watch, [bool]$Left, [string]$What, [hashtable]$Spans, $Measured) {
    $hands = Get-MirrorField $Watch 'hands'; $rows = @(Get-MirrorField $hands 'poses'); $seen = @{}
    if ((Get-MirrorNumber (Get-MirrorField $hands 'posesLost') "$What posesLost") -ne 0) { throw "$What has $($hands.posesLost) frames without its rider's legs." }
    foreach ($row in $rows) {
        if (@($row).Count -ne 5 -or $row[0] -isnot [string] -or -not ($row[1] -is [int] -or $row[1] -is [long]) -or $row[2] -isnot [string]) { throw "$What has a broken pose." }
        $frame = [long]$row[1]
        if ($seen.ContainsKey($frame)) { throw "$What has a pose twice ($frame)." }; $seen[$frame] = $true
        if (-not $Spans.ContainsKey($row[0]) -or $frame -lt $Spans[$row[0]][0] -or $frame -gt $Spans[$row[0]][1]) { throw "$What has a pose outside its own steps ($($row[0])@$frame)." }
        New-LegPose $row[4] $Left $row[2] $row[0] $frame $What
    }
    foreach ($frame in $Measured) { if (-not $seen.ContainsKey([long]$frame)) { throw "$What does not say where its rider's legs were in frame $frame." } }
}
# How far apart two poses are at the worst place, as a share of that place's own limit.
function Get-PoseOff([double[]]$One, [double[]]$Two, [double]$Enough) {
    $worst = 0.0; $where = 0
    for ($n = 0; $n -lt 21; $n++) { $off = [Math]::Round([Math]::Abs($One[$n] - $Two[$n]), 4) / $script:MirrorLegLimit[$n]; if ($off -gt $worst) { $worst = $off; $where = $n; if ($worst -gt $Enough) { break } } }
    return @($worst, $where)
}
function Assert-PosesIn($Poses, $Twin, [string]$What) {
    $by = @{}; foreach ($pose in $Twin) { if (-not $by.ContainsKey($pose.clip)) { $by[$pose.clip] = New-Object Collections.ArrayList }; [void]$by[$pose.clip].Add($pose) }
    $all = @($Twin); $last = 0; $lone = @{}
    foreach ($pose in $Poses) {
        # A clip the twin never played is compared with all its poses: a flinch only one of them made may not carry a leg elsewhere either.
        if ($pose.clip -and $by.ContainsKey($pose.clip)) { $among = $by[$pose.clip] } else { $among = $all; if ($pose.clip) { $lone[$pose.clip] = $true } }
        $found = $false; $count = $among.Count
        for ($k = 0; $k -lt $count; $k++) { $at = ($last + $k) % $count; if ((Get-PoseOff $pose.places $among[$at].places 1.0)[0] -le 1.0) { $found = $true; $last = $at; break } }
        if (-not $found) {
            $best = @(1e9, 0); $mate = $null; foreach ($other in $among) { $off = Get-PoseOff $pose.places $other.places $best[0]; if ($off[0] -lt $best[0]) { $best = $off; $mate = $other } }
            $n = $best[1]; throw "$What at $($pose.step)@$($pose.frame) ($($pose.clip)) has the $($script:MirrorLegs[$n]) at $($pose.places[$n]), mirrored; the nearest of the twin's $count poses has $($mate.places[$n]) ($($mate.step)@$($mate.frame))."
        }
    }
    if ($lone.Count) { "    $What alone played $(@($lone.Keys | Sort-Object) -join ', ')" }
}
function Assert-LegsAlike($RightPoses, $LeftPoses, [string]$What) {
    if (@($RightPoses).Count -eq 0 -or @($LeftPoses).Count -eq 0) { throw "$What lacks one rider's poses." }
    Assert-PosesIn @($LeftPoses) @($RightPoses) "$What, left-handed,"; Assert-PosesIn @($RightPoses) @($LeftPoses) "$What, right-handed,"
    "    $What legs: $(@($LeftPoses).Count) left-handed and $(@($RightPoses).Count) right-handed poses, each the mirror image of one of the other's"
}
# A swing is seen: poses of its own step, up to the very moment the attack was rolled.
function Assert-SwingSeen($Poses, [string]$Step, [long]$At, [string]$What) {
    $own = @($Poses | Where-Object { $_.step -ceq $Step })
    if ($own.Count -lt 6 -or @($own | Where-Object { $_.frame -le $At -and $_.frame -ge $At - 4 }).Count -eq 0) { throw "$What was not watched: $($own.Count) poses in $Step, none just before frame $At." }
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
        "    $What ${part}: left-handed $([Math]::Round(100 * $most.left, 1)) cm ($($at.left)), right-handed $([Math]::Round(100 * $most.right, 1)) cm ($($at.right)), same $(@($frames | ForEach-Object { $_.frame } | Select-Object -Unique).Count) frames"
        if (Test-MirrorOver ($most.left - $most.right) $margin) { throw "$What has the left-handed $part $($most.left) m deep, the right-handed one $($most.right) m, in the same frames ($($at.left))." }
        foreach ($hand in 'left','right') { if (Test-MirrorOver ($most[$hand] - $script:ReleasedDepth[$Species][$Phase][$part]) $margin) { throw "$What has the $hand-handed $part $($most[$hand]) m deep, more than the released seat ever had ($($at[$hand]))." } }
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
