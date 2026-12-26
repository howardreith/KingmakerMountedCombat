# Dot-sourced by Test-CavalierPlan.ps1: the offline runs of the Sprint 06 plans, worlds with one deliberate defect each
# (CavalierOrderWorldSix.cs) and records altered in one way, each refused for the named reason.
$shroud = New-KmcPlanSample $kmc 'cav06-plan-shroud-l15-01'; $pawDay = New-KmcPlanSample $kmc 'cav06-plan-paw-l15-01'; $pawTurns = New-KmcPlanSample $kmc 'cav06-plan-paw-turns-01'; $pawBase = New-KmcPlanSample $kmc 'cav06-plan-paw-base-01'
Accept $shroud 'shroud-l15'; Accept $pawDay 'paw-l15'; Accept $pawTurns 'paw-turns'; Accept $pawBase 'paw-base'
function Six([string]$Plan, [string]$Fault, [string]$Why, [string]$Name) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav06-plan-$Plan-01" $Fault) $null) $Why "a world where $Name" }
Six 'shroud-l15' 'wrath-forever' 'the attack bonus after the minute' 'the attack bonus does not end with the minute'
Six 'shroud-l15' 'wrath-all' 'the attack bonus against t-other' 'the attack bonus counts against every undead while one is marked'
Six 'shroud-l15' 'shield-all' 'strike-other armor class over his own' 'Spiritual Shield counts against everybody'
Six 'shroud-l15' 'shield-minute' 'strike-late armor class over his own' 'Spiritual Shield ends with the minute'
Six 'shroud-l15' 'reduction-others' 'attack-other ignores reduction' 'he ignores the reduction of every undead'
Six 'shroud-l15' 'reduction-living' 'attack-living ignores reduction' 'he ignores the reduction of a marked living foe'
Six 'shroud-l15' 'reduction-ally' 'The other fighter''s hit ignores reduction' 'an ally ignores the reduction too'
Six 'shroud-l15' 'reduction-kept' 'attack-marked ignores reduction' 'the marked undead keeps its reduction'
Six 'shroud-l15' 'stand-unpaid' 'opportunities after the answer' 'the answer costs no opportunity'
Six 'shroud-l15' 'stand-far' 'opportunities at the hit on the distant ally' 'a hit on a distant ally gives an attack'
Six 'shroud-l15' 'stand-plain' 'the attack bonus of the answer' 'the answer lists its bonus without effect'
Six 'shroud-l15' 'confirm-double' 'hit-rider confirmation armor class' 'the deflection counts twice on a confirmation'
Six 'shroud-l15' 'confirm-ally' 'hit-near confirmation armor class' 'an ally has it on a confirmation too'
Refuse $shroud 'is not the one answer of' 'an opportunity attack that another rule gave' { param($p) @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' -and $_.unit -ceq 'rider' })[0].source = $null }
Refuse $shroud 'did not lie on either side of the minute' 'a late attack inside the minute' { param($p) @($p.events | Where-Object { $_.step -ceq 'challenge' -and $_.k -ceq 'buff+' })[0].t += 40 }
Refuse $shroud 'lacks the reduction' 'a hostile without its declared reduction' { param($p) (Row $p 'spawn-marked').result.target.features = @() }
Six 'paw-l15' 'dodge-always' 'dog-far armor class over the dog''s own' 'the dog has its dodge bonus without threatening the mark'
Six 'paw-l15' 'dodge-mark-only' 'dog-near armor class over the dog''s own' 'the dodge bonus counts against the mark alone'
Six 'paw-l15' 'slayer-any' 'slay-other weapon damage over his Strength' 'Giant Slayer counts against every large foe'
Six 'paw-l15' 'slayer-medium' 'bite weapon damage over his Strength' 'Giant Slayer counts against a Medium mark'
Six 'paw-l15' 'ferocity-rider' 'has a bonus without a source' 'the rider''s own trip has a bonus as well'
foreach ($by in 'main','riderMount') { Refuse $pawDay 'Another maneuver was made in the charge' "the trip of the charge made by $by" { param($p) (At $p 'charge' 'maneuver').by = $by } }
Six 'paw-l15' 'reaction-free' 'flare-main left a swift action of' 'the reroll costs no action'
Six 'paw-l15' 'reaction-forgotten' 'flare-main left a swift action of' 'the reroll leaves no six seconds behind'
Six 'paw-l15' 'uses-kept' 'uses after' 'a ward costs no use'
Six 'paw-l15' 'rounds-doubled' 'is not running out its own time' 'a ward lasts longer than it was given for'
Refuse $pawDay 'flare-rider effects of the spell' 'a spell that takes effect twice' { param($p) $e = @($p.events | Where-Object { $_.step -ceq 'flare-rider' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0]; $d = @($p.events | Where-Object { $_.step -ceq 'flare-rider' -and $_.k -ceq 'buff+' -and [string]$_.buff -clike 'DazzledBuff:*' })[0]; $e.k = 'buff+'; $e.unit = 'rider'; Put $e 'buff' $d.buff; Put $e 'caster' 't-two'; Put $e 'instance' 999999 }
Refuse $pawDay 'flare-rider dice' 'the better of the two dice kept' { param($p) (At $p 'flare-rider' 'save').d20 = @(5, 5, 2) }
Refuse $pawDay 'flare-main reroll' 'a reroll of something else' { param($p) (At $p 'flare-main' 'save').reroll = 'Another rule' }
Refuse $pawDay 'flare-main saving throw bonus' 'a reroll without its 4' { param($p) (At $p 'flare-main' 'save').stat -= 4 }
Refuse $pawDay 'did not fail against the difficulty class' 'a first die that had not failed' { param($p) (At $p 'litany-spent' 'save').dc = 5 }
Refuse $pawDay 'his reaction' 'a second failed save with the reaction turned off' { param($p) $s = @((Row $p 'litany-spent').before | Where-Object { $_.unit -ceq 'main' })[0]; $s.toggles = @() }
Refuse $pawDay 'agree-main before' 'a reaction that was on from the start' { param($p) (Row $p 'agree-main').result.was = $true }
Refuse $pawDay 'has not 4 of Canine Ferocity' 'a trip without Canine Ferocity' { param($p) (At $p 'trip' 'cmb').sources = @() }
Refuse $pawDay 'has not 0 of Canine Ferocity' 'the dog''s bonus on the rider''s trip' { param($p) (At $p 'charge' 'cmb').sources = @([pscustomobject]@{ v = 4; s = 'CavalierPawFerocityFeature:x' }) }
Refuse $pawDay 'the choice of level 8' 'another choice at level 8' { param($p) @($p.actors.rider.levels | Where-Object { $_.nextLevel -eq 8 })[0].choices = @('CavalierBonusMountedFeatSelection=WeaponFocus') }
Six 'paw-turns' 'debt-kept' 'was not paid at the start of its turn' 'the debt is never paid'
Six 'paw-turns' 'debt-twice' 'main-three swift action' 'the debt is paid twice'
Six 'paw-turns' 'reaction-forgotten' 'flare-owed rolled 2 dice' 'nothing is owed for a reroll'
Refuse $pawTurns 'the turn of the save' 'a save in the recipient''s own turn' { param($p) (At $p 'litany-main' 'save').turn[1] = 'main' }
Refuse $pawTurns 'main-six swift action' 'a swift action spent without a debt' { param($p) @((Row $p 'main-six').after | Where-Object { $_.unit -ceq 'main' })[0].actions[2] = 6 }
Six 'paw-base' 'grant-kept' 'The save of flare-old rolled 2 dice' 'the old grant survives the retraining'
Six 'paw-base' 'slayer-medium' 'bite weapon damage over his Strength' 'Giant Slayer counts against a Medium mark'
Refuse $pawBase 'archetypes afterwards' 'a retrained rider who is still a Gendarme' { param($p) (Row $p 'retrain').result.sheet.archetypes = @('CavalierGendarmeArchetype:x') }
Refuse $pawBase 'is not another one' 'the same dog after the retraining' { param($p) $r = (Row $p 'retrain').result; $r.mount[0] = $r.mount[1] }
Refuse $pawBase 'before he agreed again' 'a consent that outlived its grant' { param($p) (Row $p 'agree-new').result.was = $true }
# Review r01: each counterexample it names.
function Same([string]$Plan, [string]$Change, [string]$Name) { Accept (New-KmcPlanSample $kmc "cav06-plan-$Plan-01" $Change) "$Plan $Name" }
foreach ($plan in 'paw-l15','paw-base') { Same $plan 'main-late' 'with the ally''s initiative long after the hostile''s' }
# The order of the two is what the case is about: without the plan's wait for him the hostile casts while the ally still waits, and the old ward's
# silence would prove nothing.
$early = New-KmcPlanSample $kmc 'cav06-plan-paw-base-01' 'main-unwaited'; $unwaited = (ConvertFrom-Json -InputObject $early).game.cavalierIsolatedCold.combatFixture.plan; $late = (ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc 'cav06-plan-paw-base-01' 'main-late')).game.cavalierIsolatedCold.combatFixture.plan
$hostile = @($unwaited.events | Where-Object { $_.step -ceq 'flare-old' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.unit -ceq 't-caster' }); $asked = @((Row $late 'main-ready').before | Where-Object { $_.unit -ceq 'main' })[0]; $then = @((Row $late 'main-ready').after | Where-Object { $_.unit -ceq 'main' })[0]
Check ($hostile.Count -eq 1 -and $hostile[0].result -ceq 'Success' -and (At $unwaited 'flare-old' 'save').able[0] -eq $false -and $asked.waits -eq $true -and $then.waits -eq $false) 'OFFLINE in that order the hostile is ready while the ally still waits, and the plan''s wait for him lasts until he is ready'
Refused (Read-Sample $early $null) 'could not react at the save of flare-old' 'that fight without the wait for the ally'
Same 'shroud-l15' 'ally-weak' 'with an ally whose hit any reduction swallows'
Refuse $pawBase 'could not react at the save of flare-old' 'an old ward silent because its recipient still waited for his initiative' { param($p) (At $p 'flare-old' 'save').able[0] = $false }
Refuse $pawBase 'could not react at the save of flare-old' 'a recipient who could not act' { param($p) (At $p 'flare-old' 'save').able[1] = $false }
Six 'shroud-l15' 'alignment-ally' 'The other fighter''s hit counts as Good' 'the ally''s weak hit carries the rider''s alignment under the skeleton''s own reduction'
Six 'shroud-l15' 'stand-interrupted' 'opportunities at the hit on the distant ally' 'an attack for the distant ally is paid and then interrupted'
Six 'shroud-l15' 'ordinary-plus' 'the attack bonus of the ordinary opportunity attack' 'the ordinary opportunity attack has the 2 without naming it'
Refuse $shroud 'asked for and paid 4 opportunities' 'one more request with no delivery of its own' { param($p) $a = @($p.events | Where-Object { $_.k -ceq 'aoo' -and $_.unit -ceq 'rider' })[0]; $e = @($p.events | Where-Object { $_.step -ceq 'hit-far' -and $_.k -ceq 'command' })[0]; $e.k = 'aoo'; foreach ($f in 'unit','to','left') { Put $e $f $a.$f } }
Refuse $shroud 'opportunities long after the hit on the distant ally' 'an opportunity gone after the hit on the distant ally' { param($p) @((Row $p 'settle-far').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[3] = 0 }
foreach ($sample in @($pawDay,'dog-near'), @($pawBase,'dog-mark')) {
    Refuse $sample[0] "$($sample[1]) threat of the dog on the mark" "a dodge bonus while only the rider threatens the mark ($($sample[1]))" { param($p) $r = At $p $sample[1] 'roll'; $r.around.riderThreatens = @('t-mark'); $r.around.mountThreatens = @() }
    Refuse $sample[0] "$($sample[1]) living marks" "a dodge bonus without a living mark ($($sample[1]))" { param($p) (At $p $sample[1] 'roll').around.marks = @() }
    Refuse $sample[0] "was not ridden by him in $($sample[1])" "a dodge bonus of a dog another rides ($($sample[1]))" { param($p) (At $p $sample[1] 'roll').around.rider = 'main' }
    Refuse $sample[0] 'does not follow a bite of the dog' 'a trip after an attack that is no bite' { param($p) $m = At $p 'trip' 'maneuver'; @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $m.parent })[0].category = 'Claw' }
    Refuse $sample[0] 'does not follow a bite of the dog' 'a trip of its own, without an attack' { param($p) (At $p 'trip' 'maneuver').parent = 0 }
    Refuse $sample[0] 'is not one trip of the dog against' 'a trip of somebody else' { param($p) (At $p 'trip' 'maneuver').to = 'main' }
}
Refuse $pawDay 'is not followed by his one Mighty Charge trip' 'a trip of the rider from another source' { param($p) (At $p 'charge' 'maneuver').source = 'TrippingStrike:x' }
function Pick($Plan) { return @($Plan.actors.rider.levels | Where-Object { $_.nextLevel -eq 8 })[0] }
Refuse $pawDay 'the rank before' 'a feat he already had' { param($p) (Pick $p).CavalierBonusMountedFeatSelectionRankBefore = 1 }
Refuse $pawDay 'what the slot offers' 'a slot that offers an illegal feat' { param($p) $r = Pick $p; $r.CavalierBonusMountedFeatSelectionOffered = @($r.CavalierBonusMountedFeatSelectionOffered) + 'PowerAttackFeature' }
Refuse $pawDay 'accepted a feat it does not offer' 'an illegal feat accepted' { param($p) @((Pick $p).CavalierBonusMountedFeatSelectionIllegalAttempts)[0].accepted = $true }
Refuse $pawDay 'taking the feat twice' 'a feat taken twice' { param($p) (Pick $p).CavalierBonusMountedFeatSelectionDuplicateAccepted = $true }
Refuse $pawDay 'once at rank 1' 'a second rank' { param($p) $p.actors.rider.sheet.features = @($p.actors.rider.sheet.features | ForEach-Object { ([string]$_).Replace('f3a604:1', 'f3a604:2') }) }
Six 'paw-l15' 'slayer-double' 'slay additional damage' 'Giant Slayer counts in both damage channels'
Six 'paw-l15' 'slayer-cancelled' 'slay additional damage' 'the other channel takes Giant Slayer back'
Six 'paw-l15' 'slayer-always' 'bite additional damage' 'every attack he is compared with has the 7 as well'
Six 'paw-l15' 'critical-triple' 'critical multiplier of the longsword' 'his longsword triples a critical hit'
Six 'paw-base' 'slayer-double' 'slay additional damage' 'Giant Slayer counts in both damage channels'
Six 'paw-l15' 'swift-short' 'flare-main left a swift action of 0.8' 'the reroll costs one second'
Six 'paw-l15' 'swift-double' 'flare-main left a swift action of 11.8' 'the reroll costs twelve seconds'
Six 'paw-l15' 'effect-twice' 'flare-refused effects of the spell' 'a failed save takes effect twice'
foreach ($plan in @('paw-l15','flare-refused'), @('paw-base','flare-old'), @('paw-turns','flare-owed')) {
    Six $plan[0] 'ward-regranted' "$($plan[1]) wards spent" 'a silent ward is spent and given again'
    Six $plan[0] 'ward-refreshed' "$($plan[1]) end of the ward afterwards" 'a silent ward starts its minute again'
}
foreach ($sample in @($pawDay,1), @($pawTurns,12)) { Refuse $sample[0] "ward-will paid $($sample[1]) s" "a ward that costs $($sample[1]) s of the standard action" { param($p) @($p.events | Where-Object { $_.step -ceq 'ward-will' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0].paid[0] = $sample[1] } }
# Review r02.
Six 'paw-base' 'shield-slips' 'bite longsword in two hands' 'nothing in his other hand after the retraining'
Refuse $pawBase 'slay longsword in two hands' 'a longsword whose grip was not seen' { param($p) @($p.events | Where-Object { $_.step -ceq 'slay' -and $_.k -ceq 'weapon' }) | ForEach-Object { $_.PSObject.Properties.Remove('twoHanded') } }
Six 'paw-base' 'slayer-cancelled' 'slay additional damage' 'the other channel takes Giant Slayer back'
Six 'paw-base' 'slayer-always' 'bite additional damage' 'every attack he is compared with has the 7 as well'
Refuse $pawBase 'ward-old paid a standard action outside combat' 'a ward that leaves a standard action spent outside combat' { param($p) @((Row $p 'ward-old').after | Where-Object { $_.unit -ceq 'rider' })[0].actions[0] = 6 }
Refuse $pawBase 'ward-old paid a standard action outside combat' 'a ward charged outside combat at its act' { param($p) if (@((Row $p 'ward-old').before | Where-Object { $_.unit -ceq 'rider' })[0].combat) { throw 'The old ward is cast in combat.' }; @($p.events | Where-Object { $_.step -ceq 'ward-old' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0].paid[0] = 6 }
# The ground of these worlds, with the numbers of the first native records: places that do not hold there are refused, and what differed between those runs changes nothing.
function Played([string]$Plan, [scriptblock]$Edit) {
    $text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "../runtime/cavalier-plans/$Plan.json")) | ConvertFrom-Json; & $Edit $text
    try { return [CavalierChassisProbe]::PlayOrderPlan($kmc, (ConvertTo-Json $text -Depth 20), '') } catch { $said = $_.Exception; while ($said.InnerException) { $said = $said.InnerException }; return $said.Message }
}
foreach ($variant in 'saddle-short','rider-late','lane-30','lane-105','lane-210','lane-270') { Same 'shroud-l15' $variant "in the world '$variant'" }
foreach ($variant in 'dog-slim','rider-late','lane-30','lane-105','lane-210','lane-270') { foreach ($plan in 'paw-l15','paw-base') { Same $plan $variant "in the world '$variant'" } }
Check ([CavalierChassisProbe]::GroundReach(0.9, 0.7, $true) -lt 3.441 -and [CavalierChassisProbe]::GroundReach(0.9, 0.7, $true) -gt 3.42 -and [Math]::Abs([CavalierChassisProbe]::GroundReach(0.5, 0.7, $false) - 1.8096) -lt 0.001) 'OFFLINE a horse threatens the mammoth up to 3.43 m, short of the 3.441 m where lion-shield-01 shows it no longer did, and a rider up to 1.81 m'
# One maintained order gives the dog one bite at a time, also when it still has to walk up.
foreach ($run in @('paw-l15',''), @('paw-l15','dog-slim'), @('paw-base',''), @('paw-base','dog-slim')) {
    $bites = @((ConvertFrom-Json -InputObject (New-KmcPlanSample $kmc "cav06-plan-$($run[0])-01" $run[1])).game.cavalierIsolatedCold.combatFixture.plan.events | Where-Object { $_.k -ceq 'command' -and $_.unit -ceq 'riderMount' -and $_.type -cne 'UnitAttackOfOpportunity' })
    $ids = @($bites | ForEach-Object { $_.command } | Select-Object -Unique); $whole = @($ids | Where-Object { $id = $_; (@($bites | Where-Object { $_.command -eq $id } | ForEach-Object { $_.phase }) -join ',') -ceq 'start,act,end' })
    Check ($ids.Count -gt 0 -and $whole.Count -eq $ids.Count) "OFFLINE $($run[0]) $($run[1]): each of the $($ids.Count) bites of the maintained order starts, acts and ends once"
}
# A foe that leaves his reach, returns and leaves again: native answers the second time only after the opportunities have come back (UnitCombatCooldownsController, TurnController.Prepare).
function Departures([bool]$Turns) {
    $text = Played 'cockatrice-l8' { param($p)
        $near = { param($id) @{ id = "near-$id"; do = 'place'; unit = 't-foe'; of = 'rider'; min = 1.1; max = 1.6 } }; $far = { param($id) @{ id = "far-$id"; do = 'place'; unit = 't-foe'; lane = 9 } }
        $again = if ($Turns) { @{ id = 'again'; do = 'wait'; for = 'turn'; unit = 'rider' } } else { @{ id = 'again'; do = 'wait'; for = 'seconds'; unit = 'rider'; count = 7 } }
        $p.steps = @(@{ id = 'mode'; do = 'mode'; turnBased = $Turns }, @{ id = 'more'; do = 'inject'; unit = 'rider'; stat = 'AttackOfOpportunityCount'; set = 4 }, @{ id = 'arena'; do = 'arena'; actor = 'rider' }, @{ id = 'spawn'; do = 'spawn'; target = 'foe'; as = 't-foe'; actor = 'rider'; lane = 9 }) +
            $(if ($Turns) { @{ id = 'first'; do = 'wait'; for = 'turn'; unit = 'rider' } } else { @{ id = 'first'; do = 'wait'; for = 'seconds'; unit = 'rider'; count = 7 } }) + (& $near 'one') + (& $far 'one') + (& $near 'two') + (& $far 'two') + $again + (& $near 'three') + (& $far 'three')
    }
    return (@((ConvertFrom-Json -InputObject $text).events | Where-Object { $_.k -ceq 'aoo' -and $_.unit -ceq 'rider' } | ForEach-Object { $_.step }) -join ',')
}
foreach ($turns in $false, $true) { $answered = Departures $turns; Check ($answered -ceq 'far-one,far-three') "OFFLINE in $(if ($turns) { 'turn-based combat' } else { 'real time' }) the second departure before the opportunities return is not answered, the one after it is ($answered)" }
Refused (Played 'cockatrice-l15' { param($p) (Of $p 'spawn-turns').lane = 5 }) 'rider walks more than one move action' 'a foe 7.2 m from a rider on foot in his turn (cockatrice-l15-01)'
Refused (Played 'shroud-l15' { param($p) $s = Of $p 'main-far'; $s.min = 1.4; $s.max = 2.2; $s.least = 3.3 }) 'waited 20 s for the threatened target' 'a distant ally whom the mark has to step to (shroud-l15-01)'
# The same placement up to that blow: the step itself provoked him and spent the opportunity, as the native record shows before the hit.
$stepped = Played 'shroud-l15' { param($p) $s = Of $p 'main-far'; $s.min = 1.4; $s.max = 2.2; $s.least = 3.3; $p.steps = @($p.steps | Select-Object -First ([array]::IndexOf(@($p.steps | ForEach-Object { $_.id }), 'settle-far'))) } | ConvertFrom-Json
$asked = @($stepped.events | Where-Object { $_.step -ceq 'hit-far' -and $_.k -ceq 'aoo' -and $_.unit -ceq 'rider' }); $blow = @($stepped.events | Where-Object { $_.step -ceq 'hit-far' -and $_.k -ceq 'attack' -and $_.by -ceq 't-marked' })
Check ($asked.Count -eq 1 -and $blow.Count -eq 1 -and $asked[0].n -lt $blow[0].n -and $blow[0].standing.rider[5] -eq 0) 'OFFLINE there the mark''s own step provokes the rider before its blow, and leaves him no opportunity at the hit on the distant ally'
$loose = Played 'paw-l15' { param($p) $near = Of $p 'dog-near'; $list = [Collections.ArrayList]@($p.steps); $list.Remove($near); $list.Insert($list.IndexOf((Of $p 'dog-mark')), $near); $p.steps = @($list) } | ConvertFrom-Json
Check (@(@($loose.events | Where-Object { $_.step -ceq 'dog-near' -and $_.k -ceq 'roll' })[0].around.mountThreatens) -cnotcontains 't-mark') 'OFFLINE a mark placed 2.0 to 2.5 m from the dog is out of its reach until it has walked up itself'
Refuse $shroud 'He did not threaten the mark' 'a mark that had stepped out of his reach before it hit the distant ally' { param($p) $at = (At $p 'hit-far' 'attack').standing; $at.'t-marked'[0] = [double]$at.rider[0] + ([double]$at.'t-marked'[0] - [double]$at.rider[0]) * 1.2; $at.'t-marked'[1] = [double]$at.rider[1] + ([double]$at.'t-marked'[1] - [double]$at.rider[1]) * 1.2 }
# Review of paw-l15-01: the base of a trip inside a bite is the native sum of its parts, or, with Proper Flanking 2, the attack bonus of that bite, shown by a second roll of it.
foreach ($plan in 'paw-l15','paw-base') {
    $installed = New-KmcPlanSample $kmc "cav06-plan-$plan-01"; $native = New-KmcPlanSample $kmc "cav06-plan-$plan-01" 'maneuver-native'; Accept $native "$plan with the native maneuver bonus"
    $sums = @($installed, $native | ForEach-Object { $c = At ((ConvertFrom-Json -InputObject $_).game.cavalierIsolatedCold.combatFixture.plan) 'trip' 'cmb'; @($c.parts | Where-Object { $_ -ne 0 }).Count -gt 0 }); $five = @($installed, $native | Where-Object { @((At ((ConvertFrom-Json -InputObject $_).game.cavalierIsolatedCold.combatFixture.plan) 'trip' 'cmb').parts).Count -eq 5 }).Count; Check ($five -eq 2 -and -not $sums[0] -and $sums[1]) "OFFLINE ${plan}: the installed set fills no part of the trip's bonus, and native fills them"
    foreach ($world in @($installed,'as an attack'), @($native,'native')) {
        Refuse $world[0] 'has not 4 of Canine Ferocity' "a trip without the 4 ($plan, $($world[1]))" { param($p) foreach ($e in (At $p 'trip' 'cmb')) { $e.sources = @(); $e.result -= 4; (At $p 'trip' 'maneuver').cmb -= 4 } }
        Refuse $world[0] 'has not 4 of Canine Ferocity' "a trip with the 4 twice ($plan, $($world[1]))" { param($p) foreach ($e in (At $p 'trip' 'cmb')) { $e.sources = @($e.sources) + @($e.sources); $e.result += 4; (At $p 'trip' 'maneuver').cmb += 4 } }
        Refuse $world[0] 'the maneuver bonus is' "a trip whose sum is another ($plan, $($world[1]))" { param($p) foreach ($e in (At $p 'trip' 'cmb')) { $e.result += 1; (At $p 'trip' 'maneuver').cmb += 1 } }
    }
    foreach ($world in @($installed,'as an attack'), @($native,'native')) { foreach ($odd in @('no', @()), @('four', @(0, 0, 0, 0)), @('six', @(0, 0, 0, 0, 0, 0)), @('five, the last one text', @(0, 0, 0, 0, '0'))) { $parts = $odd[1]
        Refuse $world[0] 'does not show the five parts' "a trip whose bonus has these parts: $($odd[0]) ($plan, $($world[1]))" { param($p) (At $p 'trip' 'cmb').parts = @($parts) }
    } }
    Refuse $installed 'neither its own maneuver bonus nor the attack bonus' "a second roll that hit, though a certain miss ($plan)" { param($p) foreach ($e in @($p.events | Where-Object { $_.step -ceq 'trip' -and $_.k -ceq 'roll' -and $_.auto -ceq 'miss' })) { $e.hit = $true; $e.result = 'Hit' } }
    Refuse $installed 'neither its own maneuver bonus nor the attack bonus' "a bite whose roll was made against another foe ($plan)" { param($p) $m = At $p 'trip' 'maneuver'; $b = @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $m.parent })[0]; @($p.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $b.roll })[0].to = 'main' }
    Refuse $installed 'neither its own maneuver bonus nor the attack bonus' "a bite whose roll belongs to another attack ($plan)" { param($p) $m = At $p 'trip' 'maneuver'; $b = @($p.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $m.parent })[0]; @($p.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $b.roll })[0].attack = 1 }
    Six $plan 'maneuver-odd' 'the maneuver bonus is' "the base of the trip is neither of the two ($plan)"
    Refuse $installed 'neither its own maneuver bonus nor the attack bonus' "empty parts without the second roll of the bite ($plan)" { param($p) foreach ($e in @($p.events | Where-Object { $_.step -ceq 'trip' -and $_.k -ceq 'roll' -and $_.auto -ceq 'miss' })) { $e.auto = $null } }
    Refuse $installed 'neither its own maneuver bonus nor the attack bonus' "a second roll with another bonus ($plan)" { param($p) foreach ($e in @($p.events | Where-Object { $_.step -ceq 'trip' -and $_.k -ceq 'roll' -and $_.auto -ceq 'miss' })) { $e.bonus += 2 } }
}
Refuse $pawDay 'neither its own maneuver bonus nor the attack bonus' 'empty parts on the rider''s own Mighty Charge trip, which stands in no attack' { param($p) (At $p 'charge' 'cmb').parts = @(0, 0, 0, 0, 0) }
# The vocabulary added for them.
$kept = $good; $good = (Get-KmcCavalierPlanSelection 'cav06-plan-shroud-l15-01').text
Broken { param($p) (Of $p 'main-near').PSObject.Properties.Remove('most') } 'a second band without its end'
Broken { param($p) (Of $p 'main-near').beside = 'nobody' } 'a second band around an unknown unit'
$good = (Get-KmcCavalierPlanSelection 'cav06-plan-paw-l15-01').text; Broken { param($p) $p.targets.foe.fit.by = 'main' } 'a hostile fitted to neither rider nor mount'
$good = (Get-KmcCavalierPlanSelection 'cav06-plan-paw-base-01').text; Broken { param($p) $p.actors.rider.order = 'Sword'; $p.actors.rider.PSObject.Properties.Remove('race') } 'a human retrained into the Paw'; $good = $kept
