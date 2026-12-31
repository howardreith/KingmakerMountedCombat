param($Run)
# The save of a fight in turns while the pair's size runs out, in the rider's own turn. The save step itself is read by ../ClosingSaveChecks.ps1.
. (Join-Path $PSScriptRoot '../BarebackSeatChecks.ps1')
Case 'the pair is mounted and measured before the fight' {
    $row = Get-BarebackSeat $Run 'rest'; [void](Test-BarebackRule $row 'rest' 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'Medium'); Assert-BarebackSeated $row 'rest' 'medium-humanoid-bear-v1'
    if ([string]$row.riderSize -cne 'Medium' -or [string]$row.companion.size -cne 'Large' -or [string]$row.companion.originalSize -cne 'Medium') { throw "The pair is a $($row.riderSize) rider on a $($row.companion.size) Bear, born $($row.companion.originalSize)." }
}
Case 'the save in turns waited for the dismount and changed nothing else' {
    $saved = (Get-KmcPlanRow $Run 'save').result; $row = Get-BarebackSeat $Run 'rest'
    if ([string]$saved.before.pairId -cne [string]$row.pair.id -or [string]$saved.before.mount.id -cne [string]$row.companion.id) { throw 'Another pair was in the fight than the one that was measured.' }
    if (@($Run.events | Where-Object { $_.step -ceq 'hit' -and $_.k -ceq 'attack' -and $_.by -ceq 'rider' }).Count -lt 1) { throw 'The rider struck no blow before the save.' }
    Assert-KmcClosingSaveStep $saved $true
}
