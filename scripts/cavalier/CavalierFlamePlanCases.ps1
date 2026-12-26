# The Sprint 07 plans in the plan gate (dot-sourced by Test-CavalierPlan.ps1, with its Accept, Refused, Refuse and Check): each plan on a correct world
# and with dice nobody declared falling from three seeds, then one deliberate defect of the order in the world, or one consistent change of the
# record, for each refusal.
function Flame([string]$Plan, [string]$Fault, [string]$Why, [string]$Name) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav07-plan-$Plan-01" $Fault) $null) $Why "a world where $Name" }
$chain = New-KmcPlanSample $kmc 'cav07-plan-flame-l5-01'; $kills = New-KmcPlanSample $kmc 'cav07-plan-flame-kills-01'; $turns = New-KmcPlanSample $kmc 'cav07-plan-flame-turns-01'; $dash = New-KmcPlanSample $kmc 'cav07-plan-flame-l15-01'; $glory = New-KmcPlanSample $kmc 'cav07-plan-flame-blaze-01'
Accept $chain 'flame-l5'; Accept $kills 'flame-kills'; Accept $turns 'flame-turns'; Accept $dash 'flame-l15'; Accept $glory 'flame-blaze'
foreach ($plan in 'flame-l5','flame-kills','flame-turns','flame-l15','flame-blaze') { foreach ($seed in 1..3) { Accept (New-KmcPlanSample $kmc "cav07-plan-$plan-01" "seed-$seed") "$plan with the undeclared dice of seed $seed" } }

# Daunting Success in the correct runs: beside each Shaken he gives, the game's own marker of the condition stands, given by the foe itself.
foreach ($run in @($turns,'flame-turns',3), @($dash,'flame-l15',3)) {
    $given = @((ConvertFrom-Json -InputObject $run[0]).game.cavalierIsolatedCold.combatFixture.plan.events | Where-Object { $_.k -ceq 'buff+' -and [string]$_.buff -cmatch '^Shaken' }); $marks = @($given | Where-Object { [string]$_.buff -clike 'ShakenSystemCondition:*' -and $_.caster -ceq $_.unit })
    Check ($marks.Count -eq $run[2] -and $given.Count -eq 2 * $run[2]) "OFFLINE $($run[1]) is read with the game's own marker beside each of $($run[2]) demoralizations"
}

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
Refuse $chain 'kill-d did not bring down t-d' 'a foe that had no hit points left before his blow' { param($p) @($p.events | Where-Object { $_.step -ceq 'kill-d' -and $_.k -ceq 'deal' -and $_.to -ceq 't-d' })[0].hp -= 10; foreach ($side in 'before','after') { @((Row $p 'kill-d').$side | Where-Object { $_.unit -ceq 't-d' })[0].hp -= 10 } }

# Whose kill it is, with a foe that could have been offered.
Flame 'flame-kills' 'offer-any' 'offers of ally-g' 'an ally''s kill gives him an offer'
Flame 'flame-kills' 'owners-all' 'The kill gave 2 offers' 'the kill gives every owner of the mark an offer'
Flame 'flame-kills' 'offer-lasts' 'The offer after the pause' 'an offer lasts twelve seconds'
Flame 'flame-kills' 'offer-nobody' 'whom he could take after the kill' 'the offer names nobody'
Flame 'flame-kills' 'offer-fallen' 'whom he could take after the kill' 'the offer names the foe who fell'
Flame 'flame-kills' 'offer-forgets' 'whom he could take after the pause' 'the offer loses its foe in the pause'
Refuse $kills 'whom he could take after the kill' 'an offer of a foe who could not be its target' { param($p) @((Row $p 'seen-offer').result.targets | Where-Object { $_[0] -ceq 't-g' })[0][2] = $false }
Broken { param($p) $p.steps += [pscustomobject]@{ id = 'ask-nobody'; do = 'observe'; units = @('rider'); ability = 'Order.Flame.ContinueAbility' } } 'an observed ability without its actor'
Refuse $kills 'the pause let time pass' 'a pause in which the game went on' { param($p) (Row $p 'pause').result.paused[1] += 1 }
Refuse $kills 'the mark of second' 'a mark the other cavalier never made' { param($p) $f = @((Row $p 'kill-f').before | Where-Object { $_.unit -ceq 't-f' })[0]; $f.buffs = @($f.buffs | Where-Object { $_.caster -cne 'second' }) }
Refuse $kills 't-g within 15 feet of second' 'a second cavalier who had nobody to be offered' { param($p) (At $p 'kill-f' 'attack').standing.second[0] += 12 }
foreach ($row in @('ally-g','t-h'), @('mount-i','t-k'), @('kill-j','t-i')) { Refuse $kills "$($row[1]) within 15 feet of rider" "$($row[0]) with the other foe out of reach" { param($p) (At $p $row[0] 'attack').standing.($row[1])[0] += 12 } }
Refuse $kills 't-far was not fit' 'a far foe that was not even in the fight' { param($p) (At $p 'kill-k' 'attack').foes[0][2] = $false }

# Turns.
Flame 'flame-turns' 'mount-twice' 'Extra or independent mount activation' 'the continuation prepares the mounted partner twice'
foreach ($field in 'unit','phase','owner') {
    Refuse $turns 'Invalid native turn' "a boolean as the mount start's $field" {
        param($p)
        $e = @($p.events | Where-Object { $_.step -ceq 'turn-three' -and $_.k -ceq 'turn' -and $_.unit -ceq 'riderMount' })[0]
        if ($field -ceq 'owner') { $e.turn[1] = $true } else { $e.$field = $true }
    }
}
foreach ($slot in 0,1,2) {
    Refuse $turns 'Inconsistent action stamp' "a continuation event with a different turn field $slot" {
        param($p)
        $mark = @($p.events | Where-Object { $_.step -ceq 'glorious-three' -and $_.k -ceq 'buff+' -and $_.buff -clike 'CavalierChallengeBuff:*' })[0]
        $mark.turn[$slot] = @(2,'main',-1)[$slot]
    }
}
Refuse $turns 'Extra or independent mount activation' 'an independent mount start on the continuation' {
    param($p)
    $e = @($p.events | Where-Object { $_.step -ceq 'turn-three' -and $_.k -ceq 'turn' -and $_.unit -ceq 'riderMount' })[0]
    $e.turn[1] = 'riderMount'
}
Refuse $turns 'Overlapping, repeated or out-of-order starts' 'the rider comes up again in the continuation round' {
    param($p)
    $e = @($p.events | Where-Object { $_.step -ceq 'turn-after-chain' -and $_.k -ceq 'turn' -and $_.unit -ceq 'rider' -and $_.phase -ceq 'start' })[0]
    $e.turn[0] = 3
}
Refuse $turns 'No unique mounted turn' 'the continuation starts early on a new round number' {
    param($p)
    foreach ($e in $p.events | Where-Object { $_.step -ceq 'turn-three' -and $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -cin 'rider','riderMount' }) {
        $e.turn[2] -= 1
    }
}
Flame 'flame-turns' 'chain-inert' 'over the same blow at a foe without a mark' 'the continuation is listed and adds less'
Flame 'flame-turns' 'daunting-free' 'the swift action after' 'Daunting Success costs no swift action'
Flame 'flame-turns' 'offer-lasts' 'The offer is not running out its own time' 'an offer lasts a round longer'
Flame 'flame-turns' 'offer-kept' 'new offers' 'the continuation leaves another offer'
Flame 'flame-turns' 'preference-ignored' 'the swift action after' 'Daunting Success ignores its preference'
Flame 'flame-turns' 'offer-late' 'not with the start of the turn of' 'the unused offer ends only with the end of the turn after his'
Flame 'flame-turns' 'offer-early' 'The offer went in the turn of rider' 'the unused offer ends before he has ended his next turn'
Flame 'flame-turns' '@crit-seven' 't-stand did not see rider' 'the other foe does not see him at the critical without the preference'
Flame 'flame-turns' 'preference-ignored@crit-seven' 't-stand did not see rider' 'Daunting Success ignores its preference and finds nobody who sees him'
foreach ($row in @(1,'blind'), @(2,'without the sight of somebody hidden')) { Refuse $turns 't-stand did not see rider' "a standing foe who is $($row[1])" { param($p) @((At $p 'crit-seven' 'attack').sight | Where-Object { $_[0] -ceq 't-stand' })[0][$row[0]] = $true } }
Refuse $turns 'whom he could take after the kill' 'an unused offer that names nobody' { param($p) (Row $p 'seen-seven').result.targets[1][2] = $false }
Refuse $turns 'his turns from the kill to the continuation' 'a continuation one turn later' { param($p) $t = @($p.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -ceq 'main' -and $_.step -ceq 'turn-main' })[0]; $t.unit = 'rider'; $t.turn[1] = 'rider' }
function Expiry($Plan) { $o = @(@((Row $Plan 'seen-eight').result.units)[0].buffs | Where-Object { $_.buff -clike 'CavalierFlameOffer*' })[0]; return @($Plan.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $o.instance })[0] }
Refuse $turns 'not with the start of the turn of' 'an offer that went one turn late' { param($p) $e = Expiry $p; $e.turn[2] = [double]$e.turn[2] + 0.9; $e.turn[1] = 'ownerMount' }
Refuse $turns 'did not last to the end of his next turn' 'an offer that ended in his own next turn' { param($p) (Row $p 'end-eight').events = (Expiry $p).n }
Refuse $turns 'the swift action of his next turn' 'a borrowed action that was never paid' { param($p) @((Row $p 'seen-five').result.units | Where-Object { $_.unit -ceq 'rider' })[0].actions[2] = 0 }
Refuse $turns 'opportunities spent' 'a critical off his turn that cost no opportunity' { param($p) @((Row $p 'crit-ally').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[3] += 1 }
Refuse $turns 'demoralize checks' 'a check that was no demoralization' { param($p) (At $p 'crit-ally' 'skill').stat = 'SkillStealth' }
# The legal ways to end it beside the world's own: before the trace hears of the turn's start in that same frame, and between two turns. Then the same
# places with his own turn still running, and a later frame of the right turn, whose game time and stamp are those of its start.
function Expire($Plan, $Unit, [int]$Frames, [bool]$Before) {
    $e = Expiry $Plan; $starts = @($Plan.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and $_.unit -cne 'riderMount' }); $own = @($starts | Where-Object { $_.unit -ceq 'rider' -and $_.n -lt $e.n })[-1]; $next = @($starts | Where-Object { $_.n -gt $own.n })[0]
    if ($next.n -gt $e.n -or $next.f -ne $e.f) { throw 'the sample does not end it with the next start' }
    $e.f = $next.f + $Frames; $e.turn = @($e.turn[0], $Unit, $e.turn[2]); if (-not $Before) { return }
    $at = $next.n; foreach ($row in $Plan.events) { if ($row.n -ge $at -and $row.n -lt $e.n) { $row.n++ } }; $e.n = $at; $Plan.events = @($Plan.events | Sort-Object { [int]$_.n })
}
function Follower($Plan) { return [string](Expiry $Plan).turn[1] }
foreach ($row in @('in the frame of the start, before the trace hears of it', 0, $true), @('between two turns', -3, $false)) {
    $why = Read-Sample $turns { param($p) $unit = if ($row[2]) { Follower $p } else { $null }; Expire $p $unit $row[1] $true }; Check ($null -eq $why) ("OFFLINE an unused offer that ends $($row[0]) is accepted" + $(if ($why) { ' -- ' + $why.Substring(0, [Math]::Min(300, $why.Length)) }))
}
Refuse $turns 'not with the start of the turn of' 'an offer that went while he was still acting' { param($p) Expire $p 'rider' -3 $true }
Refuse $turns 'not with the start of the turn of' 'an offer that went some frames into the right turn' { param($p) Expire $p (Follower $p) 9 $false }
$followers = @(@('') + @(1..3 | ForEach-Object { "seed-$_" }) | ForEach-Object { Follower (ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc 'cav07-plan-flame-turns-01' $_)).game.cavalierIsolatedCold.combatFixture.plan } | Select-Object -Unique)
Check ($followers.Count -gt 1) "OFFLINE the accepted samples let different units follow him: $($followers -join ', ')"

# Foolhardy Rush and Daunting Success.
Flame 'flame-l15' 'rush-total' 'roll-ten Rush' 'the total of the initiative decides about the Rush'
Flame 'flame-l15' 'rush-caught' 'strike-flat flat-footed' 'the Rush leaves him flat-footed'
Flame 'flame-l15' 'rush-short' 'The speed changed on the way in walk-mounted' 'the Rush ends in the middle of the first move'
Flame 'flame-l15' 'walk-again' 'times as fast as the second' 'the second move is faster than its speed'
Flame 'flame-l15' 'daunting-free' 'crit-on left a swift action' 'Daunting Success costs no swift action'
Flame 'flame-l15' 'rush-brakes' 'The speed changed on the way in walk-mounted' 'the Rush ends while the mover brakes, less than half a metre before the end'
Flame 'flame-l15' 'rush-kept' 'the speed of the second move' 'the Rush stays when the first move is over'
Flame 'flame-l15' 'stops-short' 'walk-mounted took 2 orders' 'the first order stops half way and the engine gives it again'
# The engine's own walk step in the host's update: the game moves, the engine goes on, then the product looks who walks. The other order of the last two
# puts the last step of a first move into a part of its own; a push after the walk is no part of it. All three are correct runs.
$ahead = New-KmcPlanSample $kmc 'cav07-plan-flame-l15-01' 'product-first'; $pushed = New-KmcPlanSample $kmc 'cav07-plan-flame-l15-01' 'shifts-after'
Accept $ahead 'flame-l15 with the product ending the Rush before the last step is measured'; Accept $pushed 'flame-l15 with the mover pushed aside after its walk'
$last = New-KmcPlanSample $kmc 'cav07-plan-flame-l15-01' 'shifts-late'; Accept $last 'flame-l15 with the mover pushed in the update after its walk'
# On rising ground an order to a point with the height of the lane's start ends where the surface is nearest to it in space, up to metres short of the
# point: the engine asks for the point on the walking surface.
$uphill = New-KmcPlanSample $kmc 'cav07-plan-flame-l15-01' 'slope'; Accept $uphill 'flame-l15 on a lane that rises by half a metre for each'
foreach ($id in 'walk-mounted','walk-foot') { $walk = (Row (ConvertFrom-Json -InputObject $uphill).game.cavalierIsolatedCold.combatFixture.plan $id).result; Check ([double]$walk.goal[1] -eq 3.5 -and [double]$walk.gap -lt 0.1 -and $walk.orders -eq 1) "OFFLINE $id asks for its point on the rising ground and reaches it with one order" }
function Walked([string]$Json) { return (Row (ConvertFrom-Json -InputObject $Json).game.cavalierIsolatedCold.combatFixture.plan 'walk-foot').result }
Check (@((Walked $dash).walks[0]).Count -eq 1 -and @((Walked $ahead).walks[0]).Count -eq 2) 'OFFLINE the two orders of an update give one part and two'
Check ([Math]::Abs((Walked $pushed).shifts[0] - 0.2) -lt 0.001 -and (Walked $dash).shifts[0] -eq 0 -and @((Walked $pushed).walks[0]).Count -eq 1) 'OFFLINE a push after the walk is recorded apart from it'
$late = Walked $last; $plain = Walked $dash
Check ([Math]::Abs($late.shifts[0] - 0.2) -lt 0.001 -and [Math]::Abs($late.gap - 0.2) -lt 0.001 -and ((@($late.walks[0]) | ForEach-Object { @($_) -join '/' }) -join ' ') -ceq ((@($plain.walks[0]) | ForEach-Object { @($_) -join '/' }) -join ' ')) "OFFLINE a push in the last update of a move is recorded too, and the walk stays as measured: $($late.shifts[0]) m"
Refuse $dash 'The speed changed on the way in walk-mounted' 'a first move whose third part has yet another speed' { param($p) (Row $p 'walk-mounted').result.walks[0] = @(@(4.95, 0.825, 60, 33, 33), @(0.05, 0.01, 50, 1, 0), @(2.0, 0.5, 40, 20, 19)) }
Refuse $dash 'walk-mounted walked' 'a first move that is too short, with a permitted last step' { param($p) (Row $p 'walk-mounted').result.walks[0] = @(@(3.0, 0.5, 60, 20, 20), @(0.05, 0.01, 50, 1, 0)) }
Refuse $ahead 'The speed changed on the way in walk-foot' 'a last step at a speed that is not the settled one' { param($p) (Row $p 'walk-foot').result.walks[0][1][2] = 20 }
Refuse $ahead 'The speed changed on the way in walk-foot' 'a last step without the Rush while the path went on' { param($p) (Row $p 'walk-foot').result.walks[0][1][4] = 1 }
Refuse $ahead 'The speed changed on the way in walk-foot' 'two last frames without the Rush' { param($p) (Row $p 'walk-foot').result.walks[0][1][3] = 2 }
Refuse $dash 'The speed changed on the way in back-foot' 'a second move whose last step had another speed' { param($p) $w = (Row $p 'back-foot').result.walks; $w[0] = @($w[0][0], @(0.1, 0.05, 50, 1, 0)) }
Flame 'flame-l15' '@crit-off' 't-two did not see rider at crit-off' 'the other foe does not see him at the critical without the preference'
Flame 'flame-l15' '@crit-again' 't-two did not see rider at crit-again' 'the other foe does not see him at the second critical'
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
Flame 'flame-blaze' 'pace-kept' 'charge-clear ran' 'the slowness stays on normal ground'
# The saddle is 0.47 m ahead of the horse's center. Walking home reverses the offset relative to the target.
function GroundDistance($From, $To) {
    $dx = $From[0] - $To[0]
    $dz = $From[2] - $To[2]
    return [Math]::Sqrt($dx * $dx + $dz * $dz)
}
$riding = (ConvertFrom-Json -InputObject $glory).game.cavalierIsolatedCold.combatFixture.plan
foreach ($id in 'charge-slow','charge-plain') {
    $step = Row $riding $id
    $positions = @{}
    foreach ($unit in $step.before) { $positions[$unit.unit] = $unit.at }
    $target = $positions[(At $riding $id 'attack').to]
    $horseDistance = GroundDistance $positions.riderMount $target
    $riderDistance = GroundDistance $positions.rider $target
    Check ([Math]::Abs([Math]::Abs($horseDistance - $riderDistance) - 0.47) -lt 0.002) "OFFLINE $id has a distinct saddle offset"
    Check ([Math]::Abs($step.result.distance - $horseDistance) -lt 0.002) "OFFLINE $id measures from the mount at the order"
}
# The engine's observer on a native movement agent: a frame without a set speed, and a charge that is lost while the mount runs on at the same pace.
Flame 'flame-blaze' 'speed-dropped' '1 frames of charge-slow had no speed set' 'the speed set on the mount is missing in one frame of each charge'
Flame 'flame-blaze' 'charge-lost' 'frames of charge-slow without its charge' 'the mount loses its charge on the way and runs on'
# The four charges as the game ran them in cav07-plan-flame-blaze-01, by the older engine: seconds, metres and frames, and how far the mount was from where
# its track meets the line of the target. The frames are laid out by native's rule and scaled to the metres measured.
$ran = @{ 'charge-slow' = @(1.346, 6.8261, 41, 9.311, 5.08, 50); 'charge-terrain' = @(0.736, 6.8388, 22, 9.212, 12.192, 60); 'charge-clear' = @(0.734, 6.8115, 22, 9.189, 12.192, 60); 'charge-plain' = @(0.763, 6.8246, 23, 9.211, 10.16, 50) }
function Ride($Plan) {
    foreach ($id in $ran.Keys) {
        $v = $ran[$id]; $each = $v[0] / $v[2]; $left = $v[3]; $steps = @(foreach ($i in 1..$v[2]) { $step = [Math]::Min($v[4], [Math]::Sqrt(16 * $left)) * $each; $left -= $step; $step }); $scale = $v[1] / ($steps | Measure-Object -Sum).Sum
        $left = $v[3]; $r = (Row $Plan $id).result; $r.run = @(,@($v[1], $v[0], $v[5], $v[2], ($v[2] - 1))); $r.charging.held = $v[2] + 20; $r.frames = @(foreach ($step in $steps) { ,@($each, ($step * $scale), $left, $true, $v[4]); $left -= $step * $scale })
    }
}
$why = Read-Sample $glory { param($p) Ride $p }; Check ($null -eq $why) "OFFLINE the ways of the four native charges of flame-blaze-01 are what their speeds give$(if ($why) { ' -- ' + $why })"
Refuse $glory 'charge-terrain ran' 'the native charge in difficult terrain at half the speed that was set' { param($p) Ride $p; $r = (Row $p 'charge-terrain').result; foreach ($frame in $r.frames) { $frame[0] *= 2 }; $r.run[0][1] *= 2 }
Refuse $glory 'charge-plain ran' 'a native run that took a tenth more time' { param($p) Ride $p; $r = (Row $p 'charge-plain').result; foreach ($frame in $r.frames) { $frame[0] *= 1.1 }; $r.run[0][1] *= 1.1 }
Refuse $glory 'The speed set for charge-terrain' 'a charge under Blaze of Glory without the 10 feet in its speed' { param($p) foreach ($frame in (Row $p 'charge-terrain').result.frames) { $frame[4] = 10.16 } }
Refuse $glory 'The speed set for charge-clear' 'a charge whose speed fell in one frame' { param($p) (Row $p 'charge-clear').result.frames[5][4] = 5.08 }
Refuse $glory 'charges begun' 'a charge that was lost and begun again' { param($p) (Row $p 'charge-clear').result.charging.begun = 2 }
Refuse $glory 'over before its strike' 'a charge that ended while the mount stood and before the strike' { param($p) $c = (Row $p 'charge-clear').result.charging; $c.ended = (At $p 'charge-clear' 'attack').f - 1 }
Refuse $glory 'recorded by an older engine' 'a record without the frames of its charges' { param($p) foreach ($id in $ran.Keys) { $r = (Row $p $id).result; foreach ($name in 'frames','ways','charging') { $r.PSObject.Properties.Remove($name) } } }
Flame 'flame-blaze' 'uses-kept' 'blaze uses after' 'Blaze of Glory costs no use'
Flame 'flame-blaze' 'rounds-clipped' 'did not last its rounds' 'Blaze of Glory ends early'
Refuse $glory 'The range of charge-terrain' 'a charge whose range the terrain halved' { param($p) (Row $p 'charge-terrain').result.range = (Row $p 'charge-slow').result.range }
Refuse $glory 'qualifying strike' 'a charge on foot the product took for a mounted one' { param($p) (At $p 'charge-blazing' 'attack').qualifies = $true }
Refuse $glory 'Step charge-foot mounted charge' 'a mounted charge where the plan has him on foot, in every count' { param($p, $f, $o) Unseat $p $o 'charge-foot' $true }
Refuse $glory 'paid another action too' 'a Blaze of Glory that also cost movement' { param($p) @($p.events | Where-Object { $_.step -ceq 'blaze' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0].paid[1] = 3 }
# The same fight opened with a natural 11: Foolhardy Rush is in the first charge's speed and range, which is why the plan declares a 10.
$rushed = ConvertFrom-Json -InputObject ([CavalierChassisProbe]::PlayOrderPlan($kmc, (Read-KmcPlanText (Join-Path $plans 'flame-blaze.json')).Replace('"roll": "initiative", "die": "1d20", "values": [10]', '"roll": "initiative", "die": "1d20", "values": [11]'), ''))
$slow = @($rushed.steps | Where-Object { $_.id -ceq 'charge-slow' })[0].result; $calm = (Row (ConvertFrom-Json -InputObject $glory).game.cavalierIsolatedCold.combatFixture.plan 'charge-slow').result
Check ([Math]::Abs($slow.range - 18.288) -lt 0.01 -and [Math]::Abs($calm.range - 15.24) -lt 0.01 -and $slow.run[0][2] -eq 60 -and $calm.run[0][2] -eq 50) "OFFLINE a natural 11 would give the first charge Foolhardy Rush's speed: $($slow.range) m instead of $($calm.range) m"
