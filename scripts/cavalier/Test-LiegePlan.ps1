# Dot-sourced by Test-CavalierPlan.ps1, whose helpers it uses: the plan lion-liege played offline, records altered in one way, and its vocabulary.
$redirect = New-KmcPlanSample $kmc 'cav08-plan-lion-liege-01'; Accept $redirect 'lion-liege'
function Payment($Plan, [string]$Step) { return @($Plan.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq 'buff+' -and [string]$_.buff -clike 'MountedCombatWindowBuff:*' })[0] }
function Unit($Plan, [string]$Step, [string]$Name, [string]$Side = 'after') { return @((Row $Plan $Step).$Side | Where-Object { $_.unit -ceq $Name })[0] }
# The shield of the attack on the ally, wherever the roll shows it.
function Shield($Plan, [string]$Step, [int]$Value) { $r = At $Plan $Step 'roll'; $s = @($r.acSources | Where-Object { [string]$_.s -clike 'CavalierLionLiegeFeature:*' })[0]; $r.ac += $Value - $s.v; $s.v = $Value }
foreach ($case in @(
    @('strike-off armor class over','a shield of 3',{ param($p) Shield $p 'strike-off' 3 }),
    @('strike-next armor class over','a shield of 3 for the second attack',{ param($p) Shield $p 'strike-next' 3 }),
    @('does not show the Lion''s shield','a shield nobody gave',{ param($p) (At $p 'strike-off' 'roll').acSources = @() }),
    @('Step strike-on holds no attack of its actor','a redirected attack that stayed on the ally',{ param($p) foreach ($k in 'roll','calc','deal','attack') { (At $p 'strike-on' $k).to = 'owner' } }),
    @('Step strike-on does not bind its roll','a roll against the ally and damage on the Lion',{ param($p) (At $p 'strike-on' 'roll').to = 'owner' }),
    @('The delivery of step strike-on is not its attack''s own','a roll against the Lion and damage on the ally',{ param($p) foreach ($k in 'calc','deal') { (At $p 'strike-on' $k).to = 'owner' } }),
    @('strike-on armor class of the Lion','the ally''s armor class',{ param($p) $r = At $p 'strike-on' 'roll'; $r.ac += 2 }),
    @('strike-on hit points of the ally','an ally who bleeds beside the Lion',{ param($p) (Unit $p 'strike-on' 'owner').hp -= 5 }),
    @('strike-on immediate actions paid','no payment',{ param($p) (Payment $p 'strike-on').buff = 'Another:0' }),
    @('strike-on immediate actions paid','a double payment',{ param($p) $e = @($p.events | Where-Object { $_.step -ceq 'strike-on' -and $_.k -ceq 'command' })[0]; $paid = Payment $p 'strike-on'; foreach ($f in 'k','unit','buff','seconds','end','caster','instance') { Put $e $f $paid.$f } }),
    @('strike-on immediate actions paid','a debt beside the payment',{ param($p) $e = @($p.events | Where-Object { $_.step -ceq 'strike-on' -and $_.k -ceq 'command' })[0]; Put $e 'buff' 'MountedCombatOwedBuff:0'; $e.k = 'buff+' }),
    @('strike-on was paid by owner','a payment of the ally',{ param($p) (Payment $p 'strike-on').unit = 'owner' }),
    @('cost a swift action of 0','a payment without its swift action',{ param($p) (At $p 'strike-on' 'attack').standing.rider[4] = 0.0 }),
    @('cost a swift action of 12','two swift actions at once',{ param($p) (At $p 'strike-on' 'attack').standing.rider[4] = 12.0 }),
    @('cost more than the immediate action','a standard action beside it',{ param($p) (At $p 'strike-on' 'attack').standing.rider[2] = 6.0 }),
    @('strike-on left a swift action of 0','a swift action given back',{ param($p) (Unit $p 'strike-on' 'rider').actions[2] = 0.0 }),
    @('Step strike-next holds no attack of its actor','a second redirect in the same round',{ param($p) foreach ($k in 'roll','attack') { (At $p 'strike-next' $k).to = 'rider' } }),
    @('strike-next immediate actions paid','a payment for the attack that stayed',{ param($p) $e = @($p.events | Where-Object { $_.step -ceq 'strike-next' -and $_.k -ceq 'command' })[0]; Put $e 'buff' 'MountedCombatWindowBuff:0'; $e.k = 'buff+' }),
    @('had a swift action of 0 s at the second attack','a second attack after his action came back',{ param($p) (At $p 'strike-next' 'attack').standing.rider[4] = 0.0 }),
    @('had a swift action of 6 s at the second attack','a refused redirect that took a second swift action without its buff',{ param($p) (At $p 'strike-next' 'attack').standing.rider[4] = 6.0 }),
    @('The toggle did not stay on','a toggle that went off by itself',{ param($p) (Unit $p 'strike-on' 'rider').toggles = @() }),
    @('The toggle was off in strike-reaction','a redirect without the player''s choice',{ param($p) (Unit $p 'strike-reaction' 'rider' 'before').toggles = @() }),
    @('The toggle was not off at first','a toggle that was on',{ param($p) (Unit $p 'redirect-on' 'rider' 'before').toggles = @('CavalierLionLiegeRedirectToggle:x') }),
    @('Step strike-reaction holds no attack of its actor','an opportunity attack that stayed on the ally',{ param($p) foreach ($k in 'roll','calc','deal','attack') { (At $p 'strike-reaction' $k).to = 'owner' } }),
    @('was not free for rider','a toggle that costs an action',{ param($p) (Unit $p 'redirect-on' 'rider').actions[2] = 6.0 })
)) { Refuse $redirect $case[0] $case[1] $case[2] }
# The taker belongs to one attack on somebody else.
foreach ($case in @(@('the target itself','taker','owner'), @('the attacker','taker','t-one'), @('no cavalier of the plan','taker','main'), @('a full attack','full',$true), @('a declared refusal','refuse',$true))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans 'lion-liege.json'))); Put @($plan.steps | Where-Object { $_.id -ceq 'strike-on' })[0] $case[1] $case[2]
    $why = Reason { Assert-KmcCavalierPlanDocument $plan }; Check ($why -clike '*step strike-on (attack) is no one attack that a cavalier takes*') "refused: a taker with $($case[0]) ($why)"
}
