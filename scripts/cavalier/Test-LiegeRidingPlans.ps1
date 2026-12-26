# Dot-sourced by Test-CavalierPlan.ps1 after Test-LiegePlan.ps1, whose helpers it uses too: the plans liege-mounted and liege-turns played offline, worlds in
# which the product has one defect, and records altered in one way.
$saddle = New-KmcPlanSample $kmc 'cav08-plan-liege-mounted-01'; Accept $saddle 'liege-mounted'; $turns = New-KmcPlanSample $kmc 'cav08-plan-liege-turns-01'; Accept $turns 'liege-turns'
foreach ($name in 'liege-mounted','liege-turns') { foreach ($heading in 'lane-45','lane-165','lane-285') { Accept (New-KmcPlanSample $kmc "cav08-plan-$name-01" $heading) "$name on $heading" } }
foreach ($case in @(
    @('liege-mounted','liege-by-rider','Step horse-on holds no attack of its actor','his reach is measured from himself, not from his horse'),
    @('liege-mounted','liege-free','horse-on immediate actions paid','a redirect is free'),
    @('liege-mounted','shield-everywhere','armor class over the ally','an ally''s bonus is too high'),
    @('liege-turns','liege-free','strike-on immediate actions paid','a redirect on an enemy''s turn is free'),
    @('liege-turns','liege-forgets','Step strike-next holds not exactly one attack of t-one against riderMount','a second redirect in the same round is taken'),
    @('liege-turns','debt-kept','The debt was not paid at the start of his next turn','the debt is never paid'),
    @('liege-turns','debt-twice','rider-three actions','the debt is paid twice')
)) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav08-plan-$($case[0])-01" $case[1]) $null) $case[2] "a world where $($case[3])" }
function Debt($Plan) { return @($Plan.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -clike 'MountedCombatOwedBuff:*' })[0] }
function Extra($Plan, [string]$Step, [string]$Buff) { $e = @($Plan.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq 'command' })[0]; Put $e 'buff' "${Buff}:0"; $e.k = 'buff+' }
foreach ($case in @(
    @('horse-off armor class over','a shield of 3 on the horse',{ param($p) Shield $p 'horse-off' 3 }),
    @('ally-off armor class over','a shield of 3 on the ally',{ param($p) Shield $p 'ally-off' 3 }),
    @('Step horse-on holds no attack of its actor','an attack on the horse that stayed on it',{ param($p) foreach ($k in 'roll','calc','deal','attack') { (At $p 'horse-on' $k).to = 'riderMount' } }),
    @('Step ally-on holds no attack of its actor','an attack on the ally that stayed on him',{ param($p) foreach ($k in 'roll','calc','deal','attack') { (At $p 'ally-on' $k).to = 'owner' } }),
    @('Step horse-on does not bind its roll','a roll against the horse and damage on the Lion',{ param($p) (At $p 'horse-on' 'roll').to = 'riderMount' }),
    @('horse-on armor class of the Lion','the horse''s armor class',{ param($p) (At $p 'horse-on' 'roll').ac = (Unit $p 'horse-on' 'riderMount').stats.AC }),
    @('horse-on hit points lost by the ally','a horse that bleeds beside him',{ param($p) (Unit $p 'horse-on' 'riderMount').hp -= 5 }),
    @('ally-on hit points lost by the horse','a horse that bleeds for the ally',{ param($p) (Unit $p 'ally-on' 'riderMount').hp -= 5 }),
    @('ally-on immediate actions paid','a double payment',{ param($p) Extra $p 'ally-on' 'MountedCombatOwedBuff' }),
    @('horse-on was paid by riderMount','a payment of the horse',{ param($p) (Payment $p 'horse-on').unit = 'riderMount' }),
    @('horse-on actions of the horse','a horse that pays its own action',{ param($p) (Unit $p 'horse-on' 'riderMount').actions[1] = 3.0 }),
    @('ally-on cost more than the immediate action','a standard action beside it',{ param($p) (At $p 'ally-on' 'attack').standing.rider[2] = 6.0 }),
    @('The foe was','a foe within the rider''s own reach',{ param($p) $at = (At $p 'horse-on' 'attack').standing; $at.'t-one'[0] = $at.rider[0]; $at.'t-one'[1] = $at.rider[1] + 1.2 }),
    @('The ally was','an ally too far from the horse',{ param($p) $at = (At $p 'ally-on' 'attack').standing; $at.owner[0] = $at.riderMount[0] + 3.5 }),
    @('The toggle did not go off','a toggle that stayed on',{ param($p) (Unit $p 'redirect-off' 'rider').toggles = (Unit $p 'redirect-off' 'rider' 'before').toggles }),
    @('rider actions at the end','a swift action that never came back',{ param($p) @((Row $p 'seen-end').result.units | Where-Object { $_.unit -ceq 'rider' })[0].actions[2] = 2.0 }),
    @('did not end with its round','a payment that outlives its round',{ param($p) $on = (Payment $p 'ally-on').instance; @($p.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $on })[0].t += 1 })
)) { Refuse $saddle $case[0] $case[1] $case[2] }
foreach ($case in @(
    @('strike-off armor class over','a shield of 3',{ param($p) Shield $p 'strike-off' 3 }),
    @('strike-off immediate actions paid','a payment with the toggle off',{ param($p) Extra $p 'strike-off' 'MountedCombatOwedBuff' }),
    @('Step strike-on holds no attack of its actor','a redirected attack that stayed on the horse',{ param($p) foreach ($k in 'roll','calc','deal','attack') { (At $p 'strike-on' $k).to = 'riderMount' } }),
    @('strike-on was paid by rider with MountedCombatWindowBuff','a real-time payment',{ param($p) (Debt $p).buff = 'MountedCombatWindowBuff:0' }),
    @('strike-on actions of rider','a swift action paid at once',{ param($p) (Unit $p 'strike-on' 'rider').actions[2] += 1.0 }),
    @('Step strike-next holds no attack of its actor','a second redirect in the same round',{ param($p) foreach ($k in 'roll','attack') { (At $p 'strike-next' $k).to = 'rider' } }),
    @('strike-next immediate actions paid','a payment for the attack that stayed',{ param($p) Extra $p 'strike-next' 'MountedCombatOwedBuff' }),
    @('the round of strike-next','a second attack a round later',{ param($p) foreach ($e in @($p.events | Where-Object { $_.step -ceq 'strike-next' })) { $e.turn[0]++ } }),
    @('his debt at strike-next','a debt that was gone before the second attack',{ param($p) (Unit $p 'strike-next' 'rider' 'before').buffs = @() }),
    @('rider-three actions','a next turn that has its swift action',{ param($p) (Unit $p 'rider-three' 'rider').actions[2] = 0.0 }),
    @('rider-three actions of the horse','a horse that pays with him',{ param($p) (Unit $p 'rider-three' 'riderMount').actions[2] = 6.0 }),
    @('rider-four actions','a second turn without its swift action',{ param($p) (Unit $p 'rider-four' 'rider').actions[2] = 6.0 }),
    @('rider-four immediate actions','a debt left over',{ param($p) (Unit $p 'rider-four' 'rider').buffs = (Unit $p 'strike-on' 'rider').buffs }),
    @('The debt was not paid at the start of his next turn','a debt paid a turn late',{ param($p) $on = (Debt $p).instance; @($p.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $on })[0].step = 'rider-four' })
)) { Refuse $turns $case[0] $case[1] $case[2] }
