# Dot-sourced by Test-CavalierPlan.ps1: the offline runs of the Sprint 08 breadth plans, worlds with one deliberate defect each (CavalierBreadthWorld.cs) and
# records altered in one way, each refused for the named reason.
$breadth = [ordered]@{}; foreach ($name in 'marks-l12','charge-tb','orders-gendarme','flame-pair','lion-share','paw-reaction','glory-pair') { $breadth[$name] = New-KmcPlanSample $kmc "cav08-plan-$name-01"; Accept $breadth[$name] $name }
# What differed between native runs changes nothing: the lane's direction, which decides the first free point of a band, how far the rider sits ahead of his mount's middle, and ground that rises along the lane.
foreach ($variant in 'saddle-short','slope','lane-45','lane-165','lane-285') { foreach ($name in @($breadth.Keys)) { Accept (New-KmcPlanSample $kmc "cav08-plan-$name-01" $variant) "$name in the world '$variant'" } }
function Wide([string]$Plan, [string]$Fault, [string]$Why, [string]$Name) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav08-plan-$Plan-01" $Fault) $null) $Why "a world where $Name" }
# A defect that a wait of the plan itself meets: the engine's step never completes.
function Stops([string]$Plan, [string]$Fault, [string]$Step, [string]$Name) { Refused (Reason { New-KmcPlanSample $kmc "cav08-plan-$Plan-01" $Fault }) "Step $Step waited in vain" "a world where $Name" }
function Alter([string]$Plan, [string]$Why, [string]$Name, [scriptblock]$Edit) { Refuse $breadth[$Plan] $Why $Name $Edit }
function Seen($Plan, [string]$Step, [string]$Unit, [string]$When = 'after') { return @((Row $Plan $Step).$When | Where-Object { $_.unit -ceq $Unit })[0] }
Alter 'marks-l12' 'on-foot fighter' 'paired control' { param($p) (Row $p 'main-before').result.footBefore.paired = $true }
Alter 'marks-l12' 'on-foot fighter' 'swapped control' { param($p) (Row $p 'main-before').result.footAfter.id = $p.units.rider.id }
Alter 'marks-l12' 'on-foot fighter' 'stale control' { param($p) (Row $p 'main-both').result.footBefore.frame++ }
Alter 'marks-l12' 'on-foot fighter' 'control gained Cavalier' { param($p) (Row $p 'main-both').result.footAfter.cavalier = 1 }
Alter 'marks-l12' 'on-foot fighter' 'wrong fighter blueprint' { param($p) (Row $p 'main-both').result.footAfter.blueprint = 'c'*32 }
# A legitimate partial-cover bonus on the unmarked horse control must be fully accounted for.
function Set-HorseCoverSample($Plan) {
    $roll = At $Plan 'horse-fresh' 'roll'
    $roll.acSources = @([pscustomobject]@{ v=2; s='PartialSoftCoverFact:7e1f43698239476ba573054aa200bd94' })
    $roll.ac += 2
}
$coverReason = Read-Sample $breadth['marks-l12'] { param($p) Set-HorseCoverSample $p }
Check (!$coverReason) "OFFLINE exact partial soft cover on horse-fresh $coverReason"
Alter 'marks-l12' 'horse-fresh armor class' 'extra AC without a source' { param($p) (At $p 'horse-fresh' 'roll').ac += 2 }
Alter 'marks-l12' 'horse-fresh armor class' 'cover hides a stale mark penalty' { param($p) Set-HorseCoverSample $p; (At $p 'horse-fresh' 'roll').ac -= 2 }
Alter 'marks-l12' 'Invalid horse-fresh cover' 'different cover blueprint' { param($p) Set-HorseCoverSample $p; (At $p 'horse-fresh' 'roll').acSources[0].s = 'PartialSoftCoverFact:' + ('0' * 32) }
Alter 'marks-l12' 'Invalid horse-fresh cover' 'wrong cover amount' { param($p) Set-HorseCoverSample $p; (At $p 'horse-fresh' 'roll').acSources[0].v = 4 }
Alter 'marks-l12' 'Invalid horse-fresh control' 'duplicate cover' { param($p) Set-HorseCoverSample $p; $roll = At $p 'horse-fresh' 'roll'; $roll.acSources += $roll.acSources[0] }
Wide 'marks-l12' 'marks-double' 'armor class over the foe''s own' 'two casters near give the penalty twice'
Wide 'marks-l12' 'marks-pair' 'main-single armor class over the foe''s own' 'one mark alone costs no armor class'
Wide 'marks-l12' 'marks-far' 'main-fallen armor class over the foe''s own' 'a mark without a caster near still costs armor class'
Wide 'marks-l12' 'marks-pet' 'The damage of horse-second holds 12' 'the caster''s horse has his Challenge damage'
Wide 'marks-l12' 'horse-more' 'the damage of horse-second over horse-fresh' 'the caster''s horse has 12 more damage from elsewhere'
Wide 'marks-l12' 'sword-stays' 'the attack bonus of second-foot over second-before' 'the riding bonus stays on foot'
Wide 'marks-l12' 'sword-spreads' 'the attack bonus of main-both over main-before' 'the riding bonus helps the third attacker'
Wide 'marks-l12' 'shield-all' 'dead-before' 'the deflection stands against every undead'
Wide 'marks-l12' 'confirm-double' 'the confirmation armor class over his own' 'the deflection counts twice on a confirmation'
Wide 'marks-l12' 'marks-fall' 'main-fallen marks on t-foe' 'the mark goes with the fall of its caster'
Wide 'marks-l12' 'marks-stale' 'main-fresh armor class over the foe''s own' 'a penalty is left behind for the next fight'
Wide 'marks-l12' 'uses-kept' 'mark uses after' 'a Challenge costs no use'
Wide 'marks-l12' 'reduction-kept' 'rider-marked reduction' 'the marked undead keeps its reduction in turn-based combat'
Wide 'marks-l12' 'stand-unpaid' 'opportunities after it' 'the answer in the hostile''s turn costs no opportunity'
Alter 'marks-l12' 'standing casters who threaten' 'a penalty although nobody near is recorded' { param($p) (At $p 'main-away' 'attack').threats = @('main') }
Alter 'marks-l12' 'The two marks are one buff' 'one mark for both casters' { param($p) (At $p 'mark-second' 'buff+').instance = (At $p 'mark' 'buff+').instance }
Alter 'marks-l12' 'the horse of mount-second' 'a second rider on the first one''s horse' { param($p) (Row $p 'mount-second').result.pair.mount = $p.units.riderMount.id }
Alter 'marks-l12' 'paid another action too' 'a mark that costs a move action as well' { param($p) $c = (Row $p 'mark').result.command; @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $c -and $_.phase -ceq 'act' })[0].paid[1] = 3 }
Alter 'marks-l12' 'uses of rider at peace' 'a use that came back with the end of the fight' { param($p) @(@((Row $p 'peace').result.units | Where-Object { $_.unit -ceq 'rider' })[0].resources | Where-Object { [string]$_[0] -clike 'CavalierChallengeResource:*' })[0][1] = 4 }
Alter 'marks-l12' 'did not fall once, unconscious' 'a caster who died' { param($p) @($p.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq 'second' })[0].state = 'Dead' }
Wide 'charge-tb' 'pounce-all' 'the whole attack bonus of swing 1' 'the later swings of a Pounce have the first one''s bonus'
Wide 'charge-tb' 'banner-more' 'swing 1 morale' 'the Banner gives the later swings more'
Wide 'charge-tb' 'pounce-less' 'the whole attack bonus of' 'every charged swing has one less'
Wide 'charge-tb' 'shell-free' 'which command native charges' 'the ability pays nothing and the first swing pays'
Wide 'charge-tb' 'shell-twice' 'which command native charges' 'the first swing writes the cooldown again'
Wide 'charge-tb' 'charge-short' 'The ability of charge-first paid' 'a charge leaves the move action'
Wide 'charge-tb' 'guard-silent' 'The charge met 0 requests' 'nobody answers the pair that leaves its reach'
Wide 'charge-tb' 'guard-twice' 'requests and 2 opportunity attacks' 'one hostile answers twice'
Wide 'charge-tb' 'charge-lasts' 'the whole attack bonus of' 'the charge''s bonus lasts into the next turn'
Wide 'charge-tb' 'stun-hollow' 'holds the buff and is not stunned' 'the stun has no effect'
Check ($null -eq (Read-Sample (New-KmcPlanSample $kmc 'cav08-plan-charge-tb-01' 'charge-late') $null)) 'OFFLINE charge-tb: a paid ability whose order begins a second later is accepted'
# The mount's own attack after the charge: one, paid by the mount, or none for the plan's reason, and said so by the product.
Wide 'charge-tb' 'follow-lost' 'lacks an order for riderMount' 'the mount makes no attack after a charge it stands beside'
Wide 'charge-tb' 'follow-twice' 'made 2 attacks after charge-low' 'the mount attacks twice after a charge'
Wide 'charge-tb' 'follow-unpaid' 'cost no standard action' 'the mount''s attack costs it nothing'
Alter 'charge-tb' 'that debt is not its own' 'a mount that pays half a second too little in its rider''s turn' { param($p) $o = (Row $p 'charge-first').result.alsoOrder; @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.command -eq $o })[0].paid[0] = 5.5 }
Wide 'charge-tb' 'follow-silent' 'does not show how its mount''s part ended' 'the product says nothing of the mount''s part'
foreach ($side in 'spear-near','spear-far') { Accept (New-KmcPlanSample $kmc 'cav08-plan-orders-gendarme-01' $side) "orders-gendarme with the longspear's charge ending at $side" }
Wide 'charge-tb' 'follow-misread' 'does not measure the mount''s reach' 'the measured reach contradicts its own distance'
Wide 'orders-gendarme' 'follow-other' 'The mount''s part of charge-spear ended as' 'the mount''s attack is skipped for another reason'
Alter 'charge-tb' 'began before the charge of charge-low had ended' 'a mount''s attack inside the charge' { param($p) $r = (Row $p 'charge-low').result; $s = @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $r.alsoOrder -and $_.phase -ceq 'start' })[0]; $e = @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $r.order -and $_.phase -ceq 'end' })[0]; $s.command = $r.order; $s.phase = 'end'; $s.unit = 'rider'; $e.command = $r.alsoOrder; $e.phase = 'start'; $e.unit = 'riderMount' }
Alter 'charge-tb' 'is not what its mount did' 'a hit the product calls a miss' { param($p) $f = (Row $p 'charge-low').result.follow; $f.strike = $(if ($f.strike -ceq 'hit') { 'miss' } else { 'hit' }) }
Alter 'charge-tb' 'was not before' 'a mount that was not first' { param($p) @($p.events | Where-Object { $_.step -ceq 'spawn-last' -and $_.k -ceq 'init' -and $_.by -ceq 'riderMount' })[0].result = -90 }
Alter 'charge-tb' 'The mount moved' 'a charge in which the mount stood still' { param($p) (Seen $p 'charge-low' 'riderMount').at = (Seen $p 'charge-low' 'riderMount' 'before').at }
Alter 'charge-tb' 'qualifying strike' 'a second swing that owns the charge''s effects' { param($p) @($p.events | Where-Object { $_.step -ceq 'charge-pounce' -and $_.k -ceq 'attack' })[1].qualifies = $true }
Alter 'charge-tb' 'holds 2 deliveries for 3 hits' 'a second swing whose damage is missing' { param($p) $a = @($p.events | Where-Object { $_.step -ceq 'charge-pounce' -and $_.k -ceq 'attack' })[1]; @($p.events | Where-Object { $_.k -ceq 'deal' -and $_.id -eq $a.deal })[0].fake = $true }
Alter 'charge-tb' 'phases of the order' 'an order that was interrupted and went on' { param($p) $o = (Row $p 'charge-pounce').result.order; @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $o -and $_.phase -ceq 'act' })[1].phase = 'end' }
Alter 'charge-tb' 'phases of the order' 'swings without their acts' { param($p) $o = (Row $p 'charge-pounce').result.order; @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $o -and $_.phase -ceq 'act' })[2].command = 999999 }
Alter 'charge-tb' 'counts 1 charged attacks and holds 3' 'a count of one attack for three swings' { param($p) (Row $p 'charge-pounce').result.attacks = 1 }
Alter 'charge-tb' 'Act 1 of charge-pounce is not its own swing''s' 'a swing recorded after its own act' { param($p) $o = (Row $p 'charge-pounce').result.order; $s = @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.order -eq $o })[1]; $s.n = @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $o -and $_.phase -ceq 'act' })[1].n + 0.5 }
Alter 'charge-tb' 'charge-pounce' 'a swing of another order, counted as it is' { param($p) $r = (Row $p 'charge-pounce').result; @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.order -eq $r.order })[1].order = 999999; $r.attacks = 2 }
Alter 'charge-tb' 'against the charged foe' 'a trip of somebody else' { param($p) (At $p 'charge-pounce' 'maneuver').to = 'main' }
Alter 'charge-tb' 'Act 0 of charge-low left' 'a cooldown written anew at the strike' { param($p) $o = (Row $p 'charge-low').result.order; @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $o -and $_.phase -ceq 'act' })[0].paid[0] = 5.9 }
Alter 'charge-tb' 'the difficulty class' 'a save against another difficulty' { param($p) (At $p 'charge-last' 'save').dc -= 1 }
# charge recovery. Reproduce the original stranded rider in the offline world,
# including 45 idle game seconds after dismount. No change to the admitted plan.
$chargeId = 'cav08-plan-charge-tb-01'
$stranded = ConvertFrom-Json -InputObject (Get-KmcCavalierPlanSelection $chargeId).text
$stranded.steps = @($stranded.steps | Where-Object { $_.id -cnotlike '*-recovery' -or $_.id -ceq 'quiet-recovery' })
@($stranded.steps | Where-Object id -eq 'quiet-recovery')[0].count = 45
Refused (Reason { [CavalierChassisProbe]::PlayOrderPlan($kmc, (ConvertTo-Json -InputObject $stranded -Depth 30), '', '', (Test-KmcCleanWriter $chargeId)) }) 'mount-last waited in vain for the spent Standard' 'out-of-combat time cannot recover the first turn'
$noEncounter = ConvertFrom-Json -InputObject (Get-KmcCavalierPlanSelection $chargeId).text
$noEncounter.steps = @($noEncounter.steps | Where-Object { $_.id -cnotin 'spawn-recovery','clear-recovery' })
Refused (Reason { [CavalierChassisProbe]::PlayOrderPlan($kmc, (ConvertTo-Json -InputObject $noEncounter -Depth 30), '', '', (Test-KmcCleanWriter $chargeId)) }) 'No cooldown ticks outside combat' 'a full readiness wait cannot drain the spent turn at peace'
Alter 'charge-tb' 'ordinary Standard paid before recovery' 'the strike was free' { param($p) @($p.events | Where-Object { $_.step -ceq 'strike-next' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0].paid[0] = 0 }
Alter 'charge-tb' 'spawn-recovery spent turn action 0' 'exploration granted a fresh Standard' { param($p) (Seen $p 'spawn-recovery' 'rider' 'before').actions[0] = 0 }
Alter 'charge-tb' 't-recovery recovery initiative' 'no recovery foe initiative' { param($p) @($p.events | Where-Object { $_.step -ceq 'spawn-recovery' -and $_.k -ceq 'init' -and $_.by -ceq 't-recovery' })[0].by = 'main' }
Alter 'charge-tb' 'commands or attacks during recovery' 'an opportunity interrupts the quiet encounter' { param($p) @($p.events | Where-Object { $_.step -ceq 'spawn-recovery' -and $_.k -ceq 'init' -and $_.by -ceq 'main' })[0].k = 'aoo' }
Alter 'charge-tb' 'recovery in combat' 'six seconds passed at peace' { param($p) (Seen $p 'quiet-recovery' 'rider').combat = $false }
Alter 'charge-tb' 'initiative complete before quiet round' 'rider still waiting for initiative' { param($p) (Seen $p 'ready-recovery' 'rider').waits = $true }
Alter 'charge-tb' 'No full round' 'only 5.999 seconds passed' { param($p) $row = Row $p 'quiet-recovery'; $row.done.t = $row.t + 5.999; (Seen $p 'quiet-recovery' 'rider').t = $row.done.t }
Alter 'charge-tb' 'outside the recovery encounter' 'clock advances beyond the removal' { param($p) $row = Row $p 'quiet-recovery'; $row.done.t += 1; (Seen $p 'quiet-recovery' 'rider').t = $row.done.t }
Alter 'charge-tb' 'mount-last after recovery action 0' 'remount while Standard still spent' { param($p) (Seen $p 'mount-last' 'rider' 'before').actions[0] = 6 }
Wide 'orders-gendarme' 'mastery-twice' 'charge-sword' 'the mount''s Strength counts twice'
Wide 'orders-gendarme' 'mastery-early' 'weapon bonus over' 'the mount''s Strength stands in the weapon''s statistics too'
Wide 'orders-gendarme' 'glory-self' 'holds not exactly one attack of second' 'his own critical hit gives him another attack'
Wide 'orders-gendarme' 'immune-ignored' 'his opportunity attacks and requests' 'he attacks a foe that was immune'
Wide 'orders-gendarme' 'outflank-too' 'his opportunities at the critical' 'Outflank gives him a second attack for one critical hit'
Wide 'orders-gendarme' 'outflank-late' 'requests of Outflank for rider at the critical' 'only the answer to the critical hit asks the other holder of Outflank'
Refuse (New-KmcPlanSample $kmc 'cav08-plan-orders-gendarme-01' 'outflank-late') 'requests of Outflank for rider at the critical' 'an answer that is a critical hit itself and is the only one to ask the other holder' { param($p) $a = @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq 'second' -and $_.opportunity } | Select-Object -Last 1)[0]; $r = @($p.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll })[0]; $r.threat = $true; $r.confirmed = $true }
Alter 'orders-gendarme' 'did not ask the other holder before another attack' 'an opportunity of the other holder that comes only after the answer' { param($p) $l = @($p.events | Where-Object { $_.k -ceq 'roll' -and $_.by -ceq 'second' } | Select-Object -Last 1)[0].n; @($p.events | Where-Object { $_.step -ceq 'crit-both' -and $_.k -ceq 'aoo' -and $_.unit -ceq 'rider' })[0].n = $l + 0.5 }
# The declared die of that blow then has no command of its owner, which the strike's own reader refuses first; an attack with another source reaches the case itself.
Alter 'orders-gendarme' 'owner of the declared attack die is not a separate opportunity attack' 'a critical hit that Outflank never answered' { param($p) foreach ($e in @($p.events | Where-Object { $_.k -ceq 'command' -and $_.unit -ceq 'rider' -and $_.type -ceq 'UnitAttackOfOpportunity' })) { $e.unit = 'main' } }
Alter 'orders-gendarme' 'gave the other holder no attack' 'a critical hit answered by another feat than Outflank' { param($p) foreach ($e in @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.unit -ceq 'rider' -and $_.type -ceq 'UnitAttackOfOpportunity' })) { $e.source = 'another-feat' } }
Alter 'orders-gendarme' 'The damage of charge-spear' 'a charge without a mark that has the Challenge''s damage' { param($p) $w = @($p.events | Where-Object { $_.step -ceq 'charge-spear' -and $_.k -ceq 'weapon' })[0]; $w.modifiers = @($w.modifiers) + [pscustomobject]@{ v = 20; d = 'UntypedStackable'; s = 'CavalierChallengeFeature:x' } }
Alter 'orders-gendarme' 'holds a feature of the base path' 'a Gendarme with Tactician' { param($p) $p.actors.second.sheet.features += 'CavalierTacticianFeature:x:1' }
Alter 'orders-gendarme' 'stunned, staggered or asked for a save' 'a stun of the Gendarme''s charge' { param($p) (Seen $p 'charge-sword' 't-sword').conditions = @('Stunned') }
Wide 'flame-pair' 'rush-twice' 'the speed of walk-three' 'the second turn has a Rush again'
Wide 'flame-pair' 'rush-stays' 'the speed after it' 'the Rush''s speed stays after the first move'
Wide 'flame-pair' 'rush-short' 'm only at its first speed' 'the Rush ends on the way'
Wide 'flame-pair' 'pace-terrain' 'all the way' 'the mount runs slower than its range says'
Wide 'flame-pair' 'pace-lost' 'all the way' 'the mount''s given speed goes in the middle of the charge and is there again at its end'
Wide 'flame-pair' 'pace-changed' 'all the way' 'the mount runs at another speed in the middle of the charge'
Wide 'flame-pair' 'mount-twice' 'prepared the mount 2 times' 'one turn of his prepares the mount a second time'
Wide 'flame-pair' 'turn-over' 'did not run inside one open turn of his' 'his orders come after the end of his turn'
# A first move whose last single step came after the Rush is a correct one; one that stopped, lost the Rush and went on is not.
$whole = Read-Sample $breadth['flame-pair'] { param($p) $r = (Row $p 'walk-one').result; $f = [int]@($r.walks[0])[0][2]; $r.walks = @(, @(@(3.9, 0, $f, 12, 12), @(0.1, 0, ($f - 10), 1, 0))) }
Check ($null -eq $whole) ('OFFLINE flame-pair accepts a first move whose last step, with the path over, came after the Rush' + $(if ($whole) { " -- $whole" }))
Alter 'flame-pair' 'The speed changed on the way in walk-one' 'a last step without the Rush while the path went on' { param($p) $r = (Row $p 'walk-one').result; $f = [int]@($r.walks[0])[0][2]; $r.walks = @(, @(@(3.9, 0, $f, 12, 12), @(0.1, 0, ($f - 10), 1, 1))) }
Alter 'flame-pair' 'let the mount go on its way' 'a charge that loses the mount in the middle of its run' { param($p) $r = (Row $p 'charge-terrain').result; $d = @($r.drives | Where-Object { $_[1] -gt 1 })[0]; $r.drives = @(@(3.0, 5, $d[2], $d[3], $true), @(1.0, 2, $d[2], $d[3], $false), @(4.0, 6, $d[2], $d[3], $true)) }
Alter 'flame-pair' 'm only at its first speed' 'a first move interrupted after a metre' { param($p) $r = (Row $p 'walk-one').result; $r.walks = @(, @(@(1.0, 0, 60, 4, 4), @(0.1, 0, 50, 1, 0), @(2.9, 0, 50, 15, 14))) }
Alter 'flame-pair' 'The speed changed on the way in walk-one' 'a first move interrupted after three metres' { param($p) $r = (Row $p 'walk-one').result; $f = [int]@($r.walks[0])[0][2]; $r.walks = @(, @(@(3.0, 0, $f, 8, 8), @(0.1, 0, ($f - 10), 1, 0), @(0.9, 0, ($f - 10), 5, 4))) }
Wide 'flame-pair' 'uses-kept' 'did not end as declared' 'Blaze of Glory comes a second time'
Alter 'flame-pair' 'The mount began a turn of its own' 'a turn of the mount''s own' { param($p) $e = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 'main' })[1]; $e.unit = 'riderMount'; $e.turn[1] = 'riderMount' }
Alter 'flame-pair' 'the round of his turn' 'a second turn of his in one round' { param($p) $h = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 'rider' -and $_.turn[1] -ceq 'rider' }); $h[2].turn[0] = $h[1].turn[0] }
Alter 'flame-pair' 'wall-blaze reason' 'a charge refused for another reason' { param($p) (Row $p 'wall-blaze').result.policy = 'Mounted Charge requires the rider''s standard action.' }
Alter 'flame-pair' 'wall-blaze measured' 'a mount slowed although Blaze of Glory burns' { param($p) (Row $p 'wall-blaze').result.range = 15.24 }
Alter 'flame-pair' 'wall-plain action 0 after' 'a refused charge that cost his action' { param($p) (Seen $p 'wall-plain' 'rider').actions[0] = 6 }
Stops 'lion-share' 'share-far' 'main-late' 'the share reaches beyond 30 feet'
Stops 'lion-share' 'share-hollow' 'mount-shared' 'a horse has the share and not its feat'
Stops 'lion-share' 'share-drops-all' 'pet-keeps' 'the end of one share takes the feat of the other'
Stops 'lion-share' 'share-takes-own' 'owner-still' 'the end of a share takes the trained ally''s own feat'
Wide 'lion-share' 'share-renews' 'the trained ally before, under and after the shares' 'the trained ally''s feat is replaced by another one'
Wide 'lion-share' 'share-renews-own' 'the cavalier before and after the shares' 'the cavalier''s own feat is replaced by another one'
Wide 'lion-share' 'control-keeps' 'The ordinary control changed' 'the ordinary control keeps a feature'
Wide 'lion-share' 'uses-kept' 'share uses after' 'a share costs no use'
Alter 'lion-share' 'who was given the share of share' 'an ally in reach who was given nothing' { param($p) @((Row $p 'share').result.field | Where-Object { $_[0] -ceq 'main' })[0][1] = 9.0 }
Alter 'lion-share' 'from him afterwards' 'a late ally who never came near' { param($p) @((Row $p 'both').result.units | Where-Object { $_.unit -ceq 'main' })[0].at[0] += 30 }
Alter 'lion-share' 'was not given for 30 s' 'a share of fewer rounds' { param($p) $e = @($p.events | Where-Object { $_.step -ceq 'share' -and $_.k -ceq 'buff+' })[0]; $e.seconds -= 6; $e.end -= 6 }
Alter 'lion-share' 'the share command' 'a Gendarme who can share' { param($p) (Row $p 'share-gendarme').result.held = $true }
Wide 'paw-reaction' 'guard-free' 'rolled 2 dice' 'the check of the dog''s defense costs nothing'
Wide 'paw-reaction' 'reaction-forgotten' 'hit-owed result' 'the ward''s reroll leaves no debt'
Wide 'paw-reaction' 'debt-kept' 'was not paid at the start of his turn' 'the debt is never paid'
Alter 'paw-reaction' 'result is' 'a checked hit that stood' { param($p) (At $p 'hit-checked' 'roll').result = 'Hit' }
Alter 'paw-reaction' 'litany-owed wards spent' 'another ward in the place of the one he kept' { param($p) @((Seen $p 'litany-owed' 'rider').buffs | Where-Object { [string]$_.buff -clike 'CavalierPawWardWillBuff:*' })[0].instance = 999999 }
Alter 'paw-reaction' 'hit-checked actions of rider' 'a reaction paid at once and owed as well' { param($p) (Seen $p 'hit-checked' 'rider').actions[2] = 6 }
Alter 'paw-reaction' 'rider-two actions' 'a debt that takes his move action too' { param($p) (Seen $p 'rider-two' 'rider').actions[1] = 3 }
Alter 'paw-reaction' 'rider-two actions of the dog' 'a debt that the dog pays with him' { param($p) (Seen $p 'rider-two' 'riderMount').actions[2] = 6 }
Alter 'paw-reaction' 'the reason of hit-owed' 'a dog that was not defended because the preference was off' { param($p) (At $p 'hit-owed' 'defense').refusal = 'PreferenceOff' }
Alter 'paw-reaction' 'hit-checked total' 'a check whose sum is another one' { param($p) (At $p 'hit-checked' 'skill').total += 1 }
Alter 'paw-reaction' 'effects of the spell' 'a failed save without its effect' { param($p) foreach ($e in @($p.events | Where-Object { $_.step -ceq 'litany-owed' -and $_.k -ceq 'buff+' })) { $e.unit = 'riderMount' } }
Wide 'glory-pair' 'outflank-silent' 'feats that asked for rider' 'Outflank is held and asks nobody, with every attack as before'
Wide 'glory-pair' 'seize-silent' 'feats that asked for rider' 'Seize the Moment is held and asks nobody, with every attack as before'
Wide 'glory-pair' 'answer-double' 'opportunity attacks of rider at both' 'the critical hit of an answer costs the other two opportunities'
Wide 'glory-pair' 'ally-loop' 'opportunity attacks of rider at ally' 'the ally''s own opportunity brings Steal Glory back'
Alter 'glory-pair' 'the critical hit of the answer of rider' 'an answer that was no critical hit' { param($p) $a = @($p.events | Where-Object { $_.step -ceq 'crit-plain' -and $_.k -ceq 'attack' -and $_.by -ceq 'rider' -and $_.opportunity })[0]; @($p.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll })[0].confirmed = $false }
Alter 'glory-pair' 'attacks of rider for the critical hit of the answer' 'a critical hit of an answer that gives the other nothing' { param($p) $c = @($p.events | Where-Object { $_.k -ceq 'command' -and $_.unit -ceq 'rider' -and $_.type -ceq 'UnitAttackOfOpportunity' } | Select-Object -Last 1)[0].command; foreach ($e in @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $c })) { $e.cause = 0 } }
Alter 'glory-pair' 'opportunities left to second after both' 'an opportunity more than the two that were spent' { param($p) @((Row $p 'seen-both').result.units | Where-Object { $_.unit -ceq 'second' })[0].actions[3] = 0 }
Alter 'glory-pair' 'owner of the declared attack die' 'a declared die that the ally''s opportunity attack took before his strike' { param($p) $a = @($p.events | Where-Object { $_.step -ceq 'crit-ally' -and $_.k -ceq 'attack' -and $_.by -ceq 'owner' }); $s = @($a | Where-Object { -not $_.opportunity })[0].roll; $o = @($a | Where-Object { $_.opportunity })[0].roll; foreach ($e in @($p.events | Where-Object { $_.step -ceq 'crit-ally' -and $_.k -ceq 'die' -and $_.by -ceq 'owner' -and $_.rule -eq $s })) { $e.rule = $o } }
Alter 'glory-pair' 'is not the game''s own' 'an opportunity of the ally that Steal Glory gave' { param($p) $a = @($p.events | Where-Object { $_.step -ceq 'crit-ally' -and $_.k -ceq 'attack' -and $_.by -ceq 'owner' -and $_.opportunity })[0]; foreach ($e in @($p.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $a.order })) { $e.source = 'CavalierCockatriceStealGloryFeature:x' } }
Alter 'glory-pair' 'no flanking pair' 'two holders of Outflank side by side' { param($p) foreach ($e in @($p.events | Where-Object { $_.step -ceq 'crit-both' -and $_.k -ceq 'attack' })) { $e.standing.second = @($e.standing.rider[0], $e.standing.rider[1], $e.standing.second[2], $e.standing.second[3], $e.standing.second[4], $e.standing.second[5]) } }
Wide 'orders-gendarme' 'second-aside' 'requests of Outflank for second' 'the Cockatrice has nobody opposite him and Outflank asks for the other one alone'
Alter 'orders-gendarme' 'requests of Outflank for rider' 'no request for the independent holder' { param($p) @($p.events | Where-Object { $_.step -ceq 'crit-both' -and $_.k -ceq 'request' -and $_.unit -ceq 'rider' })[0].roll = 0 }
# The landing point of a charge lies one reach of the rider's own weapon before the bodies touch: 8.29 m up the lane here. One who stands 1.94 m short of it is not in the way, one
# 1.09 m short is.
Refused (Played 'flame-pair' { param($p) (Of $p 'main-blocks').lane = 6.35 }) 'the charge was allowed' 'a creature before the landing point that a longer reach would have met'
$close = Played 'flame-pair' { param($p) (Of $p 'main-blocks').lane = 7.2 }; Check ($close -clike '{*') ('OFFLINE flame-pair: a creature 1.09 m before the landing point still stops the charge' + $(if ($close -cnotlike '{*') { " -- $close" }))
# One source listed twice, the right value first, in three readers of earlier sprints.
function Twice([string]$Run, [string]$Step, [string]$List, [string]$Source, [string]$Why) { Refuse (New-KmcPlanSample $kmc $Run) $Why "$Source counted twice in $Step" { param($p) $roll = @($p.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq 'roll' -and @($_.$List | Where-Object { [string]$_.s -clike "${Source}:*" }).Count })[0]; $one = @($roll.$List | Where-Object { [string]$_.s -clike "${Source}:*" })[0]; $roll.$List = @($one) + @($roll.$List) } }
Twice 'cav07-plan-flame-blaze-01' 'charge-terrain' 'sources' 'CavalierChargeFeature' 'holds 2 bonuses of CavalierChargeFeature'
Twice 'cav07-plan-flame-l5-01' 'mark-strikes' 'acSources' 'CavalierFlameSpreeBuff' 'mark-strikes does not show the chain''s 6'
Twice 'cav05-plan-lion-call-01' 'mark-strikes' 'acSources' 'CavalierLionChallengeFeature' 'mark-strikes does not show the dodge bonus as it counts'
# The engine's own verdict on a mounted charge: the compiled method that PlanCharge asks, on the traces recorded above and on the same ones altered.
$decides = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost').GetMethod('PlanOneCharge', [Reflection.BindingFlags]'Static,NonPublic')
function Charged([string]$Step, [bool]$Pounce, [bool]$Accepted, [string]$Name, [scriptblock]$Edit, [string]$Foe = $Step.Replace('charge-', 't-')) {
    $p = (ConvertFrom-Json -InputObject $breadth['charge-tb']).game.cavalierIsolatedCold.combatFixture.plan; $r = (Row $p $Step).result; $rows = New-Object Collections.ArrayList; foreach ($e in $p.events) { if ($e.step -ceq $Step) { [void]$rows.Add($e) } }
    if ($Edit) { $null = & $Edit $rows $r }; $list = [Newtonsoft.Json.Linq.JArray]::Parse((ConvertTo-Json -InputObject $rows.ToArray() -Depth 20))
    $said = $decides.Invoke($null, [object[]]@($list, 'rider', $Foe, [int]$r.command, [int]$r.order, $Pounce)); Check ($said -eq $Accepted) "the engine $(if ($Accepted) { 'accepts' } else { 'refuses' }) $Name"
}
function Swing($Rows, [int]$At) { return @($Rows | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq 'rider' })[$At] }
function Shell($Rows) { return @($Rows | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitUseAbility' })[0] }
function Again($Row) { return ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $Row -Depth 20) }
Charged 'charge-low' $false $true 'one strike of one charge'
Charged 'charge-pounce' $true $true 'the three swings of one charge of a rider with Pounce'
Charged 'charge-guarded' $false $true 'a charge on whose way a hostile made an opportunity attack' -Foe 't-far'
Charged 'charge-pounce' $false $false 'three swings of a rider without Pounce'
Charged 'charge-pounce' $true $false 'a second ability act of the rider in the same charge' { param($Rows) $two = Again (Shell $Rows); $two.command = 999999; [void]$Rows.Add($two) }
Charged 'charge-pounce' $true $false 'the charge''s ability paid twice' { param($Rows) [void]$Rows.Add((Again (Shell $Rows))) }
Charged 'charge-low' $false $false 'a charge whose paid ability is another command' { param($Rows) (Shell $Rows).command = 999999 }
Charged 'charge-low' $false $false 'a charge without its paid ability' { param($Rows) $Rows.Remove((Shell $Rows)) }
Charged 'charge-pounce' $true $false 'a later swing of another command' { param($Rows) (Swing $Rows 2).order = 999999 }
Charged 'charge-pounce' $true $false 'a later swing that is no charge' { param($Rows) (Swing $Rows 1).charge = $false }
Charged 'charge-pounce' $true $false 'a later swing at somebody else' { param($Rows) (Swing $Rows 1).to = 't-other' }
Charged 'charge-pounce' $true $false 'an order that was interrupted and went on' { param($Rows, $Result) $two = Again @($Rows | Where-Object { $_.k -ceq 'command' -and $_.command -eq $Result.order -and $_.phase -ceq 'end' })[0]; $two.result = 'Interrupt'; $Rows.Insert($Rows.IndexOf((Swing $Rows 1)), $two) }
Charged 'charge-pounce' $true $false 'swings without one of their acts' { param($Rows, $Result) $Rows.Remove(@($Rows | Where-Object { $_.k -ceq 'command' -and $_.command -eq $Result.order -and $_.phase -ceq 'act' })[1]) }
Charged 'charge-low' $false $false 'an order that did not end in success' { param($Rows, $Result) @($Rows | Where-Object { $_.k -ceq 'command' -and $_.command -eq $Result.order -and $_.phase -ceq 'end' })[0].result = 'Interrupt' }
Charged 'charge-low' $false $false 'a charge without a strike' { param($Rows) $Rows.Remove((Swing $Rows 0)) }
$asks = [regex]::Matches([IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs')), 'PlanVerdict\(order != null && order\.IsActed && \(int\)result\["admissions"\] == 1 && PlanOneCharge\(planTrace\.Events\.Skip\(since\), PlanName\(actor\), PlanName\(target\), \(int\)result\["command"\], \(int\)result\["order"\],\s+actor\.Descriptor\.State\.Features\.Pounce\), refuse, result, "The mounted charge"\)')
Check ($asks.Count -eq 1) 'PlanCharge gives that method its own events, shell, order and the rider''s Pounce, beside one admission'
# The vocabulary of the generic reader they widened: several acts of one charge are its Pounce, never swings of two kinds.
Alter 'charge-tb' 'acted 3 times' 'a charge with an ordinary swing in it' { param($p) @($p.events | Where-Object { $_.step -ceq 'charge-pounce' -and $_.k -ceq 'attack' })[2].charge = $false }
