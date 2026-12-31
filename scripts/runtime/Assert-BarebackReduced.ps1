param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# A human reduced to Small while their grown companion returns to Medium (cavalier-plans/bearboar-bear-reduced.json): still one size apart, so the
# pair, its seat identity and the rider's place for the rules stay, and only the saddle comes and goes with the companion's own size.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
. (Join-Path $PSScriptRoot 'TogetherChecks.ps1')
function Get-ReducedRow([string]$Step, [string]$Rider, [string]$Mount, [bool]$Mounted) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit 'Medium')
    Assert-KmcPlanEqual $row.riderSize $Rider "$Step rider size"; Assert-KmcPlanEqual $row.companion.size $Mount "$Step companion size"
    if ([bool]$row.mounted -ne $Mounted) { throw "$Step is mounted $($row.mounted)." }
    $first = Get-BarebackSeat $Run 'rest'
    if ([string]$row.companion.id -cne [string]$first.companion.id) { throw "$Step shows another animal." }
    # Each model has the size its own effect gives it, on every axis: the rider's own is 1, the companion's is measured against the grown one.
    $rider = $(if ($Rider -ceq 'Small') { 0.66 } else { 1 }); $mount = [double]$first.companion.viewScale.y * $(if ($Mount -ceq 'Medium') { 0.66 } else { 1 })
    foreach ($axis in 'x','y','z') {
        if (-not ([Math]::Abs([Math]::Abs([double]$row.rig.worldScale.$axis) - $rider) -le 0.01)) { throw "$Step draws the rider $($row.rig.worldScale.$axis) times on $axis, not $rider." }
        if (-not ([Math]::Abs([double]$row.companion.viewScale.$axis - $mount) -le 0.01)) { throw "$Step draws the companion $($row.companion.viewScale.$axis) times on $axis, not $([Math]::Round($mount, 3))." }
    }
    return $row
}
function Assert-ReducedSeat([string]$Step, [string]$Rider, [string]$Mount, [int]$Frames, [int]$Moving) {
    $row = Get-ReducedRow $Step $Rider $Mount $true; $first = Get-BarebackSeat $Run 'rest'
    Assert-BarebackSeated $row $Step $Profile $(if ($Rider -ceq 'Small') { 0.66 } else { 1 })
    if ($row.pair.id -cne $first.pair.id -or $row.pair.generation -ne $first.pair.generation) { throw "$Step replaced the pair." }
    # The frames looked at since the look before are held to the bounds of the seat at rest. Whether the way between two seats is smooth is asked of every drawn frame apart (TogetherChecks.ps1).
    if ($Frames) { Assert-BarebackWatch $Run $Step $Frames $Moving }
    return $row
}
Case 'a human on the grown Bear' { [void](Assert-ReducedSeat 'rest' 'Medium' 'Large' 0 0); [void](Get-BarebackShots $Run 'rest' 8) }
Case 'both one size smaller, still one pair' {
    [void](Assert-ReducedSeat 'less' 'Small' 'Medium' 10 0); [void](Get-BarebackShots $Run 'less' 8)
    [void](Assert-ReducedSeat 'walked' 'Small' 'Medium' 10 5)
    Assert-BarebackNoRuleEvents $Run @('reduce','shrunk','less') 'Both getting smaller'
}
Case 'smoothly out of the saddle, in every drawn frame' { Assert-KmcTogether $Run 'reduce' @('Medium','Large') @('Small','Medium') $false (Get-BarebackSeat $Run 'rest').pair 0.10 }
Case 'both back at their first sizes' {
    $row = Assert-ReducedSeat 'more' 'Medium' 'Large' 10 0; Assert-BarebackSameSeat (Get-BarebackSeat $Run 'rest') $row
    Assert-BarebackNoRuleEvents $Run @('regrow','regrown','more') 'Both returning'
}
Case 'smoothly into the saddle, in every drawn frame' { Assert-KmcTogether $Run 'regrow' @('Small','Medium') @('Medium','Large') $true (Get-BarebackSeat $Run 'rest').pair 0.10 }
Case 'off the Bear while both are smaller' {
    $row = Assert-ReducedSeat 'last' 'Small' 'Medium' 10 0; Assert-BarebackSameSeat (Get-BarebackSeat $Run 'less') $row
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The ordinary dismount failed.' }
    $landed = Get-ReducedRow 'landed' 'Small' 'Medium' $false
    if ($landed.mountControl.enabled -ne $true) { throw "On foot the smaller rider could not mount again: $($landed.mountControl.reason)" }
}
Case 'equal sizes on foot are refused' {
    $row = Get-ReducedRow 'equal' 'Medium' 'Medium' $false
    if ($row.mountControl.enabled -ne $false) { throw 'Mount is offered between two Medium bodies.' }
    Assert-BarebackSizeRefusal $row 'equal' $Species $true
    if ($Run.finish.mounted -ne 0) { throw 'The rider was still mounted at the end.' }
}
