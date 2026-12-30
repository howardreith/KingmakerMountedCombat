# Two mounted pairs in one save, and one of them loses its size gap while the save is being loaded (plan bearboar-bear-savepairs, cold run bear-savepairs with the
# transfer lapse; RuntimeAutomationHost.ResizeBoundaries.cs). The ordinary readers of BearBoarCold.ps1 read this run as well, with the counts of two pairs; here is
# what only two pairs have: the growth taken between the two halves of the product's restoration, the rider left on foot from the first look on, and the other pair,
# which comes back whole and gets off by the only order of the run.
function Test-KmcPairsCold([string]$RunId) { return [string](Get-KmcBearBoarProducer $RunId) -clike '*-savepairs-*' }

# On foot beside a pair that still rides: nothing of a mounting on these two, and the product holds the other pair alone.
function Assert-KmcOnFootBeside($State, $Row, [string]$What) {
    if ($State.mounted -ne $false -or $State.activePair -ne $false -or $null -ne $State.pairId -or $Row.mounted -ne $false) { throw "$What does not show the rider on foot." }
    $left = Get-KmcPlanField $State 'residue'
    if ($null -eq $left -or $left.views -ne $true -or $left.poses -ne 0 -or $left.carried -ne $false -or $left.owned -ne 1) { throw "$What left something of the lost pair behind, or holds not exactly the other pair: $(ConvertTo-Json $left -Compress)" }
    # Its saved place is the seat; the product puts it on the ground beside its companion.
    $high = [double]$State.rider.position.y - [double]$State.mount.position.y
    if (-not ([Math]::Abs($high) -le 0.5) -or -not ([double]$State.flatDistance -ge 0.4 -and [double]$State.flatDistance -le 4)) { throw "$What has the rider $([Math]::Round($high, 2)) m over its companion's ground and $($State.flatDistance) m away." }
}

# The run's own evidence.
function Assert-KmcPairsColdEvidence($Request, $B) {
    $pick = $Request.bearBoarCold; $l = Get-KmcPlanField $B 'lapse'
    if ($null -eq $l) { throw 'The growth was not taken during the load.' }
    if ($l.forced -ne $true -or $l.held -ne $true -or [string]$l.sizeBefore -cne 'Large' -or [string]$l.sizeAfter -cne 'Medium' -or [string]$l.riderSize -cne 'Medium') { throw "The first mount went from $($l.sizeBefore) to $($l.sizeAfter) under a $($l.riderSize) rider." }
    if ($l.semanticRestores -ne 4 -or $l.presentationRestores -ne 0 -or $l.owners -ne 0) { throw "The growth was taken after $($l.semanticRestores) units, $($l.presentationRestores) shown pair(s) and $($l.owners) live pair(s): not between the two halves of the restoration." }
    if ($l.frame -lt $B.spent.from -or $l.frame -ge $B.first.state.frame) { throw 'The growth was taken outside the watched load.' }
    foreach ($p in $l.controls.PSObject.Properties) { if ($p.Value -ne 0) { throw "Before the restoration somebody had used a control ($($p.Name))." } }
    foreach ($name in 'first','later') {
        $record = $B.$name; $row = Get-KmcBearBoarColdSeat $record "The $name record"
        foreach ($state in $record.state, $record.stateAfterRenders) { Assert-KmcOnFootBeside $state $row "The $name record"; Assert-KmcRefusedForSize $state $row ([string]$pick.mountId) $name }
    }
    $kept = $null
    foreach ($name in 'first','later') {
        $look = Get-KmcPlanField (Get-KmcPlanField $B 'other') $name; if ($null -eq $look) { throw "The other pair was not looked at ($name)." }
        foreach ($set in 'pairs','pairsAfterRenders') {
            $pairs = @(Get-KmcPlanField $look $set); if ($pairs.Count -ne 1) { throw "The $name look shows $($pairs.Count) other pairs, not one." }
            $p = $pairs[0]; Assert-KmcBearBoarPairRecord $p "The other pair ($name)"
            if ($p.mounted -ne $true -or [string]$p.rider.id -cin @([string]$pick.riderId, [string]$pick.mountId) -or [string]$p.mount.id -cin @([string]$pick.riderId, [string]$pick.mountId) -or [string]$p.petOfRider -cne [string]$p.mount.id -or [string]$p.masterOfMount -cne [string]$p.rider.id) { throw "The other pair is not one of its own ($name)." }
            if ($p.residue.poses -ne 1 -or $p.residue.carried -ne $true -or $p.residue.owned -ne 1 -or $p.residue.held -ne $true) { throw "The other pair is not attached once ($name): $(ConvertTo-Json $p.residue -Compress)" }
            if ($null -eq $kept) { $kept = $p }
            foreach ($same in 'pairId','pairGeneration','profile') { if ([string]$p.$same -cne [string]$kept.$same) { throw "The other pair changed its $same ($name)." } }
            foreach ($unit in 'rider','mount') { if ([string]$p.$unit.id -cne [string]$kept.$unit.id) { throw "The other pair changed its $unit ($name)." } }
        }
        $rows = @($look.seat); if ($rows.Count -ne 1 -or [string]$rows[0].unit -cne 'second' -or [string]$rows[0].pair.id -cne [string]$kept.pairId -or [string]$rows[0].companion.id -cne [string]$kept.mount.id) { throw "The $name look holds no single seat of the other pair." }
        Assert-BarebackPartner $rows[0] "The $name look" 'Horse'
        $shots = @($look.shots)
        if ($shots.Count -lt 3 -or @($shots | Where-Object { $_.error -or [string]$_.file -cnotlike "movement-visuals/sprint5-bareback-cold-other-$name-quick-second-*.png" -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' }).Count -or
            @($shots | ForEach-Object { [string]$_.sha256 } | Sort-Object -Unique).Count -ne $shots.Count) { throw "The $name look at the other pair holds $($shots.Count) usable pictures." }
    }
    # Nobody has given an order until here: what the load did, it did by itself. Then the one ordinary Dismount.
    $off = Get-KmcPlanField $B.other 'off'; if ($null -eq $off) { throw 'The other pair was not dismounted.' }
    foreach ($p in $off.controlsBefore.PSObject.Properties) { if ($p.Value -ne 0) { throw "A control was used before the first order ($($p.Name): $($p.Value))." } }
    if ($off.dismounted -ne $true -or $off.state.mounted -ne $false -or $off.state.activePair -ne $false -or [string]$off.state.rider.id -cne [string]$kept.rider.id -or $off.state.residue.poses -ne 0 -or $off.state.residue.carried -ne $false -or [string]$off.state.profile -cne [string]$kept.profile) { throw 'The other pair did not get off by the ordinary order.' }
}

# The run against the record of its save.
function Assert-KmcPairsCold($B, $SaveResult, $Steps) {
    $was = @($SaveResult.othersCommitted); if ($was.Count -ne 1) { throw 'The save run does not name its one other pair.' }; $was = $was[0]
    foreach ($name in 'first','later') { $p = @($B.other.$name.pairs)[0]
        # The pair's number within its process is given anew by a load, as for a single pair; its identity and profile are the saved ones.
        foreach ($field in 'pairId','profile') { if ([string]$p.$field -cne [string]$was.$field) { throw "The other pair's $field is $($p.$field), saved was $($was.$field) ($name)." } }
        foreach ($unit in 'rider','mount') { foreach ($field in 'id','name','customName','blueprint','size','originalSize','level','hp') { if ([string]$p.$unit.$field -cne [string]$was.$unit.$field) { throw "The other pair's $unit has the $field $($p.$unit.$field), saved was $($was.$unit.$field) ($name)." } } }
        if ((ConvertTo-Json @($p.slots) -Depth 4 -Compress) -cne (ConvertTo-Json @(@($SaveResult.othersAtSave)[0].slots) -Depth 4 -Compress)) { throw "The other rider's bar holds its mounted controls elsewhere than when it was saved ($name)." }
    }
    if ((ConvertTo-Json @($B.slots) -Depth 4 -Compress) -cne (ConvertTo-Json @($SaveResult.slotsAtSave) -Depth 4 -Compress)) { throw 'The rider on foot has its mounted controls elsewhere on its bar than when it was saved.' }
    # Nothing is spent by the load or after it, watched in every frame from the restoration of all four on.
    foreach ($watch in 'spent','ordered') { $all = $B.$watch; foreach ($unit in 'rider','mount') {
        $had = @($was.$unit.actions) + @($was.$unit.reactionWait); $seen = @(@(Get-KmcPlanField $all 'party') | Where-Object { [string]$_.id -ceq [string]$was.$unit.id })
        if ($seen.Count -ne 1 -or $had.Count -ne 4) { throw "What the other $unit spent was not watched ($watch)." }
        $from = $(if ($watch -ceq 'spent') { $B.lapse.frame + 1 } else { $all.from })
        if ($seen[0].from -gt $from -or $seen[0].looks -ne $all.until - $seen[0].from + 1) { throw "The watch of the other $unit has holes ($watch): $($seen[0].looks) looks from $($seen[0].from) to $($all.until)." }
        for ($i = 0; $i -lt 4; $i++) { if ([double]@($seen[0].most)[$i] -gt [double]$had[$i] + 0.0005) { throw "The other $unit has less of its actions left than when it was saved ($watch, $(@($seen[0].most) -join '/'))." } }
        if ($seen[0].reactions -lt $was.$unit.reactions) { throw "The other $unit lost a reaction ($watch)." }
    } }
    $seat = @(foreach ($step in $Steps) { foreach ($row in @(Get-KmcPlanField $step.result 'seat')) { if ($null -ne $row -and [string]$row.unit -ceq 'second' -and $row.mounted -eq $true) { $row } } })
    if ($seat.Count -eq 0) { throw 'The save run did not observe the other pair.' }
    # The Horse's fixed seat settles over the first seconds after a load: the later look, ten seconds on, is the one to compare.
    Assert-KmcSavedSameSeat $seat[-1] @($B.other.later.seat)[0]
    Write-Host "Two pairs: growth taken in frame $($B.lapse.frame) after 4 units and before any pair was shown; first rider on foot, other pair $($was.pairId) ($($was.profile)) restored"
}
