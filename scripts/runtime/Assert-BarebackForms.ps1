param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The owner enlarged, the owner in another body, the animal in another body (cavalier-plans/bearboar-bear-forms.json): the ride ends at once and costs
# nothing, the control gives the real reason, nothing of the ride stays behind, and the same pair rides again in the same seat afterwards.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
$animal = (Get-BarebackSeat $Run 'seated-0').companion.id
function Assert-FormEnd([string]$Step, [string[]]$Quiet) {
    if ((Get-KmcPlanRow $Run $Step).result.unseated -ne $true) { throw "$Step did not end the ride." }
    foreach ($name in 'rider','riderMount') {
        $before = Get-KmcPlanState $Run $Step $name -Before; $after = Get-KmcPlanState $Run $Step $name
        if ($after.prone -ne $false -or [string]$after.life -cne 'Conscious') { throw "$Step left $name prone or $($after.life)." }
        for ($i = 0; $i -lt 3; $i++) { if ([double]$after.actions[$i] -gt [double]$before.actions[$i] + 0.01) { throw "$Step took an action from $name." } }
    }
    # Another body may have other hit points; a fall or a wound would show here.
    Assert-BarebackNoRuleEvents $Run (@($Step) + $Quiet) $Step
}
function Assert-FormFoot($Row, [string]$Step) {
    if ($Row.mounted -ne $false -or $Row.companion.id -cne $animal -or $Row.mountControl.enabled -ne $false -or $null -ne $Row.companion.pairProfile) { throw "$Step still offers or shows a ride." }
}
function Assert-FormSeated([string]$Step) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit $own.size); Assert-BarebackSeated $row $Step $Profile
    if ($row.companion.id -cne $animal) { throw "$Step seats the rider on another animal." }
    return $row
}
Case 'seated before any change' {
    $first = Assert-FormSeated 'seated-0'; [void](Get-BarebackShots $Run 'seated-0' 4)
    # The native pause under a rider changes nothing: the same mounting in the same seat.
    $still = Assert-FormSeated 'after-pause'; Assert-BarebackSameSeat $first $still
    if ($still.pair.id -cne $first.pair.id -or $still.pair.generation -ne $first.pair.generation -or (Get-KmcPlanRow $Run 'paused').result.paused[2] -ne $true) { throw 'The pause was not taken or changed the pair.' }
}
Case 'an enlarged owner rides no animal of its own size' {
    Assert-FormEnd 'enlarge' @('enlarged','large-owner'); $row = Get-BarebackSeat $Run 'large-owner'; Assert-FormFoot $row 'large-owner'
    if ([string]$row.riderSize -cne 'Large' -or [string]$row.riderOriginalSize -cne $own.size -or [string]$row.companion.size -cne 'Large') { throw "The owner was $($row.riderSize), its animal $($row.companion.size)." }
    Assert-BarebackSizeRefusal $row 'large-owner' $Species $true
    if ($row.mountControl.reason -cnotlike '*Large rider once it is Huge or larger*') { throw "Wrong required size: $($row.mountControl.reason)" }
    # The deliberate rule: the saddle follows the owner's own size, so it stays on for the minute.
    Assert-BarebackSaddle $row 'large-owner' $true
}
Case 'an owner in another body has no seat' {
    Assert-FormEnd 'wolf' @('wolf-settled','wolf-owner'); $row = Get-BarebackSeat $Run 'wolf-owner'; Assert-FormFoot $row 'wolf-owner'
    if ([string]$row.companion.pairRefusal -cnotlike '*polymorphed*' -or [string]$row.mountControl.reason -cne [string]$row.companion.pairRefusal) { throw "The control says '$($row.mountControl.reason)', the rule '$($row.companion.pairRefusal)'." }
    if ($row.rig.available -ne $false -and $row.rig.bones -ne $false) { throw 'The owner was still drawn in its own body.' }
    Assert-BarebackSaddle $row 'wolf-owner' $true
}
Case 'an animal in another body carries nobody and no saddle' {
    Assert-FormEnd 'other' @('other-settled','other-animal'); $row = Get-BarebackSeat $Run 'other-animal'; Assert-FormFoot $row 'other-animal'
    if ([string]$row.companion.pairRefusal -cnotlike '*polymorphed*' -or [string]$row.mountControl.reason -cne [string]$row.companion.pairRefusal) { throw "The control says '$($row.mountControl.reason)', the rule '$($row.companion.pairRefusal)'." }
    if ($row.companion.saddle.worn -ne $false) { throw "The other body wears the $Species's saddle." }
}
Case 'the same pair in the same seat after each' {
    $first = Get-BarebackSeat $Run 'seated-0'; $was = [int]$first.pair.generation
    foreach ($step in 'seated-1','seated-2','seated-3') {
        $row = Assert-FormSeated $step
        # A remount within 1 cm of the first seat, measured from the back: the hips themselves swing with the animal's idle.
        Assert-BarebackSameSeat $first $row
        if ([int]$row.pair.generation -le $was) { throw "$step is not a new mounting." }; $was = [int]$row.pair.generation
        if ([string]$row.riderSize -cne $own.size -or [string]$row.companion.size -cne 'Large') { throw "$step has a $($row.riderSize) rider on a $($row.companion.size) animal." }
    }
}
Case 'on foot and released' {
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0 -or (Get-KmcPlanRow $Run 'release').result.released -cne $animal) { throw 'The plan did not end on foot with its companion released.' }
}
