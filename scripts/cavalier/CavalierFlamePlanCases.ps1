# The Sprint 07 plans in the plan gate (dot-sourced by Test-CavalierPlan.ps1, with its Accept, Refused, Refuse and Check): each plan on a correct world
# and with dice nobody declared falling from three seeds, then one deliberate defect of the order in the world, or one consistent change of the
# record, for each refusal.
function Flame([string]$Plan, [string]$Fault, [string]$Why, [string]$Name) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav07-plan-$Plan-01" $Fault) $null) $Why "a world where $Name" }
$chain = New-KmcPlanSample $kmc 'cav07-plan-flame-l5-01'; $kills = New-KmcPlanSample $kmc 'cav07-plan-flame-kills-01'; $turns = New-KmcPlanSample $kmc 'cav07-plan-flame-turns-01'; $dash = New-KmcPlanSample $kmc 'cav07-plan-flame-l15-01'; $glory = New-KmcPlanSample $kmc 'cav07-plan-flame-blaze-01'
Accept $chain 'flame-l5'; Accept $kills 'flame-kills'; Accept $turns 'flame-turns'; Accept $dash 'flame-l15'; Accept $glory 'flame-blaze'
foreach ($plan in 'flame-l5','flame-kills','flame-turns','flame-l15','flame-blaze') { foreach ($seed in 1..3) { Accept (New-KmcPlanSample $kmc "cav07-plan-$plan-01" "seed-$seed") "$plan with the undeclared dice of seed $seed" } }

# The chain's numbers, each alone.
Flame 'flame-l5' 'opener-inert' 'The damage of kill-a over' 'the opener''s bonus is listed and adds less'
foreach ($n in 1..3) { Flame 'flame-l5' "count-$n" "The damage of $(@('kill-b','kill-c','strike-d')[$n - 1]) over" "the chain at count $n is listed and adds less" }
Flame 'flame-l5' 'chain-leaks' 'The damage of strike-e over' 'the chain adds to blows at every foe'
Flame 'flame-l5' 'chain-armor' 'the armor class lost in mark-strikes' 'the chain''s penalty is listed and costs less'
Flame 'flame-l5' 'pending-armor' 'the armor class lost in pending-strikes' 'a penalty stays while the next offer stands'
Flame 'flame-l5' 'pending-damage' 'The damage of the blow while the offer stands' 'a bonus stays while the next offer stands'
Flame 'flame-l5' 'restart-armor' 'the armor class lost in restart-strikes' 'a paid Challenge keeps the old penalty'
Flame 'flame-l5' 'chain-swift' 'glorious-b paid' 'a continuation costs no swift action'
Flame 'flame-l5' 'uses-kept' 'challenge-a daily uses' 'the opener costs no daily use'
Flame 'flame-l5' 'offer-kept' 'glorious-b offers left' 'a continuation leaves another offer'
Refuse $chain 'did not end the mark and give the offer itself' 'a blow that left his mark to somebody else' { param($p) @($p.events | Where-Object { $_.step -ceq 'kill-b' -and $_.k -ceq 'buff-' -and $_.unit -ceq 't-b' })[0].caster = 'second' }
Refuse $chain 'did not use the offer of kill-b' 'a continuation on another offer' { param($p) @($p.events | Where-Object { $_.step -ceq 'glorious-c' -and $_.k -ceq 'buff-' -and $_.buff -clike 'CavalierFlameOffer*' })[0].instance = 99999 }
Refuse $chain 'could not have been offered at kill-a' 'an offer with nobody within 15 feet' { param($p) (At $p 'kill-a' 'attack').standing.'t-b'[0] += 20 }
Refuse $chain 'kill-d did not bring down t-d' 'a foe that had no hit points left before his blow' { param($p) (At $p 'kill-d' 'deal').hp -= 10; foreach ($side in 'before','after') { @((Row $p 'kill-d').$side | Where-Object { $_.unit -ceq 't-d' })[0].hp -= 10 } }

# Whose kill it is, with a foe that could have been offered.
Flame 'flame-kills' 'offer-any' 'offers of ally-g' 'an ally''s kill gives him an offer'
Flame 'flame-kills' 'owners-all' 'The kill gave 2 offers' 'the kill gives every owner of the mark an offer'
Flame 'flame-kills' 'offer-lasts' 'The offer after the pause' 'an offer lasts twelve seconds'
Refuse $kills 'the pause let time pass' 'a pause in which the game went on' { param($p) (Row $p 'pause').result.paused[1] += 1 }
Refuse $kills 'the mark of second' 'a mark the other cavalier never made' { param($p) $f = @((Row $p 'kill-f').before | Where-Object { $_.unit -ceq 't-f' })[0]; $f.buffs = @($f.buffs | Where-Object { $_.caster -cne 'second' }) }
Refuse $kills 't-g within 15 feet of second' 'a second cavalier who had nobody to be offered' { param($p) (At $p 'kill-f' 'attack').standing.second[0] += 12 }
foreach ($row in @('ally-g','t-h'), @('mount-i','t-k'), @('kill-j','t-i')) { Refuse $kills "$($row[1]) within 15 feet of rider" "$($row[0]) with the other foe out of reach" { param($p) (At $p $row[0] 'attack').standing.($row[1])[0] += 12 } }
Refuse $kills 't-far was not fit' 'a far foe that was not even in the fight' { param($p) (At $p 'kill-k' 'attack').foes[0][2] = $false }

# Turns.
Flame 'flame-turns' 'chain-inert' 'over the same blow at a foe without a mark' 'the continuation is listed and adds less'
Flame 'flame-turns' 'daunting-free' 'the swift action after' 'Daunting Success costs no swift action'
Flame 'flame-turns' 'offer-lasts' 'The offer is not running out its own time' 'an offer lasts a round longer'
Flame 'flame-turns' 'offer-kept' 'new offers' 'the continuation leaves another offer'
Flame 'flame-turns' 'preference-ignored' 'the swift action after' 'Daunting Success ignores its preference'
Refuse $turns 'his turns from the kill to the continuation' 'a continuation one turn later' { param($p) $t = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 'main' -and $_.step -ceq 'turn-main' })[0]; $t.unit = 'rider'; $t.turn[1] = 'rider' }
function Expiry($Plan) { $o = @(@((Row $Plan 'seen-eight').result.units)[0].buffs | Where-Object { $_.buff -clike 'CavalierFlameOffer*' })[0]; return @($Plan.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $o.instance })[0] }
Refuse $turns 'not with the start of the turn of' 'an offer that went one turn late' { param($p) $e = Expiry $p; $e.turn[2] = [double]$e.turn[2] + 0.9; $e.turn[1] = 'ownerMount' }
Refuse $turns 'did not last to the end of his next turn' 'an offer that ended in his own next turn' { param($p) (Row $p 'end-eight').events = (Expiry $p).n }
Refuse $turns 'the swift action of his next turn' 'a borrowed action that was never paid' { param($p) @((Row $p 'seen-five').result.units | Where-Object { $_.unit -ceq 'rider' })[0].actions[2] = 0 }
Refuse $turns 'opportunities spent' 'a critical off his turn that cost no opportunity' { param($p) @((Row $p 'crit-ally').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[3] += 1 }
Refuse $turns 'demoralize checks' 'a check that was no demoralization' { param($p) (At $p 'crit-ally' 'skill').stat = 'SkillStealth' }
# The same end while his own turn is closing: stamped with that turn, and recorded before the next one starts.
$ending = Read-Sample $turns { param($p) $e = Expiry $p; $e.turn = @($e.turn[0], 'rider', ([double]$e.turn[2] - 0.5)); $own = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 'rider' -and $_.n -lt $e.n })[-1]
    $next = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.n -gt $own.n -and $_.unit -cne 'riderMount' })[0]; if ($next.n -gt $e.n) { throw 'the sample already ends it before the next turn' }
    $at = $next.n; $e.t = $next.t; foreach ($row in $p.events) { if ($row.n -ge $at -and $row.n -lt $e.n) { $row.n++ } }; $e.n = $at; $p.events = @($p.events | Sort-Object { [int]$_.n }) }
Check ($null -eq $ending) ('OFFLINE an offer that goes while his own turn is ending is accepted' + $(if ($ending) { ' -- ' + $ending.Substring(0, [Math]::Min(300, $ending.Length)) }))

# Foolhardy Rush and Daunting Success.
Flame 'flame-l15' 'rush-total' 'roll-ten Rush' 'the total of the initiative decides about the Rush'
Flame 'flame-l15' 'rush-caught' 'strike-flat flat-footed' 'the Rush leaves him flat-footed'
Flame 'flame-l15' 'rush-short' 'The speed changed on the way in walk-mounted' 'the Rush ends in the middle of the first move'
Flame 'flame-l15' 'walk-again' 'times as fast as the second' 'the second move is faster than its speed'
Flame 'flame-l15' 'daunting-free' 'crit-on left a swift action' 'Daunting Success costs no swift action'
Refuse $dash 'no single move' 'a first order that ended short' { param($p) (Row $p 'walk-foot').result.orders = 2 }
Refuse $dash 'the speed of the second move' 'a second move with the Rush''s speed' { param($p) (Row $p 'back-foot').result.walks[0][0][2] += 10 }
Refuse $dash 'he still waited at the blow' 'a blow after he could act' { param($p) (At $p 'strike-flat' 'attack').waiting = @() }
Refuse $dash 'before the offer ends' 'a swift action free before the offer ends' { param($p) @((Row $p 'seen-offer').result.units)[0].actions[2] = 2 }
Refuse $dash 't-two could not have been demoralized at crit-again' 'a second critical with the other foe gone' { param($p) (At $p 'crit-again' 'attack').foes[0][3] = $false }

# Blaze of Glory.
Flame 'flame-blaze' 'attack-common' 'the attack bonus of charge-slow over neutral-mounted' 'every charge has 2 more than its parts'
Flame 'flame-blaze' 'banner-lost' 'lacks 3 Morale of CavalierBannerEffectBuff' 'the Banner''s bonus is lost'
Flame 'flame-blaze' 'blaze-stacks' 'the attack bonus of charge-terrain over neutral-mounted' 'Blaze of Glory adds to Cavalier''s Charge'
Flame 'flame-blaze' 'blaze-inert' 'the attack bonus of charge-blazing over neutral-foot' 'Blaze of Glory is listed and adds nothing on foot'
Flame 'flame-blaze' 'pace-terrain' 'charge-terrain ran' 'the terrain slows the charge under Blaze of Glory though its range is whole'
Flame 'flame-blaze' 'pace-kept' 'times as fast as charge-plain' 'the slowness stays on normal ground'
Flame 'flame-blaze' 'uses-kept' 'blaze uses after' 'Blaze of Glory costs no use'
Flame 'flame-blaze' 'rounds-clipped' 'did not last its rounds' 'Blaze of Glory ends early'
Refuse $glory 'The range of charge-terrain' 'a charge whose range the terrain halved' { param($p) (Row $p 'charge-terrain').result.range = (Row $p 'charge-slow').result.range }
Refuse $glory 'qualifying strike' 'a charge on foot the product took for a mounted one' { param($p) (At $p 'charge-blazing' 'attack').qualifies = $true }
Refuse $glory 'paid another action too' 'a Blaze of Glory that also cost movement' { param($p) @($p.events | Where-Object { $_.step -ceq 'blaze' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0].paid[1] = 3 }
# The same fight opened with a natural 11: Foolhardy Rush is in the first charge's speed and range, which is why the plan declares a 10.
$rushed = ConvertFrom-Json -InputObject ([CavalierChassisProbe]::PlayOrderPlan($kmc, (Read-KmcPlanText (Join-Path $plans 'flame-blaze.json')).Replace('"roll": "initiative", "die": "1d20", "values": [10]', '"roll": "initiative", "die": "1d20", "values": [11]'), ''))
$slow = @($rushed.steps | Where-Object { $_.id -ceq 'charge-slow' })[0].result; $calm = (Row (ConvertFrom-Json -InputObject $glory).game.cavalierIsolatedCold.combatFixture.plan 'charge-slow').result
Check ([Math]::Abs($slow.range - 18.288) -lt 0.01 -and [Math]::Abs($calm.range - 15.24) -lt 0.01 -and $slow.run[0][2] -eq 60 -and $calm.run[0][2] -eq 50) "OFFLINE a natural 11 would give the first charge Foolhardy Rush's speed: $($slow.range) m instead of $($calm.range) m"
