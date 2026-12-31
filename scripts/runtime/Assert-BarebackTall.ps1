param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Tall riders (cavalier-plans/bearboar-*-tall.json): an Elf through a ride, a turn and a minute and a half of standing, and an armoured one through a fight in
# which the animal's own weapons strike. On the Elk the armour is worn from the start: its antlers sweep back while it stands. The measures are those of every
# other rider; the pictures are looked at besides.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$weapon = @{ 'Dog' = 'Bite'; 'Elk' = 'Gore|Hoof'; 'Smilodon' = 'Claw'; 'Monitor Lizard' = 'Bite'; 'Wolf' = 'Bite'; 'Leopard' = 'Bite|Claw' }[$Species]
# No idle of the Monitor Lizard or the Leopard is known to turn the trunk: how far it turned is recorded, and the seat is held to the same depth.
$watchful = $(if ($Species -cin 'Monitor Lizard','Leopard') { 0 } else { Get-BarebackWatchfulTurn $Species })
$plate = '559b0b6f194656c428c403a000ceee78'; $always = $Species -ceq 'Elk'
function Assert-Tall([string]$Step, [int]$Frames, [int]$Moving, [int]$Shots, [bool]$Armoured = $always) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit 'Medium'); Assert-BarebackSeated $row $Step $Profile
    if ([string]$row.rig.race -cne 'ElfRace') { throw "$Step carries a $($row.rig.race), not an Elf." }
    if ([string]$row.rig.skeleton -cnotlike 'Male*') { throw "$Step carries the smaller rig $($row.rig.skeleton), not the man's." }
    if (([string](Get-KmcPlanField $row.rig 'armor') -ceq $plate) -ne $Armoured) { throw "$Step wears '$(Get-KmcPlanField $row.rig 'armor')'." }
    if ($Frames) { Assert-BarebackWatch $Run $Step $Frames $Moving }
    [void](Get-BarebackShots $Run $Step $Shots)
    return $row
}
Case "a tall Elf rides and turns on the $Species" { [void](Assert-Tall 'rest' 0 0 4); [void](Assert-Tall 'ran' 5 3 4); [void](Assert-Tall 'turned' 5 3 4) }
Case "and sits a minute and a half on the standing $Species" { [void](Assert-Tall 'stood' 120 0 4); Assert-BarebackStood (Get-KmcPlanRow $Run 'stood').result.sinceLast 'stood' 'stand' $watchful
    $long = [double](Get-KmcPlanRow $Run 'stood').t - [double](Get-KmcPlanRow $Run 'stand').t
    if ($long -lt 88) { throw "The pair stood $([Math]::Round($long, 1)) s, not 90." } }
Case "an armoured Elf fights from the $Species while it strikes itself" {
    $span = @('hit-pair','own-pair','on-pair','stop-pair')
    $swings = { param($By) @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $span -ccontains [string]$_.step -and [string]$_.by -ceq $By -and [string]$_.to -ceq 't-pair' -and -not $_.opportunity }) }
    if (@(& $swings 'rider').Count -lt 1) { throw 'The rider struck nothing.' }
    $own = @(& $swings 'riderMount' | Where-Object { [string]$_.weapon -cmatch $weapon }); if ($own.Count -lt 1) { throw "Not exercised: the carried $Species struck with no $weapon." }
    # Kept, not one exchange: the two went on striking for a full round and more.
    $all = @(@(& $swings 'rider') + @(& $swings 'riderMount') | Sort-Object { [double]$_.t }); $kept = [double]$all[-1].t - [double]$all[0].t; if ($kept -lt 6) { throw "The fight lasted $([Math]::Round($kept, 1)) s from the first strike to the last." }
    $row = Assert-Tall 'fought' 5 1 9 $true
    # The seat was measured and pictured while the animal's own strike was playing.
    $w = (Get-KmcPlanRow $Run 'fought').result.sinceLast; if ([int](Get-KmcPlanField $w 'striking') -lt 3) { throw "Not exercised: the seat was measured in $(Get-KmcPlanField $w 'striking') frames of the animal's own strikes." }
    if (@(Get-BarebackShots $Run 'fought' 9 | Where-Object { [string]$_.name -cmatch '^bareback-[a-z-]+-strike[1-4]$' }).Count -lt 1) { throw 'No picture of the animal striking.' }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0 -or (Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id) { throw 'The plan did not end on foot with its companion released.' }
}
