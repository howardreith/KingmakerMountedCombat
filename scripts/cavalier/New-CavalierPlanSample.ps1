# SYNTHETIC evidence for the Sprint 04 plans (scripts/Test-CavalierPlan.ps1 only). It plays a plan's steps under the charter's charge rules
# and writes a record of the engine's shape, so the readers can be shown to accept a correct run and to refuse altered ones. It proves
# nothing about the game, and its run marker ('synthetic') is refused by every launcher path.
function New-KmcPlanSample([string]$RunId) {
    $selection = Get-KmcCavalierPlanSelection $RunId
    $plan = ConvertFrom-Json -InputObject $selection.text
    $source = [ordered]@{ producerRunId = 'cav02-foundation-horse-01'; manual = [ordered]@{ sha256 = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' }; mainId = 'main'; ownerId = 'owner'; petId = 'horse' }
    $S = @{ n = 0; id = 100; f = 500; step = ''; level = [int]$plan.actors.rider.level; toggle = 'Off'; weapon = 'StandardLongsword'; sneak = $false; mounts = 0; charges = 0 }
    $events = New-Object Collections.ArrayList; $forced = New-Object Collections.ArrayList; $steps = New-Object Collections.ArrayList
    $units = [ordered]@{}; $spec = @{}; $at = @{}; $open = New-Object Collections.ArrayList
    function Id { $S.id += 7; return $S.id }
    function Bind([string]$Name, [double]$Z) { $units[$Name] = [ordered]@{ id = '{0:d8}-0000-4000-8000-000000000000' -f ($units.Count + 1); blueprint = 'synthetic'; size = 'Medium' }; $at[$Name] = @(0.0, 0.0, $Z) }
    function Ev([string]$Kind, $Fields) { $S.n++; $row = [ordered]@{ n = $S.n; f = $S.f; t = [Math]::Round($S.f / 60, 3); step = $S.step; k = $Kind }; foreach ($k in $Fields.Keys) { $row[$k] = $Fields[$k] }; [void]$events.Add($row); return $row }
    function Die([int]$Rule, [string]$Roll, [string]$By, [int]$Rolls, [int]$Sides, [int]$Natural) {
        $mine = @($open | Where-Object { $_.left.Count -and $_.roll -ceq $Roll -and $_.die -eq $Sides -and $_.unit -ceq $By }) | Select-Object -First 1
        $value = if ($mine) { $v = $mine.left[0]; $mine.left.RemoveAt(0); $v } else { $Natural }
        $row = Ev 'die' ([ordered]@{ rule = $Rule; roll = $Roll; by = $By; rolls = $Rolls; die = $Sides; value = [int]$value })
        if ($mine) { $row['forced'] = $mine.number; [void]$mine.row.used.Add($row.n) }
        return [int]$value
    }
    function State([string]$Name) {
        $on = @(); if ($S.toggle -cne 'Off' -and $Name -ceq 'rider') { $on = @($(if ($S.toggle -ceq 'Trip') { 'CavalierMightyChargeTripToggle:ec6d76d48e70963ed378f2716e4797ed' } else { 'CavalierMightyChargeBullRushToggle:89ef64ef7634f5488f1e265b08ee635f' })) }
        return [ordered]@{ unit = $Name; f = $S.f; life = 'Conscious'; hp = 3000; at = @($at[$Name]); combat = $false; prone = [bool]($spec[$Name] -and $spec[$Name].prone); actions = @(0,0,0,1); idle = $true; conditions = @(); buffs = @(); resources = @(); toggles = $on }
    }
    function Sheet { $g = $null -ne $plan.actors.rider.PSObject.Properties['archetype']; $fs = @('CavalierChargeFeature:x:1'); if (-not $g) { $fs += 'CavalierTacticianFeature:x:1' }
        if ($S.level -eq 20) { $fs += $(if ($g) { 'CavalierTransfixingChargeFeature:x:1' } else { 'CavalierSupremeChargeFeature:x:1' }) }
        return [ordered]@{ level = $S.level; cavalier = $S.level; race = 'Human'; archetypes = @($(if ($g) { 'CavalierGendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b' })); orders = @([string]$plan.actors.rider.order)
            stats = [ordered]@{ BaseAttackBonus = $S.level }; features = $fs; abilities = @() } }
    function Charge($Target, $Result) {
        $shell = Id; $order = Id; $rule = Id; $roll = Id; $S.charges++
        [void](Ev 'command' ([ordered]@{ unit = 'rider'; phase = 'act'; command = $shell; type = 'UnitUseAbility'; action = 'Standard'; to = $Target; ability = 'KMC_MountedChargeAbility:x'; result = 'None' })); $S.f += 40
        $t = $spec[$Target]; $spear = $S.weapon -clike 'Longspear*'; $native = if ($spear) { 20 } else { 19 }; $mult = if ($spear) { 3 } else { 2 }
        $double = $S.level -ge 11; $edge = if ($double) { 21 - 2 * (21 - $native) } else { $native }; $bonus = @{ 10 = 22; 11 = 23; 19 = 34; 20 = 36 }[$S.level]
        [void](Ev 'weapon' ([ordered]@{ id = Id; parent = $rule; by = 'rider'; to = $null; attack = $rule; weapon = $S.weapon + ':x'; nativeEdge = $native; edge = $edge; edgeBonus = 0; doubleEdge = $double; multiplier = $mult; statBonus = 7; modifiers = @(); damage = @() }))
        $d20 = Die $roll 'attack' 'rider' 1 20 10; $hit = $d20 -eq 20 -or ($d20 -gt 1 -and $d20 + $bonus -ge $t.ac); $threat = $hit -and $d20 -ge $edge -and -not $t.crit
        $confirm = if ($threat) { Die $roll 'confirm' 'rider' 1 20 10 } else { 0 }; $confirmed = $threat -and $confirm + $bonus -ge $t.ac
        [void](Ev 'roll' ([ordered]@{ id = $roll; parent = $rule; by = 'rider'; to = $Target; d20 = $d20; result = $(if ($confirmed) { 'CriticalHit' } elseif ($hit) { 'Hit' } else { 'Miss' }); hit = $hit; confirmed = $confirmed; attack = $rule; charge = $true; bonus = $bonus
            sources = @(); modifiers = @(); ac = $t.ac; acSources = @(); acModifiers = @(); flatFooted = $false; edge = $edge; multiplier = $mult; threat = $threat; confirmRoll = $confirm; confirmBonus = 0; confirmAC = $(if ($threat) { $t.ac } else { 0 })
            immuneCritical = $t.crit; fortification = @(0,0); sneak = $S.sneak; auto = $null }))
        $deal = Id
        if ($hit) {
            $calc = Id; $g = $null -ne $plan.actors.rider.PSObject.Properties['archetype']
            $factor = if ($S.level -lt 20) { if ($confirmed) { $mult } else { 1 } } else { 2 + [int]$g + [int]$spear + $(if ($confirmed) { $mult - 1 } else { 0 }) }
            $parts = @(,@('1d8',9,$(if ($S.level -lt 20 -and -not $confirmed) { $null } else { $factor }),$true,$false,'Physical',$factor))
            if ($S.weapon -clike '*Flaming*') { $parts += ,@('1d6',0,$null,$false,$false,'Fire',1) }
            if ($g -and $S.level -eq 20 -and $confirmed) { $parts += ,@('1d8',0,$null,$false,$false,'Physical',1) }
            if ($S.sneak) { $parts += ,@('1d6',0,$null,$false,$true,'Physical',1) }
            $chunks = @(foreach ($c in $parts) {
                $sides = [int]$c[0].Substring(2); $sum = 0; for ($i = 0; $i -lt $c[6]; $i++) { $sum += Die $calc 'damage' 'rider' 1 $sides 5 }
                $total = $sum + $c[1] * $c[6]
                [ordered]@{ dice = $c[0]; bonus = $c[1]; bonusTarget = 0; critical = $c[2]; weapon = $c[3]; precision = $c[4]; type = $c[5]; maximized = $false; factors = @(1.0,1.0,1.0,1.0); preRolled = $null; rolled = $total; before = $total; reduction = 0; immune = $false; after = $total } })
            [void](Ev 'calc' ([ordered]@{ id = $calc; parent = $deal; by = 'rider'; to = $Target; deal = $deal; chunks = $chunks }))
            $all = 0; foreach ($c in $chunks) { $all += $c.after }
            [void](Ev 'deal' ([ordered]@{ id = $deal; parent = Id; by = 'rider'; to = $Target; roll = $roll; attack = $rule; calc = $calc; fake = $false; withoutReduction = $all; beforeDifficulty = $all; damage = $all; hp = 3000 - $all; source = 'RuleAttackWithWeapon' }))
        }
        [void](Ev 'attack' ([ordered]@{ id = $rule; parent = 0; by = 'rider'; to = $Target; weapon = $S.weapon + ':x'; roll = $roll; deal = $(if ($hit) { $deal } else { 0 }); charge = $true; opportunity = $false; full = $false; first = $true; number = 0; count = 1 }))
        if ($hit -and $double -and $S.toggle -cne 'Off' -and -not ($S.toggle -ceq 'Trip' -and $t.steady)) {
            $m = Id; $md = Die $m 'maneuver' 'rider' 1 20 10; $cmb = 21; $cmd = if ($S.toggle -ceq 'Trip') { 30 } else { 26 }; $ok = $md + $cmb -ge $cmd
            [void](Ev 'cmb' ([ordered]@{ id = Id; parent = $m; by = 'rider'; to = $Target; parts = @(); sources = @(); result = $cmb })); [void](Ev 'cmd' ([ordered]@{ id = Id; parent = $m; by = 'rider'; to = $Target; flatFooted = $false; sources = @(); result = $cmd }))
            if ($ok -and $S.toggle -ceq 'Trip') { [void](Ev 'prone' ([ordered]@{ unit = $Target; by = 'rider' })); $spec[$Target].prone = $true }
            if ($ok -and $S.toggle -ceq 'BullRush') { $at[$Target] = @(0.0, 0.0, ($at[$Target][2] + 5)) }
            [void](Ev 'maneuver' ([ordered]@{ id = $m; parent = 0; by = 'rider'; to = $Target; d20 = $md; success = $ok; type = $S.toggle; cmb = $cmb; cmd = $cmd; sources = @(); autoFail = $false; source = 'CavalierMightyChargeFeature:x' }))
        }
        if ($confirmed -and $S.level -eq 20 -and $null -eq $plan.actors.rider.PSObject.Properties['archetype']) {
            $sv = Id; $v = Die $sv 'save' $Target 1 20 10; $ok = $v -eq 20 -or ($v -gt 1 -and $v + 1 -ge 30)
            [void](Ev 'save' ([ordered]@{ id = $sv; parent = 0; by = $Target; to = $null; d20 = $v; total = $v + 1; passed = $ok; type = 'Will'; dc = 30; stat = 1; modifiers = @(); auto = $false; source = 'CavalierSupremeChargeFeature:x'; caster = 'rider' }))
            $rounds = Die (Id) 'dice' 'rider' 1 4 2
            [void](Ev 'buff+' ([ordered]@{ unit = $Target; buff = $(if ($ok) { 'Staggered:df3950af5a783bd4d91ab73eb8fa0fd3' } else { 'Stunned:09d39b38bb7c6014394b6daced9bacd3' }); instance = Id; caster = 'rider'; seconds = [double](6 * $rounds); source = 'CavalierSupremeChargeFeature:x' }))
        }
        [void](Ev 'command' ([ordered]@{ unit = 'rider'; phase = 'act'; command = $order; type = 'MountedPairAttackCommand'; action = 'Standard'; to = $Target; ability = $null; result = 'Success' }))
        $at['rider'] = @(0.0, 0.0, 5.0); $at['riderMount'] = @(0.0, 0.0, 5.0); $S.f += 60
        foreach ($p in @(@('mounted',$true),@('ability','KMC_MountedChargeAbility:x'),@('policy','Mounted Charge is available.'),@('distance',9.0),@('clicked',$true),@('command',$shell),@('result','Success'),@('sequence','synthetic'),@('admissions',1),@('attacks',1),@('acted',$true))) { $Result[$p[0]] = $p[1] }
    }
    Bind 'rider' 0; Bind 'riderMount' 0; Bind 'owner' -5; Bind 'ownerMount' -6; Bind 'main' -7
    $source.ownerId = $units.owner.id; $source.petId = $units.ownerMount.id; $source.mainId = $units.main.id
    $actors = [ordered]@{ rider = [ordered]@{ levels = @(1..$S.level | ForEach-Object { @{ nextLevel = $_ } }); petLevels = @(); sheet = Sheet } }
    foreach ($step in $plan.steps) {
        $S.step = [string]$step.id; $S.f += 5; $result = [ordered]@{}; $do = [string]$step.do
        $row = [ordered]@{ id = $step.id; do = $do; f = $S.f; t = [Math]::Round($S.f / 60, 3); events = $S.n }
        $seen = @(@('actor','target','unit' | ForEach-Object { $p = $step.PSObject.Properties[$_]; if ($p) { [string]$p.Value } }) | Where-Object { $units.Contains($_) }); if ($seen -ccontains 'rider') { $seen += 'riderMount' }
        $row['before'] = @($seen | Select-Object -Unique | ForEach-Object { State $_ }); $row['result'] = $result
        foreach ($dice in @(if ($step.PSObject.Properties['dice']) { $step.dice })) {
            $left = New-Object Collections.ArrayList; foreach ($v in $dice.values) { [void]$left.Add($v) }
            $entry = [ordered]@{ number = $forced.Count + 1; step = $step.id; unit = $dice.unit; roll = $dice.roll; die = $dice.die; values = @($dice.values); used = New-Object Collections.ArrayList }
            [void]$forced.Add($entry); [void]$open.Add(@{ number = $entry.number; row = $entry; left = $left; roll = $dice.roll; die = $dice.die; unit = $dice.unit })
        }
        if ($do -cin $script:KmcPlanInjected) { $result['injected'] = $true }
        switch -CaseSensitive ($do) {
            'equip' { $S.weapon = if ($step.item -ceq 'b0bd0c5931513cd43b0fe1182eaf7651') { 'LongspearFlamingPlus1' } else { 'LongswordFlamingPlus1' } }
            'mount' { $S.mounts++; $result['pair'] = @{ id = 'synthetic' } }
            'dismount' { $result['dismounted'] = $true }
            'move' { $at['rider'] = @(0.0,0.0,0.0); $at['riderMount'] = @(0.0,0.0,0.0); $result['gap'] = 0.2 }
            'levelUp' { $S.level = [int]$step.to; $result['levels'] = @(); $result['sheet'] = Sheet }
            'toggle' { $kind = if ($step.ability -clike '*Trip*') { 'Trip' } else { 'BullRush' }; $S.toggle = if ($step.on) { $kind } else { 'Off' }; $result['acted'] = $true }
            'inject' { if ($step.PSObject.Properties['stat'] -and $step.stat -ceq 'SneakAttack') { $S.sneak = $step.set -eq 1 } }
            'spawn' {
                $want = $plan.targets.($step.target); $facts = @(if ($want.PSObject.Properties['facts']) { $want.facts }); Bind ([string]$step.as) 9
                $spec[[string]$step.as] = @{ ac = 16 + [int]$want.stats.AC; crit = $facts -ccontains 'ced0f4e5d02d5914a9f9ff74acacf26d'; steady = $facts -ccontains 'c1b26f97b974aec469613f968439e7bb'; prone = $false }
                $result['target'] = [ordered]@{ name = $step.as; id = $units[[string]$step.as].id; hostile = $true; noLoot = $true; noXp = $true; canProne = -not $spec[[string]$step.as].steady }
            }
            'remove' { $result['removed'] = $true }
            'charge' { Charge ([string]$step.target) $result }
            'observe' { $result['units'] = @($step.units | ForEach-Object { State $_ }) }
        }
        $S.f += 5
        $row['after'] = @($seen | Select-Object -Unique | ForEach-Object { State $_ }); $row['done'] = [ordered]@{ f = $S.f; t = [Math]::Round($S.f / 60, 3); events = $S.n }
        [void]$steps.Add($row)
    }
    $controls = [ordered]@{ shells = 2 * $S.mounts; bindings = 2 * $S.mounts; requests = 2 * $S.mounts + $S.charges; accepted = 2 * $S.mounts + $S.charges; rejected = 0; refused = 0 }
    $control = [ordered]@{ id = $units.main.id; hasPet = $false; cavalierLevel = 0; featureCount = 0; features = @(); featureIdentities = @() }
    $cleanup = [ordered]@{}; foreach ($k in 'targetRemoved','groupRemoved','factionRemoved','memoryRemoved','brainReleased','sleeplessReleased','aiRestored','pairAiRestored','pauseRestored') { $cleanup[$k] = $true }; $cleanup['errors'] = @()
    $fixture = [ordered]@{ runId = $RunId; sourceRun = $source.producerRunId; sourceSha256 = $source.manual.sha256; candidate = 'a' * 40; dll = 'b' * 64; rider = $units.owner.id; horse = $units.ownerMount.id; control = $units.main.id
        controlIdentityBefore = $control; controlIdentityAfter = $control; levels = @(); stage = 13; cleanup = $cleanup
        plan = [ordered]@{ identity = [ordered]@{ version = 1; name = $selection.name; sha256 = $selection.sha256; manifestSha256 = $selection.manifestSha256; steps = $plan.steps.Count }; units = $units; actors = $actors
            publication = [ordered]@{ withdrawnExact = $true; autoLevelRestored = $true }; events = $events; forced = $forced; errors = @(); steps = $steps
            finish = [ordered]@{ unusedDice = 0; selection = $true; peace = $true; mounted = 0; marks = 0; aiReasserted = 0; controls = $controls; f = $S.f }; diceReleased = $true } }
    $request = [ordered]@{ runId = $RunId; scenario = 'cavalier-plan'; commit = 'a' * 40; dllSha256 = 'b' * 64; cavalierCold = $source; cavalierPlan = $selection }
    $game = [ordered]@{ scenario = 'cavalier-plan'; nativeCastRequestCount = $controls.requests; dispatchAcceptedCount = $controls.accepted; dispatchRejectedCount = 0; registeredRelationshipShellCount = $controls.shells
        relationshipProcessBindingCount = $controls.bindings; cavalierIsolatedCold = [ordered]@{ owner = [ordered]@{ id = $units.owner.id }; combatFixture = $fixture } }
    return (ConvertTo-Json -InputObject ([ordered]@{ synthetic = $true; request = $request; game = $game }) -Depth 30 -Compress)
}
