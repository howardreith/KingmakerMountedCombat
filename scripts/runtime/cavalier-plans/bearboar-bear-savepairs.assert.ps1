param($Run)
# The writer of the two-pair save (its loading run: scripts/runtime/PairsColdChecks.ps1). The generic reader binds the save step to its checkpoint.
. (Join-Path $PSScriptRoot '../BarebackSeatChecks.ps1')
Case 'two pairs are mounted and measured before the save' {
    $one = Get-BarebackPair $Run 'rest' 'rider'; $two = Get-BarebackPair $Run 'rest' 'second'
    [void](Test-BarebackRule $one 'rest' 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'Medium'); Assert-BarebackSeated $one 'rest' 'medium-humanoid-bear-v1'
    if ([string]$one.companion.size -cne 'Large' -or [string]$one.riderSize -cne 'Medium') { throw "The first pair is a $($one.riderSize) rider on a $($one.companion.size) Bear." }
    Assert-BarebackPartner $two 'rest' 'Horse'
    if ([string]$one.pair.id -ceq [string]$two.pair.id -or [string]$one.companion.id -ceq [string]$two.companion.id) { throw 'One pair or one mount stands there twice.' }
}
Case 'the game wrote one save of both pairs' {
    $r = (Get-KmcPlanRow $Run 'save').result; $one = Get-BarebackPair $Run 'rest' 'rider'; $two = Get-BarebackPair $Run 'rest' 'second'
    if ($r.saved.mounted -ne $true -or [string]$r.saved.pairId -cne [string]$one.pair.id -or [string]$r.saved.mountSize -cne 'Large' -or [string]$r.saved.riderSize -cne 'Medium') { throw 'The save does not hold the first pair at its sizes.' }
    foreach ($name in 'othersAtSave','othersCommitted') {
        $others = @(Get-KmcPlanField $r $name); if ($others.Count -ne 1) { throw "Beside the first pair the save step saw $($others.Count) others ($name)." }
        if ($others[0].mounted -ne $true -or [string]$others[0].pairId -cne [string]$two.pair.id -or [string]$others[0].rider.id -cne [string]$Run.units.second.id -or [string]$others[0].mount.id -cne [string]$two.companion.id -or
            [string]$others[0].profile -cne [string]$two.companion.pairProfile -or $others[0].inCombat -ne $false) { throw "The other pair at the save is not the one measured ($name)." }
    }
    # The first rider's companion was replaced by the Bear, so the control stands where the plan put it, as a player would; the other's where the mod put it.
    $bar = (Get-KmcPlanRow $Run 'bar').result; if (@($bar.before).Count -ne 0 -or (Get-KmcPublicControl $bar.after 'The first rider after the drag') -ne $bar.place) { throw 'The control did not stay where it was dragged.' }
    if ((Get-KmcPublicControl (Get-KmcPlanField $r 'slotsAtSave') 'The first rider at the save') -ne $bar.place) { throw 'The first rider''s control moved before the save.' }; [void](Get-KmcPublicControl $r.othersAtSave[0].slots 'The other rider at the save')
}
