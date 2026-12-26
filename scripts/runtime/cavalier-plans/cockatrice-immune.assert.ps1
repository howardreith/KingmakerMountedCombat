param($Run)
# The buff sets AutoCriticalConfirmation. Native immunity suppresses the threat itself.
Case 'Q07 Moment of Triumph confirms the matched ordinary threat but never bypasses native critical immunity' {
    $moment = 'CavalierCockatriceTriumphBuff'
    $resistance = 'ced0f4e5d02d5914a9f9ff74acacf26d'
    foreach ($name in 'plain','immune') {
        $immune = $name -ceq 'immune'
        $step = 'attack-' + $name
        $cast = 'triumph-' + $name
        $target = (Get-KmcPlanRow $Run ('spawn-' + $name)).result.target
        $facts = @($target.features | Where-Object { (Get-KmcPlanGuid $_) -ceq $resistance })
        Assert-KmcPlanEqual $facts.Count ([int]$immune) "$name native immunity fact"
        $given = @(Get-KmcPlanEvents $Run $cast 'buff+' @{ unit='rider'; caster='rider' } | Where-Object { $_.buff -clike 'CavalierCockatriceTriumphBuff:*' })
        Assert-KmcPlanEqual $given.Count 1 "$cast buff"
        Assert-KmcPlanEnded $Run $given[0] 6 $cast
        Assert-KmcPlanRunning (Get-KmcPlanState $Run $step 'rider' -Before) $given[0] $step
        $strike = Get-KmcPlanStrike $Run $step -Charge $false
        $roll = $strike.roll
        Assert-KmcPlanEqual (Get-KmcPlanField $roll 'turn') $null "$step real time"
        Assert-KmcPlanEqual $roll.auto $null "$step rolled attack"
        Assert-KmcPlanEqual $roll.hit $true "$step hit"
        Assert-KmcPlanEqual $roll.immuneCritical $immune "$step critical immunity"
        Assert-KmcPlanEqual $roll.autoConfirm $true "$step Triumph active"
        Assert-KmcPlanEqual $roll.threat (!$immune) "$step native threat"
        Assert-KmcPlanEqual $roll.confirmed (!$immune) "$step confirmation"
        Assert-KmcPlanEqual (Get-KmcPlanDie $roll.d20) 20 "$step natural twenty"
        $dice = @(Get-KmcPlanEvents $Run $step 'die' @{ roll='attack'; by='rider' })
        Assert-KmcPlanEqual $dice.Count 1 "$step attack dice"
        Assert-KmcPlanEqual $dice[0].rule $roll.id "$step die ownership"
        Assert-KmcPlanEqual $dice[0].value 20 "$step attack die"
        Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $step 'die' @{ roll='confirm'; by='rider' }).Count 0 "$step confirmation dice"
        Assert-KmcPlanModifier $roll.modifiers $moment 4 'Competence' "$step attack"
        Assert-KmcPlanModifier $strike.weapon.modifiers $moment 4 'Competence' "$step damage"
        Assert-KmcPlanEqual $roll.multiplier 2 "$step weapon multiplier"
        Assert-KmcPlanFactor $strike $(if ($immune) { 1 } else { 2 }) $step
    }
}
