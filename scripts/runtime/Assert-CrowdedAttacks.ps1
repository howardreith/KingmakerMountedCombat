param($Run)
# The regular plan reader binds the commands, attack rules, combatants and settlement.
# Each row here must have its own measured trajectory and the intended first attack.
function Assert-CrowdedOrder([string]$Id, [string]$Category, [string]$Motion) {
    $step = 'hit-' + $Id
    $row = Get-KmcPlanRow $Run $step
    $strike = Get-KmcPlanStrike $Run $step -Charge $false
    $r = $row.result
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
    $samples = @($r.samples)
    Assert-KmcPlanTrue ($samples.Count -ge 2 -and @($samples | Where-Object { $_.order -eq $strike.attack.order }).Count -gt 0) "$step trajectory must contain the attacking order"
    $from = $samples[0].horse
    $moved = $false
    foreach ($point in $samples) {
        $dx = $point.horse[0] - $from[0]
        $dz = $point.horse[2] - $from[2]
        if ($dx*$dx + $dz*$dz -gt 0.0025) { $moved = $true }
        if ($Motion -ceq 'rest') { Assert-KmcPlanEqual $point.move 0 "$step stationary move" }
    }
    Assert-KmcPlanEqual $moved ($Motion -cne 'rest') "$step physical movement"
    if ($Motion -cne 'rest') {
        $first = $samples[0]
        $last = $samples[-1]
        $d0 = [Math]::Pow(($first.horse[0]-$first.target[0]),2) + [Math]::Pow(($first.horse[2]-$first.target[2]),2)
        $d1 = [Math]::Pow(($last.horse[0]-$last.target[0]),2) + [Math]::Pow(($last.horse[2]-$last.target[2]),2)
        Assert-KmcPlanTrue ($(if ($Motion -ceq 'retreat') { $d1 -gt $d0 } else { $d1 -lt $d0 })) "$step direction"
    }
}
Case 'B1 ordinary sword at rest' { Assert-CrowdedOrder 'open' 'Longsword' 'rest' }
Case 'A2 assigned crowded target at rest' { Assert-CrowdedOrder 'crowd' 'Longsword' 'rest' }
Case 'C1 sword approach' { Assert-CrowdedOrder 'beyond' 'Longsword' 'approach' }
Case 'D2 longspear already legal' { Assert-CrowdedOrder 'legal' 'Longspear' 'rest' }
Case 'D2 longspear retreat' { Assert-CrowdedOrder 'near' 'Longspear' 'retreat' }
