# The action bars of a party around a retraining, a save and its load (plan bearboar-smilodon-saveretrain, cold run smilodon-saveretrain; RuntimeAutomationHost.RetrainNext.cs).
# A bar is every place that holds anything: what, whose, and for an ability whether the place casts the very one its owner has now.
function Test-KmcRetrainCold([string]$RunId) { return [string](Get-KmcBearBoarProducer $RunId) -clike '*-saveretrain-*' }
$script:KmcMountControl = '26151090ad4744ea96dbb7e0537a4a7f'
# The two abilities behind the one public button: they belong on no bar.
$script:KmcHiddenControls = 'f053faad986631688defa003cd7bda0e','3af2b81f4d72bbb30501fa730fcdf36e'
$script:KmcRetrainUnits = 'rider','second','owner','main'
function Get-KmcBar($Bars, [string]$Unit, [string]$What) {
    $bar = $(if ($null -eq $Bars -or -not $Unit) { $null } else { $Bars.PSObject.Properties[$Unit] })
    if ($null -eq $bar) { throw "$What does not show the bar of $Unit." }
    # An empty bar is written as an empty list. Nothing at all, or a place that is nothing, is a bar that was not read.
    if ($bar.Value -isnot [array] -or @($bar.Value | Where-Object { $null -eq $_ }).Count) { throw "$What does not show the bar of $Unit as a list of places." }
    $rows = @($bar.Value); $places = @($rows | ForEach-Object { $_.index })
    if (@($places | Where-Object { -not (Test-KmcPlanInteger $_) -or $_ -lt 0 }).Count -or @($places | Select-Object -Unique).Count -ne $places.Count) { throw "$What names a place of a bar twice, or none." }
    if (@($rows | Where-Object { (Get-KmcPlanField $_ 'bad') -isnot [bool] }).Count) { throw "$What does not say whether a place is good." }
    # A place the game calls bad is one thing; an ability whose place could not be read may be a stale button, and is never passed over.
    $unread = @($rows | Where-Object { $null -ne (Get-KmcPlanField $_ 'fault') -and [string]$_.kind -clike '*Ability' }); if ($unread.Count) { throw "$What could not read the ability '$(Get-KmcPlanField $unread[0] 'id')' at $($unread[0].index) on the bar of ${Unit}: $($unread[0].fault)." }
    return ,$rows
}
# The bars of exactly the four characters of the run: a bar more or less is a party this reader was not written for.
function Assert-KmcBarParty($Bars, $Units, [string]$What) {
    $want = @($script:KmcRetrainUnits | ForEach-Object { [string]$Units.$_.id } | Sort-Object); $seen = @(if ($null -ne $Bars) { $Bars.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object })
    if (@($want | Where-Object { $_ } | Select-Object -Unique).Count -ne 4 -or ($want -join ',') -cne ($seen -join ',')) { throw "$What shows the bars of other characters than the four of the run." }
}
# Every Mount button of one bar: each has to be his own, cast by him, and live. Its one place, or -1 for a bar without one.
function Get-KmcMountPlace($Bars, [string]$Unit, [string]$What) {
    $all = Get-KmcBar $Bars $Unit $What
    if (@($all | Where-Object { [string](Get-KmcPlanField $_ 'id') -cin $script:KmcHiddenControls }).Count) { throw "$What shows one of the abilities behind the Mount button on the bar of $Unit." }
    $rows = @($all | Where-Object { [string](Get-KmcPlanField $_ 'id') -ceq $script:KmcMountControl })
    if ($rows.Count -gt 1) { throw "$What shows $($rows.Count) Mount buttons on the bar of $Unit." }
    foreach ($row in $rows) { if (-not (Test-KmcOwnPlace $row $Unit)) { throw "$What shows a Mount button on the bar of $Unit that is not his own live one." } }
    return $(if ($rows.Count) { [int]$rows[0].index } else { -1 })
}
function Test-KmcOwnPlace($Row, [string]$Unit) { return [string]$Row.unit -ceq $Unit -and [string](Get-KmcPlanField $Row 'caster') -ceq $Unit -and (Get-KmcPlanField $Row 'live') -eq $true -and $Row.bad -eq $false }
function Get-KmcPlaceText($Row) { return (@($Row.index, $Row.kind, $Row.unit, (Get-KmcPlanField $Row 'id'), (Get-KmcPlanField $Row 'caster'), (Get-KmcPlanField $Row 'live')) -join ',') }
# One bar after something that was none of its business: whatever stood there stands there still, and its Mount button is where it was. The game itself fills free
# places when it first shows a character, and renews or empties a place it calls bad: neither counts, but no Mount button may come that way.
function Assert-KmcBarKept($Before, $After, [string]$Unit, [string]$What, [int[]]$Without = @(), [switch]$ButtonMoves) {
    $old = Get-KmcBar $Before $Unit "$What, before,"; $new = Get-KmcBar $After $Unit $What
    foreach ($row in $old) {
        if ($row.bad -eq $true -or $Without -ccontains [int]$row.index) { continue }
        $at = @($new | Where-Object { $_.index -eq $row.index }); $text = Get-KmcPlaceText $row
        if ($at.Count -ne 1 -or $at[0].bad -eq $true -or (Get-KmcPlaceText $at[0]) -cne $text) { throw "$What changed the bar of $Unit at $($row.index): it held $text." }
    }
    $was = Get-KmcMountPlace $Before $Unit "$What, before,"; $is = Get-KmcMountPlace $After $Unit $What
    if (-not $ButtonMoves -and $was -ne $is) { throw "$What changed the bar of ${Unit}: its Mount button went from $was to $is." }
}
# One named ability at one place, his own and live.
function Assert-KmcPlaceHolds($Bars, [string]$Unit, [int]$Index, [string]$Id, [string]$What) {
    $there = @((Get-KmcBar $Bars $Unit $What) | Where-Object { $_.index -eq $Index })
    if ($there.Count -ne 1 -or [string](Get-KmcPlanField $there[0] 'id') -cne $Id -or -not (Test-KmcOwnPlace $there[0] $Unit)) { throw "${What}: the other ability did not stay at $Index." }
}
# The stock grant of the Smilodon that a Druid takes: that feature made the animal, and the Cavalier's own never does.
$script:KmcRetrainGrant = '126712ef923ab204983d6f107629c895'
# The one companion of a character as the game stores it on both sides: one active source that made this very animal, the link, the master, and the rank its levels give.
function Assert-KmcOwned($Row, [string]$Owner, [string]$Pet, [string]$Blueprint, [int]$Level, [string]$What) {
    if ($null -eq $Row) { throw "$What has not exactly one companion from one source." }
    $o = Get-KmcPlanField $Row 'ownership'
    if ([string]$Row.id -cne $Pet -or [string]$Row.blueprint -cne $Blueprint) { throw "$What has the companion $($Row.id), not the one of this retraining." }
    if ([string](Get-KmcPlanField $Row 'feature') -cne $script:KmcRetrainGrant) { throw "$What has the companion from $(Get-KmcPlanField $Row 'feature'), not from the Druid's own choice." }
    if ($Row.ownerLevel -ne $Level -or $Row.rank -ne $Level) { throw "$What is level $($Row.ownerLevel) with a companion of rank $($Row.rank), not $Level and $Level." }
    # A companion of rank 2 or 3 is an animal of level 3 in this game (HorseCompanionProgressionPolicy).
    if (-not (Test-KmcPlanInteger (Get-KmcPlanField $Row 'level')) -or $Row.level -ne 3) { throw "$What has a companion of level $(Get-KmcPlanField $Row 'level'), not 3." }
    if ($null -eq $o -or [string]$o.owner -cne $Owner -or [string]$o.petId -cne $Pet -or [string]$o.spawnedId -cne $Pet -or [string]$o.masterId -cne $Owner -or [string]$o.master -cne $Owner -or $o.sources -ne 1 -or $o.active -ne $true -or
        (@($o.ofOwner) -join '+') -cne $Pet) { throw "$What and his companion do not name each other, or a second animal names him." }
}
# The load against the save: every bar holds what was saved, place for place, when it is first seen and at the end of the run, and the two retrained riders have
# their one companion, both ways, both times.
function Assert-KmcRetrainCold($B, $SaveResult, $Units) {
    $was = Get-KmcPlanField $SaveResult 'barsAtSave'; $now = Get-KmcPlanField $B 'bars'
    if ($null -eq $was -or $null -eq $now) { throw 'The bars were not read on both sides of the save.' }
    Assert-KmcBarParty $was $Units 'The save'
    foreach ($when in 'first','last') {
        $seen = Get-KmcPlanField $now $when; Assert-KmcBarParty $seen $Units "The load ($when)"
        foreach ($name in $script:KmcRetrainUnits) { Assert-KmcBarKept $was $seen ([string]$Units.$name.id) "The load ($when)" }
        $owned = Get-KmcPlanField (Get-KmcPlanField $now 'owned') $when; if ($null -eq $owned) { throw "The load does not say who has which companion ($when)." }
        foreach ($name in 'rider','second') {
            $id = [string]$Units.$name.id; $pet = [string]$Units.($name + 'Mount').id
            Assert-KmcOwned (Get-KmcPlanField $owned $id) $id $pet $script:KmcRetrainCat $(if ($name -ceq 'rider') { 3 } else { 2 }) "After the load ($when) $name"
        }
    }
    # Each look by itself may hold what the game filled in meanwhile; what the first one showed is still there at the last.
    foreach ($name in $script:KmcRetrainUnits) { Assert-KmcBarKept $now.first $now.last ([string]$Units.$name.id) 'The time after the load' }
    foreach ($name in 'rider','second') {
        $mine = @(Get-KmcPlanField $now.owners ([string]$Units.$name.id))
        if ($mine.Count -ne 1 -or [string]$mine[0] -cne [string]$Units.($name + 'Mount').id) { throw "After the load $name has the companions $($mine -join '+'), not the one he was saved with." }
    }
}
$script:KmcRetrainCat = '8a6986e17799d7d4b90f0c158b31c5b9'
# Whoever else, beside the rider whose pair was saved, has a companion the product seats at the end of that load: the other retrained rider, and nobody more.
# That these are the units the save run named is Assert-KmcRetrainCold's business.
function Get-KmcRetrainColdOwners($Cold, [string[]]$Known) {
    $bars = Get-KmcPlanField $Cold 'bars'; if ($null -eq $bars) { return }
    $last = Get-KmcPlanField (Get-KmcPlanField $bars 'owned') 'last'
    $more = @(if ($null -ne $last) { $last.PSObject.Properties | Where-Object { $Known -cnotcontains $_.Name -and $null -ne $_.Value } | ForEach-Object { $_.Name } })
    if ($more.Count -ne 1) { throw "The load of the two retrained riders ends with $($more.Count) further owner(s) of a companion, not one." }
    $more[0]
}
