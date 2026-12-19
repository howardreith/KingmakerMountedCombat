[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Synthetic reader cases for cavalier-tactician-combat (review R4.4, C03A-2). Only the live game produces qualification evidence;
# no native run of this scenario exists yet. The synthetic evidence is built only from the fields the production driver writes: the
# writer/reader field-agreement checks below extract each record type's fields from the C# writers and require the synthetic record
# to carry exactly those, and every field the reader reads to be one the writers write (or a named request, source or shared fixture
# field). Under strict mode a field the reader reads that the synthetic record lacks fails the valid case.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }

$std = 'f7b00160924a01a3b4abe63e91a3b2d4'; $swiftParent = '69cd01dcac2541e62de735eb8ae366b0'
$TT = 'd26eb8ab2aabd0e45a4d7eec0340bbce'; $OF = '422dab7309e1ad343935f33a4d6e9f11'
$ttStd = '79c04afbdb3e34079666087082c4721d'; $ttSwift = '815aa2a7834186dbacc8a68c88482f61'; $ttBuff = 'dcfb8dcde6d6a4e72e6216b4be920ebd'
$ofSwift = '9232c700560df7468c9d6578676bb8c1'; $ofStd = '6d371f856985ec3212b6381f86128f4d'
$challenge = 'baafaf605cf7ae6d09d4f054690406c5'
$src = [ordered]@{ producerRunId='cav02-foundation-horse-01';ownerId='rider';petId='horse';mainId='main'
    manual=@{sha256='eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'} }
function New-Request([string]$Scenario, [string]$Run) { [ordered]@{runId=$Run;scenario=$Scenario;commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src} }
$ordinary = [ordered]@{id='main';blueprint=('a'*32);characterLevel=1;classes=@('fighter:1');featureCount=1;features=@('armour');featureIdentities=@('aa|1||armour');cavalierLevel=0;hasPet=$false}

# TacticianFacts, field for field.
function Unit([string]$Id, [string[]]$Feats = @(), [object[]]$Shares = @(), [int]$Pool = 0, [int]$PoolMax = 1) {
    [ordered]@{id=$Id;cavalier=0;character=1;tactician=$false;greater=$false;master=$false;pool=$Pool;poolMax=$PoolMax;picks=@();feats=@($Feats);featFacts=@($Feats | ForEach-Object { "$_/1" })
        shares=@($Shares);visible=@();variantFeats=@();standard=0.0;swift=0.0;conscious=$true;position=@(-24.0,7.3,13.2)}
}
function VariantFeat([string]$Variant, [string]$Parent, [string]$Feat, [string]$Action, [string]$State) { [ordered]@{variant=$Variant;parent=$Parent;feat=$Feat;action=$Action;state=$State} }
# A's level records 1 to 9 (Tandem Trip at 1, Outflank at 9; the pool stays at one use while levelling raises the maximum).
function Level([int]$L, [int]$Pool = 1) {
    $r = Unit 'hireA' @() @() $Pool (1 + [Math]::Floor($L / 5))
    $r.cavalier = $L; $r.character = $L; $r.tactician = $true; $r.greater = $L -ge 9
    $r.picks = @("1:$TT"); if ($L -ge 9) { $r.picks += "9:$OF" }
    $held = if ($L -ge 9) { @($OF,$TT) } else { @($TT) }
    $r.feats = @($held | ForEach-Object { "$_/7" }); $r.featFacts = @($r.feats | ForEach-Object { "$_/1" })
    if ($L -lt 9) { $r.visible = @("${std}:shown", "${ttStd}:castable"); $r.variantFeats = @(VariantFeat $ttStd $std $TT 'Standard' 'castable') }
    else { $r.visible = @("${std}:hidden", "${swiftParent}:shown", "${ofSwift}:castable", "${ttSwift}:castable")
        $r.variantFeats = @((VariantFeat $ofSwift $swiftParent $OF 'Swift' 'castable'), (VariantFeat $ttSwift $swiftParent $TT 'Swift' 'castable')) }
    $r
}
function HireB {
    $h = Unit 'hireB' @("$TT/8") @() 1 1
    $h.cavalier = 1; $h.tactician = $true; $h.picks = @("1:$TT")
    $h.visible = @("${std}:shown", "${ttStd}:castable"); $h.variantFeats = @(VariantFeat $ttStd $std $TT 'Standard' 'castable')
    $h
}
# TacticianShares, TacticianEveryShare and TacticianRange, field for field.
function Share([string]$Caster, [double]$Remaining) { [ordered]@{feat=$TT;caster=$Caster;buff=$ttBuff;remaining=$Remaining;carries=$false;carried=0} }
function Every([string]$Id, [object[]]$Shares) { [ordered]@{id=$Id;shares=@($Shares)} }
function Row([string]$Id, [bool]$In, [string]$Refusal, [bool]$IsCaster = $false, [bool]$Ally = $true) {
    [ordered]@{id=$Id;isCaster=$IsCaster;ally=$Ally;conscious=$true;blind=$false;casterHidden=$false;distance=3.0;corpulence=0.5;inRange=$In;los=$true;refusal=$Refusal}
}
# TacticianActions, field for field, with the native predicates of the given cooldowns (no restriction, no running move).
function Actions([double]$Standard, [double]$Move, [double]$Swift) {
    $usedStandard = $Standard -gt 0; $usedTwo = $Move -gt 3; $usedOne = $Move -gt 0
    $hasStandard = !$usedStandard -and !$usedTwo; $hasMove = if ($usedStandard) { !$usedOne } else { !$usedTwo }
    [ordered]@{standard=$Standard;move=$Move;swift=$Swift;blockStandard=!$hasStandard;blockMove=!$hasMove;blockSwift=($Swift -gt 0);hasStandard=$hasStandard
        hasMove=$hasMove;hasSwift=($Swift -le 0);standardRestricted=$false;moveRestricted=$false;moveRunning=$false;surprising=$false;canAct=$true;inCombat=$true;stateCanAct=$true;nauseated=$false}
}
# TacticianPools and TacticianTurn, field for field.
function Pools([string]$Id, [int]$T, [int]$TMax, [int]$C, [int]$CMax, $Mark = $null, [int]$Marks = 0) { [ordered]@{id=$Id;tactician=$T;tacticianMax=$TMax;challenge=$C;challengeMax=$CMax;mark=$Mark;marks=$Marks} }
function Turn([int]$Round, [string]$Unit, [int]$Token, [string]$Status = 'Acting') { [ordered]@{turnBased=$true;round=$Round;unit=$Unit;status=$Status;token=$Token;acting=($Status -ceq 'Acting')} }
# ChallengeActObservation's act event, field for field.
function Act([string]$Actor, [string]$Target, [string]$Type) { [ordered]@{actor=$Actor;target=$Target;command=4242;frame=900;tick=1000;actionType=$Type} }
$rangeA = @((Row 'rider' $true 'None'),(Row 'horse' $false 'OutOfRange'),(Row 'hireA' $true 'Caster' $true),(Row 'hireAHorse' $false 'OutOfRange'),
    (Row 'hireB' $true 'None'),(Row 'hireBHorse' $false 'OutOfRange'),(Row 'main' $false 'OutOfRange'),(Row 'foe' $true 'Hostile' $false $false))
$rangeB = @((Row 'rider' $true 'None'),(Row 'horse' $false 'OutOfRange'),(Row 'hireA' $true 'None'),(Row 'hireAHorse' $false 'OutOfRange'),
    (Row 'hireB' $true 'Caster' $true),(Row 'hireBHorse' $false 'OutOfRange'),(Row 'main' $false 'OutOfRange'),(Row 'foe' $true 'Hostile' $false $false))
$everyA = @((Every 'rider' @(Share 'hireA' 42.0)), (Every 'hireB' @(Share 'hireA' 42.0)))
# The refused form is not written by hand: native ForceFinishForTurnBased on a genuine command (the lease probe) says what it leaves.
$refusal = ConvertFrom-StringData ((& (Get-Process -Id $PID).Path -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-CavalierTacticianCombatLease.ps1') -NativeRefusal | Select-Object -Last 1) -replace ';', "`n")
Check ($refusal.acted -ceq 'True' -and $refusal.finished -ceq 'True' -and $refusal.result -ceq 'Success' -and $refusal.events -ceq '0') 'a natively refused command ends acted, finished and Success without an act event (UnitCommand.ForceFinish)'
# TacticianCombatCommand, field for field. Paid: acted with its event; refused: the native refusal state.
function Command([string]$Kind, [string]$Caster, [string]$Ability, [string]$Target, [string]$Type, $Before, $After, $PoolsBefore, $PoolsAfter, [bool]$Paid,
        [int]$Round, [int]$Token, $Range, $EveryBefore, $EveryAfter) {
    [ordered]@{kind=$Kind;caster=$Caster;ability=$Ability;target=$Target;abilityAction=$Type;runtimeAction=$Type;available=$true;canTarget=$true;range=@($Range)
        turnBefore=(Turn $Round $Caster $Token);nativeBefore=$Before;poolsBefore=$PoolsBefore;everyBefore=@($EveryBefore);gameSecondsBefore=43210.0;commandType=$Type
        runFault=$null;interruptedUnfinished=$false;planned='';settled=$true;pendingFrames=3;ignoreCooldown=$false;enoughClose=$true;foeDistance=9.5;acts=@($(if ($Paid) { Act $Caster $Target $Type }));dispatchFrame=880;acted=($Paid -or $refusal.acted -ceq 'True');finished=($Paid -or $refusal.finished -ceq 'True');result=$(if ($Paid) { 'Success' } else { $refusal.result })
        commandSpell=$Ability;commandExecutor=$Caster;finishFrame=920;gameSecondsAfter=43210.0;turnAfter=(Turn $Round $Caster $Token);nativeAfter=$After
        poolsAfter=$PoolsAfter;everyAfter=@($EveryAfter)}
}
$shareFirst = [ordered]@{actor='hireA';turn=(Turn 1 'hireA' 101 'Preparing');commands=@(
    (Command 'swift' 'hireA' $ttSwift 'hireA' 'Swift' (Actions 0 0 0) (Actions 0 0 6) (Pools 'hireA' 2 2 3 3) (Pools 'hireA' 1 2 3 3) $true 1 101 $rangeA @() $everyA),
    (Command 'challenge' 'hireA' $challenge 'foe' 'Swift' (Actions 0 0 6) (Actions 0 0 6) (Pools 'hireA' 1 2 3 3) (Pools 'hireA' 1 2 3 3) $false 1 101 $rangeA $everyA $everyA))}
$challengeFirst = [ordered]@{actor='hireA';turn=(Turn 2 'hireA' 202 'Preparing');commands=@(
    (Command 'challenge' 'hireA' $challenge 'foe' 'Swift' (Actions 0 0 0) (Actions 0 0 6) (Pools 'hireA' 1 2 3 3) (Pools 'hireA' 1 2 2 3 'foe' 1) $true 2 202 $rangeA $everyA $everyA),
    (Command 'swift' 'hireA' $ttSwift 'hireA' 'Swift' (Actions 0 0 6) (Actions 0 0 6) (Pools 'hireA' 1 2 2 3 'foe' 1) (Pools 'hireA' 1 2 2 3 'foe' 1) $false 2 202 $rangeA $everyA $everyA))}
$everyB = @((Every 'rider' @((Share 'hireA' 36.0),(Share 'hireB' 18.0))), (Every 'hireB' @(Share 'hireA' 36.0)), (Every 'hireA' @(Share 'hireB' 18.0)))
$standardForm = [ordered]@{actor='hireB';turn=(Turn 2 'hireB' 303 'Preparing');commands=@(
    (Command 'standard' 'hireB' $ttStd 'hireB' 'Standard' (Actions 0 0 0) (Actions 6 0 0) (Pools 'hireB' 1 1 1 1 $null 1) (Pools 'hireB' 0 1 1 1 $null 1) $true 2 303 $rangeB $everyA $everyB))}
foreach ($pair in @(@('shareFirst',$shareFirst),@('challengeFirst',$challengeFirst),@('standardForm',$standardForm))) { foreach ($c in $pair[1].commands) { $c.planned = "$($pair[0]).$($c.kind)" } }
# Each turn starts Preparing; its first command makes it act (TurnController.Tick).
foreach ($pair in @($shareFirst,$challengeFirst,$standardForm)) { $pair.commands[0].turnBefore.status = 'Preparing'; $pair.commands[0].turnBefore.acting = $false }
function World { @((Unit 'rider'), (Unit 'horse'), (Level 9 2), (Unit 'hireAHorse'), (HireB), (Unit 'hireBHorse'), (Unit 'main')) }
$older = Unit 'rider'; $older.cavalier = 1
$rewards = [ordered]@{riderXp=0;mainXp=1200;money=500;inventory=@('aa/1')}
$combatT = [ordered]@{recordVersion=2;combatVersion=2;teamwork=@('TandemTrip=d26eb8ab2aabd0e45a4d7eec0340bbce/TandemTrip');olderCheckpoint=$older
    hire0=@(foreach ($L in 1..9) { Level $L }); hire1=@(HireB);withdrawnExact=$true;autoLevelRestored=$true;feat="$TT/TandemTrip"
    rests=@([ordered]@{id='hireA';before=(Pools 'hireA' 1 2 1 3);after=(Pools 'hireA' 2 2 3 3)}, [ordered]@{id='hireB';before=(Pools 'hireB' 1 1 1 1);after=(Pools 'hireB' 1 1 1 1)})
    layout=[ordered]@{originsTried=1;crowdedOrigins=0;bystanders=0;origin=@(-24.06,7.29,13.01);distances=@(2.46,3.75)}
    control=@([ordered]@{caster='hireA';row=(Row 'main' $false 'OutOfRange')},[ordered]@{caster='hireB';row=(Row 'main' $false 'OutOfRange')})
    aiFlags=@('hireA','hireAHorse','hireB','hireBHorse','main' | ForEach-Object { [ordered]@{id=$_;original=$true;afterCombat=$true;final=$true} })
    beforeCombat=(World);rewardsBefore=$rewards;mode=[ordered]@{original=$false;temporary=$true;changed=$true}
    foe=[ordered]@{id='foe';blueprint=('c' * 32);group='kmc-foe';noLoot=$true;noXp=$true;hostile=$true;distanceA=9.5;distanceB=8.1}
    endedTurns=@([ordered]@{unit='main';round=1},[ordered]@{unit='hireA';round=1},[ordered]@{unit='hireA';round=2})
    shareFirst=$shareFirst;challengeFirst=$challengeFirst;standardForm=$standardForm
    afterCommands=(World);everyAfterCommands=$everyB
    afterCombat=[ordered]@{inCombat=$false;turnBased=$false;marks=0;markOfA=$null;poolsA=(Pools 'hireA' 1 2 2 3);poolsB=(Pools 'hireB' 0 1 1 1)}
    rewardsAfter=$rewards;modeRestored=$true;autoEndRestored=$true;final=(World);everyFinal=$everyB}
$fixture = [ordered]@{runId='cav03-tactician-combat-01';candidate=('a' * 40);dll=('b' * 64);sourceRun='cav02-foundation-horse-01';sourceSha256=$src.manual.sha256
    rider='rider';horse='horse';control='main';initialChallenge=[ordered]@{feature=$true;featureCount=1;abilities=1;resourceMax=1;resourceLeft=1;marks=0}
    controlIdentityBefore=$ordinary;controlIdentityAfter=$ordinary;controlBefore=[ordered]@{feature=$false;featureCount=0;abilities=0;resourceMax=0;resourceLeft=0;marks=0}
    levels=@();weaponObserverErrors=@();petLevels=@();stage=13
    cleanup=[ordered]@{targetRemoved=$true;groupRemoved=$true;factionRemoved=$true;peerMemoryRemoved=$null;memoryRemoved=$true;brainReleased=$true
        sleeplessReleased=$true;aiRestored=$true;pairAiRestored=$true;pauseRestored=$true;errors=@()}
    tactician=$combatT}
$req = New-Request 'cavalier-tactician-combat' 'cav03-tactician-combat-01'
$cold = Copy-Evidence ([ordered]@{owner=@{id='rider'};combatFixture=$fixture})

# ---- writer/reader field agreement ----
$diag = Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics'
$combatText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierTacticianCombat.cs'))
$tacticianText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierTactician.cs'))
$fixtureText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierChallengeFixture.cs'))
$createText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierIsolatedCreate.cs'))
function Get-Region([string]$Text, [string]$Start, [string]$End) {
    $i = $Text.IndexOf($Start, [StringComparison]::Ordinal)
    $j = if ($i -lt 0) { -1 } elseif ($End) { $Text.IndexOf($End, $i + $Start.Length, [StringComparison]::Ordinal) } else { $Text.Length }
    if ($i -lt 0 -or $j -lt 0) { throw "Writer region '$Start' not found." }
    $Text.Substring($i, $j - $i)
}
function Get-WriterKeys([string]$Region, [string]$Prefix = '') {
    ,([string[]]@([regex]::Matches($Region, [regex]::Escape($Prefix) + '\["(\w+)"\]\s*=') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique))
}
function Get-Keys($Object) { ,([string[]]@($Object.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object -Unique)) }
function Same-Keys([string[]]$A, [string[]]$B) { ($A -join ',') -ceq ($B -join ',') }
$facts = Get-Region $tacticianText 'private static JObject TacticianFacts(' 'private static JArray TacticianShares('
$schemas = [ordered]@{
    Actions = Get-WriterKeys (Get-Region $combatText 'private static JObject TacticianActions(' '// The control''s native range facts')
    ControlRange = Get-WriterKeys (Get-Region $combatText 'return new JObject { ["caster"]' '// Both daily pools')
    AiFlag = Get-WriterKeys (Get-Region $combatText 'var row = new JObject { ["id"] = leased[i]' 'flags.Add(row);')
    Pools = Get-WriterKeys (Get-Region $combatText 'private static JObject TacticianPools(' '// The native turn-based turn')
    Turn = Get-WriterKeys (Get-Region $combatText 'private static JObject TacticianTurn(' '// Wait for the actor')
    Ended = Get-WriterKeys (Get-Region $combatText 'private IEnumerator TacticianCombatTurn(' '// One command on')
    Command = Get-WriterKeys (Get-Region $combatText 'private IEnumerator TacticianCombatCommand(' 'private static AbilityData TacticianCombatChallenge') 'into'
    Pair = Get-WriterKeys (Get-Region $combatText 'private IEnumerator TacticianCombatPair(' 'private TurnController tacticianCombatTurn;')
    Rest = Get-WriterKeys (Get-Region $combatText 'var rest = new JObject' 'rests.Add(rest);')
    Mode = Get-WriterKeys (Get-Region $combatText '["original"] = mode.OriginalValue' 'mode.DispatchTemporaryValueIfRequired();')
    Foe = Get-WriterKeys (Get-Region $combatText '["id"] = target.UniqueId' 'waited = elapsedSeconds;')
    AfterCombat = Get-WriterKeys (Get-Region $combatText '["inCombat"] = game.Player.IsInCombat, ["turnBased"]' 'tactician["rewardsAfter"]')
    Act = Get-WriterKeys (Get-Region $fixtureText 'Acts.Add(new JObject' 'public void Dispose()')
    Rewards = Get-WriterKeys (Get-Region $fixtureText 'private static JObject FixtureRewards(' 'private void UpdateChallengeFixture')
    Cleanup = Get-WriterKeys (Get-Region $fixtureText '["targetRemoved"] = fixtureTargets?.TargetEntityRemoved' 'fixtureSettled = true;')
    Range = Get-WriterKeys (Get-Region $tacticianText 'private static JObject TacticianRange(' '// A walkable point')
    Share = Get-WriterKeys (Get-Region $tacticianText 'private static JArray TacticianShares(' 'private static JArray TacticianEveryShare')
    Every = Get-WriterKeys (Get-Region $tacticianText 'TacticianEveryShare() =>' 'private static JObject TacticianRange')
    Unit = Get-WriterKeys $facts.Substring($facts.IndexOf('return new JObject', [StringComparison]::Ordinal))
    Variant = Get-WriterKeys $facts.Substring(0, $facts.IndexOf('return new JObject', [StringComparison]::Ordinal))
    Layout = Get-WriterKeys (Get-Region $tacticianText 'tactician[key] = new JObject { ["originsTried"]' 'return new[] { origin }')
    Control = Get-WriterKeys (Get-Region $createText 'private JObject CreateControlFacts(' ';')
}
# Top-level tactician fields: the combat driver's, the hires' (CavalierHires writes the tactician record as into; hire0 and hire1 through a computed key) and the computed layout and turn keys.
$computed = @('hire0','hire1','layout','shareFirst','challengeFirst','standardForm')
$schemas['Tactician'] = [string[]]@((Get-WriterKeys (Get-Region $combatText 'private IEnumerator TacticianCombat(Game' '') 'tactician') +
    (Get-WriterKeys (Get-Region $tacticianText 'private IEnumerator TacticianHires(' 'private IEnumerator TacticianCast(') 'tactician') +
    (Get-WriterKeys (Get-Region $tacticianText 'private IEnumerator TacticianHires(' 'private IEnumerator TacticianCast(') 'into') + $computed | Sort-Object -Unique)
Check (@($schemas.Values | Where-Object { @($_).Count -eq 0 }).Count -eq 0 -and $schemas.Count -eq 23) "the writer model extracts 23 record types from the driver sources"
$t = $cold.combatFixture.tactician
$c0 = $t.shareFirst.commands[0]
$samples = [ordered]@{ Actions=$c0.nativeBefore; Pools=$c0.poolsBefore; Turn=$c0.turnBefore; Ended=$t.endedTurns[0]; Command=$c0; Pair=$t.shareFirst; Rest=$t.rests[0]
    Mode=$t.mode; Foe=$t.foe; ControlRange=$t.control[0]; AiFlag=$t.aiFlags[0]; AfterCombat=$t.afterCombat; Act=$c0.acts[0]; Rewards=$t.rewardsBefore; Cleanup=$cold.combatFixture.cleanup; Range=$c0.range[0]
    Share=$c0.everyAfter[0].shares[0]; Every=$c0.everyAfter[0]; Unit=$t.hire0[8]; Variant=$t.hire0[8].variantFeats[0]; Layout=$t.layout
    Control=$cold.combatFixture.controlIdentityBefore; Tactician=$t }
foreach ($name in $samples.Keys) {
    Check (Same-Keys (Get-Keys $samples[$name]) $schemas[$name]) "synthetic $name records carry exactly the writer's fields ($($schemas[$name] -join ','))"
}
# Every command, turn and native record in the synthetic evidence has its writer's shape (not only the samples above).
foreach ($pair in @($t.shareFirst,$t.challengeFirst,$t.standardForm)) {
    foreach ($c in $pair.commands) {
        Check ((Same-Keys (Get-Keys $c) $schemas.Command) -and (Same-Keys (Get-Keys $c.nativeAfter) $schemas.Actions) -and (Same-Keys (Get-Keys $c.poolsAfter) $schemas.Pools) -and
            (Same-Keys (Get-Keys $c.turnAfter) $schemas.Turn)) "synthetic $($pair.actor) $($c.kind) command carries the writers' fields throughout"
    }
}
# Path binding (review finding 3): every record at every evidence path carries exactly its own writer's fields, not only the samples.
$script:pathFaults = New-Object 'System.Collections.Generic.List[string]'
$script:pathCount = 0
function Bind($Value, [string]$Schema, [string]$Path) {
    $script:pathCount++
    if (!(Same-Keys (Get-Keys $Value) $schemas[$Schema])) { $script:pathFaults.Add("$Path ($Schema)") }
    if ($Schema -ceq 'Unit') { $i = 0; foreach ($v in @($Value.variantFeats)) { Bind $v 'Variant' "$Path.variantFeats[$i]"; $i++ }; $i = 0; foreach ($s in @($Value.shares)) { Bind $s 'Share' "$Path.shares[$i]"; $i++ } }
    if ($Schema -ceq 'Every') { $i = 0; foreach ($s in @($Value.shares)) { Bind $s 'Share' "$Path.shares[$i]"; $i++ } }
}
function BindAll($Values, [string]$Schema, [string]$Path) { $i = 0; foreach ($v in @($Values)) { Bind $v $Schema "$Path[$i]"; $i++ } }
function Bind-Evidence($Fixture) {
    $script:pathFaults.Clear(); $script:pathCount = 0
    $x = $Fixture.tactician
    Bind $x 'Tactician' 'tactician'; Bind $Fixture.cleanup 'Cleanup' 'cleanup'
    Bind $Fixture.controlIdentityBefore 'Control' 'controlIdentityBefore'; Bind $Fixture.controlIdentityAfter 'Control' 'controlIdentityAfter'
    Bind $x.olderCheckpoint 'Unit' 'olderCheckpoint'; BindAll $x.hire0 'Unit' 'hire0'; BindAll $x.hire1 'Unit' 'hire1'
    BindAll $x.beforeCombat 'Unit' 'beforeCombat'; BindAll $x.afterCommands 'Unit' 'afterCommands'; BindAll $x.final 'Unit' 'final'
    BindAll $x.everyAfterCommands 'Every' 'everyAfterCommands'; BindAll $x.everyFinal 'Every' 'everyFinal'
    BindAll $x.rests 'Rest' 'rests'
    $i = 0; foreach ($r in @($x.rests)) { Bind $r.before 'Pools' "rests[$i].before"; Bind $r.after 'Pools' "rests[$i].after"; $i++ }
    Bind $x.afterCombat 'AfterCombat' 'afterCombat'; Bind $x.afterCombat.poolsA 'Pools' 'afterCombat.poolsA'; Bind $x.afterCombat.poolsB 'Pools' 'afterCombat.poolsB'
    Bind $x.rewardsBefore 'Rewards' 'rewardsBefore'; Bind $x.rewardsAfter 'Rewards' 'rewardsAfter'; Bind $x.mode 'Mode' 'mode'; Bind $x.foe 'Foe' 'foe'; Bind $x.layout 'Layout' 'layout'
    BindAll $x.endedTurns 'Ended' 'endedTurns'; BindAll $x.aiFlags 'AiFlag' 'aiFlags'; BindAll $x.control 'ControlRange' 'control'; BindAll @($x.control | ForEach-Object { $_.row }) 'Range' 'control.row'
    foreach ($key in @('shareFirst','challengeFirst','standardForm')) {
        $p = $x.$key; Bind $p 'Pair' $key; Bind $p.turn 'Turn' "$key.turn"
        $j = 0
        foreach ($c in @($p.commands)) {
            $at = "$key.commands[$j]"; Bind $c 'Command' $at
            Bind $c.turnBefore 'Turn' "$at.turnBefore"; Bind $c.turnAfter 'Turn' "$at.turnAfter"; Bind $c.nativeBefore 'Actions' "$at.nativeBefore"; Bind $c.nativeAfter 'Actions' "$at.nativeAfter"
            Bind $c.poolsBefore 'Pools' "$at.poolsBefore"; Bind $c.poolsAfter 'Pools' "$at.poolsAfter"
            BindAll $c.range 'Range' "$at.range"; BindAll $c.acts 'Act' "$at.acts"; BindAll $c.everyBefore 'Every' "$at.everyBefore"; BindAll $c.everyAfter 'Every' "$at.everyAfter"
            $j++
        }
    }
}
Bind-Evidence $cold.combatFixture
Check ($script:pathFaults.Count -eq 0 -and $script:pathCount -gt 150) "every one of the $($script:pathCount) synthetic records carries exactly its path's writer fields (faults: $($script:pathFaults -join ', '))"
$wrongPath = Copy-Evidence $cold.combatFixture; $wrongPath.tactician.rests[1].after | Add-Member stray 1
$wrongPath.tactician.hire0[3].PSObject.Properties.Remove('featFacts')
Bind-Evidence $wrongPath
Check ((($script:pathFaults) -join ',') -ceq 'hire0[3] (Unit),rests[1].after (Pools)') 'a record with a field its path writer never writes, or missing one, is reported by path'
# Every field the reader reads is written: the combatFixture.tactician writers' fields, the shared fixture fields of StartChallengeFixture,
# the request and its foundation source (Test-RuntimeRequest), and the dynamic names the reader builds from literal lists.
$readerText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime\CavalierTacticianCombat.ps1'))
function Get-ReaderFields([string]$Text) {
    $code = (($Text -split "`n") | Where-Object { $_.TrimStart() -notlike '#*' }) -join "`n"
    $members = @([regex]::Matches($code, '\$\w+(?:\[[^\]]*\])*(?:\.[a-z]\w*(?:\[[^\]]*\])*)+') | ForEach-Object { ([regex]::Replace($_.Value, '\[[^\]]*\]', '')).Split('.') | Select-Object -Skip 1 })
    $literal = @([regex]::Matches($code, 'foreach \(\$field in @\(([^)]*)\)\)') | ForEach-Object { [regex]::Matches($_.Groups[1].Value, "'(\w+)'") | ForEach-Object { $_.Groups[1].Value } })
    $built = @(foreach ($p in @('tactician','challenge')) { "${p}Max" })
    ,([string[]]@($members + $literal + $built | Where-Object { $_ -cmatch '^[a-z]' } | Sort-Object -Unique))
}
$fixtureFields = Get-WriterKeys (Get-Region $fixtureText 'private void StartChallengeFixture(' 'private void AdvanceChallengeFixture(') 'fixtureEvidence'
$requestFields = @('scenario','runId','commit','dllSha256','cavalierCold','producerRunId','manual','sha256','ownerId','petId','mainId','owner','combatFixture')
$challengeFields = Get-WriterKeys (Get-Region $createText 'private static JObject ObserveChallenge(' 'private void VerifyCavalierPair')
$written = [string[]]@(@($schemas.Values | ForEach-Object { $_ }) + $fixtureFields + $challengeFields + @('cleanup','controlIdentityAfter','stage','levels') + $requestFields | Sort-Object -Unique)
$readFields = Get-ReaderFields $readerText
$unwritten = @($readFields | Where-Object { $written -cnotcontains $_ })
Check ($readFields.Count -gt 60 -and @('blockSwift','moveRestricted','poolsAfter','turnBefore','actionType','markOfA','distanceA','challengeMax' | Where-Object { $readFields -cnotcontains $_ }).Count -eq 0) "the reader field extraction sees $($readFields.Count) names"
Check ($unwritten.Count -eq 0) "every field the combat reader reads is written by a writer (unwritten: $($unwritten -join ','))"
$typo = @((Get-ReaderFields ($readerText.Replace('$C.nativeBefore $type', '$C.nativeBeforeX $type'))) | Where-Object { $written -cnotcontains $_ })
Check (($typo -join ',') -ceq 'nativeBeforeX') 'a reader field the writers never write is reported by name'
Check ($combatText.Contains('tactician["combatVersion"] = TacticianCombatVersion;') -and $combatText.Contains('private const int TacticianCombatVersion = 2;')) 'the driver marks the combat record version 2'
# The reader's Challenge identity is the product's (CavalierBlueprintIds.cs).
$idsText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Domain\CavalierBlueprintIds.cs'))
Check ($idsText.Contains("new CavalierBlueprintId(""Challenge.Ability"", ""$($script:KmcTacticianChallengeAbility)"", true)")) 'the reader Challenge ability is the product Challenge.Ability identity'

# ---- valid synthetic evidence passes, every check reported ----
$all = @('scenario','identity','control identity','cleanup','restored','older checkpoint','hires','rests','foe','turns','lease plan','AI flags','control out of range','share first: swift share','share first: Challenge refused',
    'challenge first: Challenge','challenge first: swift share refused','standard form','continuity','recipients','after combat')
$passed = Assert-KmcCavalierTacticianCombatEvidence $req $cold -PassThru
Check ((($passed | Sort-Object) -join '|') -ceq (($all | Sort-Object) -join '|')) "valid combat evidence passes all $($passed.Count) independent checks"
$req.runId = 'cav03-tactician-combat-02'; $cold.combatFixture.runId = 'cav03-tactician-combat-02'
Check ($null -eq (Assert-KmcCavalierTacticianCombatEvidence $req $cold)) 'the second declared run passes and the reader writes nothing to the pipeline'
$req.runId = 'cav03-tactician-combat-01'; $cold.combatFixture.runId = 'cav03-tactician-combat-01'

function Refuse([scriptblock]$Mutate, [string[]]$Steps, [string]$Name, $Request = $req) {
    $copy = Copy-Evidence $cold
    & $Mutate $copy.combatFixture.tactician $copy.combatFixture
    $message = $null
    try { Assert-KmcCavalierTacticianCombatEvidence $Request $copy } catch { $message = $_.Exception.Message }
    $named = @(if ($null -ne $message) { ($message -replace '^Tactician combat evidence failed \d+ check\(s\): ', '') -split ' \|\| ' | ForEach-Object { $_.Split(':')[0] + $(if ($_ -match '^(share first|challenge first): ') { ':' + $_.Split(':')[1] }) } })
    Check ($null -ne $message -and (($named | Sort-Object) -join '|') -ceq (($Steps | Sort-Object) -join '|')) "refuses $Name (reported by exactly $($Steps -join ', '))"
}
function Cmd($T, [string]$Turn, [int]$Index) { $T.$Turn.commands[$Index] }

# One mutation per check (each reported by exactly the named checks).
Refuse {} @('scenario') 'another scenario' (New-Request 'cavalier-tactician-swift' 'cav03-tactician-combat-01')
Refuse { param($t,$f) $f.runId = 'cav03-tactician-combat-03' } @('identity') 'a fixture of another run'
Refuse {} @('identity') 'an undeclared run' (New-Request 'cavalier-tactician-combat' 'cav03-tactician-combat-03')
Refuse { param($t,$f) $f.controlIdentityAfter.cavalierLevel = 1 } @('control identity') 'a changed control'
Refuse { param($t,$f) $f.cleanup.targetRemoved = $false } @('cleanup') 'a foe left behind'
Refuse { param($t) $t.modeRestored = $false } @('restored') 'turn-based mode not restored'
Refuse { param($t) $t.autoEndRestored = $false } @('restored') 'the automatic-End preference not restored'
Refuse { param($t) $t.olderCheckpoint.picks = @("1:$TT") } @('older checkpoint') 'a retroactive Tactician on the owner'
Refuse { param($t) $t.hire0[8].greater = $false } @('hires') 'no Greater Tactician at 9'
Refuse { param($t) $t.hire1[0].visible = @("${swiftParent}:shown", "${ttSwift}:castable") } @('hires') 'B showing the swift form'
Refuse { param($t) $t.rests[0].after.tactician = 1 } @('rests','continuity') 'a rest that left the Tactician pool short'
Refuse { param($t) $t.foe.hostile = $false } @('foe') 'a foe that was not hostile'
Refuse { param($t) $t.foe.distanceA = 20.0 } @('foe') 'a foe beyond Long range'
Refuse { param($t) $t.challengeFirst.turn.round = 1 } @('turns') "A's second turn in the same round"
Refuse { param($t) $t.endedTurns = @($t.endedTurns) + @([pscustomobject]@{unit='foe';round=1}) } @('turns') "a turn of the foe ended by the run"
Refuse { param($t) (Cmd $t 'challengeFirst' 1).turnAfter.token = 909 } @('challenge first: swift share refused') 'a refused command after which the turn changed'
# Review finding 4: one turn per command (unit, round and token the same before and after; still acting after).
Refuse { param($t) (Cmd $t 'shareFirst' 0).turnAfter.round = 2 } @('share first: swift share') 'a command whose turn changed round'
Refuse { param($t) (Cmd $t 'shareFirst' 1).turnAfter.unit = 'main' } @('share first: Challenge refused') 'a command after which another unit had the turn'
Refuse { param($t) $a = (Cmd $t 'standardForm' 0).turnAfter; $a.status = 'Ending'; $a.acting = $false } @('standard form') 'a command after which the turn was ending'
# Review finding 2: a refusal is the action cooldown's only when no other native turn-based refusal applied.
Refuse { param($t) (Cmd $t 'shareFirst' 1).nativeBefore.stateCanAct = $false } @('share first: Challenge refused') 'a refused Challenge whose caster could not act'
Refuse { param($t) (Cmd $t 'challengeFirst' 1).nativeBefore.nauseated = $true } @('challenge first: swift share refused') 'a refused share whose caster was nauseated'
Refuse { param($t) (Cmd $t 'shareFirst' 1).enoughClose = $false } @('share first: Challenge refused') 'a refused Challenge on the approach path (not close enough)'
Refuse { param($t) (Cmd $t 'shareFirst' 0).ignoreCooldown = $true } @('share first: swift share') 'a command that ignored the cooldown'
Refuse { param($t) (Cmd $t 'challengeFirst' 0).foeDistance = 'far' } @('challenge first: Challenge') 'a command without a caster-to-foe distance'
Refuse { param($t) (Cmd $t 'challengeFirst' 1).nativeAfter.PSObject.Properties.Remove('stateCanAct') } @('challenge first: swift share refused') 'a native state without the caster CanAct'
# The paid swift share: one swift action, one use, nothing else.
Refuse { param($t) (Cmd $t 'shareFirst' 0).nativeAfter.standard = 6; (Cmd $t 'shareFirst' 0).nativeAfter.blockStandard = $true; (Cmd $t 'shareFirst' 0).nativeAfter.hasStandard = $false
    $n = (Cmd $t 'shareFirst' 1).nativeBefore; $n.standard = 6; $n.blockStandard = $true; $n.hasStandard = $false
    $n = (Cmd $t 'shareFirst' 1).nativeAfter; $n.standard = 6; $n.blockStandard = $true; $n.hasStandard = $false } @('share first: swift share') 'a swift share that also spent the standard action'
Refuse { param($t) (Cmd $t 'shareFirst' 0).poolsAfter.tactician = 2; (Cmd $t 'shareFirst' 1).poolsBefore.tactician = 2; (Cmd $t 'shareFirst' 1).poolsAfter.tactician = 2 } @('share first: swift share','continuity') 'a paid swift share that spent no use'
Refuse { param($t) (Cmd $t 'shareFirst' 0).acts = @() } @('share first: swift share') 'a paid share without its act event'
Refuse { param($t) (Cmd $t 'shareFirst' 0).nativeBefore.blockSwift = $true } @('share first: swift share') 'a recorded native predicate that disagrees with the cooldowns'
Refuse { param($t) (Cmd $t 'shareFirst' 0).commandType = 'Standard' } @('share first: swift share') 'a swift variant run as a standard command'
# The refused Challenge after the share: refused because the swift action was spent (derived from the recorded state).
Refuse { param($t) (Cmd $t 'shareFirst' 1).acted = $false } @('share first: Challenge refused') 'the former invented form: a refused command recorded as not acted'
Refuse { param($t) (Cmd $t 'challengeFirst' 1).acted = $false } @('challenge first: swift share refused') 'the former invented form on the refused share'
Refuse { param($t) $c = Cmd $t 'shareFirst' 1; $c.acts = @([pscustomobject]@{actor='hireA';target='foe';command=1;frame=1;tick=1;actionType='Swift'}) } @('share first: Challenge refused') 'a second swift command that acted'
Refuse { param($t) (Cmd $t 'shareFirst' 1).result = 'Interrupt' } @('share first: Challenge refused') 'a second command interrupted instead of refused'
Refuse { param($t) (Cmd $t 'shareFirst' 1).canTarget = $false } @('share first: Challenge refused') 'a refused Challenge that was not targetable (not the action economy)'
Refuse { param($t) foreach ($n in @((Cmd $t 'shareFirst' 1).nativeBefore, (Cmd $t 'shareFirst' 1).nativeAfter)) { $n.swift = 0; $n.blockSwift = $false; $n.hasSwift = $true } } @('share first: Challenge refused','continuity') 'a refusal with the swift action recorded free'
Refuse { param($t) (Cmd $t 'shareFirst' 1).poolsAfter.mark = 'foe' } @('share first: Challenge refused') 'a refused Challenge that left a mark'
# The paid Challenge on the next turn.
Refuse { param($t) (Cmd $t 'challengeFirst' 0).poolsAfter.mark = $null } @('challenge first: Challenge') 'a paid Challenge without a mark'
Refuse { param($t) foreach ($n in @((Cmd $t 'challengeFirst' 0).nativeBefore)) { $n.swift = 6; $n.blockSwift = $true; $n.hasSwift = $false } } @('challenge first: Challenge') 'a new turn whose swift action was not free'
# The refused share after Challenge.
Refuse { param($t) (Cmd $t 'challengeFirst' 1).poolsAfter.tactician = 0 } @('challenge first: swift share refused','continuity') 'a refused share that spent a use'
Refuse { param($t) (Cmd $t 'challengeFirst' 1).everyAfter = @() } @('challenge first: swift share refused') 'a refused share that removed shares'
Refuse { param($t) (Cmd $t 'challengeFirst' 1).nativeAfter.swift = 12 } @('challenge first: swift share refused') 'a refused share that debited the swift action again'
# The standard form.
Refuse { param($t) $c = Cmd $t 'standardForm' 0; $c.nativeAfter.standard = 0; $c.nativeAfter.swift = 6; $c.nativeAfter.blockStandard = $false; $c.nativeAfter.hasStandard = $true
    $c.nativeAfter.blockSwift = $true; $c.nativeAfter.hasSwift = $false } @('standard form') 'a standard share that debited the swift action'
Refuse { param($t) $c = Cmd $t 'standardForm' 0; $c.ability = $ttSwift; $c.commandSpell = $ttSwift } @('standard form') 'B casting the swift variant'
Refuse { param($t) (Cmd $t 'standardForm' 0).poolsAfter.challenge = 0 } @('standard form','continuity') 'a standard share that spent a Challenge use'
# Continuity, recipients, after combat.
Refuse { param($t) $t.afterCombat.poolsA.tactician = 2 } @('continuity') 'a use returned after combat'
Refuse { param($t) (Cmd $t 'challengeFirst' 0).poolsBefore.tactician = 2; (Cmd $t 'challengeFirst' 0).poolsAfter.tactician = 2; (Cmd $t 'challengeFirst' 1).poolsBefore.tactician = 2
    (Cmd $t 'challengeFirst' 1).poolsAfter.tactician = 2; $t.afterCombat.poolsA.tactician = 2 } @('continuity') 'a use returned between turns'
Refuse { param($t) $c = Cmd $t 'shareFirst' 0; $c.everyAfter = @($c.everyAfter | Where-Object { $_.id -cne 'hireB' }) } @('recipients') 'a recipient the native range admits left out'
Refuse { param($t) ((Cmd $t 'standardForm' 0).range | Where-Object { $_.id -ceq 'main' }).refusal = 'None' } @('recipients','control out of range') 'a product refusal that differs from the native derivation'
Refuse { param($t) $t.afterCombat.markOfA = 'foe' } @('after combat') 'a mark outliving the foe'
Refuse { param($t) $t.rewardsAfter.money = 600 } @('after combat') 'a reward from the disposable combat'
# Pro review 2, F2: the hires' commands under the lease, the returned AI flags and the control outside both casters' range.
Refuse { param($t) (Cmd $t 'shareFirst' 1).settled = $false } @('lease plan') 'a command that did not settle back into the lease'
Refuse { param($t) (Cmd $t 'challengeFirst' 0).planned = 'shareFirst.challenge' } @('lease plan') 'a command run under another planned step'
Refuse { param($t) (Cmd $t 'standardForm' 0).pendingFrames = 0 } @('lease plan') 'a command never pending under the lease'
Refuse { param($t) $t.aiFlags[0].final = $false } @('AI flags') 'a hire whose original AI flag was not returned'
Refuse { param($t) $t.aiFlags = @($t.aiFlags | Select-Object -First 4) } @('AI flags') 'a missing AI flag record'
Refuse { param($t) $t.aiFlags[3].id = 'horse' } @('AI flags') 'the foundation Horse recorded in place of the second hire''s'
Refuse { param($t) $t.aiFlags[1].id = 'hireBHorse'; $t.aiFlags[3].id = 'hireAHorse' } @('AI flags') 'the two Horses exchanged'
Refuse { param($t) $t.control[1].row.inRange = $true } @('control out of range') 'a control within the second caster''s range at placement'
Refuse { param($t) $t.control = @($t.control[0]) } @('control out of range') 'a control measured for one caster only'
Refuse { param($t) ((Cmd $t 'challengeFirst' 1).range | Where-Object { $_.id -ceq 'main' }).inRange = $true } @('control out of range') 'a control in range at a later command'
Refuse { param($t) $t.everyFinal = @($t.everyFinal) + @([pscustomobject]@{id='main';shares=@($t.everyFinal[0].shares[0])}) } @('control out of range') 'a share left on the control'
Refuse { param($t) ($t.final | Where-Object { $_.id -ceq 'main' }).featFacts = @("$TT/5/1") } @('control out of range') 'a temporary feat on the control at the end'
# Independence: an action, an effect and a cleanup failure are reported together.
Refuse { param($t,$f) (Cmd $t 'shareFirst' 1).result = 'Interrupt'; $t.afterCombat.markOfA = 'foe'; $f.cleanup.pauseRestored = $false } @('share first: Challenge refused','after combat','cleanup') 'three independent failures at once'

# ---- the driver runs exactly the plan it declares, and every pending command under it (the compiled lease: Test-CavalierTacticianCombatLease.ps1) ----
$ordered = @('DeclareMemberCommandPlan(new[] { a, a, a, a, b },','"shareFirst.swift", "shareFirst.challenge", "challengeFirst.challenge", "challengeFirst.swift", "standardForm.standard"','"shareFirst", "swift", "challenge")','"challengeFirst", "challenge", "swift")','"standardForm", "standard")')
$at = @($ordered | ForEach-Object { $combatText.IndexOf($_, [StringComparison]::Ordinal) })
Check (@($at | Where-Object { $_ -lt 0 }).Count -eq 0 -and (($at | Sort-Object) -join ',') -ceq ($at -join ',')) 'the driver declares the plan before its turns and runs the same five commands in the same order'
$command = Get-Region $combatText 'private IEnumerator TacticianCombatCommand(' 'private static AbilityData TacticianCombatChallenge'
$at = @('lease.BeginPlannedMemberCommand(caster, step, command)','caster.Commands.Run(command)','RefreshBidirectionalCombatMemoryLease()','settled = lease.EndPlannedMemberCommand(caster, step)','finally { lease.AbandonPlannedMemberCommands(); }' | ForEach-Object { $command.IndexOf($_, [StringComparison]::Ordinal) })
Check (@($at | Where-Object { $_ -lt 0 }).Count -eq 0 -and (($at | Sort-Object) -join ',') -ceq ($at -join ',') -and ([regex]::Matches($combatText, '\.Commands\.Run\(')).Count -eq 1) 'every command opens its step before it runs, refreshes the lease while pending, settles after, and abandons the plan on any fault'

# ---- registration ----
foreach ($pair in @(@('cav03-tactician-combat-01','cavalier-tactician-combat'),@('cav03-tactician-combat-02','cavalier-tactician-combat'),@('cav03-tactician-combat-03',''))) {
    Check ((Get-KmcCavalierPlannedScenario $pair[0]) -ceq $pair[1]) "display plan maps $($pair[0]) to '$($pair[1])'"
}
Check (((Get-KmcTacticianControlOwners $req $cold) -join ',') -ceq 'rider,hireA,hireB') 'combat control owners are the owner and both hires'
Check ((Get-KmcSprint03StableAttempts) -ccontains 'cav03-tactician-combat-01' -and (Get-KmcSprint03StableAttempts) -ccontains 'cav03-tactician-combat-02' -and
    (Get-KmcSprint03StableAttempts) -cnotcontains 'cav03-tactician-combat-03') 'the session identity stamp covers exactly the two declared combat runs'
foreach ($rel in @('runtime/Test-RuntimeGameResult.ps1','runtime/Test-RuntimeResult.ps1')) {
    $lines = [IO.File]::ReadAllLines((Join-Path $PSScriptRoot $rel))
    $own = @($lines | Where-Object { $_.Contains("if (`$request.scenario -ceq 'cavalier-tactician-combat') { Assert-KmcCavalierTacticianCombatEvidence `$request") })
    $other = @($lines | Where-Object { ($_.Contains('Assert-KmcCavalierTacticianEvidence $request') -or $_.Contains('{ Assert-KmcCavalierCombatFixtureEvidence $request')) -and $_.Contains('cavalier-tactician-combat') })
    Check ($own.Count -eq 1 -and $other.Count -eq 0) "$rel dispatches the combat scenario to its own reader only"
}
$protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics\RuntimeProtocol.cs'))
Check ($protocol.Contains('if (scenario == CavalierTacticianCombatScenario) return run == "cav03-tactician-combat-01" || run == "cav03-tactician-combat-02";') -and
    $protocol.Contains('scenario == CavalierTacticianLifeScenario || scenario == CavalierTacticianCombatScenario;')) 'the protocol declares exactly the two combat runs as a Tactician selection'
$admission = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics\CavalierCombatFixtureAdmission.cs'))
Check ($admission.Contains('request.Scenario == RuntimeRequest.CavalierTacticianCombatScenario ? ceiling != (tacticianHires.Count == 0 ? 9 : 1) :') -and
    $combatText.Contains('var hires = TacticianHires(game, graph, 2, 9, null, new[] { 9, 1 }, new[] { 9, 1 });')) 'the hire admission ceilings for the combat run are 9 then 1, as the driver hires'
# Review finding 1: every Tactician scenario's hire ceilings by hire order (share 1 and 1, swift one hire at 20, life 1 then 9, combat 9 then 1).
Check ($admission.Contains("ceiling < 1 || ceiling > 20 || (BannerSelection || PartySave ? (ceiling != 5 && ceiling != 20) || tacticianHires.ContainsValue(ceiling) :") -and
    $admission.Contains("    request.Scenario == RuntimeRequest.CavalierTacticianShareScenario ? ceiling != 1 :") -and
    $admission.Contains('request.Scenario == RuntimeRequest.CavalierTacticianLifeScenario ? ceiling != (tacticianHires.Count == 0 ? 1 : 9) : ceiling != 20 || tacticianHires.Count != 0))') -and
    $admission.Contains('if (!HireSelection || tacticianHires.Count >= 2 ||') -and $admission.Contains('internal bool HireSelection => TacticianSelection || BannerSelection || PartySave || Plan;') -and $tacticianText.Contains('var hires = TacticianHires(game, graph, 1, 20);') -and
    $tacticianText.Contains('var hires = TacticianHires(game, graph, 2, 1);')) 'the admission binds share to 1 and 1, swift to a single hire at 20, life to 1 then 9 and combat to 9 then 1'
$launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))
Check ($launcher.Contains("'cavalier-demanding-overlap','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-party-save','cavalier-plan') -or (`$Scenario -ceq 'cavalier-strike-dual'")) 'the launcher authorizes the lab-only hire publication for the combat run'
Check (([regex]::Matches($launcher, "'cavalier-tactician-life','cavalier-tactician-combat'")).Count -eq ([regex]::Matches($launcher, "'cavalier-tactician-swift'")).Count) 'every launcher list naming the swift run names the combat run beside it'
$map = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'workflow-impact-map.json') | ConvertFrom-Json
$family = @($map.families | Where-Object { $_.id -ceq 'cavalier-tactician' })
Check ($family.Count -eq 1 -and @($family[0].paths) -ccontains 'scripts/runtime/CavalierTacticianCombat.ps1' -and @($family[0].focusedTests) -ccontains 'Test-CavalierTacticianCombatReader.ps1' -and
    @($family[0].paths) -ccontains 'src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierTacticianCombat.cs') 'the cavalier-tactician impact family names the combat driver, reader and test'

if ($checks -eq 0) { throw 'No Tactician combat reader check ran.' }
Write-Host "PASS Cavalier Tactician combat reader checks $checks"
