param($Run)
Case 'Mounted opening Charge' {
    $order = (Get-KmcPlanRow $Run 'open').result
    $strike = Get-KmcPlanStrike $Run 'open' -By 'rider' -To 'enemy'
    Assert-KmcPlanEqual $order.opening $true 'issued before encounter entry'
    Assert-KmcPlanEqual $order.pausedInput ($Run.plan.name -ceq 'opening-paused') 'pause at order'
    Assert-KmcPlanEqual $order.admissions 1 'one admission'
    Assert-KmcPlanEqual $order.attacks 1 'one charged strike'
    Assert-KmcPlanEqual $order.result 'Success' 'child terminal'
    if (!$order.clicked -or !$order.mounted -or $order.frames.Count -eq 0 -or $strike.attack.opportunity -or
        $order.command -eq $order.order -or $order.command -le 0 -or $order.order -le 0) {
        throw 'Missing mounted travel or an independent rider strike'
    }
    foreach ($id in $order.command,$order.order) {
        $acts = @(Get-KmcPlanEvents $Run 'open' 'command' @{command=$id; phase='act'; unit='rider'; to='enemy'})
        if ($acts.Count -ne 1 -or $acts[0].paid.Count -ne 3) { throw "Unmatched rider act or missing action balances for $id" }
    }
}
