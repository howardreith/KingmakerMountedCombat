param($Run)
# A retraining to level 2 (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The engine reads the second level in the frame in which the game opens it, and once more a frame later.
function Get-NextLevel([string]$Step) {
    $result = (Get-KmcPlanRow $Run $Step).result; $next = @($result.nextLevels); $animals = @($result.mount)
    if ($next.Count -ne 1 -or $next[0].level -ne 2) { throw "$Step opened $($next.Count) further levels, not level 2." }
    if ($animals.Count -ne 2 -or !$animals[1] -or $animals[0] -ceq $animals[1]) { throw "$Step brought no new animal." }
    return @{ level = $next[0]; animal = [string]$animals[1] }
}
Case "C10 the second level opens with the rider's link to his new animal" {
    foreach ($step in 'to-lion','to-druid') {
        $next = Get-NextLevel $step
        foreach ($who in 'linked','copy') { if ([string]$next.level.$who -cne $next.animal) { throw "$step opened level 2 without the link to the new animal ($who)." } }
    }
    if ((Get-NextLevel 'to-lion').animal -ceq (Get-NextLevel 'to-druid').animal) { throw 'Both retrainings name the same animal.' }
}
Case "C10 Cavalier can be taken right after a Druid's first level" {
    $levels = @((Get-KmcPlanRow $Run 'to-druid').result.levels)
    if ($levels.Count -ne 2 -or @($levels | Where-Object { [string]$_.class -cne 'DruidClass' }).Count) { throw 'to-druid did not take two levels of Druid.' }
    $next = (Get-NextLevel 'to-druid').level
    foreach ($when in 'row','click') { if ($next.$when -isnot [bool] -or !$next.$when) { throw "Cavalier is barred for the level after the Druid's first ($when)." } }
}
Case 'C10 the Mount button returns to its place on the bar' {
    foreach ($step in 'to-lion','to-druid') {
        $places = @((Get-KmcPlanRow $Run $step).result.button)
        if ($places.Count -ne 2 -or !(Test-KmcPlanInteger $places[0]) -or !(Test-KmcPlanInteger $places[1])) { throw "$step did not read the bar." }
        if ($places[0] -lt 0) { throw "There was no Mount button before $step." }
        if ($places[1] -ne $places[0]) { throw "The Mount button was at $($places[0]) before $step and is at $($places[1]) now." }
    }
}
