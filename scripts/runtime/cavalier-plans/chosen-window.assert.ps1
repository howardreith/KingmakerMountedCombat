param($Run)
# The list of animals in the game's own level-up window (RuntimeAutomationHost.CavalierPlanWindow.cs). What a player reads there is judged by eye from
# the pictures; the reader holds the rows, their order on the screen, the names and the descriptions to the choice they belong to.
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1')
$w = (Get-KmcPlanRow $Run 'window').result; $byId = @{}; foreach ($key in $script:KmcPlanMounts.Keys) { $byId[$script:KmcPlanMounts[$key][0]] = $key }
Case 'the window opens and leads to the choice of an animal' {
    if ([string]$w.window.phase -cne 'Class' -or [string]$w.window.mode -cne 'LevelUp' -or $w.window.inSetup -ne $false) { throw "The window opened on $($w.window.phase) ($($w.window.mode))." }
    foreach ($field in 'orderPages','mountPages') { $pages = @($w.$field); if (@($pages | Where-Object { [string]$_ -clike '*: here' }).Count -ne 1) { throw "The window's pages were $($pages -join ', ')." } }
    # A human is offered five orders: the Order of the Paw takes halflings only.
    if (@($w.orders).Count -ne 5 -or @($w.orders | Sort-Object -Unique).Count -ne 5 -or @($w.orders | Where-Object { [string]$_ -clike '*Paw*' }).Count) { throw "The window offers the orders $(@($w.orders) -join ', ')." }
}
Case 'the list shows the eleven animals and scrolls to the last one' {
    foreach ($field in 'top','end') {
        $rows = @($w.$field); $keys = @($rows | ForEach-Object { $byId[[string]$_.feature] })
        if ($rows.Count -ne 11 -or @($keys | Where-Object { $_ } | Sort-Object -Unique).Count -ne 11) { throw "$field shows $($rows.Count) rows: $(@($rows | ForEach-Object { $_.name }) -join ', ')." }
        if (@($rows | Where-Object { $_.clickable -ne $true -or [string]::IsNullOrWhiteSpace([string]$_.name) }).Count) { throw "$field has a row without a name or that cannot be clicked." }
    }
    if ((@($w.top | ForEach-Object { $_.feature }) -join ',') -cne (@($w.end | ForEach-Object { $_.feature }) -join ',')) { throw 'The rows changed while the list was scrolled.' }
    if (@($w.top)[0].inside -ne $true -or @($w.end)[-1].inside -ne $true) { throw 'The first or the last row never stood whole in the list.' }
    "    rows: $(@($w.top | ForEach-Object { $_.name }) -join ', '); wheel notches: $($w.notches)"
}
Case 'the two dogs have their own names and descriptions' {
    foreach ($key in 'Dog','RidingDog') {
        $d = $w.described.$key; if ([string]$d.feature -cne $script:KmcPlanMounts[$key][0] -or $d.asked -ne $true -or $d.shown -ne $true -or ([string]$d.text).Length -lt 40) { throw "The game did not show the description of $key." }
        # The game draws the first letter of a name by itself and breaks the lines as it likes: compared are the letters without spaces.
        $flat = { param($s) ([string]$s) -creplace '<[^>]+>', '' -creplace '\s+', '' }; $all = & $flat (@($d.words) -join '')
        if ($all -cnotlike ('*' + (& $flat $d.name) + '*')) { throw "The shown description does not name $($d.name)." }
        if (-not $all.Contains((& $flat $d.text).Substring(0, 40))) { throw "The shown description of $($d.name) is another text." }
    }
    if ([string]$w.described.Dog.name -ceq [string]$w.described.RidingDog.name -or [string]$w.described.Dog.text -ceq [string]$w.described.RidingDog.text) { throw 'The two dogs cannot be told apart.' }
    $shots = @($w.shots); if ((@($shots | ForEach-Object { $_.name }) -join ',') -cne 'top,end,dog,riding-dog' -or @($shots | Where-Object { (Get-KmcPlanField $_ 'error') -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' -or [string]$_.file -cne "movement-visuals/level-window-$($_.name).png" -or $_.width -lt 800 }).Count -or @($shots | ForEach-Object { $_.sha256 } | Sort-Object -Unique).Count -lt 3) { throw 'The pictures are not the four of this list.' }
}
Case 'nothing is taken when the window is closed' {
    if ($w.after.level -ne 1 -or $w.after.cavalier -ne 0 -or $w.after.companion -ne $false -or $w.after.pending -ne $false -or $w.level -ne 1) { throw 'The level was taken or stayed open.' }
}
