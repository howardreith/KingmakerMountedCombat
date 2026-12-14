. (Join-Path $PSScriptRoot 'CavalierControlEvidence.ps1')

# Raw evidence from the exact L1 producer through an on-foot native L5 Challenge and target removal.
function Assert-KmcCavalierCombatFixtureEvidence($Request, $Cold) {
    $f = $Cold.combatFixture
    $src = $Request.cavalierCold
    $rules = $Request.scenario -ceq 'cavalier-challenge-rules'
    $spent = $Request.scenario -ceq 'cavalier-challenge-spent'
    $allowedIds = if ($spent) { @('cav02-challenge-spent-01','cav02-challenge-spent-02') } elseif ($rules) { @('cav02-challenge-rules-01','cav02-challenge-rules-02') } else { @('cav02-challenge-fixture-01','cav02-challenge-fixture-02') }
    if ((!$rules -and !$spent -and $Request.scenario -cne 'cavalier-challenge-fixture') -or $Request.runId -cnotin $allowedIds -or
        $f.runId -cne $Request.runId -or $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or
        $f.sourceRun -cne $src.producerRunId -or $f.sourceRun -cne 'cav02-foundation-horse-01' -or
        $f.sourceSha256 -cne $src.manual.sha256 -or $f.sourceSha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' -or
        $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Challenge fixture source, candidate or actor differs.' }
    $ids = @($f.rider,$f.horse,$f.control,$f.foe.id)
    if (@($ids | Select-Object -Unique).Count -ne 4 -or @($ids | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) {
        throw 'Challenge fixture requires four distinct native identities.'
    }
    function Assert-FixtureInteger($Value, [long]$Expected, [string]$Label) {
        if (-not (Test-KmcManifestJsonInteger $Value) -or [long]$Value -ne $Expected) { throw "Challenge fixture $Label differs." }
    }
    function Assert-FixtureFlags($Record, [string[]]$Names, [bool]$Expected) {
        foreach ($name in $Names) {
            if ($Record.$name -isnot [bool] -or $Record.$name -ne $Expected) { throw "Challenge fixture $name differs." }
        }
    }
    function Assert-FixtureGrant($Record, [int]$Maximum) {
        Assert-FixtureFlags $Record @('feature') $true
        Assert-FixtureInteger $Record.featureCount 1 'feature count'
        Assert-FixtureInteger $Record.abilities 1 'ability count'
        Assert-FixtureInteger $Record.resourceMax $Maximum 'resource maximum'
        if (-not (Test-KmcManifestJsonInteger $Record.resourceLeft) -or $Record.resourceLeft -lt 0 -or $Record.resourceLeft -gt $Maximum) { throw 'Challenge fixture resource left is invalid.' }
    }
    function Test-FixtureNumber($Value) {
        return (Test-KmcManifestJsonInteger $Value) -or $Value -is [double] -or $Value -is [decimal] -or $Value -is [single]
    }
    function Compare-FixtureReceipt($Before, $After) {
        return (ConvertTo-Json -InputObject $Before -Compress -Depth 12) -ceq (ConvertTo-Json -InputObject $After -Compress -Depth 12)
    }
    Assert-FixtureGrant $f.initialChallenge 1
    Assert-FixtureInteger $f.initialChallenge.resourceLeft 1 'initial use'
    Assert-FixtureInteger $f.initialChallenge.marks 0 'initial marks'
    Assert-FixtureFlags $f.controlBefore @('feature') $false
    Assert-FixtureInteger $f.controlBefore.abilities 0 'ordinary control ability'
    Assert-FixtureInteger $f.controlBefore.featureCount 0 'ordinary control feature'
    if (-not (Compare-FixtureReceipt $f.controlBefore $f.controlAfter)) { throw 'Challenge fixture ordinary control changed.' }
    $legacy = !$spent -and !$rules -and $Request.commit -cin @('81db0f709055616dcf42fdcf4573db7ef36df009','ed42327e2f8d723dd7fe1d25e7216928eb698d7e')
    if (!$legacy -or $null -ne $f.PSObject.Properties['controlIdentityBefore'] -or $null -ne $f.PSObject.Properties['controlIdentityAfter']) {
        foreach ($control in @($f.controlIdentityBefore,$f.controlIdentityAfter)) {
            if ($control.id -cne $f.control -or $control.featureIdentities -isnot [array] -or $control.features -isnot [array] -or
                $control.featureCount -ne $control.featureIdentities.Count -or $control.featureCount -ne $control.features.Count) { throw 'Challenge ordinary control identity is incomplete.' }
            Assert-FixtureFlags $control @('hasPet') $false
            Assert-FixtureInteger $control.cavalierLevel 0 'ordinary control Cavalier level'
        }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'Full ordinary control identity changed.' }
    }
    if ($f.levels -isnot [array] -or $f.levels.Count -ne 4) { throw 'Challenge fixture requires four native Cavalier levels.' }
    $previousXp = $null
    foreach ($next in 2..5) {
        $row = $f.levels[$next - 2]
        Assert-FixtureInteger $row.level $next 'level'
        Assert-FixtureInteger $row.classLevel $next 'class level'
        Assert-FixtureInteger $row.builder.nextLevel $next 'builder level'
        if ($row.builder.mode -cne 'LevelUp' -or $row.builder.class -cne 'CavalierClass') { throw 'Challenge fixture builder did not select Cavalier.' }
        Assert-FixtureInteger $row.rate 100 'XP rate'
        if (-not (Test-KmcManifestJsonInteger $row.threshold) -or -not (Test-KmcManifestJsonInteger $row.xpBefore) -or
            $row.xpBefore -lt 0 -or $row.threshold -le $row.xpBefore -or ($null -ne $previousXp -and $row.xpBefore -ne $previousXp)) { throw 'Challenge fixture XP chain differs.' }
        Assert-FixtureInteger $row.xpAfter $row.threshold 'native XP threshold'
        $previousXp = $row.xpAfter
        Assert-FixtureGrant $row.challenge (1 + [int][Math]::Floor(($next - 1) / 3))
        Assert-FixtureInteger $row.challenge.marks 0 'pre-combat marks'
    }
    if ($f.foe.blueprint -cne 'e7aa96d15a45238438ae4cfb476f6bb9' -or $f.foe.group -cne ('KMC.RuntimeHostile.' + $Request.runId) -or
        -not (Test-FixtureNumber $f.foe.distance) -or $f.foe.distance -lt 7 -or $f.foe.distance -gt 10) { throw 'Challenge fixture foe or placement differs.' }
    Assert-FixtureFlags $f.foe @('noLoot','noXp','hostile') $true
    Assert-FixtureInteger $f.foe.durability $(if ($rules) { 128 } else { 0 }) 'temporary durability'
    Assert-FixtureGrant $f.beforeCommand 2
    Assert-FixtureGrant $f.afterCommand 2
    Assert-FixtureFlags $f.beforeCommand @('onFoot','visible','canTarget','available') $true
    Assert-FixtureFlags $f.beforeCommand @('turnBased','saveAllowedInCombat') $false
    Assert-FixtureFlags $f.afterCommand @('acted','finished') $true
    Assert-FixtureInteger $f.beforeCommand.marks 0 'prior mark count'
    Assert-FixtureInteger $f.afterCommand.marks 1 'delivered mark count'
    if ($f.beforeCommand.resourceLeft -lt 1 -or $f.afterCommand.resourceLeft -ne ($f.beforeCommand.resourceLeft - 1) -or
        $f.afterCommand.caster -cne $f.rider -or $f.afterCommand.markedTarget -cne $f.foe.id -or
        -not (Test-FixtureNumber $f.beforeCommand.swift) -or $f.beforeCommand.swift -ne 0 -or
        -not (Test-FixtureNumber $f.peakSwift) -or $f.peakSwift -le 0 -or
        $f.events -isnot [array] -or $f.events.Count -ne 1 -or $f.events[0].actionType -cne 'Swift' -or
        $f.debits -isnot [array] -or $f.debits.Count -ne 2 -or $f.observerErrors -isnot [array] -or $f.observerErrors.Count -ne 0) {
        throw 'Challenge fixture requires one acted native swift and one daily use on the owned target.'
    }
    if (-not (Test-KmcManifestJsonInteger $f.command) -or -not (Test-KmcManifestJsonInteger $f.dispatchFrame) -or
        -not (Test-KmcManifestJsonInteger $f.afterCommand.frame)) { throw 'Challenge fixture command identity or frames missing.' }
    foreach ($boundary in @($f.events) + @($f.debits)) {
        if ($boundary.actor -cne $f.rider -or $boundary.target -cne $f.foe.id -or -not (Test-KmcManifestJsonInteger $boundary.command) -or
            $boundary.command -ne $f.command -or -not (Test-KmcManifestJsonInteger $boundary.frame) -or
            $boundary.frame -lt $f.dispatchFrame -or $boundary.frame -gt $f.afterCommand.frame) { throw 'Challenge fixture command boundary differs.' }
    }
    $swift = @($f.debits | Where-Object kind -ceq 'swift')
    $use = @($f.debits | Where-Object kind -ceq 'resource')
    if ($swift.Count -ne 1 -or $use.Count -ne 1 -or $swift[0].token -cne '0600c3bb' -or $use[0].token -cne '06001eb1' -or
        -not (Test-FixtureNumber $swift[0].before) -or $swift[0].before -ne 0 -or -not (Test-FixtureNumber $swift[0].value) -or
        $swift[0].value -le 0 -or $f.peakSwift -gt $swift[0].value -or $use[0].resource -cne '41793a4d36279bbceeca0b2d0a3eaa6f') { throw 'Challenge fixture native debit boundary differs.' }
    Assert-FixtureInteger $use[0].amount 1 'native resource debit'
    Assert-FixtureInteger $use[0].before $f.beforeCommand.resourceLeft 'resource at native Spend'
    Assert-FixtureInteger $f.beforeCombat.riderXp $previousXp 'post-level XP'
    if ($f.beforeCombat.inventory -isnot [array] -or -not (Test-KmcManifestJsonInteger $f.beforeCombat.mainXp) -or
        -not (Test-KmcManifestJsonInteger $f.beforeCombat.money) -or -not (Compare-FixtureReceipt $f.beforeCombat $f.afterCombat) -or
        $null -ne $f.markAfterRemoval) { throw 'Challenge fixture left reward or mark residue.' }
    if ($f.cleanup.errors -isnot [array] -or $f.cleanup.errors.Count -ne 0) { throw 'Challenge fixture cleanup faulted.' }
    Assert-FixtureFlags $f.cleanup @('targetRemoved','groupRemoved','factionRemoved','memoryRemoved','brainReleased','sleeplessReleased','aiRestored','pairAiRestored','pauseRestored') $true
    if ($spent) {
        $cp = $f.checkpoint
        foreach ($record in @($f.dailyAfterSetup,$cp.before,$cp.after)) { Assert-FixtureGrant $record 2 }
        Assert-FixtureInteger $f.dailyAfterSetup.resourceLeft 2 'daily allowance before combat'
        Assert-FixtureInteger $f.afterCommand.resourceLeft 1 'spent use before combat ended'
        Assert-FixtureInteger $cp.before.resourceLeft 1 'spent use at save'
        Assert-FixtureInteger $cp.before.marks 0 'marks at save'
        Assert-FixtureFlags $cp @('saveAllowed') $true
        Assert-FixtureFlags $cp @('inCombat') $false
        foreach ($key in @('callbacks','loads','writes')) { Assert-FixtureInteger $cp.$key 1 "checkpoint $key" }
        Assert-FixtureInteger $cp.nativeNumber 2 'native Manual slot'
        if (!(Compare-FixtureReceipt $cp.before $cp.after) -or $cp.inputSha256 -cne $src.manual.sha256 -or
            $cp.manual.fileName -cne 'Manual_2_KMC_CAV_SPENT.zks' -or $cp.manual.internalName -cne 'KMC_CAV_SPENT' -or
            $cp.manual.gameId -cne $src.manual.gameId -or $cp.manual.gameName -cne $src.manual.gameName -or $cp.manual.area -cne $src.manual.area -or
            $cp.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or $cp.manual.sha256 -ceq $src.manual.sha256 -or
            !(Test-KmcManifestJsonInteger $cp.manual.length) -or $cp.manual.length -le 0 -or
            !(Test-KmcManifestJsonInteger $cp.requestedFrame) -or !(Test-KmcManifestJsonInteger $cp.completedFrame) -or
            $cp.requestedFrame -lt $f.afterCommand.frame -or $cp.completedFrame -le $cp.requestedFrame -or
            $cp.owner.id -cne $src.ownerId -or $cp.pet.id -cne $src.petId -or $cp.pet.master -cne $src.ownerId -or
            $cp.pet.blueprint -cne '4016c7db400ab721ff125aef9e65e202' -or $cp.owner.ownedPets -ne 1 -or
            @($cp.owner.classes).Count -ne 1 -or $cp.owner.classes[0] -cne 'CavalierClass:5' -or $cp.benefits -isnot [array]) {
            throw 'Challenge checkpoint archive, actor identity, or spent resource differs.'
        }
    }
    if ($rules) {
        Assert-FixtureGrant $f.dailyBeforeSetup 2
        Assert-FixtureGrant $f.dailyAfterSetup 2
        Assert-FixtureInteger $f.dailyAfterSetup.resourceLeft 2 'L5 initial daily uses'
        Assert-FixtureInteger $f.beforeCommand.resourceLeft 2 'uses available before the first legal cast'
        Assert-FixtureGrant $f.restBefore 2
        Assert-FixtureGrant $f.restAfter 2
        Assert-FixtureInteger $f.restBefore.resourceLeft $f.afterCommand.resourceLeft 'spent use before rest'
        Assert-FixtureInteger $f.restAfter.resourceLeft 2 'native daily restoration'
        Assert-FixtureInteger $f.restBefore.marks 0 'marks at combat end'
        Assert-FixtureInteger $f.restAfter.marks 0 'marks after native rest'
        $other = $f.bystander
        if ($other.id -isnot [string] -or [string]::IsNullOrWhiteSpace($other.id) -or $other.id -cin $ids -or
            $other.group -cne ('KMC.RuntimeHostile.' + $Request.runId + '-bystander')) { throw 'Rules bystander identity differs.' }
        Assert-FixtureFlags $other @('noLoot','noXp') $true
        Assert-FixtureInteger $other.durability 128 'bystander temporary durability'
        Assert-FixtureFlags $f @('bystanderRemoved','rangedEquipmentRestored') $true
        $subjects = [ordered]@{self=$f.rider;friendly=$f.horse;hidden=$f.foe.id;canceled=$f.foe.id;duplicate=$f.foe.id;replacement=$other.id}
        if ($f.refusals -isnot [array] -or $f.refusals.Count -ne $subjects.Count) { throw 'Six distinct native refusal cases are required.' }
        foreach ($name in $subjects.Keys) {
            $matching = @($f.refusals | Where-Object case -ceq $name)
            if ($matching.Count -ne 1) { throw "Missing native refusal $name." }
            $refusal = $matching[0]
            if ($refusal.actor -cne $f.rider -or $refusal.target -cne $subjects[$name] -or -not (Test-KmcManifestJsonInteger $refusal.command) -or
                -not (Test-KmcManifestJsonInteger $refusal.frameIssued) -or -not (Test-KmcManifestJsonInteger $refusal.frameEnded) -or
                $refusal.frameEnded -lt $refusal.frameIssued -or -not (Compare-FixtureReceipt $refusal.before $refusal.after)) { throw "Native refusal identity or budget changed for $name." }
            Assert-FixtureGrant $refusal.before 2
            $marked = $name -cin @('duplicate','replacement')
            Assert-FixtureInteger $refusal.before.marks ([int]$marked) "marks before $name"
            Assert-FixtureInteger $refusal.before.resourceLeft $(if ($marked) { $f.afterCommand.resourceLeft } else { $f.beforeCommand.resourceLeft }) "uses before $name"
            Assert-FixtureFlags $refusal @('canTargetAtIssue') ($name -cin @('hidden','canceled'))
            Assert-FixtureFlags $refusal @('canTargetAtCheck') ($name -ceq 'canceled')
            Assert-FixtureFlags $refusal @('visibleAtCheck') ($name -cne 'hidden')
            Assert-FixtureFlags $refusal @('acted') $false
            Assert-FixtureFlags $refusal @('finished') $true
            foreach ($key in @('events','debits','observerErrors')) {
                if ($refusal.$key -isnot [array] -or $refusal.$key.Count -ne 0) { throw "Refused command $name has a $key observation." }
            }
            foreach ($key in @('swiftBefore','swiftAfter')) {
                if (-not (Test-FixtureNumber $refusal.$key) -or $refusal.$key -ne 0) { throw "Refused command $name changed swift." }
            }
        }
        $cases = [ordered]@{
            'own-melee-mark' = @($f.rider,$f.foe.id,5,0)
            'own-opportunity-mark' = @($f.rider,$f.foe.id,5,0)
            'own-melee-bystander' = @($f.rider,$other.id,0,0)
            'own-ranged-mark' = @($f.rider,$f.foe.id,0,0)
            'pet-melee-mark' = @($f.horse,$f.foe.id,0,0)
            'other-attacker-mark' = @($f.control,$f.foe.id,0,0)
            'mark-attacks-caster' = @($f.foe.id,$f.rider,0,0)
            'bystander-attacks-caster' = @($other.id,$f.rider,0,-2)
        }
        if ($f.attacks -isnot [array] -or $f.attacks.Count -ne $cases.Count) { throw 'Eight distinct native attack controls are required.' }
        foreach ($name in $cases.Keys) {
            $attackRows = @($f.attacks | Where-Object case -ceq $name)
            if ($attackRows.Count -ne 1) { throw "Missing native attack $name." }
            $attack = $attackRows[0]
            $expected = $cases[$name]
            if ($attack.actor -cne $expected[0] -or $attack.target -cne $expected[1] -or $attack.rolls -isnot [array] -or $attack.rolls.Count -ne 1 -or
                -not (Test-KmcManifestJsonInteger $attack.command)) { throw "Native attack subjects differ for $name." }
            Assert-FixtureFlags $attack @('onFoot','acted') $true
            $roll = $attack.rolls[0]
            $opp = $name -ceq 'own-opportunity-mark'
            Assert-FixtureFlags $roll @('opportunity') $opp
            if ($opp) {
                if (-not (Test-KmcManifestJsonInteger $attack.reactionsBefore) -or $attack.reactionsBefore -lt 1) { throw 'Native reaction was unavailable.' }
                Assert-FixtureInteger $attack.reactionsAfter ($attack.reactionsBefore - 1) 'native reaction cost'
            }
            if ($roll.actor -cne $attack.actor -or $roll.target -cne $attack.target -or $roll.weapon -cnotmatch '^[0-9a-f]{32}$' -or
                $roll.hit -isnot [bool] -or $roll.melee -isnot [bool] -or (($name -ceq 'own-ranged-mark' -and $roll.melee) -or ($name -cnotin @('own-ranged-mark','other-attacker-mark') -and !$roll.melee)) -or
                -not (Test-KmcManifestJsonInteger $roll.d20) -or $roll.d20 -lt 1 -or $roll.d20 -gt 20) { throw "Native roll differs for $name." }
            Assert-FixtureInteger $roll.command $attack.command 'attack owning the roll'
            foreach ($key in @('roll','weaponRule','attackBonus','ac','frame')) {
                if (-not (Test-KmcManifestJsonInteger $roll.$key)) { throw "Native roll lacks $key." }
            }
            foreach ($key in @('damageModifiers','acBonuses')) {
                $amount = if ($key -eq 'damageModifiers') { $expected[2] } else { $expected[3] }
                $mods = $roll.$key
                if ($mods -isnot [array] -or $mods.Count -ne [int]($amount -ne 0)) { throw "Native $key count differs for $name." }
                if ($amount -ne 0) {
                    Assert-FixtureInteger $mods[0].value $amount "rule modifier for $name"
                    if ($mods[0].source -cne '9fbfdc4497a6bfc289c20381bf90dd31' -or
                        ($key -eq 'damageModifiers' -and $mods[0].descriptor -cne 'UntypedStackable')) { throw "Wrong modifier source for $name." }
                }
            }
        }
    }
}

function Assert-KmcCavalierSpentReload($Request,$Cold,$Checkpoint=$null,$ControlBefore=$null) {
    $s=$Cold.spentReload
    $state=$s.challenge
    if ($Request.scenario -cne 'cavalier-challenge-reload' -or $Request.runId -cnotin @('cav02-challenge-reload-01','cav02-challenge-reload-02') -or
        $Request.cavalierCold.manual.fileName -cne 'Manual_2_KMC_CAV_SPENT.zks' -or $Request.cavalierCold.manual.internalName -cne 'KMC_CAV_SPENT' -or
        $s.inputSha256 -cnotmatch '^[0-9a-f]{64}$' -or $s.inputSha256 -cne $Request.cavalierCold.manual.sha256 -or
        $s.producerRunId -cne $Request.cavalierCold.producerRunId -or $s.producerRunId -cnotin @('cav02-challenge-spent-01','cav02-challenge-spent-02') -or
        $state.feature -isnot [bool] -or !$state.feature -or $s.control.id -cne $Request.cavalierCold.mainId -or
        $s.control.cavalierLevel -ne 0 -or $s.control.hasPet -isnot [bool] -or $s.control.hasPet) { throw 'Wrong spent-reload source or actor.' }
    foreach ($field in @('nativeMarks','sessionMarks')) {
        if (!(Test-KmcManifestJsonInteger $s.$field) -or $s.$field -ne 0) { throw 'Spent reload retained a Challenge mark.' }
    }
    $expected=@{abilities=1;featureCount=1;resourceMax=2;resourceLeft=1;marks=0}
    foreach ($key in $expected.Keys) {
        if (!(Test-KmcManifestJsonInteger $state.$key) -or $state.$key -ne $expected[$key]) { throw "Wrong spent-reload $key." }
    }
    if ($null -ne $Checkpoint) {
        foreach ($key in @('owner','pet')) {
            if ((ConvertTo-Json $Checkpoint.$key -Depth 10 -Compress) -cne (ConvertTo-Json $Cold.$key -Depth 10 -Compress)) {
                throw "Cold reload changed the checkpoint's $key."
            }
        }
        if ((ConvertTo-Json $Checkpoint.after -Depth 6 -Compress) -cne (ConvertTo-Json $state -Depth 6 -Compress) -or
            $null -eq $ControlBefore -or !(Test-KmcCavalierControlUnchanged $ControlBefore $s.control)) { throw 'Challenge or ordinary character changed over the spent reload.' }
    }
}
