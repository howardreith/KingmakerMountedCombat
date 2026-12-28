param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A mount order that was legal when it was given and not when it would begin (cavalier-plans/bearboar-dog-late.json).
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
Case 'the order is given while it is legal' {
    $row = Get-BarebackSeat $Run 'ready'; $size = Test-BarebackRule $row 'ready' $Species $PetUnit $own.size; $late = (Get-KmcPlanRow $Run 'late').result
    if (-not $size.legal -or $row.mounted -ne $false) { throw "The $Species was $($row.companion.size) before the order." }
    if ($late.pending.acted -ne $false -or $late.pending.mounted -ne $false -or $late.pending.size -cne $row.companion.size -or [double]$late.pending.apart -lt 2) { throw "The order was not under way: $(ConvertTo-Json $late.pending -Compress)" }
}
Case 'nobody is mounted once the size is gone' {
    $late = Get-KmcPlanRow $Run 'late'; $row = Get-BarebackSeat $Run 'late-seen'; $size = Test-BarebackRule $row 'late-seen' $Species $PetUnit $own.size
    if ($size.legal -or $row.mounted -ne $false -or $late.result.mounted -ne $false -or $late.result.size -cne $row.companion.size) { throw "After the order the $Species is $($row.companion.size), mounted $($row.mounted)." }
    Assert-BarebackSizeRefusal $row 'late-seen' $Species $true
    if ($null -ne $late.result.refusal -and [string]$late.result.refusal -cnotlike '*size*') { throw "The order was refused for another reason: $($late.result.refusal)" }
    # Real time: slots 0 to 3 are the standard, move and swift action and the free step as they were left. The order may not cost what it did not give.
    foreach ($unit in 'rider','riderMount') {
        $before = Get-KmcPlanState $Run 'late' $unit -Before; $after = Get-KmcPlanState $Run 'late' $unit
        "    ${unit}: $(@($before.actions) -join '/') before, $(@($after.actions) -join '/') after"
    }
    "    the order ended as $($late.result.orderResult), begun $($late.result.orderActed), refusal: $($late.result.refusal)"
}
Case 'the same companion is mounted once it is larger again' {
    $row = Get-BarebackSeat $Run 'again'; [void](Test-BarebackRule $row 'again' $Species $PetUnit $own.size); Assert-BarebackSeated $row 'again' $Profile
    if ($row.companion.id -cne (Get-BarebackSeat $Run 'ready').companion.id -or (Get-KmcPlanRow $Run 'mount').result.pair.mount -cne $row.companion.id) { throw 'Another companion was mounted.' }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0 -or (Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id) { throw 'The plan did not end on foot with its companion released.' }
}
