[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierColdSource.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Synthetic reader cases. Only the live game can produce qualification evidence.
$run = 'cav02-challenge-fixture-01'
$src = [ordered]@{ producerRunId='cav02-foundation-horse-01';ownerId='rider';petId='horse';mainId='main'
    manual=@{sha256='eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'} }
$req = [ordered]@{runId=$run;scenario='cavalier-challenge-fixture';commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src}
function Grant([int]$Max,[int]$Left,[int]$Marks) { [ordered]@{ feature=$true;featureCount=1;abilities=1;resourceMax=$Max;resourceLeft=$Left;marks=$Marks } }
$before = Grant 2 2 0
$before += @{ onFoot=$true;turnBased=$false;canTarget=$true;available=$true;visible=$true;swift=0;saveAllowedInCombat=$true
    combatSaveScope=@{partyInCombat=$true;riderInCombat=$true;targetInCombat=$true;pairedCombatBlocksSave=$false;
        entries=1;writableEntries=0;admittedLoads=1;admittedWrites=0;saveRequests=0} }
$after = Grant 2 1 1
$after += @{ acted=$true;finished=$true;frame=105;caster='rider';markedTarget='target' }
$control = @{ feature=$false;featureCount=0;abilities=0;resourceMax=0;resourceLeft=0;marks=0 }
$xp = 0
$levels = foreach ($level in 2..5) {
    $prior=$xp
    $xp += 100 * $level
    $max = if ($level -le 3) { 1 } else { 2 }
    @{ level=$level;classLevel=$level;xpBefore=$prior;threshold=$xp;xpAfter=$xp;rate=100;challenge=(Grant $max $max 0)
        builder=@{nextLevel=$level;mode='LevelUp';class='CavalierClass'} }
}
$ordinary = [ordered]@{id='main';blueprint=('a'*32);characterLevel=1;classes=@('fighter:1');featureCount=1;features=@('armour');featureIdentities=@('aa|1||armour');cavalierLevel=0;hasPet=$false}
$reward = [ordered]@{riderXp=$xp;mainXp=0;money=100;inventory=@('item/2')}
$boundary = @{ command=500;actor='rider';target='target';frame=103 }
$f = [ordered]@{runId=$run;candidate=$req.commit;dll=$req.dllSha256;sourceRun=$src.producerRunId;sourceSha256=$src.manual.sha256
    rider='rider';horse='horse';control='main';initialChallenge=(Grant 1 1 0);controlBefore=$control;controlAfter=$control
    levels=@($levels);controlIdentityBefore=$ordinary;controlIdentityAfter=$ordinary;foe=@{id='target';blueprint='e7aa96d15a45238438ae4cfb476f6bb9';group="KMC.RuntimeHostile.$run";distance=8;durability=0;hostile=$true;noLoot=$true;noXp=$true}
    beforeCombat=$reward;afterCombat=$reward;beforeCommand=$before;afterCommand=$after;command=500;dispatchFrame=99;peakSwift=5.8
    events=@($boundary + @{ actionType='Swift' });debits=@(($boundary + @{kind='swift';writer='06009120';token='0600c3bb';before=0;value=6;after=6}),
        ($boundary + @{kind='resource';token='06001eb1';before=2;amount=1;resource='41793a4d36279bbceeca0b2d0a3eaa6f'}))
    observerErrors=@();weaponObserverErrors=@();markAfterRemoval=$null;cleanup=@{errors=@();targetRemoved=$true;groupRemoved=$true;factionRemoved=$true;memoryRemoved=$true;brainReleased=$true
        sleeplessReleased=$true;aiRestored=$true;pairAiRestored=$true;pauseRestored=$true} }
$sample = ConvertTo-Json -Depth 12 -InputObject @{combatFixture=$f}
Assert-KmcCavalierCombatFixtureEvidence $req (ConvertFrom-Json $sample)
$checks = 1
$alternateWriter=ConvertFrom-Json $sample
$alternateWriter.combatFixture.debits[0].writer='0600838f'
Assert-KmcCavalierCombatFixtureEvidence $req $alternateWriter
$checks++
function MustRefuse([scriptblock]$Case,[string]$Name) {
    try { & $Case | Out-Null } catch { $script:checks++; return }
    throw "Expected refusal for $Name."
}
$mutants = [ordered]@{
    'another source' = {param($x) $x.sourceRun='another'}
    'unbound candidate' = {param($x) $x.dll='other'}
    'same control and owner' = {param($x) $x.control=$x.rider}
    'reused actor as foe' = {param($x) $x.foe.id=$x.horse}
    'level skipped' = {param($x) $x.levels[1].builder.nextLevel=4}
    'other class' = {param($x) $x.levels[2].builder.class='FighterClass'}
    'foreign control feature identity' = {param($x) $x.controlIdentityAfter.featureIdentities[0]='bb|1||armour'}
    'wrong daily maximum' = {param($x) $x.levels[2].challenge.resourceMax=1}
    'unlogged XP' = {param($x) $x.levels[2].xpBefore++}
    'ordinary control gained ability' = {param($x) $x.controlAfter.abilities++}
    'unowned group' = {param($x) $x.foe.group='historical'}
    'XP reward enabled' = {param($x) $x.foe.noXp=$false}
    'temporary target HP' = {param($x) $x.foe.durability=128}
    'illegal native target' = {param($x) $x.beforeCommand.canTarget=$false}
    'paired save menu closed' = {param($x) $x.beforeCommand.saveAllowedInCombat=$false}
    'party outside combat' = {param($x) $x.beforeCommand.combatSaveScope.partyInCombat=$false}
    'rider outside combat' = {param($x) $x.beforeCommand.combatSaveScope.riderInCombat=$false}
    'target outside combat' = {param($x) $x.beforeCommand.combatSaveScope.targetInCombat=$false}
    'paired combat term blocked' = {param($x) $x.beforeCommand.combatSaveScope.pairedCombatBlocksSave=$true}
    'extra isolated entry in combat' = {param($x) $x.beforeCommand.combatSaveScope.entries=2}
    'writable isolated leaf in combat' = {param($x) $x.beforeCommand.combatSaveScope.writableEntries=1}
    'additional load before cast' = {param($x) $x.beforeCommand.combatSaveScope.admittedLoads=2}
    'admitted write before cast' = {param($x) $x.beforeCommand.combatSaveScope.admittedWrites=1}
    'save requested before cast' = {param($x) $x.beforeCommand.combatSaveScope.saveRequests=1}
    'wrong mount state' = {param($x) $x.beforeCommand.onFoot=$false}
    'debit missing' = {param($x) $x.debits=@($x.debits[0])}
    'duplicate swift debit' = {param($x) $x.debits+=@($x.debits[0])}
    'wrong resource type' = {param($x) $x.debits[1].resource='other'}
    'double native spend' = {param($x) $x.debits[1].amount=2}
    'unrelated command' = {param($x) $x.events[0].command=501}
    'unrelated actor' = {param($x) $x.debits[0].actor=$x.horse}
    'stale event' = {param($x) $x.debits[1].frame=2}
    'resource observed but swift setter missed' = {param($x) $x.debits=@($x.debits[1])}
    'cooldown from unrelated writer' = {param($x) $x.debits[0].writer='0600c3bb'}
    'setter failed to write proposed cooldown' = {param($x) $x.debits[0].after=0}
    'cooldown return missing' = {param($x) $x.debits[0].PSObject.Properties.Remove('after')}
    'wrong setter' = {param($x) $x.debits[0].token='other'}
    'double acted event' = {param($x) $x.events+=@($x.events[0])}
    'debit without delivery' = {param($x) $x.afterCommand.markedTarget=$null}
    'refunded resource' = {param($x) $x.afterCommand.resourceLeft=2}
    'observation fault' = {param($x) $x.observerErrors=@('failed')}
    'loot leakage' = {param($x) $x.afterCombat.inventory=@('other')}
    'residual mark' = {param($x) $x.markAfterRemoval='target'}
    'false string accepted as flag' = {param($x) $x.cleanup.factionRemoved='false'}
    'unrestored party AI' = {param($x) $x.cleanup.pairAiRestored=$false}
}
foreach ($name in $mutants.Keys) {
    $copy = ConvertFrom-Json $sample
    & $mutants[$name] $copy.combatFixture
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $req $copy } $name
}
# The original first-run reader required a closed menu. Preserve that verdict on its frozen input.
$oldRequest=@{} + $req
$oldRequest.commit='ed42327e2f8d723dd7fe1d25e7216928eb698d7e'
$oldCold=ConvertFrom-Json $sample
$oldCold.combatFixture.candidate=$oldRequest.commit
$oldCold.combatFixture.debits[0].PSObject.Properties.Remove('writer')
$oldCold.combatFixture.debits[0].PSObject.Properties.Remove('after')
$oldCold.combatFixture.beforeCommand.PSObject.Properties.Remove('combatSaveScope')
$oldCold.combatFixture.beforeCommand.saveAllowedInCombat=$false
Assert-KmcCavalierCombatFixtureEvidence $oldRequest $oldCold
$checks++
$oldCold.combatFixture.beforeCommand.saveAllowedInCombat=$true
MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $oldRequest $oldCold } 'observed open menu on original frozen candidate'
$producer = [pscustomobject]@{commit='0dd0aeef1c36f1365c45e8652aad9ab119386076';dllSha256='f17b756b4acc1693ba3724d1fd2de0155ce9d3ecf8e0b1d52a08238d02abea0f';request=$src}
Assert-KmcCavalierCombatProducer $producer
$checks++
foreach ($key in @('commit','dllSha256')) {
    $original=$producer.$key
    $producer.$key='other'
    MustRefuse { Assert-KmcCavalierCombatProducer $producer } "producer $key"
    $producer.$key=$original
}
foreach ($id in @($run,'cav02-challenge-fixture-02')) {
    if ((Get-KmcCavalierDisplayPlanHash $id $req.scenario $req.commit $req.dllSha256) -cnotmatch '^[0-9a-f]{64}$') { throw 'Declared fixture plan missing.' }
    $checks++
    MustRefuse { Get-KmcCavalierDisplayPlanHash $id 'cavalier-isolated-create' $req.commit $req.dllSha256 } 'fixture mislabelled as foundation'
}
MustRefuse { Get-KmcCavalierDisplayPlanHash 'cav02-foundation-horse-01' $req.scenario $req.commit $req.dllSha256 } 'foundation mislabelled as fixture'
MustRefuse { Get-KmcCavalierDisplayPlanHash 'cav02-challenge-fixture-03' $req.scenario $req.commit $req.dllSha256 } 'undeclared fixture run'
$rulesRun = 'cav02-challenge-rules-01'
$req.runId = $rulesRun
$req.scenario = 'cavalier-challenge-rules'
$rules = ConvertFrom-Json $sample
$rules.combatFixture.runId = $rulesRun
$rules.combatFixture.foe.group = "KMC.RuntimeHostile.$rulesRun"
$rules.combatFixture.foe.durability = 128
$rules.combatFixture | Add-Member NoteProperty bystander @{id='other';group="KMC.RuntimeHostile.$rulesRun-bystander";durability=128;noLoot=$true;noXp=$true}
$rules.combatFixture | Add-Member NoteProperty dailyBeforeSetup (Grant 2 1 0)
$rules.combatFixture | Add-Member NoteProperty dailyAfterSetup (Grant 2 2 0)
$rules.combatFixture | Add-Member NoteProperty restBefore (Grant 2 1 0)
$rules.combatFixture | Add-Member NoteProperty restAfter (Grant 2 2 0)
$rules.combatFixture | Add-Member NoteProperty bystanderRemoved $true
$rules.combatFixture | Add-Member NoteProperty rangedEquipmentRestored $true
$issued=75
$refusals = foreach ($name in @('self','friendly','hidden','canceled','duplicate','replacement')) {
    $marked = $name -cin @('duplicate','replacement')
    if ($name -eq 'duplicate') { $issued=106 }
    $issued+=4
    $subject = switch ($name) { self {'rider'} friendly {'horse'} replacement {'other'} default {'target'} }
    $grant = Grant 2 $(if($marked){1}else{2}) ([int]$marked)
    @{case=$name;actor='rider';target=$subject;command=403;frameIssued=$issued;frameEnded=$issued+2;before=$grant;after=$grant
        canTargetAtIssue=($name -cin @('hidden','canceled'));canTargetAtCheck=($name -ceq 'canceled');visibleAtCheck=($name -cne 'hidden')
        acted=$false;finished=$true;events=@();debits=@();observerErrors=@();swiftBefore=0;swiftAfter=0}
}
$rules.combatFixture | Add-Member NoteProperty refusals @($refusals)
$attackCases = @(
    @('own-melee-mark','rider','target',5,0),@('own-opportunity-mark','rider','target',5,0),
    @('own-melee-bystander','rider','other',0,0),@('own-ranged-mark','rider','target',0,0),
    @('pet-melee-mark','horse','target',0,0),
    @('other-attacker-mark','main','target',0,0),@('mark-attacks-caster','target','rider',0,0),@('bystander-attacks-caster','other','rider',0,-2))
function CompletedOrder($actor,$target,$command,[int]$endFrame) {
    $state=@{idle=$true;hold=$false;standard=4.5;move=1;swift=2;reactions=0}
    @{actor=$actor;target=$target;command=$command;frame=$endFrame;stopped=$true
        before=($state+@{manual=$target;last=$target});after=($state+@{manual=$null;last=$null})}
}
$rollFrame=120
$attacks = foreach ($case in $attackCases) {
    $rollFrame+=10
    $damage = @(); $armor = @()
    if ($case[3]) { $damage = @(@{value=5;source='9fbfdc4497a6bfc289c20381bf90dd31';descriptor='UntypedStackable'}) }
    if ($case[4]) { $armor = @(@{value=-2;source='9fbfdc4497a6bfc289c20381bf90dd31'}) }
    $roll = @{actor=$case[1];target=$case[2];roll=333;weaponRule=334;command=444;frame=$rollFrame;opportunity=($case[0] -eq 'own-opportunity-mark')
        weapon=('a'*32);hit=$false;melee=($case[0] -cne 'own-ranged-mark');ac=19;attackBonus=3;d20=8;damageModifiers=$damage;acBonuses=$armor}
    $attackRow=@{case=$case[0];actor=$case[1];target=$case[2];command=444;acted=$true;onFoot=$true;reactionsBefore=1;reactionsAfter=0;rolls=@($roll)}
    if ($case[0] -cnotin @('own-opportunity-mark','mark-attacks-caster','bystander-attacks-caster')) {
        $attackRow.order=CompletedOrder $case[1] $case[2] 444 ($rollFrame+4)
    }
    $attackRow
}
$rules.combatFixture | Add-Member NoteProperty attacks @($attacks)
$rulesSample = ConvertTo-Json -InputObject $rules -Depth 12
Assert-KmcCavalierCombatFixtureEvidence $req (ConvertFrom-Json $rulesSample)
$checks++
$sameFrame=ConvertFrom-Json $rulesSample
$sameFrame.combatFixture.attacks[1].rolls[0].frame=$sameFrame.combatFixture.attacks[0].order.frame
Assert-KmcCavalierCombatFixtureEvidence $req $sameFrame
$checks++
$ruleMutants = [ordered]@{
    'pre-cast refusal after dispatch'={param($x) $x.refusals[3].frameEnded=101}
    'duplicate before cast ends'={param($x) $x.refusals[4].frameIssued=104}
    'reversed refusals'={param($x) $x.refusals[2].frameIssued=80}
    'strike before Challenge'={param($x) $x.attacks[0].rolls[0].frame=102}
    'strike before replacement refusal ends'={param($x) $x.attacks[0].rolls[0].frame=115}
    'early reaction'={param($x) $x.attacks[1].rolls[0].frame=133}
    'stale ranged attack'={param($x) $x.attacks[3].rolls[0].frame=151}
    'incoming attacks reversed'={param($x) $x.attacks[7].rolls[0].frame=189}
    'missing incoming frame'={param($x) $x.attacks[6].rolls[0].frame=$null}
    'fault alongside valid weapon receipts' = {param($x) $x.weaponObserverErrors=@('getter failed')}
    'wrong rules attempt' = {param($x) $x.runId='cav02-challenge-fixture-01'}
    'no bystander cleanup' = {param($x) $x.bystanderRemoved=$false}
    'refusal after debit' = {param($x) $x.refusals[1].debits=@('spent')}
    'refusal refunded' = {param($x) $x.refusals[1].after.resourceLeft=1}
    'self legally targetable' = {param($x) $x.refusals[0].canTargetAtIssue=$true}
    'always hidden' = {param($x) $x.refusals[2].canTargetAtIssue=$false}
    'duplicate mislabeled' = {param($x) $x.refusals[4].case='replacement'}
    'combat exit refreshes use' = {param($x) $x.restBefore.resourceLeft=2}
    'native rest fails to replenish' = {param($x) $x.restAfter.resourceLeft=1}
    'residual target' = {param($x) $x.attacks[0].order.after.manual='target'}
    'stop on different actor' = {param($x) $x.attacks[0].order.actor='horse'}
    'foreign order' = {param($x) $x.attacks[0].order.before.manual='other'}
    'stopped different command' = {param($x) $x.attacks[0].order.command=2}
    'interrupted new order' = {param($x) $x.attacks[0].order.before.idle=$false}
    'refunded attack' = {param($x) $x.attacks[0].order.after.standard=0}
    'replaced reaction' = {param($x) $x.attacks[2].order.after.reactions=1}
    'no native opportunity' = {param($x) $x.attacks[1].rolls[0].opportunity=$false}
    'reaction refunded' = {param($x) $x.attacks[1].reactionsAfter=1}
    'unrelated roll' = {param($x) $x.attacks[0].rolls[0].command=441}
    'wrong damage' = {param($x) $x.attacks[0].rolls[0].damageModifiers[0].value=4}
    'pet inherits rider damage' = {param($x) $x.attacks[4].rolls[0].damageModifiers=$x.attacks[0].rolls[0].damageModifiers}
    'mark gets attack penalty' = {param($x) $x.attacks[6].rolls[0].acBonuses=$x.attacks[7].rolls[0].acBonuses}
    'ranged weapon replaced by melee' = {param($x) $x.attacks[3].rolls[0].melee=$true}
    'ranged lease not restored' = {param($x) $x.rangedEquipmentRestored=$false}
    'wrong AC source' = {param($x) $x.attacks[7].rolls[0].acBonuses[0].source='other'}
}
foreach ($name in $ruleMutants.Keys) {
    $copy = ConvertFrom-Json $rulesSample
    & $ruleMutants[$name] $copy.combatFixture
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $req $copy } $name
}
$req.runId='cav02-challenge-spent-01'
$req.scenario='cavalier-challenge-spent'
$src.manual.gameId='campaign'; $src.manual.gameName='campaign name'; $src.manual.area='area'
$spentCase=ConvertFrom-Json $sample
$spentCase.combatFixture.runId=$req.runId
$spentCase.combatFixture.foe.group="KMC.RuntimeHostile.$($req.runId)"
$spentCase.combatFixture | Add-Member NoteProperty dailyAfterSetup (Grant 2 2 0)
$cp=@{before=(Grant 2 1 0);after=(Grant 2 1 0);saveAllowed=$true;inCombat=$false;nativeNumber=2;inputSha256=$src.manual.sha256
    requestedFrame=108;completedFrame=120;loads=1;writes=1;callbacks=1;benefits=@()
    owner=@{id='rider';ownedPets=1;classes=@('CavalierClass:5')};pet=@{id='horse';master='rider';blueprint='4016c7db400ab721ff125aef9e65e202'}
    manual=@{fileName='Manual_2_KMC_CAV_SPENT.zks';internalName='KMC_CAV_SPENT';gameId='campaign';gameName='campaign name';area='area';sha256=('c'*64);length=2000}}
$spentCase.combatFixture | Add-Member NoteProperty checkpoint $cp
$spentSample=ConvertTo-Json -Depth 12 $spentCase
Assert-KmcCavalierCombatFixtureEvidence $req (ConvertFrom-Json $spentSample)
$checks++
$alternateWriter=ConvertFrom-Json $spentSample
$alternateWriter.combatFixture.debits[0].writer='0600838f'
Assert-KmcCavalierCombatFixtureEvidence $req $alternateWriter
$checks++
$spentMutants=[ordered]@{
    'checkpoint outside selection'={param($x) $x.runId='cav02-challenge-rules-01'}
    'spent use refreshed by save'={param($x) $x.checkpoint.after.resourceLeft=2}
    'save retains mark'={param($x) $x.checkpoint.before.marks=1}
    'combat save'={param($x) $x.checkpoint.inCombat=$true}
    'duplicate callback'={param($x) $x.checkpoint.callbacks=2}
    'another Manual slot'={param($x) $x.checkpoint.nativeNumber=3}
    'producer overwritten'={param($x) $x.checkpoint.manual.fileName='Manual_1_KMC_CAV.zks'}
    'copied input as output'={param($x) $x.checkpoint.manual.sha256=$x.sourceSha256}
    'unrelated pet'={param($x) $x.checkpoint.pet.master='other'}
}
foreach ($name in $spentMutants.Keys) {
    $copy=ConvertFrom-Json $spentSample
    & $spentMutants[$name] $copy.combatFixture
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $req $copy } $name
}
foreach ($id in @('cav02-challenge-spent-01','cav02-challenge-spent-02')) {
    if ((Get-KmcCavalierDisplayPlanHash $id $req.scenario $req.commit $req.dllSha256) -cnotmatch '^[0-9a-f]{64}$') { throw 'Declared checkpoint plan missing.' }
    $checks++
}
MustRefuse { Get-KmcCavalierDisplayPlanHash 'cav02-challenge-spent-03' $req.scenario $req.commit $req.dllSha256 } 'undeclared checkpoint attempt'
$reloadReq=@{runId='cav02-challenge-reload-01';scenario='cavalier-challenge-reload';cavalierCold=@{
    producerRunId='cav02-challenge-spent-01';mainId=$ordinary.id;ownerId=$cp.owner.id;petId=$cp.pet.id;manual=$cp.manual}}
$reloaded=[ordered]@{owner=$cp.owner;pet=$cp.pet;spentReload=@{challenge=(Grant 2 1 0);inputSha256=$cp.manual.sha256;
    producerRunId=$reloadReq.cavalierCold.producerRunId;nativeMarks=0;sessionMarks=0;control=$ordinary}}
$reloadSample=ConvertTo-Json -Depth 12 $reloaded
$prior=ConvertFrom-Json (ConvertTo-Json -Depth 12 $cp)
$priorControl=ConvertFrom-Json (ConvertTo-Json -Depth 6 $ordinary)
Assert-KmcCavalierSpentReload $reloadReq (ConvertFrom-Json $reloadSample) $prior $priorControl
$checks++
$reloadMutants=[ordered]@{
    'fresh use on load'={param($x) $x.spentReload.challenge.resourceLeft=2}
    'lost second daily slot'={param($x) $x.spentReload.challenge.resourceMax=1}
    'reloaded mark buff'={param($x) $x.spentReload.nativeMarks=1}
    'reloaded session mark'={param($x) $x.spentReload.sessionMarks=1}
    'wrong input digest'={param($x) $x.spentReload.inputSha256='d'*64}
    'wrong producer kind'={param($x) $x.spentReload.producerRunId='cav02-foundation-horse-01'}
    'wrong loaded rider'={param($x) $x.owner.id='other'}
    'lost restored horse'={param($x) $x.pet.master='other'}
    'changed control identity'={param($x) $x.spentReload.control.featureIdentities[0]='other'}
}
foreach ($name in $reloadMutants.Keys) {
    $copy=ConvertFrom-Json $reloadSample
    & $reloadMutants[$name] $copy
    MustRefuse { Assert-KmcCavalierSpentReload $reloadReq $copy $prior $priorControl } $name
}
MustRefuse { Get-KmcCavalierColdSource 'unused' $null 'cav02-foundation-horse-01' $cp.manual.sha256 -SpentCheckpoint } 'wrong checkpoint source kind'
foreach ($id in @('cav02-challenge-reload-01','cav02-challenge-reload-02')) {
    if ((Get-KmcCavalierDisplayPlanHash $id $reloadReq.scenario $req.commit $req.dllSha256) -cnotmatch '^[0-9a-f]{64}$') { throw 'Declared reload plan missing.' }
    $checks++
}
MustRefuse { Get-KmcCavalierDisplayPlanHash 'cav02-challenge-reload-03' $reloadReq.scenario $req.commit $req.dllSha256 } 'undeclared fresh reload'
$req.runId='cav02-challenge-life-01'
$req.scenario='cavalier-challenge-life'
$lifeCase=ConvertFrom-Json $sample
$lifeCase.combatFixture.runId=$req.runId
$lifeCase.combatFixture.foe.blueprint='63276a7a516ffbf4abc8b94d0874200a'
$lifeCase.combatFixture.foe.group="KMC.RuntimeHostile.$($req.runId)"
$lifeCase.combatFixture | Add-Member NoteProperty dailyAfterSetup (Grant 2 2 0)
function LifeState([string]$id,[int]$hp,[bool]$dead,[bool]$conscious,[int]$frame) { @{id=$id;hp=$hp;dead=$dead;conscious=$conscious;frame=$frame;temporaryHp=0} }
function LifeDamage($id,$start,$amount,$frame) { @{source='rider';target=$id;rule=807;amount=$amount;before=@{id=$id;hp=$start;frame=$frame};after=@{id=$id;hp=($start-$amount);frame=$frame}} }
function LifeRefusal($name,$id,$left,[int]$issued) {
    @{case=$name;target=$id;actor='rider';frameIssued=$issued;frameEnded=$issued+2;before=(Grant 2 $left 0);after=(Grant 2 $left 0);available=($left -gt 0);
        canTargetAtCheck=$false;targetCheck=$(if($left){'TargetNotConscious'}else{'None'});
        acted=$false;finished=$true;debits=@();events=@();observerErrors=@();swiftBefore=0;swiftAfter=0}
}
$secondEdge=@{command=901;actor='rider';target='other';frame=160}
$hitRoll=@{command=805;roll=806;actor='rider';target='target';frame=116;hit=$true;melee=$true;opportunity=$false;
    damageModifiers=@(@{source='9fbfdc4497a6bfc289c20381bf90dd31';descriptor='UntypedStackable';value=5})}
$admission=@{hp=10;temporaryHp=0;dead=$false;conscious=$true;pet=$false;hasMaster=$false;immortal=$false;dying=0}
$lifeEvidence=@{
    secondaryMemory=$true
    primaryReady=($admission + @{id='target';blueprint=$lifeCase.combatFixture.foe.blueprint})
    secondaryReady=($admission + @{id='other';blueprint='e7aa96d15a45238438ae4cfb476f6bb9';constitution=16})
    secondary=@{id='other';group="KMC.RuntimeHostile.$($req.runId)-bystander";durability=0;noLoot=$true;noXp=$true};secondaryRemoved=$true
    prepareFirst=(LifeDamage 'target' 10 9 110);prepareUnconscious=(LifeDamage 'other' 10 10 139);markedToUnconscious=(LifeDamage 'other' 10 10 170);laterDamage=(LifeDamage 'other' 0 22 186)
    directDeath=(LifeState 'target' -7 $true $false 120);revived=(LifeState 'target' 10 $false $true 126)
    revival=@{
        before=((LifeState 'target' -7 $true $false 120)+@{registered=$true;destroying=$false})
        resurrections=@((LifeState 'target' 10 $true $false 121))
        returned=((LifeState 'target' 10 $true $false 121)+@{registered=$true;destroying=$false;finallyDead=$false;inGame=$true})
        reactivated=$false;transitions=@((LifeState 'target' 10 $false $true 124)+@{previous='Dead'})
        last=((LifeState 'target' 10 $false $true 126)+@{registered=$true;destroying=$false;finallyDead=$false;inGame=$true;awake=$true;hasView=$true})
        protected=(LifeState 'target' 10 $false $true 127);released=$true;afterAttack=(LifeState 'target' 10 $false $true 138)
    }
    unconsciousBeforeCast=(LifeState 'other' 0 $false $false 140);recovered=(LifeState 'other' 10 $false $true 155)
    unconsciousMarked=(LifeState 'other' 0 $false $false 175);laterDeath=(LifeState 'other' -22 $true $false 190)
    weaponAttempts=@(@{acted=$true;command=805;order=(CompletedOrder 'rider' 'target' 805 119);rolls=@($hitRoll);fatalDamage=8;damageRule=921})
    kills=@(@{attacker='rider';target='target';attributed=$true;roll=806;frame=118})
    closures=@(@{caster='rider';target='target';reason='TargetDead';frame=118},@{caster='rider';target='other';reason='TargetUnconscious';frame=172})
    recoveryAttacks=@(@{case='revived-unmarked';command=888;acted=$true;order=(CompletedOrder 'rider' 'target' 888 137);rolls=@(@{frame=133;actor='rider';target='target';command=888;roll=889;weaponRule=890;hit=$true;melee=$true;opportunity=$false;damageModifiers=@();acBonuses=@()})})
    secondCast=@{command=901;dispatchFrame=158;finishedFrame=164;before=(Grant 2 1 0);after=(Grant 2 0 1);errors=@();
        events=@($secondEdge + @{actionType='Swift'});debits=@(($secondEdge + @{kind='swift';writer='06009120';token='0600c3bb';before=0;value=6;after=6}),
            ($secondEdge + @{kind='resource';token='06001eb1';amount=1;before=1;resource='41793a4d36279bbceeca0b2d0a3eaa6f'}))}
    refusals=@((LifeRefusal 'unconscious' 'other' 1 144),(LifeRefusal 'unaffordable' 'target' 0 192))
    dyingBefore=0;dyingDuring=1;dyingAfter=0;after=(Grant 2 0 0)
}
$lifeEvidence.revival.protected.temporaryHp=128
$lifeCase.combatFixture | Add-Member NoteProperty life $lifeEvidence
$lifeSample=ConvertTo-Json -Depth 14 $lifeCase
Assert-KmcCavalierCombatFixtureEvidence $req (ConvertFrom-Json $lifeSample)
$checks++
# Challenge modifiers are observed at RuleAttackRoll, including on an ordinary miss.
$miss=ConvertFrom-Json $lifeSample
$miss.combatFixture.life.recoveryAttacks[0].rolls[0].hit=$false
Assert-KmcCavalierCombatFixtureEvidence $req $miss
$checks++
$sameFrame=ConvertFrom-Json $lifeSample
$sameFrame.combatFixture.life.weaponAttempts[0].order.frame=120
$sameFrame.combatFixture.life.revived.frame=133
$sameFrame.combatFixture.life.revival.protected.frame=133
Assert-KmcCavalierCombatFixtureEvidence $req $sameFrame
$checks++
$returnedToEncounter=ConvertFrom-Json $lifeSample
$returnedToEncounter.combatFixture.life.revival.returned.inGame=$false
$returnedToEncounter.combatFixture.life.revival.reactivated=$true
Assert-KmcCavalierCombatFixtureEvidence $req $returnedToEncounter
$checks++
$lifeMutants=[ordered]@{
    'different dead actor'={param($x) $x.revival.before.id='other'}
    'no native resurrection callback'={param($x) $x.revival.resurrections=@()}
    'another actor resurrected'={param($x) $x.revival.resurrections[0].id='other'}
    'earlier resurrection'={param($x) $x.revival.resurrections[0].frame=119}
    'resurrection did not heal'={param($x) $x.revival.returned.hp=0}
    'pending destruction'={param($x) $x.revival.returned.destroying=$true}
    'released from state'={param($x) $x.revival.returned.registered=$false}
    'reactivated an active actor'={param($x) $x.revival.reactivated=$true}
    'only a resurrection callback'={param($x) $x.revival.transitions=@()}
    'transition from unconsciousness'={param($x) $x.revival.transitions[0].previous='Unconscious'}
    'returned sleeping'={param($x) $x.revival.last.awake=$false}
    'missing revival view'={param($x) $x.revival.last.hasView=$false}
    'durability before actual revival'={param($x) $x.revival.last.temporaryHp=128}
    'attack before protection'={param($x) $x.revival.protected.frame=135}
    'no protection during control'={param($x) $x.revival.protected.temporaryHp=0}
    'control killed the target'={param($x) $x.revival.afterAttack.dead=$true}
    'lease leaked'={param($x) $x.revival.released=$false}
    'unreleased durability'={param($x) $x.revival.afterAttack.temporaryHp=1}
    'control lease ends before order'={param($x) $x.revival.afterAttack.frame=136}
    'preparation before payment'={param($x) $x.prepareFirst.before.frame=104}
    'premature killing swing'={param($x) $x.prepareFirst.after.frame=117}
    'second target damaged before recovery attack'={param($x) $x.prepareUnconscious.before.frame=132}
    'mark closes before stimulus'={param($x) $x.closures[1].frame=169}
    'later stimulus before unconsciousness'={param($x) $x.laterDamage.before.frame=174}
    'fatal attack before paid cast'={param($x) $x.weaponAttempts[0].rolls[0].frame=103}
    'fatal order after death observation'={param($x) $x.weaponAttempts[0].order.frame=145}
    'early fatal closure'={param($x) $x.closures[0].frame=115}
    'late death callback'={param($x) $x.kills[0].frame=121}
    'revival before death'={param($x) $x.revived.frame=119}
    'attack before revival'={param($x) $x.recoveryAttacks[0].rolls[0].frame=125}
    'unconscious before recovery order closes'={param($x) $x.unconsciousBeforeCast.frame=136}
    'refusal after recovery'={param($x) $x.refusals[0].frameEnded=156}
    'recovery after second cast starts'={param($x) $x.recovered.frame=159}
    'mark closure after unconscious observation'={param($x) $x.closures[1].frame=176}
    'death before unconscious observation'={param($x) $x.laterDeath.frame=173}
    'exhaustion before later death'={param($x) $x.refusals[1].frameIssued=188}
    'dying primary from first attempt'={param($x) $x.primaryReady.dying=1}
    'primary companion substituted'={param($x) $x.primaryReady.blueprint=$x.secondaryReady.blueprint}
    'missing secondary combat memory'={param($x) $x.secondaryMemory=$false}
    'second actor is a pet'={param($x) $x.secondaryReady.pet=$true}
    'immortal primary'={param($x) $x.primaryReady.immortal=$true}
    'changed preparatory balance'={param($x) $x.primaryReady.hp=1}
    'no nonfatal interval'={param($x) $x.secondaryReady.constitution=0}
    'unaccounted original dying flag'={param($x) $x.secondaryReady.dying=1}
    'protected by temporary HP'={param($x) $x.secondary.durability=128}
    'despawn without death'={param($x) $x.directDeath.dead=$false}
    'miss credited as kill'={param($x) $x.weaponAttempts[0].rolls[0].hit=$false}
    'wrong final roll'={param($x) $x.kills[0].roll=310}
    'wrong killer'={param($x) $x.kills[0].attacker='horse'}
    'double counted delayed death'={param($x) $x.kills+=@($x.kills[0])}
    'unconscious classified as death'={param($x) $x.closures[1].reason='TargetDead'}
    'missing revived attack result'={param($x) $x.recoveryAttacks[0].rolls[0].PSObject.Properties.Remove('hit')}
    'untyped revived attack result'={param($x) $x.recoveryAttacks[0].rolls[0].hit='true'}
    'revived attack is ranged'={param($x) $x.recoveryAttacks[0].rolls[0].melee=$false}
    'revived attack is an opportunity'={param($x) $x.recoveryAttacks[0].rolls[0].opportunity=$true}
    'revived foe still gains Challenge damage'={param($x) $x.recoveryAttacks[0].rolls[0].damageModifiers=@(@{value=5})}
    'healed foe still unconscious'={param($x) $x.recovered.conscious=$false}
    'second cast no native spend'={param($x) $x.secondCast.debits=@()}
    'second cast wrong use'={param($x) $x.secondCast.debits[1].before=2}
    'life second cast observed another cooldown returning'={param($x) $x.secondCast.debits[0].after=5}
    'unconscious paid cost'={param($x) $x.refusals[0].debits=@(@{kind='swift'})}
    'unaffordable target independently illegal'={param($x) $x.refusals[1].targetCheck='Friendly'}
    'later death restored use'={param($x) $x.after.resourceLeft=1}
    'dying lease leaked'={param($x) $x.dyingAfter=1}
}
foreach ($name in $lifeMutants.Keys) {
    $copy=ConvertFrom-Json $lifeSample
    & $lifeMutants[$name] $copy.combatFixture.life
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $req $copy } $name
}
foreach ($id in @('cav02-challenge-life-01','cav02-challenge-life-02','cav02-challenge-life-03')) {
    if ((Get-KmcCavalierDisplayPlanHash $id $req.scenario $req.commit $req.dllSha256) -cnotmatch '^[0-9a-f]{64}$') { throw 'Declared life plan missing.' }
    $checks++
}
# Exercise the actual request guard in isolation. Only the no-save combat predicate reads this synthetic request.
$tokens=$null; $parseErrors=$null
$requestAst=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'runtime/Test-RuntimeRequest.ps1'),[ref]$tokens,[ref]$parseErrors)
$guards=@($requestAst.FindAll({param($node)
    $node -is [Management.Automation.Language.IfStatementAst] -and
    $node.Clauses[0].Item1.Extent.Text.Contains('cav02-challenge-life-01')
},$true))
if ($parseErrors.Count -or $guards.Count -ne 1) {throw 'The actual runtime request admission could not be identified.'}
$guard=[scriptblock]::Create('param($request) '+$guards[0].Extent.Text)
$third='cav02-challenge-life-03'
$thirdReq=ConvertFrom-Json (ConvertTo-Json $req -Depth 10)
$thirdReq.runId=$third
$thirdCase=ConvertFrom-Json $lifeSample
$thirdCase.combatFixture.runId=$third
$thirdCase.combatFixture.foe.group="KMC.RuntimeHostile.$third"
$thirdCase.combatFixture.life.secondary.group="KMC.RuntimeHostile.$third-bystander"
& $guard $thirdReq
Assert-KmcCavalierCombatFixtureEvidence $thirdReq $thirdCase
$checks+=2
$plan=Get-KmcCavalierDisplayPlanHash $third $thirdReq.scenario $thirdReq.commit $thirdReq.dllSha256
$prefs=ConvertTo-Json -Compress -InputObject @(
    @{name='Screenmanager Resolution Width_h182942802';kind='DWord';value=1920},
    @{name='Screenmanager Resolution Height_h2627697771';kind='DWord';value=1200},
    @{name='Screenmanager Resolution Use Native_h1405027254';kind='DWord';value=1},
    @{name='Screenmanager Fullscreen mode_h3630240806';kind='DWord';value=1},
    @{name='ScreenResolution_h2617989511';kind='Binary';value='MAA='})
$screen=[pscustomobject]@{pixels='1920x1200';logicalPixels='1536x960';remote=$true}
if ((Get-KmcCavalierDisplayMode $thirdReq $plan $prefs $screen) -cne 'matched') {throw 'Exact third life plan refused.'}
$checks++
foreach ($name in @('fifth','rules','fixture','source','archive')) {
    $bad=ConvertFrom-Json (ConvertTo-Json $thirdReq -Depth 10)
    switch ($name) {
        'fifth' { $bad.runId='cav02-challenge-life-05' }
        'rules' { $bad.scenario='cavalier-challenge-rules' }
        'fixture' { $bad.scenario='cavalier-challenge-fixture' }
        'source' { $bad.cavalierCold.producerRunId='cav02-foundation-horse-02' }
        'archive' { $bad.cavalierCold.manual.sha256='d'*64 }
    }
    MustRefuse { & $guard $bad } "life request $name"
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $bad $thirdCase } "life evidence $name"
    if ($name -cin @('fifth','rules','fixture')) {
        MustRefuse { Get-KmcCavalierDisplayPlanHash $bad.runId $bad.scenario $bad.commit $bad.dllSha256 } "life plan $name"
    }
}
foreach ($field in @('commit','dllSha256')) {
    $bad=ConvertFrom-Json (ConvertTo-Json $thirdReq -Depth 10)
    $bad.$field='d'*$bad.$field.Length
    MustRefuse { Get-KmcCavalierDisplayMode $bad $plan $prefs $screen } "third life plan foreign $field"
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $bad $thirdCase } "third life evidence foreign $field"
}
MustRefuse { Get-KmcCavalierDisplayMode $thirdReq ('0'*64) $prefs $screen } 'mismatched life display plan'
# Run the actual no-save guard, plan matcher and evidence reader against one identity.
function Test-CorrectionAdmission($Request,$Receipt,[string]$Id,[string]$Next) {
    $admitted=ConvertFrom-Json (ConvertTo-Json $Request -Depth 12)
    $admitted.runId=$Id
    & $guard $admitted
    $hash=Get-KmcCavalierDisplayPlanHash $Id $admitted.scenario $admitted.commit $admitted.dllSha256
    if ((Get-KmcCavalierDisplayMode $admitted $hash $prefs $screen) -cne 'matched') {throw "Incorrect plan for $Id"}
    Assert-KmcCavalierCombatFixtureEvidence $admitted $Receipt
    $script:checks+=3
    MustRefuse { Get-KmcCavalierDisplayMode $admitted ('0'*64) $prefs $screen } "$Id altered display plan"
    foreach ($fault in @('next','scenario','commit','dllSha256','source','archive')) {
        $bad=ConvertFrom-Json (ConvertTo-Json $admitted -Depth 12)
        switch ($fault) {
            'next' { $bad.runId=$Next }
            'scenario' { $bad.scenario='cavalier-challenge-rules' }
            'source' { $bad.cavalierCold.producerRunId='cav02-foundation-horse-02' }
            'archive' { $bad.cavalierCold.manual.sha256='e'*64 }
            default { $bad.$fault='d'*$bad.$fault.Length }
        }
        if ($fault -cnotin @('commit','dllSha256')) { MustRefuse { & $guard $bad } "$Id request $fault" }
        if ($fault -cnotin @('source','archive')) {
            MustRefuse { Get-KmcCavalierDisplayMode $bad $hash $prefs $screen } "$Id display $fault"
        }
        # Matching foreign claims on both sides must not bypass the fixed run and source allowlists.
        $copy=ConvertFrom-Json (ConvertTo-Json $Receipt -Depth 24)
        if ($fault -ceq 'next') {
            $copy=ConvertFrom-Json ((ConvertTo-Json $Receipt -Depth 24).Replace($Id,$Next))
            MustRefuse { Get-KmcCavalierDisplayPlanHash $Next $bad.scenario $bad.commit $bad.dllSha256 } "$Id next plan"
        }
        if ($fault -ceq 'source') { $copy.combatFixture.sourceRun=$bad.cavalierCold.producerRunId }
        if ($fault -ceq 'archive') { $copy.combatFixture.sourceSha256=$bad.cavalierCold.manual.sha256 }
        MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $bad $copy } "$Id evidence $fault"
    }
}

$lifeId='cav02-challenge-life-04'
$groupCase=ConvertFrom-Json $lifeSample.Replace($req.runId,$lifeId)
$subject=$groupCase.combatFixture.life
$subject | Add-Member NoteProperty joined ([pscustomobject]@{oldGroupReleased=$true})
$subject | Add-Member NoteProperty sharedGroupCleared $true
$subject | Add-Member NoteProperty primaryMemoryRetained $true
$groupCase.combatFixture.cleanup | Add-Member NoteProperty peerMemoryRemoved $true
foreach ($row in @(@($subject.joined,108,$true),@($subject.primaryReady,109,$true),
    @($subject.revival.before,120,$false),@($subject.revival.returned,121,$false),@($subject.revival.last,126,$true))) {
    $point,$frame,$active=$row
    $point | Add-Member -Force -NotePropertyMembers @{originalRegistered=$true;originalGroupDisposed=$false
        groupFrame=$frame;registeredGroups=1;livingPeer='other';inGame=$active;nativePlaceholder=$false
        groupId=$groupCase.combatFixture.foe.group;originalGroupSize=(1+[int]$active);exactMembership=$true}
}
$subject.revival.reactivated=$true
Test-CorrectionAdmission $req $groupCase $lifeId 'cav02-challenge-life-05'
$groupRequest=ConvertFrom-Json (ConvertTo-Json $req -Depth 12)
$groupRequest.runId=$lifeId
$attached=ConvertFrom-Json (ConvertTo-Json $groupCase -Depth 16)
$rev=$attached.combatFixture.life.revival
foreach ($point in @($rev.before,$rev.returned)) {
    $point | Add-Member -Force -NotePropertyMembers @{inGame=$true;awake=$true;hasView=$true;originalGroupSize=2;frame=120;groupFrame=120}
}
$rev.before | Add-Member -Force NoteProperty finallyDead $true
$rev.resurrections[0].frame=120
$rev.reactivated=$false
Assert-KmcCavalierCombatFixtureEvidence $groupRequest $attached
foreach ($change in @({param($v) $v.before.originalGroupSize=1},{param($v) $v.before.finallyDead=$false},
    {param($v) $v.returned.groupFrame=121;$v.returned.frame=121},{param($v) $v.before.nativePlaceholder=$true},
    {param($v) $v.returned.inGame=$false;$v.returned.originalGroupSize=1;$v.reactivated=$true})) {
    $changed=ConvertFrom-Json (ConvertTo-Json $attached -Depth 16)
    & $change $changed.combatFixture.life.revival
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $groupRequest $changed } 'inconsistent attached revival'
}
$failedPeer=ConvertFrom-Json (ConvertTo-Json $groupCase -Depth 16)
$failedPeer.combatFixture.cleanup.peerMemoryRemoved=$false
MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $groupRequest $failedPeer } 'peer memory not released'
$groupMutants=[ordered]@{
    'old group retained'={param($x) $x.joined.oldGroupReleased=$false}
    'stale registration'={param($x) $x.primaryReady.groupFrame=122}
    'living peer changed'={param($x) $x.revival.before.livingPeer='foreign'}
    'original group disposed'={param($x) $x.revival.before.originalGroupDisposed=$true}
    'duplicate registration'={param($x) $x.revival.before.registeredGroups=2}
    'replacement group'={param($x) $x.revival.returned.originalRegistered=$false}
    'detached subject still in group'={param($x) $x.revival.before.originalGroupSize=2}
    'foreign member'={param($x) $x.revival.last.exactMembership=$false}
    'fake return'={param($x) $x.revival.last.nativePlaceholder=$true}
    'primary memory lost'={param($x) $x.primaryMemoryRetained=$false}
    'peer not removed'={param($x) $x.sharedGroupCleared=$false}
}
foreach ($name in $groupMutants.Keys) {
    $copy=ConvertFrom-Json (ConvertTo-Json $groupCase -Depth 16)
    & $groupMutants[$name] $copy.combatFixture.life
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $groupRequest $copy } $name
}

function New-IndependentCast($Actor,$Target,[int]$Uses,[int]$Id,[int]$Marks=1) {
    $edge=@{actor=$Actor;target=$Target;command=$Id;frame=$Id+1}
    return @{command=$Id;dispatchFrame=$Id;finishedFrame=$Id+2;events=@($edge+@{actionType='Swift'});errors=@()
        before=(Grant 4 $Uses $Marks);after=(Grant 4 ($Uses-1) ($Marks+1));debits=@(
            ($edge+@{kind='swift';writer='06009120';token='0600c3bb';before=0;value=6;after=6}),
            ($edge+@{kind='resource';token='06001eb1';resource='41793a4d36279bbceeca0b2d0a3eaa6f';before=$Uses;amount=1}))}
}
foreach ($goal in @(11,12)) {
    $req.runId="cav02-demanding-l$goal-01"
    $req.scenario=if ($goal -eq 11) { 'cavalier-demanding-eleven' } else { 'cavalier-demanding-twelve' }
    $highCase=ConvertFrom-Json $sample
    $hf=$highCase.combatFixture
    $hf.runId=$req.runId; $hf.foe.group="KMC.RuntimeHostile.$($req.runId)"; $hf.foe.durability=4096
    $hpXp=0
    $hf.levels=@(foreach ($n in 2..$goal) {
        $start=$hpXp; $hpXp+=100*$n; $pool=1+[int][Math]::Floor(($n-1)/3)
        @{level=$n;classLevel=$n;xpBefore=$start;threshold=$hpXp;xpAfter=$hpXp;rate=100;demanding=($n -ge 12)
            builder=@{nextLevel=$n;mode='LevelUp';class='CavalierClass'};challenge=(Grant $pool $pool 0)}
    })
    $hf.beforeCombat.riderXp=$hpXp; $hf.afterCombat.riderXp=$hpXp
    $hf.beforeCommand.resourceMax=4; $hf.beforeCommand.resourceLeft=4
    $hf.afterCommand.resourceMax=4; $hf.afterCommand.resourceLeft=3
    $hf.debits[1].before=4
    $mark='70ed298ac35cf7ea1aab9a0f9a3d4816'
    $inRange=$goal -eq 12
    $rollFrame=590
    $cases=@(foreach ($name in @('own-mark','near-ordinary','near-pet','distant-pet','reengage-own','reengaged-pet','incapacitated-pet','recovered-pet')) {
        $rollFrame+=10
        $own=$name -cin @('own-mark','reengage-own')
        $actor=if ($own){'rider'}elseif($name -ceq 'near-ordinary'){'main'}else{'horse'}
        $awake=$name -cne 'incapacitated-pet'; $near=$name -cne 'distant-pet'
        $condition=@{id='rider';markedTarget='target';level=$goal;demanding=$inRange;conscious=$awake;capabilityKnown=$true;canAttack=$awake;engaged=$near;enemy=$true;distance=1.3}
        $mods=@(); $ac=@()
        if ($own) { $mods=@(@{value=$goal;source='9fbfdc4497a6bfc289c20381bf90dd31';descriptor='UntypedStackable'}) }
        if (!$own -and $inRange -and $awake -and $near) { $ac=@(@{value=-2;source=$mark;caster='rider'}) }
        @{case=$name;actor=$actor;target='target';onFoot=$true;acted=$true;command=809;order=(CompletedOrder $actor 'target' 809 ($rollFrame+4));rolls=@(@{frame=$rollFrame;actor=$actor;target='target';command=809;
            roll=810;weaponRule=811;armorRule=812;sourceThreat=@($condition);acBonuses=$ac;damageModifiers=$mods})}
    })
    $hf | Add-Member NoteProperty threshold @{level=$goal;demanding=$inRange;markBlueprint=$mark;source='rider';target='target';attacks=$cases;
        move=@{finished=$true;engaged=$false;actor='rider';command=817;displacement=7.7};difficulty=1;damage=15;deathThreshold=36;
        beforeDamage=@{frame=655;id='rider';conscious=$true};incapacitated=@{frame=657;id='rider';conscious=$false;dead=$false;damage=16};recovered=@{frame=667;id='rider';conscious=$true;dead=$false}}
    if ($goal -eq 11) {
        $hf.threshold.spentSwift=@{actor='rider';target='target';command=576;bound=$true;finished=$true;acted=$false
            nativeCooldown=$true;interruptAtIssue=$true;available=$true;canTarget=$true;visible=$true;issuedFrame=106;finishedFrame=108
            before=(Grant 4 3 0);after=(Grant 4 3 0);swiftBefore=5.3;swiftAfter=5.1;events=@();debits=@();observerErrors=@()
            secondCast=(New-IndependentCast 'rider' 'target' 3 579 0)}
    }
    $highSample=ConvertTo-Json -Depth 14 $highCase
    Assert-KmcCavalierCombatFixtureEvidence $req (ConvertFrom-Json $highSample)
    $checks++
    $thresholdMutants=[ordered]@{
        'pre-cast threshold attack'={param($x) $x.threshold.attacks[0].rolls[0].frame=104}
        'threshold order still open'={param($x) $x.threshold.attacks[1].order.frame=621}
        'damage before re-engaged attack ends'={param($x) $x.threshold.beforeDamage.frame=653}
        'attack before incapacitation'={param($x) $x.threshold.attacks[6].rolls[0].frame=656}
        'recovery before disabled attack ends'={param($x) $x.threshold.recovered.frame=663}
        'attack before recovery'={param($x) $x.threshold.attacks[7].rolls[0].frame=666}
        'early Demanding level'={param($x) $x.levels[9].demanding=$true}
        'wrong high daily budget'={param($x) $x.beforeCommand.resourceMax=2}
        'foreign AC event'={param($x) $x.threshold.attacks[1].rolls[0].actor='other'}
        'own attack takes penalty'={param($x) $x.threshold.attacks[0].rolls[0].acBonuses=@(@{value=-2;source=$mark;caster='rider'})}
        'lost reach still engaged'={param($x) $x.threshold.attacks[3].rolls[0].sourceThreat[0].engaged=$true}
        'incapacitated source still conscious'={param($x) $x.threshold.attacks[6].rolls[0].sourceThreat[0].conscious=$true}
        'no actual movement'={param($x) $x.threshold.move.displacement=0}
        'mark lost on recovery'={param($x) $x.threshold.attacks[7].rolls[0].sourceThreat[0].markedTarget='other'}
    }
    if ($goal -eq 11) { $thresholdMutants['early pet penalty']={param($x) $x.threshold.attacks[2].rolls[0].acBonuses=@(@{value=-2;source=$mark;caster='rider'})} }
    else { $thresholdMutants['penalty from wrong caster']={param($x) $x.threshold.attacks[2].rolls[0].acBonuses[0].caster='main'} }
    if ($goal -eq 11) {
        $thresholdMutants += [ordered]@{
            'no unavailable-swift observation'={param($x) $x.threshold.spentSwift=$null}
            'illegal target at refusal'={param($x) $x.threshold.spentSwift.canTarget=$false}
            'unavailable daily use'={param($x) $x.threshold.spentSwift.available=$false}
            'interruption predicate admitted'={param($x) $x.threshold.spentSwift.interruptAtIssue=$false}
            'native command ready'={param($x) $x.threshold.spentSwift.nativeCooldown=$false}
            'swift had already recovered'={param($x) $x.threshold.spentSwift.swiftAfter=0}
            'cooldown was increased'={param($x) $x.threshold.spentSwift.swiftAfter=5.6}
            'cooldown from another spend'={param($x) $x.threshold.spentSwift.swiftBefore=8}
            'refused command acted'={param($x) $x.threshold.spentSwift.events=@($x.events[0])}
            'refused command incurred debit'={param($x) $x.threshold.spentSwift.debits=@($x.debits[0])}
            'refused command consumed use'={param($x) $x.threshold.spentSwift.after.resourceLeft=2}
            'old mark still present'={param($x) $x.threshold.spentSwift.before.marks=1}
            'stale attack after swift refusal'={param($x) $x.threshold.attacks[0].rolls[0].frame=120}
            'swing during replacement cast'={param($x) $x.threshold.attacks[0].rolls[0].frame=580}
            'refusal predates paid cast'={param($x) $x.threshold.spentSwift.issuedFrame=101}
            'retry used refused command'={param($x) $x.threshold.spentSwift.secondCast.command=$x.threshold.spentSwift.command}
            'retry did not pay'={param($x) $x.threshold.spentSwift.secondCast.debits=@()}
            'retry on different target'={param($x) $x.threshold.spentSwift.secondCast.events[0].target='bystander'}
        }
    }
    foreach ($name in $thresholdMutants.Keys) {
        $copy=ConvertFrom-Json $highSample
        & $thresholdMutants[$name] $copy.combatFixture
        MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $req $copy } "$goal $name"
    }
    if ((Get-KmcCavalierDisplayPlanHash $req.runId $req.scenario $req.commit $req.dllSha256) -cnotmatch '^[0-9a-f]{64}$') { throw 'Missing threshold plan.' }
    $checks++
    MustRefuse { Get-KmcCavalierDisplayPlanHash "cav02-demanding-l$goal-03" $req.scenario $req.commit $req.dllSha256 } 'undeclared threshold attempt'
}
$req.runId='cav02-demanding-overlap-02'
$req.scenario='cavalier-demanding-overlap'
$overlapSample=ConvertFrom-Json $highSample
$hf=$overlapSample.combatFixture
$hf.PSObject.Properties.Remove('threshold')
$hf.runId=$req.runId
$hf.foe.group="KMC.RuntimeHostile.$($req.runId)"
$rollFrame=910
$cases=@(foreach ($inputRow in @(
    @('a-alone-own','rider',12,$null),@('a-alone-b-ranged','other-rider',0,'rider'),@('a-alone-pet','horse',0,'rider'),@('a-alone-ordinary','main',0,'rider'),
    @('both-b','other-rider',12,'rider'),@('both-a','rider',12,'other-rider'),@('both-ordinary','main',0,'other-rider'),
    @('b-remains-own','other-rider',12,$null),@('b-remains-a','rider',0,'other-rider'),@('b-remains-pet','horse',0,'other-rider'))) {
    $name,$actor,$ownDamage,$penaltyCaster=$inputRow
    if ($name -ceq 'b-remains-own') { $rollFrame=1010 }
    $rollFrame+=10
    $condition=@{level=12;demanding=$true;conscious=$true;capabilityKnown=$true;canAttack=$true;enemy=$true;distance=2.0}
    $aMark=if ($name.StartsWith('b-remains-')) { 'other-foe' } else { 'target' }
    $sourceThreat=@(($condition+@{id='rider';engaged=$true;markedTarget=$aMark}),
        ($condition+@{id='other-rider';engaged=!$name.StartsWith('a-alone-');markedTarget='target'}))
    $damage=@(); $ac=@()
    if ($ownDamage) { $damage=@(@{value=$ownDamage;source='9fbfdc4497a6bfc289c20381bf90dd31';descriptor='UntypedStackable'}) }
    if ($penaltyCaster) { $ac=@(@{value=-2;source=$mark;caster=$penaltyCaster}) }
    @{case=$name;actor=$actor;target='target';onFoot=$true;acted=$true;command=994;order=(CompletedOrder $actor 'target' 994 ($rollFrame+4))
        rolls=@(@{frame=$rollFrame;actor=$actor;target='target';command=994;roll=995;weaponRule=996;armorRule=997;opportunity=$false;melee=($name -cne 'a-alone-b-ranged');
            sourceThreat=$sourceThreat;sourceThreatStatus='observed';damageModifiers=$damage;acBonuses=$ac})}
})
$native=@{installed=$true;complete=$true;originalPetRemoved=$true;petUpdatePending=$false;moneyCreditPending=$false;errors=@();originalPetId='other-horse';reboundPetId=$null
    nativeRespecEntries=1;nativeRespecExits=1;nativePreviewEntries=1;nativeFinishEntries=1;nativeFinishExits=1;nativeAdvanceCalls=1;nativeRebinds=1
    nativeStartingGoldCredits=1;nativeMoneyCredits=1;diagnosticMoneyWrites=0;diagnosticXpWrites=0;diagnosticRestCalls=0;diagnosticTimeAdvances=0
    initialMoney=2300;nativeCost=1000;nativeStartingGold=400;nativeScrollRefund=0;expectedRestCount=4;observedRestEntries=4;observedRestExits=4}
$events=@('native-respec-selector-opened','native-respec-target-selected','native-respec-preview-opened') | ForEach-Object { @{kind=$_;actorId='other-rider'} }
$hf | Add-Member NoteProperty overlap @{
    b='other-rider';bHorse='other-horse';publishedExact=$true;withdrawnExact=$true;autoLevelRestored=$true;otherRemoved=$true;bEquipmentRestored=$true
    other=@{id='other-foe';group="KMC.RuntimeHostile.$($req.runId)-bystander";noXp=$true;noLoot=$true;durability=4096}
    bAtHire=@{id='other-rider';classes=@('CavalierClass:1');characterLevel=1;rank=1;ownedPets=1;pet=@{id='other-horse';master='other-rider';blueprint='4016c7db400ab721ff125aef9e65e202'}}
    hireLevels=@(@{class='CavalierClass';nextLevel=1;mode='CharGen'});bLevels=$hf.levels;bBeforeCombat=(Grant 4 4 0)
    secondCast=(New-IndependentCast 'other-rider' 'target' 4 910)
    marks=@{a='rider';b='other-rider';target='target';count=2;aBuff=62;bBuff=64};remainingBuff=64
    separate=@{secondCast=(New-IndependentCast 'rider' 'other-foe' 3 1010);aTarget='other-foe';bTarget='target'};attacks=$cases
    respec=@{b='other-rider';previousPet='other-horse';beforeA=(Grant 4 2 0);beforeB=(Grant 4 3 0);afterA=(Grant 4 4 0);afterB=$control
        levels=@(foreach ($n in 1..12) { @{nextLevel=$n;class='FighterClass';mode=$(if ($n -eq 1){'Respec'}else{'LevelUp'})} })
        previewFrame=1123;commitFrame=1124
        firstCommit=@{frame=1124;more=$true;subscribed=$true;original=$true;preview=$false;level=1;uses=3;money=1700;native=$native}
        cost=1000;moneyBefore=2300;moneyAfter=1700;respecsBefore=2;respecsAfter=3;native=@{nativeRespec=$native;events=@($events)}
        fighterLevel=12;cavalierLevel=0;hasPet=$false;demanding=$false;resourceOwned=$false
        multiclass=@{rider='rider';xpBefore=$hpXp;threshold=$hpXp+1300;xpAfter=$hpXp+1300;builder=@{class='FighterClass';mode='LevelUp';nextLevel=13}
            level=13;cavalierLevel=12;fighterLevel=1;challenge=(Grant 4 4 0)}}}
$serializedOverlap=ConvertTo-Json -Depth 18 $overlapSample
Assert-KmcCavalierCombatFixtureEvidence $req (ConvertFrom-Json $serializedOverlap)
$checks++
$overlapMutants=[ordered]@{
    'retrain before final attack'={param($x) $x.overlap.respec.previewFrame=1005}
    'same callback commit'={param($x) $x.overlap.respec.previewFrame=1124}
    'missing first commit'={param($x) $x.overlap.respec.PSObject.Properties.Remove('firstCommit')}
    'wrong original'={param($x) $x.overlap.respec.firstCommit.original=$false}
    'wrong initial use'={param($x) $x.overlap.respec.firstCommit.uses=2}
    'first level skipped'={param($x) $x.overlap.respec.firstCommit.level=2}
    'preview still bound'={param($x) $x.overlap.respec.firstCommit.preview=$true}
    'unsubscribed builder'={param($x) $x.overlap.respec.firstCommit.subscribed=$false}
    'initial rebind missing'={param($x) $x.overlap.respec.firstCommit.native.nativeRebinds=0}
    'first commit observer fault'={param($x) $x.overlap.respec.firstCommit.native.errors=@('bad credit')}
    'wrong initial pet'={param($x) $x.overlap.respec.firstCommit.native.originalPetId='horse'}
    'mismatched rest count'={param($x) $x.overlap.respec.firstCommit.native.observedRestExits=3}
    'stale first money'={param($x) $x.overlap.respec.firstCommit.money=2300}
    'incomplete respec'={param($x) $x.overlap.respec|Add-Member NoteProperty incompleteNative @{}}
    'B paid before A finished'={param($x) $x.overlap.secondCast.dispatchFrame=104}
    'attack before both marks'={param($x) $x.overlap.attacks[0].rolls[0].frame=911}
    'threat phases reversed'={param($x) $x.overlap.attacks[4].rolls[0].frame=951}
    'overlap order ends during retarget'={param($x) $x.overlap.attacks[6].order.frame=1011}
    'attack before separate mark'={param($x) $x.overlap.attacks[7].rolls[0].frame=1011}
    'separated samples reverse'={param($x) $x.overlap.attacks[9].rolls[0].frame=1029}
    'selection changed'={param($x) $x.runId='cav02-demanding-l12-01'}
    'second publication not withdrawn'={param($x) $x.overlap.withdrawnExact=$false}
    'first Horse masquerades as second Horse'={param($x) $x.overlap.bHorse='horse'}
    'second native hire skipped level'={param($x) $x.overlap.bLevels[4].builder.nextLevel=8}
    'second owner linked to first Horse'={param($x) $x.overlap.bAtHire.pet.master='rider'}
    'same mark instance twice'={param($x) $x.overlap.marks.bBuff=62}
    'survivor removed instead'={param($x) $x.overlap.remainingBuff=62}
    'borrowed daily debit'={param($x) $x.overlap.secondCast.debits[1].actor='rider'}
    'two casts with same target after separation'={param($x) $x.overlap.separate.aTarget='target'}
    'wrong distinct target at the AC event'={param($x) $x.overlap.attacks[9].rolls[0].sourceThreat[0].markedTarget='arbitrary'}
    'B already threatened during ranged control'={param($x) $x.overlap.attacks[1].rolls[0].sourceThreat[1].engaged=$true}
    'native ranged control claimed as melee'={param($x) $x.overlap.attacks[1].rolls[0].melee=$true}
    'own buff penalizes B'={param($x) $x.overlap.attacks[4].rolls[0].acBonuses[0].caster='other-rider'}
    'both modifiers stack'={param($x) $x.overlap.attacks[6].rolls[0].acBonuses+=@($x.overlap.attacks[6].rolls[0].acBonuses[0])}
    'stale Challenge damage on old mark'={param($x) $x.overlap.attacks[8].rolls[0].damageModifiers=@($x.overlap.attacks[7].rolls[0].damageModifiers[0])}
    'typed remaining penalty lost'={param($x) $x.overlap.attacks[9].rolls[0].acBonuses=@()}
    'respec charged twice'={param($x) $x.overlap.respec.moneyAfter=700}
    'respec did not observe rest'={param($x) $x.overlap.respec.native.nativeRespec.observedRestEntries=3}
    'respec selected the wrong actor'={param($x) $x.overlap.respec.native.events[1].actorId='rider'}
    'respec leaves granted resource'={param($x) $x.overlap.respec.resourceOwned=$true}
    'trainer failed to restore fourth use'={param($x) $x.overlap.respec.afterA.resourceLeft=3}
    'Fighter level spent restored use'={param($x) $x.overlap.respec.multiclass.challenge.resourceLeft=3}
    'grants Cavalier thirteen at character thirteen'={param($x) $x.overlap.respec.multiclass.challenge.resourceMax=5}
}
foreach ($name in $overlapMutants.Keys) {
    $copy=ConvertFrom-Json $serializedOverlap
    & $overlapMutants[$name] $copy.combatFixture
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $req $copy } $name
}
foreach ($id in @('cav02-demanding-overlap-01','cav02-demanding-overlap-02')) {
    if ((Get-KmcCavalierDisplayPlanHash $id $req.scenario $req.commit $req.dllSha256) -cnotmatch '^[0-9a-f]{64}$') { throw 'Missing overlap display plan.' }
    $checks++
}
$overlapId='cav02-demanding-overlap-03'
$updatedOverlap=$serializedOverlap.Replace($req.runId,$overlapId)
Test-CorrectionAdmission $req (ConvertFrom-Json $updatedOverlap) $overlapId 'cav02-demanding-overlap-05'
$updatedReq=ConvertFrom-Json (ConvertTo-Json $req -Depth 12)
$updatedReq.runId=$overlapId
$filtered=ConvertFrom-Json $updatedOverlap
$filtered.combatFixture.overlap.attacks[3].rolls[0].sourceThreatStatus='different-rejected-ac-reference'
MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $updatedReq $filtered } 'filtered armor callback'
foreach ($name in $overlapMutants.Keys) {
    $copy=ConvertFrom-Json $updatedOverlap
    & $overlapMutants[$name] $copy.combatFixture
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $updatedReq $copy } "$overlapId $name"
}
$refundId='cav02-demanding-overlap-04'
$refundCase=ConvertFrom-Json $updatedOverlap.Replace($overlapId,$refundId)
$trainer=$refundCase.combatFixture.overlap.respec
$trainer.moneyAfter=1300
$trainer.firstCommit.money=1300
foreach ($probe in @($trainer.firstCommit.native,$trainer.native.nativeRespec)) {
    $probe.nativeStartingGoldCredits=0
    $probe.nativeStartingGold=0
    $probe | Add-Member -NotePropertyMembers @{directRefund=$true;moneyCallsObserved=1
        moneyCallBoundaries=@(@{frame=1124;amount=0;callbackRefund=0;moneyBefore=2300;callers=@(
            'MonoMod.Utils.DynamicMethodDefinition.Kingmaker.Player.GainMoney_Patch3',
            'MonoMod.Utils.DynamicMethodDefinition.Kingmaker.Player+c__DisplayClass171_0.<RespecCompanion>b__0_Patch1')})
        events=@(@{kind='native-respec-preview';actorId='other-rider';nativeCallbackToken='0600A3B0';frame=1123},
            @{kind='native-respec-refund-credit';actorId='other-rider';frame=1124;amount=0;moneyBefore=2300;moneyAfter=2300})}
}
Test-CorrectionAdmission $req $refundCase $refundId 'cav02-demanding-overlap-05'
$updatedReq.runId=$refundId
$refundMutants=[ordered]@{
    'foreign refund caller'={param($x) $x.overlap.respec.firstCommit.native.moneyCallBoundaries[0].callers[1]='other'}
    'different refund'={param($x) $x.overlap.respec.native.nativeRespec.moneyCallBoundaries[0].callbackRefund=1}
    'wrong refund actor'={param($x) $x.overlap.respec.firstCommit.native.events[1].actorId='rider'}
    'unexpected gold'={param($x) $x.overlap.respec.native.nativeRespec.nativeStartingGoldCredits=1}
    'duplicate credit'={param($x) $x.overlap.respec.firstCommit.native.moneyCallsObserved=2}
    'different native callback'={param($x) $x.overlap.respec.firstCommit.native.events[0].nativeCallbackToken='0600A3B1'}
    'unresolved AC'={param($x) $x.overlap.attacks[3].rolls[0].sourceThreatStatus='miss'}
}
$refundSample=ConvertTo-Json $refundCase -Depth 20
foreach ($group in @($overlapMutants,$refundMutants)) {
    foreach ($name in $group.Keys) {
        $copy=ConvertFrom-Json $refundSample
        & $group[$name] $copy.combatFixture
        MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $updatedReq $copy } "$refundId $name"
    }
}
$legacy=ConvertFrom-Json $serializedOverlap.Replace($req.runId,'cav02-demanding-overlap-01')
$legacy.combatFixture.overlap.respec.PSObject.Properties.Remove('firstCommit')
$updatedReq.runId=$legacy.combatFixture.runId
Assert-KmcCavalierCombatFixtureEvidence $updatedReq $legacy
$checks++
MustRefuse { Get-KmcCavalierDisplayPlanHash 'cav02-demanding-l12-01' $req.scenario $req.commit $req.dllSha256 } 'single-caster selection used for overlap'
$req.runId='cav02-challenge-mounted-01'
$req.scenario='cavalier-challenge-mounted'
$mountedSample=ConvertFrom-Json $sample
$mf=$mountedSample.combatFixture
$mf.runId=$req.runId; $mf.foe.group="KMC.RuntimeHostile.$($req.runId)"; $mf.foe.durability=128
$mf.beforeCommand.onFoot=$false
$pair=@{id='01234567-89ab-cdef-9876-543210abcdef';rider='rider';horse='horse';riderKey='rider';horseKey='horse';generation=31;state='Mounted'}
$rollFrame=106
$mountedRows=@(foreach ($expected in @(@('rider-mark','rider','target','RiderMelee',5,0),
    @('horse-mark','horse','target','MountPrimaryNatural',0,0),@('rider-other','rider','other','RiderMelee',0,0),
    @('horse-other','horse','other','MountPrimaryNatural',0,0),
    @('mark-rider','target','rider','',0,0),@('other-rider','other','rider','',0,-2))) {
    $name,$actor,$target,$action,$damage,$armor=$expected
    $rollFrame+=3
    $dm=@(); $ac=@()
    if ($damage) { $dm=@(@{value=$damage;source='9fbfdc4497a6bfc289c20381bf90dd31';descriptor='UntypedStackable'}) }
    if ($armor) { $ac=@(@{value=$armor;source='9fbfdc4497a6bfc289c20381bf90dd31'}) }
    $roll=@{actor=$actor;target=$target;weapon=('e'*32);weaponRule=$rollFrame+10;armorRule=$rollFrame+20;frame=$rollFrame;d20=12;
        hit=$true;command=$rollFrame+30;roll=$rollFrame+40;melee=$true;opportunity=$false;mountedPair=$pair;damageModifiers=$dm;acBonuses=$ac}
    $row=@{case=$name;actor=$actor;target=$target;onFoot=$false;acted=$true;command=$roll.command;rolls=@($roll)}
    if ($action) { $row+=@{action=$action;lastRoll=$roll.roll} }
    $row
})
function OrderCounts($n) { @{orders=$n;rider=$n;horse=$n;duplicates=0} }
$mf | Add-Member NoteProperty mounted @{
    unsettledShell=$false;unsettledTransition=$false;retiredHelpers=$false
    markedOrder=@{principal='rider';target='target';clickFrame=108;stopFrame=112;settledFrame=113;before=(OrderCounts 0);after=(OrderCounts 1)}
    otherOrder=@{principal='rider';target='other';clickFrame=114;stopFrame=118;settledFrame=119;before=(OrderCounts 1);after=(OrderCounts 2)}
    mountAbility='f053faad986631688defa003cd7bda0e';dismountAbility='3af2b81f4d72bbb30501fa730fcdf36e';challengeAbility='baafaf605cf7ae6d09d4f054690406c5'
    selectionBefore=@('main');selectionAfter=@('main');atMount=$pair;atCast=$pair;atDelivery=$pair;beforeDismount=$pair;castCommand=500
    mountFrame=30;mountedFrame=40;dismountFrame=150;dismountedFrame=160;dismounted=$true;attacks=$mountedRows;otherRemoved=$true
    other=@{id='other';group="KMC.RuntimeHostile.$($req.runId)-bystander";noXp=$true;noLoot=$true;durability=128}}
function MountedCounters([int]$Count) { @{requests=$Count;accepted=$Count;shells=$Count;bindings=$Count;refused=0;rejected=0} }
$mf.mounted.controlsBeforeMount = MountedCounters 0
$mf.mounted.controlsAfterMount = MountedCounters 1
$mf.mounted.controlsBeforeDismount = MountedCounters 1
$mf.mounted.controlsAfterDismount = MountedCounters 2
$mf.mounted.controlEvents = @(foreach ($i in 0..3) {
    $mount = $i -lt 2
    $delivery = $i % 2 -eq 1
    @{sequence=$i+1;activation=$(if ($mount) { 2 } else { 4 });caster='rider'
        kind=$(if ($mount) { 'MountCompanion' } else { 'Dismount' });target=$(if ($mount) { 'horse' } else { 'rider' })
        frame=$(if ($mount) { 30+$i } else { 150+$i });phase=$(if ($delivery) { 'DispatchCompleted' } else { 'CastRequested' })
        ability=$(if ($mount) { $mf.mounted.mountAbility } else { $mf.mounted.dismountAbility });accepted=$(if ($delivery) { $true } else { $null }) }
})
$serializedMounted=ConvertTo-Json -Depth 14 $mountedSample
$stampTime=[datetime]'2026-12-16T22:56:13Z'
# No minimum session age (owner, 17 December 2026): a transition at the moment of reading is accepted.
$stableAt=$stampTime
$stamp=Get-KmcStrikeStableStamp 2 17440 $stampTime $stableAt
if (!$stamp -or $stamp -ceq (Get-KmcStrikeStableStamp 2 17441 $stampTime $stableAt) -or
    $stamp -ceq (Get-KmcStrikeStableStamp 3 17440 $stampTime $stableAt) -or
    (Get-KmcStrikeSession 'cav02-strike-save-03') -or
    ((Get-KmcStrikeAttempts Stable) -join ',') -cne 'cav02-strike-ranger-06,cav02-strike-ranger-07,cav02-strike-ranger-08,cav08-strike-ranger-01,cav02-strike-save-04,cav02-strike-save-05,cav02-strike-save-06,cav02-strike-cold-04,cav02-strike-cold-05,cav02-strike-cold-06,cav08-strike-low-01,cav08-strike-low-02,cav08-strike-stop-01,cav08-strike-stop-02' -or
    ((Get-KmcSprint03StableAttempts) -join ',') -cne 'cav03-tactician-share-01,cav03-tactician-share-02,cav03-tactician-share-03,cav03-tactician-share-04,cav03-tactician-swift-01,cav03-tactician-swift-02,cav03-tactician-life-01,cav03-tactician-life-02,cav08-tactician-life-01,cav08-tactician-life-02,cav08-tactician-life-03,cav08-tactician-life-04,cav03-tactician-combat-01,cav03-tactician-combat-02,cav03-banner-aura-01,cav03-banner-aura-02,cav08-banner-aura-01,cav08-banner-aura-02,cav08-banner-aura-03,cav03-banner-charge-01,cav03-banner-charge-02,cav03-party-save-01,cav03-party-save-02,cav03-party-cold-01,cav03-party-cold-02,cav03-party-cold-03,cav03-party-cold-04' -or
    (Get-KmcStrikeSession 'cav03-tactician-share-05') -or (Get-KmcStrikeSession 'CAV03-TACTICIAN-SHARE-01') -or
    (Get-KmcStrikeSession 'cav03-banner-aura-03') -or (Get-KmcStrikeSession 'CAV03-BANNER-AURA-01')) {throw 'Session identity mapping'}
$checks++
# Coverage: every run ID the display plan maps to a Sprint 03 Tactician, Banner or party scenario carries the stable-session guard, and
# every guarded ID is such a planned run. The candidate IDs are every literal run ID in the plan function and its attempt groups.
$planText = (Get-Command Get-KmcCavalierPlannedScenario).ScriptBlock.ToString() + (Get-Command Get-KmcStrikeAttempts).ScriptBlock.ToString()
$planIds = @([regex]::Matches($planText, "'(cav\d\d-[a-z0-9-]+)'") | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique)
$sprint03Planned = @($planIds | Where-Object { (Get-KmcCavalierPlannedScenario $_) -cmatch '^cavalier-(tactician|banner|party)-' })
$uncovered = @($sprint03Planned | Where-Object { $_ -cnotin @(Get-KmcSprint03StableAttempts) })
$unplanned = @(Get-KmcSprint03StableAttempts | Where-Object { (Get-KmcCavalierPlannedScenario $_) -cnotmatch '^cavalier-(tactician|banner|party)-' })
if ($planIds.Count -lt 20 -or $sprint03Planned.Count -lt 6 -or $uncovered.Count -ne 0 -or $unplanned.Count -ne 0) {
    throw ('Sprint 03 stable-session coverage: uncovered ' + ($uncovered -join ',') + '; unplanned ' + ($unplanned -join ','))
}
$checks++
foreach ($set in 'Registered','Modern','Equipment','Corridor','Ground','Flanks','Stable') {
    $members = Get-KmcStrikeAttempts $set
    if ($members -cnotcontains 'cav02-strike-ranger-08' -or $members -cnotcontains 'cav08-strike-ranger-01' -or
        $members -ccontains 'cav08-strike-ranger-02') { throw "Incomplete or extra Ranger route for $set." }
    $checks++
}
foreach ($kind in 'low','stop') {
    foreach ($suffix in '01','02') {
        $id = "cav08-strike-$kind-$suffix"
        if ((Get-KmcCavalierPlannedScenario $id) -cne "cavalier-strike-$kind" -or $id -cnotin (Get-KmcStrikeAttempts Modern) -or
            $id -cnotin (Get-KmcStrikeAttempts Stable) -or (Get-KmcCavalierPlannedScenario "cav08-strike-$kind-03")) {
            throw "Invalid $kind attempt or missing modern strike checks."
        }
        $checks++
    }
}
if ((Get-KmcStrikeStableStamp 2 17440 $stampTime $stampTime) -cne $stamp -or (Get-KmcStrikeStableStamp 2 17440 $stampTime ($stampTime.AddMilliseconds(1))) -cne $stamp) {
    throw 'A session transition at or just before the reading must pass immediately.'
}
$checks++
MustRefuse { Get-KmcStrikeStableStamp 2 17440 $stampTime ($stampTime.AddSeconds(-1)) } 'future session switch'
MustRefuse { Get-KmcStrikeStableStamp 2 0 $stampTime $stableAt } 'absent history'
MustRefuse { Get-KmcStrikeStableStamp 0 17440 $stampTime $stableAt } 'noninteractive session'
# Isolate the Windows event source. The real display preflight invokes this
# path twice, so a transition on the same desktop must change the stamp.
& {
    $eventStub=[pscustomobject]@{RecordId=17500L;TimeCreated=[datetime]::Now.AddHours(-1)}
    function Get-WinEvent($FilterHashtable,$MaxEvents,$ErrorAction) {
        if ($FilterHashtable.LogName -cne 'Microsoft-Windows-TerminalServices-LocalSessionManager/Operational' -or
            ($FilterHashtable.Id -join ',') -cne '21,23,24,25,39,40' -or $MaxEvents -ne 1 -or $ErrorAction -cne 'Stop') {throw 'Session query differs.'}
        return $eventStub
    }
    # The offline suite may itself run in a service session.
    if ([Diagnostics.Process]::GetCurrentProcess().SessionId -gt 0) {
        foreach ($attempt in @(Get-KmcStrikeAttempts Stable) + @(Get-KmcSprint03StableAttempts)) {
            $initial=Get-KmcStrikeSession $attempt
            $eventStub.RecordId++
            if (!$initial -or $initial -ceq (Get-KmcStrikeSession $attempt)) {throw 'Missed session transition.'}
            $script:checks++
            # Drive the actual final wrapper with only file and snapshot inputs substituted.
            & {
                function Assert-KmcRecoveryLeafNoLinks {}
                function Get-KmcSha256 {return 'test'}
                function Read-KmcJson {return @{runId=$attempt}}
                function New-KmcCavalierDisplayPreflight {return [ordered]@{planHash='plan';sessionStamp=(Get-KmcStrikeSession $attempt)}}
                $probe=[ordered]@{planHash='plan';sessionStamp=$initial}
                $marker=@{started=$false}
                function Write-KmcJsonCreateNewDurable {}
                function Get-KmcCavalierPlannedScenario {return 'planned'}
                foreach ($stale in 'changed','missing') {
                    if ($stale -eq 'missing') {$probe.Remove('sessionStamp')}
                    try { Invoke-KmcCavalierDisplayStart $probe $null $null '' 'request' 'test' {$marker.started=$true} }
                    catch {
                        if ($marker.started -or $_.Exception.Message -cne 'Cavalier display preflight changed before launch.') {throw}
                        $script:checks++
                        continue
                    }
                    throw "Accepted $stale launch session for $attempt"
                }
                # The launcher refreshes a preflight whose session stamp alone went stale and starts at once, exactly once.
                $probe=[ordered]@{planHash='plan';sessionStamp=$initial}
                $marker.started=$false; $starts=@{n=0}
                [void](Invoke-KmcCavalierDisplayStartRefreshed $probe ([pscustomobject]@{RunId=$attempt}) $null '' (Join-Path ([IO.Path]::GetTempPath()) 'kmc-refresh-probe-absent\request.json') 'test' {$marker.started=$true; $starts.n++})
                if (!$marker.started -or $starts.n -ne 1) {throw "Refreshed launch did not start once for $attempt"}
                $script:checks++
                # A preflight without a stamp, or one whose other readings changed, is still refused and never starts.
                foreach ($bad in 'missing','display') {
                    $probe=if ($bad -eq 'missing') {[ordered]@{planHash='plan'}} else {[ordered]@{planHash='other';sessionStamp=$initial}}
                    $marker.started=$false
                    try { [void](Invoke-KmcCavalierDisplayStartRefreshed $probe ([pscustomobject]@{RunId=$attempt}) $null '' (Join-Path ([IO.Path]::GetTempPath()) 'kmc-refresh-probe-absent\request.json') 'test' {$marker.started=$true}) }
                    catch {
                        if ($marker.started -or $_.Exception.Message -cne 'Cavalier display preflight changed before launch.') {throw}
                        $script:checks++
                        continue
                    }
                    throw "Refreshed launch accepted a $bad preflight for $attempt"
                }
            }
        }
    }
    # A session event just now (the owner logging in or reconnecting) passes immediately; an event dated in the future does not.
    $eventStub.TimeCreated=[datetime]::Now
    foreach ($attempt in @(Get-KmcStrikeAttempts Stable) + @(Get-KmcSprint03StableAttempts)) {
        if ([Diagnostics.Process]::GetCurrentProcess().SessionId -gt 0) {
            if (!(Get-KmcStrikeSession $attempt)) {throw "Fresh session event refused for $attempt"}
            $script:checks++
        }
    }
    $eventStub.TimeCreated=[datetime]::Now.AddMinutes(10)
    foreach ($attempt in @(Get-KmcStrikeAttempts Stable) + @(Get-KmcSprint03StableAttempts)) {
        MustRefuse { Get-KmcStrikeSession $attempt } "future session event $attempt"
    }
    $eventStub=$null
    foreach ($attempt in @(Get-KmcStrikeAttempts Stable) + @(Get-KmcSprint03StableAttempts)) { MustRefuse { Get-KmcStrikeSession $attempt } "missing session event $attempt" }
}
# Charge uses a distinct declaration and stock delivery between mount and dismount.
foreach ($variant in 'low','base','high','rider','horse','stop','pounce','miss','save','saveAgain','saveThird','saveFourth','saveFifth','saveSixth','foot','ranger','dual','company') {
    $secondCharge=$variant -cin 'saveAgain','saveThird','saveFourth','saveFifth','saveSixth'
    $kind=if($secondCharge){'save'}else{$variant}
    $chargeRequest=ConvertFrom-Json (ConvertTo-Json $req -Depth 12)
    $chargeRequest.scenario="cavalier-strike-$kind"
    $rid=if ($variant -eq 'saveSixth') {'cav02-strike-save-06'} elseif ($variant -eq 'saveFifth') {'cav02-strike-save-05'} elseif ($variant -eq 'saveFourth') {'cav02-strike-save-04'} elseif ($variant -eq 'saveThird') {'cav02-strike-save-03'} elseif ($secondCharge) {'cav02-strike-save-02'} else {"cav02-strike-$kind-01"}
    $chargeRequest.runId=$rid
    $sampleB=ConvertFrom-Json $serializedMounted
    $b=$sampleB.combatFixture
    $b.runId=$rid
    $b.foe.group="KMC.RuntimeHostile.$rid"
    $lvl=if($kind -in 'pounce','miss'){6}elseif($kind -eq 'low'){2}elseif($kind -in 'high','dual'){12}else{3}
    $tb=$kind -in 'rider','horse'
    $left=if($lvl -eq 12){4}elseif($lvl -eq 6){2}else{1}
    $b.beforeCommand.turnBased=$tb
    $b.beforeCommand.resourceMax=$left
    $b.beforeCommand.resourceLeft=$left
    $b.debits[1].before=$left
    $b.afterCommand.resourceMax=$left
    $b.afterCommand.resourceLeft=$left-1
    $b|Add-Member NoteProperty dailyAfterSetup (Grant $left $left 0)
    $b.levels=@(foreach ($n in 2..$lvl) {
        $uses=1+[int][Math]::Floor(($n-1)/3)
        @{level=$n;classLevel=$n;xpBefore=100*($n-2);threshold=100*($n-1);xpAfter=100*($n-1);rate=100;challenge=(Grant $uses $uses 0)
            demanding=($n -ge 12);builder=@{mode='LevelUp';class='CavalierClass';nextLevel=$n}}
    })
    $b.beforeCombat.riderXp=$b.afterCombat.riderXp=$b.levels[-1].xpAfter
    $mountB=$b.mounted
    $mountB.controlsBeforeDismount.requests=$mountB.controlsBeforeDismount.accepted=2
    $mountB.controlsAfterDismount.requests=$mountB.controlsAfterDismount.accepted=3
    $ev=$mountB.controlEvents
    $ev[2].sequence=5; $ev[3].sequence=6
    $abilityB='d79eaec224a7a832e738eb81baef9d49'
    $mountB.controlEvents=@($ev[0],$ev[1],
        @{kind='MountedCharge';phase='CastRequested';sequence=3;activation=3;target='target';caster='rider';ability=$abilityB;frame=108;accepted=$null},
        @{kind='MountedCharge';phase='DispatchCompleted';sequence=4;activation=3;target='target';caster='rider';ability=$abilityB;frame=109;accepted=$true},
        $ev[2],$ev[3])
    $featureB=if($lvl -ge 3){891}else{0}
    $chargeAC=if($lvl -ge 3){0}else{-2}
    $bonusB=@()
    $stockB=@(@{id=808;value=2;blueprint='f36da144a379d534cad8e21667079066'})
    if ($featureB) {$bonusB+=@{id=$featureB;value=2;blueprint='41015fdb0353c510c32210b0f3c52db9'}}
    $rollB=@{frame=115;actor='rider';target='target';pair=$pair;order=803;attack=804;last=804;roll=805;buff=808;feature=$featureB
        ac=$chargeAC;weapon=('e'*32);d20=8;hit=$false;confirmed=$false;melee=$true;opportunity=$false;charge=$true;sources=$bonusB;stock=$stockB}
    $rollB+=@{attackBonus=13;penalty=0;defense=25;calculatedAC=25;defenseRule=8912;result='Miss';autoHit=$false;autoMiss=$false;adjustment=0
        calculation=@{innerResult=13;result=13;concealment=0;flanking=0;shootIntoCombat=0;bab=$lvl;trueDeath=$true;playerFaction=$true}}
    $rollB.damage=@(@{value=$lvl;source='9fbfdc4497a6bfc289c20381bf90dd31';descriptor='UntypedStackable'})
    $caseB=@{turns=$tb;self=$false;ally=$false;foe=$true;clicked=$true;closed=$true;riderMoveCommand=$false;admissions=1;beforeAC=0;afterAC=$chargeAC;pair=$pair
        ability=$abilityB;result='Success';peakStandard=5.8;acts=@(@{command=801;actionType='Standard';actor='rider';target='target';frame=109});rolls=@($rollB)
        click=108;terminal=116;order=803;shell=801;handed=808;feature=$featureB;travel=@(@(108,0,$false),@(112,4.3,$true))
        allocationComplete=$true;riderPrepares=0;horsePrepares=0;fullRound=$true;shellType='Standard'
        riderBefore=@{actor='rider';standard=0;move=0;grantSequence=0};riderAfter=@{actor='rider';standard=6;move=3;grantSequence=0}
        horseBefore=@{actor='horse';standard=0;move=0;grantSequence=0};horseAfter=@{actor='horse';standard=0;move=0;grantSequence=0}
        ownership=@{rider='rider';mount='horse';target='target';shellIdentity=801;generation=$pair.generation;committed=$true;commandTerminal=$true
            riderSlotReleased=$true;riderContainerReleased=$true;schedulerAbsent=$true;carrierDrained=$true;leaseDrained=$true;shellTerminal=$true
            shellContainerReleased=$true;processObserved=$true;manualTargetReleased=$true;admittedTurnBased=$tb;nativeActionFailed=$false;processObservationPending=$false}
        lease=@{applied=$true;buffApplied=$true;restored=$true;chargingRestoredExactly=$true;speedOverrideRestoredExactly=$true;buffHandedToNative=$true;riderChargingRestoredExactly=$true;riderAgentTouched=$false;forcedPathOutstanding=$false;forcedPathCount=1}}
    if ($tb) {$mountB|Add-Member NoteProperty dismountReady $true}
    if ($tb) {$caseB+=@{sameTurn=$true;restored=$true;preferencesSame=$true;modeCacheRestored=$true;endCacheRestored=$true;modeChanged=$true;callbackRestored=$true;turn='rider';riderInit=$(if($kind -eq 'horse'){-28}else{42});horseInit=10}}
    else {$caseB+=@{expiry=141;expiredAC=0}}
    if($lvl -eq 12) {
        $b.foe.durability=4096
        $caseB+=@{other='other';otherRemoved=$true}
        $mountB.attacks=@($mountB.attacks[4],$mountB.attacks[5])
        foreach ($incoming in $mountB.attacks) {
            $incoming.rolls[0]|Add-Member NoteProperty strikeArmor @{active=$true;buff=808;seconds=2.1;ac=0}
        }
    }
    if ($kind -ceq 'stop') {
        $caseB.handed=0
        $caseB.riderAfter.swift=$caseB.horseAfter.swift=0
        $caseB.refused=@{actor='rider';target='target';ability=$abilityB;allowed=$false;casts=0;events=1;frame=116;code='WrongActionState';reason="Mounted Charge requires the rider's standard action."
            clicked=$false;shell=$false;rider=$caseB.riderAfter;horse=$caseB.horseAfter;evidence=@{actor='rider';target='target';ability=$abilityB;frame=116}}
        $mountB.controlsBeforeDismount.refused=$mountB.controlsAfterDismount.refused=1
        $caseB.result='Interrupt'
        $caseB.rolls=@()
        $caseB.lease.buffHandedToNative=$false
        $caseB.lease.buffOutstanding=$false
        $caseB+=@{revoked=$true;withoutAttack=$true;stop=@{frame=112;pair=$pair;order=803;buff=808;armed=$true;moving=$true;charging=$true;standard=5.8;ac=0}}
    }
    if ($kind -in 'pounce','miss') {
        $caseB+=@{paid=987;removed=108;unmarked=(Grant 2 1 0)}
        $rollB.marks=0
        $rollB.targetMarks=0
        $rollB.damage=@()
        $caseB+=@{pounceBefore=0;pounceAtEnd=1;pounceAfter=0;horsePounce=$false;fullAttack=$true;planned=2}
        $follow=ConvertFrom-Json (ConvertTo-Json $rollB -Depth 13)
        $follow.frame=116
        $follow.attack=809
        $follow.last=809
        $follow.roll=810
        $follow.sources=@()
        $follow.hit=$true
        $caseB.rolls+=@($follow)
    }
    if ($kind -eq 'dual') {
        $caseB.seconds=3.5
        $m12=@{a='rider';b='other-rider';target='target';count=2;aBuff=60;bBuff=61;unpaired=$true}
        $rollB.marks=$m12
        $b|Add-Member NoteProperty overlap @{
            b='other-rider';bHorse='other-horse';publishedExact=$true;withdrawnExact=$true;autoLevelRestored=$true;bothUnmounted=$true
            bAtHire=@{id='other-rider';classes=@('CavalierClass:1');characterLevel=1;rank=1;ownedPets=1;pet=@{id='other-horse';master='other-rider';blueprint='4016c7db400ab721ff125aef9e65e202'}}
            hireLevels=@(@{class='CavalierClass';nextLevel=1;mode='CharGen'});bLevels=$b.levels;bBeforeCombat=(Grant 4 4 0)
            secondCast=((New-IndependentCast 'other-rider' 'target' 4 106)+@{unpaired=$true})
            marks=$m12;atHandoff=$m12
        }
        $mountB.PSObject.Properties.Remove('attacks')
    }
    if ($kind -in 'foot','ranger','company') {
        $b.beforeCommand.onFoot=$true
        $rollB.sources=@()
        $caseB.afterAC=$rollB.ac=-2
        $b.mounted.attacks=@()
        if ($kind -eq 'foot') {
            $rollB.pair=$null
            $caseB=@{ability='c78506dd0e14f7c45a599990e4e65038';feature=$featureB;success=$true;unpaired=$true;order=803;orderSettled=$true
                rolls=@($rollB);acts=$caseB.acts;shell=801;click=108;terminal=116;expiry=141;expiredAC=0;travel=5.0;controls=(MountedCounters 0)}
            $b.PSObject.Properties.Remove('mounted')
        } else {
            $rr='cdf25a22-2620-40ba-ab55-076326eea732'
            $rh='68679da4-a1df-4d36-b44f-0c81a2f0b58d'
            $caseB.seconds=3.1
            $caseB.registration=@{rider=$rr;commit=14;field=15;stages=@(foreach($n in 2..4){
                @{frame=15+$n;state=$true;active=$true;view=$true;registered=1;rate=100;level=$n-1;next=$n
                    xp=($n-2)*100;threshold=($n-1)*100;xpAfter=($n-1)*100}
            })}
            $caseB.markOwner='rider'
            $caseB.ranger=@{rider=$rr;horse=$rh;master=$rr;level=4;class='cda0615668a6df14eb36ba19ee881af6'
                horseBlueprint='4016c7db400ab721ff125aef9e65e202';ordinary=$true;private=$true;autoRestored=$true;unchangedRewards=$true;handsRestored=$true;bothUnmounted=$true;weapon=$rollB.weapon;ready=108
                levels=@(foreach($j in 1..4){@{nextLevel=$j;class='RangerClass';mode=$(if($j -eq 1){'CharGen'}else{'LevelUp'})}})}
            if ($kind -eq 'company') {
                $b.beforeCommand.onFoot=$false
                $rollB.sources=$bonusB
                $caseB.afterAC=$rollB.ac=0
                $caseB.other='other'
                $caseB.otherRemoved=$true
                $caseB.ranger.noGrant=$true
                $by=(ConvertFrom-Json $serializedMounted).combatFixture.mounted.attacks[5]
                $by.rolls[0]|Add-Member NoteProperty strikeArmor @{active=$true;buff=808;seconds=2.8;ac=0}
                $guest=@{case='guest-mark';actor=$rr;target='target';acted=$true;command=967;onFoot=$true;order=(CompletedOrder $rr 'target' 967 148)
                    rolls=@(@{actor=$rr;target='target';weapon=$rollB.weapon;frame=146;command=967;melee=$true;opportunity=$false;guestBonus=0
                        mountedPair=$pair;damageModifiers=@();acBonuses=@()})}
                $mountB.attacks=@($by,$guest)
            } else {
            $featureB=$caseB.feature=$rollB.feature=0
            $rollB.damage=@()
            $caseB.pair=$rollB.pair=$mountB.atMount
            foreach ($at in @($mountB.atMount,$mountB.atCast,$mountB.atDelivery,$mountB.beforeDismount)) {
                $at.rider=$rr; $at.horse=$rh; $at.riderKey=$rr.Replace('-',''); $at.horseKey=$rh.Replace('-','')
            }
            foreach ($event in $mountB.controlEvents) {
                $event.caster=$rr
                if ($event.target -eq 'horse') {$event.target=$rh} elseif ($event.target -eq 'rider') {$event.target=$rr}
            }
            $caseB.ownership.rider=$caseB.riderBefore.actor=$caseB.riderAfter.actor=$rollB.actor=$caseB.acts[0].actor=$rr
            $caseB.ownership.mount=$caseB.horseBefore.actor=$caseB.horseAfter.actor=$rh
            }
        }
    }
    if ($kind -in 'ranger','company') {
        $b.beforeCombat.inventory=$b.afterCombat.inventory=@(('a'*32)+'/2')
        $phases='before','hire','field','level2','level3','level4','settled'
        $caseB.collateral=@(foreach ($n in 0..6) {
            @{phase=$phases[$n];frame=@(12,14,15,18,19,20,21)[$n];actor=$(if($n){$rr}else{$null});owner='rider';main='main'
              levels=@(0,1,1,2,3,4,4)[$n];private=$false;auto=1;rewards=$b.beforeCombat
              items=@(@{item=78;blueprint='a'*32;count=2;actor=$null;slot=0;type=$null;bound=$false})}
        })
    }
    if ($kind -in 'ranger','company','miss','save') {
        $entries=@()
        if ($kind -eq 'ranger') {$entries+=,@(808,'f36da144a379d534cad8e21667079066',0,-2)}
        function ArmorSample($frame) {
            @{actor=$rollB.actor;frame=$frame;buff=808;active=$true;entries=$entries}
        }
        $caseB.armor=ArmorSample $caseB.terminal
        $caseB.expiryArmor=@{actor=$rollB.actor;frame=$caseB.expiry;buff=0;active=$false;entries=@()}
        $rollB.armor=ArmorSample $rollB.frame
        if ($kind -eq 'company') {$by.rolls[0].strikeArmor.facts=ArmorSample $by.rolls[0].frame}
        if ($kind -eq 'miss') {
            $caseB.defense=@{target='target';frame=108;before=20;during=100;atRelease=100;after=20;modifier=3901;removed=$true;release=117}
            $rollB.defense=$rollB.calculatedAC=100
            $rollB.adjustment=3901
            $follow.hit=$false
            $follow.defense=$follow.calculatedAC=100
            $follow.adjustment=3901
            $follow.penalty=5
            $follow.attackBonus=$follow.calculation.innerResult=$follow.calculation.result=6
            $follow|Add-Member NoteProperty armor (ArmorSample $follow.frame)
        }
    }
    if ($kind -eq 'save') {
        $b.foe.durability=0
        function ChargeSample($phase,$frame,$ticks) {
            $writer=$phase -in 'atSave','committed'
            $live=$writer -or $phase -eq 'loaded'
            $counts=MountedCounters ([int]($writer -or $phase -eq 'after'))
            if ($writer) { $counts.requests=$counts.accepted=2 }
            $def=@{actor='rider';frame=$frame;buff=$(if ($writer){808} elseif ($live){323} else {0});active=$live;entries=@()}
            @{rider='rider';horse='horse';target='target';group="KMC.RuntimeHostile.$rid";targetBlueprint=$b.foe.blueprint
              pair=$pair.id;generation=$(if ($phase -eq 'after'){41}else{$pair.generation});feature=$(if ($writer){891}else{755})
              frame=$frame;ticks=$ticks;controls=$counts;idle=$true;mounted=($phase -ne 'after');combat=$true;alive=$true;hostile=$true
              targetHp=256;targetDamage=0;faction=('a'*32);admitted=[int]$writer;armor=$def;stock=0
              end=$(if ($live){150000000}else{$null});seconds=$(if ($live){(150000000-$ticks)/10000000.0}else{$null})
              root=$(if ($live){'f36da144a379d534cad8e21667079066'}else{$null})
              standard=[Math]::Max(0.0,(152500000-$ticks)/10000000.0);horseStandard=0;horseMove=0;horseSwift=0
            swift=[Math]::Max(0.0,(138000000-$ticks)/10000000.0)
            move=$(if ($phase -eq 'after'){2.9}else{[Math]::Max(0.0,(108000000-$ticks)/10000000.0)})}
        }
        $caseB.atSave=ChargeSample 'atSave' 116 100000000
        $caseB.riderAfter.standard=5.25; $caseB.riderAfter.move=.8; $caseB.riderAfter.swift=3.8
        $caseB.horseAfter.swift=0
        $caseB.archive=[ordered]@{rider='rider';horse='horse';pair=$pair.id.Replace('-','');generation=$pair.generation
            target='target';ticks=100500000;standard=5.2;move=.75;swift=3.75;horseStandard=0;horseMove=0;horseSwift=0}
        $caseB.committed=ChargeSample 'committed' 119 101000000
        $snap=ConvertFrom-Json $spentSample
        $snap=$snap.combatFixture.checkpoint
        $snap.manual.fileName='Manual_2_KMC_CAV_CHARGE.zks'
        $snap.manual.internalName='KMC_CAV_CHARGE'
        $snap.before=$snap.after=Grant 1 0 1
        $snap.owner.classes=@('CavalierClass:3')
        $snap.requestedFrame=116; $snap.completedFrame=119; $snap.inCombat=$true
        $b|Add-Member NoteProperty checkpoint $snap
    }
    if ($kind -in 'foot','ranger','dual','company','miss','save') {
        $caseB.placement=@{caster='rider';target='target';before=@(0,1,0);proposed=@(7.75,1,0);atSpawn=@(0,1,0);actual=@($b.foe.distance,1,0);frame=52}
    }
    $b|Add-Member NoteProperty strike $caseB
    function Set-HireEquipment($Sample,$Id) {
        $fixture=$Sample.combatFixture
        $sr=$fixture.strike
        $fixture.runId=$Id
        $fixture.foe.group="KMC.RuntimeHostile.$Id"
        $new=@(
            '201f6150321e09048bd59e9b7f558cb0/HandSlot'
            '238ac092fad27144c9514f82917fbec9/HandSlot'
            'a85d51d0fb905f940b951eec60388bac/HandSlot'
            'afbe88d27a0eb544583e00fa78ffb2c7/ArmorSlot'
            'bc93a78d71bef084fa155e529660ed0d/UsableSlot'
            'd52566ae8cbe8dc4dae977ef51c27d91/UsableSlot'
        )
        $added=@(for($n=0;$n -lt $new.Count;$n++) {
            $asset,$slotType=$new[$n].Split('/')
            [pscustomobject]@{item=90+$n;blueprint=$asset;count=1;actor=$sr.ranger.rider;slot=130+$n;type=$slotType;bound=$true}
        })
        foreach ($step in $sr.collateral[1..6]) {
            $step.items=@(($step.items+$added)|Sort-Object blueprint)
            $step.rewards.inventory=@($step.items|ForEach-Object {"$($_.blueprint)/$($_.count)"})
        }
        $fixture.beforeCombat.inventory=$fixture.afterCombat.inventory=$sr.collateral[1].rewards.inventory
        $sr.ranger.PSObject.Properties.Remove('unchangedRewards')
        $sr.ranger|Add-Member NoteProperty otherRewardsUnchanged $true
        $sr.ranger|Add-Member NoteProperty restoredItems $sr.collateral[1].items
    }
    if ($kind -eq 'company') {
        $sampleB=ConvertFrom-Json (ConvertTo-Json $sampleB -Depth 22)
        Set-HireEquipment $sampleB $rid
        $b=$sampleB.combatFixture
    }
    $frozenB=ConvertTo-Json $sampleB -Depth 22
    if ($kind -in 'rider','ranger','foot') {
        Test-CorrectionAdmission $chargeRequest (ConvertFrom-Json $frozenB) $rid $(if($kind -eq "ranger"){"cav02-strike-ranger-09"}else{"cav02-strike-$kind-03"})
        $rid="cav02-strike-$kind-02"
        $chargeRequest.runId=$rid
        $b.runId=$rid
        $b.foe.group="KMC.RuntimeHostile.$rid"
        $frozenB=ConvertTo-Json $sampleB -Depth 22
        Test-CorrectionAdmission $chargeRequest (ConvertFrom-Json $frozenB) $rid $(if($kind -eq "ranger"){"cav02-strike-ranger-09"}else{"cav02-strike-$kind-03"})
        if ($kind -eq 'ranger') {
            $rid=$chargeRequest.runId=$b.runId='cav02-strike-ranger-03'
            $b.foe.group="KMC.RuntimeHostile.$rid"
            $frozenB=ConvertTo-Json $sampleB -Depth 22
            Test-CorrectionAdmission $chargeRequest (ConvertFrom-Json $frozenB) $rid 'cav02-strike-ranger-09'
            $rid=$chargeRequest.runId='cav02-strike-ranger-04'
            $sampleB=ConvertFrom-Json $frozenB
            Set-HireEquipment $sampleB $rid
            $b=$sampleB.combatFixture
            $frozenB=ConvertTo-Json $sampleB -Depth 22
            Test-CorrectionAdmission $chargeRequest (ConvertFrom-Json $frozenB) $rid 'cav02-strike-ranger-09'
        }
    } else {
        Test-CorrectionAdmission $chargeRequest (ConvertFrom-Json $frozenB) $rid $(if ($kind -eq "save") {"cav02-strike-save-07"} else {"cav02-strike-$kind-02"})
    }
    function Test-StrikeReaders {
        # Execute the actual fixture dispatch in each result reader with independent receipt copies.
        foreach ($reader in 'Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1') {
            $parseErrors=$null
            $ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "runtime/$reader"),[ref]$null,[ref]$parseErrors)
            $dispatch=@($ast.FindAll({param($node)
                $node -is [Management.Automation.Language.IfStatementAst] -and
                $node.Clauses[0].Item1.Extent.Text.StartsWith('$request.scenario -cin') -and
                $node.Clauses[0].Item2.Extent.Text.Trim().StartsWith('{ Assert-KmcCavalierCombatFixtureEvidence ')
            },$true))
            if ($parseErrors.Count -or $dispatch.Count -ne 1) {throw "Expected one fixture dispatch in $reader"}
            $call=[scriptblock]::Create('param($request,$co,$coldGame) '+$dispatch[0].Extent.Text)
            $rawReader=$reader -ceq 'Test-RuntimeGameResult.ps1'
            $badFields=@(
                {param($x) $x.strike.PSObject.Properties.Remove('placement')},
                {param($x) $x.strike.rolls[0].PSObject.Properties.Remove('hit')},
                {param($x) $x.strike.rolls[0].PSObject.Properties.Remove('calculation')},
                {param($x) $x.strike.rolls[0].PSObject.Properties.Remove('armor')},
                {param($x) $x.strike.PSObject.Properties.Remove('armor')}
            )
            if ($kind -in 'ranger','company') {
                $badFields+={param($x) $x.strike.PSObject.Properties.Remove('registration')}
                $badFields+={param($x) $x.strike.ranger.PSObject.Properties.Remove('restoredItems')}
            }
            if ($rid -cin (Get-KmcStrikeAttempts Ground)) {
                $badFields+=@(
                    {param($x) $x.strike.approach.points[0].PSObject.Properties.Remove('radial')},
                    {param($x) $x.strike.approach.points[0].radial[0]++},
                    {param($x) $x.strike.approach.points[0].radial[1]++},
                    {param($x) $x.strike.approach.points[0].surfaceRange=9.288028},
                    {param($x) $x.strike.approach.points[0].surfaceRange=8.7},
                    {param($x) $x.strike.spawnCheck.points[0].range=9.288028}
                )
            }
            if ($rid -cin (Get-KmcStrikeAttempts Corridor)) {
                $badFields+=@(
                    {param($x) $x.strike.registration.initialParty=1},
                    {param($x) $x.strike.registration.initialActive=$true},
                    {param($x) $x.strike.approach.bodies[1].at[0]--},
                    {param($x) $x.strike.approach.bodies=$x.strike.approach.bodies[1..2]},
                    {param($x) $x.strike.approach.bodies[0].party=$false},
                    {param($x) $x.strike.approach.points[0].range=7.4},
                    {param($x) $x.strike.approach.points[0].clearance++},
                    {param($x) $x.strike.spawnCheck.points[0].trace=$false},
                    {param($x) $x.strike.spawnCheck.bodies[0].at=$x.strike.spawnCheck.origin},
                    {param($x) $x.strike.spawnCheck.points[0].point[0]++},
                    {param($x) $x.strike.approach.mover=$x.horse},
                    {param($x) $x.strike.ranger.otherRewardsUnchanged=$false},
                    {param($x) $x.strike.registration.stages[1].registered=2},
                    {param($x) $x.strike.ranger.restoredItems[0].count++}
                )
            }
            if ($rid -cin (Get-KmcStrikeAttempts Flanks)) {
                $badFields+=@(
                    {param($x) $x.strike.allowed=$false},
                    {param($x) $x.strike.policyFrame++},
                    {param($x) $x.strike.approach.points[0].PSObject.Properties.Remove('samples')},
                    {param($x) $x.strike.approach.points[0].flanks=$false},
                    {param($x) $x.strike.approach.points[0].ground[0]++},
                    {param($x) $x.strike.approach.points[0].lastOffset*=-1},
                    {param($x) $x.strike.spawnCheck.targetRadius++},
                    {param($x) $x.strike.spawnCheck.points[0].landing[0]++},
                    {param($x) $x.strike.spawnCheck.points[0].endpoint[2]++},
                    {param($x) $x.strike.targetCheck.horseView=$false},
                    {param($x) $x.strike.targetCheck.targetView=$false},
                    {param($x) $x.strike.targetCheck.reach++},
                    {param($x) $x.strike.targetCheck.targetAt[1]++},
                    {param($x) $x.strike.targetCheck.turnSetting=$true},
                    {param($x) $x.strike.targetCheck.points[0].samples--},
                    {param($x) $x.strike.targetCheck.points[0].lastAlong--},
                    {param($x) $x.strike.targetCheck.points[0] | Add-Member NoteProperty blocked @{along=1;offset=.48}},
                    {param($x) $x.strike.PSObject.Properties.Remove('targetCheck')}
                )
            }
            if ($kind -eq 'save') {
                if ($rid -cin (Get-KmcStrikeAttempts Stamped)) {
                    $badFields+={param($x) $x.strike.committed.armor.entries+=,@(808,$x.strike.committed.root,25,0)}
                    $badFields+={param($x) $x.strike.atSave.armor.entries+=,@(808,$x.strike.atSave.root,25,2)}
                }
                $badFields+={param($x) $x.strike.archive.generation++}
                $badFields+={param($x) $x.checkpoint.manual.fileName='Manual_1_KMC_CAV.zks'}
            }
            foreach ($edit in @($null)+$badFields) {
                $probe=ConvertFrom-Json $frozenB
                if ($edit) { & $edit $probe.combatFixture }
                $raw=$null
                $final=$null
                if ($rawReader) { $raw=$probe } else { $final=@{cavalierIsolatedCold=$probe} }
                if ($edit) { MustRefuse { & $call $chargeRequest $raw $final } "$reader $kind $edit" }
                else { & $call $chargeRequest $raw $final; $script:checks++ }
            }
        }
    }
    if ($kind -in 'ranger','company','miss','save') {Test-StrikeReaders}
    if ($kind -eq 'ranger') {
        $registeredSample=$frozenB
        foreach ($corridor in (Get-KmcStrikeAttempts Corridor)) {
            $frozenB=$registeredSample
            $rid=$chargeRequest.runId=$corridor
            $probe=ConvertFrom-Json $frozenB
            $b=$probe.combatFixture
            $b.runId=$rid
            $b.foe.group="KMC.RuntimeHostile.$rid"
            $s5=$b.strike
            if ($rid -cin (Get-KmcStrikeAttempts Ground)) {
                $s5.placement.proposed=@([Math]::Sqrt(60),-.5,0)
                $s5.placement.actual=@([Math]::Sqrt(60),-.5,0)
                $b.foe.distance=[Math]::Sqrt(62.25)
            }
            $s5.registration|Add-Member NoteProperty hireAt @(0,1,0)
            $s5.registration|Add-Member NoteProperty initialParty 0
            $s5.registration|Add-Member NoteProperty initialArea 0
            $s5.registration|Add-Member NoteProperty initialState $false
            $s5.registration|Add-Member NoteProperty initialActive $false
            $s5.registration|Add-Member NoteProperty fresh $true
            $s5.registration|Add-Member NoteProperty activeFrame 16
            $s5.registration|Add-Member NoteProperty settledFrame 16
            $s5.registration|Add-Member NoteProperty activeAt @(0,1,2)
            $s5.registration|Add-Member NoteProperty settledAt @(0,1,2)
            $s5.registration|Add-Member NoteProperty initialPlacement @(0,1,2)
            $s5.registration|Add-Member NoteProperty enteredAt @(0,1,2)
            $flankAttempt=$rid -cin (Get-KmcStrikeAttempts Flanks)
            $phases=@('approach','spawnCheck')
            if ($flankAttempt) {
                $phases+='targetCheck'
                $s5|Add-Member NoteProperty policyFrame $s5.click
                $s5|Add-Member NoteProperty allowed $true
                $s5|Add-Member NoteProperty policy 'Mounted Charge is available.' -Force
            }
            foreach ($key in $phases) {
                $to=if ($key -eq 'approach') {$s5.placement.proposed} else {$s5.placement.actual}
                $len=[Math]::Sqrt($to[0]*$to[0]+4)
                $lane=@{frame=52;mover=$rh;rider=$rr;radius=.6;caster=$b.rider;origin=@(0,1,2);riderAt=@(0,1,2);casterAt=@(0,1,0)
                    party=@($b.rider,$b.horse,$b.control);reasons=@{clear=1};bodies=@(@{id=$b.control;radius=.4;at=@(-4,1,0);party=$true},@{id=$b.rider;radius=.4;at=@(0,1,0);party=$true},@{id=$b.horse;radius=.6;at=@(-3,1,0);party=$true})
                    points=@(@{wanted=$to;clamped=$to;point=$to;range=$to[0];travel=$len;walk=$true;projected=$true;trace=$true
                        clearance=(2*$to[0]/$len-1);nearest=$b.rider;reason='clear'})}
                if ($key -ne 'approach') {$lane.target=$b.foe.id}
                if ($flankAttempt) {
                    if ($key -eq 'targetCheck') {$lane.frame=$s5.click}
                    $lane.horseView=$lane.targetView=$lane.riderView=$true
                    $lane.prefab=$key -eq 'approach'
                    $lane.blueprint=$b.foe.blueprint
                    $lane.targetRadius=2.0
                    $lane.weapon=$s5.ranger.weapon
                    $lane.reach=1.5
                    $lane.minimum=5.648
                    $lane.turnSetting=$false
                    $lane.baseRange=3.048
                    if ($key -ne 'approach') {$lane.targetAt=$to}
                    $lane.maximum=20
                    $row=$lane.points[0]
                    $row.endpoint=$row.ground=$to
                    $row.distance=[Math]::Sqrt(66.25)
                    $row.lastAlong=$row.stop=3.9
                    $row.lastOffset=-.48
                    $row.landing=@(($to[0]*3.9/8),(1-1.5*3.9/8),(2-2*3.9/8))
                    $row.flanks=$true
                    $row.samples=24
                }
                if ($rid -cin (Get-KmcStrikeAttempts Ground)) { $lane.points[0].range=$b.foe.distance }
                if ($key -eq 'approach' -and $rid -cin (Get-KmcStrikeAttempts Ground)) {
                    $lane.points[0].radial=@($to[0],1,0)
                    $lane.points[0].surfaceRange=$b.foe.distance
                }
                $s5|Add-Member NoteProperty $key $lane
            }
            $frozenB=ConvertTo-Json $probe -Depth 22
            Test-CorrectionAdmission $chargeRequest (ConvertFrom-Json $frozenB) $rid 'cav02-strike-ranger-09'
            Test-StrikeReaders
            if ($flankAttempt) {
                # The mirrored arc projects down the slope too. A clear centre can lose its first flank.
                $case=ConvertFrom-Json $frozenB
                $lane=$case.combatFixture.strike.approach
                $blocked=(ConvertFrom-Json $frozenB).combatFixture.strike.approach.points[0]
                foreach ($field in 'point','wanted','clamped','radial','endpoint','ground','landing') { $blocked.$field[0]*=-1 }
                $blocked.reason='flank'
                $blocked.flanks=$false
                $blocked.samples=1
                $blocked.lastAlong=.6
                $blocked.lastOffset=.48
                $blocked|Add-Member NoteProperty blocked @{along=.6;offset=.48;wanted=@(-.461,.8875,1.385);actual=@(-.581,.8875,1.85)}
                $lane.points=@($blocked,$lane.points[0])
                $lane.reasons|Add-Member NoteProperty flank 1
                Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $case
                $checks++
                foreach ($reader in 'Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1') {
                    $ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "runtime/$reader"),[ref]$null,[ref]$null)
                    $dispatch=$ast.Find({param($n) $n -is [Management.Automation.Language.IfStatementAst] -and
                        $n.Clauses[0].Item2.Extent.Text.Trim().StartsWith('{ Assert-KmcCavalierCombatFixtureEvidence ')},$true)
                    $call=[scriptblock]::Create('param($request,$co,$coldGame) '+$dispatch.Extent.Text)
                    function Invoke-FlankDispatch {& $call $chargeRequest $case @{cavalierIsolatedCold=$case}}
                    Invoke-FlankDispatch
                    $checks++
                    $blocked.samples+=2
                    MustRefuse {Invoke-FlankDispatch} "$reader stale blocked index"
                    $blocked.samples-=2
                    $blocked.blocked.wanted[0]++
                    $blocked.blocked.actual[0]++
                    MustRefuse {Invoke-FlankDispatch} "$reader translated flank"
                    $blocked.blocked.wanted[0]--
                    $blocked.blocked.actual[0]--
                    $blocked.travel++
                    MustRefuse {Invoke-FlankDispatch} "$reader rejected travel"
                    $blocked.travel--
                    $blocked.radial[1]++
                    MustRefuse {Invoke-FlankDispatch} "$reader rejected projection"
                    $blocked.radial[1]--
                }
                $blocked.lastOffset*=-1
                MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $case} 'contradictory rejected side'
            }
        }
    }
    if ($kind -eq 'save') {
        $coldReq=@{scenario='cavalier-strike-cold';runId=$rid.Replace('strike-save','strike-cold');commit=$chargeRequest.commit;dllSha256=$chargeRequest.dllSha256
            cavalierCold=@{producerRunId=$rid;mainId='main';ownerId='rider';petId='horse';chargeTargetId='target';manual=$snap.manual}}
        $trace=@{archive=$caseB.archive;loaded=(ChargeSample 'loaded' 501 102000000);expired=(ChargeSample 'expired' 611 150000000)
            ready=(ChargeSample 'ready' 612 152600000);after=(ChargeSample 'after' 617 154000000)
            challenge=(Grant 1 0 0);afterUses=(Grant 1 0 0);marks=0;producer=$rid;input=$snap.manual.sha256;control=$b.controlIdentityAfter
            events=@(foreach ($idx in 0,1) {
                @{frame=612+$idx;activation=1;kind='Dismount';caster='rider';target='rider';ability=$mountB.dismountAbility
                  phase=@('CastRequested','DispatchCompleted')[$idx];accepted=$(if ($idx){$true}else{$null})}
            })}
        if ($secondCharge) {
            $trace.loadFrames=@(foreach ($num in 472..501) {
                @{frame=$num;mode='Default';paused=$false;idle=$true;main=$true;area=$true;cutscene=$false}
            })
        }
        if ($coldReq.runId -cin (Get-KmcStrikeAttempts Clock)) {
            foreach ($obs in $trace.loadFrames) { $obs.ticks=[long](102000000-(501-$obs.frame)*50000) }
            $trace.firstEligible=@{rider='rider';frame=472;ticks=100550000;end=150000000;standard=5.195;armor=@{actor='rider';frame=472;buff=323;active=$true;entries=@()}}
            $candidate=@{packageSha256='f'*64;commit='a'*40;dllSha256='b'*64;dllMvid='292c1e9e-3a36-4204-8808-2de48794d299'}
            $ident=$candidate+@{runId=$rid;scenario='cavalier-strike-save';transactionToken='c'*64}
            $both=@{token='c'*64;runId=$rid;phase='restored';modsRestored=$true;saveProtectionPassed=$true}
            $bundle=@{
                Expected=$candidate;Request=$ident;Game=($ident+@{status='PASS'});Final=($ident+@{status='PASS';modsRestored=$true;saveProtectionPassed=$true})
                Mods=($both+@{packageSha256=$candidate.packageSha256});Settlement=@{runId=$rid;profileRestoredAndVerified=$true}
                Combined=($both+@{restoredModsDigest='4'*64;modsDigestBefore='4'*64;restoredSaveInventoryDigest='3'*64;saveInventoryDigestBefore='3'*64;restorationErrors=@()})
            }
            Assert-KmcStrikeProducerIdentity @bundle
            $checks++
            foreach ($change in 'Request.dllMvid','Game.commit','Game.status','Final.transactionToken','Final.dllSha256','Final.status','Mods.packageSha256','Combined.phase','Settlement.profileRestoredAndVerified') {
                $part,$field=$change.Split('.')
                $saved=$bundle[$part][$field]
                $bundle[$part][$field]='bad'
                MustRefuse {Assert-KmcStrikeProducerIdentity @bundle} "producer $change"
                $bundle[$part][$field]=$saved
            }
            $originTest=$coldReq.runId -cin (Get-KmcStrikeAttempts Origin)
            if ($originTest) {
                foreach ($obs in $trace.loadFrames) { $obs.rider='rider' }
                $trace.firstRider=$trace.firstEligible
                $trace.watchFrom=25
                $trace.activation=@{through=501;observed=$true;guard='accepted';stock=$false;buff=323;rider='rider'
                    child='f36da144a379d534cad8e21667079066';parent='41015fdb0353c510c32210b0f3c52db9';graph='41015fdb0353c510c32210b0f3c52db9'
                    childOwner='rider';parentOwner='rider';childCaster='rider';parentCaster='rider'
                    progression=$true;active=$true;level=3;feature=755}
                $trace.final=@{exempt=$true;expired=$true;clean=$true;noPairTurn=$true;noPartner=$true;riderOut=$true;horseOut=$true;noMarks=$true;emptyLedger=$true}
            }
            $trace.streakStart=$trace.firstEligible
            $coldReq.dllMvid=$candidate.dllMvid
            $candidate.commit=$coldReq.commit
            $candidate.dllSha256=$coldReq.dllSha256
            foreach ($part in 'Request','Game','Final') {
                $bundle[$part].commit=$candidate.commit
                $bundle[$part].dllSha256=$candidate.dllSha256
            }
            function Test-ColdDispatch($Reader,$Mutate) {
                $copy=ConvertFrom-Json (ConvertTo-Json @{owner=$snap.owner;pet=$snap.pet;chargeCold=$trace} -Depth 20)
                $z=$copy.chargeCold
                $fixture=(ConvertFrom-Json $frozenB).combatFixture
                $coldGame=@{cavalierIsolatedCold=$copy}
                $producerGame=@{cavalierIsolatedCold=@{combatFixture=$fixture}}
                $request=ConvertFrom-Json (ConvertTo-Json $coldReq -Depth 12)
                $co=$copy
                $chargeReload=$true
                $PackagePath='synthetic.zip'
                $isFinal=$Reader -eq 'Test-RuntimeResult.ps1'
                $reached=@{bound=$false}
                function Get-KmcLabRoot {return 'synthetic'}
                function Read-KmcJson($Path) {
                    if ($Path -cne 'synthetic.zip.manifest.json') {throw 'unexpected metadata path'}
                    return $candidate
                }
                function Assert-KmcStrikeProducerPackage($lab,$consumer,$writer,$path,$identity) {
                    Assert-KmcChargeLineage $consumer $writer
                    $localBundle=$bundle.Clone()
                    $localBundle.Expected=$identity
                    $localBundle.Settlement=$bundle.Settlement.Clone()
                    if ($Mutate -eq 'unsettled') {$localBundle.Settlement.profileRestoredAndVerified=$false}
                    Assert-KmcStrikeProducerIdentity @localBundle
                    $reached.bound=$true
                }
                if ($originTest) {
                    $stockRoot=$z.loaded.root
                    if ($Mutate -in 'context','lost context','wrong context','duplicate','first penalty','writer mismatch','added context') {
                        foreach ($row in $z.firstEligible,$z.streakStart,$z.firstRider,$z.loaded) {
                            $row.armor.entries+=,@(323,$stockRoot,25,3)
                        }
                        if ($Mutate -ne 'added context') {
                            foreach ($row in $fixture.strike.atSave,$fixture.strike.committed) { $row.armor.entries+=,@(808,$stockRoot,25,3) }
                        }
                    }
                    switch ($Mutate) {
                        'no callback' {$z.activation=[pscustomobject]@{observed=$false;through=501}}
                        'lost context' {$z.loaded.armor.entries=@()}
                        'writer mismatch' {$fixture.strike.committed.armor.entries[0][3]++}
                        'wrong context' {$z.loaded.armor.entries[0][3]++}
                        'duplicate' {$z.loaded.armor.entries+=,@(323,$stockRoot,25,3)}
                        'first penalty' {foreach ($row in $z.firstEligible,$z.streakStart,$z.firstRider) {$row.armor.entries+=,@(323,$stockRoot,0,-2)}}
                        'missing probe' {$z.PSObject.Properties.Remove('activation')}
                        'wrong owner' {$z.activation.parentOwner='other'}
                        'changed issuer' {$z.activation.parent=$stockRoot}
                        'first stock' {$z.activation.stock=$true}
                        'late probe' {$z.watchFrom=473}
                        'another buff' {$z.activation.buff++}
                        'incoherent' {$z.activation.observed=$false}
                        'pair' {$z.final.noPartner=$false}
                        'no marks' {$z.final.PSObject.Properties.Remove('noMarks')}
                        'missing rider' {$z.PSObject.Properties.Remove('firstRider')}
                        'false first' {$z.loadFrames[0].rider=$null}
                        'interrupted' {$z.firstRider.frame=$z.firstRider.armor.frame=468; $z.firstRider.ticks=100510000}
                    }
                    if ($Mutate -in 'delayed','erased','both missing','late') {
                        foreach ($point in $z.firstEligible,$z.streakStart) {
                            $point.rider=$null
                            foreach ($key in 'end','standard','armor') { $point.PSObject.Properties.Remove($key) }
                        }
                        $z.loadFrames[0].rider=$null
                        if ($Mutate -eq 'both missing') {$z.PSObject.Properties.Remove('firstRider')}
                        if ($Mutate -in 'delayed','late') {
                            $num=if ($Mutate -eq 'late') {2}else{1}
                            $z.firstRider.frame=$z.firstRider.armor.frame=$z.loadFrames[$num].frame
                            $z.firstRider.ticks=$z.loadFrames[$num].ticks
                            $z.firstRider.standard=5.195-.005*$num
                        }
                    }
                }
                switch ($Mutate) {
                    'missing' {$z.PSObject.Properties.Remove('loadFrames')}
                    'paused' {$z.loadFrames[0].paused=$true}
                    'gap' {$z.loadFrames[4].frame++}
                    'generation' {$z.loaded.generation++;$z.ready.generation++;$z.expired.generation++}
                    'armor' {$z.loaded.armor.entries+=,@(323,'f36da144a379d534cad8e21667079066',0,-2)}
                    'mvid' {$request.dllMvid='f'*36}
                    'wrong producer' {$request.cavalierCold.producerRunId='cav02-strike-save-02'}
                    'absent rider' {$z.firstEligible.rider=$null}
                    'interrupted' {
                        $z.firstEligible.frame=$z.firstEligible.armor.frame=468
                        $z.firstEligible.ticks=100510000
                        $z|Add-Member NoteProperty interrupted 470
                    }
                    'lost reset' {$z.firstEligible.frame=$z.firstEligible.armor.frame=468}
                }
                & $coldDispatch
                if ($isFinal -and !$reached.bound) {throw 'Package binding not reached.'}
            }
            foreach ($reader in 'Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1') {
                $parseErrors=$null
                $ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "runtime/$reader"),[ref]$null,[ref]$parseErrors)
                $block=@($ast.FindAll({param($n) $n -is [Management.Automation.Language.IfStatementAst] -and
                    $n.Clauses[0].Item1.Extent.Text -ceq '$chargeReload' -and $n.Clauses[0].Item2.Extent.Text.Contains('Assert-KmcCavalierChargeCold')},$true))
                if ($parseErrors.Count -or $block.Count -ne 1) {throw "Cold dispatch in $reader"}
                $coldDispatch=[scriptblock]::Create($block[0].Extent.Text)
                if ($originTest) {
                    foreach ($good in 'delayed','context','no callback') {Test-ColdDispatch $reader $good; $checks++}
                    foreach ($bad in 'lost context','wrong context','duplicate','first penalty','wrong owner','changed issuer',
                        'missing probe','first stock','late probe','another buff','incoherent','pair','no marks','missing rider',
                        'false first','erased','both missing','late') {
                        MustRefuse { Test-ColdDispatch $reader $bad } "$reader rejected $bad"
                    }
                    if ($reader -eq 'Test-RuntimeResult.ps1') {
                        foreach ($bad in 'writer mismatch','added context') {MustRefuse {Test-ColdDispatch $reader $bad} "$reader $bad"}
                    }
                }
                Test-ColdDispatch $reader 'ordinary'
                Test-ColdDispatch $reader 'interrupted'
                $checks+=2
                foreach ($fault in 'missing','paused','gap','generation','armor','wrong producer','absent rider','lost reset') {
                    MustRefuse {Test-ColdDispatch $reader $fault} "$reader $fault"
                }
                if ($reader -ceq 'Test-RuntimeResult.ps1') {
                    MustRefuse {Test-ColdDispatch $reader 'mvid'} 'changed package MVID'
                    MustRefuse {Test-ColdDispatch $reader 'unsettled'} 'lost producer settlement'
                }
            }
        }
        $loadedCase=ConvertTo-Json @{owner=$snap.owner;pet=$snap.pet;chargeCold=$trace} -Depth 20
        $frozenSave=(ConvertFrom-Json $frozenB).combatFixture
        if ($coldReq.runId -cin (Get-KmcStrikeAttempts Clock)) {
            foreach ($edit in @(
                {param($z) $z.loadFrames[4].ticks=1}, {param($z) $z.firstEligible.ticks++},
                {param($z) $z.firstEligible.end++}, {param($z) $z.firstEligible.armor.buff++},
                {param($z) $z.loadFrames[29].ticks--}, {param($z) $z.producer='cav02-strike-save-02'}
            )) {
                $badLoad=ConvertFrom-Json $loadedCase
                & $edit $badLoad.chargeCold
                MustRefuse {Assert-KmcCavalierChargeCold $coldReq $badLoad} "first clock raw $edit"
                MustRefuse {Assert-KmcCavalierChargeCold $coldReq $badLoad $frozenSave} "first clock transaction $edit"
            }
        }
        if ($secondCharge) {
            foreach ($fault in 'wrong writer','mixed group','missing','pause','mode','gap','early','loader','cutscene','area','main') {
                $badLoad=ConvertFrom-Json $loadedCase
                $z=$badLoad.chargeCold
                switch ($fault) {
                    'wrong writer' {$z.producer='cav02-strike-save-01'}
                    'mixed group' {$z.ready.group='KMC.RuntimeHostile.cav02-strike-save-01'}
                    'missing' {$z.PSObject.Properties.Remove('loadFrames')}
                    'pause' {$z.loadFrames[1].paused=$true}
                    'mode' {$z.loadFrames[2].mode='Pause'}
                    'gap' {$z.loadFrames[5].frame++}
                    'early' {$z.loadFrames=$z.loadFrames[0..28]}
                    'loader' {$z.loadFrames[9].idle=$false}
                    'cutscene' {$z.loadFrames[10].cutscene=$true}
                    'area' {$z.loadFrames[11].area=$false}
                    'main' {$z.loadFrames[12].main=$false}
                }
                MustRefuse {Assert-KmcCavalierChargeCold $coldReq $badLoad} "raw charge reload $fault"
                MustRefuse {Assert-KmcCavalierChargeCold $coldReq $badLoad $frozenSave} "transaction reload $fault"
            }
        }
        $coldCopy=ConvertFrom-Json $loadedCase
        Assert-KmcCavalierChargeCold $coldReq $coldCopy
        Assert-KmcCavalierChargeCold $coldReq $coldCopy $frozenSave
        # PRO-02B-04. A consistent but foreign generation is not the imported pair.
        # Dismount can advance the generation after all three mounted observations.
        $shifted=ConvertFrom-Json $loadedCase
        foreach ($edge in 'loaded','expired','ready') { $shifted.chargeCold.$edge.generation=41 }
        MustRefuse { Assert-KmcCavalierChargeCold $coldReq $shifted } 'replaced generation on standalone cold receipt'
        MustRefuse { Assert-KmcCavalierChargeCold $coldReq $shifted $frozenSave } 'replaced generation across producer and consumer'
        $ending=@{scenario=$coldReq.scenario;cavalierIsolatedCold=$coldCopy;nativeCastRequestCount=1;dispatchAcceptedCount=1
            dispatchRejectedCount=0;registeredRelationshipShellCount=1;relationshipProcessBindingCount=1}
        Assert-KmcMountedChallengeFinalControls $ending
        $ending.nativeCastRequestCount++
        MustRefuse { Assert-KmcMountedChallengeFinalControls $ending } 'extra process control on charge reload'
        $checks+=3
        $broken=[ordered]@{
            'live residual penalty'={param($x) $x.loaded.armor.entries=@(@(323,$x.loaded.root,0,-2),@(323,$x.loaded.root,25,2))}
            'early expiry'={param($x) $x.expired.ticks--}
            'stale buff'={param($x) $x.ready.root=$x.loaded.root}
            'charge replay'={param($x) $x.loaded.admitted++}
            'different deadline'={param($x) $x.loaded.end+=1000000; $x.loaded.seconds+=.1}
            'reset debt'={param($x) $x.loaded.standard=6}
            'partial refund'={param($x) $x.loaded.standard=.01}
            'stripped move'={param($x) $x.loaded.move=0}
            'swift refunded'={param($x) $x.loaded.swift=0}
            'unearned readiness'={param($x) $x.ready.ticks=150100000}
            'free dismount'={param($x) $x.after.move=0}
            'extra standard'={param($x) $x.after.standard=1}
            'spent Horse move'={param($x) $x.after.horseMove=1}
            'different saved pair'={param($x) $x.archive.pair='e'*32}
            'early saved clock'={param($x) $x.archive.ticks=90000000}
            'different readback'={param($x) $x.archive.generation++}
            'no debt'={param($x) $x.loaded.standard=0}
            'credited Challenge'={param($x) $x.afterUses.resourceLeft=1}
            'retained mark'={param($x) $x.marks=1}
            'ready despite cost'={param($x) $x.ready.move=.1}
            'foreign feature'={param($x) $x.ready.feature++}
            'changed target'={param($x) $x.loaded.target='horse'}
            'wrong bond'={param($x) $x.loaded.horse='other'}
            'changed generation'={param($x) $x.ready.generation++}
            'different control'={param($x) $x.control.featureIdentities[0]='other'}
            'wrong next command'={param($x) $x.events[1].kind='MountedCharge'}
            'false delivery'={param($x) $x.events[1].accepted=$false}
            'lost activation'={param($x) $x.events[1].activation++}
            'failed release'={param($x) $x.after.mounted=$true}
            'wrong archive'={param($x) $x.input='e'*64}
            'wrong producer'={param($x) $x.producer='cav02-challenge-spent-01'}
        }
        foreach ($key in $broken.Keys) {
            $x=ConvertFrom-Json $loadedCase
            & $broken[$key] $x.chargeCold
            MustRefuse {Assert-KmcCavalierChargeCold $coldReq $x $frozenSave} $key
        }
        foreach ($badCheckpoint in @(
            {param($x) $x.checkpoint.writes++}, {param($x) $x.checkpoint.manual.fileName='Manual_2_KMC_CAV_SPENT.zks'},
            {param($x) $x.checkpoint.before.marks=0}, {param($x) $x.checkpoint.inCombat=$false},
            {param($x) $x.strike.committed.armor.buff++}, {param($x) $x.strike.atSave.standard=0},
            {param($x) $x.strike.committed.faction='b'*32}, {param($x) $x.strike.committed.targetDamage++},
            {param($x) $x.checkpoint.requestedFrame--}, {param($x) $x.strike.committed.controls.requests++},
            {param($x) $x.strike.atSave.move=0}, {param($x) $x.strike.archive.standard=.1},
            {param($x) $x.strike.committed.move=0}, {param($x) $x.strike.archive.ticks=101000001}
        )) {
            $x=ConvertFrom-Json $frozenB
            & $badCheckpoint $x.combatFixture
            MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $x} "charge checkpoint $badCheckpoint"
        }
        $coldHash=Get-KmcCavalierDisplayPlanHash $coldReq.runId $coldReq.scenario $coldReq.commit $coldReq.dllSha256
        $coldBody=@($requestAst.FindAll({param($node)
            $node -is [Management.Automation.Language.IfStatementAst] -and
            $node.Clauses[0].Item1.Extent.Text.Contains("'cavalier-strike-cold'") -and
            $node.Clauses[0].Item2.Extent.Text.Contains('Invalid durable opponent.')
        },$true))
        if ($coldBody.Count -ne 1) {throw 'Cold guard not identified.'}
        $checkCold=[scriptblock]::Create('param($request) '+$coldBody[0].Extent.Text)
        $example=ConvertFrom-Json (ConvertTo-Json $coldReq -Depth 12)
        $example.cavalierCold.manual.gameId='11234567-89ab-cdef-9876-543210abcdef'
        $example.cavalierCold.manual.area='f'*32
        $example.cavalierCold.manual|Add-Member NoteProperty lastWriteTimeUtcTicks 0
        $example.cavalierCold.chargeTargetId='2123456789abcdef9876543210abcdef'
        & $checkCold $example
        Assert-KmcChargeLineage $example.runId $example.cavalierCold.producerRunId
        foreach ($suffix in '01','02','03','04','05','06','07') {
            $mismatched="cav02-strike-save-$suffix"
            if ($mismatched -cne $rid) { MustRefuse { Assert-KmcChargeLineage $example.runId $mismatched } "foreign producer $mismatched" }
        }
        $otherSave=if ($secondCharge) {'cav02-strike-save-01'} else {'cav02-strike-save-02'}
        MustRefuse {Assert-KmcChargeLineage $example.runId $otherSave} 'mixed charge attempts'
        MustRefuse {Assert-KmcChargeLineage 'cav02-strike-cold-07' 'cav02-strike-save-07'} 'foreign charge attempts'
        if ((Get-KmcCavalierDisplayMode $example $coldHash $prefs $screen) -cne 'matched') {throw 'Cold plan failed.'}
        $checks+=2
        foreach ($invalid in @(
            {param($x) $x.runId='cav02-strike-cold-07'},
            {param($x) $x.cavalierCold.producerRunId=if ($secondCharge) {'cav02-strike-save-01'} else {'cav02-strike-save-02'} }, {param($x) $x.scenario='cavalier-strike-save'},
            {param($x) $x.cavalierCold.producerRunId='cav02-challenge-spent-01'}, {param($x) $x.cavalierCold.chargeTargetId=''},
            {param($x) $x.cavalierCold.ownerId=$x.cavalierCold.chargeTargetId}, {param($x) $x.cavalierCold.manual.internalName='KMC_CAV_SPENT'}
        )) {
            $x=ConvertFrom-Json (ConvertTo-Json $example -Depth 12)
            & $invalid $x
            MustRefuse {& $checkCold $x} "charge cold admission $invalid"
        }
        MustRefuse { Get-KmcCavalierDisplayMode $example ('f'*64) $prefs $screen } 'charge cold wrong plan'
        MustRefuse { Get-KmcCavalierDisplayPlanHash 'cav02-strike-cold-07' $example.scenario $example.commit $example.dllSha256 } 'undeclared seventh cold attempt'
        MustRefuse { Get-KmcCavalierColdSource 'unused' $null 'cav02-challenge-spent-01' $snap.manual.sha256 -ChargeCheckpoint } 'charge cannot borrow spent Manual'
        $example.dllSha256='d'*64
        MustRefuse { Get-KmcCavalierDisplayMode $example $coldHash $prefs $screen } 'charge cold wrong package'
    }
    if ($tb) {
        $premature=ConvertFrom-Json $frozenB
        $premature.combatFixture.mounted.dismountReady=$false
        MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $premature} 'premature dismount'
    }
    if ($kind -in 'foot','ranger','dual','company') {
        foreach ($change in @(
            {param($x) $x.strike.placement.target='other'}, {param($x) $x.strike.placement.frame=110},
            {param($x) $x.strike.placement.actual[0]+=1}, {param($x) $x.strike.placement.atSpawn=@(1,1)},
            {param($x) $x.foe.distance=10.6483345; $x.strike.placement.actual[0]=10.6483345}
        )) {
            $badB=ConvertFrom-Json $frozenB
            & $change $badB.combatFixture
            MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $badB} "$kind placement $change"
        }
    }
    if ($kind -in 'dual','company') {
        $changes=if ($kind -eq 'dual') {
            @({param($x) $x.overlap.bHorse='horse'}, {param($x) $x.overlap.bBeforeCombat.resourceLeft=3},
              {param($x) $x.overlap.bLevels[10].classLevel=11}, {param($x) $x.overlap.bothUnmounted=$false},
              {param($x) $x.overlap.withdrawnExact=$false}, {param($x) $x.overlap.marks.count=1},
              {param($x) $x.overlap.secondCast.after.resourceLeft=4}, {param($x) $x.overlap.secondCast.finishedFrame=110},
              {param($x) $x.overlap.secondCast.unpaired=$false}, {param($x) $x.overlap.marks.unpaired=$false},
              {param($x) $x.strike.rolls[0].marks.unpaired=$false}, {param($x) $x.overlap.atHandoff.unpaired=$false},
              {param($x) $x.overlap.atHandoff.bBuff++}, {param($x) $x.strike.rolls[0].marks.aBuff=61},
              {param($x) $x.overlap.marks.b='rider'}, {param($x) $x.strike.rolls[0].damage[0].value=24})
        } else {
            @({param($x) $x.strike.ranger.noGrant=$false}, {param($x) $x.mounted.attacks[1].actor='rider'},
              {param($x) $x.mounted.attacks[1].onFoot=$false}, {param($x) $x.mounted.attacks[1].rolls[0].guestBonus=1},
              {param($x) $x.mounted.attacks[1].order.command++}, {param($x) $x.mounted.attacks[1].order.frame=151},
              {param($x) $x.mounted.attacks[1].order.after.manual='target'}, {param($x) $x.mounted.attacks[1].order.after.standard++},
              {param($x) $x.mounted.attacks[1].rolls[0].damageModifiers=@(@{value=3})}, {param($x) $x.mounted.attacks[1].rolls[0].frame=120},
              {param($x) $x.mounted.attacks[0].rolls[0].acBonuses=@()}, {param($x) $x.mounted.attacks[0].rolls[0].strikeArmor.active=$false})
        }
        foreach ($change in $changes) {
            $badB=ConvertFrom-Json $frozenB
            & $change $badB.combatFixture
            MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $badB} "$kind $change"
        }
    }
    if ($kind -ceq 'high') {
        $staleB=ConvertFrom-Json $frozenB
        $staleB.combatFixture.mounted.attacks[1].rolls[0].strikeArmor.active=$false
        MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $staleB} 'after-expiry bystander'
    }
    if ($kind -ceq 'stop') {
        $noInput=ConvertFrom-Json $frozenB
        $noInput.combatFixture.strike.refused.events=0
        $noInput.combatFixture.strike.refused.PSObject.Properties.Remove('evidence')
        $noInput.combatFixture.mounted.controlsBeforeDismount.refused=0
        $noInput.combatFixture.mounted.controlsAfterDismount.refused=0
        MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $noInput} 'no actual spent-input event'
        foreach ($mutate in @(
            {param($s) $s.refused.reason='Mounted Charge requires a rider who can act.'}, {param($s) $s.refused.code='NoPath'},
            {param($s) $s.refused.clicked=$true}, {param($s) $s.refused.events=0}, {param($s) $s.refused.casts=1},
            {param($s) $s.refused.evidence.actor='horse'}, {param($s) $s.refused.horse.move=1}, {param($s) $s.refused.frame=111},
            {param($s) $s.revoked=$false}, {param($s) $s.withoutAttack=$false}, {param($s) $s.stop.armed=$false},
            {param($s) $s.stop.moving=$false}, {param($s) $s.stop.charging=$false}, {param($s) $s.stop.standard=0},
            {param($s) $s.stop.frame=111}, {param($s) $s.stop.frame=117}, {param($s) $s.stop.order++},
            {param($s) $s.stop.buff=0}, {param($s) $s.handed=808}, {param($s) $s.lease.buffOutstanding=$true},
            {param($s) $s.lease.buffHandedToNative=$true}, {param($s) $s.result='Success'}, {param($s) $s.rolls=@($rollB)},
            {param($s) $s.riderAfter.standard=0}, {param($s) $s.stop.pair.generation++}, {param($s) $s.stop.ac=-2}
        )) {
            $badB=ConvertFrom-Json $frozenB
            & $mutate $badB.combatFixture.strike
            MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $badB} "interrupted charge $mutate"
        }
        continue
    }
    $positiveB=ConvertFrom-Json $frozenB
    if ($kind -ne 'miss') {
        $positiveB.combatFixture.strike.rolls[0].hit=$true
        $positiveB.combatFixture.strike.rolls[0].result='Hit'
        $positiveB.combatFixture.strike.rolls[0].d20=15
    }
    if ($kind -in 'ranger','foot','dual','company') {
        $packet=@{actor=$rollB.actor;target='target';roll=805;attack=804;rule=1551;damage=5;beforeDifficulty=5;frame=116}
        $positiveB.combatFixture.strike.rolls[0]|Add-Member NoteProperty packet $packet
        $proof=ConvertTo-Json $positiveB -Depth 22
        foreach ($change in @(
            {param($roll) $roll.packet.target='other'}, {param($roll) $roll.packet.actor='horse'}, {param($roll) $roll.packet.rule=0},
            {param($roll) $roll.packet.attack++}, {param($roll) $roll.packet.roll++}, {param($roll) $roll.packet.frame=114},
            {param($roll) $roll.packet.frame=119}, {param($roll) $roll.hit=$false}, {param($roll) $roll.packet.damage=-2},
            {param($roll) $roll.PSObject.Properties.Remove('packet')}
        )) {
            $badB=ConvertFrom-Json $proof
            & $change $badB.combatFixture.strike.rolls[0]
            MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $badB} "charge delivery $change"
        }
    }
    Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $positiveB
    $checks++
    if ($kind -eq 'foot') {
        foreach ($mutation in @(
            {param($s) $s.PSObject.Properties.Remove('order')}, {param($s) $s.order=801}, {param($s) $s.orderSettled=$false},
            {param($s) $s.unpaired=$false}, {param($s) $s.ability=$abilityB}, {param($s) $s.controls.requests=1},
            {param($s) $s.travel=0}, {param($s) $s.expiry=110}, {param($s) $s.expiredAC=-2}, {param($s) $s.success=$false},
            {param($s) $s.rolls[0].ac=0}, {param($s) $s.rolls[0].pair=$pair}, {param($s) $s.rolls[0].actor='horse'},
            {param($s) $s.rolls[0].charge=$false}, {param($s) $s.feature=0}, {param($s) $s.rolls[0].feature=0},
            {param($s) $s.acts[0].command++}, {param($s) $s.rolls[0].last++}, {param($s) $s.acts=@()}, {param($s) $s.rolls[0].damage=@()},
            {param($s) $s.rolls[0].sources=$bonusB}, {param($s) $s.rolls[0].stock[0].value=4}, {param($s) $s.rolls+=@($s.rolls[0])}
        )) {
            $badB=ConvertFrom-Json $frozenB
            & $mutation $badB.combatFixture.strike
            MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $badB} "on-foot $mutation"
        }
        continue
    }
    $failB=@{
        'self legal'={param($s) $s.self=$true}
        'friendly legal'={param($s) $s.ally=$true}
        'foe illegal'={param($s) $s.foe=$false}
        'wrong shell'={param($s) $s.shell=44}
        'borrowed command'={param($s) $s.rolls[0].order=44}
        'unrelated attack'={param($s) $s.rolls[0].attack=55}
        'replaced owner'={param($s) $s.pair.generation++}
        'mount roll'={param($s) $s.rolls[0].actor='horse'}
        'opportunity'={param($s) $s.rolls[0].opportunity=$true}
        'two rolls'={param($s) $s.rolls+=@($s.rolls[0])}
        'wrong stock bonus'={param($s) $s.rolls[0].stock[0].value=4}
        'duplicate stock entry'={param($s) $s.rolls[0].sources+=@($s.rolls[0].stock[0])}
        'foreign buff'={param($s) $s.handed=93}
        'lost AC lifetime'={param($s) $s.afterAC=2}
        'no payment'={param($s) $s.acts=@()}
        'refunded'={param($s) $s.riderAfter.standard=0}
        'horse charged'={param($s) $s.horseAfter.standard=6}
        'extra preparation'={param($s) $s.horsePrepares=1}
        'wrong damage'={param($s) $s.rolls[0].damage[0].value++}
        'unsettled owner'={param($s) $s.ownership.leaseDrained=$false}
        'two paths'={param($s) $s.lease.forcedPathCount=2}
        'separate rider movement'={param($s) $s.riderMoveCommand=$true}
        'no travel'={param($s) $s.travel[1][1]=0}
        'reversed phases'={param($s) $s.terminal=108}
    }
    if ($kind -in 'ranger','company') {
        $failB+=@{
            'foreign hire'={param($s) $s.registration.rider='other'}
            'unsettled party'={param($s) $s.registration.stages[1].registered=0}
            'unsettled state'={param($s) $s.registration.stages[0].state=$false}
            'inactive actor'={param($s) $s.registration.stages[0].active=$false}
            'changed rate'={param($s) $s.registration.stages[2].rate=99}
            'repeated XP'={param($s) $s.registration.stages[2].xp=0}
            'same update'={param($s) $s.registration.field=$s.registration.commit}
            'discontinuous levels'={param($s) $s.registration.stages[1].level=1}
        }
    }
    if ($kind -eq 'ranger') {
        $facts=@(@{guid='f053faad986631688defa003cd7bda0e';kind='MountCompanion';desired=$true},
            @{guid='26151090ad4744ea96dbb7e0537a4a7f';kind='MountState';desired=$true})
        $hold=@{owner=@{id='rider'};combatFixture=$b;controlOwners=@(@{unit='rider';facts=$facts},@{unit=$rr;facts=$facts},@{unit='main';facts=@()})}
        $ownerProof=ConvertTo-Json $hold -Depth 22
        if ((@(Get-KmcStrikeControlOwners $chargeRequest (ConvertFrom-Json $ownerProof)) -join '/') -cne "rider/$rr") {throw 'Unexpected owner set'}
        $checks++
        foreach ($change in @(
            {param($h) $h.controlOwners[1].unit='rider'}, {param($h) $h.controlOwners[0].unit=$rr},
            {param($h) $h.controlOwners[1].unit='other'}, {param($h) $h.controlOwners[0].facts[1].guid='a'*32},
            {param($h) $h.controlOwners[1].facts[1].desired=$false}, {param($h) $h.controlOwners[0].facts=@()},
            {param($h) $h.combatFixture.mounted.atMount.rider='other'}, {param($h) $h.combatFixture.runId='cav02-strike-low-01'}
        )) {
            $badOwner=ConvertFrom-Json $ownerProof
            & $change $badOwner
            MustRefuse {Get-KmcStrikeControlOwners $chargeRequest $badOwner} "Ranger owners $change"
        }
        $failB['early charge']={param($s) $s.ranger.ready=112}
        $failB['wrong damage']={param($s) $s.rolls[0].damage=@(@{value=3})}
        $failB+=@{
            'borrowed mark'={param($s) $s.markOwner=$rr}
            'Ranger level'={param($s) $s.ranger.levels[3].nextLevel=5}
            'Ranger feature'={param($s) $s.ranger.ordinary=$false}
            'non-Ranger'={param($s) $s.ranger.class='other'}
            'wrong master'={param($s) $s.ranger.master='rider'}
            'wrong pet'={param($s) $s.ranger.horse='horse'}
            'caster cleanup'={param($s) $s.ranger.bothUnmounted=$false}
            'changed equipment'={param($s) $s.ranger.handsRestored=$false}
            'Ranger handoff'={param($s) $s.seconds=0}
            'Ranger weapon'={param($s) $s.ranger.weapon='x'}
            'foreign armor exemption'={param($s) $s.rolls[0].ac=0}
            'foreign bonus'={param($s) $s.rolls[0].sources=@(@{blueprint='41015fdb0353c510c32210b0f3c52db9';value=2;id=45})}
            'other pair'={param($s) $s.rolls[0].pair.rider='rider'}
        }
    }
    if($tb){$failB['initiative']={param($s) $s.riderInit=$s.horseInit};$failB['settings']={param($s) $s.restored=$false}}
    else {$failB['expired penalty']={param($s) $s.expiredAC=-2}}
    if ($featureB) {$failB['wrong feature']={param($s) $s.rolls[0].sources[0].id=31}}
    if ($kind -in 'pounce','miss') {
        $failB['wrong damage']={param($s) $s.rolls[0].damage=@(@{value=6})}
        $failB+=@{
            'mark survived'={param($s) $s.rolls[0].targetMarks=1}
            'ledger survived'={param($s) $s.rolls[1].marks=1}
            'mark repaid'={param($s) $s.unmarked.resourceLeft=2}
            'lost mark proof'={param($s) $s.paid=0}
            'inherited contribution'={param($s) $s.rolls[1].sources=$s.rolls[0].sources}
            'residual Pounce'={param($s) $s.pounceAfter=1}
            'mount Pounce'={param($s) $s.horsePounce=$true}
            'not full attack'={param($s) $s.fullAttack=$false}
            'reused weapon attack'={param($s) $s.rolls[1].attack=$s.rolls[1].last=$s.rolls[0].attack}
            'reused roll'={param($s) $s.rolls[1].roll=$s.rolls[0].roll}
            'missing attack'={param($s) $s.rolls=@($s.rolls[0])}
            'out of order'={param($s) $s.rolls[1].frame=114}
            'foreign owner follow-up'={param($s) $s.rolls[1].actor='horse'}
            'missing plan entry'={param($s) $s.planned=1}
        }
    }
    if ($kind -in 'ranger','company','miss') {
        if ($kind -eq 'miss') {
            # 06007F2D classifies an unsuccessful AC roll by the contributing defense.
            foreach ($label in 'DodgeAC','ArmorAC','ShieldAC') {
                $classified=ConvertFrom-Json $frozenB
                $classified.combatFixture.strike.rolls[0].result=$label
                Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $classified
                $checks++
            }
            $adjusted=ConvertFrom-Json $frozenB
            $actual=$adjusted.combatFixture.strike.rolls[0]
            $actual.calculation.trueDeath=$false
            $actual.calculation.innerResult=-2
            $actual.calculation.concealment=-2
            $actual.calculation.flanking=2
            $actual.calculation.bab=6
            $actual.attackBonus=$actual.calculation.result=4
            Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $adjusted
            $checks++
            $actual.attackBonus=$actual.calculation.result=-2
            MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $adjusted} 'ignored difficulty floor'
        }
        $extraProof=ConvertFrom-Json $frozenB
        $extraProof.combatFixture.strike.rolls[0].armor.entries+=,@(808,'f36da144a379d534cad8e21667079066',25,2)
        Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $extraProof
        $checks++
        $extraProof.combatFixture.strike.rolls[0].armor.entries+=,@(808,'f36da144a379d534cad8e21667079066',0,-2)
        MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $extraProof} 'compensated or duplicated stock AC'
        $failB+=@{
            'missing armor'={param($s) $s.PSObject.Properties.Remove('armor')}
            'wrong buff instance'={param($s) $s.armor.buff++}
            'wrong armor subject'={param($s) $s.rolls[0].armor.actor='other'}
            'stock lingers'={param($s) $s.expiryArmor.entries+=,@(808,'f36da144a379d534cad8e21667079066',0,-2)}
            'defense changed'={param($s) $s.rolls[0].calculatedAC++}
        }
        if ($kind -eq 'miss') {
            $failB+=@{
                'hit instead of miss'={param($s) $s.rolls[0].hit=$true}
                'hidden damage'={param($s) $s.rolls[0]|Add-Member NoteProperty packet @{damage=1}}
                'inverted outcome'={param($s) $s.rolls[0].result='Hit'}
                'wrong miss class'={param($s) $s.rolls[0].result='Concealment'}
                'parried'={param($s) $s.rolls[0].result='Parried'}
                'unknown miss'={param($s) $s.rolls[0].result='Other'}
                'target too low'={param($s) $s.rolls[0].defense=$s.rolls[0].calculatedAC=12}
                'automatic result'={param($s) $s.rolls[0].autoMiss=$true}
                'other adjustment'={param($s) $s.rolls[0].adjustment++}
                'wrong target'={param($s) $s.defense.target='other'}
                'early release'={param($s) $s.defense.release=110}
                'defense retained'={param($s) $s.defense.removed=$false}
                'incorrect reversal'={param($s) $s.defense.after++}
                'later bonus'={param($s) $s.rolls[1].sources=$s.rolls[0].sources}
            }
        } else {
            $failB+=@{
                'missing stage'={param($s) $s.collateral=$s.collateral[0..5]}
                'foreign main across hire'={param($s) foreach ($row in $s.collateral) {$row.main='other'}}
                'wrong owner'={param($s) $s.collateral[1].owner='other'}
                'wrong inventory owner'={param($s) $s.collateral[1].items[0].actor='hire'}
                'different level'={param($s) $s.collateral[2].levels++}
                'private class stayed'={param($s) $s.collateral[3].private=$true}
                'auto changed'={param($s) $s.collateral[4].auto++}
                'income'={param($s) $s.collateral[5].rewards.money++}
                'main xp'={param($s) $s.collateral[5].rewards.mainXp++}
                'owner xp'={param($s) $s.collateral[5].rewards.riderXp++}
                'changed item count'={param($s) $s.collateral[6].items[0].count++}
                'replaced item'={param($s) $s.collateral[6].items[0].item++}
                'unseen equipment'={param($s) $s.ranger.PSObject.Properties.Remove('restoredItems')}
                'after swap'={param($s) $s.ranger.restoredItems[0].slot++}
                'pre-hire money'={param($s) $s.collateral[0].rewards.money++}
                'lost original item'={param($s) $s.collateral[0].items[0].item++}
                'reused identity'={param($s) foreach($c in $s.collateral[1..6]){$c.items[0].item=$c.items[1].item}; $s.ranger.restoredItems=$s.collateral[1].items}
                'reused slot'={param($s) foreach($c in $s.collateral[1..6]){$c.items[0].slot=$c.items[1].slot}; $s.ranger.restoredItems=$s.collateral[1].items}
                'wrong equipped slot'={param($s) foreach($c in $s.collateral[1..6]){$c.items[0].type='UsableSlot'}; $s.ranger.restoredItems=$s.collateral[1].items}
                'missing starter'={param($s) $s.collateral[1].items=$s.collateral[1].items[1..6]}
                'wrong starter owner'={param($s) foreach($c in $s.collateral[1..6]){$c.items[0].actor='rider'}; $s.ranger.restoredItems=$s.collateral[1].items}
            }
        }
    }
    $failB+=@{
        'total'={param($s) $s.rolls[0].attackBonus++}
        'missing calculation'={param($s) $s.rolls[0].PSObject.Properties.Remove('calculation')}
        'inconsistent calculation'={param($s) $s.rolls[0].calculation.flanking++}
    }
    foreach($mutation in $failB.GetEnumerator()){
        $badB=ConvertFrom-Json $frozenB
        & $mutation.Value $badB.combatFixture.strike
        MustRefuse {Assert-KmcCavalierCombatFixtureEvidence $chargeRequest $badB} "$kind $($mutation.Key)"
    }
}
Assert-KmcCavalierCombatFixtureEvidence $req (ConvertFrom-Json $serializedMounted)
$checks++
$finalControls = [pscustomobject]@{scenario='cavalier-challenge-mounted';registeredRelationshipShellCount=2;relationshipProcessBindingCount=2;nativeCastRequestCount=2;dispatchAcceptedCount=2;dispatchRejectedCount=0;cavalierIsolatedCold=(ConvertFrom-Json $serializedMounted)}
Assert-KmcMountedChallengeFinalControls $finalControls
$checks++
foreach ($field in @('nativeCastRequestCount','dispatchAcceptedCount','dispatchRejectedCount','registeredRelationshipShellCount','relationshipProcessBindingCount')) {
    $finalControls.$field++
    MustRefuse { Assert-KmcMountedChallengeFinalControls $finalControls } "unaccounted final $field"
    $finalControls.$field--
}
foreach ($field in @('registeredRelationshipShellCount','relationshipProcessBindingCount')) {
    foreach ($invalid in @(0,1,'2',$false,$null)) {
        $finalControls.$field=$invalid
        MustRefuse { Assert-KmcMountedChallengeFinalControls $finalControls } "invalid final $field"
    }
    $finalControls.$field=2
    $absent=ConvertFrom-Json (ConvertTo-Json $finalControls -Depth 18)
    $absent.PSObject.Properties.Remove($field)
    MustRefuse { Assert-KmcMountedChallengeFinalControls $absent } "missing final $field"
}
$mountedMutants=[ordered]@{
    'registry misidentifies the rider'={param($x) $x.mounted.atMount.riderKey='horse'}
    'retired attack surface'={param($x) $x.mounted.retiredHelpers=$true}
    'unsettled native process'={param($x) $x.mounted.unsettledShell=$true}
    'incorrectly reset shell total'={param($x) $x.mounted.controlsAfterDismount.shells=0}
    'missed process binding'={param($x) $x.mounted.controlsAfterMount.bindings=0}
    'separate Horse click'={param($x) $x.mounted.markedOrder.principal='horse'}
    'unrelated mounted dispatch'={param($x) $x.mounted.markedOrder.after.rider=2}
    'missing follow-through'={param($x) $x.mounted.markedOrder.after.horse=0}
    'duplicate dispatch'={param($x) $x.mounted.otherOrder.after.duplicates=1}
    'reused pair command'={param($x) $x.mounted.attacks[1].command=$x.mounted.attacks[0].command}
    'stopped before Horse rolled'={param($x) $x.mounted.markedOrder.stopFrame=110}
    'cast before mount'={param($x) $x.mounted.controlsBeforeMount.requests=1}
    'mount without dispatch'={param($x) $x.mounted.controlsAfterMount.accepted=0}
    'unexpected control during ordinary combat'={param($x) $x.mounted.controlsBeforeDismount.requests=2}
    'dismount refused'={param($x) $x.mounted.controlsAfterDismount.refused=1}
    'out of order delivery'={param($x) $x.mounted.controlEvents[1].sequence=1}
    'wrong delivered ability'={param($x) $x.mounted.controlEvents[1].ability=$x.mounted.dismountAbility}
    'wrong dismount target'={param($x) $x.mounted.controlEvents[2].target='horse'}
    'post-settlement request'={param($x) $x.mounted.controlEvents[2].frame=161}
    'missing accepted delivery'={param($x) $x.mounted.controlEvents[3].accepted=$false}
    'synthetic cast acceptance'={param($x) $x.mounted.controlEvents[0].accepted=$true}
    'cast remained on foot'={param($x) $x.beforeCommand.onFoot=$true}
    'wrong initiative mode'={param($x) $x.beforeCommand.turnBased=$true}
    'cast bound to different command'={param($x) $x.mounted.castCommand=32}
    'rider generation changed after click'={param($x) $x.mounted.atDelivery.generation=32}
    'Horse uses riders native action'={param($x) $x.mounted.attacks[1].action='RiderMelee'}
    'wrong rider at incoming AC event'={param($x) $x.mounted.attacks[5].rolls[0].mountedPair.rider='main'}
    'old pair reused'={param($x) $x.mounted.attacks[0].rolls[0].mountedPair.state='Unmounted'}
    'pet gains riders own damage'={param($x) $x.mounted.attacks[1].rolls[0].damageModifiers=$x.mounted.attacks[0].rolls[0].damageModifiers}
    'no native mounted attack'={param($x) $x.mounted.attacks[2].rolls=@()}
    'rider receives AC penalty from mark'={param($x) $x.mounted.attacks[4].rolls[0].acBonuses=$x.mounted.attacks[5].rolls[0].acBonuses}
    'weapon result belongs to another command'={param($x) $x.mounted.attacks[0].lastRoll=1234}
    'no native dismount'={param($x) $x.mounted.dismounted=$false}
    'selection restoration wrong'={param($x) $x.mounted.selectionAfter=@('horse')}
}
foreach ($name in $mountedMutants.Keys) {
    $copy=ConvertFrom-Json $serializedMounted
    & $mountedMutants[$name] $copy.combatFixture
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $req $copy } $name
}
foreach ($id in @('cav02-challenge-mounted-01','cav02-challenge-mounted-02')) {
    if ((Get-KmcCavalierDisplayPlanHash $id $req.scenario $req.commit $req.dllSha256) -cnotmatch '^[0-9a-f]{64}$') { throw 'Missing mounted plan.' }
    $checks++
}
$newId='cav02-challenge-mounted-03'
$correction=ConvertFrom-Json $serializedMounted.Replace($req.runId,$newId)
$correction.combatFixture.mounted | Add-Member NoteProperty returnRoute @{target='other';frame=113;checkedFrame=114
    firstDisplacement=3.1;separation=7.1;reach=3.15;bodyRadius=1.65;endpointDistance=2.8;clearSteps=6;connected=$true}
Test-CorrectionAdmission $req $correction $newId 'cav02-challenge-mounted-05'
$mountReq=ConvertFrom-Json (ConvertTo-Json $req -Depth 12)
$mountReq.runId=$newId
foreach ($fault in @(@('target','target'),@('frame',112),@('connected',$false),@('clearSteps',0),
    @('endpointDistance',3.3),@('bodyRadius',2.9),@('checkedFrame',113))) {
    $copy=ConvertFrom-Json (ConvertTo-Json $correction -Depth 16)
    $copy.combatFixture.mounted.returnRoute.($fault[0])=$fault[1]
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $mountReq $copy } "invalid mounted endpoint $($fault[0])"
}
$returnId='cav02-challenge-mounted-04'
$reroute=ConvertFrom-Json (ConvertTo-Json $correction -Depth 20).Replace($newId,$returnId)
$reroute.combatFixture.mounted.markedOrder | Add-Member NoteProperty travelSamples @(@(1,2,3,108),@(1,2,6.1,110))
$reroute.combatFixture.mounted.returnRoute | Add-Member -NotePropertyMembers @{sweptClear=$true;basis='radial';travel=2.6;candidates=3}
Test-CorrectionAdmission $req $reroute $returnId 'cav02-challenge-mounted-05'
$mountReq.runId=$returnId
foreach ($edit in @({param($x) $x.returnRoute.sweptClear=$false},{param($x) $x.markedOrder.travelSamples[1][3]=115},
    {param($x) $x.returnRoute.basis='unknown'},{param($x) $x.returnRoute.candidates=0},
    {param($x) $x.returnRoute.connected=$false},{param($x) $x.returnRoute.endpointDistance=3.2})) {
    $copy=ConvertFrom-Json (ConvertTo-Json $reroute -Depth 20)
    & $edit $copy.combatFixture.mounted
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $mountReq $copy } 'invalid mounted corridor'
}
$req.runId='cav02-challenge-types-01'
$req.scenario='cavalier-challenge-types'
$typeCase=ConvertFrom-Json $sample
$tf=$typeCase.combatFixture
foreach ($level in $tf.levels) { $level.challenge.resourceLeft=1 }
$tf | Add-Member NoteProperty dailyBeforeSetup (Grant 2 $tf.levels[-1].challenge.resourceLeft 0)
$tf | Add-Member NoteProperty dailyAfterSetup (Grant 2 2 0)
$tf.runId=$req.runId; $tf.foe.group="KMC.RuntimeHostile.$($req.runId)"; $tf.foe.blueprint='63276a7a516ffbf4abc8b94d0874200a'
$shared=@{level=1;hasFact=$true;conscious=$true;hostile=$true;noLoot=$true;noXp=$true;durability=0;hp=25}
$skeleton=$shared+@{id='target';blueprint=$tf.foe.blueprint;class='19a2d9e58d916d04db4cd7ad2c7a3ee2';fact='734a29b693e9ec346ba2951b27987e33'
    weapon='118fdd03e569a66459ab01a20af6811a';group=$tf.foe.group;undead=$true}
$construct=$shared+@{id='construct';blueprint='19a8d635157d1814fb55fe270e1b5ccc';class='fd66bdea5c33e5f458e929022322e6bf';fact='fd389783027d63343b4a5634bd81645f'
    weapon='10687d9b0cc29d54cb86a06c07f1400e';group=$tf.foe.group+'-bystander';undead=$false}
$flask='fd56596e273d1ff49a8c29cc9802ae6e'; $spell='ccecb2d7053d7d149bb1f295f54d1f30'
$ev=@{caseId='marked-splash';actor='rider';frame=112}
$flaskUse=@{blueprint=$spell;sourceItem=420}
$equipped=@{exactSlot=$true;exactInventoryResident=$true;exactRiderCollection=$true;item=420}
$rawSlots=@(@{slot=55;item=0},@{slot=56;item=22})
$second=New-IndependentCast 'rider' 'construct' 1 130
$second.before=Grant 2 1 0; $second.after=Grant 2 0 1
$xp=$tf.afterCombat.riderXp
$terminalLevels=@(foreach ($n in 6..19) {
    $beforeXp=$xp; $xp+=$n*100; $max=1+[int][Math]::Floor(($n-1)/3)
    @{level=$n;classLevel=$n;xpBefore=$beforeXp;threshold=$xp;xpAfter=$xp;rate=100;demanding=($n -ge 12);
        builder=@{class='CavalierClass';mode='LevelUp';nextLevel=$n};challenge=(Grant $max 0 0)}
})
$tf | Add-Member NoteProperty types @{
    undead=$skeleton;construct=$construct;traceComplete=$true;otherRemoved=$true;livingConstruct=$true
    item=@{blueprint=$flask;rider='rider';requestedCount=2;quickSlotsBefore=$rawSlots;quickSlotsAfter=$rawSlots;ownedItemReleased=$true
        noOwnedItemResident=$true;slotOriginallyEmpty=$true;slotRestored=$true;disposed=$true;stacked=($equipped+@{count=2});beforeCleanup=($equipped+@{count=1})}
    area=@{actor='rider';main='construct';nativeSelector='Kingmaker.UnitLogic.Abilities.Components.AbilityTargetsAround';radius=1.524;distance=1.3
        selectionBefore=@('main','rider');selectionAfter=@('main','rider');resolved='construct'
        shell=@{executor='rider';identity=83;process=85;spell=$flaskUse;started=$true;acted=$true;finished=$true;processEnded=$true;ignoreCooldown=$false}
        startFrame=110;endFrame=120;command=83;item=420;process=85;context=86;acted=$true;before=2;after=1;hpBefore=25;hpAfter=24;otherUnitsInArea=0
        events=@(($ev+@{kind='action-before';identity=83;shell=@{spell=$flaskUse}}),
            ($ev+@{kind='cast-after';target='construct';ability=$flaskUse;process=85;context=86;spellFailed=$false;arcaneFailed=$false}),
            ($ev+@{kind='item-spend-before';identity=420;blueprint=$flask;count=2}),($ev+@{kind='item-spend-after';identity=420;blueprint=$flask;count=1;result=$true}))
        errors=@();damage=@(@{actor='rider';victim='target';main='construct';spell=$spell;marked='target';challengeModifiers=@();rule=751;frame=114
            weaponAttack=$false;fake=$false;item=420;context=86;beforeDifficulty=1;damage=1})}
    secondCast=$second;closures=@(@{caster='rider';target='target';reason='Invalidated';frame=121},@{caster='rider';target='construct';reason='CombatEnded';frame=140})
    withdrawFrame=136;endFrame=142;afterCombatEnd=(Grant 2 0 0);terminalLevels=$terminalLevels;final=(Grant 7 0 0)
    finalOwner=@{id='rider';characterLevel=19;classes=@('CavalierClass:19');rank=19;ownedPets=1
        pet=@{id='horse';master='rider';blueprint='4016c7db400ab721ff125aef9e65e202';characterLevel=15;classLevel=15;canLevelUp=$false}}}
$serializedTypes=ConvertTo-Json -Depth 18 $typeCase
Assert-KmcCavalierCombatFixtureEvidence $req (ConvertFrom-Json $serializedTypes)
$checks++
$typeMutants=[ordered]@{
    'setup discontinuity'={param($x) $x.dailyBeforeSetup.resourceLeft=0}
    'setup missing use'={param($x) $x.dailyAfterSetup.resourceLeft=1}
    'first cast started short'={param($x) $x.beforeCommand.resourceLeft=1; $x.debits[1].before=1; $x.afterCommand.resourceLeft=0}
    'second cast reused first'={param($x) $x.types.secondCast.command=$x.command; foreach ($e in $x.types.secondCast.events+$x.types.secondCast.debits){$e.command=$x.command}}
    'replenished between casts'={param($x) $x.types.secondCast.before.resourceLeft=2}
    'level twelve silently refreshed'={param($x) $x.types.terminalLevels[6].challenge.resourceLeft=4}
    'refill only at final'={param($x) $x.types.final.resourceLeft=7}
    'item click selected skeleton'={param($x) $x.types.area.resolved='target'}
    'item control changed selection'={param($x) $x.types.area.selectionAfter=@('rider')}
    'unexecuted flask shell'={param($x) $x.types.area.shell.acted=$false}
    'flask process still active'={param($x) $x.types.area.shell.processEnded=$false}
    'unrelated flask command'={param($x) $x.types.area.shell.identity=21}
    'flask bypassed cooldown'={param($x) $x.types.area.shell.ignoreCooldown=$true}
    'mammoth named skeleton'={param($x) $x.foe.blueprint='e7aa96d15a45238438ae4cfb476f6bb9'}
    'construct missing native type'={param($x) $x.types.construct.hasFact=$false}
    'typed target uses different natural weapon'={param($x) $x.types.undead.weapon=$x.types.construct.weapon}
    'terminal Horse did not finish its granted native levels'={param($x) $x.types.finalOwner.pet.classLevel=12}
    'terminal Horse has an outstanding level'={param($x) $x.types.finalOwner.pet.canLevelUp=$true}
    'terminal Horse lost its actual master'={param($x) $x.types.finalOwner.pet.master='main'}
    'native level nineteen capped at six'={param($x) $x.types.terminalLevels[13].challenge.resourceMax=6}
    'unrelated actor inside splash'={param($x) $x.types.area.otherUnitsInArea=1}
    'native cast targeted marked creature directly'={param($x) $x.types.area.events[1].target='target'}
    'item spend repeated'={param($x) $x.types.area.events+=@($x.types.area.events[3])}
    'spent a different flask'={param($x) $x.types.area.events[2].identity=77}
    'marked splash has a weapon source'={param($x) $x.types.area.damage[0].weaponAttack=$true}
    'area from wrong process'={param($x) $x.types.area.damage[0].context=88}
    'marked splash gains five'={param($x) $x.types.area.damage[0].beforeDifficulty=6}
    'splash mark lost'={param($x) $x.types.area.damage[0].marked='construct'}
    'flask remains in quick slot'={param($x) $x.types.item.quickSlotsAfter[0].item=420}
    'removal masquerades as combat end'={param($x) $x.types.closures[1].reason='Invalidated'}
    'independent cast lacks the native writer'={param($x) $x.types.secondCast.debits[0].PSObject.Properties.Remove('writer')}
    'second cast charged the first creature'={param($x) $x.types.secondCast.debits[0].target='target'}
    'combat end manufactured a daily use'={param($x) $x.types.afterCombatEnd.resourceLeft=1}
    'wrong end order'={param($x) $x.types.withdrawFrame=143}
}
foreach ($name in $typeMutants.Keys) {
    $copy=ConvertFrom-Json $serializedTypes
    & $typeMutants[$name] $copy.combatFixture
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $req $copy } $name
}
foreach ($id in @('cav02-challenge-types-01','cav02-challenge-types-02')) {
    if ((Get-KmcCavalierDisplayPlanHash $id $req.scenario $req.commit $req.dllSha256) -cnotmatch '^[0-9a-f]{64}$') { throw 'Missing typed encounter plan.' }
    $checks++
}
$newId='cav02-challenge-types-03'
$correction=ConvertFrom-Json $serializedTypes.Replace($req.runId,$newId)
$correction.combatFixture.types | Add-Member NoteProperty readiness @(109,110)
$trace=$correction.combatFixture.types.area
$edge=@{actor='rider';target='construct';command=83;exact=$true;item=420;distance=6.1;handsBusy=$false;canAct=$true;animation=0}
$trace | Add-Member NoteProperty boundaries @(($edge+@{frame=110;acted=$false;finished=$false;itemCount=2}),
    ($edge+@{frame=120;acted=$true;finished=$true;itemCount=1;process=85;processEnded=$true;result='Success'}))
$trace | Add-Member NoteProperty endEvents @(($edge+@{frame=118;acted=$true;process=85;result='Success'}))
Test-CorrectionAdmission $req $correction $newId 'cav02-challenge-types-08'
$typeReq=ConvertFrom-Json (ConvertTo-Json $req -Depth 12)
$typeReq.runId=$newId
$typedEdges=[ordered]@{
    'no consecutive update'={param($x) $x.readiness[0]=110}
    'borrowed call'={param($x) $x.area.endEvents[0].command=84}
    'different actor'={param($x) $x.area.boundaries[0].actor='other'}
    'wrong item'={param($x) $x.area.boundaries[1].item=99}
    'missing process'={param($x) $x.area.boundaries[1].process=0}
    'interrupted'={param($x) $x.area.endEvents[0].result='Interrupt'}
    'no payment'={param($x) $x.area.boundaries[1].itemCount=2}
}
foreach ($name in $typedEdges.Keys) {
    $copy=ConvertFrom-Json (ConvertTo-Json $correction -Depth 20)
    & $typedEdges[$name] $copy.combatFixture.types
    MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $typeReq $copy } $name
}
$areaId='cav02-challenge-types-04'
$isolated=ConvertFrom-Json (ConvertTo-Json $correction -Depth 20).Replace($newId,$areaId)
$isolated.combatFixture.types | Add-Member NoteProperty itemSettledFrame 120
$isolated.combatFixture.types | Add-Member NoteProperty projectedBodies 1.1
$two=@{count=2;targets=@('target','construct');bodyRadius=1.1;horizontal=1.3}
$isolated.combatFixture.types.area | Add-Member -NotePropertyMembers @{beforeSelector=($two+@{frame=110});afterSelector=($two+@{frame=120})}
Test-CorrectionAdmission $req $isolated $areaId 'cav02-challenge-types-08'
$withdrawId='cav02-challenge-types-05'
$withdrawn=ConvertFrom-Json (ConvertTo-Json $isolated -Depth 20).Replace($areaId,$withdrawId)
$modern=$withdrawn.combatFixture.types
$modern | Add-Member -NotePropertyMembers @{combatBetween=$true;markedBetween='construct'}
$modern | Add-Member NoteProperty withdrawals @(foreach ($unit in $modern.undead,$modern.construct) {
    @{frame=136;rider='rider';target=$unit.id;group=$unit.group;faction='6e3318c9f3f1b044c8e72823ba2f9000'
      memoryRemoved=$true;conscious=$true;registered=$true;hostile=$false}
})
Test-CorrectionAdmission $req $withdrawn $withdrawId 'cav02-challenge-types-08'
$refreshId='cav02-challenge-types-06'
$refreshed=ConvertFrom-Json (ConvertTo-Json $withdrawn -Depth 20).Replace($withdrawId,$refreshId)
foreach ($row in $refreshed.combatFixture.types.withdrawals) {
    $row | Add-Member -NotePropertyMembers @{unitAttacksPlayer=$false;cachedPlayer=$true;immediateHostile=$true;observedFrame=142;cachedCount=0}
}
Test-CorrectionAdmission $req $refreshed $refreshId 'cav02-challenge-types-08'
$deliveryId='cav02-challenge-types-07'
$delivered=ConvertFrom-Json (ConvertTo-Json $refreshed -Depth 20).Replace($refreshId,$deliveryId)
$flaskArea=$delivered.combatFixture.types.area
$flaskArea | Add-Member NoteProperty delivery ([pscustomobject]@{
    actor='rider';target='construct';item=420;process=85;context=86;command=83
    roll=906;projectile=908;d20=14;hit=$true;result='Hit';branch='hit';unit='construct';missTarget=$false
    aim=@(10,0,20);impact=@(10,0,20);eye=@(10,1,20);center=@(10,1,20)
    rollFrame=112;frame=114;selectFrame=114;completedFrame=114
    recipients=@(@{target='target';frame=114},@{target='construct';frame=114})
})
$primary=ConvertFrom-Json (ConvertTo-Json $flaskArea.damage[0])
$primary.rule=752; $primary.victim='construct'; $primary.damage=4; $primary.beforeDifficulty=4
$flaskArea.damage+=@($primary)
$flaskArea.shell | Add-Member NoteProperty result 'Success'
foreach ($damage in $flaskArea.damage) {
    $flaskArea.events+=@([pscustomobject]@{caseId='marked-splash';kind='damage';sourceAbility=$spell;frame=114
        actor='rider';identity=$damage.rule;target=$damage.victim;damage=$damage.damage})
}
Test-CorrectionAdmission $req $delivered $deliveryId 'cav02-challenge-types-08'
$mixed=ConvertFrom-Json (ConvertTo-Json $refreshed -Depth 20)
$mixed.combatFixture.types.withdrawals[1].cachedPlayer=$false
$typeReq.runId=$refreshId
Assert-KmcCavalierCombatFixtureEvidence $typeReq $mixed
$checks++
$refreshFaults=@(
    {param($x) $x.withdrawals[0].unitAttacksPlayer=$true},{param($x) $x.withdrawals[1].cachedPlayer='false'},
    {param($x) $x.withdrawals[0].immediateHostile='true'},{param($x) $x.withdrawals[0].cachedCount=1},
    {param($x) $x.withdrawals[1].observedFrame=141},{param($x) $x.withdrawals[0].PSObject.Properties.Remove('cachedCount')},
    {param($x) $x.endFrame=136; $x.closures[1].frame=136; foreach ($w in $x.withdrawals) { $w.observedFrame=136 }})
$withdrawalFaults=@(
    {param($x) $x.combatBetween=$false},{param($x) $x.markedBetween='target'},{param($x) $x.markedBetween=$null},
    {param($x) $x.withdrawals=@()},{param($x) $x.withdrawals[0].target='construct'},
    {param($x) $x.withdrawals[1].group=$x.undead.group},{param($x) $x.withdrawals[1].rider='main'},
    {param($x) $x.withdrawals[1].frame=141},{param($x) $x.withdrawals[0].faction='wrong'},
    {param($x) $x.withdrawals[0].memoryRemoved=$false},{param($x) $x.withdrawals[1].conscious=$false},
    {param($x) $x.withdrawals[1].registered=$false},{param($x) $x.withdrawals[0].hostile=$true})
$selectorFaults=@(
    {param($x) $x.area.PSObject.Properties.Remove('beforeSelector')},{param($x) $x.area.PSObject.Properties.Remove('afterSelector')},
    {param($x) $x.projectedBodies=1.4},{param($x) $x.area.beforeSelector.targets[0]='other'},{param($x) $x.area.afterSelector.count=3},
    {param($x) $x.area.beforeSelector.horizontal=1},{param($x) $x.area.afterSelector.frame=119},
    {param($x) $x | Add-Member NoteProperty missingSplash $true},{param($x) $x.itemSettledFrame=122},
    {param($x) $x.area.damage=@()},{param($x) $x.area.endEvents[0].result='Interrupt'},
    {param($x) $x.item.slotRestored=$false},{param($x) $x.area.boundaries[1].finished=$false},
    {param($x) $x.area.boundaries=@()},{param($x) $x.area.boundaries[1].frame=109})
$deliveryFaults=@(
    {param($x) $x.area.events[2].frame=113},{param($x) $x.area.events[3].frame=115},
    {param($x) $x.area.shell.result='Interrupt'},{param($x) $x.area.hpBefore=0},
    {param($x) $x.area.events+=@($x.area.events[4])},{param($x) $x.area.events=$x.area.events[0..4]},
    {param($x) $x.area.events[4].identity=22},{param($x) $x.area.events[4].frame=115},
    {param($x) $x.area.events[4].damage=4},{param($x) $x.area.events[4].target='construct'},
    {param($x) $x.area.PSObject.Properties.Remove('delivery')},
    {param($x) $x.area.delivery.roll=0},{param($x) $x.area.delivery.d20='14'},
    {param($x) $x.area.delivery.projectile=0},{param($x) $x.area.delivery.hit='true'},
    {param($x) $x.area.delivery.result='Miss'},{param($x) $x.area.delivery.branch='miss'},
    {param($x) $x.area.delivery.actor='main'},{param($x) $x.area.delivery.target='target'},
    {param($x) $x.area.delivery.item=442},{param($x) $x.area.delivery.command=82},
    {param($x) $x.area.delivery.process=82},{param($x) $x.area.delivery.context=82},
    {param($x) $x.area.delivery.rollFrame=115},{param($x) $x.area.delivery.completedFrame=115},
    {param($x) $x.area.delivery.PSObject.Properties.Remove('completedFrame')},
    {param($x) $x.area.delivery.impact[2]=0},{param($x) $x.area.delivery.center[0]=1},
    {param($x) $x.area.delivery.recipients[1].target='main'},
    {param($x) $x.area.delivery.recipients[0].target='construct'},
    {param($x) $x.area.delivery.recipients[0].frame=119},
    {param($x) $x.area.delivery.recipients=@()},{param($x) $x.area.damage[1].context=81},
    {param($x) $x.area.damage[1].frame=111},{param($x) $x.area.damage[1].actor='other'})
foreach ($receipt in $isolated,$withdrawn,$refreshed,$delivered) {
    $typeReq.runId=$receipt.combatFixture.runId
    $json=ConvertTo-Json $receipt -Depth 20
    foreach ($name in $typeMutants.Keys) {
        $copy=ConvertFrom-Json $json
        & $typeMutants[$name] $copy.combatFixture
        MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $typeReq $copy } "$($typeReq.runId) $name"
    }
    $edits=$selectorFaults+@($typedEdges.Values)
    if ($typeReq.runId -cin @($withdrawId,$refreshId,$deliveryId)) { $edits+=$withdrawalFaults }
    if ($typeReq.runId -cin @($refreshId,$deliveryId)) { $edits+=$refreshFaults }
    if ($typeReq.runId -ceq $deliveryId) { $edits+=$deliveryFaults }
    foreach ($edit in $edits) {
        $copy=ConvertFrom-Json $json
        & $edit $copy.combatFixture.types
        MustRefuse { Assert-KmcCavalierCombatFixtureEvidence $typeReq $copy } "$($typeReq.runId) $edit"
    }
}
# Even an independently proven miss must raise a failure. Only the fully checked
# receipt reaches the final rejection. All incomplete variations must fail earlier.
$miss=ConvertFrom-Json (ConvertTo-Json $delivered -Depth 20)
$miss.combatFixture.types | Add-Member NoteProperty missingSplash $true
$a=$miss.combatFixture.types.area
$a.damage=@($a.damage[1]);$a.damage[0].damage=1;$a.damage[0].beforeDifficulty=1;$a.hpAfter=$a.hpBefore
$a.events=$a.events[0,1,2,3,5]; $a.events[4].damage=1
$v=$a.delivery
$v.recipients=@($v.recipients[1]);$v.result='Miss';$v.hit=$false;$v.branch='miss';$v.d20=3
$v.missTarget=$true;$v.unit=$null;$v.impact=@(10.8,0,20);$v.center=@(10.8,0,20)
$missJson=ConvertTo-Json $miss -Depth 20
$expected='Displaced flask miss. All independent controls verified. Types remains FAIL.'
foreach ($old in @((ConvertFrom-Json $serializedTypes),$correction,$isolated,$withdrawn,$refreshed)) {
    $prior=ConvertFrom-Json (ConvertTo-Json $old -Depth 20)
    $prior.combatFixture.types | Add-Member NoteProperty missingSplash $true
    $typeReq.runId=$prior.combatFixture.runId
    $reason=$null
    try { Assert-KmcCavalierCombatFixtureEvidence $typeReq $prior } catch { $reason=$_.Exception.Message }
    if ($reason -cne 'Historical evidence cannot establish a displaced miss.') { throw "Unexpected historical classification $reason" }
    $checks++
}
$typeReq.runId=$deliveryId
$untouched={param($x)}
foreach ($edit in @(
    $untouched,
    {param($x) $x.types.area.events+=@($delivered.combatFixture.types.area.events[4])},
    {param($x) $x.types.area.hpBefore='25'; $x.types.area.hpAfter=25},
    {param($x) $x.types.area.events[3].frame=116},
    {param($x) $x.PSObject.Properties.Remove('controlIdentityAfter')},
    {param($x) $x.controlIdentityAfter.featureIdentities[0]='other'},
    {param($x) $x.types.area.delivery.impact=$x.types.area.delivery.aim;$x.types.area.delivery.center=$x.types.area.delivery.aim},
    {param($x) $x.types.area.delivery.recipients+=@(@{target='target';frame=114})},
    {param($x) $x.types.area.delivery.missTarget=$false},
    {param($x) $x.types.area.delivery.result='Concealment'},
    {param($x) $x.types.withdrawals[0].hostile=$true},
    {param($x) $x.types.finalOwner.pet.master='other'},
    {param($x) $x.types.terminalLevels[7].challenge.resourceLeft=1},
    {param($x) $x.types.final.resourceLeft=1},
    {param($x) $x.types.closures[1].reason='Invalidated'},
    {param($x) $x.cleanup.factionRemoved=$false},
    {param($x) $x.types.PSObject.Properties.Remove('missingSplash')})) {
    $copy=ConvertFrom-Json $missJson
    & $edit $copy.combatFixture
    $reason=$null
    try { Assert-KmcCavalierCombatFixtureEvidence $typeReq $copy } catch { $reason=$_.Exception.Message }
    if (!$reason -or (($reason -ceq $expected) -ne [object]::ReferenceEquals($edit,$untouched))) {
        throw "Displaced miss rejection differs for $edit -- $reason"
    }
    $checks++
}
Write-Host "PASS Cavalier combat fixture reader and selection checks $checks"
