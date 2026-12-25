param($Run)
$dr = 'fc7534e93c85c5344841bcfacb565e32'
Case 'Q05 the Sword rider has Supreme Charge and adds Mounted Mastery once on an exposed target' {
    $plain = (Get-KmcPlanRow $Run 'spawn-plain').result
    Assert-KmcPlanEqual @($plain.target.features | Where-Object { (Get-KmcPlanGuid $_) -ceq $dr }).Count 0 'DR on the control target'
    [void](Get-KmcPlanSwordCharge $Run 'charge-plain' 2)
}
Case 'Q05 identical physical, fire and precision rolls lose five physical damage once against DR 5/bludgeoning' {
    $spawn = (Get-KmcPlanRow $Run 'spawn-guarded').result
    Assert-KmcPlanEqual ($spawn.injected.facts -join ',') $dr 'injected DR 5/bludgeoning'
    Assert-KmcPlanEqual @($spawn.target.features | Where-Object { (Get-KmcPlanGuid $_) -ceq $dr }).Count 1 'DR on the guarded target'
    $plain = Get-KmcPlanSwordCharge $Run 'charge-plain' 2
    $guarded = Get-KmcPlanSwordCharge $Run 'charge-guarded' 2 -Reduction 5
    Assert-KmcPlanEqual $guarded.deal.withoutReduction $plain.deal.withoutReduction 'matched damage before DR'
    Assert-KmcPlanEqual $guarded.deal.damage ($plain.deal.damage - 5) 'damage delivered after DR'
}
