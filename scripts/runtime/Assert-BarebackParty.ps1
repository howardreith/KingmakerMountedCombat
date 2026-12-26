param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Two mounted pairs at once (cavalier-plans/bearboar-*-party.json): each has its own identity, and ending one leaves the other.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
function Get-BarebackPair($Run, [string]$Step, [string]$Unit) {
    $rows = @(@((Get-KmcPlanRow $Run $Step).result.seat) | Where-Object { $_.unit -ceq $Unit })
    if ($rows.Count -ne 1) { throw "$Step holds no single seat row of $Unit." }
    return $rows[0]
}
# The Boar rides beside a stock Bear; the Dog beside a Halfling's Riding Dog; every other animal beside a Cavalier's Horse.
$legacy = $Species -cne 'Boar'; $partner = $(if ($Species -ceq 'Dog') { 'Riding Dog' } else { 'Horse' })
function Assert-BarebackBoth($Run, [string]$Step) {
    $one = Get-BarebackPair $Run $Step 'rider'; $two = Get-BarebackPair $Run $Step 'second'
    [void](Test-BarebackRule $one $Step $Species $PetUnit 'Medium'); Assert-BarebackSeated $one $Step $Profile
    if ($two.mounted -ne $true) { throw "$Step shows the second rider on foot." }
    if (-not $legacy) { Assert-BarebackSeated $two $Step 'medium-humanoid-bear-v1' }
    if ([string]$one.pair.id -ceq [string]$two.pair.id -or [string]$one.companion.id -ceq [string]$two.companion.id) { throw "$Step shows one pair or one mount twice." }
    return @($one, $two)
}
Case 'two pairs are mounted side by side' {
    $both = Assert-BarebackBoth $Run 'together'
    if ($legacy -and [string]$both[1].companion.species -cne $partner) { throw "The second rider is on a $($both[1].companion.species), not its $partner." }
}
Case 'one pair rides and the other keeps its place' {
    $before = Assert-BarebackBoth $Run 'together'; $after = Assert-BarebackBoth $Run 'rode'
    foreach ($i in 0,1) { if ([string]$before[$i].pair.id -cne [string]$after[$i].pair.id -or $before[$i].pair.generation -ne $after[$i].pair.generation) { throw "Pair $i changed its identity during the ride." } }
}
Case 'only the pair that lost its size ends' {
    $before = Assert-BarebackBoth $Run 'rode'
    if ((Get-KmcPlanRow $Run 'invalidate').result.unseated -ne $true) { throw 'The size loss did not end the first pair.' }
    $one = Get-BarebackPair $Run 'one-left' 'rider'; $two = Get-BarebackPair $Run 'one-left' 'second'
    if ($one.mounted -ne $false) { throw 'The first rider is still mounted.' }
    Assert-BarebackSizeRefusal $one 'one-left' $Species $true
    if ($two.mounted -ne $true -or [string]$two.pair.id -cne [string]$before[1].pair.id -or $two.pair.generation -ne $before[1].pair.generation -or
        [string]$two.companion.id -cne [string]$before[1].companion.id) { throw 'The other pair did not keep its identity and mount.' }
    if (-not $legacy) { Assert-BarebackSeated $two 'one-left' 'medium-humanoid-bear-v1' }
    Assert-BarebackNoRuleEvents $Run @('invalidate','one-left') 'Losing the size beside another pair'
    if ($Run.finish.mounted -ne 0) { throw 'The plan did not end with everybody on foot.' }
}
