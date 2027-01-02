param($Run)
# Two retrainings into a Druid with a stock companion whose next level is Cavalier with that same animal (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The bars: scripts/runtime/RetrainBars.ps1.
. (Join-Path $PSScriptRoot '../RetrainBars.ps1')
$smilodon = '8a6986e17799d7d4b90f0c158b31c5b9'; $order = @{ 'to-smilodon' = 'Lion'; 'second-smilodon' = 'Paw' }; $of = @{ 'to-smilodon' = 'rider'; 'second-smilodon' = 'second' }
$chosen = @{ 'to-smilodon' = @('CavalierOrderSelection=CavalierOrderLionProgression', 'CavalierMountSelection=CavalierMountContinue'); 'second-smilodon' = @('CavalierOrderSelection=CavalierOrderPawProgression', 'CavalierPawMountSelection=CavalierMountContinue') }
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
    if ((@(Get-KmcPlanField $Owner 'spawned') -join '+') -cne $Animal) { throw "$What has the granted $(@(Get-KmcPlanField $Owner 'spawned') -join '+'), not the new animal." }
}
# A record as text, its fields by name: in which order they were written does not matter.
function Get-Sorted($Value) {
    if ($Value -is [array]) { return '[' + (@($Value | ForEach-Object { Get-Sorted $_ }) -join ',') + ']' }
    if ($Value -isnot [Management.Automation.PSCustomObject]) { return ConvertTo-Json -InputObject $Value -Compress }
    return '{' + (@($Value.PSObject.Properties.Name | Sort-Object -CaseSensitive | ForEach-Object { $_ + '=' + (Get-Sorted $Value.$_) }) -join ';') + '}'
}
function Assert-Preview($Preview, $Way, [string]$Step, [string]$What) {
    if ($Preview.complete -ne $true -or [string]$Preview.class -cne 'CavalierClass') { throw "$What is no complete level of Cavalier." }
    foreach ($who in 'copy','unit') { if ([string](Get-KmcPlanField $Preview.$who 'id') -cne $Way.id) { throw "$What shows somebody else ($who)." } }
    Assert-Owner $Preview.copy 2 1 $order[$Step] $Way.animal "$What, the copy,"
    Assert-Owner $Preview.unit 1 0 '' $Way.animal "$What, the character,"
}
# What one filled window of the level offered as a companion: the one row that continues any animal. Every new animal, and for the Paw the row that continues a Riding Dog, was tried and refused.
function Assert-OnlyContinue($Level, [string]$Step, [string]$What) {
    $paw = $order[$Step] -ceq 'Paw'; $list = $(if ($paw) { 'CavalierPawMountSelection' } else { 'CavalierMountSelection' })
    $offered = @(Get-KmcPlanField $Level ($list + 'Offered')) -join ','; if ($offered -cne 'CavalierMountContinue') { throw "$What offers '$offered' as a companion." }
    $tried = @(Get-KmcPlanField $Level ($list + 'IllegalAttempts') | Where-Object { $null -ne $_ }); $want = @($KmcPlanMounts.Keys | ForEach-Object { "CavalierMount$_" }) + @(if ($paw) { 'CavalierMountContinueRidingDog' })
    if ((@($tried | ForEach-Object { [string]$_.name } | Sort-Object) -join ',') -cne (@($want | Sort-Object) -join ',')) { throw "$What refused $(@($tried | ForEach-Object { $_.name }) -join ', ')." }
    if (@($tried | Where-Object { $_.accepted -isnot [bool] -or $_.accepted }).Count) { throw "$What let a second companion be taken." }
}
Case 'KI10A1 the second level opens with the link to the new animal, and Cavalier may be taken' {
    foreach ($step in 'to-smilodon','second-smilodon') {
        $way = Get-Retraining $step; $count = $(if ($step -ceq 'to-smilodon') { 2 } else { 1 })
        if ($way.windows.Count -ne $count) { throw "$step opened the next level $($way.windows.Count) time(s), not $count." }
        foreach ($window in $way.windows) {
            if ($window.level -ne 2) { throw "$step opened level $($window.level)." }
            foreach ($who in 'linked','copy') { if ([string]$window.$who -cne $way.animal) { throw "$step opened level 2 without the link to the new animal ($who)." } }
            foreach ($when in 'row','settled','shown','click') { if ((Get-KmcPlanField $window $when) -isnot [bool] -or !$window.$when) { throw "$step bars Cavalier at level 2 ($when)." } }
        }
        # The window the game opens by itself stands before the new animal is among the game's units, the one opened again behind it. Without that the run does not show the case.
        for ($k = 0; $k -lt $count; $k++) {
            $by = $(if ($k -eq 0) { 'level' } else { 'button' }); $seen = Get-KmcPlanField $way.windows[$k] 'judged'
            if ([string](Get-KmcPlanField $way.windows[$k] 'by') -cne $by -or $null -eq $seen) { throw "$step, window $($k + 1), was opened by '$(Get-KmcPlanField $way.windows[$k] 'by')', not by the $by, or does not say where the animal stood." }
            $waiting = Get-KmcPlanField $seen 'waiting'; $unit = Get-KmcPlanField $seen 'unit'
            # A record without the answer is none: that the copy found nothing has to be written there.
            if ($null -eq $seen.PSObject.Properties['found']) { throw "$step, window $($k + 1), does not say whether the copy found the new animal." }
            # Read from the record itself: a function would hand a list of one or none on as its content.
            $found = $seen.PSObject.Properties['found'].Value
            if ($waiting -ne (1 - $k) -or $unit -ne $k -or $(if ($k -eq 0) { $null -ne $found } else { $found -isnot [string] -or $found -cne $way.animal })) { throw "$step, window $($k + 1): the new animal waits $waiting time(s), is there $unit time(s) and is found as '$found'." }
            if ((@(Get-KmcPlanField $seen 'spawned') -join '+') -cne $way.animal) { throw "$step, window $($k + 1), names the granted $(@(Get-KmcPlanField $seen 'spawned') -join '+'), not the new animal." }
        }
    }
    if ((Get-Retraining 'to-smilodon').animal -ceq (Get-Retraining 'second-smilodon').animal) { throw 'Both retrainings name the same animal.' }
}
Case 'KI10A1 the window that was closed changed nothing, and the one opened again shows the same level' {
    $way = Get-Retraining 'to-smilodon'; $first = $way.windows[0]; $again = @(Get-KmcPlanField $way.windows[1] 'previews')
    if ($null -eq (Get-KmcPlanField $first 'tried') -or $again.Count -ne 2) { throw 'The level was not filled twice.' }
    if ((Get-KmcPlanField $first.tried 'nextLevel') -ne 2) { throw "The first window was filled for level $(Get-KmcPlanField $first.tried 'nextLevel')." }
    Assert-OnlyContinue $first.tried 'to-smilodon' 'The first window'
    foreach ($k in 0, 1) { Assert-Preview $again[$k] $way 'to-smilodon' "Window $($k + 1)" }
    if ((Get-Sorted $again[0]) -cne (Get-Sorted $again[1])) { throw 'The window opened again shows another level than the first one.' }
    if ((@($first.tried.choices) -join '|') -cne (@($way.levels[1].choices) -join '|')) { throw 'The level taken is not the one that was filled first.' }
    $closed = Get-KmcPlanField $first 'closed'; if ($null -eq $closed -or $closed.due -ne $true) { throw 'After closing the window the level was no longer due.' }
    foreach ($choice in $chosen['to-smilodon']) { if (@($first.tried.choices) -cnotcontains $choice) { throw "The first window was filled without $choice." } }
    Assert-Owner $closed.unit 1 0 '' $way.animal 'After closing the window the character'
    if ((@($closed.animals) -join '+') -cne $way.animal) { throw "After closing the window the character has the animals $(@($closed.animals) -join '+')." }
}
Case 'KI10A1 Cavalier is taken with the one companion the character already has' {
    foreach ($step in 'to-smilodon','second-smilodon') {
        $way = Get-Retraining $step
        if ((@($way.levels | ForEach-Object { [string]$_.class }) -join '+') -cne 'DruidClass+CavalierClass') { throw "$step took the levels $(@($way.levels | ForEach-Object { [string]$_.class }) -join '+')." }
        if ((@($way.levels | ForEach-Object { Get-KmcPlanField $_ 'nextLevel' }) -join '+') -cne '1+2') { throw "$step took the levels number $(@($way.levels | ForEach-Object { Get-KmcPlanField $_ 'nextLevel' }) -join '+'), not 1 and 2." }
        Assert-OnlyContinue $way.levels[1] $step "${step}, the level taken,"
        $shown = @(Get-KmcPlanField $way.windows[-1] 'previews')[-1]; Assert-Preview $shown $way $step "$step, the window,"
        Assert-Owner $way.result.after 2 1 $order[$step] $way.animal "$step, the character,"
        if ((@($way.result.after.spawned) -join '+') -cne $way.animal -or (@($way.result.animals) -join '+') -cne $way.animal) { throw "$step left the animals $(@($way.result.animals) -join '+') and the granted $(@($way.result.after.spawned) -join '+'), not the one." }
        Assert-KmcOwned (Get-KmcPlanField $way.result 'owned') $way.id $way.animal $smilodon 2 "$step, the character,"
        # The animal this retraining made is the one the run goes on with.
        if ([string]$Run.units.($of[$step] + 'Mount').id -cne $way.animal) { throw "$step made an animal the run does not go on with." }
        $taken = @($way.levels[1].choices); foreach ($choice in $chosen[$step]) { if ($taken -cnotcontains $choice) { throw "$step took $($taken -join ', ') and not $choice." } }
    }
}
# The place of the button as the retraining itself found it is the one the bar before it shows.
function Assert-OldButton([string]$Step, $Before, [string]$Unit) {
    $at = Get-KmcMountPlace $Before $Unit "$Step, before,"; $own = @(Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'button')
    if ($own.Count -ne 2 -or -not (Test-KmcPlanInteger $own[0]) -or $own[0] -ne $at) { throw "$Step found the Mount button at $($own[0]), and the bar before it shows it at $at." }
    return $at
}
# The one new button of a retraining: at the first free place of the main bar as it stood when the product chose, and there when the step ends.
function Assert-FreshButton([string]$Step, [string]$Unit, [int]$Left) {
    $result = (Get-KmcPlanRow $Run $Step).result; $made = @(Get-KmcPlanField $result 'placements' | Where-Object { $null -ne $_ })
    if ($made.Count -ne 1) { throw "$Step placed the Mount button $($made.Count) time(s)." }
    $bar = @($made[0].bar); $first = -1; for ($k = 0; $k -lt $bar.Count; $k++) { if ([string]$bar[$k] -ceq '') { $first = $k; break } }
    $place = Get-KmcMountPlace $result.bars $Unit $Step
    if ($bar.Count -ne 14 -or $first -lt 0 -or $made[0].index -ne $first -or $place -ne $first) { throw "$Step put the new Mount button at $($made[0].index) and left it at $place; the first free place was $first." }
    if ($place -eq $Left) { throw "$Step put the new Mount button back where the old one stood." }
    # Wherever the run saw it between, it was still to come or stood there already.
    $seen = @(@(Get-KmcPlanField $result 'button')[1]); foreach ($window in @(Get-KmcPlanField $result 'nextLevels' | Where-Object { $null -ne $_ })) { $filled = Get-KmcPlanField $window 'filled'; if ($null -ne $filled) { $seen += Get-KmcPlanField $filled 'button' } }
    foreach ($at in $seen) { if (-not (Test-KmcPlanInteger $at) -or ($at -ne -1 -and $at -ne $place)) { throw "$Step showed the new Mount button at $at for a moment, and it was put at $place." } }
    return $place
}
function Get-Drag([string]$Step, [string]$Unit) {
    $drag = (Get-KmcPlanRow $Run $Step).result
    if ((Get-KmcMountPlace $drag.before $Unit "$Step, before,") -ne $drag.from -or $drag.from -lt 0) { throw "$Step did not begin at the Mount button." }
    return $drag
}
Case 'KI10A3 another companion starts with one fresh Mount button; an ability put on the old place stays' {
    $way = Get-Retraining 'to-smilodon'; $drag = Get-Drag 'drag' $way.id; $filled = Get-KmcPlanField $way.windows[0] 'filled'
    if ($drag.place -le $drag.from -or $drag.place -gt 13 -or (Get-KmcMountPlace $drag.bars $way.id 'The drag') -ne $drag.place) { throw 'The Mount button was not dragged to its new place.' }
    [void](Assert-OldButton 'to-smilodon' $drag.bars $way.id); [void](Assert-FreshButton 'to-smilodon' $way.id $drag.place)
    if ($null -eq $filled -or $filled.index -ne $drag.place -or -not $filled.id -or [string]$filled.id -ceq $script:KmcMountControl) { throw 'Nothing else was put on the old place of the Mount button.' }
    Assert-KmcPlaceHolds $way.result.bars $way.id $drag.place ([string]$filled.id) 'The retraining'
    $dogs = @((Get-KmcPlanRow $Run 'other-dog').result.mount); $second = Get-Retraining 'second-smilodon'
    if ($dogs.Count -ne 2 -or -not $dogs[0] -or -not $dogs[1] -or [string]$dogs[0] -ceq [string]$dogs[1] -or [string]$dogs[1] -cne $second.old) { throw 'The second rider did not get another dog, the one he later gave up.' }
    if ((Assert-OldButton 'other-dog' (Get-KmcPlanRow $Run 'level').result.bars $second.id) -lt 0) { throw 'The second rider had no Mount button that the other dog could replace.' }
    [void](Assert-FreshButton 'other-dog' $second.id -1)
}
Case 'KI10A3 a Mount button taken off stays off, and one that is moved stays through a level' {
    $second = Get-Retraining 'second-smilodon'; $rider = Get-Retraining 'to-smilodon'; $save = (Get-KmcPlanRow $Run 'save').result.barsAtSave; $old = (Get-KmcPlanRow $Run 'drag').result.place
    $off = Get-Drag 'off' $second.id
    if ($null -ne $off.place -or (Get-KmcMountPlace $off.bars $second.id 'Taking it off') -ne -1) { throw 'The Mount button was not taken off.' }
    [void](Assert-OldButton 'second-smilodon' $off.bars $second.id)
    # Looked at right after the change as well: a button that came and went again came back.
    $then = @($second.result.button)[1]; if (-not (Test-KmcPlanInteger $then) -or $then -ne -1) { throw "The second retraining had a Mount button at $then that the player had taken off." }
    foreach ($at in @('The second retraining', $second.result.bars), @('The save', $save)) { if ((Get-KmcMountPlace $at[1] $second.id $at[0]) -ne -1) { throw "$($at[0]) put back the Mount button the player had taken off." } }
    if (@(Get-KmcPlanField $second.result 'placements' | Where-Object { $null -ne $_ }).Count) { throw 'The second retraining placed a Mount button the player had taken off.' }
    $level = (Get-KmcPlanRow $Run 'level').result; $again = Get-Drag 'drag-again' $rider.id
    if ($again.place -le $again.from -or $again.place -eq $old -or (Get-KmcMountPlace $again.bars $rider.id 'The second drag') -ne $again.place -or $level.sheet.level -ne 3) { throw 'The Mount button was not moved before the level.' }
    Assert-KmcOwned (Get-KmcPlanField $level 'granted') $rider.id $rider.animal $smilodon 3 'After the level the rider'
    foreach ($at in @('The second drag', $again.bars), @('The level', $level.bars), @('The save', $save)) {
        if ((Get-KmcMountPlace $at[1] $rider.id $at[0]) -ne $again.place) { throw "$($at[0]) moved the Mount button the player had placed." }
        Assert-KmcPlaceHolds $at[1] $rider.id $old ([string]$rider.windows[0].filled.id) $at[0]
    }
}
Case "KI10A3 nobody else's bar changes, and the save holds the bars as they stood" {
    $who = @{ drag = 'rider'; 'to-smilodon' = 'rider'; 'drag-again' = 'rider'; level = 'rider'; 'other-dog' = 'second'; off = 'second'; 'second-smilodon' = 'second'; save = '' }; $bars = (Get-KmcPlanRow $Run 'drag').result.before
    Assert-KmcBarParty $bars $Run.units 'The start'
    foreach ($step in 'drag','to-smilodon','drag-again','level','other-dog','off','second-smilodon','save') {
        $result = (Get-KmcPlanRow $Run $step).result; $hand = $step -cin 'drag','drag-again','off'
        # Between two steps nothing was done to anybody's bar, and in a step only to the one it is about.
        if ($hand) { Assert-KmcBarParty $result.before $Run.units "$step, before,"; foreach ($name in $script:KmcRetrainUnits) { Assert-KmcBarKept $bars $result.before ([string]$Run.units.$name.id) "$step, before," }; $bars = $result.before }
        $now = $(if ($step -ceq 'save') { $result.barsAtSave } else { $result.bars }); Assert-KmcBarParty $now $Run.units $step
        foreach ($name in $script:KmcRetrainUnits) {
            $id = [string]$Run.units.$name.id
            if ($name -cne $who[$step]) { Assert-KmcBarKept $bars $now $id $step }
            # The player's hand touched two places of this bar, the one it left and the one it went to.
            elseif ($hand) { Assert-KmcBarKept $bars $now $id $step @(@($result.from, $result.place) | Where-Object { $null -ne $_ }) -ButtonMoves }
            # A level takes nothing off his bar. A retraining makes him a new man: only his button and the filled place are judged, above.
            elseif ($step -ceq 'level') { Assert-KmcBarKept $bars $now $id $step }
            else { [void](Get-KmcMountPlace $now $id $step) }
        }
        $bars = $now
    }
    $at = Get-KmcPlanField (Get-KmcPlanRow $Run 'save').result 'ownedAtSave'
    foreach ($step in 'to-smilodon','second-smilodon') { $way = Get-Retraining $step; Assert-KmcOwned (Get-KmcPlanField $at $way.id) $way.id $way.animal $smilodon $(if ($step -ceq 'to-smilodon') { 3 } else { 2 }) "At the save $($of[$step])" }
}
# The mounted pair that is handed to the load: the checks of every save of this family.
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Smilodon' $smilodon 'medium-humanoid-smilodon-v1'
