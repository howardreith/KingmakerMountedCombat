param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A rider who fails the landing (cavalier-plans/bearboar-*-badfall.json): one failed check, one fall of 1d6, on the ground once, up again, and the same seat.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$first = Get-BarebackSeat $Run 'seated'
Case 'the collapse of the ridden companion throws the rider, who lands badly' {
    [void](Test-BarebackRule $first 'seated' $Species $PetUnit 'Medium'); Assert-BarebackSeated $first 'seated' $Profile
    if ((Get-KmcPlanRow $Run 'collapse').result.unseated -ne $true) { throw 'The pair was not ended.' }
    $life = @($Run.events | Where-Object { [string]$_.step -ceq 'collapse' -and [string]$_.k -ceq 'life' -and [string]$_.unit -ceq 'riderMount' })
    if ($life.Count -lt 1 -or [string]$life[0].state -cne 'Unconscious') { throw 'The companion did not collapse.' }
    Assert-BarebackLanding $Run 'collapse' $false
    $hurt = @($Run.events | Where-Object { [string]$_.k -ceq 'deal' -and [string]$_.to -ceq 'rider' }); if ($hurt.Count -ne 1 -or [string]$hurt[0].step -cne 'collapse' -or $hurt[0].fake -ne $false) { throw "The rider was hurt $($hurt.Count) times, in $(@($hurt | ForEach-Object { $_.step }) -join ', '): not once, by the fall." }
    $was = Get-KmcPlanState $Run 'collapse' 'rider' -Before; $is = Get-KmcPlanState $Run 'collapse' 'rider'; $lost = [int]$was.hp - [int]$is.hp
    if ([string]$hurt[0].by -cne 'rider' -or $lost -lt 1 -or $lost -gt 6 -or [int]$hurt[0].damage -ne $lost) { throw "The fall cost $lost hit points and dealt $($hurt[0].damage), not one 1d6." }
    if ($was.prone -ne $false -or $is.prone -ne $true -or [string]$is.life -cne 'Conscious') { throw "After the fall the rider is prone $($is.prone) and $($is.life)." }
    if ((Get-BarebackSeat $Run 'collapsed').mounted -ne $false) { throw 'The rider is still shown mounted.' }
}
Case 'both recover and ride again in the same seat' {
    $up = Get-KmcPlanState $Run 'again' 'rider' -Before; if ($up.prone -ne $false -or [string]$up.life -cne 'Conscious') { throw 'The rider did not stand up again.' }
    $row = Get-BarebackSeat $Run 'reseat'; [void](Test-BarebackRule $row 'reseat' $Species $PetUnit 'Medium'); Assert-BarebackSeated $row 'reseat' $Profile; Assert-BarebackSameSeat $first $row
    if ($row.companion.id -cne $first.companion.id -or [int]$row.pair.generation -le [int]$first.pair.generation) { throw 'Not a new mounting of the same pair.' }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0 -or (Get-KmcPlanRow $Run 'release').result.released -cne $first.companion.id) { throw 'The plan did not end on foot with its companion released.' }
}
