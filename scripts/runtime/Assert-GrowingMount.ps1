param($Run, [string]$Species, [double[]]$Place, [double]$PlaceLimit, [double]$BackHeight, [string]$Course = 'grows', [Nullable[double]]$BackAhead = $null)
# A Medium rider whose Horse or Mammoth grows from Large to Huge during the ride and shrinks again (cavalier-plans/horse-grows.json, mammoth-grows.json), or who mounts it
# Huge and stays on as that wears off and comes again (horse-held.json, mammoth-held.json).
# The rider keeps their own drawn size. On the Horse their place for the rules stays as many metres from the Horse's own point, and as many below its back, as at the usual
# size, so they threaten equally far at every size. On the Mammoth the body hangs on that place, so it keeps its distance from the back ($BackAhead), which itself moves back as
# the animal grows, and what the rider threatens moves with it. The pair lives on, and on foot the rider has their own size again.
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
function Assert-GrowthWatch([string]$Step) {
    $w = Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'sinceLast'
    if ($null -eq $w) { if ($Step -cne $(if ($Course -ceq 'held') { 'already' } else { 'normal' }) -and $Step -cne 'foot') { throw "Nothing was measured before $Step." }; return }
    # Every sixth frame is measured: between the last look from the saddle and the dismount there may be none.
    if ($w.fault -or ([int]$w.frames -lt 1 -and $Step -cne 'foot')) { throw "Before $Step $($w.frames) frames were measured: $($w.fault)" }
    if ($null -eq (Get-KmcPlanField $w 'framesLegsOnOneSide') -or $w.framesLegsOnOneSide -ne 0) { throw "Before $Step both legs were on one side in $(Get-KmcPlanField $w 'framesLegsOnOneSide') frames." }
}
function Assert-GrowthRow([string]$Step, [string]$Size) {
    $row = Get-GrowthRow $Step
    if ([string]$row.companion.size -cne $Size) { throw "Not exercised: $Step shows a $($row.companion.size) $Species, not a $Size one." }
    if ($row.poseHealthy -ne $true -or $null -ne $row.poseFailure) { throw "$Step lost the rider's pose: $($row.poseFailure)" }
    # The animal really is drawn larger, not only called so.
    $scale = Get-GrowthNumber $row.seat.mountWorldScale 'y' $Step; $usual = Get-GrowthNumber (Get-GrowthRow 'normal').seat.mountWorldScale 'y' 'normal'
    if ($(if ($Size -ceq 'Huge') { -not ($scale -ge 1.2 * $usual) } else { -not ([Math]::Abs($scale - $usual) -le 0.01) })) { throw "Not exercised: $Step draws the $Size $Species $scale times, at normal size $usual times." }
    # A leg on each side of the animal, now and in every measured frame since the look before, the change of size and the ride among them.
    if ((Get-KmcPlanField $row.seat 'legsOnOneSide') -isnot [bool] -or $row.seat.legsOnOneSide) { throw "$Step has both legs on one side of the animal." }
    Assert-GrowthWatch $Step
    $own = $row.rig.worldScale; if ([string]$row.riderSize -cne 'Medium') { throw "$Step shows a $($row.riderSize) rider." }
    foreach ($axis in 'x','y','z') { if (-not ([Math]::Abs((Get-GrowthNumber $own $axis $Step) - 1) -le 0.01)) { throw "$Step draws the rider $([Math]::Round([double]$own.$axis, 3)) times their own size on a $Size $Species." } }
    # At the usual size it is the declared place itself, whatever the last decimals of the drawn size say.
    $grown = $(if ($Size -ceq 'Huge') { $scale / $usual } else { 1.0 })
    $wanted = @(($Place[0] / $grown), ($BackHeight + ($Place[1] - $BackHeight) / $grown), $(if ($null -eq $BackAhead) { $Place[2] / $grown } else { $BackAhead + ($Place[2] - $BackAhead) / $grown }))
    $moved = $(if ($Size -ceq 'Huge') { $scale * $wanted[2] - $usual * $Place[2] } else { 0.0 })
    foreach ($axis in 0..2) {
        $name = @('x','y','z')[$axis]; $at = Get-GrowthNumber $row.riderEntityFromMount $name $Step
        if (-not ([Math]::Abs($at - $wanted[$axis]) -le $PlaceLimit)) { throw "$Step puts the rider's point at $at along $name, not at $([Math]::Round($wanted[$axis], 4))." }
    }
    $rules = (Get-KmcPlanRow $Run "$Step-rules").result.rules
    if ($null -eq $rules -or -not ([double]$rules.threatAhead -gt 0.6 -and [double]$rules.threatBehind -gt 0.6)) { throw "$Step does not say what the rider threatens." }
    $first = (Get-KmcPlanRow $Run 'normal-rules').result.rules
    foreach ($way in 'threatAhead','threatBehind') { $due = [double]$first.$way + $(if ($way -ceq 'threatAhead') { $moved } else { -$moved }); if (-not ([Math]::Abs([double]$rules.$way - $due) -le 0.02)) { throw "$Step has $way at $($rules.$way) m, not at $([Math]::Round($due, 4)) (at normal size $($first.$way) m)." } }
    # The hips above the coat, in the world: as at normal size, or a little more where the back is broader.
    $up = $scale * (Get-GrowthNumber $row.seat 'hipsAboveSurface' $Step); $was = $usual * (Get-GrowthNumber (Get-GrowthRow 'normal').seat 'hipsAboveSurface' 'normal')
    # On the Mammoth the body hangs on a fixed place and not on the moving back, so its own height is asked, to 3 cm: as far from the back's declared height as at normal size. The
    # coat under it is no measure upwards: as the Huge Mammoth trumpets, its back sinks by 19 cm (job 52368786330). Never lower over the coat than before, on both animals.
    if ($null -ne $BackAhead) {
        $high = $scale * (Get-GrowthNumber $row.seat.hips 'y' $Step); $due = $usual * (Get-GrowthNumber (Get-GrowthRow 'normal').seat.hips 'y' 'normal') + $BackHeight * ($scale - $usual)
        if (-not ([Math]::Abs($high - $due) -le 0.03)) { throw "$Step has the hips $([Math]::Round($high, 3)) m over the ground, not $([Math]::Round($due, 3))." }
    }
    if ($scale * (Get-GrowthNumber $row.seat 'hipsInside' $Step) -gt 0.03 -or $was - $up -gt 0.10 -or ($null -eq $BackAhead -and $up - $was -gt 0.10)) { throw "$Step has the hips $up m above the coat ($($row.seat.hipsInside) m in it), at normal size $was m." }
    # No leg in the animal: the seat is refitted to its broader back.
    if ($scale * (Get-GrowthNumber $row.seat 'kneeInside' $Step) -gt 0.03) { throw "$Step has a knee $([Math]::Round($scale * [double]$row.seat.kneeInside, 3)) m in the animal." }
    foreach ($knee in 'leftKneeOutside','rightKneeOutside') { if ($scale * (Get-GrowthNumber $row.seat $knee $Step) -lt -0.03) { throw "$Step has $knee $([Math]::Round($scale * [double]$row.seat.$knee, 3)) m from the animal's side." } }
}
# One pair from the first look to the last.
function Assert-GrowthPair([string[]]$Steps) { if (@($Steps | ForEach-Object { [string](Get-GrowthRow $_).pair.id } | Sort-Object -Unique).Count -ne 1) { throw 'The pair changed as the mount changed its size.' } }
if ($Course -ceq 'held') {
    Case 'mounted while the companion is Huge' { Assert-GrowthRow 'already' 'Huge' }
    Case 'still mounted after the growth wore off' { Assert-GrowthRow 'shrunk' 'Large'; Assert-GrowthPair 'already','shrunk' }
    Case 'after growing once more under the rider' {
        Assert-GrowthRow 'grew' 'Huge'; Assert-GrowthPair 'already','shrunk','grew'
        # Compare both Huge observations in metres. A Mammoth's coat can move independently of its rider.
        $a = Get-GrowthRow 'already'; $b = Get-GrowthRow 'grew'
        $scaleA = Get-GrowthNumber $a.seat.mountWorldScale 'y' 'already'
        $scaleB = Get-GrowthNumber $b.seat.mountWorldScale 'y' 'grew'
        if ($null -ne $BackAhead) {
            $heightA = $scaleA * (Get-GrowthNumber $a.seat.hips 'y' 'already')
            $heightB = $scaleB * (Get-GrowthNumber $b.seat.hips 'y' 'grew')
        } else {
            $heightA = $scaleB * (Get-GrowthNumber $a.seat 'hipsAboveSurface' 'already')   # the Horse's reading as it always was: both at one scale
            $heightB = $scaleB * (Get-GrowthNumber $b.seat 'hipsAboveSurface' 'grew')
        }
        $apart = [Math]::Abs($heightA - $heightB)
        if (-not ($apart -le 0.03)) { throw "The hips are $apart m apart on one Huge $Species, mounted before and after it grew." }
    }
    Case 'after the second growth wore off' { Assert-GrowthRow 'normal' 'Large'; Assert-GrowthPair 'already','shrunk','grew','normal' }
    Case 'on foot again' {
        Assert-GrowthWatch 'foot'
        $rows = @((Get-KmcPlanRow $Run 'foot').result.seat)
        if ($rows.Count -ne 1 -or $rows[0].unit -cne 'rider' -or $rows[0].mounted -ne $false -or [string]$rows[0].riderSize -cne 'Medium') { throw 'The rider is not on foot.' }
        foreach ($axis in 'x','y','z') { if (-not ([Math]::Abs((Get-GrowthNumber $rows[0].rig.worldScale $axis 'foot') - 1) -le 0.001)) { throw "On foot the rider is drawn $($rows[0].rig.worldScale.$axis) times their own size." } }
        if ($Run.finish.mounted -ne 0) { throw 'The plan did not end on foot.' }
    }
    return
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
