# Two mounted pairs in one save, and one of them loses its size gap while the save is being loaded (plan bearboar-bear-savepairs, cold run bear-savepairs with the
# transfer lapse; RuntimeAutomationHost.ResizeBoundaries.cs). The ordinary readers of BearBoarCold.ps1 read this run as well, with the counts of two pairs; here is
# what only two pairs have: the growth taken between the two halves of the product's restoration, the rider left on foot from the first look on, and the other pair,
# which comes back whole and gets off by the only order of the run.
function Test-KmcPairsCold([string]$RunId) { return [string](Get-KmcBearBoarProducer $RunId) -clike '*-savepairs-*' }

# The one place where a rider's bar holds the public Mount / Dismount control: a live binding, once, and neither of the two abilities behind it. Both runs give fresh
# bars, so an older Mount or Dismount alias has no business there (its migration is held by MountedControlPlacementIntentTests, LegacyAliases).
function Get-KmcPublicControl($Slots, [string]$What) {
    $rows = @($Slots | Where-Object { $null -ne $_ }); $public = @($rows | Where-Object { [string]$_.id -ceq '26151090ad4744ea96dbb7e0537a4a7f' })
    if ($rows.Count -ne 1 -or $public.Count -ne 1) { throw "$What holds the public Mount control $($public.Count) time(s) and $($rows.Count - $public.Count) other mounted control(s) on its bar." }
    if ($public[0].live -ne $true -or -not (Test-KmcPlanInteger $public[0].index) -or $public[0].index -lt 0) { throw "$What has a dead Mount control on its bar." }
    return [int]$public[0].index
}
# What one unit owed and had left, from the first frame after it was given back: never more than when it was saved, and never less than the game's clock explains; its
# reactions neither fewer nor more. Out of combat nothing renews them.
function Assert-KmcNothingGained($Seen, $Was, [double]$SavedAt, [string]$What) {
    $had = @($Was.actions) + @($Was.reactionWait); $first = @(Get-KmcPlanField $Seen 'first'); $at = Get-KmcPlanField $Seen 'at'
    if ($had.Count -ne 4 -or $first.Count -ne 4 -or $null -eq $at -or $null -eq (Get-KmcPlanField $Seen 'mostReactions')) { throw "What $What had when it came back was not recorded." }
    $gone = [Math]::Max(0.0, [double]$at - $SavedAt)
    for ($i = 0; $i -lt 4; $i++) {
        if ([double]$first[$i] -gt [double]$had[$i] + 0.0005) { throw "$What came back with less of its actions ($(@($first) -join '/') owed, saved $(@($had) -join '/'))." }
        if ([double]$first[$i] -lt [Math]::Max(0.0, [double]$had[$i] - $gone) - 0.002) { throw "$What was given an action back: $(@($first) -join '/') owed after $([Math]::Round($gone, 3)) s, saved $(@($had) -join '/')." }
    }
    if ($Seen.reactions -ne $Was.reactions -or $Seen.mostReactions -ne $Was.reactions) { throw "$What had $($Seen.reactions) to $($Seen.mostReactions) reactions, saved $($Was.reactions)." }
}

# The human's fixed seat on the Horse hangs on the animal's Chest bone, not on a measured back, so there is no declaredSeatTop to compare with. Both looks are recorded with
# the bone's own place, in the Horse's measure: the hips lie from it as the settled seat holds them. Over 66 settled looks of 39 games, out of a fight, they lay within 1.6 cm of
# each other, while their height over the ground differed by 9 cm with the Horse's own movement. A seat that has not settled yet is no measure.
function Get-KmcHipsFromChest($Row, [string]$What) {
    $said = [string](Get-KmcPlanField $Row 'presentation'); $n = '(-?[0-9]+\.[0-9]+)'
    if ([string]$Row.companion.blueprint -cne $script:KmcHorseUnit -or [string]$Row.poseProfile -cne 'medium-humanoid-horse-v1') { throw "$What is not the human seat on the Horse." }
    if ($said -cnotlike '*;seatCalibration=settled;*') { throw "$What was looked at before its seat had settled." }
    if ($said -cnotmatch ";chestMountLocal=\($n, $n, $n\);") { throw "$What does not say where the Horse's Chest is." }
    $culture = [Globalization.CultureInfo]::InvariantCulture; $hips = $Row.seat.hips
    return ,@(([double]$hips.x - [double]::Parse($Matches[1], $culture)), ([double]$hips.y - [double]::Parse($Matches[2], $culture)), ([double]$hips.z - [double]::Parse($Matches[3], $culture)))
}
function Assert-KmcSavedHumanSeat($First, $Second) {
    $a = Get-KmcHipsFromChest $First 'The other pair before the save'; $b = Get-KmcHipsFromChest $Second 'The other pair after the load'
    if ([string]$First.rig.skeleton -cne [string]$Second.rig.skeleton -or $First.rig.mirror -ne $Second.rig.mirror) { throw 'The other pair came back with another body.' }
    $apart = [Math]::Sqrt([Math]::Pow($a[0] - $b[0], 2) + [Math]::Pow($a[1] - $b[1], 2) + [Math]::Pow($a[2] - $b[2], 2))
    if (-not ($apart -le 0.02)) { throw "The other rider's hips sit $([Math]::Round($apart, 4)) m from the saved seat, measured from the Horse's Chest." }
    $rule = Get-KmcRulesPlaceApart $First $Second
    Write-Host "Human on the Horse: hips $([Math]::Round($apart, 4)) apart, rule position $([Math]::Round($rule, 4)) apart"
}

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
    # Both pairs, all four: what they came back with, and that nobody was prepared for a round. A preparation clears what is owed and gives reactions back; where nothing
    # was owed only its own announcement shows it. Listened from before the load to the end.
    $saved = $SaveResult.committed; $heard = Get-KmcPlanField $B 'heard'; $began = Get-KmcPlanField $B 'heardFrom'
    if ($null -eq $heard -or $null -eq $began -or $began -gt $B.spent.unrestored -or $heard.until -lt $B.final.state.frame) { throw 'Nobody listened for preparations from before the load to the end.' }
    $rows = @(Get-KmcPlanField $heard 'rows' | Where-Object { $null -ne $_ }); if (@($rows | Where-Object { [string]$_.k -ceq 'fault' }).Count) { throw 'The listening for preparations broke.' }
    $four = @($saved.rider.id, $saved.mount.id, @($SaveResult.othersCommitted)[0].rider.id, @($SaveResult.othersCommitted)[0].mount.id | ForEach-Object { [string]$_ })
    $bad = @($rows | Where-Object { [string](Get-KmcPlanField $_ 'unit') -cin $four }); if ($bad.Count) { throw "The load prepared a saved unit or let it act ($(@($bad | ForEach-Object { "$($_.k) of $($_.unit) in frame $($_.f)" }) -join '; '))." }
    foreach ($unit in 'rider','mount') { Assert-KmcNothingGained $B.spent.$unit $saved.$unit ([double]$saved.gameSeconds) "The first $unit"
        if ($B.ordered.$unit.mostReactions -ne $saved.$unit.reactions) { throw "The first $unit was given a reaction later on." } }
    $was = @($SaveResult.othersCommitted); if ($was.Count -ne 1) { throw 'The save run does not name its one other pair.' }; $was = $was[0]
    foreach ($name in 'first','later') { $p = @($B.other.$name.pairs)[0]
        # The pair's number within its process is given anew by a load, as for a single pair; its identity and profile are the saved ones.
        foreach ($field in 'pairId','profile') { if ([string]$p.$field -cne [string]$was.$field) { throw "The other pair's $field is $($p.$field), saved was $($was.$field) ($name)." } }
        foreach ($unit in 'rider','mount') { foreach ($field in 'id','name','customName','blueprint','size','originalSize','level','hp') { if ([string]$p.$unit.$field -cne [string]$was.$unit.$field) { throw "The other pair's $unit has the $field $($p.$unit.$field), saved was $($was.$unit.$field) ($name)." } } }
        if ((Get-KmcPublicControl $p.slots "The other rider ($name)") -ne (Get-KmcPublicControl @($SaveResult.othersAtSave)[0].slots 'The other rider at the save')) { throw "The other rider's Mount control moved on its bar ($name)." }
    }
    if ((Get-KmcPublicControl $B.slots 'The rider on foot') -ne (Get-KmcPublicControl $SaveResult.slotsAtSave 'The first rider at the save')) { throw 'The Mount control of the rider on foot moved on its bar.' }
    # Nothing is spent by the load or after it, watched in every frame from the restoration of all four on.
    foreach ($watch in 'spent','ordered') { $all = $B.$watch; foreach ($unit in 'rider','mount') {
        $had = @($was.$unit.actions) + @($was.$unit.reactionWait); $seen = @(@(Get-KmcPlanField $all 'party') | Where-Object { [string]$_.id -ceq [string]$was.$unit.id })
        if ($seen.Count -ne 1 -or $had.Count -ne 4) { throw "What the other $unit spent was not watched ($watch)." }
        $from = $(if ($watch -ceq 'spent') { $B.lapse.frame + 1 } else { $all.from })
        if ($seen[0].from -gt $from -or $seen[0].looks -ne $all.until - $seen[0].from + 1) { throw "The watch of the other $unit has holes ($watch): $($seen[0].looks) looks from $($seen[0].from) to $($all.until)." }
        for ($i = 0; $i -lt 4; $i++) { if ([double]@($seen[0].most)[$i] -gt [double]$had[$i] + 0.0005) { throw "The other $unit has less of its actions left than when it was saved ($watch, $(@($seen[0].most) -join '/'))." } }
        if ($seen[0].reactions -lt $was.$unit.reactions) { throw "The other $unit lost a reaction ($watch)." }
        if ($watch -ceq 'spent') { Assert-KmcNothingGained $seen[0] $was.$unit ([double]$was.gameSeconds) "The other $unit" } elseif ($seen[0].mostReactions -ne $was.$unit.reactions) { throw "The other $unit was given a reaction later on." }
    } }
    $seat = @(foreach ($step in $Steps) { foreach ($row in @(Get-KmcPlanField $step.result 'seat')) { if ($null -ne $row -and [string]$row.unit -ceq 'second' -and $row.mounted -eq $true) { $row } } })
    if ($seat.Count -eq 0) { throw 'The save run did not observe the other pair.' }
    # The Horse's fixed seat settles over the first seconds after a load: the later look, ten seconds on, is the one to compare.
    Assert-KmcSavedHumanSeat $seat[-1] @($B.other.later.seat)[0]
    Write-Host "Two pairs: growth taken in frame $($B.lapse.frame) after 4 units and before any pair was shown; first rider on foot, other pair $($was.pairId) ($($was.profile)) restored"
}
