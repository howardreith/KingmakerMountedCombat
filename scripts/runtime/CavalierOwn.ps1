# Cavalier Sprint 08, what a player owns over a save (plan own-save, then scenario cavalier-own-cold): the readers of the save run's
# save step, of one cold run by itself, and of a cold run against its one save run. Everything is compared by native unique IDs and blueprint
# GUIDs; an effect's end is absolute game time, so it has to be the same number before the save and after the load.
#   - The save run's two records are first reconciled with the casts themselves and with the sheets: an agreeing pair of records proves nothing
#     when both are wrong.
#   - What lasts (level, companions, hit points, pools, toggles, permanent effects, features, earned choices) is the same in every record. When
#     an effect ends, exactly what it had given goes: the ward's reaction with its own effect, and the shared feat where the share brought it.
#   - All grant sources and permanent effects stay with their actor. Even an unregistered addition or duplicated rank must be explained.
#   - Each effect is there in every record before its end and gone at the first moment native may end it, and none appears that was not saved.
#   - The mounted pair is the same one, by rider, mount, pair identity and generation, in every record from its first frame to the last.
# What is ours is told by blueprint identity: each full record carries the list of every blueprint the mod registers, and that list is the one pinned for
# the candidate in CavalierPublic.ps1.
# Needs CavalierPublic.ps1, CavalierStrikeAttempts.ps1, CavalierPlan.ps1, CavalierTactician.ps1 and CavalierParty.ps1.

. (Join-Path $PSScriptRoot 'CavalierPaidMarks.ps1')
. (Join-Path $PSScriptRoot 'CavalierPassage.ps1')
$script:KmcOwnHorizon = 120.0
$script:KmcOwnToggle = '3153e7c406cf55eea13e28bfc307300b'
$script:KmcOwnToggleBuff = '8ed41dab8e42b64cb5709668cde42ed3'
# The immediate action of an answer outside combat: the window and the Swift action owed beside it, with one end.
$script:KmcOwnWindow = 'c2a65f18d7e3490bb8f4167e0a3dc952'
$script:KmcOwnOwed = '0bd7e3926c5f41a8b164d8f3e27a9c50'
$script:KmcOwnLent = '6337b37f2a7c11b4ab0831d6780bce2a'
$script:KmcOwnTandem = 'CavalierTacticianSelection:0067e86b72d5971a30deeedbd6229b4e/'
$script:KmcOwnMounts = @{ Horse = '4016c7db400ab721ff125aef9e65e202'; RidingDog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431' }
$script:KmcOwnDogSize = '92fb07c3d6e14a58bd23c8e1f47a0d69'
# The three casts of the plan: the effect, the ability it comes from, its caster and its time.
$script:KmcOwnCasts = [ordered]@{
    'Tactician share' = [pscustomobject]@{ step = 'share'; buff = '2b725dc651ddffaf8a57668d3cfdc435'; source = '27c39c34084ff94c462cee0fa057445f'; caster = 'rider'; seconds = 60.0 }
    "Lion's Call" = [pscustomobject]@{ step = 'call'; buff = 'c4dbaf87690aadafe54ad2d5209fd4a8'; source = '40be09ff0d1e8387c7697b8edfb2f4bc'; caster = 'rider'; seconds = 90.0 }
    'Danger Ward' = [pscustomobject]@{ step = 'ward'; buff = '32856f6bc8ed6614615c215071957a9d'; source = '9891e03ee2d31edd10a36cf70fca7396'; caster = 'second'; seconds = 60.0 }
}
# Native works off a unit's events in order, and one that has to wait for somebody's turn holds back the next: the ends of the casts lie more than
# a whole round apart, so that each has had its turn before the next is due.
$script:KmcOwnSpacing = 7.0
$script:KmcOwnWard = $script:KmcOwnCasts['Danger Ward'].buff
$script:KmcOwnShare = $script:KmcOwnCasts['Tactician share'].buff

function Get-KmcOwnNumber($Value, [string]$What) { if (-not (Test-KmcPlanNumber $Value)) { throw "$What is not a number." }; return [double]$Value }
function Get-KmcOwnUnit($State, [string]$Id, [string]$What) { $rows = @($State.units | Where-Object { [string]$_.id -ceq $Id }); if ($rows.Count -ne 1) { throw "$What holds $($rows.Count) rows of $Id." }; return $rows[0] }
function Get-KmcOwnBlueprint($Named) { if ($null -eq $Named -or [string]$Named -ceq '') { return '' }; return Get-KmcPlanGuid ([string]$Named) }
# An effect that another mod made under an identity of its own.
function Test-KmcOwnMarker($Named) { return [string]$Named -cmatch ':[0-9a-f]{32}#' }
# Nothing that this mod registers, and no feat that one of the hires chose for his allies. A line without a blueprint identity is never foreign.
$script:KmcOwnProtected = @{}
function Set-KmcOwnProtected($State, [string]$What) {
    Assert-KmcPublicRegistered $State.registered; $script:KmcOwnProtected = @{}; foreach ($id in $State.registered) { $script:KmcOwnProtected[[string]$id] = $true }
    $script:KmcOwnProtected[$script:KmcOwnLent] = $true; foreach ($unit in $State.units) { foreach ($row in $unit.picks) { if ([string]$row -clike "$script:KmcOwnTandem*") { $script:KmcOwnProtected[(Get-KmcOwnBlueprint $row)] = $true } } }
}
function Get-KmcOwnReaction($Unit) { return @(foreach ($row in $Unit.toggles) { if ((Get-KmcOwnBlueprint $row[0]) -ceq $script:KmcOwnToggle) { [bool]$row[1] } }) }

# A record that can be judged at all.
function Assert-KmcOwnRecord($State, [string]$What, [switch]$Whole, [switch]$Calm, [switch]$Turns, [switch]$Comparison) {
    if ($null -eq $State) { throw "$What is missing." }
    [void](Get-KmcOwnNumber $State.gameSeconds "$What time")
    foreach ($flag in 'inCombat','paused','peaceful','turnBased') { if ($State.$flag -isnot [bool]) { throw "$What does not record $flag." } }
    if ($Calm -and ($State.inCombat -or $State.paused -or $State.turnBased -or -not $State.peaceful)) { throw "$What is not a quiet real-time record." }
    if ($Turns) { if (-not $State.turnBased -or -not $State.inCombat -or $State.peaceful) { throw "$What is not a record of turn-based combat." }; if ((Get-KmcOwnNumber $State.turnStart "$What turn start") -gt [double]$State.gameSeconds + 0.001) { throw "$What has a turn that starts later than its clock." } }
    if ($Whole) { Assert-KmcPublicRegistered $State.registered }
    $units = @($State.units)
    $count = if ($Comparison) { 6 } else { 8 }
    if ($units.Count -ne $count -or @($units | ForEach-Object { [string]$_.id } | Select-Object -Unique).Count -ne $count) { throw "$What does not hold all $count actors, each once." }
    foreach ($unit in $units) {
        if ($unit.id -isnot [string] -or $unit.id -cnotmatch '^[0-9a-f-]{36}$' -or [string]$unit.blueprint -cnotmatch ':[0-9a-f]{32}$' -or -not (Test-KmcPlanInteger $unit.level) -or -not (Test-KmcPlanInteger $unit.hp)) { throw "$What names a unit without its identity." }
        foreach ($list in @('pools','toggles','buffs','loans') + @(if ($Whole) { 'features','picks' })) { if ($unit.$list -isnot [array]) { throw "$What lacks $list of $($unit.id)." } }
        foreach ($row in $unit.pools) { if (@($row).Count -ne 2 -or -not (Test-KmcPlanInteger $row[1])) { throw "$What has a malformed pool." } }
        foreach ($row in @($unit.toggles) + @($unit.loans)) { if (@($row).Count -ne 2 -or $row[1] -isnot [bool]) { throw "$What has a malformed toggle or loan." } }
        foreach ($row in $unit.buffs) {
            if ($row -isnot [array] -or $row.Count -ne 5 -or $row[0] -isnot [string] -or $row[0] -cnotmatch ':[0-9a-f]{32}(#.+)?$' -or
                ($null -ne $row[1] -and $row[1] -isnot [string]) -or ($null -ne $row[2] -and $row[2] -isnot [string]) -or
                !(Test-KmcPlanInteger $row[3])) { throw "$What has a malformed effect." }
            if ($null -ne $row[4]) { [void](Get-KmcOwnNumber $row[4] "$What effect end") }
        }
    }
}

# Use the pinned registration list even in partial records between the full snapshots.
# Only the three casts and the two costs of answering can be timed grants of ours.
function Get-KmcOwnTimed($State, [double]$Until, [switch]$Ours) {
    $casts = @($script:KmcOwnCasts.Values | ForEach-Object { $_.buff })
    $own = $casts + $script:KmcOwnWindow + $script:KmcOwnOwed
    foreach ($unit in $State.units) { foreach ($row in $unit.buffs) {
        # All three plan casts expire inside the horizon. Do not lose an extra
        # recipient or copy under a permanent effect or foreign timer marker.
        if ($null -eq $row[4] -or [double]$row[4] -gt $Until -or (Test-KmcOwnMarker $row[0])) {
            if ($row[0] -match ':([0-9a-f]{32})(?:#|$)' -and $casts -contains $Matches[1]) {
                throw "Invalid timed cast $($row[0]) on $($unit.id)."
            }
            continue
        }
        $buff = Get-KmcOwnBlueprint $row[0]
        if ($own -cnotcontains $buff) {
            if ($script:KmcOwnProtected.ContainsKey($buff)) { throw "Unexpected timed grant $($row[0]) on $($unit.id)." }
            if ($Ours) { continue }
        }
        [pscustomobject]@{ unit = [string]$unit.id; buff = $buff; caster = [string]$row[1]; source = Get-KmcOwnBlueprint $row[2]; rank = $row[3]; end = [double]$row[4]; cast = $casts -ccontains $buff; ours = $own -ccontains $buff; key = (@([string]$unit.id) + @($row[0..3] | ForEach-Object { [string]$_ })) -join '|' } } }
}

# Compare permanent effect sources as well. Remove only the gifts whose expiry is checked separately.
function Get-KmcOwnLasting($Unit, [double]$Until, [switch]$Ended, [switch]$Whole) {
    foreach ($name in 'blueprint','level','hp','master','pet','ai') { "$name " + [string]$Unit.$name }
    foreach ($row in $Unit.pools) { "pool $($row[0]) $($row[1])" }
    foreach ($row in $Unit.toggles) { if (-not $Ended -or (Get-KmcOwnBlueprint $row[0]) -cne $script:KmcOwnToggle) { "toggle $($row[0]) $($row[1])" } }
    foreach ($row in $Unit.buffs) { if (((Test-KmcOwnMarker $row[0]) -or $null -eq $row[4] -or [double]$row[4] -gt $Until) -and (-not $Ended -or (Get-KmcOwnBlueprint $row[0]) -cne $script:KmcOwnToggleBuff)) { 'effect ' + (@($row[0],$row[1],$row[2],$row[3],$row[4] | ForEach-Object { [string]$_ }) -join '|') } }
    if (-not $Ended) { foreach ($row in $Unit.loans) { "loan $($row[0]) $($row[1])" } }
    if ($Whole) { foreach ($row in $Unit.features) { "feature $row" }; foreach ($row in $Unit.picks) { "choice $row" } }
}

function Assert-KmcOwnLines([string[]]$Before, [string[]]$After, [string]$What) {
    $a = @($Before | Sort-Object -CaseSensitive); $b = @($After | Sort-Object -CaseSensitive)
    if (($a -join "`n") -cne ($b -join "`n")) {
        $left = New-Object 'System.Collections.Generic.List[string]' (,[string[]]$a); $new = @(foreach ($line in $b) { if (-not $left.Remove($line)) { "=> $line" } })
        throw "$What`: $((@($new) + @($left | ForEach-Object { "<= $_" }) | Select-Object -First 3) -join '; ')."
    }
}
# These four alternative racial selections use the actual race suffix as
# part of the serialized asset ID. Keep the full row in every comparison.
function Test-KmcOwnRacialOrigin($Row) {
    if ($Row[1] -ne 1 -or $Row[3] -isnot [array] -or $Row[3].Count) { return $false }
    $expected = switch -CaseSensitive ($Row[0]) {
        { [string]::Equals($_, 'GiantAncestery:d9969457005644ccb06bb6ee5e618f6c', [StringComparison]::Ordinal) } { 'AlternativeRacialTraitsSelection0HumanRace:be2a58faae6f480cb2458d755548f4a00HumanRace' }
        { [string]::Equals($_, 'HeartoftheFey:4afdad55a60a4eafa598a320ddebcabf', [StringComparison]::Ordinal) } { 'AlternativeRacialTraitsSelection0HumanRace:be2a58faae6f480cb2458d755548f4a00HumanRace' }
        { [string]::Equals($_, 'FleetOfFoot:69729a2a79e640ffa238bb489d6b2eb0', [StringComparison]::Ordinal) } { 'AlternativeRacialTraitsSelection0HalflingRace:be2a58faae6f480cb2458d755548f4a00HalflingRace' }
        { [string]::Equals($_, 'FeyThoughtsBaseFeatureHalfling:e3a4d3b93a2c42d68d42c0b878abb2d3', [StringComparison]::Ordinal) } { 'AlternativeRacialTraitsSelection1HalflingRace:be2a58faae6f480cb2458d755548f4a01HalflingRace' }
        default { return $false }
    }
    return [string]::Equals($Row[2], $expected, [StringComparison]::Ordinal)
}

function Get-KmcOwnOrigins($Unit, [switch]$Returned) {
    if ($Unit.origins -isnot [array]) { throw "Missing grant sources on $($Unit.id)." }
    $facts = New-Object 'System.Collections.Generic.List[string]' (,[string[]]@($Unit.features))
    $loans = New-Object 'System.Collections.Generic.List[string]'
    if ($Returned) { foreach ($pair in $Unit.loans) { if ($pair[1]) { $loans.Add("$($pair[0]):1") } } }
    foreach ($row in $Unit.origins) {
        if ($row -isnot [array] -or $row.Count -ne 4 -or $row[0] -isnot [string] -or -not (Test-KmcPlanInteger $row[1]) -or
            ($null -ne $row[2] -and ($row[2] -isnot [string] -or ($row[2] -cnotmatch ':[0-9a-f]{32}(#.+)?$' -and !(Test-KmcOwnRacialOrigin $row)))) -or
            $row[3] -isnot [array]) { throw "Malformed grant source on $($Unit.id)." }
        $key = "$($row[0]):$($row[1])"
        if (-not $facts.Remove($key)) { throw "Unmatched grant source for $key on $($Unit.id)." }
        foreach ($link in $row[3]) {
            if ($link -isnot [array] -or $link.Count -ne 2 -or $link[0] -isnot [string] -or $link[1] -isnot [bool] -or -not $link[1] -or
                @($Unit.toggles | Where-Object { $_[0] -ceq $link[0] }).Count -ne 1) { throw "Stale grant link for $key on $($Unit.id)." }
        }
        if (-not $loans.Remove($key)) { ConvertTo-Json -InputObject $row -Depth 5 -Compress }
    }
    if ($facts.Count -or $loans.Count) { throw "Missing grant source on $($Unit.id)." }
}

function Assert-KmcOwnOrigins($Before, $After, [string]$What, [switch]$Returned) {
    Assert-KmcOwnLines @(Get-KmcOwnOrigins $Before -Returned:$Returned) @(Get-KmcOwnOrigins $After) "$What changes grant sources on $($Before.id)"
}

function Assert-KmcOwnLasting($Before, $After, [double]$Until, [string]$What, [switch]$Ended, [switch]$Whole) {
    Assert-KmcOwnLines @($Before.units | ForEach-Object { [string]$_.id }) @($After.units | ForEach-Object { [string]$_.id }) "$What has other units"
    foreach ($unit in $Before.units) {
        $other = Get-KmcOwnUnit $After ([string]$unit.id) $What
        Assert-KmcOwnLines @(Get-KmcOwnLasting $unit $Until -Ended:$Ended -Whole:$Whole) @(Get-KmcOwnLasting $other $Until -Ended:$Ended -Whole:$Whole) "$What changes $($unit.id)"
        if ($Whole) { Assert-KmcOwnOrigins $unit $other $What }
    }
}

# Two records between which none of ours ends: the same things, the same effects and the same ends. A short effect of the game's own may end.
function Assert-KmcOwnSame($Before, $After, [double]$Until, [string]$What, [switch]$Whole) {
    Assert-KmcOwnLasting $Before $After $Until $What -Whole:$Whole
    if ([double]$After.gameSeconds -lt [double]$Before.gameSeconds - 0.001) { throw "$What runs backwards." }
    $a = @(Get-KmcOwnTimed $Before $Until | Where-Object { $_.ours -or $_.end -gt [double]$After.gameSeconds } | Sort-Object key, end); $b = @(Get-KmcOwnTimed $After $Until | Sort-Object key, end)
    foreach ($row in $a) { if (@($b | Where-Object { $_.key -ceq $row.key }).Count -eq 0) { throw "$What loses the effect $($row.key)." } }
    foreach ($row in $b) { if (@($a | Where-Object { $_.key -ceq $row.key }).Count -eq 0) { throw "$What gains the effect $($row.key)." } }
    if ($a.Count -ne $b.Count) { throw "$What has $($b.Count) timed effects, not $($a.Count)." }
    # Both snapshots expose the unrounded native end. Only the event writer
    # projects to milliseconds. Keep the existing tolerance for unrelated timers.
    for ($i = 0; $i -lt $a.Count; $i++) {
        $delta = [Math]::Abs($a[$i].end - $b[$i].end)
        if (($a[$i].cast -and $delta -ne 0) -or $delta -gt 0.002) {
            throw "$What ends $($a[$i].key) at $($b[$i].end), not $($a[$i].end)."
        }
    }
}

# One unit's gifts, as they have to stand beside its effects at this moment: one reaction for a ward, its own effect exactly while it is on; one
# loan for a share, and the lent feat present.
function Assert-KmcOwnGifts($Unit, [string]$What, [switch]$Whole) {
    $held = @(foreach ($row in $Unit.buffs) { Get-KmcOwnBlueprint $row[0] }); $wards = @($held | Where-Object { $_ -ceq $script:KmcOwnWard }).Count; $shares = @($held | Where-Object { $_ -ceq $script:KmcOwnShare }).Count
    $reaction = @(Get-KmcOwnReaction $Unit); $applied = @($held | Where-Object { $_ -ceq $script:KmcOwnToggleBuff }).Count
    if ($reaction.Count -ne [int]($wards -gt 0) -or $applied -ne [int]($reaction.Count -eq 1 -and $reaction[0])) { throw "$What`: $($Unit.id) holds $wards ward(s), $($reaction.Count) reaction(s) and $applied applied reaction effect(s)." }
    if (@($Unit.loans).Count -ne $shares) { throw "$What`: $($Unit.id) holds $shares share(s) and $(@($Unit.loans).Count) loan(s)." }
    if ($Whole) { foreach ($row in $Unit.loans) { if (@($Unit.features | Where-Object { [string]$_ -ceq "$($row[0]):1" }).Count -ne 1) { throw "$What`: $($Unit.id) does not hold the feat $($row[0]) once beside its loan." } } }
}

# Every kind of effect the plan cast, from its own ability, by one caster, once on a unit; and the reaction on for one ally, off for the others.
function Assert-KmcOwnMix($State, [double]$Until, [string]$What) {
    $timed = @(Get-KmcOwnTimed $State $Until -Ours)
    if (@($timed | Where-Object { $_.buff -cin $script:KmcOwnWindow, $script:KmcOwnOwed }).Count) { throw "$What already owes an immediate action." }
    foreach ($kind in $script:KmcOwnCasts.Keys) {
        $cast = $script:KmcOwnCasts[$kind]; $rows = @($timed | Where-Object { $_.buff -ceq $cast.buff }); if ($rows.Count -eq 0) { throw "$What shows no $kind." }
        if (@($rows | ForEach-Object { $_.unit } | Select-Object -Unique).Count -ne $rows.Count) { throw "$What holds one effect twice." }
        if (@($rows | ForEach-Object { $_.caster } | Select-Object -Unique).Count -ne 1 -or @($rows | Where-Object { $_.source -cne $cast.source -or $_.rank -ne 1 }).Count) { throw "$What shows a $kind of another source, caster or rank." }
    }
    foreach ($row in $timed) { if ($row.end -le [double]$State.gameSeconds) { throw "$What holds an effect past its end." } }
    $choices = @($State.units | ForEach-Object { Get-KmcOwnReaction $_ }); $on = @($choices | Where-Object { $_ }).Count; $off = @($choices | Where-Object { -not $_ }).Count
    if ($on -ne 1 -or $off -eq 0) { throw "$What shows the ward's reaction on for $on and off for $off units, not on for one and off for the others." }
    foreach ($unit in $State.units) { Assert-KmcOwnGifts $unit $What -Whole }
}

# The one mounted pair: this pair and no other, each the other's companion, and whether the rider is where his mount is.
function Test-KmcOwnPairIdentity($Pair) {
    return $Pair -is [pscustomobject] -and $Pair.rider -is [string] -and ![string]::IsNullOrWhiteSpace($Pair.rider) -and
        $Pair.mount -is [string] -and ![string]::IsNullOrWhiteSpace($Pair.mount) -and $Pair.mount -cne $Pair.rider -and
        $Pair.id -is [string] -and $Pair.id -cmatch '^[0-9a-f]{32}\z' -and $Pair.id -cne ('0'*32) -and
        (Test-KmcPlanInteger $Pair.generation) -and $Pair.generation -gt 0
}

function Assert-KmcOwnPair($State, [string]$What, $Pair, [switch]$Seated) {
    $pairs = @($State.pairs); if ($State.pairs -isnot [array] -or $pairs.Count -ne 1 -or $pairs[0].state -isnot [string] -or $pairs[0].state -cne 'Mounted') { throw "$What does not hold its one mounted pair." }; $one = $pairs[0]
    if (!(Test-KmcOwnPairIdentity $one) -or !(Test-KmcOwnPairIdentity $Pair)) { throw "$What holds another pair with malformed identity." }
    foreach ($field in 'rider','mount','id','generation') { if ([string]$one.$field -ceq '' -or [string]$one.$field -cne [string]$Pair.$field) { throw "$What holds another pair: its $field is $($one.$field), not $($Pair.$field)." } }
    if ((Get-KmcOwnUnit $State ([string]$one.rider) $What).pet -cne $one.mount -or (Get-KmcOwnUnit $State ([string]$one.mount) $What).master -cne $one.rider) { throw "$What mounts a rider on another's companion." }
    $gap = 0.0; foreach ($i in 0,1,2) { $gap += [Math]::Pow((Get-KmcOwnNumber $one.riderAt[$i] "$What rider's place") - (Get-KmcOwnNumber $one.mountAt[$i] "$What mount's place"), 2) }; $gap = [Math]::Sqrt($gap)
    if ($Seated -and ($one.seated -isnot [bool] -or !$one.seated -or $gap -gt 3)) { throw "$What shows the rider off his saddle (seated $($one.seated), $([Math]::Round($gap, 2)) m)." }
    return $gap
}

# What a later record may hold: none of ours that is new or has another end, each that is there before its end, and exactly the gifts of those
# that are there. Whether an end is late is judged by the mode's own clock.
function Assert-KmcOwnRoster($State, $First, [double]$Until, [string]$What, [switch]$Whole) {
    $now = @(Get-KmcOwnTimed $State $Until -Ours); $had = @(Get-KmcOwnTimed $First $Until -Ours); $at = [double]$State.gameSeconds
    foreach ($row in $now) {
        $slack = if ($row.cast) { 0.0 } else { 0.002 }
        if (@($had | Where-Object { $_.key -ceq $row.key -and [Math]::Abs($_.end - $row.end) -le $slack }).Count -ne 1) {
            throw "$What holds $($row.key) until $($row.end), which the first record did not."
        }
    }
    if (@($now | ForEach-Object { $_.key } | Select-Object -Unique).Count -ne $now.Count) { throw "$What holds one effect twice." }
    foreach ($row in $had) { if ($at -lt $row.end - 0.002 -and @($now | Where-Object { $_.key -ceq $row.key }).Count -ne 1) { throw "$What lacks $($row.key), which ends at $($row.end), at $at." } }
    foreach ($unit in $State.units) {
        Assert-KmcOwnGifts $unit $What -Whole:$Whole; $before = Get-KmcOwnUnit $First ([string]$unit.id) 'the first record'; $a = @(Get-KmcOwnReaction $unit); $b = @(Get-KmcOwnReaction $before)
        if ($a.Count -and ($b.Count -ne 1 -or $a[0] -ne $b[0])) { throw "$What changes the ward's reaction of $($unit.id)." }
        if (@($unit.loans).Count) { Assert-KmcOwnLines @($before.loans | ForEach-Object { $_ -join ' ' }) @($unit.loans | ForEach-Object { $_ -join ' ' }) "$What changes the loan of $($unit.id)" }
    }
    Assert-KmcOwnLasting $First $State $Until $What -Ended
}

# At the end: each lent feat the share had brought is gone, each feat the unit owns itself is still there, and no other feature or choice changed.
function Assert-KmcOwnReturned($First, $Final) {
    foreach ($unit in $First.units) {
        $left = New-Object 'System.Collections.Generic.List[string]' (,[string[]]@($unit.features)); foreach ($row in $unit.loans) { if ($row[1]) { if (-not $left.Remove("$($row[0]):1")) { throw "The first record lends $($unit.id) a feat it does not hold." } } }
        $end = Get-KmcOwnUnit $Final ([string]$unit.id) 'the final record'; Assert-KmcOwnLines @($left | ForEach-Object { "feature $_" }) @($end.features | ForEach-Object { "feature $_" }) -What "The features of $($unit.id) are not its own at the end"; Assert-KmcOwnLines @($unit.picks) @($end.picks) "The choices of $($unit.id) changed"
        Assert-KmcOwnOrigins $unit $end 'the end' -Returned
    }
}

# The ends of the casts, unit by unit, far enough apart for the order in which native takes them.
function Assert-KmcOwnSpaced($State, [double]$Until, [string]$What) {
    foreach ($group in @(Get-KmcOwnTimed $State $Until -Ours | Group-Object unit)) { $ends = @($group.Group | ForEach-Object { $_.end } | Sort-Object)
        for ($i = 1; $i -lt $ends.Count; $i++) { if ($ends[$i] - $ends[$i - 1] -lt $script:KmcOwnSpacing) { throw "$What holds two effects on $($group.Name) that end within one round ($($ends[$i - 1]) and $($ends[$i]))." } } }
}

function Get-KmcOwnGone($Before, $After, [double]$Until) { $keys = @(Get-KmcOwnTimed $After $Until -Ours | ForEach-Object { $_.key }); return @(Get-KmcOwnTimed $Before $Until -Ours | Where-Object { $keys -cnotcontains $_.key }) }

# In real time each change is recorded on the frame it happens, beside the moment just before it.
function Assert-KmcOwnExpiries($Rows, $Calm, $First, $Final, $Pair, [double]$Until) {
    $rows = @($Rows); if ($Rows -isnot [array] -or $rows.Count -eq 0) { throw 'No end of an effect is recorded.' }
    if ($Calm -isnot [array] -or @($Calm).Count -ne $rows.Count -or @(@($Calm) | Where-Object { $_ -isnot [bool] -or !$_ }).Count) { throw 'An effect ended in combat.' }
    $last = $First; $number = 0
    $gone = New-Object 'System.Collections.Generic.HashSet[string]'
    if (!(Test-KmcPlanInteger $First.frame) -or !(Test-KmcPlanInteger $Final.frame)) { throw 'Missing frame in expiry sequence.' }
    foreach ($row in $rows) {
        $number++; $what = "end $number"; $state = @($row.world); if ($row.world -isnot [array] -or $state.Count -ne 1) { throw "$what holds no single record." }; $state = $state[0]
        if (!(Test-KmcPlanInteger $row.frame) -or !(Test-KmcPlanInteger $row.previousFrame) -or !(Test-KmcPlanInteger $state.frame) -or
            $row.frame -le $last.frame -or $state.frame -ne $row.frame -or $row.previousFrame -ne $row.frame - 1 -or
            (Get-KmcOwnNumber $row.previousGameSeconds "$what previous time") -lt [double]$last.gameSeconds -or
            (Get-KmcOwnNumber $row.gameSeconds "$what time") -lt [double]$row.previousGameSeconds -or
            (Get-KmcOwnNumber $state.gameSeconds "$what time") -lt [double]$last.gameSeconds) { throw "Invalid expiry sequence at $what." }
        Assert-KmcOwnRecord $state $what -Calm
        if ([Math]::Abs([double]$state.gameSeconds - (Get-KmcOwnNumber $row.gameSeconds "$what time")) -gt 0.002) { throw "$what is recorded at another time." }
        Assert-KmcOwnRoster $state $First $Until $what
        foreach ($effect in @(Get-KmcOwnGone $last $state $Until)) { [void]$gone.Add($effect.key); Assert-KmcTacticianLag $row.gameSeconds $effect.end "$what ($($effect.key))"; Assert-KmcTacticianBracket $script:KmcPartyRecord $row $effect.end "$what ($($effect.key))" }
        foreach ($effect in @(Get-KmcOwnTimed $state $Until -Ours)) { if ($gone.Contains($effect.key)) { throw "$what still holds a previously expired $($effect.key)." }; if ([double]$state.gameSeconds -gt $effect.end + $script:KmcTacticianTickSeconds + $script:KmcTacticianClockSlack) { throw "$what still holds $($effect.key), which ended at $($effect.end)." } }
        [void](Assert-KmcOwnPair $state $what $Pair -Seated); $last = $state
    }
    if (@(Get-KmcOwnTimed $last $Until -Ours).Count) { throw 'The record stops before the last effect has ended.' }
    if ($Final.frame -lt $last.frame -or [double]$Final.gameSeconds -lt [double]$last.gameSeconds) { throw 'The final record precedes the last end.' }
}

# Turn by turn. Native ends an effect in a turn of its holder or its caster that starts at or after its end, and in no other, and the ends are
# too far apart to wait for each other. The record has
# every turn (the same units in the same order in every round, no round left out), so each end is bound to the first such turn.
function Assert-KmcOwnRounds($Rows, $Mode, $First, $Final, $Pair, [double]$Until, $LastQuiet) {
    $rows = @($Rows); $m = @($Mode)
    if ($Mode -isnot [array] -or $m.Count -ne 4 -or $m[0] -isnot [bool] -or $m[1] -isnot [bool] -or
        $m[2] -isnot [bool] -or $m[3] -isnot [bool] -or !$m[1] -or !$m[2] -or !$m[3]) {
        throw 'The turn-based and automatic-End preferences were not set and restored exactly.'
    }
    if ($rows.Count -lt 2) { throw 'The turn-based run recorded fewer than two turns.' }
    # This fixture starts a new fight. A partial first round is observable,
    # but silently losing the entire round would move the start of the proof.
    if ($rows[0].turn.round -ne 1) { throw 'Missing opening round of the fresh fight.' }
    $openingState = $rows[0].state
    if (!(Test-KmcPlanInteger $LastQuiet.frame) -or !(Test-KmcPlanInteger $openingState.frame) -or
        $openingState.frame -lt $LastQuiet.frame -or
        (Get-KmcOwnNumber $openingState.gameSeconds 'opening turn') -lt (Get-KmcOwnNumber $LastQuiet.gameSeconds 'last quiet record')) {
        throw 'The first combat sample predates the last quiet record.'
    }
    $ids = @($First.units | ForEach-Object { [string]$_.id }); $next = @{}; $seen = @{}; $before = $null
    # SortedUnits includes the mounted partner outside the UI tracker. The pair has only the rider's turn.
    $due = @($ids | Where-Object { $_ -cne [string]$Pair.mount } | Sort-Object)
    foreach ($row in $rows) {
        $what = "round $($row.turn.round), turn of $($row.turn.unit)"; Assert-KmcOwnRecord $row.state $what -Turns
        if ($row.turn.unit -isnot [string] -or $row.turn.turnBased -isnot [bool] -or !$row.turn.turnBased -or -not (Test-KmcPlanInteger $row.turn.round) -or $ids -cnotcontains [string]$row.turn.unit -or -not (Test-KmcPlanInteger $row.turn.token) -or $row.turn.token -eq 0) { throw "$what is no turn of an observed unit." }
        Assert-KmcOwnLines $ids $row.state.roster "$what shows another combat roster"
        if ($row.turn.unit -ceq $Pair.mount) { throw "$what gives the ridden mount an independent turn." }
        $one = "$($row.turn.round)/$($row.turn.unit)"; if ($seen.ContainsKey($one)) { throw "A unit has two recorded turns in one round ($one)." }; $seen[$one] = $true
        if ($null -ne $before) {
            if ($row.turn.round -lt $before.turn.round -or [double]$row.state.gameSeconds -lt [double]$before.state.gameSeconds -or [double]$row.state.turnStart -lt [double]$before.state.turnStart -or $row.turn.token -eq $before.turn.token) { throw "$what is not the next turn of turn-based combat." }
            if ($row.turn.round -gt $before.turn.round + 1 -or [double]$row.state.turnStart - [double]$before.state.turnStart -gt 6.001) { throw "$what leaves out a round." }
            # The first round may begin with whoever was ready; from the second on everybody follows the same one.
            if ($before.turn.round -gt $rows[0].turn.round) { $follows = "$($row.turn.unit)/$($row.turn.round - $before.turn.round)"; if (-not $next.ContainsKey([string]$before.turn.unit)) { $next[[string]$before.turn.unit] = $follows } elseif ($next[[string]$before.turn.unit] -cne $follows) { throw "$what leaves out or adds a turn." } }
        }
        $before = $row
    }
    # Every whole round holds a turn of each of them.
    for ($round = $rows[0].turn.round + 1; $round -lt $rows[-1].turn.round; $round++) { $had = @($rows | Where-Object { $_.turn.round -eq $round } | ForEach-Object { [string]$_.turn.unit } | Sort-Object); if (($had -join ',') -cne ($due -join ',')) { throw "Round $round has no turn of $(@($due | Where-Object { $had -cnotcontains $_ }) -join ', ')." } }
    if ($rows[-1].turn.round -lt $rows[0].turn.round + 2) { throw 'The turn-based run never passed two rounds.' }
    # Native may already be partway through the opening round. Its observed tail
    # must still be contiguous, in the order seen in the first complete round.
    $opening = @($rows | Where-Object { $_.turn.round -eq $rows[0].turn.round } | ForEach-Object { $_.turn.unit })
    $cycle = @($rows | Where-Object { $_.turn.round -eq $rows[0].turn.round + 1 } | ForEach-Object { $_.turn.unit })
    if ($opening.Count -gt $cycle.Count -or ($opening -join ',') -cne (($cycle | Select-Object -Last $opening.Count) -join ',')) {
        throw 'The opening round leaves out or adds a turn.'
    }
    if ($before.turn.unit -ceq $Pair.rider) { throw 'The final turn must be outside the mounted pair.' }
    Assert-KmcOwnRecord $Final 'the final record' -Whole -Turns; Assert-KmcOwnSpaced $First $Until 'the first record'
    Assert-KmcOwnLines $ids $Final.roster 'The final record shows another combat roster'
    # This observer stops before advancing. The last turn and the final sample both read
    # the native turn start in full seconds. Never assign an unobserved turn.
    if ($null -eq $Final.PSObject.Properties['turn']) { throw 'Missing final turn.' }
    $terminal = $Final.turn
    if ($terminal -is [array] -or $terminal -isnot [pscustomobject] -or $terminal.turnBased -isnot [bool] -or !$terminal.turnBased -or
        $terminal.unit -isnot [string] -or $terminal.unit -cne $before.turn.unit -or
        !(Test-KmcPlanInteger $terminal.round) -or $terminal.round -ne $before.turn.round -or
        !(Test-KmcPlanInteger $terminal.token) -or $terminal.token -ne $before.turn.token -or
        !(Test-KmcPlanInteger $Final.frame) -or !(Test-KmcPlanInteger $before.state.frame) -or $Final.frame -lt $before.state.frame -or
        [double]$Final.gameSeconds -lt [double]$before.state.gameSeconds -or [double]$Final.turnStart -ne [double]$before.state.turnStart) {
        throw 'The final record is not of the last observed turn.'
    }
    $closing = @($rows | Where-Object { $_.turn.round -eq $terminal.round } | ForEach-Object { $_.turn.unit })
    if (($closing -join ',') -cne (($cycle | Select-Object -First $closing.Count) -join ',')) {
        throw 'The closing round leaves out or adds a turn.'
    }
    # A change is seen in the record of the turn that made it, or, when that record was taken first, in the next one.
    $states = @($rows | ForEach-Object { $_.state }) + @($Final); $turns = @($rows | ForEach-Object { [string]$_.turn.unit }) + @($terminal.unit)
    $may = {
        param($Effect, [int]$At)
        $who = @($Effect.unit, $Effect.caster)
        if ($who -ccontains $Pair.mount) { $who += [string]$Pair.rider }
        $who -ccontains $turns[$At] -and [double]$states[$At].turnStart -ge $Effect.end
    }
    for ($i = 0; $i -lt $states.Count; $i++) { $what = "turn $($i + 1), of $($turns[$i])"; Assert-KmcOwnRoster $states[$i] $First $Until $what; [void](Assert-KmcOwnPair $states[$i] $what $Pair) }
    foreach ($effect in @(Get-KmcOwnTimed $First $Until -Ours)) {
        $gone = -1; for ($i = 0; $i -lt $states.Count; $i++) { $there = @(Get-KmcOwnTimed $states[$i] $Until -Ours | Where-Object { $_.key -ceq $effect.key }).Count -eq 1; if ($gone -lt 0 -and -not $there) { $gone = $i } elseif ($gone -ge 0 -and $there) { throw "$($effect.key) comes back on turn $($i + 1)." } }
        if ($gone -lt 0) { throw "The run stops before $($effect.key) has ended." }
        if (-not (& $may $effect $gone) -and ($gone -eq 0 -or -not (& $may $effect ($gone - 1)))) { throw "$($effect.key) ends in the turn of $($turns[$gone]) that starts at $($states[$gone].turnStart), not in one of its holder or caster after $($effect.end)." }
        for ($i = 0; $i -lt $gone - 1; $i++) { if (& $may $effect $i) { throw "$($effect.key) outlived the turn of $($turns[$i]) that started at $($states[$i].turnStart), after its end at $($effect.end)." } }
    }
}

# Only the new disposable foundation was created with Tactician. The older
# Sword predates the feature and remains a negative control.
function Assert-KmcOwnFoundationChoice($Row, $Request, [string]$What) {
    if ($Row.picks -isnot [array]) { throw "$What lacks the foundation picks." }
    $selection = '0067e86b72d5971a30deeedbd6229b4e'
    $picks = @($Row.picks | Where-Object { [string]$_ -clike "*:$selection/*" -or [string]$_ -clike 'CavalierTacticianSelection:*' })
    if (!(Test-KmcOwnMinimal $Request.runId)) {
        if ($picks.Count) { throw "$What shows a Tactician choice of the foundation's owner, who never made one." }
        return
    }
    $inputSave = $Request.cavalierCold
    foreach ($identity in $Request.runId,$Row.id,$Row.pet,$inputSave.ownerId,$inputSave.petId,$inputSave.producerRunId,$inputSave.manual.sha256) {
        if ($identity -isnot [string]) { throw "$What has an ambiguous minimal owner or horse." }
    }
    if (!(Test-KmcOwnWriter $Request.runId) -or !(Test-KmcPlanFoundation $Request.runId $inputSave.producerRunId $inputSave.manual.sha256) -or
        $inputSave.ownerId -cne '377f3bb9-e8c9-4631-906e-0623822b06a7' -or $inputSave.petId -cne '4d5ec21a-2c23-40ea-86cf-ab0509a26582' -or
        $Row.id -cne $inputSave.ownerId -or $Row.pet -cne $inputSave.petId) { throw "$What has a different minimal owner or horse." }
    $feat = '992fd59da1783de49b135ad89142c6d7'
    if ($picks.Count -ne 1 -or $picks[0] -isnot [string] -or $picks[0] -cne "${script:KmcOwnTandem}1/CoordinatedDefense:$feat" -or
        @($Row.picks | Where-Object { [string]$_ -clike "*:$feat" }).Count -ne 1) { throw "$What needs the owner's one Coordinated Defense pick at level one." }
    $facts = @($Row.features | Where-Object { [string]$_ -clike "*:${feat}:*" })
    $sources = @()
    foreach ($entry in $Row.origins) { if ([string]$entry[0] -clike "*:$feat") { $sources += ,$entry } }
    if ($facts.Count -ne 1 -or $facts[0] -isnot [string] -or $facts[0] -cne "CoordinatedDefense:${feat}:1" -or $sources.Count -ne 1 -or
        $sources[0][0] -cne "CoordinatedDefense:$feat" -or !(Test-KmcPlanInteger $sources[0][1]) -or $sources[0][1] -ne 1 -or
        $sources[0][2] -isnot [string] -or $sources[0][2] -cnotmatch '^[^:]+:61b188a84459c0b2da215abe64d116bf$' -or
        $sources[0][3] -isnot [array] -or $sources[0][3].Count) { throw "$What has a missing, duplicate or foreign Coordinated Defense grant." }
}

# CavalierPlanTrace records an event to the nearest millisecond. The save
# records the raw EndTime.TotalSeconds. Compare at the trace precision once,
# without rounding the two representations independently to centiseconds.
function Get-KmcOwnCastEnd($End, [switch]$Event) {
    $seconds = Get-KmcOwnNumber $End 'Cast expiry'
    if ([double]::IsNaN($seconds) -or [double]::IsInfinity($seconds)) { throw 'Nonfinite cast expiry.' }
    $trace = [Math]::Round($seconds, 3)
    if ($Event -and $seconds -ne $trace) { throw 'Cast expiry exceeds trace precision.' }
    return $trace.ToString('R', [Globalization.CultureInfo]::InvariantCulture)
}

# The save run's records against the casts that made them and the sheets of the hires: who got what, from whom, from which ability, until when.
function Assert-KmcOwnBaseline($State, $Run, [double]$Until, [string]$What, $Request) {
    $name = { param([string]$Id) [string](@(Get-KmcPlanNames $Run.units | Where-Object { $Run.units.$_.id -ceq $Id })[0]) }; $expected = @()
    foreach ($kind in $script:KmcOwnCasts.Keys) {
        $cast = $script:KmcOwnCasts[$kind]; $given = @($Run.events | Where-Object { $_.k -ceq 'buff+' -and (Get-KmcOwnBlueprint $_.buff) -ceq $cast.buff }); $acts = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and (Get-KmcOwnBlueprint $_.ability) -ceq $cast.source })
        if ($acts.Count -ne 1 -or $acts[0].step -cne $cast.step -or $acts[0].unit -cne $cast.caster -or $acts[0].result -cne 'Success') { throw "$kind was not cast exactly once, in its own step, by $($cast.caster)." }
        if ($given.Count -eq 0 -or @($given | Where-Object { $_.step -cne $cast.step -or $_.caster -cne $cast.caster -or (Get-KmcOwnBlueprint $_.source) -cne $cast.source }).Count -or @($given | ForEach-Object { $_.unit } | Select-Object -Unique).Count -ne $given.Count) { throw "$kind was not given once to each recipient by its own cast." }
        $expected += @($given | ForEach-Object { "$($_.unit) $($cast.buff) $($cast.caster) $($cast.source) 1 $(Get-KmcOwnCastEnd $_.end -Event)" })
    }
    $all = @(Get-KmcOwnTimed $State $Until -Ours); Assert-KmcOwnLines $expected @($all | ForEach-Object { "$(& $name $_.unit) $($_.buff) $(& $name $_.caster) $($_.source) $($_.rank) $(Get-KmcOwnCastEnd $_.end)" }) "$What does not hold what the casts gave"; Assert-KmcOwnSpaced $State $Until $What
    foreach ($who in 'rider','second','owner') {
        $row = Get-KmcOwnUnit $State ([string]$Run.units.$who.id) $What; $mate = Get-KmcOwnUnit $State ([string]$Run.units.($who + 'Mount').id) $What; $level = if ($who -ceq 'owner') { 1 } else { [int]$Run.actors.$who.sheet.level }
        if ($row.level -ne $level -or ($who -cne 'owner' -and $level -ne [int]$Run.plan.actors.$who.level)) { throw "$What shows $who at level $($row.level), not $level." }
        if ($row.pet -cne $mate.id -or $mate.master -cne $row.id -or $mate.level -lt 1) { throw "$What gives $who another companion." }
        if ($who -ceq 'owner') { Assert-KmcOwnFoundationChoice $row $Request $What } else {
            # The hires chose one on level 1 and, as Greater Tactician, another on level 9, and no more: the same as the builder recorded, each feat theirs once.
            $built = @($Run.actors.$who.levels | ForEach-Object { $at = [string](Get-KmcPlanField $_ 'nextLevel'); @(Get-KmcPlanField $_ 'choices') | Where-Object { [string]$_ -clike 'CavalierTacticianSelection=*' } | ForEach-Object { "$at/" + ([string]$_).Substring(27) } })
            $made = @($row.picks | Where-Object { [string]$_ -clike "$script:KmcOwnTandem*" } | ForEach-Object { $cut = ([string]$_).Substring($script:KmcOwnTandem.Length); $cut.Substring(0, $cut.LastIndexOf(':')) })
            if ((@($built | ForEach-Object { $_.Split('/')[0] }) -join ',') -cne $(if ($level -ge 9) { '1,9' } else { '1' }) -or (@($made | Sort-Object) -join ',') -cne (@($built | Sort-Object) -join ',')) { throw "$What shows the Tactician choices $($made -join ', ') of $who, who was built with $($built -join ', ')." }
            foreach ($feat in @($row.picks | Where-Object { [string]$_ -clike "$script:KmcOwnTandem*" } | ForEach-Object { ([string]$_).Split('/')[2] })) { if (@($row.features | Where-Object { [string]$_ -ceq "${feat}:1" }).Count -ne 1 -or @($Run.actors.$who.sheet.features | Where-Object { [string]$_ -ceq "${feat}:1" }).Count -ne 1) { throw "$What does not show $who with the feat $feat that he chose, once." } }
        }
        # The companion is the kind the hire was built with, by its own blueprint, in the record as in the plan.
        $kind = if ($who -ceq 'owner') { 'Horse' } else { [string]$Run.plan.actors.$who.mount }
        if ((Get-KmcOwnBlueprint $mate.blueprint) -cne $script:KmcOwnMounts[$kind] -or (Get-KmcOwnBlueprint $Run.units.($who + 'Mount').blueprint) -cne $script:KmcOwnMounts[$kind]) { throw "$What gives $who a companion of another kind than his $kind ($($mate.blueprint))." }
    }
    $chosen = [string]$Run.plan.actors.rider.choices.'1'.'Tactician.Selection'; if (@((Get-KmcOwnUnit $State ([string]$Run.units.rider.id) $What).picks | Where-Object { [string]$_ -clike "${script:KmcOwnTandem}1/*" -and (Get-KmcOwnBlueprint $_) -ceq $chosen }).Count -ne 1 -or $chosen -cne $script:KmcOwnLent) { throw "$What shows another Tactician choice of the rider than the plan's." }
    foreach ($unit in $State.units) {
        if ([string]$unit.id -cnotin @([string]$Run.units.rider.id, [string]$Run.units.second.id, [string]$Run.units.owner.id) -and @($unit.picks | Where-Object { [string]$_ -clike "$script:KmcOwnTandem*" }).Count) { throw "$What shows a Tactician choice of $(& $name $unit.id), who has none." }
        if (@($unit.features | Where-Object { [string]$_ -clike "*:$($script:KmcOwnDogSize):*" }).Count -and (Get-KmcOwnBlueprint $unit.blueprint) -cne $script:KmcOwnMounts.RidingDog) { throw "$What shows the Riding Dog's size on $(& $name $unit.id)." }
        # A share brings the feat only where nobody had it: an ally who chose it himself keeps his own.
        foreach ($row in $unit.loans) { if ((Get-KmcOwnBlueprint $row[0]) -cne $chosen) { throw "$What lends another feat than the rider's." }; $owned = @($unit.picks | Where-Object { (Get-KmcOwnBlueprint $_) -ceq $chosen }).Count -gt 0; if ($row[1] -eq $owned) { throw "$What mistakes whose feat $($unit.id) has (its own $owned, brought by the share $($row[1]))." } }
    }
}

# The plan's save step, called by the generic plan reader for every plan: without a declared save there is no trace of one.
# A dismounted level-one Lion was rebuilt on the writer. Read the actual
# descriptor, native AddPet, active claim and surviving world entity anew.
# The first loaded frame may precede the seating transition.
function Get-KmcLionSavedPair($Mounted) {
    # PlanMount records D. OwnPairs records N. Preserve the raw step.
    $key = [guid]::Empty
    if ($Mounted.id -isnot [string] -or $Mounted.id -cnotmatch '^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$' -or
        ![guid]::TryParseExact($Mounted.id,'D',[ref]$key) -or $key -eq [guid]::Empty -or
        !(Test-KmcPlanInteger $Mounted.generation) -or $Mounted.generation -lt 1) { throw 'Invalid second mount identity.' }
    return [pscustomobject]@{ id=$key.ToString('N'); generation=$Mounted.generation; rider=$Mounted.rider; mount=$Mounted.mount }
}

function Assert-KmcLionGrant($Unit, [string]$Fact, $Source, $Sheet = $null) {
    $guid = Get-KmcOwnBlueprint $Fact
    foreach ($row in $Unit,$Sheet) {
        if ($null -eq $row) { continue }
        $found = @($row.features | Where-Object { $_ -like "*:${guid}:*" })
        if ($row.features -isnot [array] -or $found.Count -ne 1 -or $found[0] -isnot [string] -or $found[0] -cne "${Fact}:1") {
            throw "Wrong Lion rank or multiplicity for $Fact."
        }
    }
    $sources = @(foreach ($entry in $Unit.origins) { if ($entry[0] -like "*:$guid") { ,$entry } })
    if ($Unit.origins -isnot [array] -or $sources.Count -ne 1 -or $sources[0] -isnot [array] -or $sources[0].Count -ne 4 -or
        $sources[0][0] -isnot [string] -or $sources[0][0] -cne $Fact -or
        !(Test-KmcPlanInteger $sources[0][1]) -or $sources[0][1] -ne 1 -or
        ![object]::Equals($Source,$sources[0][2]) -or
        $sources[0][3] -isnot [array] -or $sources[0][3].Count) { throw "Wrong Lion grant source for $Fact." }
}

# The minimal campaign has two 2-HD Horses with no copied benefit. Its
# older 5-HD Horse has the feature from AnimalProgression, never the bond.
# Require both controls so a missing claim alone cannot select this profile.
function Assert-KmcLionStockBenefits($State,$Rider,$Horse,$Sheet,$Controls) {
    $mount = 'CavalierMountSelection:ae01aac3ed65d90e7acc46b66356e0cd'
    $lion = 'CavalierOrderLionProgression:9f37dea49684ec447b506bb8cff9749b'
    $benefit = 'ShareFavoredEnemyPet:cd7b831693c0f3947b019321c0510915'
    $horses = @($State.units | Where-Object { (Get-KmcOwnBlueprint $_.blueprint) -ceq '4016c7db400ab721ff125aef9e65e202' })
    $older = @($horses | Where-Object { (Test-KmcPlanInteger $_.level) -and $_.level -eq 5 })
    $other = @($horses | Where-Object { (Test-KmcPlanInteger $_.level) -and $_.level -eq 2 -and $_.id -cne $Horse.id })
    if ($horses.Count -ne 3 -or $older.Count -ne 1 -or $other.Count -ne 1 -or
        $older[0].master -isnot [string] -or $other[0].master -isnot [string]) { throw 'Wrong minimal Lion control horses.' }
    $senior = Get-KmcOwnUnit $State $older[0].master 'older Lion'
    $sword = Get-KmcOwnUnit $State $other[0].master 'foundation Sword'
    if ($null -ne $Controls) {
        $named = @{ rider=$senior; riderMount=$older[0]; owner=$sword; ownerMount=$other[0] }
        foreach ($key in $named.Keys) {
            if ($Controls.$key.id -isnot [string] -or !$Controls.$key.id -or
                ![object]::Equals($named[$key].id,$Controls.$key.id)) { throw 'Wrong minimal Lion control identities.' }
        }
    }
    if ($senior.pet -isnot [string] -or $sword.pet -isnot [string] -or
        !(Test-KmcPlanInteger $senior.level) -or !(Test-KmcPlanInteger $sword.level) -or
        $senior.level -ne 5 -or $senior.pet -cne $older[0].id -or $sword.level -ne 1 -or $sword.pet -cne $other[0].id) {
        throw 'Wrong minimal Lion control riders.'
    }
    Assert-KmcLionGrant $Rider $mount $lion $Sheet
    Assert-KmcLionGrant $senior $mount $lion
    Assert-KmcLionGrant $sword $mount 'CavalierOrderSwordProgression:1584aaa4ad32ff2b3f86e5513b84759a'
    Assert-KmcLionGrant $older[0] $benefit 'AnimalProgression:ca3fcf31e31262d44a999a1733bbd84d'
    foreach ($pet in $Horse,$other[0],$older[0]) {
        Assert-KmcLionGrant $pet 'AnimalProgression:ca3fcf31e31262d44a999a1733bbd84d' 'AnimalClass:4cd1757a0eea7694ba5c933729a53920'
    }
    foreach ($pet in $Horse,$other[0]) {
        if ($pet.features -isnot [array] -or $pet.origins -isnot [array] -or
            @($pet.features | Where-Object { $_ -match 'cd7b831693c0f3947b019321c0510915|ShareFavoredEnemyPet' }).Count -or
            @($pet.origins | Where-Object { $_[0] -match 'cd7b831693c0f3947b019321c0510915|ShareFavoredEnemyPet' }).Count) {
            throw 'Wrong minimal Lion low-level benefit.'
        }
    }
}

function Assert-KmcLionSnapshot($State, $Pair, [switch]$First, [switch]$Down, [switch]$Minimal, $Controls = $null) {
    $name = 'Lion bond'
    $rider = Get-KmcOwnUnit $State $Pair.rider $name
    $horse = Get-KmcOwnUnit $State $Pair.mount $name
    $sheet = $State.lion
    $trace = @($State.bondTrace)
    $lion = 'CavalierOrderLionProgression:9f37dea49684ec447b506bb8cff9749b'
    $type = '4016c7db400ab721ff125aef9e65e202'
    if ($State.bondTrace -isnot [array] -or $trace.Count -ne 1 -or $trace[0].phase -isnot [string] -or $trace[0].phase -cne 'settled' -or
        !(Test-KmcPlanInteger $trace[0].frame) -or !(Test-KmcPlanInteger $State.frame) -or $trace[0].frame -ne $State.frame -or
        !(Test-KmcPlanInteger $sheet.level) -or !(Test-KmcPlanInteger $sheet.cavalier) -or !(Test-KmcPlanInteger $rider.level) -or !(Test-KmcPlanInteger $horse.level) -or
        $rider.id -isnot [string] -or $horse.id -isnot [string] -or $rider.pet -isnot [string] -or $horse.master -isnot [string] -or
        $sheet.level -ne 1 -or $sheet.cavalier -ne 1 -or $rider.level -ne 1 -or $horse.level -ne 2 -or
        $sheet.archetypes.Count -ne 1 -or (Get-KmcOwnBlueprint $sheet.archetypes[0]) -cne '25d03c8015ffc2c5485ec5a7251a176b' -or
        ($sheet.orders -join ',') -cne 'Lion' -or $rider.pet -cne $horse.id -or $horse.master -cne $rider.id -or
        (Get-KmcOwnBlueprint $horse.blueprint) -cne $type) { throw 'Wrong Lion, mount or archetype.' }
    # An unchanged save can still carry the wrong bond. Anchor both views and
    # the actual grant sources to this level-one retraining fixture.
    $expected = [ordered]@{
        $lion = 'CavalierProgression:61b188a84459c0b2da215abe64d116bf'
        'AnimalCompanionRank:1670990255e4fe948a863bafd5dbda5d' = $null
        'CavalierMountProgression:a1762daa510ac89e28120399e864437e' = $null
        'CavalierMountHorse:b9cfcda10883b8e6a33f85f7ba829127' = $lion
    }
    foreach ($fact in $expected.Keys) { Assert-KmcLionGrant $rider $fact $expected[$fact] $sheet }
    # Require evidence from both inventories before excluding Tactician.
    # This rebuilt level-one rider still has Challenge on both sheets.
    $challenge = 'CavalierChallengeResource:41793a4d36279bbceeca0b2d0a3eaa6f'
    if ($sheet.abilities -isnot [array] -or $sheet.resources -isnot [array] -or $rider.pools -isnot [array] -or
        @($sheet.abilities | Where-Object { $_ -ceq 'CavalierChallengeAbility:baafaf605cf7ae6d09d4f054690406c5' }).Count -ne 1 -or
        @($sheet.resources | Where-Object { $_ -clike "${challenge}:*" }).Count -ne 1 -or
        @($rider.pools | Where-Object { $_[0] -ceq $challenge }).Count -ne 1) { throw 'Lion has incomplete ability or resource evidence.' }
    $facts = @($rider.features) + @($rider.picks) + @($sheet.features) + @($sheet.abilities) + @($sheet.resources) + @($rider.pools | ForEach-Object { $_[0] })
    if (@($facts | Where-Object { $_ -clike '*Tactician*' -or $_ -cmatch '0067e86b72d5971a30deeedbd6229b4e|6337b37f2a7c11b4ab0831d6780bce2a|7f5fd6c77bd7ac53d3446e43acb9f243|f7b00160924a01a3b4abe63e91a3b2d4|6fcc16a6de4db5a16f804dfad3dcc7d8|0cf3203cafa7ddf3508d3142c745e265|27c39c34084ff94c462cee0fa057445f' }).Count -or
        $rider.loans.Count -or @($State.units | Where-Object { $_.master -ceq $rider.id }).Count -ne 1) { throw 'Retained Tactician or extra pet.' }
    $t = $trace[0]
    $live = $t.live
    if (!(Test-KmcLionSource $live $t.currentSource $rider.id $horse.id -Minimal:$Minimal) -or $t.ambiguous -isnot [bool] -or $t.ambiguous -or
        $t.animals -isnot [array] -or $t.animals.Count -ne 1 -or !(Test-KmcPlanInteger $t.linked) -or $t.linked -le 0) { throw 'Stale or ambiguous Lion source or claim.' }
    if ($Minimal) { Assert-KmcLionStockBenefits $State $rider $horse $sheet $Controls }
    else { Assert-KmcLionGrant $horse 'ShareFavoredEnemyPet:cd7b831693c0f3947b019321c0510915' $null }
    foreach ($pet in $t.animals[0],$t.resolvedPet) {
        if (!(Test-KmcLionHorse $pet $t.linked $rider.id $horse.id) -or $pet.controls -isnot [array] -or $pet.controls.Count) { throw 'Invalid surviving Lion horse.' }
    }
    foreach ($id in $rider.id,$horse.id) {
        if (@($t.partyWithPets | Where-Object { $_ -ceq $id }).Count -ne 1) { throw 'Missing Lion party member.' }
    }
    if ($Down) {
        if ($First -or $State.pairs -isnot [array] -or $State.pairs.Count -or
            $t.mounted -isnot [bool] -or $t.mounted -or $t.controlSettled -isnot [bool] -or !$t.controlSettled) {
            throw 'Lion still seated or not settled after dismount.'
        }
        Assert-KmcOwnLines @('f053faad986631688defa003cd7bda0e','26151090ad4744ea96dbb7e0537a4a7f') $live.controls 'Lion dismounted controls'
    } elseif (!$First) {
        if ($t.mounted -isnot [bool] -or !$t.mounted -or $t.controlSettled -isnot [bool] -or !$t.controlSettled) { throw 'Lion is not mounted with settled controls.' }
        Assert-KmcOwnLines @('26151090ad4744ea96dbb7e0537a4a7f','27364df661b3c121eabb97a31aa73a83','3af2b81f4d72bbb30501fa730fcdf36e',
            'd79eaec224a7a832e738eb81baef9d49','f88a50d6fdbebbd709c3e323d2f52f5e') $live.controls 'Lion mounted controls'
        [void](Assert-KmcOwnPair $State $name $Pair -Seated)
    }
}

function Assert-KmcLionTransfer($Saved, $Loaded, $Pair, [switch]$Minimal) {
    # Equality across the boundary cannot establish a correct companion level.
    Assert-KmcLionSnapshot $Saved $Pair -Minimal:$Minimal
    Assert-KmcLionSnapshot $Loaded $Pair -First -Minimal:$Minimal
}

function Get-KmcLionDistance($A,$B) {
    foreach ($point in $A,$B) {
        if ($point -isnot [array] -or $point.Count -ne 3) { throw 'Missing Lion coordinates.' }
        foreach ($value in $point) { [void](Get-KmcOwnNumber $value 'Lion position') }
    }
    return [Math]::Sqrt([Math]::Pow($A[0]-$B[0],2) + [Math]::Pow($A[2]-$B[2],2))
}

function Assert-KmcLionRide($Party,$Original,[switch]$Minimal) {
    if (!(Test-KmcPlanInteger $Party.settled.frame) -or !(Test-KmcPlanInteger $Party.later.frame) -or
        !(Test-KmcPlanInteger $Party.final.frame) -or $Party.settled.frame -ge $Party.later.frame -or
        $Party.later.frame -gt $Party.final.frame) { throw 'Wrong Lion restoration frame order.' }
    $ride = $Party.ride
    if ($ride -isnot [pscustomobject] -or $ride.reselected -isnot [bool] -or !$ride.reselected -or
        $ride.steps -isnot [array] -or $ride.steps.Count -ne 4) { throw 'Missing Lion cold controls or selection restoration.' }
    $frame = $Party.final.frame
    $pair = $Original
    for ($i = 0; $i -lt 4; $i++) {
        $row = $ride.steps[$i]; $result = $row.result; $state = $row.state
        if ($row.action -isnot [string] -or $row.action -cne @('down','remount','move','finish')[$i] -or
            $row.rider -isnot [string] -or $row.horse -isnot [string] -or $row.rider -cne $Original.rider -or $row.horse -cne $Original.mount -or
            !(Test-KmcPlanInteger $row.frame) -or !(Test-KmcPlanInteger $state.frame) -or $row.frame -le $frame -or $state.frame -le $row.frame) {
            throw 'Wrong Lion cold action, actor or frame.'
        }
        $frame = $state.frame
        $down = $i -in 0,3
        if ($down -and ($result.dismounted -isnot [bool] -or !$result.dismounted)) { throw 'Missing Lion dismount.' }
        if ($i -eq 1) {
            $pair = Get-KmcLionSavedPair $result.pair
            if (!(Test-KmcOwnPairIdentity $pair) -or $pair.rider -cne $Original.rider -or $pair.mount -cne $Original.mount -or
                $pair.id -ceq $Original.id) { throw 'Stale or substituted Lion remount.' }
        }
        Assert-KmcLionSnapshot $state $pair -Down:$down -Minimal:$Minimal
        if ($i -ne 2) { continue }
        $start = $ride.steps[1].state.pairs[0]; $end = $state.pairs[0]; $moving = $result.moving
        if (!(Test-KmcPlanInteger $moving.frame) -or $moving.frame -le $row.frame -or $moving.frame -ge $state.frame -or
            !(Test-KmcPlanInteger $result.orders) -or $result.orders -lt 1 -or $result.orders -gt 3 -or
            $result.walks -isnot [array] -or $result.walks.Count -ne $result.orders) { throw 'Missing Lion ground order.' }
        # During the walk the observer captures only the moving pair. Check
        # its identity and saddle against the same actors as the arrival.
        [void](Assert-KmcOwnPair ([pscustomobject]@{ pairs=$moving.pairs; units=$state.units }) 'during Lion movement' $pair -Seated)
        $walked = 0.0; $frames = 0
        foreach ($walk in $result.walks) {
            if ($walk -isnot [array]) { throw 'Malformed Lion walk.' }
            foreach ($part in $walk) {
                if ($part -isnot [array] -or $part.Count -ne 5 -or !(Test-KmcPlanInteger $part[3]) -or
                    !(Test-KmcPlanInteger $part[4]) -or $part[4] -gt $part[3] -or $part[4] -lt 0 -or
                    (Get-KmcOwnNumber $part[0] 'walk distance') -le 0) { throw 'Malformed Lion pace.' }
                $walked += $part[0]; $frames += $part[4]
            }
        }
        $gap = Get-KmcLionDistance $result.goal $end.mountAt
        if ($walked -lt 3 -or $frames -lt 2 -or $gap -ge 1 -or [Math]::Abs($gap - (Get-KmcOwnNumber $result.gap 'Lion arrival')) -gt 0.01 -or
            (Get-KmcLionDistance $start.mountAt $moving.pairs[0].mountAt) -lt 0.9 -or
            (Get-KmcLionDistance $start.mountAt $end.mountAt) -lt 3 -or (Get-KmcLionDistance $start.riderAt $end.riderAt) -lt 3) {
            throw 'No verified Lion mounted movement.'
        }
    }
}

function Assert-KmcLionRetirement($Producer,$Party) {
    $respec = @($Producer.plan.steps | Where-Object id -ceq 'retrain')
    if ($respec.Count -ne 1 -or $respec[0].result.mount -isnot [array] -or $respec[0].result.mount.Count -ne 2) { throw 'Missing Lion replacement.' }
    $old,$new = $respec[0].result.mount
    if ($old -isnot [string] -or !$old -or $old -ceq $new -or $new -isnot [string] -or $new -cne $Party.final.pairs[0].mount) {
        throw 'Wrong Lion replacement.'
    }
    foreach ($state in @($Party.first,$Party.settled,$Party.later,$Party.final) + @($Party.ride.steps.state)) {
        if ($state.worldIds -isnot [array] -or $old -cin $state.worldIds -or $new -cnotin $state.worldIds -or
            $old -cin $state.units.id -or $old -cin $state.bondTrace[0].partyWithPets) { throw 'Retired Lion horse or missing replacement in the loaded world.' }
    }
}

# This freeze observes the native Ranger donor independently of the bond copy.
# An empty list is evidence only with a resolved donor and a minimal profile.
function Assert-KmcOwnDonor([string]$RunId, $State) {
    if (!(Get-KmcCavalierPassage $RunId) -and $RunId -cnotin 'cav08-plan-lion-keep-06','cav08-plan-lion-keep-07','cav08-lion-cold-06','cav08-lion-cold-07',
        'cav08-plan-lion-keep-08','cav08-plan-lion-keep-09','cav08-plan-lion-keep-10','cav08-plan-lion-keep-11',
        'cav08-lion-cold-08','cav08-lion-cold-09','cav08-lion-cold-10','cav08-lion-cold-11',
        'cav08-plan-own-save-12','cav08-plan-own-save-13','cav08-plan-own-save-14','cav08-plan-own-save-15','cav08-plan-own-save-16','cav08-plan-own-save-17','cav08-own-cold-23','cav08-own-cold-24','cav08-own-cold-25','cav08-own-cold-26',
            'cav08-own-cold-27','cav08-own-cold-28','cav08-own-cold-29','cav08-own-cold-30','cav08-own-cold-31','cav08-own-cold-32','cav08-own-cold-33','cav08-own-cold-34') { return }
    $donor = $State.donor
    $minimal = Test-KmcOwnMinimal $RunId
    if ($donor -isnot [pscustomobject] -or $donor.selection -isnot [string] -or $donor.selection -cne 'ee63330662126374e8785cc901941ac7' -or
        $donor.benefits -isnot [array] -or ($minimal -and $donor.benefits.Count -ne 0) -or
        (!$minimal -and ($donor.benefits.Count -ne 1 -or $donor.benefits[0] -isnot [string] -or $donor.benefits[0] -cne 'cd7b831693c0f3947b019321c0510915'))) {
        throw 'The native companion donor or its benefits differ from the declared profile.'
    }
}

function Assert-KmcLionCold($Request, $Cold) {
    $p = $Cold.party
    if ($p -isnot [pscustomobject] -or $Request.runId -isnot [string] -or $Request.scenario -isnot [string] -or
            $Request.cavalierCold.producerRunId -isnot [string] -or $Request.cavalierCold.chargeTargetId -isnot [string] -or $p.hostile -isnot [string] -or
            $Request.scenario -cne 'cavalier-own-cold' -or !(Test-KmcOwnPair $Request.runId $Request.cavalierCold.producerRunId) -or
        $p.hostile -cne $Request.cavalierCold.chargeTargetId -or $null -ne (Get-KmcPlanField $Cold 'combatFixture')) { throw 'Wrong Lion source.' }
    foreach ($key in 'rounds','mode','endedPair','expiryCalm','expiries','answer','probes') {
        if ($null -ne $p.PSObject.Properties[$key]) { throw 'The Lion reload cannot substitute for an ownership clock.' }
    }
    $back = Get-KmcOwnLoadedPair $p
    Set-KmcOwnProtected $p.first 'Lion first'
    $until = Get-KmcOwnUntil $p
    if ($back.late -eq 0) { [void](Assert-KmcOwnPair $p.first 'Lion first' $back.pair) }
    $previous = $null
    foreach ($key in 'first','settled','later','final') {
        $state = $p.$key
        Assert-KmcOwnRecord $state $key -Whole -Calm
        Assert-KmcOwnDonor $Request.runId $state
        Assert-KmcLionSnapshot $state $back.pair -First:($key -ceq 'first') -Minimal:(Test-KmcOwnMinimal $Request.runId)
        if ($previous) { Assert-KmcOwnSame $previous $state $until $key -Whole }
        $previous = $state
    }
    if ($p.first.gameSeconds -lt (Get-KmcOwnNumber $p.savedGameSeconds 'serialized clock') - 0.001 -or
        $p.later.gameSeconds - $p.settled.gameSeconds -lt 1) { throw 'Inconsistent Lion reload clock.' }
    Assert-KmcLionRide $p $back.pair -Minimal:(Test-KmcOwnMinimal $Request.runId)
    foreach ($row in $p.ride.steps) {
        Assert-KmcOwnRecord $row.state $row.action -Whole -Calm
        Assert-KmcOwnDonor $Request.runId $row.state
        Assert-KmcOwnSame $previous $row.state $until $row.action -Whole
        $previous = $row.state
    }
    Assert-KmcPartyPeace $p.peace
}

function Assert-KmcOwnWeaponFocus($Plan, $States) {
    $id = $Plan.units.rider.id
    $feat = 'WeaponFocus:1e1f627d26ad36f43bbd26cc2bf8ac7e'
    $source = 'BasicFeatsProgression:5b72dd2ca2cb73b49903806ee8986325'
    $pick = 'BasicFeatSelection:247a4068296e8be42890143f451b4b45/15/' + $feat
    $level = @($Plan.actors.rider.levels | Where-Object { $_.nextLevel -eq 15 })
    $sheet = $Plan.actors.rider.sheet
    $focus = @($sheet.features | Where-Object { $_ -is [string] -and $_.StartsWith($feat+':',[StringComparison]::Ordinal) })
    if ($level.Count -ne 1 -or @($level[0].choices | Where-Object { $_ -ceq 'BasicFeatSelection=WeaponFocus' }).Count -ne 1 -or
        @($level[0].choices | Where-Object { $_ -ceq 'WeaponFocus=WeaponFocus' }).Count -ne 1 -or $focus.Count -ne 1 -or
        $sheet.cavalier -ne 15 -or $sheet.orders -cnotcontains 'Lion' -or @($States).Count -notin 2,6) {
        throw 'The level 15 Lion did not choose Weapon Focus.'
    }
    foreach ($state in $States) {
        $actor = Get-KmcOwnUnit $state $id 'Weapon Focus'
        if ($state.weaponFocus -isnot [array] -or $state.weaponFocus.Count -ne 1) { throw 'Expected one Weapon Focus parameter.' }
        $fact = $state.weaponFocus[0]
        if ($fact.owner -isnot [string] -or $fact.owner -cne $id -or $fact.feature -isnot [string] -or $fact.feature -cne $feat -or
            $fact.source -isnot [string] -or $fact.source -cne $source -or !(Test-KmcPlanInteger $fact.rank) -or $fact.rank -ne 1 -or
            $fact.weapon -isnot [string] -or $fact.weapon -cnotmatch '^[A-Za-z][A-Za-z0-9_]*$' -or $fact.weapon -ceq 'None' -or
            $actor.level -ne 15 -or @($actor.picks | Where-Object { $_ -ceq $pick }).Count -ne 1 -or
            @($actor.features | Where-Object { $_ -ceq ($feat+':1') }).Count -ne 1 -or
            @($actor.origins | Where-Object { $_[0] -ceq $feat -and $_[1] -eq 1 -and $_[2] -ceq $source }).Count -ne 1 -or
            $focus[0] -cne ($feat+':1:'+$fact.weapon)) {
            throw 'Weapon Focus differs from the committed choice, owner, grant, rank or parameter.'
        }
    }
}

function Assert-KmcOwnSaveStep($Request, $Fixture, $Plan, $Run) {
    $steps = @($Run.plan.steps | Where-Object { $_.do -ceq 'save' })
    if ((Test-KmcOwnWriter ([string]$Request.runId)) -ne ($steps.Count -eq 1) -or $steps.Count -gt 1) { throw 'The declared writer and the save step do not belong together.' }
    if ($steps.Count -eq 0) { if ($null -ne (Get-KmcPlanField $Fixture 'checkpoint') -or $null -ne (Get-KmcPlanField $Fixture 'foe') -or $null -ne (Get-KmcPlanField $Plan 'peace')) { throw 'A plan without a save step carries a save.' }; return }
    $result = (Get-KmcPlanRow $Run ([string]$steps[0].id)).result; $at = $result.atSave; $done = $result.committed; $cp = $Fixture.checkpoint; $src = $Request.cavalierCold.manual
    if (Test-KmcMarkWriter $Request.runId) {
        Assert-KmcPaidWriter $Request $Fixture $Plan $Run $result
        Assert-KmcOwnCheckpoint $cp $src $at $done -InCombat:(!(Test-KmcQuietMark $Request.runId))
        return
    }
    Assert-KmcOwnRecord $at 'the record at the save' -Whole -Calm; Assert-KmcOwnRecord $done 'the record after the write' -Whole -Calm
    foreach ($sample in $at,$done) { Assert-KmcOwnDonor $Request.runId $sample }
    $until = [double]$at.gameSeconds + $script:KmcOwnHorizon; Set-KmcOwnProtected $at 'the record at the save'
    $lion = Test-KmcLionWriter $Request.runId
    if ($lion) {
        $mounted = Get-KmcLionSavedPair (Get-KmcPlanRow $Run 'mount-kept').result.pair
        if ($Run.plan.name -cne 'lion-keep' -or $mounted.rider -cne $Run.units.second.id -or $mounted.mount -cne $Run.units.secondMount.id) { throw 'Wrong rebuilt rider at the save.' }
        foreach ($state in $at,$done) {
            Assert-KmcLionSnapshot $state $mounted -Minimal:(Test-KmcCleanWriter $Request.runId) -Controls $Run.units
        }
    } else {
        $mounted = Get-KmcLionSavedPair (Get-KmcPlanRow $Run 'mount').result.pair
        if ($Request.runId -cin 'cav08-plan-own-save-12','cav08-plan-own-save-13','cav08-plan-own-save-14','cav08-plan-own-save-15','cav08-plan-own-save-16','cav08-plan-own-save-17') {
            $step = Get-KmcPlanRow $Run 'challenge'
            $permission = $step.result.markPermission
            $target = Get-KmcPlanState $Run 'challenge' 't-mark'
            $marks = @(Get-KmcPlanBuffs $target 'CavalierChallengeBuff')
            if ($permission -isnot [pscustomobject] -or !(Test-KmcPlanInteger $permission.frame) -or $permission.frame -ne $step.done.f -or
                $permission.inCombat -isnot [bool] -or !$permission.inCombat -or $permission.allowed -isnot [bool] -or
                $marks.Count -ne 1 -or $marks[0].caster -isnot [string] -or $marks[0].caster -cne 'rider') {
                throw 'Missing or unbound active mark save permission.'
            }
        }
        if ($Request.runId -cin 'cav08-plan-own-save-10','cav08-plan-own-save-11','cav08-plan-own-save-12','cav08-plan-own-save-13','cav08-plan-own-save-14','cav08-plan-own-save-15','cav08-plan-own-save-16','cav08-plan-own-save-17' -or $null -ne $at.PSObject.Properties['weaponFocus']) {
            Assert-KmcOwnWeaponFocus $Plan @($at,$done)
        }
        Assert-KmcOwnMix $at $until 'the record at the save'; Assert-KmcOwnBaseline $at $Run $until 'the record at the save' $Request; Assert-KmcOwnBaseline $done $Run $until 'the record after the write' $Request
    }
    Assert-KmcOwnSame $at $done $until 'the write' -Whole
    $who = if ($lion) { 'second' } else { 'rider' }
    $pair = if (@($at.pairs).Count -eq 1) { @($at.pairs)[0] } else { $null }; if ($null -eq $pair -or [string]$pair.id -cnotmatch '^[0-9a-f]{32}$' -or -not (Test-KmcPlanInteger $pair.generation) -or $pair.rider -cne $Run.units.$who.id -or $pair.mount -cne $Run.units.($who+'Mount').id) { throw 'The record at the save does not hold its one mounted pair.' }
    foreach ($field in 'id','generation','rider','mount') {
        if ($pair.$field -is [array] -or $mounted.$field -is [array] -or [string]$pair.$field -cne [string]$mounted.$field) {
            throw "The original mounted pair changed before the write ($field)."
        }
    }
    [void](Assert-KmcOwnPair $at 'the record at the save' $pair -Seated); [void](Assert-KmcOwnPair $done 'the record after the write' $pair -Seated)
    $kept = @($Run.plan.steps | Where-Object { $_.do -ceq 'spawn' -and (Get-KmcPlanField $_ 'peace') })
    if ($kept.Count -ne 1 -or $Fixture.foe.id -cne $Run.units.([string]$kept[0].as).id -or (@($at.units | ForEach-Object { [string]$_.id } | Sort-Object) -join ',') -cne (@((@($Run.party) + [string]$kept[0].as) | ForEach-Object { [string]$Run.units.$_.id } | Sort-Object) -join ',')) { throw 'The save does not hold the party and its one kept hostile.' }
    Assert-KmcOwnCheckpoint $cp $src $at $done
    Assert-KmcPartyPeace $Plan.peace
}

function Assert-KmcOwnCheckpoint($cp, $src, $at, $done, [switch]$InCombat) {
    foreach ($field in 'requestedFrame','completedFrame','nativeNumber','loads','writes','callbacks') {
        if (!(Test-KmcPlanInteger $cp.$field) -or $cp.$field -lt 0) { throw "Invalid $field for the one declared checkpoint." }
    }
    if ($cp.inCombat -isnot [bool] -or $cp.saveAllowed -isnot [bool] -or !(Test-KmcPlanInteger $at.frame) -or !(Test-KmcPlanInteger $done.frame) -or
        $cp.manual.fileName -isnot [string] -or $cp.manual.internalName -isnot [string] -or $cp.manual.sha256 -isnot [string] -or
        $cp.manual.gameId -isnot [string] -or $cp.manual.area -isnot [string] -or $cp.inputSha256 -isnot [string] -or
        $cp.manual.fileName -cne $script:KmcOwnLeaf -or $cp.manual.internalName -cne 'KMC_CAV_OWN' -or $cp.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or -not (Test-KmcPlanInteger $cp.manual.length) -or $cp.manual.length -le 0 -or
        $cp.manual.gameId -cne $src.gameId -or $cp.manual.area -cne $src.area -or $cp.inputSha256 -cne $src.sha256 -or $cp.inCombat -ne [bool]$InCombat -or $cp.saveAllowed -ne $true -or $cp.nativeNumber -ne 2 -or
        $cp.loads -ne 1 -or $cp.writes -ne 1 -or $cp.callbacks -ne 1 -or $cp.requestedFrame -ne $at.frame -or $cp.completedFrame -lt $cp.requestedFrame -or $done.frame -lt $cp.completedFrame) { throw 'The guarded Manual is not the one declared checkpoint, written on the frame of its record.' }
    if ((ConvertTo-Json $cp.before -Depth 8 -Compress) -cne (ConvertTo-Json $cp.after -Depth 8 -Compress)) { throw 'Saving changed the foundation owner.' }
}

# The owners of the mounted controls at the finish of a cold run: everybody with a companion.
function Get-KmcOwnControlOwners($Holder) {
    $ids = @($Holder.party.first.units | Where-Object { $null -ne $_.pet } | ForEach-Object { [string]$_.id })
    if ($ids.Count -ne 3) { throw 'The own-state control owners are not the three Cavaliers.' }
    return $ids
}

function Assert-KmcLionCommands($Game) {
    if ($Game.scenario -cne 'cavalier-own-cold' -or !(Test-KmcLionReload $Game.runId) -or
        $Game.status -cne 'PASS' -or $Game.relationshipState -cne 'Unmounted') { throw 'Wrong Lion command scope.' }
    # Two dismounts and one mount. A ground order adds no control cast.
    foreach ($name in 'nativeCastRequestCount','dispatchAcceptedCount','registeredRelationshipShellCount','relationshipProcessBindingCount','dispatchRejectedCount') {
        $expected = if ($name -ceq 'dispatchRejectedCount') { 0 } else { 3 }
        if (!(Test-KmcPlanInteger $Game.$name) -or $Game.$name -ne $expected) { throw "Wrong Lion command count for $name." }
    }
}

# The primary activation identity can persist until combat ends. The ordinary
# absence check stays mandatory unless the two native terminal samples agree.
function Assert-KmcOwnFinalActivation($Game, $Party) {
    if ($Game.scenario -cne 'cavalier-own-cold' -or !(Test-KmcOwnTurns $Game.runId) -or
        $Game.pairedActivationPresent -isnot [bool] -or !$Game.pairedActivationPresent -or
        $Game.pairedPartnerContextPresent -isnot [bool] -or $Game.pairedPartnerContextPresent -or
        $Game.currentGameMode -cne 'Pause' -or $Game.relationshipState -cne 'Mounted' -or
        $Party.final.inCombat -isnot [bool] -or !$Party.final.inCombat -or
        $Party.final.turnBased -isnot [bool] -or !$Party.final.turnBased -or
        $Party.final.pairs -isnot [array] -or $Party.final.pairs.Count -ne 1) { throw 'Unexpected retained activation.' }
    $pair = $Party.final.pairs[0]
    foreach ($name in 'endedPair','finishPair') {
        $end = $Party.$name
        $key = $Party.($name+'Key')
        if ($end -isnot [array] -or $end.Count -ne 5 -or $key -isnot [array] -or $key.Count -ne 3 -or
            $end[0] -isnot [string] -or $end[0] -cne $pair.rider -or $end[1] -isnot [string] -or $end[1] -cne $pair.mount -or
            !(Test-KmcPlanInteger $end[2]) -or $end[2] -lt 1 -or $end[2] -ne $Party.endedPair[2] -or
            $end[3] -isnot [bool] -or !$end[3] -or $end[4] -isnot [bool] -or !$end[4] -or
            $key[0] -isnot [string] -or $key[0] -cne $pair.id -or !(Test-KmcPlanInteger $key[1]) -or $key[1] -ne $pair.generation -or
            $key[2] -isnot [string] -or [string]::IsNullOrWhiteSpace($key[2]) -or $key[2] -cne $Party.endedPairKey[2]) {
            throw 'Missing or changed finalized OWN activation.'
        }
    }
}

# CompositionRoot.SelectsRetiredHelpers opts this diagnostic scenario into BOTH primary
# helpers. UsePairedTurnControls keeps them on the mounted rider alone. Ordinary play
# and the public Cavalier scenarios do not use this diagnostic contract.
function Assert-KmcOwnControlLeases($Game, $Holder) {
    $ids = @(Get-KmcOwnControlOwners $Holder)
    $pairs = @($Holder.party.final.pairs)
    $lion = $null -ne $Game.PSObject.Properties['runId'] -and (Test-KmcLionReload $Game.runId)
    if ($lion -and ($Game.relationshipState -cne 'Unmounted' -or $Holder.party.ride.steps.Count -ne 4 -or
        $Holder.party.ride.steps[3].action -cne 'finish' -or $Holder.party.ride.steps[3].state.pairs -isnot [array] -or
        $Holder.party.ride.steps[3].state.pairs.Count)) { throw 'OWN Lion controls need the final dismount.' }
    if ($Game.movementExperimentEnabled -ne $true -or $Game.shippedPairedActivationEnabled -ne $true -or
        $pairs.Count -ne 1 -or $pairs[0].state -cne 'Mounted' -or $pairs[0].rider -cnotin $ids) {
        throw 'OWN needs its paired control preset and one mounted Cavalier.'
    }
    $guids = @{
        MountCompanion = 'f053faad986631688defa003cd7bda0e'
        MountState = '26151090ad4744ea96dbb7e0537a4a7f'
        Dismount = '3af2b81f4d72bbb30501fa730fcdf36e'
        MountedCharge = 'd79eaec224a7a832e738eb81baef9d49'
        RiderPrimary = '27364df661b3c121eabb97a31aa73a83'
        MountPrimary = 'f88a50d6fdbebbd709c3e323d2f52f5e'
    }
    $seen = @{}
    foreach ($row in $Holder.controlOwners) {
        $id = [string]$row.unit
        if ($seen.ContainsKey($id)) { throw 'Duplicate OWN control owner row.' }
        $seen[$id] = $true
        $wanted = @(if (!$lion -and $id -ceq $pairs[0].rider) {
            'Dismount','MountState','RiderPrimary','MountPrimary','MountedCharge'
        } elseif ($id -cin $ids) { 'MountCompanion','MountState' })
        $actual = @(foreach ($fact in $row.facts) {
            if ($fact.desired) {
                if ($fact.kind -cnotin $wanted -or $fact.guid -cne $guids[$fact.kind]) { throw 'Unexpected OWN control or mismatched ability.' }
                $fact.kind
            }
        })
        if (($actual.Count -ne $wanted.Count) -or (($actual | Sort-Object -Unique) -join '|') -cne (($wanted | Sort-Object) -join '|')) {
            throw 'Incorrect OWN control set for the mounted or unmounted owner.'
        }
    }
    foreach ($id in $ids) {
        if ($id -cnotin $seen.Keys) { throw 'Missing OWN control owner row.' }
    }
}

function Get-KmcOwnUntil($Party) { return (Get-KmcOwnNumber $Party.first.gameSeconds 'load time') + $script:KmcOwnHorizon }

# The loaded pair from its first mounted frame on. Native may present it some frames after the first eligible one; that is recorded and shown,
# and is not the same as a pair that never comes.
function Get-KmcOwnLoadedPair($Party) {
    $seen = $Party.PSObject.Properties['pairSeen']; if ($null -eq $seen -or $null -eq $seen.Value) { throw 'No mounted pair came back after the load.' }
    $seen = $seen.Value
    $invalid = 'The loaded pair is not one pair that came back before the world had settled.'
    if ($seen -isnot [pscustomobject] -or $seen.pairs -isnot [array] -or $Party.first.pairs -isnot [array] -or
        !(Test-KmcPlanInteger $seen.frame) -or !(Test-KmcPlanInteger $Party.first.frame) -or !(Test-KmcPlanInteger $Party.settled.frame)) { throw $invalid }
    $pairs = @($seen.pairs); $now = @($Party.first.pairs); $late = [long]$seen.frame - [long]$Party.first.frame
    if ($pairs.Count -ne 1 -or !(Test-KmcOwnPairIdentity $pairs[0]) -or $pairs[0].state -isnot [string] -or $pairs[0].state -cne 'Mounted' -or
        $now.Count -gt 1 -or $late -lt 0 -or $seen.frame -gt $Party.settled.frame -or
        ($late -eq 0) -ne ($now.Count -eq 1 -and $now[0].state -ceq 'Mounted')) { throw $invalid }
    if ($now.Count -eq 1) {
        if (!(Test-KmcOwnPairIdentity $now[0]) -or $now[0].state -isnot [string] -or $now[0].state -cnotin 'Mounted','Unmounted','Validating','Mounting') { throw $invalid }
        foreach ($field in 'rider','mount','id','generation') {
            if ($now[0].$field -is [array] -or $pairs[0].$field -is [array] -or [string]$now[0].$field -cne [string]$pairs[0].$field) { throw $invalid }
        }
    }
    return [pscustomobject]@{ pair = $pairs[0]; late = $late; first = $(if ($now.Count) { $now[0] } else { $null }) }
}

# The ward that was saved unused answers one failed save: the second die at 4 more, the ward and its reaction gone, the immediate action owed
# for six seconds, and nothing else changed.
function Assert-KmcOwnAnswer($Answer, $Later, $Pair, [double]$Until) {
    if ($null -eq $Answer) { throw 'Nobody with a ward and a reaction was there to fail a save.' }
    [void](Assert-KmcOwnPair $Answer.before 'the record before the failed save' $Pair -Seated)
    Assert-KmcOwnRecord $Answer.before 'the record before the failed save' -Calm; Assert-KmcOwnRecord $Answer.after 'the record after it' -Calm; Assert-KmcOwnSame $Later $Answer.before $Until 'the moment before the failed save'
    $unit = Get-KmcOwnUnit $Answer.before ([string]$Answer.unit) 'the record before the failed save'; if (@(Get-KmcOwnReaction $unit) -cnotcontains $true) { throw 'The save is another''s than the ally''s who agreed.' }
    $saves = @($Answer.saves)
    if ($Answer.saves -isnot [array] -or $saves.Count -lt 1 -or $saves.Count -gt 6) { throw 'A malformed Ward roll list.' }
    foreach ($one in $saves) {
        if ($one.passed -isnot [bool] -or !(Test-KmcPlanInteger $one.stat) -or !(Test-KmcPlanInteger $one.own) -or
            !(Test-KmcPlanInteger $one.sheet) -or $one.sheet -ne $one.own -or
            !(Test-KmcPlanInteger $one.dc) -or $one.dc -ne 100 -or $one.swift -isnot [array] -or
            ($null -ne $one.reroll -and $one.reroll -isnot [string])) { throw 'A malformed Ward observation.' }
    }
    for ($i = 0; $i -lt $saves.Count - 1; $i++) { if ($null -ne $saves[$i].beforeWard -or $saves[$i].passed -ne $true -or $null -ne $saves[$i].reroll -or !(Test-KmcPlanInteger $saves[$i].d20) -or $saves[$i].d20 -ne 20) { throw 'A save before the last one was not a natural 20.' } }
    foreach ($one in $saves) {
        foreach ($die in @($one.d20)) { if (-not (Test-KmcPlanInteger $die) -or $die -lt 1 -or $die -gt 20) { throw "A save shows $die on a d20." } }
        # Outside combat no cooldown counts: what the answer costs is the two effects alone.
        if (@($one.swift).Count -ne 2 -or (Get-KmcOwnNumber $one.swift[0] 'swift cooldown') -ne 0 -or (Get-KmcOwnNumber $one.swift[1] 'swift cooldown') -ne 0) { throw "A save outside combat changed the Swift cooldown ($(@($one.swift) -join ', '))." }
    }
    $save = $saves[-1]; $dice = @($save.d20)
    if ($save.reroll -cne 'Danger Ward: Will') { throw "The restored ward did not answer the failed save (reroll '$($save.reroll)', dice $($dice -join ','))." }
    if ($save.d20 -isnot [array] -or $dice.Count -ne 3 -or $dice[0] -ne $dice[2] -or [int]$dice[1] -eq 20 -or !(Test-KmcPlanInteger $save.beforeWard) -or $save.stat -ne $save.beforeWard + 4 -or $save.dc -ne 100 -or $save.passed -ne ([int]$dice[0] -eq 20)) { throw "The answered save is not a second die at 4 more ($($dice -join ','), $($save.stat) on $($save.beforeWard) with sheet $($save.own))." }
    $had = @(Get-KmcOwnTimed $Answer.before $Until -Ours); $now = @(Get-KmcOwnTimed $Answer.after $Until -Ours); $cost = $script:KmcOwnWindow, $script:KmcOwnOwed; $owed = @($now | Where-Object { $cost -ccontains $_.buff })
    if (@($had | Where-Object { $cost -ccontains $_.buff }).Count) { throw 'An immediate action was owed before the failed save.' }
    if ((@($owed | ForEach-Object { $_.buff } | Sort-Object) -join ',') -cne (@($cost | Sort-Object) -join ',') -or @($owed | Where-Object { $_.unit -cne $Answer.unit -or $_.caster -cne $Answer.unit -or $_.source -cne '' -or $_.rank -ne 1 -or [Math]::Abs($_.end - [double]$Answer.after.gameSeconds - 6) -gt 0.01 }).Count -or
        [Math]::Abs($owed[0].end - $owed[1].end) -gt 0.002) { throw 'The answer did not cost the immediate action: one window and one owed Swift action of his own, both for six seconds.' }
    Assert-KmcOwnLines @($had | Where-Object { $_.unit -cne $Answer.unit -or $_.buff -cne $script:KmcOwnWard } | ForEach-Object { $_.key + '|' + $_.end }) @($now | Where-Object { $cost -cnotcontains $_.buff } | ForEach-Object { $_.key + '|' + $_.end }) 'The answer spent more or less than the one ward'
    foreach ($each in $Answer.after.units) { Assert-KmcOwnGifts $each 'the record after the failed save'; if ($each.id -cne $Answer.unit) { Assert-KmcOwnLines @(Get-KmcOwnLasting (Get-KmcOwnUnit $Answer.before ([string]$each.id) 'the record before the failed save') $Until) @(Get-KmcOwnLasting $each $Until) "The answer changes $($each.id)" } }
    # The answer spends the Ward alone. The feat and who must return it are unchanged.
    $answered = Get-KmcOwnUnit $Answer.after ([string]$Answer.unit) 'the record after the failed save'
    Assert-KmcOwnLines @($unit.loans | ForEach-Object { $_ -join ' ' }) @($answered.loans | ForEach-Object { $_ -join ' ' }) 'The answer changes a feat loan'
    Assert-KmcOwnLasting $Answer.before $Answer.after $Until 'the answer' -Ended; [void](Assert-KmcOwnPair $Answer.after 'the record after the failed save' $Pair -Seated)
}

# What the game or another mod added on its way, for the reader of the run to judge.

# One cold run by itself.
function Assert-KmcCavalierOwnColdEvidence($Request, $Cold) {
    if (Test-KmcMarkReload $Request.runId) { Assert-KmcPaidCold $Request $Cold; return }
    if (Test-KmcLionReload $Request.runId) { Assert-KmcLionCold $Request $Cold; return }
    $p = $Cold.party; $turns = Test-KmcOwnTurns $Request.runId
    Invoke-KmcPartySteps @(
        { if ($p -isnot [pscustomobject] -or $Request.runId -isnot [string] -or $Request.scenario -isnot [string] -or
            $Request.cavalierCold.producerRunId -isnot [string] -or $Request.cavalierCold.chargeTargetId -isnot [string] -or $p.hostile -isnot [string] -or
            (!$turns -and ($null -ne $p.PSObject.Properties['mode'] -or $null -ne $p.PSObject.Properties['endedPair'] -or $null -ne $p.PSObject.Properties['rounds'])) -or
            ($turns -and ($null -ne $p.PSObject.Properties['answer'] -or $null -ne $p.PSObject.Properties['expiryCalm'] -or $null -ne $p.PSObject.Properties['expiries'])) -or
            $Request.scenario -cne 'cavalier-own-cold' -or !(Test-KmcOwnPair $Request.runId $Request.cavalierCold.producerRunId) -or $p.hostile -cne $Request.cavalierCold.chargeTargetId -or
            $null -ne (Get-KmcPlanField $Cold 'combatFixture') -or ($null -ne (Get-KmcPlanField $p 'rounds')) -ne $turns -or ($null -ne (Get-KmcPlanField $p 'expiries')) -eq $turns -or ($null -ne (Get-KmcPlanField $p 'answer')) -eq $turns) { throw 'The own cold source, run or mode differs.' } }
        { foreach ($name in 'first','settled','later') { Assert-KmcOwnRecord $p.$name $name -Whole -Calm }
          foreach ($name in 'first','settled','later','final') { Assert-KmcOwnDonor $Request.runId $p.$name }
          Set-KmcOwnProtected $p.first 'the first record'
          if ((Get-KmcOwnNumber $p.first.gameSeconds 'load time') -lt (Get-KmcOwnNumber $p.savedGameSeconds 'serialized clock') - 0.001) { throw 'The first loaded record precedes the serialized game clock.' }
          Assert-KmcOwnMix $p.first (Get-KmcOwnUntil $p) 'the first record' }
        { $until = Get-KmcOwnUntil $p; Assert-KmcOwnSame $p.first $p.settled $until 'settling' -Whole; Assert-KmcOwnSame $p.settled $p.later $until 'three seconds' -Whole
          if ([double]$p.later.gameSeconds - [double]$p.settled.gameSeconds -lt 1) { throw 'The clock stood still.' } }
        { $back = Get-KmcOwnLoadedPair $p; $gap = if ($back.late -eq 0) { Assert-KmcOwnPair $p.first 'the first record' $back.pair }; foreach ($name in 'settled','later') { [void](Assert-KmcOwnPair $p.$name $name $back.pair -Seated) }
          $shown = if ($back.late -eq 0) { $back.first } else { $back.pair }
          Write-Host ("OWN first frame after the load: " + $(if ($back.late) { "no mounted pair yet, it came back $($back.late) frame(s) later; then: " }) + "pair $($shown.state), seated $($shown.seated), rider at $(@($shown.riderAt) -join ' '), mount at $(@($shown.mountAt) -join ' ')" + $(if ($null -ne $gap) { ", {0:0.00} m apart" -f $gap })) }
        { if (!$turns) { Assert-KmcOwnAnswer $p.answer $p.later (Get-KmcOwnLoadedPair $p).pair (Get-KmcOwnUntil $p) } }
        { $until = Get-KmcOwnUntil $p; $pair = (Get-KmcOwnLoadedPair $p).pair; Assert-KmcOwnRecord $p.final 'the final record' -Whole -Calm:(!$turns)
          if ($turns) {
              Assert-KmcOwnRounds $p.rounds $p.mode $p.first $p.final $pair $until $p.later
              $ended = $p.endedPair
              if ($ended -isnot [array] -or $ended.Count -ne 5 -or $ended[0] -isnot [string] -or $ended[0] -cne $pair.rider -or
                  $ended[1] -isnot [string] -or $ended[1] -cne $pair.mount -or !(Test-KmcPlanInteger $ended[2]) -or $ended[2] -lt 1 -or
                  $ended[3] -isnot [bool] -or !$ended[3] -or $ended[4] -isnot [bool] -or !$ended[4]) { throw 'Missing finalized pair or live partner context.' }
          } else { Assert-KmcOwnExpiries $p.expiries $p.expiryCalm $p.answer.after $p.final $pair $until }
          if (@(Get-KmcOwnTimed $p.final $until -Ours).Count) { throw 'The final record still holds an effect.' }
          Assert-KmcOwnRoster $p.final $p.first $until 'the final record' -Whole; Assert-KmcOwnReturned $p.first $p.final; [void](Assert-KmcOwnPair $p.final 'the final record' $pair -Seated:(!$turns)) }
        { Assert-KmcPartyPeace $p.peace }
    ) @('identity','loaded state','continuity','pair','answer','ends','guard')
    Assert-KmcCavalierPassage $Request $Cold
}

# A cold run against its one save run: the same state and the same pair, at a clock the save run wrote.
# OWN controls in this profile observed five PostLoad callbacks on the kept
# Mammoth. They are expected additions, never exclusions from the comparison.
# The unchanged writer state is still the baseline for every other actor.
$script:KmcOwnPostLoad = [ordered]@{
    'CharacterArmorSpellStroingFeature:4f46e00716d142e2aa3e2d3ada1c4dc7' = 'ArmorEnchantments+<>c__DisplayClass10_0/<createSpellStoring>b__1'
    'CharacterWeaponSpellStroingFeature:291391f0e1f94c908b7e6afd42f51786' = 'WeaponEnchantments+<>c__DisplayClass26_0/<createSpellStoring>b__1'
    'AidAnotherFeature:b885901f47a94a0286f59ba38696afc7' = 'Rebalance+<>c__DisplayClass9_0/<createAidAnother>b__2'
    'RejectRageFeature:832d1e823bac492593272326244766e9' = 'CleanUp+<>c__DisplayClass4_0/<addRageRejection>b__0'
    'DismissSpellAbilityFeature:b11206110fde4d8db12148284e4e8ede' = 'DismissSpells.Dismiss+<>c/<create>b__1_0'
}
$script:KmcOwnRage = 'RejectRageActivatableAbility:99ac2e97296b4cb8a616f2509ff84abc'
$script:KmcOwnPostMvid = '8caab254-aacf-4811-8093-44b9184e6e53'

function Assert-KmcOwnLoader($Loader, $Request, [string]$Run, [string]$Scene, $ProcessId, [bool]$Minimal) {
    $obs = $Loader.observations
    foreach ($field in 'commit','dllSha256','dllMvid','branch') {
        if ($Loader.$field -isnot [string] -or !$Loader.$field -or $Loader.$field -cne $Request.$field) { throw "Wrong OWN loader $field." }
    }
    if ($Loader.runId -isnot [string] -or $Loader.runId -cne $Run -or $Loader.scenario -isnot [string] -or $Loader.scenario -cne $Scene -or
        $Loader.status -isnot [string] -or $Loader.status -cne 'PASS' -or $Loader.evidenceKind -isnot [string] -or $Loader.evidenceKind -cne 'runtime-loader-inventory' -or
        $obs.capturedInNativeProcess -isnot [bool] -or !$obs.capturedInNativeProcess -or !(Test-KmcPlanInteger $ProcessId) -or $ProcessId -le 0 -or
        !(Test-KmcPlanInteger $obs.processId) -or $obs.processId -ne $ProcessId -or $obs.modEntries -isnot [array] -or $obs.loadedAssemblies -isnot [array]) {
        throw 'Wrong OWN loader run or process.'
    }
    $mods = @($obs.modEntries | Where-Object { $_.id -eq 'CallOfTheWild' })
    $dlls = @($obs.loadedAssemblies | Where-Object { $_.name -eq 'CallOfTheWild' -or $_.mvid -eq $script:KmcOwnPostMvid })
    if ($Minimal) {
        if ($mods.Count -or $dlls.Count -or $obs.modEntries.Count -ne 1 -or $obs.modEntries[0].id -cne 'KingmakerMountedCombat') { throw 'Foreign OWN minimal inventory.' }
        return
    }
    if ($mods.Count -ne 1 -or $mods[0].id -isnot [string] -or $mods[0].id -cne 'CallOfTheWild' -or
        $mods[0].active -isnot [bool] -or !$mods[0].active -or $mods[0].enabled -isnot [bool] -or !$mods[0].enabled -or
        $dlls.Count -ne 1 -or $dlls[0].dynamic -isnot [bool] -or $dlls[0].dynamic -or $dlls[0].name -isnot [string] -or
        $dlls[0].name -cne 'CallOfTheWild' -or $dlls[0].mvid -isnot [string] -or $dlls[0].mvid -cne $script:KmcOwnPostMvid -or
        $dlls[0].sha256 -isnot [string] -or $dlls[0].sha256 -cne '4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915') { throw 'Unknown OWN post-load assembly.' }
}

function Get-KmcOwnPostLoadStack([string]$Module, [string]$Callback) {
    $native = '07fa1e4d-8618-41b3-9b8d-faa17d3b26f7/Kingmaker'
    $patch = '4dbb7cd6-acb5-43ef-8d7e-6fc104af5bdc/MonoMod.Utils.DynamicMethodDefinition/Kingmaker'
    "$Module/KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost/ObserveOwnGrant"
    "$Module/KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods/TacticianAddFactPostfix"
    "$patch.UnitLogic.FeatureCollection.AddFact_Patch1"
    "$native.UnitLogic.UnitHelper/AddFact"
    "$native.UnitLogic.UnitHelper/AddFact"
    "$script:KmcOwnPostMvid/CallOfTheWild.$Callback"
    "$script:KmcOwnPostMvid/CallOfTheWild.UnitDescriptor__PostLoad__Patch/Postfix"
    "$patch.EntitySystem.Entities.UnitEntityData.PostLoad_Patch4"
    "$native.EntitySystem.SceneEntitiesState/PostLoad"
}

function Get-KmcOwnExpectedLoad($Saved, $Party, $Request, $Witness) {
    $minimal = Test-KmcOwnMinimal $Request.runId
    if ($Request.runId -cin 'cav08-mammoth-cold-01','cav08-mammoth-cold-02','cav08-mammoth-cold-03','cav08-mammoth-cold-04') {
        if ($Request.scenario -cne 'cavalier-mammoth-cold' -or $minimal -or $Request.cavalierCold.producerRunId -cne $Request.runId.Replace('mammoth-cold','mammoth-save')) { throw 'Wrong Mammoth comparison route.' }
        Assert-KmcOwnLoader $Witness.writer $Request $Request.cavalierCold.producerRunId 'cavalier-mammoth-save' $Witness.writerProcess $false
        Assert-KmcOwnLoader $Witness.reader $Request $Request.runId 'cavalier-mammoth-cold' $Witness.readerProcess $false
    } else {
        Assert-KmcOwnLoader $Witness.writer $Request $Request.cavalierCold.producerRunId 'cavalier-plan' $Witness.writerProcess $minimal
        Assert-KmcOwnLoader $Witness.reader $Request $Request.runId 'cavalier-own-cold' $Witness.readerProcess $minimal
    }
    $id = $Party.hostile
    if ($id -isnot [string] -or !$id -or $id -cne $Request.cavalierCold.chargeTargetId) { throw 'Wrong kept actor.' }
    $old = Get-KmcOwnUnit $Saved $id 'the saved hostile'
    if ($old.blueprint -isnot [string] -or $old.blueprint -cne 'AnimalCompanionUnitMammoth:e7aa96d15a45238438ae4cfb476f6bb9' -or
        $old.toggles -isnot [array] -or $old.toggles.Count) { throw 'Wrong kept Mammoth or prior toggle.' }
    $trace = $Party.first.grants
    $count = if ($minimal) { 0 } else { $script:KmcOwnPostLoad.Count }
    if ($trace -isnot [array] -or $trace.Count -ne $count) { throw 'Wrong post-load grant count.' }
    $lines = ConvertTo-Json -InputObject $trace -Compress -Depth 6
    foreach ($phase in 'settled','later','final') {
        if ($Party.$phase.grants -isnot [array] -or ![string]::Equals($lines,(ConvertTo-Json -InputObject $Party.$phase.grants -Compress -Depth 6),[StringComparison]::Ordinal)) { throw "Changed grant trace at $phase." }
    }
    if ($minimal) { return $Saved }
    $new = $old | Select-Object -Property *
    $n = 0
    foreach ($feature in $script:KmcOwnPostLoad.Keys) {
        $row = $trace[$n++]
        if ($row -isnot [array] -or $row.Count -ne 6 -or $row[0] -isnot [string] -or $row[0] -cne $id -or
            !(Test-KmcPlanInteger $row[1]) -or $row[1] -lt 1 -or $row[1] -gt $Party.first.frame -or $row[1] -ne $trace[0][1] -or
            $row[2] -isnot [string] -or ![string]::Equals($row[2],$feature,[StringComparison]::Ordinal) -or
            !(Test-KmcPlanInteger $row[3]) -or $row[3] -ne 1 -or $null -ne $row[4] -or $row[5] -isnot [array]) { throw 'Unattributed post-load grant.' }
        $stack = @(Get-KmcOwnPostLoadStack $Request.dllMvid $script:KmcOwnPostLoad[$feature])
        if ($row[5].Count -lt $stack.Count -or $row[5].Count -gt 24) { throw 'Incomplete post-load trace.' }
        for ($i=0; $i -lt $stack.Count; $i++) {
            if ($row[5][$i] -isnot [string] -or ![string]::Equals($stack[$i],$row[5][$i],[StringComparison]::Ordinal)) { throw 'Wrong post-load callback chain.' }
        }
        $guid = $feature.Split(':')[1]
        if (@($old.features | Where-Object { $_ -like "*:$guid`:*" }).Count) { throw 'Post-load feature already owned.' }
        $new.features = @($new.features) + @("$feature`:1")
        $links = @()
        if ($feature.StartsWith('RejectRageFeature:',[StringComparison]::Ordinal)) { $links = ,@($script:KmcOwnRage,$true) }
        $new.origins = @($new.origins) + ,@($feature,1,$null,$links)
    }
    $new.toggles = ,@($script:KmcOwnRage,$false)
    $expected = $Saved | Select-Object -Property *
    $expected.units = @($Saved.units | ForEach-Object { if ($_.id -ceq $id) { $new } else { $_ } })
    return $expected
}

# A separate, unscored control. Only the Mammoth and the two Divine Mount
# Paladins are compared here. The OWN plan still requires its mounted eight.
function Assert-KmcMammothState($State, $Writer, [string]$Phase) {
    $p = $Writer.public
    $first = $Phase -ceq 'first'
    Assert-KmcOwnRecord $State $Phase -Whole -Calm:(!$first) -Comparison
    if ($State.turnBased -or $State.inCombat -or !$State.peaceful -or
        $State.pairs -isnot [array] -or $State.pairs.Count -or !(Test-KmcPlanInteger $State.frame) -or $State.frame -lt 1 -or
        $State.classes -isnot [array] -or $State.classes.Count -ne 6) { throw "Wrong comparison world at $Phase." }
    $ids = @($Writer.world.mainActor,$p.horseRider,$p.horse,$p.dogRider,$p.dog,$p.hostile)
    if (@($ids | Sort-Object -Unique).Count -ne 6) { throw 'Duplicate comparison actor.' }
    foreach ($id in $ids) {
        $u = Get-KmcOwnUnit $State $id $Phase
        $sheet = @($State.classes | Where-Object { $_.id -ceq $id })
        if ($sheet.Count -ne 1) { throw "Wrong class rows at $Phase." }
        Read-KmcPublicNumber $sheet[0] 'cavalier' 0
        if ($id -cin $p.horseRider,$p.dogRider) {
            Read-KmcPublicNumber $sheet[0] 'paladin' 5
            $horse = $id -ceq $p.horseRider
            $petId = if ($horse) { $p.horse } else { $p.dog }
            $blueprint = if ($horse) { $KmcPublicMounts.Horse } else { $KmcPublicMounts.RidingDog }
            $pet = Get-KmcOwnUnit $State $petId $Phase
            if ($u.level -ne 5 -or $u.pet -cne $petId -or $pet.master -cne $id -or $pet.level -ne 5 -or
                (Get-KmcOwnBlueprint $pet.blueprint) -cne $blueprint) { throw "Wrong Divine Mount at $Phase." }
        }
    }
    $kept = Get-KmcOwnUnit $State $p.hostile $Phase
    if ($kept.blueprint -cne 'AnimalCompanionUnitMammoth:e7aa96d15a45238438ae4cfb476f6bb9' -or $kept.master -or $kept.pet) {
        throw "Wrong kept Mammoth at $Phase."
    }
}

function Assert-KmcComparisonClock($Before,$State,[string]$Phase) {
    if ($State.frame -le $Before.frame) { throw "Wrong Mammoth sequence at $Phase." }
    if ($Phase -ceq 'later' -and $State.gameSeconds - $Before.gameSeconds -lt 1) { throw 'The Mammoth comparison clock stood still.' }
}

function Assert-KmcMammothGame($Request,$Holder,$Producer) {
    $writer = $Request.scenario -ceq 'cavalier-mammoth-save'
    $w = if ($writer) { $Holder } else { $Producer.cavalierIsolatedCreate }
    $p = $Holder.public
    Assert-KmcPublicOffer $p
    Assert-KmcPartyPeace $p.peace
    foreach ($id in 'KingmakerMountedCombat','CallOfTheWild','KingmakerGunslinger','ProperFlanking2') {
        if ($p.mods -cnotcontains $id) { throw "Missing comparison mod $id." }
    }
    $at = $w.public.atSave
    $until = (Get-KmcOwnNumber $at.gameSeconds 'Mammoth write') + $script:KmcOwnHorizon
    Set-KmcOwnProtected $at 'Mammoth write'
    $before = $null
    if ($writer) {
        Read-KmcPublicNumber $Holder 'stage' 60
        Read-KmcPublicNumber $Holder 'world.autosaveWrites' 1
        foreach ($flag in 'removed','injected.noLoot','injected.noXp','injected.hostile') { Read-KmcPublicFlag $p $flag $true }
        if ($p.injected.group -cne ('KMC.RuntimeHostile.'+$Request.runId) -or $p.injected.blueprint -cne 'e7aa96d15a45238438ae4cfb476f6bb9' -or
            $Holder.manual.fileName -cne 'Manual_1_KMC_CAV.zks' -or $Holder.manual.gameId -cne $Holder.world.gameId -or
            $Holder.manual.area -cne $Holder.world.area -or $Holder.manual.sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'Wrong comparison Manual or injection.' }
        $phases = 'atSave','committed'
    } else {
        Read-KmcPublicNumber $Holder 'stage' 7
        $s = $Request.cavalierCold
        $saved = Get-KmcOwnNumber $p.savedGameSeconds 'comparison serialized time'
        if ($Producer.status -cne 'PASS' -or $Producer.runId -cne $s.producerRunId -or $Producer.scenario -cne 'cavalier-mammoth-save' -or
            $s.manual.sha256 -cne $w.manual.sha256 -or $s.manual.gameId -cne $w.world.gameId -or $s.manual.area -cne $w.world.area -or
            $Holder.world.gameId -cne $s.manual.gameId -or $Holder.world.area -cne $s.manual.area -or
            $Holder.world.mainActor -cne $s.mainId -or $s.mainId -cne $w.world.mainActor -or
            $s.ownerId -cne $w.public.horseRider -or $s.petId -cne $w.public.horse -or $s.pawOwnerId -cne $w.public.dogRider -or
            $s.pawPetId -cne $w.public.dog -or $s.chargeTargetId -cne $w.public.hostile -or $p.hostile -cne $s.chargeTargetId -or
            @($p.files.PSObject.Properties).Count -ne 1 -or $p.files.'Manual_1_KMC_CAV.zks' -cne $w.manual.sha256 -or
            $saved -lt $at.gameSeconds - 0.001 -or $saved -gt $w.public.committed.gameSeconds + 0.001 -or
            $p.first.gameSeconds -lt $saved - 0.001 -or $p.first.gameSeconds -gt $saved + 2 -or
            !(Test-KmcPublicSame $p.modVersions $w.public.modVersions)) { throw 'Wrong Mammoth source, roster, actors or load time.' }
        $phases = 'first','settled','later','final'
    }
    foreach ($phase in $phases) {
        $state = $p.$phase
        Assert-KmcMammothState $state $w $phase
        if ($null -ne $before) {
            Assert-KmcComparisonClock $before $state $phase
            Assert-KmcOwnSame $before $state $until $phase -Whole
        }
        $before = $state
    }
}

function Get-KmcComparisonInventory([string]$Folder,$Request,$Game) {
    $run = $Request.runId; $scene = $Request.scenario
    $manifestPath = Join-Path $Folder 'runtime-artifacts.json'
    Assert-KmcNotReparsePoint $manifestPath 'comparison manifest'
    Assert-KmcNotHardLink $manifestPath 'comparison manifest'
    Assert-KmcManifestJsonMembersUnique $manifestPath 'comparison manifest'
    $manifest = Read-KmcJson $manifestPath
    if ($scene -cnotin 'cavalier-mammoth-save','cavalier-mammoth-cold' -or (Get-KmcPublicPlannedScenario $run) -cne $scene -or
        [IO.Path]::GetFullPath($Request.evidenceRoot) -cne [IO.Path]::GetFullPath($Folder) -or
        $manifest.runId -cne $run -or $manifest.scenario -cne $scene -or $Game.runId -cne $run -or $Game.scenario -cne $scene -or
        $manifest.artifacts -isnot [array] -or $manifest.artifacts.Count -ne 1) { throw 'Wrong comparison manifest.' }
    $loader = Read-KmcChunk7ManifestArtifact $Request $manifest 'runtime-loader-inventory.json' 'runtime-loader-inventory'
    Assert-KmcOwnLoader $loader $Request $run $scene $Game.processId $false
    $p = if ($scene -ceq 'cavalier-mammoth-save') { $Game.cavalierIsolatedCreate.public } else { $Game.cavalierIsolatedCold.public }
    $ids = @($loader.observations.modEntries | Where-Object { $_.active -eq $true } | ForEach-Object { $_.id } | Sort-Object)
    if (($ids -join '|') -cne (@($p.mods | Sort-Object) -join '|')) { throw 'Wrong Mammoth loader roster.' }
    return $loader
}

# Only the fresh non-Cavalier campaign lacks a crafting timer at the
# save. CraftMagicItems 2.1.0 PlayerPostLoadPatch requests its timer for
# the main character. Predict that single row, never filter the observed
# effects. Buff rows do not include a callback stack like feature grants do.
function Get-KmcMammothTimerBaseline($Expected,$Writer,$Reader,$Request,$Witness) {
    $main = $Request.cavalierCold.mainId
    if ($Request.scenario -cne 'cavalier-mammoth-cold' -or $main -isnot [string] -or !$main -or $main -ceq $Reader.hostile) {
        throw 'Wrong crafting timer route or recipient.'
    }
    $name = 'CraftMagicItems'
    $mvid = '7037fb10-06b7-47b8-8334-2127f6eccdb0'
    $hash = 'f7c06f32f18932e67bd8e36fa380bf593ec1e88a262c9f9ddb0812bc1d8b209a'
    foreach ($side in 'writer','reader') {
        $world = if ($side -ceq 'writer') { $Writer } else { $Reader }
        $obs = $Witness.$side.observations
        $versions = @($world.modVersions | Where-Object { $_.id -eq $name })
        $mods = @($obs.modEntries | Where-Object { $_.id -eq $name })
        $dlls = @($obs.loadedAssemblies | Where-Object { $_.name -eq $name -or $_.mvid -eq $mvid -or $_.sha256 -eq $hash })
        if ($versions.Count -ne 1 -or $versions[0].id -isnot [string] -or $versions[0].id -cne $name -or
            $versions[0].version -isnot [string] -or $versions[0].version -cne '2.1.0' -or
            $mods.Count -ne 1 -or $mods[0].id -isnot [string] -or $mods[0].id -cne $name -or
            $mods[0].active -isnot [bool] -or !$mods[0].active -or $mods[0].enabled -isnot [bool] -or !$mods[0].enabled -or
            $dlls.Count -ne 1 -or $dlls[0].name -isnot [string] -or $dlls[0].name -cne $name -or
            $dlls[0].dynamic -isnot [bool] -or $dlls[0].dynamic -or $dlls[0].mvid -isnot [string] -or $dlls[0].mvid -cne $mvid -or
            $dlls[0].sha256 -isnot [string] -or $dlls[0].sha256 -cne $hash) { throw "Wrong crafting timer inventory on $side." }
    }
    $key = 'GlitterdustBlindnessBuff(Clone):52e4be2ba79c8c94d907bdbaf23ec15f#CraftMagicItems(timer)'
    foreach ($phase in 'atSave','committed','first','settled','later','final') {
        $before = $phase -cin 'atSave','committed'
        $state = if ($before) { $Writer.$phase } else { $Reader.$phase }
        $actor = Get-KmcOwnUnit $state $main $phase
        if ($actor.blueprint -isnot [string] -or $actor.blueprint -cne 'PregenFighterLevel1:b5625271e8820de42ae05f1e5d05ec9b') {
            throw "Wrong crafting timer actor at $phase."
        }
        $count = 0
        foreach ($unit in $state.units) {
            foreach ($row in $unit.buffs) {
                if ($row[0] -notlike '*#CraftMagicItems(timer)*') { continue }
                if ($unit.id -cne $main -or $row -isnot [array] -or $row.Count -ne 5 -or
                    $row[0] -isnot [string] -or ![string]::Equals($row[0],$key,[StringComparison]::Ordinal) -or
                    $row[1] -isnot [string] -or ![string]::Equals($row[1],$main,[StringComparison]::Ordinal) -or
                    $null -ne $row[2] -or !(Test-KmcPlanInteger $row[3]) -or $row[3] -ne 1 -or $null -ne $row[4]) {
                    throw "Wrong crafting timer row at $phase."
                }
                $count++
            }
        }
        if ($count -ne [int](!$before)) { throw "Wrong crafting timer count at $phase." }
    }
    $copy = $Expected | Select-Object -Property *
    $owner = (Get-KmcOwnUnit $Expected $main 'comparison baseline') | Select-Object -Property *
    $owner.buffs = @($owner.buffs) + ,@($key,$main,$null,1,$null)
    $copy.units = @($Expected.units | ForEach-Object { if ($_.id -ceq $main) { $owner } else { $_ } })
    return $copy
}

function Assert-KmcMammothLoad($Request,$Producer,$Game,$Witness) {
    $p = $Game.cavalierIsolatedCold.public
    $q = $Producer.cavalierIsolatedCreate.public
    Set-KmcOwnProtected $q.atSave 'comparison baseline'
    $expected = Get-KmcOwnExpectedLoad $q.atSave $p $Request $Witness
    $expected = Get-KmcMammothTimerBaseline $expected $q $p $Request $Witness
    Assert-KmcOwnSame $expected $p.first ($q.atSave.gameSeconds + $script:KmcOwnHorizon) 'the non-Cavalier save and load' -Whole
}

function Assert-KmcCavalierOwnCold($Request, $Cold, $Producer, $Witness = $null) {
    if (Test-KmcMarkReload $Request.runId) { Assert-KmcPaidLineage $Request $Cold $Producer $Witness; return }
    $p = $Cold.party; $step = @($Producer.plan.steps | Where-Object { $_.do -ceq 'save' }); $q = if ($step.Count -eq 1) { $step[0].result } else { $null }
    Invoke-KmcPartySteps @(
        { if ($null -eq $q -or !(Test-KmcOwnPair $Request.runId $Request.cavalierCold.producerRunId) -or $Producer.runId -cne $Request.cavalierCold.producerRunId -or $Producer.foe.id -cne $p.hostile -or
            $Request.cavalierCold.manual.sha256 -cne $Producer.checkpoint.manual.sha256) { throw 'The cold run does not read its own producer.' } }
        { Set-KmcOwnProtected $q.atSave 'the record at the save'; $until = [double]$q.atSave.gameSeconds + $script:KmcOwnHorizon
          $expected = $q.atSave
          if (Test-KmcLionReload $Request.runId) {
              Assert-KmcLionTransfer $q.atSave $p.first $q.atSave.pairs[0] -Minimal:(Test-KmcOwnMinimal $Request.runId)
              Assert-KmcLionRetirement $Producer $p
          }
          elseif ((Get-KmcCavalierPassage $Request.runId) -or $Request.runId -cin 'cav08-own-cold-19','cav08-own-cold-20','cav08-own-cold-21','cav08-own-cold-22','cav08-own-cold-23','cav08-own-cold-24','cav08-own-cold-25','cav08-own-cold-26',
            'cav08-own-cold-27','cav08-own-cold-28','cav08-own-cold-29','cav08-own-cold-30','cav08-own-cold-31','cav08-own-cold-32','cav08-own-cold-33','cav08-own-cold-34' -or $null -ne $q.atSave.PSObject.Properties['weaponFocus']) {
              Assert-KmcOwnWeaponFocus $Producer.plan @($q.atSave,$q.committed,$p.first,$p.settled,$p.later,$p.final)
          }
          $kind = Get-KmcCavalierPassage $Request.runId
          if ($kind -and ($null -eq $Witness -or $p.transfer.pid -ne $Witness.readerProcess)) { throw 'The passage process differs from its loader.' }
          if ($null -ne $Witness) { $expected = Get-KmcOwnExpectedLoad $q.atSave $p $Request $Witness }
          Assert-KmcOwnSame $expected $p.first $until 'the save and load' -Whole }
        { $saved = Get-KmcOwnNumber $p.savedGameSeconds 'serialized clock'
          if ($saved -lt [double]$q.atSave.gameSeconds - 0.001 -or $saved -gt [double]$q.committed.gameSeconds + 0.001) { throw 'The serialized game clock is not the producer''s write.' }
          if ([double]$p.first.gameSeconds - $saved -gt 2) { throw 'The first record is later than the load explains.' } }
        { $pair = $(if ($q.atSave.pairs -is [array] -and $q.atSave.pairs.Count -eq 1 -and (Test-KmcOwnPairIdentity $q.atSave.pairs[0])) { @($q.atSave.pairs)[0] } else { throw 'The save run holds no single pair.' }); $back = Get-KmcOwnLoadedPair $p; foreach ($field in 'rider','mount','id','generation') { if ([string]$back.pair.$field -cne [string]$pair.$field) { throw "The load brought back another pair: its $field is $($back.pair.$field), not $($pair.$field)." } } }
    ) @('lineage','persistence','clock','pair')
}
