# Dot-sourced by Test-CavalierPlan.ps1 after Test-LiegeRidingPlans.ps1, whose helpers it uses too: the plan liege-foot played offline, worlds in which the
# product has one defect, and records altered in one way.
$foot = New-KmcPlanSample $kmc 'cav08-plan-liege-foot-01'; Accept $foot 'liege-foot'
foreach ($heading in 'lane-45','lane-165','lane-285') { Accept (New-KmcPlanSample $kmc 'cav08-plan-liege-foot-01' $heading) "liege-foot on $heading" }
foreach ($case in @(
    @('liege-free','strike-own actions of the Lion at the blow','a redirect is free'),
    @('liege-forgets','rider-two actions','the debt is forgotten'),
    @('liege-deaf','strike-own holds not exactly one attack of t-one against rider','an attack of opportunity never comes to the redirect'),
    @('debt-kept','his next turn','the debt is never paid')
)) { Refused (Read-Sample (New-KmcPlanSample $kmc 'cav08-plan-liege-foot-01' $case[0]) $null) $case[1] "a world where $($case[2])" }
foreach ($case in @(
    @('strike-own actions of the Lion at the blow','a redirect in his own turn that costs nothing',{ param($p) (At $p 'strike-own' 'attack').standing.rider[4] = 0.0 }),
    @('strike-own actions of the Lion','a swift action given back after the blow',{ param($p) (Unit $p 'strike-own' 'rider').actions[2] = 0.0 }),
    @('strike-own marks of an immediate action','a debt beside the swift action',{ param($p) Extra $p 'strike-own' 'MountedCombatOwedBuff' }),
    @('Step strike-own holds no attack of its actor','an attack in his turn that stayed on the ally',{ param($p) foreach ($k in 'roll','calc','deal','attack') { (At $p 'strike-own' $k).to = 'owner' } }),
    @('strike-own hit points lost by the ally','an ally who bleeds beside him',{ param($p) (Unit $p 'strike-own' 'owner').hp -= 5 }),
    @('the turn of strike-own','an attack in somebody else''s turn',{ param($p) (At $p 'strike-own' 'attack').turn[1] = 't-one' }),
    @('strike-foot immediate actions paid','a free redirect in the enemy''s turn',{ param($p) (Debt $p).buff = 'Another:0' }),
    @('strike-foot was paid by owner','a payment of the ally',{ param($p) (Debt $p).unit = 'owner' }),
    @('Step strike-broke holds no attack of its actor','a redirect that nothing pays for',{ param($p) foreach ($k in 'roll','attack') { (At $p 'strike-broke' $k).to = 'rider' } }),
    @('strike-broke armor class over','an ally who lost the Lion''s shield',{ param($p) Shield $p 'strike-broke' 0 }),
    @('strike-broke actions of the Lion','a refusal that costs a move action',{ param($p) (Unit $p 'strike-broke' 'rider').actions[1] = 3.0 }),
    @('rider-two actions','a next turn that has its swift action',{ param($p) (Unit $p 'rider-two' 'rider').actions[2] = 0.0 }),
    @('rider-three actions','a debt paid twice',{ param($p) (Unit $p 'rider-three' 'rider').actions[2] = 6.0 }),
    @('The foe of strike-foot was','a foe out of his reach',{ param($p) $at = (At $p 'strike-foot' 'attack').standing; $at.'t-one'[0] = $at.rider[0] + 2.5; $at.'t-one'[1] = $at.rider[1] }),
    @('The ally of strike-own was','an ally too far away',{ param($p) $at = (At $p 'strike-own' 'attack').standing; $at.owner[0] = $at.rider[0] + 3.5; $at.owner[1] = $at.rider[1] }),
    @('The toggle did not stay on','a toggle that went off by itself',{ param($p) (Unit $p 'strike-own' 'rider').toggles = @() })
)) { Refuse $foot $case[0] $case[1] $case[2] }
