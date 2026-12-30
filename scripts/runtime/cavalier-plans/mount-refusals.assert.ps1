param($Run)
# Four refused Mount clicks and the ordinary rides around them. The generic reader has already asked that every refused click ordered nothing, mounted nobody and took no action.
. (Join-Path $PSScriptRoot '../BarebackSeatChecks.ps1')
$order = @{ Small = 0; Medium = 1; Large = 2; Huge = 3 }; $bear = 'a207eff7953731b44acf1a3fa4354c2d'; $horseUnit = '4016c7db400ab721ff125aef9e65e202'
$centipede = '^AnimalCompanionUnitCentipede'
function Get-Refused([string]$Step, [string]$Rider, [string]$Animal) {
    $r = (Get-KmcPlanRow $Run $Step).result; $t = Get-KmcPlanField $r 'target'
    if ($null -eq $t) { throw "$Step does not say who was clicked." }
    if ([string]$t.id -ceq [string]$Run.units.$Rider.id -or [string]::IsNullOrEmpty([string]$t.id) -or [string]$t.id -cne $Animal) { throw "$Step clicked another unit than the plan's." }
    if ($t.polymorphed -ne $false -or $r.inCombat -ne $false) { throw "$Step was no click out of combat on two natural bodies." }
    return $r
}
function Assert-Fits($R, [string]$Step) { if ($order[[string]$R.mountSize] -le $order[[string]$R.riderSize]) { throw "$Step has a $($R.riderSize) rider and a $($R.mountSize) animal: the size alone would refuse it." } }
function Assert-Told($R, [string]$Step, [string]$Like) { $said = @($R.warnings); if ($said.Count -ne 1 -or [string]$said[0] -cnotlike $Like) { throw "$Step told the player: $($said -join ' | ')" } }
# Whose Horse it is, from the step that gave each rider its own animal: the names of the units are taken again later in the plan.
$own = [string](Get-KmcPlanRow $Run 'companion').result.companion.id
Case 'another rider''s animal is refused although it is large enough' {
    $r = (Get-KmcPlanRow $Run 'strange').result; $r = Get-Refused 'strange' 'rider' ([string]$r.target.id); Assert-Fits $r 'strange'; $t = $r.target
    if ([string]$t.blueprint -cne $horseUnit -or [string]$t.master -cne [string]$Run.units.second.id -or [string]$t.ownPet -cne $own -or [string]$t.id -ceq $own) { throw "The clicked animal ($($t.name)) is not the other rider's." }
    if ([string]::IsNullOrEmpty([string]$t.supported)) { throw 'The clicked animal has no seat either: another reason to refuse it.' }
    if ($t.offered -ne $true -or $t.ownReady -ne $true) { throw 'The rider had no ready Mount control for its own companion: the owner is not what refused the click.' }
    Assert-Told $r 'strange' "*click the selected rider's exact active Bear*"
}
Case 'the own grown Bear carries its rider' {
    $row = Get-BarebackSeat $Run 'seated'; [void](Test-BarebackRule $row 'seated' 'Bear' $bear 'Medium'); Assert-BarebackSeated $row 'seated' 'medium-humanoid-bear-v1'
    if ([string]$row.companion.id -cne $own -or [string]$row.riderSize -cne 'Medium' -or [string]$row.companion.size -cne 'Large' -or (Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The rider did not ride its own Large Bear.' }
}
Case 'a companion smaller than its rider is refused' {
    $r = Get-Refused 'smaller' 'rider' $own
    if ([string]$r.riderSize -cne 'Large' -or [string]$r.mountSize -cne 'Medium') { throw "The rider was $($r.riderSize), its Bear $($r.mountSize): not smaller." }
    if ([string]$r.target.master -cne [string]$Run.units.rider.id -or [string]$r.target.ownPet -cne $own -or $r.target.offered -ne $true -or $r.target.ownReady -ne $false) { throw 'The smaller Bear is not the rider''s own, or its Mount control was ready.' }
    Assert-Told $r 'smaller' '*This Bear is Medium now.*at least one size category larger*'
    if ([string]$r.reason -cne [string]@($r.warnings)[0]) { throw "The control says '$($r.reason)', the click '$(@($r.warnings)[0])'." }
    $row = Get-BarebackSeat $Run 'smaller-seen'; if ($row.mounted -ne $false -or $row.mountControl.enabled -ne $false) { throw 'Mount is offered on a smaller companion.' }
    Assert-BarebackSizeRefusal $row 'smaller-seen' 'Bear' $true
}
Case 'a companion without a seat is refused although it is large enough' {
    $pet = [string](Get-KmcPlanRow $Run 'centipede').result.companion.id; $r = Get-Refused 'seatless' 'second' $pet; Assert-Fits $r 'seatless'
    if ([string]$r.target.name -cnotmatch $centipede -or [string]$r.target.master -cne [string]$Run.units.second.id -or [string]$r.target.ownPet -cne $pet -or $null -ne $r.target.supported) { throw "The clicked animal is $($r.target.name), with the seat '$($r.target.supported)'." }
    # The mod gives its Mount control only to the owner of an animal it can seat a rider on: there is nothing to click.
    if ($r.target.offered -ne $false -or $r.target.ownReady -ne $false -or @($r.warnings).Count -ne 0) { throw "Mount was offered to the owner of a $($r.target.name)." }
    if ([string]::IsNullOrWhiteSpace([string]$r.reason)) { throw 'The control gives no reason.' }
}
Case 'a reduced Medium body is refused on the Riding Dog that carries a Small one' {
    $dog = [string](Get-KmcPlanRow $Run 'dog').result.companion.id; $r = Get-Refused 'wrong-body' 'second' $dog; Assert-Fits $r 'wrong-body'; $t = $r.target
    if ([string]$r.riderSize -cne 'Small' -or [string]$t.riderOriginalSize -cne 'Medium' -or [string]$r.mountSize -cne 'Medium') { throw "The rider is $($r.riderSize), by nature $($t.riderOriginalSize), on a $($r.mountSize) Dog." }
    if ([string]$t.blueprint -cne 'b7a14f25d3c94e0d8e6f1a2c5d90e431' -or [string]::IsNullOrEmpty([string]$t.supported) -or [string]$t.master -cne [string]$Run.units.second.id -or [string]$t.ownPet -cne $dog) { throw 'The refused animal is not the rider''s own Riding Dog with its seat.' }
    if ($t.offered -ne $true -or $t.ownReady -ne $false) { throw 'The rider had no Mount control for the Dog, or a ready one.' }
    Assert-Told $r 'wrong-body' '*A rider with a native Medium body has no seat on a Riding Dog.*'
    # The same animal at the same two sizes carries a body that is Small by nature.
    $pair = (Get-KmcPlanRow $Run 'right-body').result.pair; if ([string]$pair.mount -cne $dog -or [string]$pair.rider -cne [string]$Run.units.second.id -or (Get-KmcPlanRow $Run 'off-two').result.dismounted -ne $true) { throw 'The Small body did not ride the same Dog.' }
}
Case 'the own Bear carries its rider again after each refusal' {
    $seen = @{}
    foreach ($step in 'own','own-again','own-third','own-last') { $pair = (Get-KmcPlanRow $Run $step).result.pair
        if ([string]$pair.mount -cne $own -or [string]$pair.rider -cne [string]$Run.units.rider.id -or $seen.ContainsKey([string]$pair.id)) { throw "$step is not a new ride on the own Bear." }; $seen[[string]$pair.id] = $true }
    foreach ($step in 'off-again','off-third','off-last') { if ((Get-KmcPlanRow $Run $step).result.dismounted -ne $true) { throw "$step did not end the ride." } }
    Assert-BarebackNoRuleEvents $Run @('strange','smaller','seatless','wrong-body') 'A refused click'
    if ($Run.finish.mounted -ne 0) { throw 'Somebody was still mounted at the end.' }
}
