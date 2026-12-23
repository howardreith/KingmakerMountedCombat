# Read one resolved reaction in a validated plan. This proves the participants and
# cost only. The accepted event alone does not identify provocation or a veto.
function Get-KmcCrowdedReaction($Run, [string]$Step, [string]$By, [string]$Victim) {
    if (!$By -or !$Victim -or $By -ceq $Victim) { throw 'Distinct participants required.' }
    $requests = @(Get-KmcPlanEvents $Run $Step 'aoo' @{unit=$By})
    $commands = @(Get-KmcPlanEvents $Run $Step 'command' @{unit=$By;type='UnitAttackOfOpportunity'})
    $rules = @(Get-KmcPlanEvents $Run $Step 'attack' @{by=$By} | Where-Object { $_.opportunity -is [bool] -and $_.opportunity })
    if ($requests.Count -ne 1 -or $commands.Count -ne 3 -or $rules.Count -ne 1) { throw 'Missing or ambiguous reaction.' }
    $asked = $requests[0]
    $strike = $rules[0]
    $rolls = @(Get-KmcPlanEvents $Run $Step 'roll' @{by=$By;to=$Victim;id=$strike.roll})
    $weapons = @(Get-KmcPlanEvents $Run $Step 'weapon' @{by=$By;attack=$strike.id})
    $start,$act,$end = $commands
    if ($asked.to -cne $Victim -or $strike.to -cne $Victim -or $strike.order -le 0 -or $strike.id -le 0 -or
        !$strike.weapon -or $strike.roll -le 0 -or $rolls.Count -ne 1 -or !$rolls[0].result -or
        $rolls[0].attack -ne $strike.id -or $weapons.Count -ne 1 -or $weapons[0].weapon -cne $strike.weapon -or
        ($commands.phase -join ',') -cne 'start,act,end' -or $act.result -cne 'Success' -or $end.result -cne 'Success' -or
        @($commands | Where-Object { $_.to -cne $Victim -or $_.command -ne $strike.order }).Count -or
        @(Get-KmcPlanEvents $Run $Step 'attack' @{order=$strike.order}).Count -ne 1 -or
        @(Get-KmcPlanEvents $Run $Step 'command' @{command=$strike.order}).Count -ne 3) { throw 'Wrong reaction ownership or result.' }
    $last = 0
    foreach ($event in $asked,$start,$weapons[0],$rolls[0],$strike,$act,$end) {
        if ($event.n -le $last) { throw 'Missing or out-of-order reaction event.' }
        $last = $event.n
    }
    $state = Get-KmcPlanField $strike.standing $By
    if ($state.Count -ne 6 -or !(Test-KmcPlanInteger $asked.left) -or $asked.left -lt 1 -or
        !(Test-KmcPlanInteger $state[5]) -or $state[5] -ne $asked.left - 1) { throw 'Reaction debit not proven.' }
    [pscustomobject]@{ by=$By; to=$Victim; order=$strike.order; rule=$strike.id; weapon=$strike.weapon
        result=$rolls[0].result; before=$asked.left; remaining=$state[5] }
}
