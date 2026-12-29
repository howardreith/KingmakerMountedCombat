# Dot-sourced by Test-CavalierPlan.ps1, whose helpers it uses: the plan charge-hold played offline, records altered in one way, and its vocabulary.
$hold = New-KmcPlanSample $kmc 'cav08-plan-charge-hold-01'; Accept $hold 'charge-hold'
function During($Plan) { return (Row $Plan 'charge-hold').result.during }
function Walk($Plan, [string]$Phase) { return @($Plan.events | Where-Object { $_.k -ceq 'command' -and $_.type -ceq 'UnitMoveTo' -and $_.step -ceq 'charge-hold' -and $_.phase -ceq $Phase })[0] }
Check (@('start','act','end' | Where-Object { $null -ne (Walk (ConvertFrom-Json $hold).game.cavalierIsolatedCold.combatFixture.plan $_) }).Count -eq 3) 'the offline walk is reported as the game reports one'
foreach ($case in @(
    @('does not hold the orders','a charge without its orders during the ride',{ param($p) (Row $p 'charge-hold').result.PSObject.Properties.Remove('during') }),
    @('does not show the orders','no Stop',{ param($p) (During $p).PSObject.Properties.Remove('stop') }),
    @('does not show the orders','no ground order',{ param($p) (During $p).PSObject.Properties.Remove('click') }),
    @('does not show the orders','an order that never was given',{ param($p) (During $p).PSObject.Properties.Remove('given') }),
    @('Stop ended the charge','a charge that Stop ended',{ param($p) (During $p).stop.underWay = $false }),
    @('Stop was not pressed during the ride','Stop while the mount stands',{ param($p) (During $p).stop.moving = $false }),
    @('Stop was not pressed during the ride','Stop after half a metre',{ param($p) (During $p).stop.ridden = 0.5 }),
    @('Stop was not pressed during the ride','Stop on another order',{ param($p) (During $p).stop.order++ }),
    @('The ride does not go on','one frame after Stop',{ param($p) $d = During $p; $d.ride = @(, $d.ride[1]) }),
    @('The ride does not go on','the same frame seen twice',{ param($p) $d = During $p; $d.ride[0][0] = $d.ride[1][0] }),
    @('The ride does not go on','a mount that stands after Stop',{ param($p) (During $p).ride[1][2] = $false }),
    @('The ride does not go on','no metre after Stop',{ param($p) $d = During $p; foreach ($r in $d.ride) { $r[1] = $d.stop.ridden } }),
    @('not given during the ride','a click in a later frame than the ride',{ param($p) (During $p).click.frame++ }),
    @('not given during the ride','a click somewhere else',{ param($p) (During $p).click.goal[0] += 2 }),
    @('came after the strike','a click after the strike',{ param($p) (During $p).click.struck = $true }),
    @('did not wait','an order that did not wait',{ param($p) (During $p).click.waits = $false }),
    @('did not wait','another message',{ param($p) (During $p).click.feedback = 'Mounted ground movement active.' }),
    @('did not wait','a walk before the order was given',{ param($p) (During $p).early = 1 }),
    @('did not wait for the strikes','an order given before the strikes ended',{ param($p) $d = During $p; $d.given.frame = $d.click.frame + 1 }),
    @('given before the strike','an order given before the strike',{ param($p) (During $p).given.struck = $false }),
    @('before the mount had struck','an order given into the mount''s blow',{ param($p) (During $p).given.mountStriking = $true }),
    @('holds other acts','a walk without its act',{ param($p) (Walk $p 'act').phase = 'end' }),
    @('acted 2 times','a second act of the walk',{ param($p) (Walk $p 'end').phase = 'act' }),
    @('holds other acts','a second walk',{ param($p) $e = Walk $p 'end'; $e.phase = 'act'; $e.command = 999 }),
    @('holds other acts','the act of another command',{ param($p) (Walk $p 'act').command = 999 }),
    @('did not run once','a walk without its end',{ param($p) (Walk $p 'end').command = 999 }),
    @('did not run once','a walk of the rider in the trace',{ param($p) (Walk $p 'start').unit = 'rider' }),
    @('did not run once','a walk that failed',{ param($p) (Walk $p 'end').result = 'Interrupt' }),
    @('began before both strikes had ended','a walk that starts before the last strike''s end',{ param($p) $r = (Row $p 'charge-hold').result; $s = Walk $p 'start'
        $e = @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'end' -and $_.command -eq $r.alsoOrder })[0]
        # The two change places: the walk's start stands where the mount's strike ended.
        foreach ($f in 'unit','type','action','command','phase','result','to') { $was = $s.$f; $s.$f = $e.$f; $e.$f = $was }; $r.during.given.frame = $s.f; $r.during.settled.frame = $s.f + 1 }),
    @('began before both strikes had ended','an order given after its walk had ended',{ param($p) $d = During $p; $d.given.frame = (Walk $p 'end').f + 1; $d.settled.frame = $d.given.frame + 1 }),
    @('not done once','no walk',{ param($p) (During $p).settled.moves = @() }),
    @('not done once','two walks',{ param($p) $s = (During $p).settled; $s.moves = @($s.moves[0], $s.moves[0]) }),
    @('not done once','a walk of the rider',{ param($p) (During $p).settled.moves[0].unit = $p.units.rider.id }),
    @('not done once','an interrupted walk',{ param($p) (During $p).settled.moves[0].result = 'Interrupt' }),
    @('not done once','a walk to another point',{ param($p) (During $p).settled.moves[0].off = 3 }),
    @('did not go back','a pair that stayed at the hostile',{ param($p) $d = During $p; $d.settled.gap = $d.given.gap }),
    @('did not go back','an end the mount''s own state denies',{ param($p) @((Row $p 'charge-hold').after | Where-Object { $_.unit -ceq 'riderMount' })[0].at[0] += 3 }),
    @('still owned the pair','a charge that still owns the pair',{ param($p) (During $p).settled.owned = $true }),
    @('admissions','two admissions',{ param($p) (Row $p 'charge-hold').result.admissions = 2 }),
    @('The pair stands','a pair that rode on afterwards',{ param($p) @((Row $p 'seen').result.units | Where-Object { $_.unit -ceq 'riderMount' })[0].at[0] += 3 })
)) { Refuse $hold $case[0] $case[1] $case[2] }
# Its sibling: a bag clicked during the ride. Its records altered in one way are in scripts/Test-ChargeUseReader.ps1.
$ridden = New-KmcPlanSample $kmc 'cav08-plan-charge-use-01'; Accept $ridden 'charge-use'
Refuse $ridden 'does not hold the orders' 'a charge without the click during its ride' { param($p) (Row $p 'charge-use').result.PSObject.Properties.Remove('during') }
Refuse $ridden 'before the charge was over' 'a bag used during the ride' { param($p) (Row $p 'charge-use').result.during.early = 1 }
function Act($Plan, [string]$Step, [string]$Which) { $r = (Row $Plan $Step).result; return @($Plan.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $r.$Which })[0] }
foreach ($one in @(@($ridden,'charge-use'), @($hold,'charge-hold'))) {
    Refuse $one[0] "The ability of $($one[1]) paid" "a mounted charge that owes a Move action, too ($($one[1]))" { param($p) (Act $p $one[1] 'command').paid[1] = 3 }
    Refuse $one[0] "$($one[1]) charged rider a second time" "a strike that shows a second Standard action ($($one[1]))" { param($p) (Act $p $one[1] 'order').paid[0] = 12 }
    Refuse $one[0] "$($one[1]) charged rider a second time" "a strike that starts the six seconds again ($($one[1]))" { param($p) (Act $p $one[1] 'order').paid[0] = 6 }
}
Refuse $ridden 'began before strike' 'a use that begins before the last strike''s end' { param($p) $r = (Row $p 'charge-use').result
    $s = @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'start' -and $_.type -ceq 'UnitInteractWithObject' })[0]; $e = @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'end' -and $_.command -eq $r.alsoOrder })[0]
    # The two change places in the trace, each with everything that is its own.
    foreach ($f in @($s.PSObject.Properties.Name | Where-Object { $_ -cnotin 'n','f','t' -and $e.PSObject.Properties[$_] })) { $was = $s.$f; $s.$f = $e.$f; $e.$f = $was }; $r.during.given.frame = $s.f }
foreach ($case in @(@('no bag','lane',$null), @('no thing in it','item',$null), @('a bag beyond the way back','lane',8), @('a bag for the other orders','during','stop-then-move'))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans 'charge-use.json'))); $step = @($plan.steps | Where-Object { $_.id -ceq 'charge-use' })[0]
    if ($null -eq $case[2]) { $step.PSObject.Properties.Remove($case[1]) } else { $step.($case[1]) = $case[2] }; $why = Reason { Assert-KmcCavalierPlanDocument $plan }
    Check ($why -clike '*needs a bag on its way*') "refused: $($case[0]) ($why)"
}
# The field belongs to a delivered mounted charge in real time whose mount strikes beside the rider.
foreach ($case in @(@('charge-low','stop',$true), @('charge-low','stop-then-move',$false), @('charge-first','stop-then-move',$true))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans 'charge-tb.json'))); $step = @($plan.steps | Where-Object { $_.id -ceq $case[0] })[0]
    Put $step 'during' $case[1]; $why = Reason { Assert-KmcCavalierPlanDocument $plan }
    Check ($(if ($case[2]) { $why -clike "*step $($case[0]) (charge) gives no order during*" } else { $null -eq $why })) "$(if ($case[2]) { 'refused' } else { 'accepted' }): $($case[1]) during $($case[0]) ($why)"
}
$plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans 'charge-joint.json')))
foreach ($id in 'charge-running','charge-foot-combat') {
    $edit = ConvertFrom-Json (ConvertTo-Json $plan -Depth 20); Put @($edit.steps | Where-Object { $_.id -ceq $id })[0] 'during' 'stop-then-move'; $why = Reason { Assert-KmcCavalierPlanDocument $edit }
    Check ($why -clike "*step $id (charge) gives no order during*") "refused: orders during $id ($why)"
}
