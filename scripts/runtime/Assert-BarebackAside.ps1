param($Run)
# The Riding Dog's rider in place and moved 8 cm to either side. Run 52157344563 failed the check from the middle of a strip of the coat while the dog scratched itself, a
# hind paw in that strip; the measure from the back bone said 0.7 cm. That is worth something only if a rider who really sits aside is found out by it.
function Get-AsideRow([string]$Step) { $rows = @((Get-KmcPlanRow $Run $Step).result.seat); if ($rows.Count -ne 1 -or $rows[0].mounted -ne $true -or $null -eq $rows[0].seat.hipsBesideSeat) { throw "$Step holds no seat." }; return $rows[0] }
Case 'the rider sits over the back bone in every look' {
    foreach ($look in 1..4) {
        $row = Get-AsideRow "middle-$look"
        if ($row.PSObject.Properties['movedAside'] -or [string]$row.companion.pairProfile -cnotmatch '^small-halfling-male-ridingdog-v1$') { throw "middle-$look is not the ordinary seat." }
        if (-not ([Math]::Abs([double]$row.seat.hipsBesideSeat) -le 0.03)) { throw "middle-$($look): the hips are $($row.seat.hipsBesideSeat) beside the back bone." }
    }
}
Case 'a rider 8 cm off is found out every time' {
    foreach ($look in 1..4) { foreach ($side in 'left','right') {
        $row = Get-AsideRow "$side-$look"; $moved = $(if ($side -ceq 'left') { -0.08 } else { 0.08 })
        if ([Math]::Abs([double]$row.movedAside - $moved) -gt 0.0001) { throw "Not exercised: $side-$look was not moved." }
        $aside = [double]$row.seat.hipsBesideSeat
        if (-not ([Math]::Abs($aside - $moved) -le 0.03)) { throw "$side-$($look): moved by $moved, the measure from the back bone says $aside." }
    } }
    if ($Run.finish.mounted -ne 0) { throw 'The plan did not end on foot.' }
}
