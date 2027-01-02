param($Run, [string]$Mount)
# Whether a rider's body is painted (cavalier-plans/drawn-*.json; RuntimeAutomationHost.RiderDrawn.cs). Every look holds two renders of one frame, with and without the rider's own
# merged body. An outline, gear or a body that is switched on but not painted changes too few picture points, and a look without its samples is no look.
. (Join-Path $PSScriptRoot 'RiderDrawnChecks.ps1')
$looks = @{}
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' })) { $looks[[string]$step.id] = Get-RiderDrawn (Get-KmcPlanRow $Run $step.id) ([string]$step.id) }
Case 'a mounted rider is painted' {
    if (-not $looks['healthy'].mounted -or -not $looks['healthy'].facts.nested) { throw 'healthy is no mounted rider.' }
    Assert-RiderPainted $looks['healthy'] $null 'healthy'
}
Case 'an outline alone is no rider' {
    foreach ($id in 'outlined','outlined-after') {
        if (-not $looks[$id].hover -or -not $looks[$id].highlighted) { throw "$id was not outlined." }
        Assert-RiderPainted $looks[$id] $looks['healthy'] $id
    }
    foreach ($id in @($looks.Keys | Where-Object { $_ -cnotlike 'outlined*' })) { if ($looks[$id].hover -or $looks[$id].highlighted -or $looks[$id].highlightedBefore) { throw "$id was outlined, so it says nothing about a rider nobody points at." } }
}
Case 'painted after an automatic save' { Assert-RiderAutosave (Get-KmcPlanRow $Run 'save-one').result 'save-one' $false; Assert-RiderPainted $looks['after-one'] $looks['healthy'] 'after-one' }
Case 'painted after an arrival and the next save' {
    foreach ($id in 'two','three') {
        Assert-RiderAutosave (Get-KmcPlanRow $Run "arrive-$id").result "arrive-$id" $true; Assert-RiderPainted $looks["arrived-$id"] $looks['healthy'] "arrived-$id"
        Assert-RiderAutosave (Get-KmcPlanRow $Run "save-$id").result "save-$id" $false; Assert-RiderPainted $looks["after-$id"] $looks['healthy'] "after-$id"
    }
}
Case 'painted after a ride' { Assert-RiderPainted $looks['rode'] $looks['healthy'] 'rode' }
Case 'Invisibility ends and the rider is painted' {
    # The control: the game's own Invisibility changes the picture of the body while it lasts, and ends.
    $veil = @($looks['unseen'].facts.parts | ForEach-Object { $_.materials } | Where-Object { $_.dissolveOn -or $_.petrified -or $_.alpha -lt 1 }).Count
    if ($veil -eq 0 -and [int]$looks['unseen'].facts.rider.dissolves -eq 0) { throw 'Invisibility did not show on the rider, so it is no control.' }
    Assert-RiderAutosave (Get-KmcPlanRow $Run 'save-apart').result 'save-apart' $false; Assert-RiderAutosave (Get-KmcPlanRow $Run 'save-veiled').result 'save-veiled' $false
    Assert-RiderPainted $looks['seen'] $looks['healthy'] 'seen'
    Assert-RiderAutosave (Get-KmcPlanRow $Run 'save-last').result 'save-last' $false; Assert-RiderPainted $looks['after-last'] $looks['healthy'] 'after-last'
}
Case 'painted on foot and mounted again' {
    if ($looks['foot'].mounted -or $looks['foot'].facts.nested) { throw 'foot is still mounted.' }
    Assert-RiderPainted $looks['foot'] $null 'foot'
    if (-not $looks['back'].mounted) { throw 'back is not mounted.' }
    Assert-RiderPainted $looks['back'] $looks['healthy'] 'back'
}
Case "the mount's view keeps none of the rider's materials" {
    foreach ($id in $looks.Keys) { Assert-RiderApart $looks[$id] $id }
    foreach ($id in 'save-one','arrive-two','save-two','arrive-three','save-three','save-apart','save-veiled','save-last') { foreach ($change in @((Get-KmcPlanRow $Run $id).result.changes)) { if ([int]$change.mountHolds -ne 0 -or [int]$change.mountLists -ne 0) { throw "${id}: the mount's view held $($change.mountHolds) materials and $($change.mountLists) parts of the rider at frame $($change.f)." } } }
}
