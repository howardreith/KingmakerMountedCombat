param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The stock Bear or Boar attacking on foot, then carrying a Medium dwarf into an ordinary mounted attack
# (cavalier-plans/bearboar-*-fight.json). The generic reader already binds every command, attack rule and delivery.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
Case 'the companion attacks on foot with its own natural weapons' {
    $row = Get-KmcPlanRow $Run 'hit-own'
    $own = @(Get-KmcPlanEvents $Run 'hit-own' 'attack' @{ by = 'riderMount' })
    if ($row.result.acted -ne $true -or $own.Count -lt 1 -or @($own | Where-Object { $_.to -cne 't-own' }).Count) { throw "On foot the $Species made $($own.Count) attack(s) on its target." }
    # A full attack of the companion: every natural weapon it has, each swing once, none by the rider.
    if ($own.Count -ne [int]$own[0].count -or ([int]$own[0].count -gt 1 -and @($own | Where-Object { -not $_.full }).Count)) { throw "On foot the $Species swung $($own.Count) of $($own[0].count) attacks of its full attack." }
    if (@(Get-KmcPlanEvents $Run 'hit-own' 'attack' @{ by = 'rider' }).Count) { throw 'The rider on foot attacked in the companion''s own order.' }
}
Case 'the mounted pair approaches and the rider attacks' {
    $row = Get-KmcPlanRow $Run 'hit-pair'
    $rider = @(Get-KmcPlanEvents $Run 'hit-pair' 'attack' @{ by = 'rider' } | Where-Object { -not $_.opportunity })
    if ($row.result.acted -ne $true -or $rider.Count -lt 1 -or @($rider | Where-Object { $_.to -cne 't-pair' }).Count) { throw "Mounted, the rider made $($rider.Count) attack(s) on its target." }
    $seated = Get-BarebackSeat $Run 'fought'
    if ($seated.mounted -ne $true) { throw 'The pair did not stay mounted through its attack.' }
    # Whatever the companion itself did in that order is its own attack on the same target.
    $mount = @(Get-KmcPlanEvents $Run 'hit-pair' 'attack' @{ by = 'riderMount' })
    if (@($mount | Where-Object { $_.to -cne 't-pair' }).Count) { throw 'The carried companion attacked another target.' }
}
Case 'the seat through the approach and the attack' {
    $row = Get-BarebackSeat $Run 'fought'; [void](Test-BarebackRule $row 'fought' $Species $PetUnit 'Medium'); Assert-BarebackSeated $row 'fought' $Profile
    Assert-BarebackWatch $Run 'fought' 5 1
    if (@(Get-BarebackShots $Run 'fought' 8 | Where-Object { [string]$_.name -clike 'bareback-hit-pair-live*' }).Count -lt 1) { throw 'No render of the pair closing or striking.' }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
}
