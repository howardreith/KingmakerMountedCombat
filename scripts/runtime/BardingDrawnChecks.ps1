# What must hold of armor drawn on an animal (BardingAppearanceService.cs), for every plan that looks at it. Needs BardingChecks.ps1.
# One armor, whole and in its look, on the animal's own bones, in its view's own list; nothing of it for a coat.
function One($D, [string]$Look, [string]$What, [bool]$Fallen = $false) {
    Same 1 $D.count "$What, armors"; Same $Look $D.due "$What, the look it is due"; Same $Look (Get-KmcPlanField $D 'style') "$What, the look it has"
    foreach ($f in 'adopted','seen','layer','bones','marked') { Same $true $D.$f "$What, $f" }; Same "KMC_Barding_$($Look.Split('/')[1])" $D.picture "$What, its surface"
    Coat $D $What; $a = @($D.armorBox); $c = @($D.coatBox); if ($a.Count -ne 6 -or $c.Count -ne 6) { throw "$What has no size." }
    # Nowhere more than a hand outside the animal, and at least half as wide as the animal; a fallen one stretches its legs far beyond any armor. How it lies on the coat is asked by Lies.
    foreach ($i in 0..2) { if ($a[$i] -lt $c[$i] - 0.12 -or $a[$i + 3] -gt $c[$i + 3] + 0.12) { throw "$What stands out of the animal ($($a -join ', ') against $($c -join ', '))." } }
    if (-not $Fallen -and ($a[3] - $a[0] -lt 0.5 * ($c[3] - $c[0]) -or $a[5] - $a[2] -lt 0.25 * ($c[5] - $c[2]))) { throw "$What is too small for the animal ($($a -join ', ') against $($c -join ', '))." }
}
# Also: the view's lists hold no part of anybody else, in the saddle or no longer there (MountViewParts).
function Coat($D, [string]$What) { if ($null -eq $D.coat) { throw "$What has no coat." }; Same $false $D.coat.armor "$What, armor taken for a coat"; Same $true ($D.coat.points -gt 500) "$What, a whole coat"; Same '0/0' "$($D.strays)/$($D.theirs)" "$What, another's parts in its lists" }
function None($D, [string]$What) { Same 0 $D.count "$What, armors"; Same '' (Get-KmcPlanField $D 'style') "$What, a look"; Coat $D $What }
# Which animal this is, by the plan's own list of units, of which kind, and what it wears.
function Whom($D, $Unit, [string]$Kind, [string]$Suit, [string]$What) { Same $Unit.id $D.unit "$What, the animal"; Same $Kind $D.kind "$What, the kind of animal"; Same $Suit $D.wears "$What, the suit" }
# Where the armor does not lie on the coat: by twelve parts of it, in metres. A well fitted one lies one to four centimetres off the standing coat in the middle, hems a little more.
function Off-The-Coat($Parts, [double]$Middle = 0.07, [double]$Far = 0.20, [double]$Under = 0.30) {
    return @(@($Parts) | Where-Object { $_.points -ge 8 } | ForEach-Object { if ($_.middle -gt $Middle) { "$($_.part) lies $($_.middle) m off the coat" } elseif ($_.far -gt $Far) { "$($_.part) stands $($_.far) m off the coat" } elseif ($_.under -gt $Under) { "$($_.part) is under the coat with $($_.under) of it" } })
}
function Lies($R, [string]$What) {
    $l = Get-KmcPlanField $R 'lies'; if ($null -eq $l -or @($l.worn | Where-Object { $_.points -ge 8 }).Count -lt 8) { throw "$What does not say how the armor lies on the coat." }
    foreach ($place in 'rear','middle','front') { if (-not @($l.worn | Where-Object { $_.points -ge 8 -and $_.part -clike "$place-*" }).Count) { throw "$What`: nothing of it at the $place." } }
    $wrong = @(Off-The-Coat $l.worn); if ($wrong.Count) { throw "$What`: $($wrong -join '; ')." }
    # The same armor lifted by forty centimetres, and pressed to half its width, must be refused, or the question finds nothing.
    foreach ($bad in 'lifted','pressed') { if (@(Off-The-Coat $l.$bad).Count -lt 2) { throw "$What`: the question does not find an armor that was $bad." } }
    # Each panel for itself, or a single one that hangs in the air or in the animal is lost among its neighbours. And one side panel alone, moved in or out, must be refused.
    if (@($l.panels).Count -lt 4 -or @($l.panels | Where-Object { $_.points -lt 8 }).Count) { throw "$What does not say how each panel lies." }
    $wrong = @($l.panels | ForEach-Object { Off-Panel $_ }); if ($wrong.Count) { throw "$What`: $($wrong -join '; ')." }
    foreach ($bad in 'sunk','loose') { if (-not @(Off-Panel $l.$bad).Count) { throw "$What`: the question does not find one panel that was $bad." } }
    # And each piece as it was made, by what one sees of its outer side. A flat one can be all under the coat and still be near it everywhere.
    if (@($l.covered).Count -lt 8) { throw "$What does not say what the coat covers." }; for ($i = 0; $i -lt @($l.covered).Count; $i++) { if (@($l.covered)[$i] -gt $KmcBardingCovered) { throw "$What`: the coat covers $(@($l.covered)[$i]) of piece $i." } }
    if ($l.concealed -le $KmcBardingCovered) { throw "$What`: the question does not find a piece that was moved under the coat." }
}
# On a fallen animal, by the limits of motion: the coat is bent as no standing one is, and the armor lies on it all the same. The same armor lifted by forty centimetres must be refused here too.
function Lies-Fallen($R, [string]$What) {
    $l = Get-KmcPlanField $R 'lies'; if ($null -eq $l -or @($l.worn | Where-Object { $_.points -ge 8 }).Count -lt 8 -or @($l.panels).Count -lt 4) { throw "$What does not say how the armor lies on the coat." }
    $wrong = @(Off-The-Coat $l.worn 0.14 0.28 0.55) + @($l.panels | ForEach-Object { Off-Panel $_ 0.16 0.28 0.60 }); if ($wrong.Count) { throw "$What`: $($wrong -join '; ')." }
    if (@(Off-The-Coat $l.lifted 0.14 0.28 0.55).Count -lt 2) { throw "$What`: the question does not find an armor that was lifted." }
}
# Offline, on all eleven animals: standing and in the idle poses at most 0.60 of a piece is covered (in finer frames up to 0.72 for a moment, where the Riding Dog lifts a hind leg before its plate), where a raised paw or a lowered throat comes before it; one flank piece moved in by ten centimetres 0.68 or more, all in the
# animal's own measure, so that a grown one is asked the same.
$KmcBardingCovered = 0.62
# Offline, on the stored bodies of all eleven animals and in every stored animation, a panel's middle lies up to 7 cm off the standing coat and 10 cm off the moving one, its hem 13 and 19, and
# up to 0.4 of a standing chest piece is under it, where the throat hangs over the piece. One side panel moved 15 cm in has 0.55 or more of it under the coat, and 30 cm out it lies 18 or more off.
function Off-Panel($P, [double]$Middle = 0.10, [double]$Far = 0.20, [double]$Under = 0.50) {
    # The planted one is a side of the armor and has no number.
    $which = Get-KmcPlanField $P 'panel'; if ($P.middle -gt $Middle) { "panel $which lies $($P.middle) m off the coat" } elseif ($P.far -gt $Far) { "panel $which stands $($P.far) m off the coat" } elseif ($P.under -gt $Under) { "panel $which is under the coat with $($P.under) of it" }
}
# The armor against the rider's drawn body, by the test host's own question, which must find a panel that nobody cut open for the legs, at both legs.
function At-Leg($Row, [string]$Side) { $n = 0; foreach ($p in @($Row.where.PSObject.Properties)) { if ($p.Name -clike "$Side*") { $n += [int]$p.Value } }; return $n }
function Apart($R, [string]$What) {
    $r = Get-KmcPlanField $R 'rider'; if ($null -eq $r -or $r.bodies -lt 1 -or $r.unread) { throw "$What does not say how the armor stands to its rider." }
    $where = @(@($r.worn.where.PSObject.Properties) | ForEach-Object { "$($_.Name) $($_.Value)" }) -join ', '
    if ($r.worn.deep -gt [Math]::Max(12, 0.004 * $r.points) -or $r.worn.deepest -gt 0.05) { throw "${What}: $($r.worn.deep) points of the armor are inside the rider ($where), the deepest $($r.worn.deepest) m." }
    if ((At-Leg $r.uncut 'L') -lt 10 -or (At-Leg $r.uncut 'R') -lt 10 -or $r.uncut.deepest -le 0.02) { throw "${What}: the question does not find a panel that goes through both legs ($(At-Leg $r.uncut 'L') and $(At-Leg $r.uncut 'R') points)." }
    "    ${What}: $($r.worn.inside) of $($r.points) points inside the rider, $($r.worn.deep) of them deep$(if ($where) { " ($where)" }); an uncut panel $(At-Leg $r.uncut 'L') at the left leg and $(At-Leg $r.uncut 'R') at the right"
}
# What was seen three times a second while the pair moved and struck, by what it did. In motion hems swing and knees press: the limits are wider, and a panel through a leg or off the body still fails.
# Id is the step that ended the watch: which one began it, and what was struck between them, the plan and the trace say, not the watch.
function Moves([string]$Id, [string[]]$Kinds, [string]$What) {
    $R = (Get-KmcPlanRow $Run $Id).result
    $m = Get-KmcPlanField $R 'motion'; if ($null -eq $m) { throw "$What does not say what happened in motion." }
    foreach ($k in $Kinds) { if ($null -eq (Get-KmcPlanField $m $k)) { throw "$What`: nobody looked while the pair was at '$k'." } }
    foreach ($p in @($m.PSObject.Properties)) {
        $k = $p.Name; $v = $p.Value; if ($v.unread -or $v.asked -lt 200 -or $v.looks -lt 1) { throw "$What, $k`: a look that saw nothing." }
        if ($v.deep -gt 0.02 * $v.asked -or $v.deepest -gt 0.08) { throw "$What, $k`: the armor goes into the rider ($($v.deep) of $($v.asked) points, $($v.deepest) m)." }
        if ($v.middle -gt 0.14 -or $v.under -gt 0.55 -or $v.panel -gt 0.16 -or $v.far -gt 0.28) { throw "$What, $k`: the armor leaves the coat ($($v.middle) m off, $($v.under) under; one panel $($v.panel) m off, a hem $($v.far) m)." }
        # What was so at every look while they did just this. Of one or two looks that says nothing: the limits above hold for those.
        $l = Get-KmcPlanField $v 'lasts'; if ($null -eq $l -or $l.panels -lt 4 -or $l.pieces -lt 8) { throw "$What, $k`: it does not say what lasted." }
        if ($v.looks -ge 3) { Lasting $l "$What, at every '$k'" 0.65 }
        "    ${What}, ${k}: $($v.looks) looks, at worst $($v.deep) of $($v.asked) points in the rider by $($v.deepest) m, $($v.middle) m off the coat, one panel $($v.panel) m, a hem $($v.far) m"
    }
    # What was so at every look: no panel that stays in the animal or off it, no leg that stays in the armor; and never a look at which the armor was not there.
    $a = Get-KmcPlanField $R 'always'; if ($null -eq $a -or $a.looks -lt 2 -or $a.panels -lt 4) { throw "$What does not say what lasted." }; Same 0 $a.missed "$What, looks at which there was no armor"
    Lasting $a $What 0.55
    # Every swing of the two since the watch began, by the trace's own list: one order can hold several. All of the steps in between; of the first and the last step those that the watch counts to itself.
    $ids = @($Run.plan.steps | ForEach-Object { [string]$_.id }); $end = [Array]::IndexOf($ids, $Id); $begin = $end - 1; while ($begin -ge 0 -and (Get-KmcPlanField $Run.plan.steps[$begin] 'by') -cne 'watch') { $begin-- }; if ($begin -lt 0) { throw "$What`: no watch began." }
    $between = @($ids | Select-Object -Skip ($begin + 1) -First ($end - $begin - 1))
    $swings = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.by -cin 'rider','riderMount' -and ($_.step -cin $between -or ($_.step -cin $ids[$begin], $ids[$end] -and $_.n -gt $a.from -and $_.n -le $a.to)) } | ForEach-Object { [int]$_.n }); Same ($swings -join ' ') (@($a.blows) -join ' ') "$What, the blows that were looked at"
}
# What never got better: a panel that stays in the animal or off it, a piece the coat hides, a leg that stays in the armor.
function Lasting($A, [string]$What, [double]$Covered) {
    if ($A.buried -gt 0.50 -or $A.away -gt 0.10) { throw "$What`: one panel is $($A.buried) under the coat or $($A.away) m off it all the while." }
    if ($A.covered -gt $Covered) { throw "$What`: the coat covers $($A.covered) of one piece all the while." }
    if ($A.leg -gt 6 -or $A.legDeep -gt 0.05) { throw "$What`: a leg is in the armor all the while ($($A.leg) points, $($A.legDeep) m)." }
}
# The seat with armor and without: the same body is measured, and the rider's feet hang where they hung under the hips. Where the rider sits on the animal is asked by Same-Seat: from the ground up
# a standing Horse sways by sixteen centimetres with its rider, armor or not.
# How far the feet of one look are from those of another, each from its own pelvis: the farther foot, on its worst axis.
function Feet-Apart($A, $B) {
    $far = 0.0; $foot = 'L_foot'; foreach ($b1 in 'L_foot','R_foot') { foreach ($i in 0..2) { $d = [Math]::Abs(([double]@($A.bones.$b1)[$i] - [double]@($A.bones.Pelvis)[$i]) - ([double]@($B.bones.$b1)[$i] - [double]@($B.bones.Pelvis)[$i])); if ($d -gt $far) { $far = $d; $foot = $b1 } } }
    return [pscustomobject]@{ far = $far; foot = $foot }
}
# The rider's own frame: up along the spine, aside from foot to foot. In it the head and the feet are where the rider holds them, however the animal turns or leans the rider as a whole.
function Rider-Frame($Bones) {
    $at = @{}; foreach ($n in 'Head','L_foot','R_foot') { $at[$n] = @(foreach ($i in 0..2) { [double]@($Bones.$n)[$i] - [double]@($Bones.Pelvis)[$i] }) }
    $dot = { param($a, $b) $a[0]*$b[0] + $a[1]*$b[1] + $a[2]*$b[2] }; $one = { param($a) $l = [Math]::Sqrt((& $dot $a $a)); if ($l -lt 0.05) { throw 'A rider without height or width.' }; @(foreach ($v in $a) { $v / $l }) }
    $up = @(& $one $at.Head); $r = @(foreach ($i in 0..2) { $at.R_foot[$i] - $at.L_foot[$i] }); $h = & $dot $r $up; $aside = @(& $one @(foreach ($i in 0..2) { $r[$i] - $h * $up[$i] }))
    $ahead = @(($aside[1]*$up[2] - $aside[2]*$up[1]), ($aside[2]*$up[0] - $aside[0]*$up[2]), ($aside[0]*$up[1] - $aside[1]*$up[0])); $axes = @($aside, $up, $ahead)
    return @{ axes = $axes; at = @{ Head = @(foreach ($x in $axes) { & $dot $at.Head $x }); L_foot = @(foreach ($x in $axes) { & $dot $at.L_foot $x }); R_foot = @(foreach ($x in $axes) { & $dot $at.R_foot $x }) } }
}
# How far the same rider holds head or feet elsewhere in two looks, and by how many degrees they are turned as a whole between them.
function Posture($A, $B) {
    $x = Rider-Frame $A.bones; $y = Rider-Frame $B.bones; $off = 0.0; foreach ($n in 'Head','L_foot','R_foot') { foreach ($i in 0..2) { $off = [Math]::Max($off, [Math]::Abs($x.at[$n][$i] - $y.at[$n][$i])) } }
    $t = 0.0; foreach ($k in 0..2) { foreach ($i in 0..2) { $t += $x.axes[$k][$i] * $y.axes[$k][$i] } }
    return [pscustomobject]@{ off = $off; turn = [Math]::Acos([Math]::Max(-1.0, [Math]::Min(1.0, ($t - 1) / 2))) * 180 / [Math]::PI }
}
function Sits($With, $Without, [string]$What, $Also = @()) {
    foreach ($s in $With, $Without) { if ($null -eq $s) { throw "${What}: nobody rides." }; Same 0 $s.lost "$What, bodies nobody could read"; if ($s.skins -lt 1 -or $s.triangles -lt 500 -or $s.points -lt 100) { throw "${What}: no body was measured." } }
    foreach ($f in 'skins','triangles','points') { Same $Without.$f $With.$f "$What, the body the seat is measured on, $f" }
    $near = Feet-Apart $With $Without; $also = @($Also); if (@($also | Where-Object { $null -eq $_ }).Count) { throw "${What}: a look with the armor has no rider." }
    foreach ($s in @($With) + $also) { $d = Feet-Apart $s $Without; if ($d.far -gt 0.15) { throw "${What}: in a look with the armor the rider's $($d.foot) is $($d.far.ToString('F3')) away from where it is without armor; no animal moves a leg so far." } }
    if ($near.far -le 0.05) { return }; $bad = "${What}: the rider's $($near.foot) is $($near.far.ToString('F3')) away from where it is without armor"
    if ($also.Count -eq 0) { throw "$bad." }
    # On an animal that rocks where it stands (the Boar) pelvis, head and feet of the rider turn together, one foot ahead and one back, and then a foot is elsewhere without any armor. So the turn is taken out: in every look with the
    # armor the rider holds head and feet as without it, in their own frame and within the same limit; and at the one look they are turned against the look without it no more than from one look to another in the same armor.
    $all = @($With) + $also; $own = 0.0; foreach ($s in $all) { foreach ($t in $all) { $own = [Math]::Max($own, (Posture $s $t).turn) } }
    $found = @($all | ForEach-Object { Posture $_ $Without }); $off = ($found | Measure-Object off -Maximum).Maximum; $turn = $found[0].turn
    if ($off -gt 0.05) { throw "$bad, and their posture is $($off.ToString('F3')) from the one without it." }
    if ($turn -gt $own) { throw "$bad, and they are turned by $($turn.ToString('F1')) degrees, in the same armor by $($own.ToString('F1'))." }
    "    ${What}: the animal turns its rider by up to $($own.ToString('F1')) degrees in the same armor; their posture stays within $($off.ToString('F3')) of the one without it"
}
# Where the rider sits, on the animal's own bone and in one frame: the pelvis from the chest a saddle hangs on, or the hips from the seat's place on a bare back. The animal breathes between the two looks,
# so up to 13 mm lie between them, once 25 on the Dog; the limit is the seat's own old 0.05, in the animal's own measure.
function Seat-Place($R, [string]$What) {
    $s = @($R.seat); if ($s.Count -ne 1 -or $s[0].mounted -ne $true -or $s[0].poseHealthy -ne $true) { throw "$What holds no sound seat." }
    $top = Get-KmcPlanField $s[0].seat 'declaredSeatTop'; if ($null -ne $top) { return @(foreach ($i in 'x','y','z') { [double]$s[0].seat.hips.$i - [double]$top.$i }) }
    # The Mammoth's rider has a place of their own that hangs on no bone, neither a saddle's nor a back's: there it is the pelvis in the animal's own frame.
    if ([string]$s[0].presentation -cmatch 'seatGeometry=\{unavailable\};seatCalibration=none\(no animated saddle\);') { return @(foreach ($i in 'x','y','z') { [double]$s[0].seat.pelvis.$i }) }
    if ([string]$s[0].presentation -cnotmatch 'pelvisMountLocal=\(([-0-9., ]+)\);chestMountLocal=\(([-0-9., ]+)\)') { throw "$What does not say where on the animal the rider sits." }
    $a = @($Matches[1].Split(',')); $b = @($Matches[2].Split(',')); if ($a.Count -ne 3 -or $b.Count -ne 3) { throw "$What does not say where on the animal the rider sits." }
    foreach ($i in 0..2) { [double]::Parse($a[$i], [Globalization.CultureInfo]::InvariantCulture) - [double]::Parse($b[$i], [Globalization.CultureInfo]::InvariantCulture) }
}
function Same-Seat($With, $Without, [string]$What) {
    $a = @(Seat-Place $With "$What, with armor"); $b = @(Seat-Place $Without "$What, without"); $far = (0..2 | ForEach-Object { [Math]::Abs($a[$_] - $b[$_]) } | Measure-Object -Maximum).Maximum
    if ($far -gt 0.05) { throw "${What}: the rider sits $($far.ToString('F3')) away from where they sit without armor." }; "    ${What}: the rider sits within $($far.ToString('F4')) m of the place without armor"
}
# The first drawn frames of a ride, as the camera drew them: in none of them is an armor seen whose back is closed on the rider. An armor that is still being made may be missing for a moment, but not for long and not at the end.
# The frames are the very first ones, without a gap: the last frame before the ride is the one before them. With -Riding the watch began in the saddle, there is none, and the frames go over the whole of a change of size (-Across, what that step said), none left out:
# the armor was there all the time, so in none of them may it be gone.
function Room-At-Once($R, [double]$Room, [string]$What, [int]$Others = 0, $Across = $null, [switch]$Riding) {
    $f = Get-KmcPlanField $R 'first'; if ($null -eq $f -or (Get-KmcPlanField $f 'fault')) { throw "$What does not say what the first frames of the ride showed. $(if ($f) { $f.fault })" }; $rows = @($f.frames)
    if ([Math]::Abs([double]$f.due - $Room) -gt 0.006) { throw "${What}: the room a rider is due is $($f.due), not $Room." }; if ($rows.Count -lt 60) { throw "${What}: only $($rows.Count) frames of the ride were seen." }
    $was = Get-KmcPlanField $f 'before'; if ($null -eq $was) { throw "$What does not say which frame came before the ride." }; if (-not $Riding -and ($was -lt 0 -or @($rows[0])[0] - $was -notin 1, 2)) { throw "${What}: the frames begin at $(@($rows[0])[0]), and the last one before the ride was $was." }
    if ($Riding -and $was -ne -1) { throw "${What}: the watch did not begin in the saddle." }
    # Each says its number, its time and two widths; the time in thousandths, as whole numbers.
    $ms = @(foreach ($row in $rows) { $n = @(@($row)[0..3] | Where-Object { $null -ne $_ -and ($_ -is [int] -or $_ -is [long] -or $_ -is [double] -or $_ -is [decimal]) -and -not [double]::IsNaN([double]$_) -and -not [double]::IsInfinity([double]$_) }); if ($n.Count -ne 4) { throw "${What}: a frame of the ride lacks its number, its time or what was seen in it." }; [long][Math]::Round([double]$n[1] * 1000) })
    for ($i = 0; $i -lt $rows.Count; $i++) { $row = @($rows[$i]); if ($i -and $row[0] -le @($rows[$i - 1])[0]) { throw "${What}: the frames are out of order." }; if ($ms[$i] -lt 0 -or ($i -and $ms[$i] -lt $ms[$i - 1])) { throw "${What}: the time of the frame $i is $($row[1])." }; if ($i -and $row[0] - @($rows[$i - 1])[0] -gt 2) { throw "${What}: nobody saw the frames between $(@($rows[$i - 1])[0]) and $($row[0])." }
        if ([double]$row[2] -ne -1 -and [Math]::Abs([double]$row[2] - $Room) -gt 0.006) { throw "${What}: in the frame $i of the ride an armor is seen whose back is only $($row[2]) wide." }; if ($row[3] -ne $Others) { throw "${What}: in the frame $i of the ride $($row[3]) other armors are seen, not $Others." } }
    if ($Riding -and $true) { $own = @{}; foreach ($row in $rows) { $own[[int]@($row)[0]] = $true }; foreach ($row in @($Across.frames)) { if (-not $own[[int]@($row)[0]]) { throw "${What}: nobody saw the armor in the frame $(@($row)[0]) of the change in the frame $($Across.changedAt)." } }; $missed = Get-KmcPlanField (Get-KmcPlanField $R 'always') 'missed'; if (-not (Test-KmcPlanInteger $missed) -or $missed -ne 0) { throw "${What}: $missed looks found no sound armor." } }
    if ([double]@($rows[$rows.Count - 1])[2] -eq -1) { throw "${What}: the armor did not come back." }
    # Once, and for a moment: one that is made afresh takes the time of its making, and goes for no other reason.
    $gone = @($rows | Where-Object { [double]@($_)[2] -eq -1 }); $times = 0; $since = $null; $long = [long]0; for ($i = 0; $i -lt $rows.Count; $i++) { if ([double]@($rows[$i])[2] -eq -1) { if ($null -eq $since) { $since = $ms[$i]; $times++ } } elseif ($null -ne $since) { $long = [Math]::Max($long, $ms[$i] - $since); $since = $null } }
    if ($Riding -and $times) { throw "${What}: armor that was there was gone for $(($long / 1000).ToString('F2')) s." }
    if ($times -gt 1 -or $long -gt 3000) { throw "${What}: the armor was gone $times times, once for $(($long / 1000).ToString('F2')) s." } "    ${What}: $($rows.Count) frames, $($gone.Count) of them without armor$(if ($gone.Count) { ", for $(($long / 1000).ToString('F2')) s" })"
}
# Its four pictures, each from its own side. The pictures of a ride before it are told with the next look and stand beside them.
function Four([string]$Id) {
    $s = @((Bard $Id).shots); foreach ($view in 'side','front','rear','play') { $own = @($s | Where-Object { [string]$_.name -ceq "bareback-barding-$Id-$view" }); if ($own.Count -ne 1 -or (Get-KmcPlanField $own[0] 'error') -or [string]$own[0].sha256 -cnotmatch '^[0-9a-f]{64}$') { throw "$Id has no picture from the $view." } }
    if (@($s | Where-Object { [string]$_.name -clike "bareback-barding-$Id-*" } | ForEach-Object { [string]$_.sha256 } | Sort-Object -Unique).Count -ne 4) { throw "$Id has one picture twice." }
}
# Everything of the drawing that is in the game: parts, by their mark and by their mesh; and no more shapes, materials and surfaces than the suits, animals and saddles that the run has shown.
function Kept-Small([string]$Id, $Service, [int]$Parts, [int]$Shapes, [int]$Surfaces, [int]$Refused = 0) {
    foreach ($f in 'parts','renderers') { Same $Parts $Service.$f "$Id, $f in the whole game" }; Same $Refused $Service.refusals "$Id, armors refused"
    foreach ($f in 'fits','builds','meshes') { Same $Shapes $Service.$f "$Id, $f" }; foreach ($f in 'pictures','textures') { Same $Surfaces $Service.$f "$Id, $f" }
    if ($Service.materials -gt $Shapes + $Parts) { throw "$Id`: $($Service.materials) materials for $Shapes armors, $Parts of them worn." }
}
