# What makes a rider painted. Shared by Assert-RiderDrawn.ps1 and its offline test (scripts/Test-RiderDrawn.ps1).
# A sound body on a picture of this kind covers far more points than these; a look after an event keeps most of what the same rider had before it.
$script:RiderDrawnLeast = 2500; $script:RiderDrawnShare = 0.6
function Get-RiderDrawn($Row, [string]$Id) {
    $rows = @($Row.result.seat)
    if ($rows.Count -ne 1 -or $null -eq $rows[0] -or $rows[0].rider -cne 'rider') { throw "$Id holds no single look at the rider." }
    $look = $rows[0]; $names = @($look.PSObject.Properties.Name)
    if ($names -ccontains 'error' -or $names -cnotcontains 'facts' -or $names -cnotcontains 'views') { throw "$Id could not look at the rider: $(if ($names -ccontains 'error') { $look.error } else { 'no samples' })." }
    if (@($look.views).Count -ne 2 -or (@($look.views | ForEach-Object { [int]$_.yaw } | Sort-Object) -join ',') -cne '90,270' -or @($look.views | ForEach-Object { [string]$_.file } | Sort-Object -Unique).Count -ne 2) { throw "$Id does not hold its two views, one from each side." }
    foreach ($view in @($look.views)) {
        if ([int]$view.points -lt 100000 -or [string]$view.file -cnotmatch '^movement-visuals/sprint5-drawn-[a-z0-9-]+\.png$') { throw "$Id has a view without a picture." }
        if ([int]$view.noise * 4 -gt [Math]::Max([int]$view.painted + [int]$view.outline, $script:RiderDrawnLeast)) { throw "${Id}: the picture itself moved ($($view.noise) points) as much as the body changes it." }
    }
    return $look
}
function Assert-RiderPainted($Look, $Before, [string]$Id) {
    $parts = @($Look.facts.parts)
    if ($parts.Count -eq 0 -or @($parts | Where-Object { [int]$_.vertices -gt 0 }).Count -eq 0) { throw "$Id shows no body at all." }
    if ($Look.facts.viewVisible -ne $true) { throw "${Id}: the game itself hides the rider." }
    # A mounted pair stands clear from both sides; beside a rider on foot the mount may hide one.
    $clear = @($Look.views | Where-Object { $null -eq $_.blockedBy -and [int]$_.behind * 4 -lt $script:RiderDrawnLeast })
    if ($clear.Count -lt $(if ($Look.mounted) { 2 } else { 1 })) { throw "${Id}: something stands before the rider, so the pictures say nothing." }
    foreach ($view in $clear) {
        $least = $script:RiderDrawnLeast
        if ($null -ne $Before) { $same = @($Before.views | Where-Object { $_.yaw -eq $view.yaw }); if ($same.Count -ne 1) { throw "$Id has nothing to compare its view with." }; $least = [Math]::Max($least, [int]$same[0].painted * $script:RiderDrawnShare) }
        if ([int]$view.painted -lt $least) { throw "${Id}: the rider is not painted ($($view.painted) points from $($view.yaw) degrees, at least $([int]$least) expected; outline $($view.outline); materials dissolved: $(@($parts | ForEach-Object { $_.materials } | Where-Object { $_.dissolveOn }).Count))." }
    }
    foreach ($part in $parts) {
        if ($part.enabled -ne $true -or $part.active -ne $true) { throw "${Id}: the body part $($part.name) is switched off." }
        if (@($part.materials).Count -eq 0) { throw "${Id}: the body part $($part.name) has no material." }
        foreach ($material in @($part.materials)) { if ($material.dissolveOn -ne $false) { throw "${Id}: the body part $($part.name) is still dissolved by $($material.dissolve)." } }
    }
}
function Assert-RiderApart($Look, [string]$Id) {
    $held = $Look.facts.mount
    if ($null -eq $held -or $held.read -ne $true) { throw "${Id}: what the mount's view holds was not read." }
    if ([int]$held.materials -lt 1) { throw "${Id}: the mount's view holds no material, so this says nothing." }
    if ([int]$held.ofBody -ne 0 -or [int]$held.savedDissolving -ne 0 -or [int]$Look.facts.mountListsRider -ne 0) { throw "${Id}: the mount's view holds $($held.ofBody) materials and $($Look.facts.mountListsRider) parts of the rider, $($held.savedDissolving) saved as dissolved." }
}
# A look at a rider in the saddle of the expected animal, or on foot.
function Assert-RiderPlace($Look, [string]$Mount, [bool]$Mounted, [string]$Id) {
    if ([string]$Look.companion -cnotlike "*$Mount*") { throw "${Id}: the companion is $($Look.companion), not a $Mount." }
    if ($Look.mounted -ne $Mounted -or $Look.facts.nested -ne $Mounted) { throw "${Id}: the rider is $(if ($Mounted) { 'not in the saddle' } else { 'still in the saddle' })." }
}
# The game's Invisibility shows on the body while it lasts. A material without a tint says nothing about it.
function Test-RiderVeiled($Look) {
    return [int]$Look.facts.rider.dissolves -gt 0 -or @($Look.facts.parts | ForEach-Object { $_.materials } | Where-Object { $_.dissolveOn -eq $true -or ($null -ne $_.alpha -and [double]$_.alpha -lt 1) }).Count -gt 0
}
# The save's pictures really were taken: everybody hidden while the game stood still, the rider shown again by the game, by a fade.
function Assert-RiderAutosave($Result, [string]$Id, [bool]$Arrival) {
    $changes = @($Result.changes)
    if ($Result.injected -ne $true -or [int]$Result.save.endedAt - [int]$Result.save.shownAt -lt 5 -or $changes.Count -lt 2) { throw "$Id shows no automatic save." }
    if (@($changes | Where-Object { [int]$_.riderFades -gt 0 }).Count -eq 0) { throw "${Id}: the rider never faded in, so nothing was tried." }
    if ($Result.arrival -ne $Arrival) { throw "$Id is another kind of save." }
    # An arrival: the pair had let go, was put back while nobody was shown, and the rider faded in on the mount.
    if ($Arrival -and ([int]$Result.save.suspendedAt -gt [int]$Result.save.shownAt -or [int]$Result.save.seatedAt -lt [int]$Result.save.endedAt -or $Result.save.seatedHidden -ne $true -or
        @($changes | Where-Object { $_.nested -ne $true }).Count -ne 0)) { throw "${Id}: the pair was not put back before it was shown." }
    if (@($Result.PSObject.Properties.Name) -ccontains 'error') { throw "${Id}: $($Result.error)" }
    if ([int]$changes[0].f -ne [int]$Result.save.endedAt) { throw "${Id}: the record does not begin with the frame in which the loader ended." }
    # What the test is about: the game gathered the mount's parts anew while the rider on it was still fading in, and that fade then ended. Otherwise a painted rider proves nothing.
    $tried = $false; $before = 0
    foreach ($change in $changes) { if ([int]$change.mountGathered -gt $before -and [int]$change.riderFades -gt 0 -and [int]$change.dissolving -gt 0) { $tried = $true }; $before = [int]$change.mountGathered }
    if ([int]$changes[$changes.Count - 1].riderFades -ne 0) { throw "${Id}: the rider's fade did not end." }
    if ($Arrival -and -not $tried) { throw "${Id}: the mount was not gathered anew during the rider's fade, so nothing was tried." }
    $last = $changes[$changes.Count - 1]
    if ($last.visible -ne $true -or $last.mountVisible -ne $true) { throw "${Id}: the game did not show the pair again." }
}
