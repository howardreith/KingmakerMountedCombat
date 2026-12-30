# OFFLINE evidence for the reviewed plans (scripts/Test-CavalierPlan.ps1 only). The steps, events and dice are the product's own trace of
# genuine native rules, played by CavalierPlanWorld.cs (Sprint 04) or CavalierOrderWorld.cs (the orders) on the compiled product; what surrounds them (the hires, the fixture's identity, the
# counters and the cleanup) is SYNTHETIC and written here. It proves nothing about the game, and every launcher path refuses it.
function New-KmcPlanSample($Product, [string]$RunId, [string]$Fault = '') {
    $selection = Get-KmcCavalierPlanSelection $RunId
    $plan = ConvertFrom-Json -InputObject $selection.text
    # Q05 exercises the same native capstone and mixed-damage rules as the Sprint 04 charge world.
    $orders = $RunId -cnotlike 'cav04-*' -and $selection.name -cnotin 'capstone-defense','capstone-gpackets'
    $played = ConvertFrom-Json -InputObject $(if ($orders) { [CavalierChassisProbe]::PlayOrderPlan($Product, $selection.text, $Fault, '', (Test-KmcCleanWriter $RunId)) } else { [CavalierChargeProbe]::PlayPlan($Product, $selection.text, $Fault) })
    $units = $played.units; $gendarme = $null -ne $plan.actors.rider.PSObject.Properties['archetype']
    if ($selection.name -ceq 'marks-l12') {
        # The offline plans have no runtime relationship registry. Supply the two unpaired snapshots.
        foreach ($row in @($played.steps | Where-Object { $_.id -cin 'main-before','main-both' })) {
            foreach ($phase in 'footBefore','footAfter') {
                $frame = if ($phase -ceq 'footBefore') { $row.f } else { $row.done.f }
                $row.result | Add-Member -NotePropertyName $phase -NotePropertyValue ([pscustomobject]@{
                    frame=$frame; id=$units.main.id; blueprint='b5625271e8820de42ae05f1e5d05ec9b'; cavalier=0; paired=$false
                })
            }
        }
    }
    $source = [ordered]@{ producerRunId = 'cav02-foundation-horse-01'; manual = [ordered]@{ sha256 = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' }; mainId = $units.main.id; ownerId = $units.owner.id; petId = $units.ownerMount.id }
    if (Test-KmcCleanWriter $RunId) {
        $source.producerRunId = 'cav08-minimal-horse-02'
        $source.manual.sha256 = '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a'
    }
    function Sheet([int]$Level, [bool]$gendarme = $gendarme) {
        $features = @('CavalierChargeFeature:x:1'); if (-not $gendarme) { $features += 'CavalierTacticianFeature:x:1' }
        if ([string]$plan.actors.rider.order -ceq 'Sword' -and $Level -ge 8) { $features += 'CavalierMountedMasteryFeature:736c725e71be0b2aa099faf413b5fc9c:1' }
        if ($Level -eq 20) { $features += $(if ($gendarme) { 'CavalierTransfixingChargeFeature:0d0447d19513af2ca79f55ff10de47ad:1' } else { 'CavalierSupremeChargeFeature:b335539a1d8c907e2f693e48f661438f:1' }) }
        return [ordered]@{ level = $Level; cavalier = $Level; race = 'Human'; archetypes = @($(if ($gendarme) { 'CavalierGendarmeArchetype:25d03c8015ffc2c5485ec5a7251a176b' })); orders = @([string]$plan.actors.rider.order)
            stats = [ordered]@{ BaseAttackBonus = $Level }; features = $features; abilities = @(); resources = @('CavalierChallengeResource:41793a4d36279bbceeca0b2d0a3eaa6f:6') + $(if (-not $gendarme) { 'CavalierTacticianResource:6fcc16a6de4db5a16f804dfad3dcc7d8:1' }) }
    }
    for ($i = 0; $i -lt $plan.steps.Count; $i++) {
        if ($plan.steps[$i].do -ceq 'spawn') {
            $step = $plan.steps[$i]
            $declared = 'OfflineUnit:' + $plan.targets.($step.target).blueprint
            $played.steps[$i].result.target | Add-Member -MemberType NoteProperty -Name blueprint -Value $declared
            $units.($step.as).blueprint = $declared
        }
        if ($plan.steps[$i].do -ceq 'levelUp') {
            $played.steps[$i].result = [ordered]@{ levels = @(); sheet = Sheet ([int]$plan.steps[$i].to)
                publication = [ordered]@{ withdrawnExact = $true; autoLevelRestored = $true } }
        }
    }
    # A hire as its level-ups would have left it: the declared choices, and at level 8 the bonus feat slot with what it refused.
    $feats = [ordered]@{ a7d2e94c6f1b4830b5c9e28d17f3a604 = 'MountedCombatFeature'; b81926bca1d24a3997cdc8471a84014b = 'MountedArcheryFeature'; '671a301bd1774677a8bfa2873d33b191' = 'MountedShieldFeature'; ac57069b6bf8c904086171683992a92a = 'ShieldFocus'; '1e1f627d26ad36f43bbd26cc2bf8ac7e' = 'WeaponFocus' }
    function Hire($want, [int]$Level = [int]$want.level, $Race = (Get-KmcPlanField $want 'race')) {
        $sheet = Sheet $Level ($null -ne (Get-KmcPlanField $want 'archetype')); if ($Race -ceq 'halfling') { $sheet.race = 'Halfling' }; $sheet.orders = @([string]$want.order); $sheet.alignment = 'LawfulGood'; $rows = @(1..$Level | ForEach-Object { [pscustomobject]@{ nextLevel = $_; choices = @() } }); $known = @()
        foreach ($level in @(Get-KmcPlanNames (Get-KmcPlanField $want 'choices') | Sort-Object { [int]$_ })) { foreach ($choice in $want.choices.$level.PSObject.Properties) {
            $value = [string]$choice.Value; $key = if ($value -clike 'Order.Sword.Honor.*') { 'CavalierHonor' + $value.Substring(18) } else { $feats[$value] }
            if ($choice.Name -ceq 'Order.BonusMountedFeatSelection') {
                $open = @($feats.Keys | Select-Object -First 3 | Where-Object { $known -cnotcontains $_ }); $illegal = @($feats.Keys | Where-Object { if ($open.Count) { $open -cnotcontains $_ } else { $known -ccontains $_ } } | ForEach-Object { [ordered]@{ name = $feats[$_]; accepted = $false } })
                $rows[[int]$level - 1].choices = @('CavalierBonusMountedFeatSelection=' + $key) + $(if ($key -ceq 'WeaponFocus') { 'WeaponFocus=WeaponFocus' }); $rows[[int]$level - 1] | Add-Member -NotePropertyMembers ([ordered]@{ CavalierBonusMountedFeatSelectionIllegalAttempts = $illegal; CavalierBonusMountedFeatSelectionDuplicateAccepted = $false; CavalierBonusMountedFeatSelectionRankBefore = 0
                    CavalierBonusMountedFeatSelectionOffered = @($feats.Keys | Where-Object { $feats[$_] -cnotin @($illegal | ForEach-Object { $_.name }) } | Where-Object { -not $open.Count -or $_ -ceq $value } | ForEach-Object { $feats[$_] }) })
            }
            if ($choice.Name -ceq '247a4068296e8be42890143f451b4b45' -and $key -ceq 'WeaponFocus') {
                $rows[[int]$level - 1].choices = @('BasicFeatSelection=WeaponFocus','WeaponFocus=WeaponFocus')
            }
            if ($choice.Name -ceq 'Tactician.Selection') { $key = if ($value -ceq '6337b37f2a7c11b4ab0831d6780bce2a') { 'ShakeItOff' } else { 'TandemTrip' } }
            $known += $value; $sheet.features += $key + ':' + $(if ($feats.Contains($value) -or $choice.Name -ceq 'Tactician.Selection') { $value } else { 'x' }) + ':1' + $(if ($key -ceq 'WeaponFocus') { ':Longsword' }) } }
        # The synthetic save uses Shake It Off at level 1 and Outflank at level 9.
        if (Test-KmcOwnWriter $RunId) { foreach ($row in @(1, 'ShakeItOff', '6337b37f2a7c11b4ab0831d6780bce2a'), @(9, 'Outflank', '422dab7309e1ad343935f33a4d6e9f11')) { if ($rows.Count -ge $row[0]) { $rows[$row[0] - 1].choices = @($rows[$row[0] - 1].choices) + "CavalierTacticianSelection=$($row[1])"; $sheet.features = @($sheet.features | Where-Object { $_ -cnotlike "$($row[1]):*" }) + "$($row[1]):$($row[2]):1" } } }
        if ($selection.name -ceq 'lion-share' -and !$sheet.archetypes.Count) {
            $rows[0].choices = @('CavalierTacticianSelection=ShakeItOff')
            $sheet.features = @($sheet.features | Where-Object { $_ -cne 'CavalierTacticianFeature:x:1' }) + @(
                'CavalierTacticianFeature:7f5fd6c77bd7ac53d3446e43acb9f243:1',
                'CavalierTacticianSelection:0067e86b72d5971a30deeedbd6229b4e:1',
                'CavalierOrderLionProgression:9f37dea49684ec447b506bb8cff9749b:1')
            $sheet.abilities = @('CavalierTacticianAbility:f7b00160924a01a3b4abe63e91a3b2d4')
        }
        if ($selection.name -ceq 'retrain-l1') { $sheet.features += "CavalierMount$($want.mount):x:1" }
        if ($want.order -ceq 'Cockatrice') { $sheet.features += 'DazzlingDisplayFeature:bcbd674ec70ff6f4894bb5f07b6f4095:1'; $sheet.abilities = @('CavalierCockatriceDisplayAbility:x') }
        if ($want.order -ceq 'Paw') { $sheet.features += @('Challenge','Ward','Ferocity','Slayer' | ForEach-Object { "CavalierPaw${_}Feature:x:1" }) }
        if ($want.order -ceq 'Sword' -and $Level -ge 2) { $sheet.features += 'CavalierByMyHonorFeature:x:1' }
        return [ordered]@{ levels = $rows; petLevels = @(); sheet = $sheet }
    }
    # A retraining's own levels and sheet; the world recorded the two companions.
    for ($i = 0; $i -lt $plan.steps.Count; $i++) { $step = $plan.steps[$i]; if ($step.do -ceq 'retrain') { $actor = $plan.actors.([string]$step.actor); $new = Hire $step ([int]$actor.level) (Get-KmcPlanField $actor 'race'); $played.steps[$i].result = [ordered]@{ levels = $new.levels; mount = @($played.steps[$i].result.mount); sheet = $new.sheet; publication = @{withdrawnExact=$true; autoLevelRestored=$true} } } }
    # Synthetic builder observations for exercising the reader. The order world
    # supplies the actual old and replacement identities and the ground order.
    if ($selection.name -ceq 'lion-share') {
        $retrained = @($played.steps | Where-Object id -ceq 'retrain')[0]
        $result = $retrained.result
        $result.before = (Hire $plan.actors.second).sheet
        $actorId = $units.second.id
        $result.bondTrace = @(foreach ($phase in 'before','opened','filled','committed','next-frame','withdrawn','returned','settled','exit') {
            $new = $phase -cin @('committed','next-frame','withdrawn','returned','settled','exit')
            $index = [int]$new
            $pet = $result.mount[$index]
            $animal = @{id=$pet; ref=3+$index; type='4016c7db400ab721ff125aef9e65e202'; master=$actorId; inState=$true; destroyed=$false; pendingDestroy=$false; controls=@()}
            $prior = if (!$new) { $animal } else { @{id=$result.mount[0]; ref=3; master=$null; destroyed=$true; pendingDestroy=$true; inState=$false; controls=@()} }
            $live = @{unit=$actorId; ref=1; pet=$pet; sources=,@((5+$index),'b9cfcda10883b8e6a33f85f7ba829127',$animal.type,$pet)
                claims=@(@('cd7b831693c0f3947b019321c0510915',$pet),@('6d3728d4e9c9898458fe5e9532951132',$pet)); controls=@('f053faad986631688defa003cd7bda0e','26151090ad4744ea96dbb7e0537a4a7f')}
            @{phase=$phase; frame=$(if ($phase -cin @('returned','settled','exit')) { $retrained.done.f } elseif ($phase -cin @('next-frame','withdrawn')) { $retrained.f + 1 } else { $retrained.f })
                live=$live; old=$prior; animals=@($animal); resolvedPet=$animal; target=$animal; linked=$animal.ref; currentSource=5+$index; ambiguous=$false
                party=@($actorId); partyOnly=@($actorId); partyWithPets=@($actorId,$pet); mounted=$false; controlSettled=$true}
        })
    }
    $first = [int]$plan.actors.rider.level; $mounts = 2 * @($plan.steps | Where-Object { $_.do -ceq 'mount' }).Count; $charges = @($played.steps | Where-Object { $_.do -ceq 'charge' -and (Get-KmcPlanField $_.result 'mounted') -ne $false -and $_.result.acted }).Count
    $controls = [ordered]@{ shells = $mounts; bindings = $mounts; requests = $mounts + $charges; accepted = $mounts + $charges; rejected = 0; refused = 0 }
    $control = [ordered]@{ id = $units.main.id; hasPet = $false; cavalierLevel = 0; featureCount = 0; features = @(); featureIdentities = @() }
    $cleanup = [ordered]@{}; foreach ($k in 'targetRemoved','groupRemoved','factionRemoved','memoryRemoved','brainReleased','sleeplessReleased','aiRestored','pairAiRestored','pauseRestored') { $cleanup[$k] = $true }; $cleanup['errors'] = @()
    $fixture = [ordered]@{ runId = $RunId; sourceRun = $source.producerRunId; sourceSha256 = $source.manual.sha256; candidate = 'a' * 40; dll = 'b' * 64; rider = $units.owner.id; horse = $units.ownerMount.id; control = $units.main.id
        controlIdentityBefore = $(if (Get-KmcPlanField $played 'control') { $played.control[0] } else { $control }); controlIdentityAfter = $(if (Get-KmcPlanField $played 'control') { $played.control[1] } else { $control }); levels = @(); stage = 13; cleanup = $cleanup
        plan = [ordered]@{ identity = [ordered]@{ version = 1; name = $selection.name; sha256 = $selection.sha256; manifestSha256 = $selection.manifestSha256; steps = $plan.steps.Count }; units = $units
            actors = $(if ($orders) { $hires = [ordered]@{}; foreach ($name in @(Get-KmcPlanNames $plan.actors)) { $hires[$name] = if ($selection.name -ceq 'cotw-charge' -and $name -ceq 'second') { New-KmcRangerSample $units $played.events } else { Hire $plan.actors.$name } }; $hires }  else { [ordered]@{ rider = [ordered]@{ levels = @(1..$first | ForEach-Object { @{ nextLevel = $_ } }); petLevels = @(); sheet = Sheet $first } } })
            publication = [ordered]@{ withdrawnExact = $true; autoLevelRestored = $true }; events = $played.events; forced = $played.forced; errors = $played.errors; steps = $played.steps
            finish = [ordered]@{ unusedDice = $played.unused; selection = $true; peace = $true; mounted = 0; marks = 0; drained = @(0, 0, 0, 0); aiReasserted = 0; controls = $controls; mode = $(if ($orders) { $played.mode } else { [ordered]@{ turnBased = $false; autoEndRestored = $true; modeRestored = $true } }); f = 999999 }; diceReleased = $played.released } }
    $request = [ordered]@{ runId = $RunId; scenario = 'cavalier-plan'; commit = 'a' * 40; dllSha256 = 'b' * 64; cavalierCold = $source; cavalierPlan = $selection }
    if ($selection.name -ceq 'bond-after') { Set-KmcBondAfterSample $fixture.plan }
    if ($selection.name -ceq 'cotw-charge') { Set-KmcCotwSample $fixture.plan }
    $game = [ordered]@{ scenario = 'cavalier-plan'; nativeCastRequestCount = $controls.requests; dispatchAcceptedCount = $controls.accepted; dispatchRejectedCount = 0; registeredRelationshipShellCount = $controls.shells
        relationshipProcessBindingCount = $controls.bindings; cavalierIsolatedCold = [ordered]@{ owner = [ordered]@{ id = $units.owner.id }; combatFixture = $fixture } }
    # A plan with the save step: the Manual's receipt and the peace around it are SYNTHETIC; the two records are the world's.
    if (Test-KmcOwnWriter $RunId) {
        $source.manual['gameId'] = '11111111-1111-4111-8111-111111111111'; $source.manual['area'] = 'c' * 32; $save = @($played.steps | Where-Object { $_.do -ceq 'save' })[0]; $at = $save.result.atSave; $owner = [ordered]@{ resourceLeft = 1; marks = 0 }
        # The detached world has no game library. Model the two donor inventories explicitly.
        $grants = @()
        if (!(Test-KmcCleanWriter $RunId)) { $grants += 'cd7b831693c0f3947b019321c0510915' }
        foreach ($sample in $at,$save.result.committed) {
            $sample | Add-Member donor ([pscustomobject]@{ selection='ee63330662126374e8785cc901941ac7'; benefits=$grants })
        }
        if ($selection.name -ceq 'own-save') {
            $markStep = @($played.steps | Where-Object { $_.id -ceq 'challenge' })[0]
            $markStep.result | Add-Member markPermission ([pscustomobject]@{ frame=$markStep.done.f; inCombat=$true; allowed=$false })
        }
        $fixture['foe'] = [ordered]@{ id = $units.'t-kept'.id; blueprint = 'e7aa96d15a45238438ae4cfb476f6bb9' }; $fixture.plan['peace'] = @(0, 1, 1, 0)
        $fixture['checkpoint'] = [ordered]@{ before = $owner; after = $owner; saveAllowed = $true; inCombat = $false; nativeNumber = 2; inputSha256 = $source.manual.sha256; requestedFrame = $at.frame; completedFrame = $save.result.committed.frame
            manual = [ordered]@{ fileName = $script:KmcOwnLeaf; internalName = 'KMC_CAV_OWN'; gameId = $source.manual.gameId; gameName = 'Synthetic'; area = $source.manual.area; sha256 = 'd' * 64; length = 1000 }; callbacks = 1; loads = 1; writes = 1 }
    }
    return (ConvertTo-Json -InputObject ([ordered]@{ synthetic = $true; reports = @($played.reports); request = $request; game = $game }) -Depth 30 -Compress)
}

# The detached order world supplies the actors, trace and steps. Its builder and
# membership lists are stand-ins. Exercise manual and synchronous animal levels.
function Set-KmcBondAfterSample($Plan) {
    $rider = $Plan.units.rider.id
    $horse = $Plan.units.riderMount.id
    $levelUp = @($Plan.steps | Where-Object id -ceq 'divine')[0]
    $bench = @($Plan.steps | Where-Object id -ceq 'roster')[0]
    function Snapshot([int]$At, [int]$Paladin, [bool]$Active = $true) {
        $hd = @(2,2,2,2,2,6,6,7)[$Paladin]
        $party = @($Plan.units.main.id,$Plan.units.owner.id)
        $remote = @()
        if ($Active) { $party += $rider } else { $remote += $rider }
        return @{
            frame=$At; rider=$rider; horse=$horse; linked=$horse; master=$rider; same=$true; type='4016c7db400ab721ff125aef9e65e202'
            sources=@(@{fact='b9cfcda10883b8e6a33f85f7ba829127'; pet=$horse; rank='1670990255e4fe948a863bafd5dbda5d'}); owned=@($horse); horses=@(@($horse,$Plan.units.ownerMount.id) | Sort-Object)
            level=1+$Paladin; cavalier=1; paladin=$Paladin; experience=1000*$Paladin; sword=$true; divine=($Paladin -ge 5); weapon=$false
            rank=$(if ($Paladin -lt 5) {1} else {1+$Paladin}); hd=$hd; classHd=$hd; petExperience=1000*$hd; pending=$false
            party=$party; remote=$remote; riderActive=$Active; horseActive=$Active; destroyed=$false; mounted=$false
        }
    }
    $Plan.actors.rider.levels = @(@{
        nextLevel=1; class='CavalierClass'; CavalierOrderSelectionDuplicateAccepted=$false; CavalierMountSelectionDuplicateAccepted=$false
        CavalierOrderSelectionIllegalAttempts=@(); CavalierMountSelectionIllegalAttempts=@()
        choices=@('CavalierOrderSelection=CavalierOrderSwordProgression','CavalierMountSelection=CavalierMountHorse')
    })
    $d = $levelUp.result
    $d.sheet.cavalier = 1
    $d.baseline = Snapshot $levelUp.f 0
    $d.advancement = @()
    for ($p = 1; $p -le 7; $p++) {
        $level = @{ nextLevel=1+$p; mode='LevelUp'; class='PaladinClass' }
        $manual = @()
        if ($p -eq 5) {
            $level.choices = @('DivineBondSelection=DivineMountSelection','DivineMountSelection=AnimalCompanionEmptyCompanion')
            $level.DivineBondSelectionDuplicateAccepted = $false
            $level.DivineMountSelectionDuplicateAccepted = $false
            $level.DivineMountSelectionOffered = @('AnimalCompanionEmptyCompanion')
            $level.DivineBondSelectionIllegalAttempts = @()
            $level.DivineMountSelectionIllegalAttempts = @(@{ name='DivineMountHorseFeature'; accepted=$false }, @{ name='DivineMountRidingDogFeature'; accepted=$false })
            $manual = @(foreach ($hd in 3..6) {
                @{ canLevelUp=$true; complete=$true; committed=$true; nextLevel=$hd
                   before=@{ id=$horse; master=$rider; characterLevel=$hd-1; classLevel=$hd-1 }
                   after=@{ id=$horse; master=$rider; characterLevel=$hd; classLevel=$hd } }
            })
        }
        $d.levels += $level
        $d.advancement += @{ from=1000*($p-1); threshold=1000*$p; rate=100; petLevels=$manual; readyHd=@(2,2,2,2,2,2,6,7)[$p]
            settled=(Snapshot ($levelUp.f+$p) $p) }
    }
    $d.secondCommits = @()
    $d.second = Snapshot $levelUp.done.f 7
    $away = Snapshot ($bench.f+6) 7 $false
    $away.horseActive = !$bench.result.horseAway
    $bench.result = @{ before=(Snapshot $bench.f 7); away=$away; returned=(Snapshot $bench.done.f 7) }
}
# The comparison's ordinary Ranger as the strike fixture records him, and what the installed companion filter
# and augmented Charge would show. No line here comes from Call of the Wild itself.
function New-KmcRangerSample($Units, $Events) {
    $weapon = @($Events | Where-Object { $_.k -ceq 'attack' -and $_.by -ceq 'second' })[0].weapon
    return [ordered]@{
        ranger = [ordered]@{ rider=$Units.second.id; horse=$Units.secondMount.id; master=$Units.second.id; class='cda0615668a6df14eb36ba19ee881af6'
            level=4; ordinary=$true; private=$true; autoRestored=$true; otherRewardsUnchanged=$true; handsRestored=$true; weapon=(Get-KmcPlanGuid $weapon)
            levels=@(1..4 | ForEach-Object { [ordered]@{ nextLevel=$_; class='RangerClass'; mode=$(if ($_ -eq 1) { 'CharGen' } else { 'LevelUp' }) } }) }
        sheet = [ordered]@{ level=4; cavalier=0; race='Human'; archetypes=@(); orders=@(); stats=[ordered]@{ BaseAttackBonus=4 }; features=@(); abilities=@(); resources=@() }
        companions = (New-KmcCotwPets $Units)
    }
}
function New-KmcCotwPets($Units) {
    $row = [ordered]@{ choice='472091361cf118049a2b4339c4ea836a'; amount=1; fighter=$false }
    foreach ($key in 'rider','second') {
        $sword = $key -ceq 'rider'; $horse = $Units.($key + 'Mount').id; $level = if ($sword) { 3 } else { 2 }
        $row[$key] = [ordered]@{ id=$Units.$key.id; rank=$(if ($sword) { 3 } else { 1 }); ownedPets=1; addPetFacts=1; listings=1; admitted=$true; spawned=$horse
            source=$(if ($sword) { 'b9cfcda10883b8e6a33f85f7ba829127' } else { '7db7c50677e39f09feef56f3831fc723' })
            pet=[ordered]@{ id=$horse; master=$Units.$key.id; blueprint='4016c7db400ab721ff125aef9e65e202'; characterLevel=$level; classLevel=$level; canLevelUp=$false } }
    }
    return $row
}
function Set-KmcCotwSample($Plan) {
    $Plan.finish['companions'] = New-KmcCotwPets $Plan.units
    foreach ($roll in @($Plan.events | Where-Object { $_.k -ceq 'roll' -and $_.charge -and $_.by -cnotlike '*Mount' })) {
        $buff = @($Plan.events | Where-Object { $_.k -ceq 'buff+' -and $_.unit -ceq $roll.by -and $_.n -lt $roll.n -and $_.buff -clike 'ChargeBuff:*' })[-1]
        $roll | Add-Member -NotePropertyName chargePath -NotePropertyValue ([pscustomobject]@{ surface='native-cotw-1.14.4c-2.1'; root='f36da144a379d534cad8e21667079066'
            instance=$buff.instance; active=$true; owner=$Plan.units.($roll.by).id; armor=$(if ($roll.by -ceq 'rider') { 0 } else { -2 })
            children=@('6683a35444eb42ddbd21f87c3441a50a','b0439659723f4a8da680965c78a8fbf5','61aff33f69d84391b49782fb976cf870'); stockSources=@(2) })
    }
}
# The loaded run after an own-save sample, from the same world played on (CavalierOwnWorld.cs): SYNTHETIC in everything but the records of the
# units and the native ends of their effects.
function New-KmcOwnColdSample($Product, [string]$RunId, [string]$Fault = '') {
    $writer = @('cav08-plan-own-save-01','cav08-plan-own-save-02') | Where-Object { Test-KmcOwnPair $RunId $_ }; $selection = Get-KmcCavalierPlanSelection $writer
    $played = ConvertFrom-Json -InputObject ([CavalierChassisProbe]::PlayOrderPlan($Product, $selection.text, $Fault, $(if (Test-KmcOwnTurns $RunId) { 'turns' } else { 'real' })))
    $units = $played.units; $party = $played.own; $party | Add-Member -NotePropertyName hostile -NotePropertyValue $units.'t-kept'.id
    $save = @($played.steps | Where-Object { $_.do -ceq 'save' })[0]
    $producer = [ordered]@{ runId = $writer; foe = [ordered]@{ id = $units.'t-kept'.id }; checkpoint = [ordered]@{ manual = [ordered]@{ sha256 = 'd' * 64 } }; plan = [ordered]@{ units = $units; steps = @($save) } }
    $hire = (ConvertFrom-Json -InputObject (New-KmcPlanSample $Product $writer)).game.cavalierIsolatedCold.combatFixture.plan.actors.rider
    $producer.plan['actors'] = [ordered]@{ rider=$hire }
    $source = [ordered]@{ producerRunId = $writer; manual = [ordered]@{ sha256 = 'd' * 64 }; mainId = $units.main.id; ownerId = $units.owner.id; petId = $units.ownerMount.id; chargeTargetId = $units.'t-kept'.id }
    return (ConvertTo-Json -InputObject ([ordered]@{ synthetic = $true; reports = @($played.reports); request = [ordered]@{ runId = $RunId; scenario = 'cavalier-own-cold'; cavalierCold = $source }; cold = [ordered]@{ party = $party }; producer = $producer }) -Depth 30 -Compress)
}
