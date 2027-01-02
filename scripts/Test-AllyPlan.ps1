[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$DllPath, [ValidateSet('All','Documents','Readers','Admission')][string]$Part = 'All')
# The native plans named ally-* (Call of the Wild's feat Animal Ally), offline. Nothing here is native evidence: the game itself is asked only by the runs.
#  Documents: what such a plan may say, and every way of getting a companion otherwise refused.
#  Readers:   the three plans' assertions on a SYNTHETIC record written here, and on records altered in one way.
#  Admission: the product's own rule for the one step from no companion to one (AllyAcquisition), on the built DLL.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
foreach ($name in 'RuntimeHarness.Common','RuntimeArtifactManifestEvidence','CavalierCombatFixture','CavalierDisplay') { . (Join-Path $PSScriptRoot "runtime/$name.ps1") }
$plans = Join-Path $PSScriptRoot 'runtime/cavalier-plans'
function Read-Plan([string]$Name) { return ConvertFrom-Json -InputObject (Read-KmcPlanText (Join-Path $plans "$Name.json")) }
function Step($Plan, [string]$Id) { return @($Plan.steps | Where-Object { $_.id -ceq $Id })[0] }
function Put($Object, [string]$Name, $Value) { $Object | Add-Member -NotePropertyName $Name -NotePropertyValue $Value -Force }
$feat = $script:KmcAllyFeat; $slot = $script:KmcAllyFeatSlot

if ($Part -cin 'All','Documents') {
    foreach ($name in 'ally-horse','ally-dog','ally-controls') { Check ($null -eq (Reason { Get-KmcCavalierPlanSelection "cav08-plan-$name-01" })) "$name holds its reviewed hash and the vocabulary" }
    foreach ($case in @(
        @('a Fighter instead of the Wizard','*no Wizard*',{ param($p) $p.actors.rider.class = 'Fighter' }), @('a Ranger instead of the Wizard','*no Wizard*',{ param($p) $p.actors.rider.class = 'Ranger' }),
        @('a Wizard hired with a mount','*no Wizard*',{ param($p) Put $p.actors.rider 'mount' 'Horse' }), @('a Wizard hired with an order','*no Wizard*',{ param($p) Put $p.actors.rider 'order' 'Sword' }),
        @('a race the plans do not know','*race or level*',{ param($p) $p.actors.second.race = 'elf' }),
        @('the feat already among the hire''s choices','*before any step declares it*',{ param($p) Put $p.actors.rider.choices '4' ([pscustomobject]@{ $slot = $feat }) }),
        @('a companion feature given by the plan','*release a companion*',{ param($p) $s = Step $p 'night'; $s.do = 'inject'; $s.PSObject.Properties.Remove('actor'); Put $s 'unit' 'rider'; Put $s 'fact' $script:KmcAllyKinds.Horse[0] }),
        @('a companion released that is another one','*release a companion*',{ param($p) (Step $p 'release').remove = $script:KmcAllyKinds.Dog[0] }), @('a companion never released','*never released*',{ param($p) $p.steps = @($p.steps | Where-Object { $_.id -cne 'release' }) }),
        @('a level that takes the feat unsaid','*without saying which companion*',{ param($p) (Step $p 'take').PSObject.Properties.Remove('grants') }), @('another animal than the one chosen','*that one level*',{ param($p) (Step $p 'take').grants = 'Dog' }),
        @('an unknown animal','*that one level*',{ param($p) (Step $p 'take').grants = 'Wolf' }), @('an animal as a list','*that one level*',{ param($p) (Step $p 'take').grants = @('Horse') }),
        @('a companion over two levels','*that one level*',{ param($p) $p.actors.rider.level = 3 }), @('a second companion','*that one level*',{ param($p) $s = Step $p 'sixth'; Put $s 'grants' 'Horse'; Put $s 'choices' ([pscustomobject]@{ '6' = (Step $p 'take').choices.'5' }) }),
        @('a companion from no feat slot','*that one level*',{ param($p) (Step $p 'take').choices.'5'.PSObject.Properties.Remove($slot) }),
        @('riding before the feat','*companion rider does not have*',{ param($p) $p.steps = @($p.steps[0], (Step $p 'mount')) + @($p.steps | Select-Object -Skip 1 | Where-Object { $_.id -cne 'mount' }) }),
        @('a retraining','*no place in an ally plan*',{ param($p) (Step $p 'sixth').do = 'retrain' }), @('a level of Cavalier','*which a Wizard does not*',{ param($p) Put (Step $p 'sixth') 'class' 'Cavalier' }),
        @('a spell that was not prepared','*no prepared spell*',{ param($p) (Step $p 'share').PSObject.Properties.Remove('prepared') }), @('another ally the plan does not have','*unknown unit*',{ param($p) (Step $p 'share').other = 'stranger' }),
        @('a spell prepared by the main character','*own Wizards*',{ param($p) (Step $p 'prepare').actor = 'main' }), @('a rest of the main character','*own Wizards*',{ param($p) (Step $p 'night').actor = 'main' }),
        @('a Wizard whose choices have no value','*no list of levels*',{ param($p) $p.actors.rider.choices = $null }), @('the rules of a companion after its release','*which rider does not have*',{ param($p) $p.steps = @($p.steps) + [pscustomobject]@{ id = 'late'; do = 'observe'; units = @('second'); rules = 'riderMount' } }),
        @('dice of a companion that is not there yet','*declares dice*',{ param($p) Put (Step $p 'take') 'dice' @(, [pscustomobject]@{ unit = 'riderMount'; roll = 'attack'; die = '1d20'; values = @(20) }) }), @('an ally without a name','*no value*',{ param($p) (Step $p 'share').other = $null }),
        @('a companion named after its release','*which rider does not have*',{ param($p) $p.steps = @($p.steps) + [pscustomobject]@{ id = 'late'; do = 'observe'; units = @('second', 'riderMount') } }))) {
        $plan = Read-Plan 'ally-horse'; $null = & $case[2] $plan; $why = Reason { Assert-KmcCavalierPlanDocument $plan }
        Check ($null -ne $why -and $why -clike $case[1]) "refused: $($case[0])$(if ($why -cnotlike $case[1]) { ' - said: ' + $why })"
    }
    # None of the new words is known to any other plan.
    foreach ($case in @(@('grants',{ param($s) Put $s 'grants' 'Horse' }), @('grants with no value',{ param($s) Put $s 'grants' $null }), @('prepared',{ param($s) Put $s 'prepared' $true }), @('other',{ param($s) Put $s 'other' 'main' }))) {
        $plan = Read-Plan 'taken-druid-smilodon'; $null = & $case[1] (Step $plan 'level'); Check ((Reason { Assert-KmcCavalierPlanDocument $plan }) -clike '*only an ally plan*') "refused: $($case[0]) in another plan"
    }
    $plan = Read-Plan 'taken-druid-smilodon'; $s = Step $plan 'lane'; $s.do = 'prepare'; Put $s 'ability' 'ef768022b0785eb43a18969903c537c4'; Check ((Reason { Assert-KmcCavalierPlanDocument $plan }) -clike '*outside an ally plan*') 'refused: a spell prepared in another plan'
    $plan = Read-Plan 'taken-druid-smilodon'; Put $plan.actors.rider 'class' 'Wizard'; Check ($null -ne (Reason { Assert-KmcCavalierPlanDocument $plan })) 'refused: a Wizard in another plan'
}

# ---- a record as the engine writes it, by hand
function New-Sample([string]$Name) {
    . (Join-Path $PSScriptRoot 'runtime/Assert-AllyCompanion.ps1')
    $plan = Read-Plan $Name; $units = [ordered]@{ main = @{ id = 'main-id' } }; $actors = [ordered]@{}; $steps = @(); $events = @(); $has = @{}; $focus = @{}; $boon = @{}; $stands = @{}; $table = @(0, 0, 2000, 5000, 9000, 15000, 23000, 35000)
    function Rules([int]$Level, [string]$When, [bool]$Focus, [bool]$Pet) {
        $met = $Level -ge 4 -and $Focus -and -not $Pet
        [ordered]@{ when = $When; level = $Level; meets = $met; slot = $(if ($When -ceq 'feat') { $met }); rules = @(, @('PrerequisiteFeature', $Focus, 'All')) + @(, @('PrerequisiteCharacterLevel', ($Level -ge 4), 'All')) + @(, @('PrerequisitePet', (-not $Pet), 'All')) + @(, @('PrerequisiteNoArchetype', $true, 'All')); options = $script:AllyOptions; items = $script:AllyOptions }
    }
    function Level([string]$Who, [int]$At, [string]$Takes) {
        $focused = $focus[$Who] -and $At -ge 3; $pet = $null -ne $has[$Who]; $row = [ordered]@{ nextLevel = $At; class = 'WizardClass'; choices = @('WizardFeatSelection=Other'); ally = @() }
        if ($At -in 3,5,7) { $row.ally += Rules $At 'feat' ($focus[$Who] -and $At -gt 3) $pet }; if ($At -ge 3) { $row.ally += Rules $At 'filled' $focused ($pet -or $Takes) }
        if ($Takes) { $row.choices += "BasicFeatSelection=AnimalAllyFeatureSelection"; $row.choices += "AnimalAllyFeatureSelection=AnimalCompanionFeature$Takes"; $row.BasicFeatSelectionOffered = @('Dodge','AnimalAllyFeatureSelection'); $row.AnimalAllyFeatureSelectionOffered = @('AnimalCompanionEmptyCompanion','AnimalCompanionFeatureDog','AnimalCompanionFeatureLeopard','AnimalCompanionFeatureWolf','AnimalCompanionFeatureRidingDog','AnimalCompanionFeatureHorse') }
        $row
    }
    function Sheet([string]$Who, [int]$At) { [ordered]@{ level = $At; cavalier = 0; race = $(if ($plan.actors.$Who.race -ceq 'halfling') { 'Halfling' } else { 'Human' }); orders = @(); archetypes = @(); features = @('WizardProficiencies:x:1') + $(if ($focus[$Who]) { "SkillFocusLoreNature:$($script:AllySkillFocus):1" }) + $(if ($boon[$Who]) { "CompanionBoon:$($script:AllyBoon):1" }) } }
    function Companion([string]$Who, [int]$At) {
        $kind = $has[$Who]; $want = $script:KmcAllyKinds[$kind]; $rank = $(if ($boon[$Who]) { $At } else { $At - 3 }); $grown = $(if ($rank -ge 4) { 1 } else { 0 }); $levels = @{ 2 = 3; 3 = 3; 4 = 4; 7 = 6 }; $gain = @(if ($grown) { 2 })
        # It comes at level 1 with the experience of its rank and takes each level by itself (the records of earlier native runs).
        $start = $(if ($stands[$Who]) { $stands[$Who] } else { 1 }); $top = $levels[$rank]; $stands[$Who] = $top
        foreach ($when in 'granted','advanced') {
            [ordered]@{ ownerLevel = $At; feature = $want[0]; rank = $rank; id = "$Who-pet"; blueprint = $want[1]; level = $(if ($when -ceq 'granted') { $start } else { $top }); size = $(if ($kind -ceq 'Horse') { 'Large' } else { 'Medium' }); upgraded = [bool]$grown
                ownership = [ordered]@{ owner = "$Who-id"; petId = "$Who-pet"; spawnedId = "$Who-pet"; masterId = "$Who-id"; master = "$Who-id"; sources = 1; active = $true; ofOwner = @("$Who-pet") }
                when = $when; experience = $table[$top]; levelAt = $table[$(if ($when -ceq 'granted') { $start } else { $top })]; nextAt = $table[$(if ($when -ceq 'granted') { $start } else { $top }) + 1]; canLevelUp = ($when -ceq 'granted' -and $start -lt $top); upgrade = $(if ($kind -ceq 'Horse') { $script:AllyHorseGrowth } else { 'dog-growth' }); upgradeRank = $grown; Strength = [ordered]@{ value = 20; upgrade = $gain }; Constitution = [ordered]@{ value = 16; upgrade = $gain } }
        }
    }
    foreach ($who in @(Get-KmcPlanNames $plan.actors)) {
        $want = $plan.actors.$who; $units.$who = @{ id = "$who-id" }; $focus[$who] = $null -ne (Get-KmcPlanField $want 'choices')
        $actors.$who = [ordered]@{ levels = @(1..$want.level | ForEach-Object { Level $who $_ '' }); companionLevels = @(); petLevels = @(); sheet = Sheet $who $want.level; granted = $null; before = [ordered]@{ classes = @(, @($script:KmcAllyWizard, $want.level)); pet = $null; petId = $null; sources = 0; mountControl = $false } }
    }
    foreach ($step in $plan.steps) {
        $who = [string](Get-KmcPlanField $step 'actor'); $row = [ordered]@{ id = $step.id; do = $step.do; before = @(); after = @(); result = [ordered]@{} }; $r = $row.result
        switch -CaseSensitive ([string]$step.do) {
            'levelUp' {
                $grants = [string](Get-KmcPlanField $step 'grants'); $r.levels = @(, (Level $who $step.to $grants)); if ($grants) { $has[$who] = $grants; $units.($who + 'Mount') = @{ id = "$who-pet" }; $r.companion = [ordered]@{ id = "$who-pet"; blueprint = $script:KmcAllyKinds[$grants][1]; master = "$who-id"; level = 1 } }
                if ($step.id -ceq 'small-boon') { $boon[$who] = $true }
                $r.companionLevels = @(if ($has[$who]) { Companion $who $step.to }); $r.petLevels = @(if ($has[$who]) { for ($l = $r.companionLevels[0].level; $l -lt $r.companionLevels[1].level; $l++) { $xp = $r.companionLevels[1].experience; [ordered]@{ canLevelUp = $true; committed = $true; complete = $true; nextLevel = $l + 1; before = [ordered]@{ id = "$who-pet"; master = "$who-id"; characterLevel = $l; experience = $xp }; after = [ordered]@{ id = "$who-pet"; master = "$who-id"; characterLevel = $l + 1; experience = $xp } } } }); $r.sheet = Sheet $who $step.to; $r.granted = $null
            }
            'mount' { $r.pair = [ordered]@{ id = "$who-pair"; rider = "$who-id"; mount = "$who-pet" } }
            'dismount' { $r.dismounted = $true }
            'move' {
                $row.before = @([ordered]@{ unit = $who; at = @(0.3, 1, 0) }, [ordered]@{ unit = "${who}Mount"; at = @(0, 0, 0) }); $row.after = @([ordered]@{ unit = $who; at = @(8.3, 1, 1) }, [ordered]@{ unit = "${who}Mount"; at = @(8, 0, 1) })
                $r.ride = [ordered]@{ pair = "$who-pair"; rider = "$who-id"; mount = "$who-pet"; held = $true; frames = 200; apart = 0.45; riderWay = 8.06; mountWay = 8.06 }; $r.walks = @(, @(, @(8.06, 2.7, 50, 81, 80)))
            }
            'prepare' { $r.prepared = $true; $r.slots = 3 }
            'cast' { $r.acted = $true; $r.allowed = @(, @($who, $true)) + @(if ($step.target -cne $who) { , @($step.target, $true) }) + @(, @('main', $false)); $events += [ordered]@{ k = 'buff+'; step = $step.id; unit = $step.target; buff = "MageShieldBuff:$($script:AllyShieldBuff)"; caster = $who; source = "MageShield:$($script:AllyShield)"; instance = 7 }; $row.after = @(, [ordered]@{ unit = $step.target; buffs = @(, [ordered]@{ buff = "MageShieldBuff:$($script:AllyShieldBuff)"; instance = 7 }) }) }
            'inject' { $r.released = "$($step.unit)-pet" }
        }
        $steps += $row
    }
    return ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject ([ordered]@{ plan = $plan; units = $units; actors = $actors; steps = $steps; events = $events }) -Depth 30 -Compress)
}
# The plan's own assertions, each case by itself; the first thing said is kept.
function Judge([string]$Name, $Run) {
    $failures = New-Object 'System.Collections.Generic.List[string]'; $ran = New-Object 'System.Collections.Generic.List[string]'
    function Case([string]$Title, [scriptblock]$Body) { $ran.Add($Title); try { $null = & $Body } catch { $failures.Add($_.Exception.Message) } }
    $null = . (Join-Path $plans "$Name.assert.ps1") $Run
    Assert-KmcPlanCases $ran.ToArray() @($Run.plan.cases)
    return ($failures -join ' || ')
}
if ($Part -cin 'All','Readers') {
    foreach ($name in 'ally-horse','ally-dog','ally-controls') { $said = Judge $name (New-Sample $name); Check ($said -ceq '') "$name accepts a correct record$(if ($said) { ': ' + $said })" }
    foreach ($case in @(
        @('ally-horse','an earlier companion','had a companion before',{ param($r) $r.actors.rider.before.petId = 'old' }), @('ally-horse','a Mount control before the feat','Mount before the feat',{ param($r) $r.actors.second.before.mountControl = $true }),
        @('ally-horse','a level of Druid','levels of another class',{ param($r) $r.actors.rider.before.classes = @(, @('610d836f3a3a9ed42a4349b62f002e96', 4)) }), @('ally-horse','the feat open at level 3','PrerequisiteCharacterLevel',{ param($r) $r.actors.rider.levels[2].ally[1].rules[1][1] = $true }),
        @('ally-horse','the Horse missing from the list','lists as its options',{ param($r) $a = (Step $r 'take').result.levels[0].ally[0]; $a.options = @($a.options | Select-Object -First 6) }),
        @('ally-horse','the Horse twice','lists as its items',{ param($r) $a = (Step $r 'take').result.levels[0].ally[0]; $a.items = @($a.items) + $a.items[6] }), @('ally-horse','a Horse that could not be selected','could select',{ param($r) $l = (Step $r 'take').result.levels[0]; $l.AnimalAllyFeatureSelectionOffered = @($l.AnimalAllyFeatureSelectionOffered | Where-Object { $_ -cnotlike '*Horse' }) }),
        @('ally-horse','another choice than the Horse','chose',{ param($r) (Step $r 'small-take').result.levels[0].choices[2] = 'AnimalAllyFeatureSelection=AnimalCompanionFeatureDog' }), @('ally-horse','the Cavalier''s own Horse feature','granting feature',{ param($r) (Step $r 'take').result.companionLevels[0].feature = 'b9cfcda10883b8e6a33f85f7ba829127' }),
        @('ally-horse','a second animal','has the animals',{ param($r) (Step $r 'take').result.companionLevels[1].ownership.ofOwner = @('rider-pet','stray') }), @('ally-horse','a master who is somebody else','master',{ param($r) (Step $r 'sixth').result.companionLevels[1].ownership.master = 'second-id' }),
        @('ally-horse','another Horse at level 6','companion is',{ param($r) (Step $r 'sixth').result.companionLevels[0].id = 'new-pet' }), @('ally-horse','rank 5 without Boon Companion','shared rank',{ param($r) (Step $r 'seventh').result.companionLevels[1].rank = 5 }),
        @('ally-horse','the growth twice','upgrades',{ param($r) (Step $r 'seventh').result.companionLevels[1].upgradeRank = 2 }), @('ally-horse','a growth of 4 Strength','gains Strength',{ param($r) (Step $r 'small-boon').result.companionLevels[1].Strength.upgrade = @(2, 2) }),
        @('ally-horse','a companion still waiting for a level','still due',{ param($r) (Step $r 'small-boon').result.companionLevels[1].canLevelUp = $true }), @('ally-horse','the ride of another pair','another pair',{ param($r) (Step $r 'small-mount').result.pair.mount = 'rider-pet' }),
        @('ally-horse','a Horse that stands still','riderMount was carried 0 m',{ param($r) (Step $r 'ride').after[1].at = @(0, 0, 0) }),
        @('ally-horse','a Wizard left behind by the walking Horse','rider was carried 0 m',{ param($r) (Step $r 'ride').after[0].at = @(0.3, 1, 0) }), @('ally-horse','a Wizard who ends beside the Horse','from the mount after',{ param($r) (Step $r 'ride').after[0].at = @(8, 1, 3) }),
        @('ally-horse','a Wizard who came off on the way','in every frame',{ param($r) (Step $r 'small-ride').result.ride.held = $false }), @('ally-horse','a Wizard who trailed behind on the way','up to 3 m',{ param($r) (Step $r 'again-ride').result.ride.apart = 3 }), @('ally-horse','a ride of a new pair','pair',{ param($r) (Step $r 'ride').result.ride.pair = 'other' }),
        @('ally-horse','a shared spell on another Horse as well','came 2 times',{ param($r) $e = $r.events[0] | Select-Object *; $e.unit = 'secondMount'; $r.events = @($r.events) + $e }), @('ally-horse','a Shield of another caster','whose effect',{ param($r) $r.events[0].caster = 'main' }), @('ally-horse','a Shield from a potion','the spell it came from',{ param($r) $r.events[0].source = 'Potion:00000000000000000000000000000000' }),
        @('ally-horse','a Shield that is gone at once','taken away at once',{ param($r) $e = $r.events[0] | Select-Object *; $e.k = 'buff-'; $r.events = @($r.events) + $e }), @('ally-horse','a Shield missing at the end of the cast','at the end of the cast',{ param($r) (Step $r 'share').after[0].buffs = @() }),
        @('ally-horse','levels the companion gained between two levels of its owner','companion level since small-sixth',{ param($r) $b = (Step $r 'small-boon').result; $b.companionLevels[0].level = 6; $b.petLevels = @() }), @('ally-horse','a level-up left incomplete','level-up complete',{ param($r) (Step $r 'small-boon').result.petLevels[1].complete = $false }),
        @('ally-horse','a level-up with other experience','before experience',{ param($r) (Step $r 'take').result.petLevels[1].before.experience = 2000 }), @('ally-horse','a Wizard who trails behind on the way back','up to 3 m',{ param($r) (Step $r 'small-back').result.ride.apart = 3 }), @('ally-dog','a rider left behind on the way back','rider was carried 0 m',{ param($r) (Step $r 'back').after[0].at = @(0.3, 1, 0) }),
        @('ally-horse','first levels that left no record','companion level since it came',{ param($r) $t = (Step $r 'take').result; $t.companionLevels[0].level = 3; $t.companionLevels[0].canLevelUp = $false; $t.petLevels = @() }), @('ally-horse','a companion that came with its levels','no first level-up shows',{ param($r) $t = (Step $r 'take').result; $t.companion.level = 3; $t.companionLevels[0].level = 3; $t.companionLevels[0].canLevelUp = $false; $t.petLevels = @() }),
        @('ally-horse','a pair that jumped to the end of the lane','no ordinary ride',{ param($r) (Step $r 'ride').result.walks = @(, @(, @(8.06, 0.02, 50, 1, 0))) }), @('ally-horse','a jump followed by a short walk','no ordinary ride',{ param($r) (Step $r 'ride').result.walks = @(, @(, @(5.5, 0.05, 50, 1, 0))) + @(, @(, @(2.5, 0.65, 50, 13, 12))) }), @('ally-horse','a jump within a walk','no ordinary ride',{ param($r) (Step $r 'ride').result.walks = @(, @(, @(8, 0.7, 50, 14, 13))) }), @('ally-horse','a Shield whose identity is no number at the end','at the end of the cast',{ param($r) (Step $r 'share').after[0].buffs[0].instance = $true }),
        @('ally-horse','a Shield without an identity','no identity',{ param($r) $r.events[0].instance = $null; (Step $r 'share').after[0].buffs[0].instance = $null }),
        @('ally-horse','a companion level nobody took','by 0 recorded level-ups',{ param($r) (Step $r 'take').result.petLevels = @() }), @('ally-horse','a level-up of another animal','level-up of',{ param($r) (Step $r 'take').result.petLevels[0].after.id = 'stray' }), @('ally-horse','a companion below the experience of its level','experience at companion level',{ param($r) foreach ($c in (Step $r 'seventh').result.companionLevels) { $c.experience = 8999 }; foreach ($u in (Step $r 'seventh').result.petLevels) { $u.before.experience = 8999; $u.after.experience = 8999 } }), @('ally-horse','a companion with the experience of the next level','experience at companion level',{ param($r) foreach ($c in (Step $r 'sixth').result.companionLevels) { $c.experience = 9000 } }),
        @('ally-horse','a feat slot that refuses the feat','own feat slot',{ param($r) (Step $r 'take').result.levels[0].ally[0].slot = $false }), @('ally-controls','a second rule that fails','fails another rule',{ param($r) (Step $r 'fifth').result.levels[0].ally[0].rules[3][1] = $false }), @('ally-controls','a slot that would take the feat','ordinary feat slot',{ param($r) (Step $r 'fifth').result.levels[0].ally[0].slot = $true }),
        @('ally-controls','his Shield on another ally','who has the effect',{ param($r) $r.events[0].unit = 'main' }), @('ally-horse','a shared spell that any ally may have','on another ally',{ param($r) (Step $r 'share').result.allowed[2][1] = $true }),
        @('ally-horse','a shared spell without effect','came 0 times',{ param($r) $r.events = @() }), @('ally-horse','a shared spell on its caster as well','came 2 times',{ param($r) $e = $r.events[0] | Select-Object *; $e.unit = 'rider'; $r.events = @($r.events) + $e }),
        @('ally-horse','a second companion allowed','PrerequisitePet',{ param($r) $a = (Step $r 'sixth').result.levels[0].ally[0]; $a.rules[2][1] = $true }), @('ally-horse','a companion that stays','released companion',{ param($r) (Step $r 'release').result.released = $null }),
        @('ally-dog','a stock Dog of another rank','shared rank',{ param($r) (Step $r 'stock-sixth').result.companionLevels[0].rank = 4 }), @('ally-controls','the feat allowed without Skill Focus','PrerequisiteFeature',{ param($r) (Step $r 'fifth').result.levels[0].ally[0].rules[0][1] = $true }),
        @('ally-controls','a companion without the feat','came without the feat',{ param($r) $r.units | Add-Member riderMount ([pscustomobject]@{ id = 'x' }) }))) {
        $run = New-Sample $case[0]; $null = & $case[3] $run; $said = Judge $case[0] $run; Check ($said -clike "*$($case[2])*") "$($case[0]) refuses $($case[1])$(if ($said -cnotlike "*$($case[2])*") { ' - said: ' + $said })"
    }
}

if ($Part -cin 'All','Admission') {
    if (-not $DllPath) { $DllPath = Join-Path $PSScriptRoot "../bin/$Configuration/KingmakerMountedCombat.dll" }
    $managed = 'C:/Program Files (x86)/Steam/steamapps/common/Pathfinder Kingmaker/Kingmaker_Data/Managed'
    foreach ($name in 'Newtonsoft.Json','UnityEngine.CoreModule','Assembly-CSharp-firstpass','Assembly-CSharp') { [void][Reflection.Assembly]::LoadFrom((Join-Path $managed "$name.dll")) }
    $fault = [Reflection.Assembly]::LoadFrom([IO.Path]::GetFullPath($DllPath)).GetType('KingmakerMountedCombat.Diagnostics.AllyAcquisition', $true).GetMethod('Fault', [Reflection.BindingFlags]'Static,NonPublic')
    $horse, $animal = $script:KmcAllyKinds.Horse; $dog, $hound = $script:KmcAllyKinds.Dog
    function Ask([hashtable]$Change = @{}) {
        $v = @{ kind = 'Horse'; level = 5; own = 5; granting = @($horse); feats = @($feat); chosen = @($horse); animal = $animal; owner = 'o'; master = 'o'; pet = 'p'; spawned = 'p'; ofOwner = @('p') }; foreach ($key in $Change.Keys) { $v[$key] = $Change[$key] }
        return $fault.Invoke($null, @($v.kind, [int]$v.level, [int]$v.own, [string[]]$v.granting, [string[]]$v.feats, [string[]]$v.chosen, $v.animal, $v.owner, $v.master, $v.pet, $v.spawned, [string[]]$v.ofOwner))
    }
    Check ($null -eq (Ask)) 'the product admits the one Horse the feat gave'
    foreach ($kind in @($script:KmcAllyKinds.Keys)) { $pair = $script:KmcAllyKinds[$kind]; Check ($null -eq (Ask @{ kind = $kind; granting = @($pair[0]); chosen = @($pair[0]); animal = $pair[1] })) "the product and the reader name the same ${kind}" }
    foreach ($case in @(@('a level of another class','another class',@{ own = 4 }), @('an animal nobody declared','no known animal',@{ kind = $null }), @('an unknown animal','no known animal',@{ kind = 'Wolf' }),
        @('a feature that was given and never chosen','own list did not take',@{ chosen = @() }), @('a choice of another animal','own list did not take',@{ chosen = @($dog) }), @('the animal without the feat','not Animal Ally',@{ feats = @('another-feat') }), @('the feat of no feat slot','not Animal Ally',@{ feats = @() }), @('two features','exactly the declared granting feature',@{ granting = @($horse, $dog) }),
        @('no feature','exactly the declared granting feature',@{ granting = @() }), @('another feature','exactly the declared granting feature',@{ granting = @($dog) }), @('another animal','another kind',@{ animal = $hound }), @('the animal of another owner','another owner',@{ master = 'x' }),
        @('an animal without an owner','another owner',@{ master = $null }), @('an animal in place of the first','one and the same',@{ spawned = 'q' }), @('a second animal of the owner','one and the same',@{ ofOwner = @('p', 'q') }), @('an owner without an animal','one and the same',@{ pet = $null; spawned = $null }))) {
        $said = [string](Ask $case[2]); Check ($said -clike "*$($case[1])*") "the product refuses $($case[0])$(if ($said -cnotlike "*$($case[1])*") { ' - said: ' + $said })"
    }
}
Write-Output "Ally plans ($Part): $script:pass passed, $script:fail failed"
if ($script:fail -or -not $script:pass) { exit 1 }
