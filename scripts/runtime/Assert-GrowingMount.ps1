param($Run, [string]$Species, [double[]]$Place, [double]$PlaceLimit)
# A Medium rider whose Horse or Mammoth grows from Large to Huge during the ride and shrinks again (cavalier-plans/horse-grows.json, mammoth-grows.json).
# The rider keeps their own drawn size; the place for the rules is the declared place on the back at every size, in the mount's own measure; the pair lives on.
function Get-GrowthNumber($Of, [string]$Name, [string]$Step) {
    $value = Get-KmcPlanField $Of $Name
    if ($null -eq $value -or $value -is [bool] -or $value -is [string] -or [double]::IsNaN([double]$value) -or [double]::IsInfinity([double]$value)) { throw "$Step does not say $Name." }
    return [double]$value
}
function Get-GrowthRow([string]$Step) {
    $rows = @((Get-KmcPlanRow $Run $Step).result.seat)
    if ($rows.Count -ne 1 -or $rows[0].unit -cne 'rider' -or $rows[0].mounted -ne $true -or [string]$rows[0].companion.species -cne $Species) { throw "$Step holds no rider on the $Species." }
    return $rows[0]
}
function Assert-GrowthRow([string]$Step, [string]$Size) {
    $row = Get-GrowthRow $Step
    if ([string]$row.companion.size -cne $Size) { throw "Not exercised: $Step shows a $($row.companion.size) $Species, not a $Size one." }
    if ($row.poseHealthy -ne $true -or $null -ne $row.poseFailure) { throw "$Step lost the rider's pose: $($row.poseFailure)" }
    # The animal really is drawn larger, not only called so.
    $scale = Get-GrowthNumber $row.seat.mountWorldScale 'y' $Step; $usual = Get-GrowthNumber (Get-GrowthRow 'normal').seat.mountWorldScale 'y' 'normal'
    if ($(if ($Size -ceq 'Huge') { -not ($scale -ge 1.2 * $usual) } else { -not ([Math]::Abs($scale - $usual) -le 0.01) })) { throw "Not exercised: $Step draws the $Size $Species $scale times, at normal size $usual times." }
    $own = $row.rig.worldScale; if ([string]$row.riderSize -cne 'Medium') { throw "$Step shows a $($row.riderSize) rider." }
    foreach ($axis in 'x','y','z') { if (-not ([Math]::Abs((Get-GrowthNumber $own $axis $Step) - 1) -le 0.01)) { throw "$Step draws the rider $([Math]::Round([double]$own.$axis, 3)) times their own size on a $Size $Species." } }
    foreach ($axis in 0..2) {
        $name = @('x','y','z')[$axis]; $at = Get-GrowthNumber $row.riderEntityFromMount $name $Step
        if (-not ([Math]::Abs($at - $Place[$axis]) -le $PlaceLimit)) { throw "$Step puts the rider's point at $at along $name, not at $($Place[$axis])." }
    }
    $rules = (Get-KmcPlanRow $Run "$Step-rules").result.rules
    if ($null -eq $rules -or -not ([double]$rules.threatAhead -gt 0.6 -and [double]$rules.threatBehind -gt 0.6)) { throw "$Step does not say what the rider threatens." }
    # The hips above the coat, in the world: as at normal size, or a little more where the back is broader.
    $up = $scale * (Get-GrowthNumber $row.seat 'hipsAboveSurface' $Step); $was = $usual * (Get-GrowthNumber (Get-GrowthRow 'normal').seat 'hipsAboveSurface' 'normal')
    if ($scale * (Get-GrowthNumber $row.seat 'hipsInside' $Step) -gt 0.03 -or [Math]::Abs($up - $was) -gt 0.10) { throw "$Step has the hips $up m above the coat ($($row.seat.hipsInside) m in it), at normal size $was m." }
}
Case 'at normal size' { Assert-GrowthRow 'normal' 'Large' }
Case 'after growing to Huge under the rider' {
    Assert-GrowthRow 'grew' 'Huge'; if ([string](Get-GrowthRow 'grew').pair.id -cne [string](Get-GrowthRow 'normal').pair.id) { throw 'The pair changed as the mount grew.' }
}
Case 'after the ride on the Huge companion' {
    Assert-GrowthRow 'rode' 'Huge'; if ([string](Get-GrowthRow 'rode').pair.id -cne [string](Get-GrowthRow 'normal').pair.id) { throw 'The pair changed during the ride.' }
}
Case 'back to normal size under the rider' {
    Assert-GrowthRow 'shrunk' 'Large'; if ([string](Get-GrowthRow 'shrunk').pair.id -cne [string](Get-GrowthRow 'normal').pair.id) { throw 'The pair changed as the mount shrank.' }
}
Case 'after mounting the Huge companion' {
    Assert-GrowthRow 'already' 'Huge'; if ([string](Get-GrowthRow 'already').pair.id -ceq [string](Get-GrowthRow 'normal').pair.id) { throw 'The second mounting reused the first pair.' }
    if ($Run.finish.mounted -ne 0) { throw 'The plan did not end on foot.' }
}
