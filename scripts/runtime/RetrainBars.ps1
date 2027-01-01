# The action bars of a party around a retraining, a save and its load (plan bearboar-smilodon-saveretrain, cold run smilodon-saveretrain; RuntimeAutomationHost.RetrainNext.cs).
# A bar is every place that holds anything: what, whose, and for an ability whether the place casts the very one its owner has now.
function Test-KmcRetrainCold([string]$RunId) { return [string](Get-KmcBearBoarProducer $RunId) -clike '*-saveretrain-*' }
$script:KmcMountControl = '26151090ad4744ea96dbb7e0537a4a7f'
function Get-KmcBar($Bars, [string]$Unit, [string]$What) {
    $bar = $(if ($null -eq $Bars) { $null } else { $Bars.PSObject.Properties[$Unit] })
    if ($null -eq $bar) { throw "$What does not show the bar of $Unit." }
    $rows = @($bar.Value | Where-Object { $null -ne $_ }); $places = @($rows | ForEach-Object { $_.index })
    if (@($places | Where-Object { -not (Test-KmcPlanInteger $_) -or $_ -lt 0 }).Count -or @($places | Select-Object -Unique).Count -ne $places.Count) { throw "$What names a place of a bar twice, or none." }
    return ,$rows
}
# Every Mount button of one bar: each has to be his own, cast by him, and live. Its one place, or -1 for a bar without one.
function Get-KmcMountPlace($Bars, [string]$Unit, [string]$What) {
    $rows = @((Get-KmcBar $Bars $Unit $What) | Where-Object { [string](Get-KmcPlanField $_ 'id') -ceq $script:KmcMountControl })
    if ($rows.Count -gt 1) { throw "$What shows $($rows.Count) Mount buttons on the bar of $Unit." }
    foreach ($row in $rows) { if ([string]$row.unit -cne $Unit -or [string]$row.caster -cne $Unit -or $row.live -ne $true) { throw "$What shows a Mount button on the bar of $Unit that is not his own live one." } }
    return $(if ($rows.Count) { [int]$rows[0].index } else { -1 })
}
function Get-KmcBarText($Rows, [int[]]$Without = @()) {
    return (@($Rows | Where-Object { $Without -cnotcontains [int]$_.index } | Sort-Object { [int]$_.index } | ForEach-Object { @($_.index, $_.kind, $_.unit, $_.id, (Get-KmcPlanField $_ 'caster'), (Get-KmcPlanField $_ 'live')) -join ',' }) -join ';')
}
# The load against the save: every bar is the saved one, place for place, when it is first seen and at the end of the run, and the retrained riders have their one companion.
function Assert-KmcRetrainCold($B, $SaveResult, $Units) {
    $was = Get-KmcPlanField $SaveResult 'barsAtSave'; $now = Get-KmcPlanField $B 'bars'
    if ($null -eq $was -or $null -eq $now) { throw 'The bars were not read on both sides of the save.' }
    $ids = @($was.PSObject.Properties | ForEach-Object { $_.Name })
    if ($ids.Count -lt 3) { throw 'The save run read fewer than three bars.' }
    foreach ($when in 'first','last') {
        $seen = Get-KmcPlanField $now $when; if ($null -eq $seen -or (@($seen.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object) -join ',') -cne (@($ids | Sort-Object) -join ',')) { throw "The load shows the bars of other characters than the save ($when)." }
        foreach ($id in $ids) {
            [void](Get-KmcMountPlace $seen $id "The load ($when)")
            $a = Get-KmcBarText (Get-KmcBar $was $id 'The save'); $z = Get-KmcBarText (Get-KmcBar $seen $id "The load ($when)")
            if ($a -cne $z) { throw "The bar of $id changed over the load ($when): $z, saved was $a" }
        }
    }
    foreach ($name in 'rider','second') {
        $id = [string]$Units.$name.id; $mine = @(Get-KmcPlanField $now.owners $id)
        if ($mine.Count -ne 1 -or [string]$mine[0] -cne [string]$Units.($name + 'Mount').id) { throw "After the load $name has the companions $($mine -join '+'), not the one he was saved with." }
    }
}
