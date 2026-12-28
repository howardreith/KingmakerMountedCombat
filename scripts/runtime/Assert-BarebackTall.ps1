param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Tall riders (cavalier-plans/bearboar-*-tall.json): an Elf through a ride, a turn and a minute and a half of standing, and an armoured one through a fight in
# which the animal's own weapons strike. The measures are those of every other rider; the pictures are looked at besides.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$weapon = @{ 'Dog' = 'Bite'; 'Elk' = 'Gore|Hoof'; 'Smilodon' = 'Claw'; 'Monitor Lizard' = 'Bite' }[$Species]
# The Monitor Lizard has no idle that is known to turn its trunk.
$watchful = $(if ($Species -ceq 'Monitor Lizard') { 0 } else { Get-BarebackWatchfulTurn $Species })
function Assert-Tall([string]$Step, [int]$Frames, [int]$Moving, [int]$Shots) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit 'Medium'); Assert-BarebackSeated $row $Step $Profile
    if ([string]$row.rig.race -cne 'ElfRace') { throw "$Step carries a $($row.rig.race), not an Elf." }
    if ($Frames) { Assert-BarebackWatch $Run $Step $Frames $Moving }
    [void](Get-BarebackShots $Run $Step $Shots)
    return $row
}
Case "a tall Elf rides and turns on the $Species" { [void](Assert-Tall 'rest' 0 0 4); [void](Assert-Tall 'ran' 5 3 4); [void](Assert-Tall 'turned' 5 3 4) }
Case "and sits a minute and a half on the standing $Species" { [void](Assert-Tall 'stood' 120 0 4); Assert-BarebackStood (Get-KmcPlanRow $Run 'stood').result.sinceLast 'stood' 'stand' $watchful }
Case "an armoured Elf fights from the $Species while it strikes itself" {
    $span = @('hit-pair','own-pair','on-pair','stop-pair')
    $swings = { param($By) @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $span -ccontains [string]$_.step -and [string]$_.by -ceq $By -and [string]$_.to -ceq 't-pair' -and -not $_.opportunity }) }
    if (@(& $swings 'rider').Count -lt 1) { throw 'The rider struck nothing.' }
    $own = @(& $swings 'riderMount' | Where-Object { [string]$_.weapon -cmatch $weapon }); if ($own.Count -lt 1) { throw "Not exercised: the carried $Species struck with no $weapon." }
    $row = Assert-Tall 'fought' 5 1 8
    if (@(Get-BarebackShots $Run 'fought' 8 | Where-Object { [string]$_.name -clike 'bareback-*-pair-live*' }).Count -lt 1) { throw 'No render of the pair closing or striking.' }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0 -or (Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id) { throw 'The plan did not end on foot with its companion released.' }
}
