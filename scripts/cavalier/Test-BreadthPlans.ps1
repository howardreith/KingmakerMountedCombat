# Dot-sourced by Test-CavalierPlan.ps1: the offline runs of the Sprint 08 breadth plans, worlds with one deliberate defect each (CavalierBreadthWorld.cs) and
# records altered in one way, each refused for the named reason.
$breadth = [ordered]@{}; foreach ($name in 'marks-l12','charge-tb','orders-gendarme','flame-pair','lion-share','paw-reaction') { $breadth[$name] = New-KmcPlanSample $kmc "cav08-plan-$name-01"; Accept $breadth[$name] $name }
function Wide([string]$Plan, [string]$Fault, [string]$Why, [string]$Name) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav08-plan-$Plan-01" $Fault) $null) $Why "a world where $Name" }
# A defect that a wait of the plan itself meets: the engine's step never completes.
function Stops([string]$Plan, [string]$Fault, [string]$Step, [string]$Name) { Refused (Reason { New-KmcPlanSample $kmc "cav08-plan-$Plan-01" $Fault }) "Step $Step waited in vain" "a world where $Name" }
function Alter([string]$Plan, [string]$Why, [string]$Name, [scriptblock]$Edit) { Refuse $breadth[$Plan] $Why $Name $Edit }
function Seen($Plan, [string]$Step, [string]$Unit, [string]$When = 'after') { return @((Row $Plan $Step).$When | Where-Object { $_.unit -ceq $Unit })[0] }
Wide 'marks-l12' 'marks-double' 'armor class over the foe''s own' 'two casters near give the penalty twice'
Wide 'marks-l12' 'marks-far' 'main-fallen armor class over the foe''s own' 'a mark without a caster near still costs armor class'
Wide 'marks-l12' 'marks-pet' 'The damage of horse-second holds 12' 'the caster''s horse has his Challenge damage'
Wide 'marks-l12' 'marks-fall' 'main-fallen marks on t-foe' 'the mark goes with the fall of its caster'
Wide 'marks-l12' 'marks-stale' 'main-fresh armor class over the foe''s own' 'a penalty is left behind for the next fight'
Wide 'marks-l12' 'uses-kept' 'mark uses after' 'a Challenge costs no use'
Wide 'marks-l12' 'reduction-kept' 'rider-marked reduction' 'the marked undead keeps its reduction in turn-based combat'
Wide 'marks-l12' 'stand-unpaid' 'opportunities after it' 'the answer in the hostile''s turn costs no opportunity'
Alter 'marks-l12' 'standing casters who threaten' 'a penalty although nobody near is recorded' { param($p) (At $p 'main-away' 'attack').threats = @('main') }
Alter 'marks-l12' 'The two marks are one buff' 'one mark for both casters' { param($p) (At $p 'mark-second' 'buff+').instance = (At $p 'mark' 'buff+').instance }
Alter 'marks-l12' 'did not fall once, unconscious' 'a caster who died' { param($p) @($p.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq 'second' })[0].state = 'Dead' }
Wide 'charge-tb' 'pounce-all' 'bonus of swing 1' 'the later swings of a Pounce have the first one''s bonus'
Wide 'charge-tb' 'charge-short' 'the move action, charge-first after' 'a charge leaves the move action'
Wide 'charge-tb' 'guard-silent' 'The charge met 0 requests' 'nobody answers the pair that leaves its reach'
Wide 'charge-tb' 'guard-twice' 'The charge met 2 requests' 'one hostile answers twice'
Wide 'charge-tb' 'charge-lasts' 'the bonus without the charge''s own' 'the charge''s bonus lasts into the next turn'
Alter 'charge-tb' 'was not before' 'a mount that was not first' { param($p) @($p.events | Where-Object { $_.step -ceq 'spawn-last' -and $_.k -ceq 'init' -and $_.by -ceq 'riderMount' })[0].result = -90 }
Alter 'charge-tb' 'The mount moved' 'a charge in which the mount stood still' { param($p) (Seen $p 'charge-low' 'riderMount').at = (Seen $p 'charge-low' 'riderMount' 'before').at }
Alter 'charge-tb' 'ownership of swing 1' 'a second swing that owns the charge''s effects' { param($p) @($p.events | Where-Object { $_.step -ceq 'charge-pounce' -and $_.k -ceq 'attack' })[1].qualifies = $true }
Wide 'orders-gendarme' 'mastery-twice' 'charge-sword' 'the mount''s Strength counts twice'
Wide 'orders-gendarme' 'glory-self' 'holds not exactly one attack of second' 'his own critical hit gives him another attack'
Wide 'orders-gendarme' 'immune-ignored' 'his opportunity attacks and requests' 'he attacks a foe that was immune'
Wide 'orders-gendarme' 'outflank-too' 'his opportunity attacks' 'Outflank gives him a second attack for one critical hit'
Alter 'orders-gendarme' 'holds a feature of the base path' 'a Gendarme with Tactician' { param($p) $p.actors.second.sheet.features += 'CavalierTacticianFeature:x:1' }
Alter 'orders-gendarme' 'stunned, staggered or asked for a save' 'a stun of the Gendarme''s charge' { param($p) (Seen $p 'charge-sword' 't-sword').conditions = @('Stunned') }
Wide 'flame-pair' 'rush-twice' 'the speed of walk-three' 'the second turn has a Rush again'
Wide 'flame-pair' 'rush-stays' 'the speed after it' 'the Rush''s speed stays after the first move'
Wide 'flame-pair' 'uses-kept' 'did not end as declared' 'Blaze of Glory comes a second time'
Alter 'flame-pair' 'wall-blaze reason' 'a charge refused for another reason' { param($p) (Row $p 'wall-blaze').result.policy = 'Mounted Charge requires the rider''s standard action.' }
Alter 'flame-pair' 'wall-blaze measured' 'a mount slowed although Blaze of Glory burns' { param($p) (Row $p 'wall-blaze').result.range = 15.24 }
Alter 'flame-pair' 'wall-plain action 0 after' 'a refused charge that cost his action' { param($p) (Seen $p 'wall-plain' 'rider').actions[0] = 6 }
Stops 'lion-share' 'share-far' 'owner-late' 'the share reaches beyond 30 feet'
Alter 'lion-share' 'who was given the share of share' 'an ally in reach who was given nothing' { param($p) @((Row $p 'share').result.field | Where-Object { $_[0] -ceq 'owner' })[0][1] = 9.0 }
Wide 'lion-share' 'uses-kept' 'share uses after' 'a share costs no use'
Stops 'lion-share' 'share-drops-all' 'pet-keeps' 'the end of one share takes the feat of the other'
Stops 'lion-share' 'share-takes-own' 'main-keeps' 'the end of a share takes the trained ally''s own feat'
Alter 'lion-share' 'was not given for 30 s' 'a share of fewer rounds' { param($p) $e = @($p.events | Where-Object { $_.step -ceq 'share' -and $_.k -ceq 'buff+' })[0]; $e.seconds -= 6; $e.end -= 6 }
Alter 'lion-share' 'the share command' 'a Gendarme who can share' { param($p) (Row $p 'share-gendarme').result.held = $true }
Wide 'paw-reaction' 'guard-free' 'rolled 2 dice' 'the check of the dog''s defense costs nothing'
Wide 'paw-reaction' 'reaction-forgotten' 'hit-owed' 'the ward''s reroll leaves no debt'
Wide 'paw-reaction' 'debt-kept' 'was not paid at the start of his turn' 'the debt is never paid'
Alter 'paw-reaction' 'result is' 'a checked hit that stood' { param($p) (At $p 'hit-checked' 'roll').result = 'Hit' }
# The vocabulary of the generic reader they widened: several acts of one charge are its Pounce, never swings of two kinds.
Alter 'charge-tb' 'acted 3 times' 'a charge with an ordinary swing in it' { param($p) @($p.events | Where-Object { $_.step -ceq 'charge-pounce' -and $_.k -ceq 'attack' })[2].charge = $false }
