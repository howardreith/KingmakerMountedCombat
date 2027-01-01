param($Run)
# Two retrainings into a Druid with a stock companion whose next level is Cavalier with that same animal (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The bars: scripts/runtime/RetrainBars.ps1.
. (Join-Path $PSScriptRoot '../RetrainBars.ps1')
$smilodon = '8a6986e17799d7d4b90f0c158b31c5b9'; $order = @{ 'to-smilodon' = 'Lion'; 'second-smilodon' = 'Paw' }; $of = @{ 'to-smilodon' = 'rider'; 'second-smilodon' = 'second' }
function Get-Retraining([string]$Step) {
    $result = (Get-KmcPlanRow $Run $Step).result; $animals = @($result.mount)
    if ($animals.Count -ne 2 -or !$animals[0] -or !$animals[1] -or $animals[0] -ceq $animals[1]) { throw "$Step brought no new animal." }
    return @{ result = $result; animal = [string]$animals[1]; old = [string]$animals[0]; id = [string]$Run.units.($of[$Step]).id; windows = @($result.nextLevels); levels = @($result.levels) }
}
# One character as the level window or the world has him: his level, his class, and the companion he is linked to.
function Assert-Owner($Owner, [int]$Level, [int]$Cavalier, [string]$Order, [string]$Animal, [string]$What) {
    $orders = @(Get-KmcPlanField $Owner 'orders')
    if ($Owner.level -ne $Level -or $Owner.cavalier -ne $Cavalier -or $Owner.continues -ne $Cavalier -or ($orders -join '+') -cne $Order) { throw "$What is level $($Owner.level) with Cavalier $($Owner.cavalier), $($orders -join '+') and the continued companion $($Owner.continues) time(s)." }
    if ([string]$Owner.linked -cne $Animal) { throw "$What is linked to '$($Owner.linked)', not to the new animal." }
    if ($Owner.sources -ne 1) { throw "$What has $($Owner.sources) sources of a companion." }
}
function Assert-Preview($Preview, $Way, [string]$Step, [string]$What) {
    if ($Preview.complete -ne $true -or [string]$Preview.class -cne 'CavalierClass') { throw "$What is no complete level of Cavalier." }
    Assert-Owner $Preview.copy 2 1 $order[$Step] $Way.animal "$What, the copy,"
    Assert-Owner $Preview.unit 1 0 '' $Way.animal "$What, the character,"
}
Case 'KI10A1 the second level opens with the link to the new animal, and Cavalier may be taken' {
    foreach ($step in 'to-smilodon','second-smilodon') {
        $way = Get-Retraining $step; $count = $(if ($step -ceq 'to-smilodon') { 2 } else { 1 })
        if ($way.windows.Count -ne $count) { throw "$step opened the next level $($way.windows.Count) time(s), not $count." }
        foreach ($window in $way.windows) {
            if ($window.level -ne 2) { throw "$step opened level $($window.level)." }
            foreach ($who in 'linked','copy') { if ([string]$window.$who -cne $way.animal) { throw "$step opened level 2 without the link to the new animal ($who)." } }
            foreach ($when in 'row','click') { if ((Get-KmcPlanField $window $when) -isnot [bool] -or !$window.$when) { throw "$step bars Cavalier at level 2 ($when)." } }
        }
    }
    if ((Get-Retraining 'to-smilodon').animal -ceq (Get-Retraining 'second-smilodon').animal) { throw 'Both retrainings name the same animal.' }
}
Case 'KI10A1 the window that was closed changed nothing, and the one opened again shows the same level' {
    $way = Get-Retraining 'to-smilodon'; $first = $way.windows[0]; $again = @(Get-KmcPlanField $way.windows[1] 'previews')
    if ($null -eq (Get-KmcPlanField $first 'tried') -or $again.Count -ne 2) { throw 'The level was not filled twice.' }
    foreach ($k in 0, 1) { Assert-Preview $again[$k] $way 'to-smilodon' "Window $($k + 1)" }
    if ((ConvertTo-Json $again[0] -Depth 6 -Compress) -cne (ConvertTo-Json $again[1] -Depth 6 -Compress)) { throw 'The window opened again shows another level than the first one.' }
    if ((@($first.tried.choices) -join '|') -cne (@($way.levels[1].choices) -join '|')) { throw 'The level taken is not the one that was filled first.' }
    $closed = Get-KmcPlanField $first 'closed'; if ($null -eq $closed -or $closed.due -ne $true) { throw 'After closing the window the level was no longer due.' }
    Assert-Owner $closed.unit 1 0 '' $way.animal 'After closing the window the character'
    if ((@($closed.animals) -join '+') -cne $way.animal) { throw "After closing the window the character has the animals $(@($closed.animals) -join '+')." }
}
Case 'KI10A1 Cavalier is taken with the one companion the character already has' {
    foreach ($step in 'to-smilodon','second-smilodon') {
        $way = Get-Retraining $step
        if ((@($way.levels | ForEach-Object { [string]$_.class }) -join '+') -cne 'DruidClass+CavalierClass') { throw "$step took the levels $(@($way.levels | ForEach-Object { [string]$_.class }) -join '+')." }
        $shown = @(Get-KmcPlanField $way.windows[-1] 'previews')[-1]; Assert-Preview $shown $way $step "$step, the window,"
        Assert-Owner $way.result.after 2 1 $order[$step] $way.animal "$step, the character,"
        if ((@($way.result.after.spawned) -join '+') -cne $way.animal -or (@($way.result.animals) -join '+') -cne $way.animal) { throw "$step left the animals $(@($way.result.animals) -join '+') and the granted $(@($way.result.after.spawned) -join '+'), not the one." }
        if ([string]$way.result.companion.blueprint -cne $smilodon -or [string]$way.result.companion.master -cne $way.id) { throw "$step did not bring his own Smilodon." }
    }
}
Case 'KI10A3 another companion starts with one fresh Mount button; the ability on its old place stays' {
    $way = Get-Retraining 'to-smilodon'; $drag = (Get-KmcPlanRow $Run 'drag').result; $filled = Get-KmcPlanField $way.windows[0] 'filled'
    if ((Get-KmcMountPlace $drag.bars $way.id 'The drag') -ne 12 -or $drag.from -eq 12) { throw 'The Mount button was not dragged to its new place.' }
    if ($null -eq $filled -or $filled.index -ne 12 -or [string]$filled.id -ceq $script:KmcMountControl) { throw 'Nothing else was put on the old place of the Mount button.' }
    $place = Get-KmcMountPlace $way.result.bars $way.id 'The retraining'; if ($place -lt 0 -or $place -eq 12) { throw "The new companion's Mount button is at $place." }
    $there = @((Get-KmcBar $way.result.bars $way.id 'The retraining') | Where-Object { $_.index -eq 12 })
    if ($there.Count -ne 1 -or [string]$there[0].id -cne [string]$filled.id -or $there[0].live -ne $true -or [string]$there[0].unit -cne $way.id) { throw 'The ability on the old place of the Mount button did not stay.' }
    if ((Get-KmcMountPlace (Get-KmcPlanRow $Run 'other-dog').result.bars ([string]$Run.units.second.id) 'The other dog') -lt 0) { throw 'A new dog of the same kind brought no Mount button.' }
}
Case 'KI10A3 a Mount button taken off stays off, and one that is moved stays through a level' {
    $second = Get-Retraining 'second-smilodon'; $rider = Get-Retraining 'to-smilodon'; $save = (Get-KmcPlanRow $Run 'save').result.barsAtSave
    if ((Get-KmcMountPlace (Get-KmcPlanRow $Run 'off').result.bars $second.id 'Taking it off') -ne -1) { throw 'The Mount button was not taken off.' }
    foreach ($at in @('The second retraining', $second.result.bars), @('The save', $save)) { if ((Get-KmcMountPlace $at[1] $second.id $at[0]) -ne -1) { throw "$($at[0]) put back the Mount button the player had taken off." } }
    $level = (Get-KmcPlanRow $Run 'level').result
    if ((Get-KmcMountPlace (Get-KmcPlanRow $Run 'drag-again').result.bars $rider.id 'The second drag') -ne 13 -or $level.sheet.level -ne 3) { throw 'The Mount button was not moved before the level.' }
    foreach ($at in @('The level', $level.bars), @('The save', $save)) {
        if ((Get-KmcMountPlace $at[1] $rider.id $at[0]) -ne 13) { throw "$($at[0]) moved the Mount button the player had placed." }
        $there = @((Get-KmcBar $at[1] $rider.id $at[0]) | Where-Object { $_.index -eq 12 }); if ($there.Count -ne 1 -or [string]$there[0].id -cne [string]$rider.windows[0].filled.id) { throw "$($at[0]) removed the other ability." }
    }
}
Case "KI10A3 nobody else's bar changes, and the save holds the bars as they stood" {
    $first = (Get-KmcPlanRow $Run 'drag').result.bars; $mine = @([string]$Run.units.rider.id, [string]$Run.units.second.id)
    $others = @($first.PSObject.Properties | ForEach-Object { $_.Name } | Where-Object { $mine -cnotcontains $_ }); if (-not $others.Count -or $others -cnotcontains [string]$Run.units.owner.id) { throw 'No other character''s bar was read.' }
    foreach ($step in 'to-smilodon','drag-again','level','other-dog','off','second-smilodon','save') {
        $result = (Get-KmcPlanRow $Run $step).result; $bars = $(if ($step -ceq 'save') { $result.barsAtSave } else { $result.bars })
        foreach ($id in $others) { [void](Get-KmcMountPlace $bars $id $step); if ((Get-KmcBarText (Get-KmcBar $bars $id $step)) -cne (Get-KmcBarText (Get-KmcBar $first $id 'The start'))) { throw "$step changed the bar of $id." } }
    }
    if ((Get-KmcPlanRow $Run 'save').result.saved.mounted -ne $true) { throw 'The save does not hold the mounted rider.' }
}
