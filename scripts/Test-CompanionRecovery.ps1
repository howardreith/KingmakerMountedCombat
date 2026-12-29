# The reader of a companion's death and the party's rest (scripts/runtime/Assert-CompanionRecovery.ps1) and the plans it judges, against SYNTHETIC records
# made from the plans themselves: a right record passes every case, and each single fault is refused for its own reason. Then the same over a restart
# (scripts/runtime/CompanionRecoverySave.ps1): the names of that route, its save step and its loading run. Offline; no evidence about the game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Ok, [string]$Name) { if ($Ok) { $script:pass++; Write-Output "    PASS $Name" } else { $script:fail++; Write-Output "    FAIL $Name" } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'

function Read-Plan([string]$Name) { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $plans "$Name.json"))) }
# A record of the plan as a world without fault would write it.
function New-Record([string]$Name) {
    $plan = Read-Plan $Name; $frame = 100; $n = 0; $time = 1000.0
    $units = [ordered]@{ owner = [ordered]@{ id = 'id-owner' }; ownerMount = [ordered]@{ id = 'id-ownerMount'; blueprint = '4016c7db400ab721ff125aef9e65e202' }; main = [ordered]@{ id = 'id-main' } }
    foreach ($actor in @($plan.actors.PSObject.Properties.Name)) { $units[$actor] = [ordered]@{ id = "id-$actor" }; $units[$actor + 'Mount'] = [ordered]@{ id = "id-${actor}Mount"; blueprint = $script:KmcPlanMounts[[string]$plan.actors.$actor.mount][1] } }
    $names = @($units.Keys); $names_ = @{}; $lives = @{}; $events = New-Object 'System.Collections.Generic.List[object]'; $steps = @(); $permanent = $true; $ridden = @{}; $pairs = 0
    foreach ($unit in $names) { $lives[$unit] = 'up' }
    function Life([string]$Unit, [string]$State, [int]$Hp = 30) {
        $up = $State -ceq 'up'; $pet = $Unit -clike '*Mount'; $master = $(if ($pet) { 'id-' + ($Unit -creplace 'Mount$', '') } else { $null })
        return [ordered]@{ frame = $script:f; seconds = $script:t; id = "id-$Unit"; blueprint = $(if ($pet) { $units[$Unit].blueprint } else { 'person' }); name = $Unit; customName = $names_[$Unit]; portrait = $null
            life = $(if ($up) { 'Conscious' } else { 'Dead' }); conscious = $up; dead = -not $up; finallyDead = ($State -ceq 'gone'); deathDoor = $false; resurrectOnRest = 1; forceKill = $false
            hp = $(if ($up) { $Hp } else { -200 }); damage = $(if ($up) { 30 - $Hp } else { 230 }); maxHp = 30; attributeDamage = 0; attributeDrain = 0; controllable = $up; inGame = $true; inState = $true; hidden = $false; view = $true
            at = @(0.0, 0.0, 0.0); level = 3; experience = 5000; master = $master; pet = $(if (-not $pet -and $Unit -cne 'main') { "id-${Unit}Mount" } else { $null }); petsOfMaster = $(if ($pet) { @("id-$Unit") } else { $null })
            features = @('one:1','two:2'); buffs = @(); equipment = @() }
    }
    function All([int]$Hp = 30) { $rows = [ordered]@{}; foreach ($unit in $names) { $rows[$unit] = Life $unit $lives[$unit] $Hp }; return $rows }
    function Event([string]$Kind, [hashtable]$With) { $script:n++; $row = [ordered]@{ n = $script:n; f = $script:f; k = $Kind; step = [string]$step.id }; foreach ($key in $With.Keys) { $row[$key] = $With[$key] }; $events.Add($row) }
    $script:f = $frame; $script:n = $n; $script:t = $time
    foreach ($step in $plan.steps) {
        $script:f += 10; $script:t += 1; $from = $script:f; $result = [ordered]@{}; $before = @(); $after = @()
        $dies = $(if (Get-KmcPlanField $step 'kills') { [string]$(if ($step.do -ceq 'inject') { $step.unit } else { $step.target }) })
        if (Get-KmcPlanField $step 'unseats') {
            $rider = ([string]$(if ($step.do -ceq 'inject') { $step.unit } else { $step.target })) -creplace 'Mount$', ''; $die = @($step.dice | Where-Object { $_.roll -ceq 'skill' })[0].values[0]
            Event 'skill' @{ by = $rider; stat = 'SkillMobility'; dc = 15; passed = ($die -ge 15) }
            if ($die -lt 15) { Event 'deal' @{ by = $rider; to = $rider; roll = 0; damage = 3; fake = $false } }
            $result.unseated = $true
        }
        switch ([string]$step.do) {
            'policy' { $permanent = [string]$step.death -ceq 'permanent'; $result.policy = [ordered]@{ effective = [ordered]@{ trueDeath = $permanent; deathDoorCondition = $false } } }
            'rename' { $names_[[string]$step.unit] = [string]$step.name }
            'observe' { $result.life = All }
            'save' {
                $result.lives = All; $away = $lives['riderMount'] -cne 'up'; $big = $(if ($Name -clike '*-ridingdog-*') { 'Medium' } else { 'Large' })
                $man = [ordered]@{ id = 'id-rider'; name = 'Rider'; customName = $null; blueprint = 'b' * 32; size = 'Medium'; originalSize = 'Medium'; level = 3; hp = 30; conscious = $true; dead = $false; inGame = $true }
                $pet = [ordered]@{ id = 'id-riderMount'; name = 'Pet'; customName = $names_['riderMount']; blueprint = $units['riderMount'].blueprint; size = $big; originalSize = $big; level = 3; hp = 30; conscious = -not $away; dead = $away; inGame = $true }
                $state = [ordered]@{ rider = $man; mount = $pet; mounted = $false; activePair = $false; pairId = $null; pairRider = $null; pairMount = $null; profile = 'some-seat-v1'; petOfRider = 'id-riderMount'; masterOfMount = 'id-rider'; inCombat = $false; paused = $false; mode = 'Default'; gameSeconds = $script:t }
                $result.atSave = $state; $result.committed = $state
                $result.saved = [ordered]@{ riderId = 'id-rider'; mountId = 'id-riderMount'; profile = 'recovery'; pairId = $null; riderSize = 'Medium'; mountSize = $big; mounted = $false; gameSeconds = $script:t; manual = [ordered]@{ fileName = 'Manual_2_KMC_RECOVERY.zks'; internalName = 'KMC_RECOVERY'; gameId = 'game'; gameName = 'x'; area = 'c' * 32; sha256 = 'd' * 64; length = 1000 } }
            }
            'mount' { $pairs++; $result.pair = [ordered]@{ id = [guid]::NewGuid().ToString(); generation = $pairs; rider = 'id-' + $step.actor; mount = 'id-' + $step.actor + 'Mount' } }
            'dismount' { $result.dismounted = $true }
            'move' { foreach ($unit in [string]$step.actor, ([string]$step.actor + 'Mount')) { $before += [ordered]@{ unit = $unit; at = @(0.0, 0.0, 0.0) }; $after += [ordered]@{ unit = $unit; at = @(7.0, 0.0, 0.0) } } }
            'remove' { if (-not $permanent) { foreach ($unit in $names) { if ($lives[$unit] -cne 'up') { $lives[$unit] = 'up'; Event 'life' @{ unit = $unit; state = 'Conscious'; hp = 3 } } } } }
            'inject' { if ([string]$step.id -ceq 'collapse') { Event 'life' @{ unit = 'riderMount'; state = 'Unconscious'; hp = -5 } } }
            'attack' {
                Event 'roll' @{ by = [string]$step.actor; to = [string]$step.target; id = 500 + $script:n; hit = $true }
                Event 'deal' @{ by = [string]$step.actor; to = [string]$step.target; roll = 499 + $script:n; damage = 120; fake = $false }
            }
            'camp' {
                $result.at = [string]$step.at; $result.area = $(if ($step.at -ceq 'field') { '15204920895b4c54a9ac88c58cff10bf' } else { 'ead426a6c23d39548a670ee515d77df4' })
                $result.gameHoursBefore = 10.0; $result.gameHoursAfter = 18.5; $result.before = All; $result.resurrected = @(); $result.rested = @()
                $script:f += 100
                foreach ($unit in $names) { if ($lives[$unit] -ceq 'gone') { $lives[$unit] = 'up'; $result.resurrected += [ordered]@{ unit = $unit; id = "id-$unit"; frame = $script:f; phase = 'Camp'; life = 'Dead'; hp = -200 } } }
                if ($step.at -ceq 'field') { $result.evening = All 1; $result.healedByParty = @($names); foreach ($unit in $names) { if ($unit -cnotlike '*Mount') { $result.evening[$unit] = Life $unit 'up' } } }
                $script:f += 100; foreach ($unit in $names) { $result.rested += [ordered]@{ unit = $unit; id = "id-$unit"; frame = $script:f; phase = 'Sleep'; life = 'Conscious'; hp = 30 } }
                $result.finished = @(); $result.phases = @()
                if ($step.at -ceq 'field') {
                    $script:f += 5
                    $result.finished = @([ordered]@{ frame = $script:f; result = 'Success'; succeeded = $true; applied = $true; skipped = $false; sleepHours = 8.0; nightEncounter = $false; huntingEncounter = $false; rationsNeeded = 6; special = $null })
                    $result.phases = @(@(300, 'Rest/None/CampPreparing/False'), @(400, 'Rest/Sleep/CampProcess/False')); $result.window = [ordered]@{ startsRest = $true }; $result.rations = [ordered]@{ needed = 6; had = 0; before = 6; after = 0 }
                } else { $result.scene = $true }
                $script:f += 60; $script:t += 30600; $result.after = All; $script:f += 200; $script:t += 6.1; $result.later = All; $result.autosave = [ordered]@{ before = $true; during = $false; restored = $true }
            }
        }
        if ($dies) { $lives[$dies] = $(if ($permanent) { 'gone' } else { 'dead' }); Event 'life' @{ unit = $dies; state = 'Dead'; hp = -200 }; $result.killed = Life $dies $lives[$dies] }
        $script:f += 5; $steps += [ordered]@{ id = [string]$step.id; do = [string]$step.do; f = $from; before = $before; result = $result; after = $after }
    }
    return ConvertTo-Json -Depth 20 -Compress -InputObject ([ordered]@{ units = $units; steps = $steps; events = $events.ToArray(); party = $names })
}
# The plan's own assertions on one record: the reasons of the cases that fail.
function Judge([string]$Name, [string]$Record, [scriptblock]$Edit) {
    $run = ConvertFrom-Json -InputObject $Record; $run | Add-Member plan (Read-Plan $Name); if ($Edit) { $null = . $Edit $run }
    $script:said = @(); $script:ran = @()
    function Case([string]$Case, [scriptblock]$Body) { $script:ran += $Case; try { $null = & $Body } catch { $script:said += $_.Exception.Message } }
    . (Join-Path $plans "$Name.assert.ps1") $run
    return ,$script:said
}
function Row($Run, [string]$Id) { return @($Run.steps | Where-Object { $_.id -ceq $Id })[0] }
$records = @{}
foreach ($name in 'recovery-horse','recovery-ridingdog','recovery-olegs','recovery-rise','recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave') {
    Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument (Read-Plan $name) })) "${name}: the plan is accepted$(' ' + (Reason { Assert-KmcCavalierPlanDocument (Read-Plan $name) }))"
    $records[$name] = New-Record $name; $why = Judge $name $records[$name] $null
    Check ($why.Count -eq 0 -and ($script:ran -join '|') -ceq (@((Read-Plan $name).cases) -join '|')) "${name}: a right record passes every declared case$(if ($why.Count) { ' - said: ' + ($why -join ' || ') })"
}
# One fault each. The field is 'recovery-horse' unless named.
$dead = { param($r, $u) $c = (Row $r 'camp').result; foreach ($look in 'evening','after','later') { $c.$look.$u = ConvertFrom-Json (ConvertTo-Json $c.before.$u -Depth 9) }; $c.resurrected = @($c.resurrected | Where-Object { $_.unit -cne $u }); $c.rested = @($c.rested | Where-Object { $_.unit -cne $u }) }
foreach ($case in @(
    @('the defect itself: the Dog is brought back and the chosen Horse stays dead','*riderMount back 0 times*still lies dead*',{ param($r) & $dead $r 'riderMount' }),
    @('only the Horse of the earlier save stays dead','*ownerMount back 0 times*still lies dead*',{ param($r) & $dead $r 'ownerMount' }),
    @('another animal in the place of the Horse','*the chosen Horse is*',{ param($r) (Row $r 'alive').result.life.riderMount.blueprint = 'e7aa96d15a45238438ae4cfb476f6bb9' }),
    @('another animal as the stock control','*the stock control is*',{ param($r) (Row $r 'alive').result.life.secondMount.blueprint = '4016c7db400ab721ff125aef9e65e202' }),
    @('a Horse that got up after the fight, before the rest','*riderMount at the start of camp does not lie finally dead*',{ param($r) $l = (Row $r 'camp').result.before.riderMount; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true; $l.life = 'Conscious' }),
    @('a revival between the fight and the rest that the looks missed','*was brought back before camp*',{ param($r) $e = $r.events[$r.events.Count - 1]; $i = @($r.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq 'riderMount' })[-1]; $x = $i.PSObject.Copy(); $x.state = 'Conscious'; $x.n = 9000; $x.f = (Row $r 'lying').f; $r.events = @($r.events) + $x }),
    @('a plan that heals the Horse before the rest','*touched riderMount between*',{ param($r) $s = $r.plan.steps; $at = [Array]::IndexOf(@($s | ForEach-Object { $_.id }), 'quiet'); $s[$at] = [pscustomobject]@{ id = 'quiet'; do = 'inject'; unit = 'riderMount'; damage = 0 } }),
    @('the older injected rest in the place of the camp','*is no rest in a declared area*',{ param($r) (Row $r 'camp').do = 'rest' }),
    @('a cancelled rest','*cancelled, cut short*',{ param($r) $d = (Row $r 'camp').result.finished[0]; $d.succeeded = $false; $d.result = 'NightRandomEncounter' }),
    @('a night broken by an encounter','*cancelled, cut short*',{ param($r) (Row $r 'camp').result.finished[0].nightEncounter = $true }),
    @('time that only passed','*cancelled, cut short*',{ param($r) $d = (Row $r 'camp').result.finished[0]; $d.skipped = $true; $d.applied = $false }),
    @('a rest without its end','*came to its end 0 times*',{ param($r) (Row $r 'camp').result.finished = @() }),
    @('a rest of two hours','*no full rest*',{ param($r) (Row $r 'camp').result.gameHoursAfter = 12.0 }),
    @('a camp that never slept','*never slept*',{ param($r) (Row $r 'camp').result.phases = @(,@(300, 'Rest/Camp/CampProcess/False')) }),
    @('a rest without a member of the party','*main did not rest*',{ param($r) $c = (Row $r 'camp').result; $c.rested = @($c.rested | Where-Object { $_.unit -cne 'main' }) }),
    @('healing by something else than the game''s revival','*riderMount back 0 times*by other means*',{ param($r) $c = (Row $r 'camp').result; $c.resurrected = @($c.resurrected | Where-Object { $_.unit -cne 'riderMount' }) }),
    @('two revivals of one Horse','*riderMount back 2 times*',{ param($r) $c = (Row $r 'camp').result; $c.resurrected = @($c.resurrected) + @($c.resurrected | Where-Object { $_.unit -ceq 'riderMount' }) }),
    @('one animal missing from the look after the rest','*says nothing of ownerMount*',{ param($r) $c = (Row $r 'camp').result; $c.after.PSObject.Properties.Remove('ownerMount') }),
    @('a revival of another time','*does not belong to camp*',{ param($r) @((Row $r 'camp').result.resurrected | Where-Object { $_.unit -ceq 'riderMount' })[0].frame = 5 }),
    @('a look from before the end of the rest','*not of after it*',{ param($r) $c = (Row $r 'camp').result; $c.after.riderMount.frame = $c.before.riderMount.frame }),
    @('a second look at the same moment','*not of after it*',{ param($r) $c = (Row $r 'camp').result; $c.later.riderMount.seconds = $c.after.riderMount.seconds }),
    @('a Horse that lies again six seconds later','*six seconds after camp is Dead*',{ param($r) $l = (Row $r 'camp').result.later.riderMount; $l.life = 'Dead'; $l.conscious = $false; $l.dead = $true; $l.hp = -4 }),
    @('another Horse in its place','*changed its id*',{ param($r) $c = (Row $r 'camp').result; foreach ($row in $c.after.riderMount, $c.later.riderMount) { $row.id = 'id-new'; $row.petsOfMaster = @('id-new') }; $r.units.riderMount.id = 'id-new'; $c.before.riderMount.id = 'id-riderMount' }),
    @('a second companion beside the first','*not its owner''s one companion*',{ param($r) (Row $r 'camp').result.after.riderMount.petsOfMaster = @('id-riderMount','id-new') }),
    @('a lost name','*changed its customName*',{ param($r) (Row $r 'woke').result.life.riderMount.customName = $null }),
    @('a lost feature','*changed its features*',{ param($r) (Row $r 'woke').result.life.riderMount.features = @('one:1') }),
    @('a lost level','*changed its level*',{ param($r) (Row $r 'camp').result.after.riderMount.level = 2 }),
    @('wounds a night would have healed','*4 damage*',{ param($r) (Row $r 'camp').result.after.riderMount.damage = 4 }),
    @('a Horse its player cannot command','*no longer the player''s to command*',{ param($r) (Row $r 'woke').result.life.riderMount.controllable = $false }),
    @('a blow of nobody','*holds no blow of t-foe*',{ param($r) $r.events = @($r.events | Where-Object { -not ($_.k -ceq 'deal' -and $_.step -ceq 'blow' -and $_.by -ceq 't-foe') }) }),
    @('two landings for one death','*not one landing check*',{ param($r) $x = @($r.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'blow' })[0]; $r.events = @($r.events) + $x }),
    @('death settings that were not held','*declared death settings*',{ param($r) (Row $r 'settings').result.policy.effective.trueDeath = $false }),
    @('a ride of the pair that died','*is the pair that ended in again*',{ param($r) (Row $r 'horse-up').result.pair.id = (Row $r 'again').result.pair.id }),
    @('a ride that went nowhere','*went 0 m*',{ param($r) foreach ($row in (Row $r 'horse-ride').after) { $row.at = @(0.0, 0.0, 0.0) } }),
    @('no attack in the next fight','*did not attack*',{ param($r) $r.events = @($r.events | Where-Object { $_.step -cne 'hit' }) }))) {
    $why = Judge 'recovery-horse' $records['recovery-horse'] $case[2]; $hit = @($why | Where-Object { $_ -clike $case[1] })
    Check ($hit.Count -ge 1) "refused: $($case[0])$(if (!$hit.Count) { ' - said: ' + ($why -join ' || ') })"
}
foreach ($case in @(
    @('recovery-olegs','a night at Oleg''s that one member did not have','*owner did not rest*',{ param($r) $c = (Row $r 'camp').result; $c.rested = @($c.rested | Where-Object { $_.unit -cne 'owner' }) }),
    @('recovery-olegs','the Riding Dog still dead after Oleg''s','*riderMount back 0 times*still lies dead*',{ param($r) $c = (Row $r 'camp').result; foreach ($look in 'after','later') { $c.$look.riderMount = ConvertFrom-Json (ConvertTo-Json $c.before.riderMount -Depth 9) }; $c.resurrected = @($c.resurrected | Where-Object { $_.unit -cne 'riderMount' }) }),
    @('recovery-olegs','no scene at Oleg''s','*not the rest scene*',{ param($r) (Row $r 'camp').result.scene = $false }),
    @('recovery-rise','a death for good under the gentle setting','*is finally dead after blow*',{ param($r) (Row $r 'blow').result.killed.finallyDead = $true }),
    @('recovery-rise','a Horse that waited for the rest','*riderMount in risen is Dead*',{ param($r) $l = (Row $r 'risen').result.life.riderMount; $l.life = 'Dead'; $l.conscious = $false; $l.dead = $true; $l.hp = -4 }),
    @('recovery-rise','a revival of the living','*revived somebody who was alive*',{ param($r) (Row $r 'camp').result.resurrected = @([pscustomobject]@{ unit = 'riderMount' }) }),
    @('recovery-ridingdog','a fall in the place of the safe landing','*landing of rider in blow*',{ param($r) @($r.events | Where-Object { $_.k -ceq 'skill' -and $_.step -ceq 'blow' })[0].passed = $false }))) {
    $why = Judge $case[0] $records[$case[0]] $case[3]; $hit = @($why | Where-Object { $_ -clike $case[2] })
    Check ($hit.Count -ge 1) "refused: $($case[0]): $($case[1])$(if (!$hit.Count) { ' - said: ' + ($why -join ' || ') })"
}
# The closed vocabulary of the new steps.
foreach ($case in @(
    @('a recovery step in another plan','*sets no known death settings*',{ param($p) $p.name = 'bearboar-dog-falls' }), @('a death without death settings','*declares no death*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'policy' }) }),
    @('unknown death settings','*sets no known death settings*',{ param($p) $p.steps[1].death = 'kind' }), @('an unknown area','*to another known area*',{ param($p) $p.steps[3].to = 'capital' }), @('a camp in another area than the party''s','*rests no quiet party*',{ param($p) @($p.steps | Where-Object { $_.do -ceq 'camp' })[0].at = 'olegs' }),
    @('a camp beside a living hostile','*rests no quiet party*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'clear' }) }), @('a ride on a dead Horse','*dead companion or its rider*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.do -cne 'camp' }) }),
    @('a lane of the area that was left','*needs an arena*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'dog-lane' }) }), @('a ridden death that unseats nobody','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'blow' })[0].PSObject.Properties.Remove('unseats') }),
    @('a second death of a dead Horse','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'blow-second' })[0].target = 'riderMount' }), @('the declared death of a rider','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'blow-second' })[0].target = 'second' }),
    @('a killing blow of a friend','*declares no death*',{ param($p) @($p.steps | Where-Object { $_.id -ceq 'blow-second' })[0].actor = 'owner' }))) {
    $plan = Read-Plan 'recovery-horse'; $null = & $case[2] $plan; $why = Reason { Assert-KmcCavalierPlanDocument $plan }
    Check ($null -ne $why -and $why -clike $case[1]) "no such plan: $($case[0])$(if ($why -cnotlike $case[1]) { ' - said: ' + $why })"
}

# ---- over a restart: the names
foreach ($animal in 'horse','ridingdog') { foreach ($state in 'dead','well') { foreach ($n in 1..4) {
    $writer = "cav08-plan-recovery-$animal-${state}save-0$n"; $right = (Test-KmcBearBoarWriter $writer) -and (Get-KmcPlanSaveLeaf $writer) -ceq 'Manual_2_KMC_RECOVERY.zks'
    foreach ($letter in '','b','c','d') { $load = "cav08-recovery-cold-$animal-${state}save-0$n$letter"; $right = $right -and (Get-KmcBearBoarProducer $load) -ceq $writer -and (Get-KmcPlanSaveLeaf $load) -ceq 'Manual_2_KMC_RECOVERY.zks' }
    if ($n -eq 1 -or -not $right) { Check $right "the route of $writer" } } } }
Check (@('cav07-plan-recovery-horse-deadsave-01','cav08-plan-recovery-horse-deadsave-05','cav08-plan-recovery-dog-deadsave-01','cav08-plan-recovery-horse-01','cav08-plan-recovery-horse-save-01' | Where-Object { Test-KmcBearBoarWriter $_ }).Count -eq 0 -and
    @('cav08-recovery-cold-horse-deadsave-05','cav08-recovery-cold-horse-deadsave-01e','cav08-recovery-cold-horse-01','cav08-recovery-cold-bear-deadsave-01','cav07-recovery-cold-horse-deadsave-01' | Where-Object { Get-KmcBearBoarProducer $_ }).Count -eq 0) 'no other name takes the route'
Check ((Get-KmcPlanSaveLeaf 'cav08-plan-dwarf-horse-save-01') -ceq 'Manual_2_KMC_DWARFHORSE.zks' -and (Get-KmcPlanSaveLeaf 'cav08-bearboar-cold-bear-save-04b') -ceq 'Manual_2_KMC_BEARBOAR.zks') 'the other two saves keep their Manuals'
$protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeProtocol.cs'))
Check (@('^cav08-(plan-recovery-(horse|ridingdog)-(dead|well)save-0[1-4]|recovery-cold-(horse|ridingdog)-(dead|well)save-0[1-4][b-d]?)$','RecoveryName = "KMC_RECOVERY"','RecoveryLeaf = "Manual_2_KMC_RECOVERY.zks"','RecoveryProfile = "recovery"' | Where-Object { -not $protocol.Contains($_) }).Count -eq 0) 'the game side keeps the same names'

# ---- the save step
function New-SaveRequest([string]$Name) { return ConvertFrom-Json (ConvertTo-Json -Depth 9 ([ordered]@{ runId = "cav08-plan-$Name-01"; cavalierCold = [ordered]@{ manual = [ordered]@{ gameId = 'game'; area = 'c' * 32; sha256 = 'e' * 64 } } })) }
function Saved([string]$Name, [scriptblock]$Edit) {
    $run = ConvertFrom-Json -InputObject $records[$Name]; $run | Add-Member plan (Read-Plan $Name)
    if ($Edit) { $null = . $Edit $run }
    $manual = (Row $run 'save').result.saved.manual; $fixture = [pscustomobject]@{ checkpoint = [pscustomobject]@{ manual = $manual; callbacks = 1; loads = 1; writes = 1; inputSha256 = 'e' * 64; inCombat = $false } }
    return Reason { Assert-KmcBearBoarSaveStep (New-SaveRequest $Name) $fixture $run }
}
foreach ($name in 'recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave') { $why = Saved $name $null; Check ($null -eq $why) "${name}: the save step$(if ($why) { " - said: $why" })" }
foreach ($case in @(
    @('recovery-horse-deadsave','a dead save of a living companion','*saved companion does not lie finally dead*',{ param($r) $l = (Row $r 'save').result.lives.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true }),
    @('recovery-horse-deadsave','a dead save of an animal that will get up by itself','*saved companion does not lie finally dead*',{ param($r) (Row $r 'save').result.lives.riderMount.finallyDead = $false }),
    @('recovery-horse-wellsave','a well save of a dead companion','*saved companion is Dead*',{ param($r) $l = (Row $r 'save').result.lives.riderMount; $l.life = 'Dead'; $l.dead = $true; $l.finallyDead = $true; $l.conscious = $false }),
    @('recovery-horse-wellsave','a well save of a Horse no rest brought back','*No rest of the plan*',{ param($r) (Row $r 'camp').result.resurrected = @() }),
    @('recovery-ridingdog-deadsave','another animal under the run''s name','*not the animal this run is named for*',{ param($r) (Row $r 'save').result.lives.riderMount.blueprint = '4016c7db400ab721ff125aef9e65e202' }),
    @('recovery-horse-deadsave','a save with somebody in the saddle','*Somebody rode*',{ param($r) $s = (Row $r 'save').result; $s.atSave.mounted = $true; $s.committed.mounted = $true; foreach ($x in $s.atSave, $s.committed) { $x.pairRider = 'id-rider'; $x.pairMount = 'id-riderMount'; $x.pairId = '33333333-3333-4333-8333-333333333333' } }))) {
    $why = Saved $case[0] $case[3]; Check ($null -ne $why -and $why -clike $case[2]) "refused: $($case[1])$(if ($why -cnotlike $case[2]) { " - said: $why" })"
}

# ---- the loading run: the save's own living beings, then a rest, a ride, a death, a rest and a ride
function New-Load([string]$Name) {
    $from = ConvertFrom-Json -InputObject $records[$Name]; $script:base = (Row $from 'save').result.lives; $script:f = 1000; $script:t = 5000.0; $dead = $Name -clike '*-deadsave'
    $names = @($script:base.PSObject.Properties.Name); $rows = New-Object 'System.Collections.Generic.List[object]'
    function Look([bool]$Gone, [int]$Hp = 30) { $all = ConvertFrom-Json (ConvertTo-Json $script:base -Depth 9)
        foreach ($unit in $names) { $l = $all.$unit; $l.frame = $script:f; $l.seconds = $script:t; $away = $Gone -and $unit -ceq 'riderMount'; $h = $(if ($away) { -200 } elseif ($unit -ceq 'riderMount') { $Hp } else { 30 })
            $l.life = $(if ($away) { 'Dead' } else { 'Conscious' }); $l.conscious = -not $away; $l.controllable = -not $away; $l.dead = $away; $l.finallyDead = $away; $l.hp = $h; $l.damage = 30 - $h }
        return $all }
    function Add([string]$Id, [string]$Do, $Result) { $rows.Add([ordered]@{ id = $Id; do = $Do; f = $script:f; result = $Result }); $script:f += 10; $script:t += 7 }
    function Night([string]$Id, [bool]$Gone) {
        $start = $script:f; $r = [ordered]@{ at = 'field'; area = '15204920895b4c54a9ac88c58cff10bf'; gameHoursBefore = 10.0; gameHoursAfter = 18.5; before = Look $Gone; resurrected = @(); rested = @() }; $script:f += 100
        if ($Gone) { $r.resurrected = @([ordered]@{ unit = 'riderMount'; id = 'id-riderMount'; frame = $script:f; phase = 'Camp'; life = 'Dead'; hp = -200 }) }
        $r.evening = Look $false $(if ($Gone) { 1 } else { 30 }); $r.healedByParty = @(); $script:f += 100
        $r.rested = @(foreach ($unit in $names) { [ordered]@{ unit = $unit; id = "id-$unit"; frame = $script:f; phase = 'Sleep'; life = 'Conscious'; hp = 30 } }); $script:f += 5
        $r.finished = @([ordered]@{ frame = $script:f; result = 'Success'; succeeded = $true; applied = $true; skipped = $false; sleepHours = 8.0; nightEncounter = $false; huntingEncounter = $false; rationsNeeded = 6; special = $null })
        $r.phases = @(,@(400, 'Rest/Sleep/CampProcess/False')); $r.window = [ordered]@{ startsRest = $true }; $r.rations = [ordered]@{ needed = 6; had = 0; before = 6; after = 0 }
        $script:f += 60; $script:t += 30600; $r.after = Look $false; $script:f += 200; $script:t += 6.1; $r.later = Look $false; $r.autosave = [ordered]@{ restored = $true }
        $rows.Add([ordered]@{ id = $Id; do = 'camp'; f = $start; result = $r }); $script:f += 10; $script:t += 7
    }
    function Ride([string]$Up, [string]$Off, [int]$N) { Add $Up 'mount' ([ordered]@{ pair = [ordered]@{ id = "0000000$N-3333-4333-8333-333333333333"; generation = $N; rider = 'id-rider'; mount = 'id-riderMount' }; held = $true }); Add $Off 'dismount' ([ordered]@{ dismounted = $true }) }
    Add 'settings' 'policy' ([ordered]@{ policy = [ordered]@{ effective = [ordered]@{ trueDeath = $true; deathDoorCondition = $false } } })
    foreach ($id in 'loaded','still') { Add $id 'observe' ([ordered]@{ life = Look $dead }) }
    Add 'away' 'travel' ([ordered]@{}); Night 'camp' $dead; Add 'woke' 'observe' ([ordered]@{ life = Look $false }); Ride 'up' 'off' 1
    Add 'dies' 'inject' ([ordered]@{ killed = (Look $true).riderMount }); Add 'lying' 'observe' ([ordered]@{ life = Look $true }); Night 'camp-again' $true
    Add 'woke-again' 'observe' ([ordered]@{ life = Look $false }); Ride 'up-again' 'off-again' 2; Add 'end' 'observe' ([ordered]@{ life = Look $false })
    $settled = [ordered]@{ nativeLoadFailures = 0; loadInFlight = $false }
    return ConvertTo-Json -Depth 20 -Compress -InputObject ([ordered]@{ bearBoarCold = [ordered]@{ producer = "cav08-plan-$Name-01"; riderId = 'id-rider'; mountId = 'id-riderMount'; profileId = 'recovery'; finished = $true; admitted = $true; loads = 1; writes = 0
        restoration = $settled; restorationAfter = $settled; recovery = [ordered]@{ policy = [ordered]@{ restored = $true } }; steps = $rows.ToArray()
        controls = [ordered]@{ shells = 4; bindings = 4; requests = 4; accepted = 4; rejected = 0; refused = 0 } } })
}
function New-LoadRequest([string]$Name) { return ConvertFrom-Json (ConvertTo-Json -Depth 9 ([ordered]@{ scenario = 'bearboar-cold'; runId = ('cav08-recovery-cold-' + ($Name -creplace '^recovery-', '') + '-01'); cavalierCold = [ordered]@{ producerRunId = "cav08-plan-$Name-01"; mainId = 'id-main'; ownerId = 'id-owner'; petId = 'id-ownerMount'; manual = [ordered]@{ sha256 = 'd' * 64 } }
    bearBoarCold = [ordered]@{ riderId = 'id-rider'; mountId = 'id-riderMount'; profileId = 'recovery'; waitSeconds = 0; expect = 'on-foot'; transfer = 'none'; roof = $false } })) }
$loads = @{}
function Loaded([string]$Name, [scriptblock]$Edit) {
    $cold = ConvertFrom-Json -InputObject $loads[$Name]; $request = New-LoadRequest $Name; if ($Edit) { $null = . $Edit $cold.bearBoarCold $request }
    $fixture = [pscustomobject]@{ plan = [pscustomobject]@{ steps = (ConvertFrom-Json -InputObject $records[$Name]).steps } }
    return (@((Reason { Assert-KmcBearBoarColdRequest $request }), (Reason { Assert-KmcBearBoarColdEvidence $request $cold }), (Reason { Assert-KmcBearBoarCold $request $cold $fixture })) | Where-Object { $_ }) -join ' || '
}
foreach ($name in 'recovery-horse-deadsave','recovery-ridingdog-deadsave','recovery-horse-wellsave','recovery-ridingdog-wellsave') { $loads[$name] = New-Load $name; $why = Loaded $name $null; Check (-not $why) "${name}: a right loading run$(if ($why) { " - said: $why" })" }
$stays = { param($b) $c = (Row $b 'camp').result; foreach ($look in 'evening','after','later') { $c.$look.riderMount = ConvertFrom-Json (ConvertTo-Json $c.before.riderMount -Depth 9) }; $c.resurrected = @() }
foreach ($case in @(
    @('recovery-horse-deadsave','the defect itself: the Horse of the save stays dead after the rest','*the first rest: *riderMount back 0 times*still lies dead*',$stays),
    @('recovery-ridingdog-deadsave','the same of the Riding Dog','*the first rest: *riderMount back 0 times*still lies dead*',$stays),
    @('recovery-horse-deadsave','a load that revives','*a load revives nobody: *does not lie finally dead*',{ param($b) $l = (Row $b 'still').result.life.riderMount; $l.life = 'Conscious'; $l.dead = $false; $l.finallyDead = $false; $l.conscious = $true }),
    @('recovery-horse-deadsave','another Horse after the first rest','*the first rest: *not its owner''s one companion*',{ param($b) (Row $b 'woke').result.life.riderMount.id = 'id-new' }),
    @('recovery-horse-deadsave','a name lost over the restart','*loaded riderMount changed its customName*',{ param($b) foreach ($s in 'loaded','still') { (Row $b $s).result.life.riderMount.customName = $null } }),
    @('recovery-horse-deadsave','a second rest that brings nobody back','*the second rest: *riderMount back 0 times*',{ param($b) (Row $b 'camp-again').result.resurrected = @() }),
    @('recovery-horse-deadsave','a Horse that did not die again','*the second death: *does not lie finally dead*',{ param($b) (Row $b 'dies').result.killed.finallyDead = $false }),
    @('recovery-horse-deadsave','a cancelled rest','*cancelled, cut short*',{ param($b) (Row $b 'camp').result.finished[0].succeeded = $false }),
    @('recovery-horse-deadsave','a ride that did not last','*ridden after each rest: *did not last*',{ param($b) (Row $b 'up').result.held = $false }),
    @('recovery-horse-deadsave','a second ride of the first pair','*is the pair that died*',{ param($b) (Row $b 'up-again').result.pair.id = (Row $b 'up').result.pair.id }),
    @('recovery-horse-deadsave','a step left out','*declared steps in order*',{ param($b) $b.steps = @($b.steps | Where-Object { $_.id -cne 'lying' }) }),
    @('recovery-horse-deadsave','a run that wrote','*without a write*',{ param($b) $b.writes = 1 }),
    @('recovery-horse-deadsave','settings that were not returned','*were not returned*',{ param($b) $b.recovery.policy.restored = $false }),
    @('recovery-horse-deadsave','another Manual than the writer''s','*not told the pair and Manual*',{ param($b, $q) $q.cavalierCold.manual.sha256 = 'f' * 64 }),
    @('recovery-horse-deadsave','a load that expects a restored pair','*begins on foot*',{ param($b, $q) $q.bearBoarCold.expect = 'restored' }),
    @('recovery-horse-wellsave','a healthy Horse that a rest revives','*revived somebody*',{ param($b) (Row $b 'camp').result.resurrected = @([pscustomobject]@{ unit = 'riderMount' }) }),
    @('recovery-horse-wellsave','a healthy Horse that loads dead','*The companion (loaded) is Dead*',{ param($b) $l = (Row $b 'loaded').result.life.riderMount; $l.life = 'Dead'; $l.dead = $true; $l.finallyDead = $true; $l.conscious = $false }))) {
    $why = Loaded $case[0] $case[3]; Check ($why -clike $case[2]) "refused: $($case[1])$(if ($why -cnotlike $case[2]) { " - said: $why" })"
}
# A writer of an earlier build is accepted for this route alone; the ledger holds its launch exactly once.
$lab = Join-Path ([IO.Path]::GetTempPath()) ('kmc-recovery-' + [guid]::NewGuid().ToString('N')); $ledgers = Join-Path $lab 'runtime-state/workflow-budgets'; [void][IO.Directory]::CreateDirectory($ledgers)
try {
    $run = 'cav08-plan-recovery-horse-deadsave-01'; $entry = '{"budgetId":"x","entries":[{"kind":"native","selection":"cavalier-plan/recovery-horse-deadsave/launch/' + $run + '","status":"completed"}]}'; $none = ConvertFrom-Json '{"entries":[]}'
    Check ((Reason { Get-KmcRecoveryLedger $lab $none $run }) -clike '*in 0 ledgers*') 'refused: a writer that stands in no ledger'
    [IO.File]::WriteAllText((Join-Path $ledgers 'one.json'), $entry); Check ((Get-KmcRecoveryLedger $lab $none $run).budgetId -ceq 'x') 'the writer''s own ledger is found'
    [IO.File]::WriteAllText((Join-Path $ledgers 'two.json'), $entry); Check ((Reason { Get-KmcRecoveryLedger $lab $none $run }) -clike '*in 2 ledgers*') 'refused: a writer that stands in two'
} finally { [IO.Directory]::Delete($lab, $true) }
Write-Output "Companion recovery: $($script:pass) passed, $($script:fail) failed"
if ($script:fail) { exit 1 }
