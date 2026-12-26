# Dot-sourced by Test-CavalierPlan.ps1 after Test-LiegePlan.ps1, whose helpers it uses too: the plans liege-mounted and liege-turns played offline, worlds in
# which the product has one defect, and records altered in one way.
$saddle = New-KmcPlanSample $kmc 'cav08-plan-liege-mounted-01'; Accept $saddle 'liege-mounted'; $turns = New-KmcPlanSample $kmc 'cav08-plan-liege-turns-01'; Accept $turns 'liege-turns'
$before = Row (ConvertFrom-Json -InputObject $turns).game.cavalierIsolatedCold.combatFixture.plan 'past-surprise'; Check ([double]$before.done.t - [double]$before.t -ge 9.99) 'OFFLINE the game clock runs in turn-based mode before the fight'
foreach ($name in 'liege-mounted','liege-turns') { foreach ($heading in 'lane-45','lane-165','lane-285') { Accept (New-KmcPlanSample $kmc "cav08-plan-$name-01" $heading) "$name on $heading" } }
foreach ($case in @(
    @('liege-mounted','liege-by-rider','Step horse-on holds no attack of its actor','his reach is measured from himself, not from his horse'),
    @('liege-mounted','liege-free','horse-on immediate actions paid','a redirect is free'),
    @('liege-mounted','shield-everywhere','armor class over the ally','an ally''s bonus is too high'),
    @('liege-turns','liege-free','strike-on immediate actions paid','a redirect on an enemy''s turn is free'),
    @('liege-turns','liege-forgets','Step strike-next holds not exactly one attack of t-one against riderMount','a second redirect in the same round is taken'),
    @('liege-turns','debt-kept','The debt was not paid at the start of his turn in rider-three','the debt is never paid'),
    @('liege-turns','liege-deaf','Step strike-again holds not exactly one attack of t-one against rider','an attack of opportunity in another''s turn never comes to the redirect'),
    @('liege-turns','mount-twice','The horse had a turn or a preparation of its own','the horse is prepared twice in one turn'),
    @('liege-turns','debt-twice','rider-three actions','the debt is paid twice')
)) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav08-plan-$($case[0])-01" $case[1]) $null) $case[2] "a world where $($case[3])" }
function Debt($Plan) { return @($Plan.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -clike 'MountedCombatOwedBuff:*' })[0] }
function Ends($Plan, $Given) { return @($Plan.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $Given.instance })[0] }
function Seen($Plan, [string]$Step, [string]$Name) { return @((Row $Plan $Step).result.units | Where-Object { $_.unit -ceq $Name })[0] }
# So far from the horse at the blow, on the side where the unit stands.
function Aside($Plan, [string]$Step, [string]$Name, [double]$Meters) { $at = (At $Plan $Step 'attack').standing; $x = $at.$Name[0] - $at.riderMount[0]; $z = $at.$Name[1] - $at.riderMount[1]; $far = [Math]::Sqrt($x * $x + $z * $z); $at.$Name[0] = $at.riderMount[0] + $x * $Meters / $far; $at.$Name[1] = $at.riderMount[1] + $z * $Meters / $far }
function Starting($Plan, [string]$Step, [string]$Name) { return @($Plan.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.step -ceq $Step -and $_.unit -ceq $Name })[0] }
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
    @('After horse-on the actions of riderMount were 0/3/0','a horse that pays its own action',{ param($p) (Unit $p 'horse-on' 'riderMount').actions[1] = 3.0 }),
    @('At the blow of ally-on his actions were 6/0/6','a standard action beside it',{ param($p) (At $p 'ally-on' 'attack').standing.rider[2] = 6.0 }),
    @('The foe was','a foe within the rider''s own reach',{ param($p) $at = (At $p 'horse-on' 'attack').standing; $at.'t-one'[0] = $at.rider[0]; $at.'t-one'[1] = $at.rider[1] + 1.2 }),
    @('The ally was','an ally too far from the horse',{ param($p) $at = (At $p 'ally-on' 'attack').standing; $at.owner[0] = $at.riderMount[0] + 3.5 }),
    @('The toggle did not go off','a toggle that stayed on',{ param($p) (Unit $p 'redirect-off' 'rider').toggles = (Unit $p 'redirect-off' 'rider' 'before').toggles }),
    @('rider actions at the end','a swift action that never came back',{ param($p) @((Row $p 'seen-end').result.units | Where-Object { $_.unit -ceq 'rider' })[0].actions[2] = 2.0 }),
    @('An immediate action ended 1 s after its round','a payment that outlives its round',{ param($p) (Ends $p (Payment $p 'ally-on')).t += 1 }),
    @('An immediate action ended -0.25 s after its round','a payment that ends a quarter of a second early',{ param($p) $e = Ends $p (Payment $p 'ally-on'); $e.t = (Payment $p 'ally-on').end - 0.25; $e.seconds = 0.25 }),
    @('with 0.25 s left','a payment removed before it was over',{ param($p) (Ends $p (Payment $p 'horse-on')).seconds = 0.25 }),
    @('After horse-on the actions of rider were 0/3/','a move action that he pays when the blow is over',{ param($p) (Unit $p 'horse-on' 'rider').actions[1] = 3.0 }),
    @('After ally-on at seen-late the actions of rider were 0/2/','a move action halfway',{ param($p) (Seen $p 'seen-late' 'rider').actions[1] = 2.0 }),
    @('After horse-on at seen-half the actions of rider were 0/0/0','a swift action that came back early',{ param($p) (Seen $p 'seen-half' 'rider').actions[2] = 0.0 }),
    @('After ally-on at seen-late the actions of riderMount were 6/','a horse that pays later',{ param($p) (Seen $p 'seen-late' 'riderMount').actions[0] = 6.0 }),
    @('his immediate action at seen-half','a payment that was gone halfway',{ param($p) (Seen $p 'seen-half' 'rider').buffs = @() }),
    @('At the blow of horse-on the actions of the horse were 0/3/0','a horse that pays at the blow',{ param($p) (At $p 'horse-on' 'attack').standing.riderMount[3] = 3.0 }),
    @('At the blow of horse-off his actions were 0/0/6','a swift action spent with the toggle off',{ param($p) (At $p 'horse-off' 'attack').standing.rider[4] = 6.0 }),
    @('After horse-off the actions of rider were 0/3/0','a move action spent with the toggle off',{ param($p) (Unit $p 'horse-off' 'rider').actions[1] = 3.0 }),
    @('At the blow of ally-off the actions of the horse were 6/0/0','a horse that pays with the toggle off',{ param($p) (At $p 'ally-off' 'attack').standing.riderMount[2] = 6.0 }),
    @('The foe of ally-on was 0.7 m from the horse','a foe 2.30 m from the horse',{ param($p) Aside $p 'ally-on' 't-one' 2.3 }),
    @('The foe of ally-off was 0.7 m from the horse','the same with the toggle off',{ param($p) Aside $p 'ally-off' 't-one' 2.3 }),
    @('The foe of horse-on stands on the edge of 0.6096 m','a foe on the edge of the reach',{ param($p) Aside $p 'horse-on' 't-one' 2.209 }),
    @('The ally stands on the edge of 1.5 m','an ally on the edge of what is adjacent to the rider',{ param($p) $at = (At $p 'ally-on' 'attack').standing; $at.rider[0] = $at.owner[0] - 2.5; $at.rider[1] = $at.owner[1] })
)) { Refuse $saddle $case[0] $case[1] $case[2] }
# A record altered to stand exactly on a limit is still a right one; a millisecond beyond it is not.
function Agrees([string]$Json, [string]$Name, [scriptblock]$Edit) { $why = Read-Sample $Json $Edit; Check ($null -eq $why) ("OFFLINE accepted: $Name" + $(if ($why) { ' -- ' + $why.Substring(0, [Math]::Min(400, $why.Length)) })) }
function Expire($Plan, [double]$Late) { $given = Payment $Plan 'ally-on'; (Ends $Plan $given).t = [Math]::Round($given.end + $Late, 3) }
function Look($Plan, [double]$After, [double]$More = 0) { $at = (At $Plan 'horse-on' 'attack').t; foreach ($unit in 'rider','riderMount') { (Seen $Plan 'seen-half' $unit).t = [Math]::Round($at + $After, 3) }; (Seen $Plan 'seen-half' 'rider').actions[2] = [Math]::Round(6 - $After + $More, 3) }
foreach ($late in 0.3,-0.005) { Agrees $saddle "a payment that ends $late s after its round" { param($p) Expire $p $late } }
foreach ($late in 0.301,-0.006) { Refuse $saddle "An immediate action ended $late s after its round" "a payment that ends $late s after its round" { param($p) Expire $p $late } }
foreach ($after in 2.5,4.3) { Agrees $saddle "a look $after s after the blow" { param($p) Look $p $after } }
foreach ($after in 2.499,4.301) { Refuse $saddle "seen-half was seen $after s after the blow" "a look $after s after the blow" { param($p) Look $p $after } }
foreach ($more in 0.1,-0.1) { Agrees $saddle "a swift action $more s off the clock" { param($p) Look $p 3 $more } }
foreach ($more in 0.101,-0.101) { Refuse $saddle 'with 3 s of the swift one due' "a swift action $more s off the clock" { param($p) Look $p 3 $more } }
foreach ($left in 5.95,6.05) { Agrees $saddle "a swift action of $left s at the blow" { param($p) (At $p 'horse-on' 'attack').standing.rider[4] = $left } }
foreach ($left in 5.949,6.051) { Refuse $saddle "At the blow of horse-on his actions were 0/0/$left" "a swift action of $left s at the blow" { param($p) (At $p 'horse-on' 'attack').standing.rider[4] = $left } }
foreach ($case in @(
    @('strike-off armor class over','a shield of 3',{ param($p) Shield $p 'strike-off' 3 }),
    @('strike-off immediate actions paid','a payment with the toggle off',{ param($p) Extra $p 'strike-off' 'MountedCombatOwedBuff' }),
    @('Step strike-on holds no attack of its actor','a redirected attack that stayed on the horse',{ param($p) foreach ($k in 'roll','calc','deal','attack') { (At $p 'strike-on' $k).to = 'riderMount' } }),
    @('strike-on was paid by rider with MountedCombatWindowBuff','a real-time payment',{ param($p) (Debt $p).buff = 'MountedCombatWindowBuff:0' }),
    @('strike-on actions of rider at the blow','a swift action spent at the blow and given back',{ param($p) (At $p 'strike-on' 'attack').standing.rider[4] = 6.0 }),
    @('strike-next actions of riderMount at the blow','a horse that pays at the blow and gets it back',{ param($p) (At $p 'strike-next' 'attack').standing.riderMount[4] += 1.0 }),
    @('strike-off actions of rider at the blow','the same with the toggle off',{ param($p) (At $p 'strike-off' 'attack').standing.rider[4] = 6.0 }),
    @('strike-on actions of rider','a swift action paid at once',{ param($p) (Unit $p 'strike-on' 'rider').actions[2] += 1.0 }),
    @('Step strike-next holds no attack of its actor','a second redirect in the same round',{ param($p) foreach ($k in 'roll','attack') { (At $p 'strike-next' $k).to = 'rider' } }),
    @('strike-next immediate actions paid','a payment for the attack that stayed',{ param($p) Extra $p 'strike-next' 'MountedCombatOwedBuff' }),
    @('strike-next was not in the turn of main','a second attack a round later',{ param($p) foreach ($e in @($p.events | Where-Object { $_.step -ceq 'strike-next' })) { $e.turn[0]++ } }),
    @('his debt at strike-next','a debt that was gone before the second attack',{ param($p) (Unit $p 'strike-next' 'rider' 'before').buffs = @() }),
    @('rider-three actions','a next turn that has its swift action',{ param($p) (Unit $p 'rider-three' 'rider').actions[2] = 0.0 }),
    @('rider-three actions of the horse','a horse that pays with him',{ param($p) (Unit $p 'rider-three' 'riderMount').actions[2] = 6.0 }),
    @('rider-four actions','a second turn without its swift action',{ param($p) (Unit $p 'rider-four' 'rider').actions[2] = 6.0 }),
    @('rider-four immediate actions','a debt left over',{ param($p) (Unit $p 'rider-four' 'rider').buffs = (Unit $p 'strike-on' 'rider').buffs }),
    @('The debt was not paid at the start of his turn in rider-three','a debt paid in the turn before his',{ param($p) $e = Ends $p (Debt $p); $e.turn[1] = 'main' }),
    @('The debt was not paid at the start of his turn in rider-three','a debt with the stamp of a later turn',{ param($p) $e = Ends $p (Debt $p); $e.turn[2] += 6 }),
    @('The debt was not paid at the start of his turn in rider-three','a debt paid late in his turn',{ param($p) (Ends $p (Debt $p)).n = (Starting $p 'rider-three' 'riderMount').n + 0.5 }),
    @('preparations of the horse in rider-three','a turn without the horse',{ param($p) $drop = Starting $p 'rider-three' 'riderMount'; $drop.k = 'command' }),
    @('The horse had a turn or a preparation of its own','an own turn of the horse before his',{ param($p) (Starting $p 'main-two' 'owner').unit = 'riderMount' }),
    @('were rider,owner','an enemy who lost his turn',{ param($p) $n = (Starting $p 'one-two' 't-one').n; $all = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.unit -ceq 't-one' -and $_.n -ge $n }); $all[0].k = 'command'; $all[1].k = 'command' }),
    @('The turns of round 2 were','a round without ownerMount',{ param($p) $n = (Starting $p 'one-two' 't-one').n; $all = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.unit -ceq 'ownerMount' -and $_.n -gt $n }); $all[0].k = 'command'; $all[1].k = 'command' }),
    @('The turns of round 2 were','a round in which the owner acts for his horse',{ param($p) $n = (Starting $p 'one-two' 't-one').n; $all = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.unit -ceq 'ownerMount' -and $_.n -gt $n }); $all[0].unit = 'owner'; $all[0].turn[1] = 'owner'; $all[1].unit = 'owner' }),
    @('The turns of round 5 were ownerMount,rider','a turn of ownerMount before his fifth',{ param($p) $all = [Collections.Generic.List[object]]@($p.events); $his = Starting $p 'rider-five' 'rider'
        foreach ($phase in 'start','end') { $e = ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $his -Depth 9 -Compress); $e.unit = 'ownerMount'; $e.phase = $phase; $e.turn[1] = $(if ($phase -ceq 'start') { 'ownerMount' } else { $null }); $all.Insert($all.IndexOf($his), $e) }
        $p.events = $all.ToArray() }),
    @('The turns of round 5 were rider,t-one,owner,ownerMount,main','a whole fifth round',{ param($p) $all = [Collections.Generic.List[object]]@($p.events); $his = Starting $p 'rider-five' 'rider'; $at = $all.IndexOf((Starting $p 'rider-five' 'riderMount')) + 1
        foreach ($turn in 'end/rider','start/t-one','end/t-one','start/owner','end/owner','start/ownerMount','end/ownerMount','start/main','end/main') {
            $e = ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $his -Depth 9 -Compress); $e.phase, $e.unit = $turn.Split('/'); $e.turn[1] = $(if ($e.phase -ceq 'start') { $e.unit } else { $null }); $e.step = 'clear'; $all.Insert($at++, $e) }
        $p.events = $all.ToArray() }),
    @('the fighters','a fight without ownerMount',{ param($p) $p.units.PSObject.Properties.Remove('ownerMount') }),
    @('initiative rolls of riderMount','a ridden horse that rolled no initiative',{ param($p) @($p.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq 'riderMount' })[0].k = 'command' }),
    @('initiative rolls of main','a fighter who rolled another''s initiative too',{ param($p) $e = @($p.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq 'owner' })[0]; $e.by = 'main' }),
    @('against their initiative','an order the initiative does not give',{ param($p) @($p.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq 'main' })[0].result = @($p.events | Where-Object { $_.k -ceq 'init' -and $_.by -ceq 't-one' })[0].result - 1 }),
    @('strike-next reactions after','an attack that takes no reaction',{ param($p) (Unit $p 'strike-next' 't-one').actions[3] = 1 }),
    @('strike-again reactions before','an enemy with two reactions',{ param($p) (Row $p 'strike-again').result.reactions = 2 }),
    @('Step strike-again holds no attack of its actor','an attack of opportunity that stayed on the horse without a debt',{ param($p) foreach ($k in 'roll','calc','deal','attack') { (At $p 'strike-again' $k).to = 'riderMount' } }),
    @('strike-again immediate actions paid','a free redirect of it',{ param($p) @($p.events | Where-Object { $_.step -ceq 'strike-again' -and $_.k -ceq 'buff+' -and [string]$_.buff -clike 'MountedCombatOwedBuff:*' })[0].buff = 'Another:0' }),
    @('rider-five actions','a second debt that costs nothing',{ param($p) (Unit $p 'rider-five' 'rider').actions[2] = 0.0 }),
    @('The foe of strike-next was 0.7 m from the horse','a foe out of reach while he owes',{ param($p) Aside $p 'strike-next' 't-one' 2.3 })
)) { Refuse $turns $case[0] $case[1] $case[2] }
Agrees $turns 'two fighters with the same initiative' { param($p) $r = @{}; foreach ($e in $p.events) { if ($e.k -ceq 'init') { $r[$e.by] = $e } }; $r['ownerMount'].result = $r['owner'].result }
function Shift($Plan, [double]$By) { $at = (Starting $Plan 'rider-four' 'rider').turn[2]; foreach ($e in $Plan.events) { $turn = $e.PSObject.Properties['turn']; if ($null -ne $turn -and $null -ne $turn.Value -and $turn.Value[2] -eq $at -and $turn.Value[1] -ceq 'rider') { $turn.Value[2] = [Math]::Round($at + $By, 3) } } }
foreach ($by in 0.005,-0.005) { Agrees $turns "a turn of his $by s off its round" { param($p) Shift $p $by } }
foreach ($by in 0.006,-0.006) { Refuse $turns 'His turn in rider-four is not a round after the last' "a turn of his $by s off its round" { param($p) Shift $p $by } }
