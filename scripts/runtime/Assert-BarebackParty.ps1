param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Two mounted pairs at once (cavalier-plans/bearboar-*-party.json): each has its own identity, and ending one leaves the other.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
# The Boar rides beside a stock Bear; the Dog beside a Halfling's Riding Dog; every other animal beside a Cavalier's Horse.
$legacy = $Species -cne 'Boar'; $partner = $(if ($Species -ceq 'Dog') { 'Riding Dog' } else { 'Horse' })
# The pair nothing happened to: one identity, one profile, and its rider at the same place of the rules on its mount.
function Assert-BarebackKept($Before, $After, [string]$Step) {
    if ([string]$Before.pair.id -cne [string]$After.pair.id -or $Before.pair.generation -ne $After.pair.generation -or [string]$Before.companion.id -cne [string]$After.companion.id -or
        [string]$Before.companion.pairProfile -cne [string]$After.companion.pairProfile) { throw "The pair of $($Before.unit) changed its identity, mount or profile by $Step." }
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([double]$After.seat.riderRoot.$axis - [double]$Before.seat.riderRoot.$axis) -gt 0.005) { throw "The rider $($Before.unit) moved on its mount by ${Step}: $($Before.seat.riderRoot.$axis) to $($After.seat.riderRoot.$axis) on $axis." } }
}
# Where each unit of a pair stands in the world at the end of a step, and how far it went between two.
function Get-BarebackMoved($Run, [string]$From, [string]$To, [string]$Unit) {
    $a = (Get-KmcPlanState $Run $From $Unit).at; $b = (Get-KmcPlanState $Run $To $Unit).at
    return [Math]::Sqrt([Math]::Pow([double]$b[0] - [double]$a[0], 2) + [Math]::Pow([double]$b[2] - [double]$a[2], 2))
}
function Assert-BarebackStill($Run, [string]$From, [string]$To, [string[]]$Units) {
    foreach ($unit in $Units) { $far = Get-BarebackMoved $Run $From $To $unit; if ($far -gt 0.3) { throw "$unit went $([Math]::Round($far, 2)) m between $From and $To without an order." } }
}
function Assert-BarebackBoth($Run, [string]$Step) {
    $one = Get-BarebackPair $Run $Step 'rider'; $two = Get-BarebackPair $Run $Step 'second'
    [void](Test-BarebackRule $one $Step $Species $PetUnit 'Medium'); Assert-BarebackSeated $one $Step $Profile
    if ($legacy) { Assert-BarebackPartner $two $Step $partner } else { Assert-BarebackSeated $two $Step 'medium-humanoid-bear-v1' }
    if ([string]$one.pair.id -ceq [string]$two.pair.id -or [string]$one.companion.id -ceq [string]$two.companion.id) { throw "$Step shows one pair or one mount twice." }
    return @($one, $two)
}
Case 'two pairs are mounted side by side' {
    [void](Assert-BarebackBoth $Run 'together')
}
Case 'one pair rides and the other keeps its place' {
    $before = Assert-BarebackBoth $Run 'together'; $after = Assert-BarebackBoth $Run 'rode'
    foreach ($i in 0,1) { Assert-BarebackKept $before[$i] $after[$i] 'the ride' }
    foreach ($unit in 'rider','riderMount') { $far = Get-BarebackMoved $Run 'together' 'rode' $unit; if ($far -lt 2) { throw "The riding pair's $unit went only $([Math]::Round($far, 2)) m." } }
    Assert-BarebackStill $Run 'together' 'rode' @('second','secondMount')
}
Case 'only the pair that lost its size ends' {
    $before = Assert-BarebackBoth $Run 'rode'
    if ((Get-KmcPlanRow $Run 'invalidate').result.unseated -ne $true) { throw 'The size loss did not end the first pair.' }
    $one = Get-BarebackPair $Run 'one-left' 'rider'; $two = Get-BarebackPair $Run 'one-left' 'second'
    if ($one.mounted -ne $false) { throw 'The first rider is still mounted.' }
    Assert-BarebackSizeRefusal $one 'one-left' $Species $true
    if ($two.mounted -ne $true) { throw 'The other pair ended too.' }
    Assert-BarebackKept $before[1] $two 'the first pair''s end'
    Assert-BarebackStill $Run 'rode' 'one-left' @('second','secondMount')
    if ($legacy) { Assert-BarebackPartner $two 'one-left' $partner } else { Assert-BarebackSeated $two 'one-left' 'medium-humanoid-bear-v1' }
    Assert-BarebackNoRuleEvents $Run @('invalidate','one-left') 'Losing the size beside another pair'
    if ($Run.finish.mounted -ne 0) { throw 'The plan did not end with everybody on foot.' }
}
