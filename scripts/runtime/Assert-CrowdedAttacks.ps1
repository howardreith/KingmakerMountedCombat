param($Run, [ValidateSet('all','ordinary','reach')][string]$Scope = 'all')
. (Join-Path $PSScriptRoot 'CrowdedTrajectory.ps1')
# The regular plan reader binds the commands, attack rules, combatants and settlement.
# Each row here must have its own measured trajectory and the intended first attack.
function Assert-CrowdedOrder([string]$Id, [string]$Category, [string]$Motion) {
    $step = 'hit-' + $Id
    $row = Get-KmcPlanRow $Run $step
    $strike = Get-KmcPlanStrike $Run $step -Charge $false
    $r = $row.result
    Assert-KmcPlanEqual $r.assignedTarget $Run.units.('t-' + $Id).id "$step assigned target"
    Assert-KmcPlanTrue ($r.inputKind -ceq 'assigned' -and $r.intentStarts -eq 1) "$step exactly one assigned request"
    Assert-KmcPlanTrue ($r.clicked -and $r.stopped -and $r.acted) "$step requires one accepted and settled order"
    Assert-KmcPlanEqual $strike.attack.category $Category "$step weapon"
    $attacks = @(Get-KmcPlanEvents $Run $step 'attack' @{ by = 'rider' } | Where-Object { -not $_.opportunity })
    Assert-KmcPlanEqual $attacks.Count 1 "$step ordinary rider swings at level three"
    $commands = @(Get-KmcPlanEvents $Run $step 'command' @{ unit = 'rider'; type = 'MountedPairAttackCommand' })
    $begun = @($commands | Where-Object { $_.phase -ceq 'start' })
    $acts = @($commands | Where-Object { $_.phase -ceq 'act' })
    Assert-KmcPlanTrue ($begun.Count -eq 1 -and $acts.Count -eq 1) "$step requires one mounted start and act"
    foreach ($event in $begun[0], $acts[0]) {
        Assert-KmcPlanEqual $event.command $strike.attack.order "$step attack identity"
        Assert-KmcPlanEqual $event.to ('t-' + $Id) "$step ordered target"
    }
    Assert-KmcPlanTrue (Test-KmcPlanFirstSwing $begun[0] $acts[0] $acts[0].paid[0]) "$step first payment"
    if ($Id -ceq 'crowd') {
        $side = $strike.attack.standing.'t-side'
        $victim = $strike.attack.standing.'t-crowd'
        Assert-KmcPlanTrue ($side.Count -ge 2 -and $victim.Count -ge 2 -and
            [Math]::Pow(($side[0]-$victim[0]),2) + [Math]::Pow(($side[1]-$victim[1]),2) -le 9) "$step second hostile within three metres"
    }
    $all = @(Get-KmcPlanEvents $Run $step 'attack' @{})
    if ($all.Count -ne 1 -or @(Get-KmcPlanEvents $Run $step 'aoo' @{}).Count) {
        throw "$step contains another attack or opportunity request"
    }
    if ($Scope -cne 'ordinary') { Assert-KmcCrowdedPayment $r $Run.plan.steps[0].turnBased $Motion }
    if ($Id -ceq 'near') {
        $gate = Get-KmcPlanField $r 'weaponGate'
        if ($gate -and $gate.state -ceq 'Admitted') {
            Assert-KmcCrowdedGate $r 'Admitted'
            Assert-KmcCrowdedTrajectory $r $strike.attack 'rest' ('t-' + $Id)
            throw 'UNQUALIFIED D2. Confirmed stationary control, no initial reach rejection.'
        }
        Assert-KmcCrowdedGate $r 'OutsideNativeDistance'
    }
    if ($Id -ceq 'legal') { Assert-KmcCrowdedGate $r 'Admitted' }
    if ($Scope -ceq 'ordinary') {
        Assert-KmcPlanTrue ($r.handler -ceq 'ClickUnitHandler' -and $r.ignored -ne $true -and $r.riderDispatches -eq 1 -and
            $r.mountDispatches -eq 0) "$step exact handler and only one rider dispatch"
        $first = $r.weaponGate
        Assert-KmcOrdinaryClick $r $Run.plan.steps[0].turnBased $Motion $Run.units.rider.id
        Assert-KmcPlanTrue ($first.minimum -eq 0 -and !$first.shifted -and $first.adapter -ceq 'unbound') "$step requires an unbound PF2 adapter"
        if ($Id -ceq 'band') {
            $native = $r.bodies[0] + $r.bodies[2] + $first.weapon
            $paired = $r.bodies[1] + $r.bodies[2] + $first.weapon
            $before = $r.beforeClick
            if ($Run.plan.steps[0].turnBased -and [math]::Abs($r.predictionRadius - $native) -gt .001) {
                throw 'UNQUALIFIED B2. Prediction does not match the weapon.'
            }
            if ((Get-KmcCrowdedMechanics $before.rider $before.target) -le $native -or
                (Get-KmcCrowdedMechanics $before.horse $before.target) -gt $paired -or $first.state -cne 'Admitted') {
                throw 'UNQUALIFIED B2. Settled pose did not isolate mounted-only reach.'
            }
        }
    }
    Assert-KmcCrowdedTrajectory $r $strike.attack $Motion ('t-' + $Id)
}
if ($Scope -cne 'reach') {
    Case 'B1 ordinary sword at rest' { Assert-CrowdedOrder 'open' 'Longsword' 'rest' }
    Case 'A2 assigned crowded target at rest' { Assert-CrowdedOrder 'crowd' 'Longsword' 'rest' }
    Case 'C1 sword approach' { Assert-CrowdedOrder 'beyond' 'Longsword' 'approach' }
    if ($Scope -ceq 'ordinary') { Case 'B2 measured mounted-only reach' { Assert-CrowdedOrder 'band' 'Longsword' 'rest' } }
}
if ($Scope -cne 'ordinary') {
    Case 'D2 longspear already legal' { Assert-CrowdedOrder 'legal' 'Longspear' 'rest' }
    Case 'D2 longspear retreat' { Assert-CrowdedOrder 'near' 'Longspear' 'retreat' }
}
