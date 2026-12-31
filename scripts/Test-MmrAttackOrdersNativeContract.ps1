[CmdletBinding()]
param([string]$Configuration = 'Release')
# Mounted Combat alpha 2 (docs/missions/mounted-alpha2-melee-pose/MISSION.md), MMR-03/04/05 attack orders and real-time melee: installed-contract and
# production-path checks, split by area from scripts/Test-MountedAlpha2NativeContract.ps1 at 46444b30 (PR #64, not accepted);
# every check line and label below is that script's, verbatim, with the shared preamble.
# MMR-04/05: the installed members the real-time readiness gate binds (CanActInCombat reads the initiative wait and
# combat state) and the native brain target choice the automatic engagement reads (DecisionContext.Enemies,
# TargetInfo.Sort/FillWeight).
# Not covered: any game run.
# chain, and a saved horse's actual facts on load.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab = [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))
$layout = (Get-Content -Raw -LiteralPath (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$data = Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data'
$managed = Join-Path $data 'Managed'
$productDll = Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
$script:passed = 0
function Check([bool]$Value, [string]$Label) { if (-not $Value) { throw ('Mounted alpha 2 native contract: ' + $Label) }; $script:passed++; Write-Host ('PASS ' + $Label) }
Check (Test-Path -LiteralPath $productDll -PathType Leaf) ('built product present: ' + $productDll)
$script:resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
    $short = ($eventArgs.Name -split ',')[0]
    if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1
    if ($loaded) { return $loaded }
    $script:resolving[$short] = $true
    try {
        foreach ($dir in @($managed, (Join-Path $managed 'UnityModManager'))) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }
        return $null
    } finally { $script:resolving.Remove($short) } })
$game = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll'))
$kmc = [Reflection.Assembly]::LoadFile($productDll)
function GameType([string]$Name) { $game.GetType($Name, $true) }
function KmcType([string]$Name) { $kmc.GetType($Name, $true) }
function New-Native([Type]$Type) { [Runtime.Serialization.FormatterServices]::GetUninitializedObject($Type) }
$any = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
function SetField($Target, [Type]$Type, [string]$Field, $Value) {
    $info = $null; $t = $Type
    while ($null -ne $t -and $null -eq $info) { $info = $t.GetField($Field, [Reflection.BindingFlags]'Instance,Public,NonPublic,DeclaredOnly'); $t = $t.BaseType }
    if ($null -eq $info) { throw ('Missing native field ' + $Type.FullName + '.' + $Field) }
    $info.SetValue($Target, $Value)
}
$module = $game.ManifestModule
function MemberAt([int]$Token) { $module.ResolveMember($Token) }
function IlTokens([Reflection.MethodBase]$Method) { $il = $Method.GetMethodBody().GetILAsByteArray(); $set = @{}; for ($i = 0; $i -le $il.Length - 4; $i++) { $set[[BitConverter]::ToInt32($il, $i)] = $true }; $set }
$combatState = GameType 'Kingmaker.Controllers.Combat.UnitCombatState'
$canAct = $combatState.GetProperty('CanActInCombat').GetGetMethod()
$waiting = $combatState.GetProperty('IsWaitingInitiative', [Reflection.BindingFlags]'Instance,Public,NonPublic').GetGetMethod($true)
$inCombat = $combatState.GetField('m_InCombat', [Reflection.BindingFlags]'Instance,NonPublic')
$canActTokens = IlTokens $canAct
Check ($canActTokens.ContainsKey($waiting.MetadataToken) -and $canActTokens.ContainsKey($inCombat.MetadataToken)) 'MMR-04/05: native CanActInCombat reads m_InCombat and IsWaitingInitiative (the initiative wait before a real-time strike can start)'

# MMR-04 native target choice (review R1-F11): the rider brain's automatic attack (Character_Brain -> AttackAiAction ->
# AttackTargetsPriority: StandStill, UnconsciousPenalty, NotImpatient) scores candidates from DecisionContext.Enemies, which
# reads the group's memory (perceived enemies), filters dead/untargetable/aggro, and sorts with TargetInfo.Sort; FillWeight
# ranks a player's manual target first and, in real time, subtracts 0.001 x distance, so the nearest eligible perceived enemy
# wins. KMC passes that proposal through unchanged (no target selection of its own).
$decision = GameType 'Kingmaker.Controllers.Brain.DecisionContext'; $targetInfo = GameType 'Kingmaker.Controllers.Brain.TargetInfo'
$enemiesTokens = IlTokens ($decision.GetProperty('Enemies', [Reflection.BindingFlags]'Instance,Public,NonPublic').GetGetMethod($true))
$memoryEnemies = (GameType 'Kingmaker.UnitLogic.UnitGroupMemory').GetProperty('Enemies').GetGetMethod()
$sortMethod = $targetInfo.GetMethod('Sort', [Reflection.BindingFlags]'Static,Public,NonPublic')
Check ($enemiesTokens.ContainsKey($memoryEnemies.MetadataToken) -and $enemiesTokens.ContainsKey($sortMethod.MetadataToken)) 'MMR-04: native brain candidates come from the group memory and are sorted by TargetInfo.Sort'
$fill = $targetInfo.GetMethod('FillWeight', [Reflection.BindingFlags]'Instance,Public,NonPublic')
$fillIl = $fill.GetMethodBody().GetILAsByteArray()
$fillTokens = IlTokens $fill
$manual = (GameType 'Kingmaker.Controllers.Combat.UnitCombatState').GetProperty('ManualTarget').GetGetMethod()
$distanceField = $targetInfo.GetField('Distance')
$minusMilli = [BitConverter]::GetBytes([single]-0.001); $hasMinusMilli = $false
for ($i = 0; $i -le $fillIl.Length - 5; $i++) { if ($fillIl[$i] -eq 0x22 -and $fillIl[$i + 1] -eq $minusMilli[0] -and $fillIl[$i + 2] -eq $minusMilli[1] -and $fillIl[$i + 3] -eq $minusMilli[2] -and $fillIl[$i + 4] -eq $minusMilli[3]) { $hasMinusMilli = $true } }
Check ($fillTokens.ContainsKey($manual.MetadataToken) -and $fillTokens.ContainsKey($distanceField.MetadataToken) -and $hasMinusMilli) 'MMR-04: native FillWeight keeps a manual target first and prefers the nearer enemy (-0.001 x distance)'
# alpha.8 playtest (every turn-based Horse strike index=1/1): the installed facts behind PairedMovementInputPolicy.PartnerFullAttackDefault.
$turnType = GameType 'TurnBased.Controllers.TurnController'
$combatState = GameType 'Kingmaker.Controllers.Combat.UnitCombatState'
$attackType = GameType 'Kingmaker.UnitLogic.Commands.UnitAttack'
$restricted = $combatState.GetProperty('IsFullAttackRestrictedBecauseOfMoveAction').GetGetMethod()
$restrictedTokens = IlTokens $restricted
Check ($restricted.MetadataToken -eq 0x06009391 -and $restrictedTokens.ContainsKey(0x06008382) -and $restrictedTokens.ContainsKey(0x0600838E) -and
    $restrictedTokens.ContainsKey(0x06000BBE) -and $restrictedTokens.ContainsKey(0x06000C1D)) 'alpha.8: TB full-attack restriction is UsedOneMoveAction, else the current actor''s context EnabledFullAttack'
$initTokens = IlTokens ($attackType.GetMethod('InitAttacks', $any))
Check ($initTokens.ContainsKey(0x06009391) -and $initTokens.ContainsKey(0x0600268A) -and $initTokens.ContainsKey(0x0600268C)) 'alpha.8: InitAttacks chooses CreateFullAttack or CreateSingleAttack from that restriction'
$enabledFull = $turnType.GetProperty('EnabledFullAttack').GetGetMethod()
$enabledIl = $enabledFull.GetMethodBody().GetILAsByteArray()
Check ($enabledFull.MetadataToken -eq 0x06000C1D -and [Convert]::ToBase64String($enabledIl) -ceq [Convert]::ToBase64String([byte[]](0x02, 0x7B, 0x69, 0x06, 0x00, 0x04, 0x6F, 0x28, 0x83, 0x00, 0x06, 0x2C, 0x0A, 0x02, 0x7B, 0x7D, 0x06, 0x00, 0x04, 0x17, 0xFE, 0x01, 0x2A, 0x17, 0x2A))) 'alpha.8: EnabledFullAttack is m_AttackMode == FullAttack for a controllable unit, otherwise true'
$modeType = $turnType.GetNestedType('AttackMode', $any)
$smartTokens = IlTokens ($turnType.GetMethod('UpdateSmartCursorVariants', $any))
Check ([int][Enum]::Parse($modeType, 'SingleAttack') -eq 0 -and [int][Enum]::Parse($modeType, 'FullAttack') -eq 1 -and
    $smartTokens.ContainsKey(0x0600268B) -and $smartTokens.ContainsKey(0x0600837D) -and $smartTokens.ContainsKey(0x06000C30) -and $smartTokens.ContainsKey(0x04000684)) 'alpha.8: the smart-cursor default reads EstimateFullAttacks and HasFullRoundAction and selects the first enabled variant unless changed manually'
$controls = KmcType 'KingmakerMountedCombat.Integration.MountedPairTurnParticipant'
$contextIl = $controls.GetMethod('NativeActorActionContext', $any).GetMethodBody().GetILAsByteArray()
$applyDefault = $controls.GetMethod('ApplyPartnerAttackModeDefault', $any)
$callsApply = $false
for ($i = 0; $i -le $contextIl.Length - 5; $i++) { if (($contextIl[$i] -eq 0x28 -or $contextIl[$i] -eq 0x6F) -and [BitConverter]::ToInt32($contextIl, $i + 1) -eq $applyDefault.MetadataToken) { $callsApply = $true } }
Check ($callsApply) 'alpha.8: the paired partner action context applies native''s default attack mode before native reads it'
# The mounted rider's full attack (docs/MOUNTED-RIDER-FULL-ATTACK.md): the installed facts behind MountedRiderFullAttackPolicy.
function Fields([Reflection.MethodBase]$Method, [byte]$Opcode, [int]$Token) { $il = $Method.GetMethodBody().GetILAsByteArray(); @(for ($i = 0; $i -le $il.Length - 5; $i++) { if ($il[$i] -eq $Opcode -and [BitConverter]::ToInt32($il, $i + 1) -eq $Token) { $i } }) }
$path = GameType 'Kingmaker.TurnBasedMode.PathVisualizer'
$smart = $turnType.GetMethod('UpdateSmartCursorVariants', $any); $predict = $turnType.GetMethod('UpdateActionPredictions', $any)
$setVariant = $turnType.GetMethod('SetSmartCursorVariant', $any); $change = $turnType.GetMethod('TryChangeSmartAction', $any)
$modeToken = $turnType.GetField('m_AttackMode', $any).MetadataToken; $manualToken = $turnType.GetField('m_SmartCursorChangedManually', $any).MetadataToken
$stepMetres = [single]$turnType.GetProperty('MetersOfFiveFootStep').GetValue($null, $null)
Check ([Math]::Abs($stepMetres - 2.286) -lt 0.0001) 'rider full attack: native''s five-foot step is 7.5 feet (2.286 m)'
$variantType = $turnType.GetNestedType('SmartCursorVariant', $any); $context = New-Native $turnType
$list = [Activator]::CreateInstance([Collections.Generic.List``1].MakeGenericType($variantType)); SetField $context $turnType 'm_SmartCursorVariants' $list
[void]$turnType.GetMethod('PrepareSmartCursorVariants', $any).Invoke($context, @())
$order = @($list | ForEach-Object { $v = $_; (@('Movement', 'Attack', 'Spellstike') | ForEach-Object { [string]$variantType.GetField($_, $any).GetValue($v) }) -join '/' }) -join ' '
Check ($order -ceq ('FiveFootStep/FullAttack/MustHave FiveFootStep/SingleAttack/MustHave FiveFootStep/DeliverTouch/NoMatter FiveFootStep/FullAttack/MustNotHave FiveFootStep/SingleAttack/MustNotHave ' +
    'TwoActions/SingleAttack/MustHave TwoActions/DeliverTouch/NoMatter TwoActions/SingleAttack/MustNotHave')) ('rider full attack: native offers a full attack only with a five-foot step, before the single ones: ' + $order)
$smartParameters = @($smart.GetParameters())
Check ($smart.MetadataToken -eq 0x06000C2E -and $smartParameters.Count -eq 2 -and $smartParameters[0].ParameterType -eq [Nullable[single]] -and $smartParameters[0].Name -ceq 'pathLength' -and
    @(Fields $smart 0x28 $turnType.GetProperty('MetersOfFiveFootStep').GetGetMethod().MetadataToken).Count -eq 1) 'rider full attack: the update compares its path length with the five-foot step'
$turnMethods = @($turnType.GetMethods([Reflection.BindingFlags]'Instance,Static,Public,NonPublic,DeclaredOnly') | Where-Object { $null -ne $_.GetMethodBody() })
$callers = @($turnMethods | Where-Object { @(Fields $_ 0x28 $smart.MetadataToken).Count -gt 0 })
Check ($callers.Count -eq 1 -and $callers[0].MetadataToken -eq $predict.MetadataToken) 'rider full attack: only the hover prediction runs that update'
$manualStores = @($turnMethods | Where-Object { @(Fields $_ 0x7D $manualToken).Count -gt 0 })
Check ($manualStores.Count -eq 1 -and $manualStores[0].MetadataToken -eq $change.MetadataToken) 'rider full attack: only the player''s cycle marks the cursor as changed'
$predictIl = $predict.GetMethodBody().GetILAsByteArray(); $demotions = @(Fields $predict 0x7D $modeToken | Where-Object { $predictIl[$_ - 1] -eq 0x59 -and $predictIl[$_ - 2] -eq 0x17 })
Check ($demotions.Count -eq 1 -and @(Fields $predict 0x28 $setVariant.MetadataToken).Count -eq 0) 'rider full attack: an unaffordable prediction lowers the mode by one and leaves the variant index'
$canSet = $turnType.GetMethod('CanSetSmartCursorVariant', $any); $indexToken = $turnType.GetField('m_CurrentSmartCursorIndex', $any).MetadataToken
Check (@(Fields $canSet 0x7B $indexToken).Count -eq 1 -and @(Fields $setVariant 0x28 $canSet.MetadataToken).Count -eq 1) 'rider full attack: an unchanged variant index is never applied again'
# Why a chosen full attack is lost when the pointer leaves the enemy: the hover's end resets the limit, and the next prediction lowers the mode first.
$highlight = $turnType.GetMethod('SetHighlighted', $any); $limit = $turnType.GetMethod('SetMovementLimit', $any); $setMode = $turnType.GetMethod('SetAttackMode', $any)
$highlightIl = $highlight.GetMethodBody().GetILAsByteArray()
Check (@(Fields $highlight 0x7D $indexToken | Where-Object { $highlightIl[$_ - 1] -eq 0x15 }).Count -eq 1 -and @(Fields $highlight 0x28 $limit.MetadataToken).Count -eq 1 -and
    @(Fields $highlight 0x7B $turnType.GetField('m_GroundMovementLimit', $any).MetadataToken).Count -eq 1) 'rider full attack: when the pointer leaves an enemy the variant index becomes -1 and the ground limit returns'
$firstMode = @(Fields $predict 0x28 $setMode.MetadataToken) | Select-Object -First 1; $updateAt = @(Fields $predict 0x28 $smart.MetadataToken) | Select-Object -First 1
Check ($null -ne $firstMode -and $firstMode -lt $updateAt) 'rider full attack: the prediction can lower the mode before it updates the variants'
Check ($variantType.GetField('Enabled', $any).MetadataToken -eq 0x0400708A -and $variantType.GetField('Attack', $any).MetadataToken -eq 0x0400708C -and
    $setVariant.MetadataToken -eq 0x06000C30) 'rider full attack: the variant''s own fields and setter'
$statesFromPath = $path.GetMethod('UpdateActionStatesFromPath', $any)
Check ($statesFromPath.MetadataToken -eq 0x06007021 -and @(0x040049E2, 0x040049E3, 0x040049E4 | Where-Object { @(Fields $statesFromPath 0x7B $_).Count -eq 1 }).Count -eq 3) 'rider full attack: the path writes its step, Move and Standard cost into the given actions once each'
# The hovered enemy's path (docs/MOUNTED-RIDER-FULL-ATTACK.md): what the variants get, and what happens without a completed path.
$length = $path.GetMethod('GetCurrentPathLength', $any); $lengthAt = @(Fields $predict 0x6F $length.MetadataToken)
Check ($length.ReturnType -eq [single] -and $lengthAt.Count -eq 2 -and $lengthAt[0] -lt $updateAt -and $updateAt -lt $lengthAt[1] -and $predictIl[$lengthAt[0] + 5] -eq 0x73) 'rider full attack: the prediction always gives the variants a path length, never none'
$pathToken = $path.GetField('m_CurrentPath', $any).MetadataToken; $pathType = $path.GetField('m_CurrentPath', $any).FieldType; $updatePath = $path.GetMethod('UpdatePath', $any)
$pathStores = @($path.GetMethods([Reflection.BindingFlags]'Instance,Static,Public,NonPublic,DeclaredOnly') | Where-Object { $null -ne $_.GetMethodBody() -and @(Fields $_ 0x7D $pathToken).Count -gt 0 } | ForEach-Object Name | Sort-Object)
# The path type lives in another assembly, so its members are resolved by name instead of compared by token.
function External([Reflection.MethodBase]$Method, [byte]$Opcode, [Reflection.MemberInfo]$Member) { $il = $Method.GetMethodBody().GetILAsByteArray(); @(for ($i = 0; $i -le $il.Length - 5; $i++) { if ($il[$i] -eq $Opcode -and $il[$i + 4] -eq 0x0A) { $found = $null; try { $found = MemberAt ([BitConverter]::ToInt32($il, $i + 1)) } catch { }; if ($null -ne $found -and $found.Name -ceq $Member.Name -and $found.DeclaringType -eq $Member.DeclaringType) { $i } } }) }
$completeAt = @(External $updatePath 0x6F $pathType.GetProperty('CompleteState').GetGetMethod())
Check (($pathStores -join ',') -ceq 'Clear,UpdateChargePath,UpdatePath' -and $completeAt.Count -eq 1 -and $completeAt[0] -lt @(Fields $updatePath 0x7D $pathToken)[0]) 'rider full attack: only a completed path becomes the current one'
$simulator = (GameType 'Kingmaker.View.MovementSimulator').GetConstructors()[0]; $simulatorIl = $simulator.GetMethodBody().GetILAsByteArray()
$waypoints = @(External $simulator 0x7B $pathType.GetField('vectorPath'))
Check ($waypoints.Count -gt 0 -and $simulatorIl[$waypoints[0] - 1] -eq 0x04 -and @(0..($waypoints[0] - 1) | Where-Object { $simulatorIl[$_] -in 0x2C, 0x2D, 0x39, 0x3A }).Count -eq 0) 'rider full attack: the path simulation reads the path without asking whether there is one'
$current = $path.GetMethod('IsCurrentPathForPoint', $any).GetMethodBody().GetILAsByteArray()
Check ($current[0] -eq 0x02 -and $current[1] -eq 0x7B -and [BitConverter]::ToInt32($current, 2) -eq $pathToken -and $current[6] -eq 0x2D -and $current[8] -eq 0x16 -and $current[9] -eq 0x2A) 'rider full attack: a click without a current path is dropped'
$modeStores = @($turnMethods | Where-Object { @(Fields $_ 0x7D $modeToken).Count -gt 0 } | ForEach-Object Name | Sort-Object)
$constructorStores = @($turnType.GetConstructors($any) | Where-Object { -not $_.IsStatic -and @(Fields $_ 0x7D $modeToken).Count -gt 0 }).Count
Check (($modeStores -join ',') -ceq 'SetAttackMode,UpdateActionPredictions' -and $constructorStores -eq 0) 'rider full attack: a turn starts with a single attack, and only a prediction or a choice changes that'
$stepLeft = $turnType.GetMethod('GetRemainingFiveFootStepRange', $any); $hasStep = $turnType.GetMethod('HasFiveFootStep', $any)
Check ($stepLeft.ReturnType -eq [single] -and @(Fields $stepLeft 0x28 $turnType.GetProperty('MetersMovedByFiveFootStep').GetGetMethod().MetadataToken).Count -eq 1 -and
    @(Fields $hasStep 0x28 $turnType.GetMethod('ShouldRestrictFiveFootStep', $any).MetadataToken).Count -eq 1) 'rider full attack: the step left is the step less what was stepped, and none after ordinary movement'
# The step's mark on the turn (ImmuneAttackOfOpportunityOnDisengage): cleared first in every turn tick, set while a step moves, asked for the current unit.
$immuneSet = $turnType.GetProperty('ImmuneAttackOfOpportunityOnDisengage').GetSetMethod($true).MetadataToken; $turnTick = $turnType.GetMethod('Tick', $any)
$tickIl = $turnTick.GetMethodBody().GetILAsByteArray(); $leaving = $combatState.GetMethod('ShouldAttackOnDisengage', $any)
Check ($tickIl[0] -eq 0x02 -and $tickIl[1] -eq 0x16 -and [BitConverter]::ToInt32($tickIl, 3) -eq $immuneSet -and
    @(Fields ($turnType.GetMethod('TickMovement', $any)) 0x28 $immuneSet).Count -eq 1 -and
    @($turnMethods | Where-Object { @(Fields $_ 0x28 $immuneSet).Count -gt 0 }).Count -eq 2 -and
    @(Fields $leaving 0x6F $turnType.GetProperty('ImmuneAttackOfOpportunityOnDisengage').GetGetMethod().MetadataToken).Count -eq 1) 'rider full attack: a step marks its own turn against attacks for leaving, tick by tick'
$restrictionReaders = 0
foreach ($method in $attackType.GetMethods([Reflection.BindingFlags]'Instance,Static,Public,NonPublic,DeclaredOnly')) { if ($null -ne $method.GetMethodBody()) { $restrictionReaders += @(Fields $method 0x6F 0x06009391).Count } }
Check ($restrictionReaders -eq 1) 'rider full attack: the attack planner asks the movement restriction once'
# A mount's Pounce in its rider's charge (MountedPairAttackCommand.StartNativeAttack) stands on these: what the planner lets forbid a full attack, what the
# game's own charge ignores, and that the switch used instead is the command's own and read by the planner alone.
$declared = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic,DeclaredOnly'
function Calls([Reflection.MethodBase]$Method, [int]$Token) { @(@(Fields $Method 0x28 $Token) + @(Fields $Method 0x6F $Token) | Sort-Object) }
function Callers([Type]$Type, [int]$Token) { @($Type.GetMethods($declared) | Where-Object { $null -ne $_.GetMethodBody() -and @(Calls $_ $Token).Count } | ForEach-Object Name | Sort-Object) -join ',' }
$force = $attackType.GetProperty('ForceFullAttack', $any); $restricted = $attackType.GetMethod('IsFullAttackRestricted', $any); $commandType = GameType 'Kingmaker.UnitLogic.Commands.Base.UnitCommand'
Check ($force.DeclaringType -eq $attackType -and -not $force.GetGetMethod($true).IsStatic -and (Callers $attackType $force.GetGetMethod($true).MetadataToken) -ceq 'InitAttacks') 'mount Pounce: ForceFullAttack belongs to one attack and only its planner reads it'
$turnBased = @(GameType 'TurnBased.Controllers.CombatController').GetMethod('IsInTurnBasedCombat', $any).MetadataToken
$lostMove = @((IlTokens $restricted).Keys | Where-Object { ($_ -shr 24) -eq 6 } | ForEach-Object { try { MemberAt $_ } catch { } } | Where-Object { $_.Name -ceq 'IsMoveActionRestricted' })
$ignores = $commandType.GetProperty('IsIgnoreCooldown', $any).GetGetMethod($true).MetadataToken
Check ($lostMove.Count -eq 1 -and @(Calls $restricted $turnBased).Count -eq 1 -and @(Calls $restricted $lostMove[0].MetadataToken).Count -eq 1 -and @(Calls $restricted $ignores).Count -eq 1 -and
    @(Calls $restricted $turnBased)[0] -lt @(Calls $restricted $lostMove[0].MetadataToken)[0] -and @(Calls $restricted $lostMove[0].MetadataToken)[0] -lt @(Calls $restricted $ignores)[0]) 'mount Pounce: on a turn a lost move action forbids a full attack before an ignored cooldown allows it'
$ignore = $commandType.GetMethod('IgnoreCooldown', $any).MetadataToken; $mark = $attackType.GetProperty('IsCharge', $any).GetSetMethod($true).MetadataToken
$chargeRoutines = @((GameType 'Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge').GetNestedTypes($any) | ForEach-Object { $_.GetMethods($declared) } | Where-Object { $null -ne $_.GetMethodBody() -and @(Calls $_ $mark).Count })
Check ($chargeRoutines.Count -eq 2 -and @($chargeRoutines | Where-Object { @(Calls $_ $ignore).Count -ne 1 -or @(Calls $_ $ignore)[0] -gt @(Calls $_ $mark)[0] }).Count -eq 0) 'mount Pounce: the game''s own charge, on a turn and in real time, ignores cooldowns for its attack'
# The planner's branches themselves, decoded: a lost move action answers yes, then ignored cooldowns answer no, and only after both does the answer of the
# getter count, which holds the actor's travel and the attack mode chosen with the cursor (EnabledFullAttack). ForceFullAttack alone makes the plan full.
$codes = @{}; foreach ($field in [Reflection.Emit.OpCodes].GetFields([Reflection.BindingFlags]'Public,Static')) { $o = $field.GetValue($null); $codes[[int]($o.Value -band 0xFFFF)] = $o }
function Flow([Reflection.MethodBase]$Method, [int]$Until = 0) {
    $il = $Method.GetMethodBody().GetILAsByteArray(); $rows = New-Object Collections.ArrayList; $index = @{}; $i = 0
    while ($i -lt $il.Length) {
        $index[$i] = $rows.Count; $code = [int]$il[$i++]; if ($code -eq 0xFE) { $code = 0xFE00 -bor $il[$i++] }; $o = $codes[$code]; $kind = [string]$o.OperandType; $text = ''; $jump = $null
        $size = switch ($kind) { 'InlineNone' { 0 } { $_ -in 'ShortInlineBrTarget','ShortInlineI','ShortInlineVar' } { 1 } 'InlineVar' { 2 } { $_ -in 'InlineI8','InlineR' } { 8 } default { 4 } }
        if ($kind -ceq 'ShortInlineBrTarget') { $jump = $i + 1 + $(if ($il[$i] -gt 127) { $il[$i] - 256 } else { $il[$i] }) } elseif ($kind -ceq 'InlineBrTarget') { $jump = $i + 4 + [BitConverter]::ToInt32($il, $i) }
        elseif ($kind -ceq 'InlineMethod') { $text = (MemberAt ([BitConverter]::ToInt32($il, $i))).Name }
        [void]$rows.Add([pscustomobject]@{ op = ($o.Name -creplace '\.s$', ''); text = $text; jump = $jump }); $i += $size
        if ($Until -and $text -and (MemberAt ([BitConverter]::ToInt32($il, $i - 4))).MetadataToken -eq $Until) { break }
    }
    return @($rows | ForEach-Object { if ($null -ne $_.jump) { "$($_.op) $(if ($index.ContainsKey($_.jump)) { $index[$_.jump] } else { 'out' })" } elseif ($_.text) { "$($_.op) $($_.text)" } else { $_.op } })
}
$answer = (Flow $restricted) -join '; '
Check ($answer -ceq ('call IsInTurnBasedCombat; brfalse 17; ldarg.0; call get_Executor; callvirt get_IsInCombat; brfalse 17; ldarg.0; call get_Executor; callvirt IsMoveActionRestricted; brfalse 12; ldc.i4.1; ret; ' +
    'ldarg.0; call get_IsIgnoreCooldown; brfalse 17; ldc.i4.0; ret; ldarg.1; ret')) 'mount Pounce: an attack that ignores cooldowns, the game''s own charge, is refused for a lost move action and for nothing else on a turn'
$plan = @(Flow ($attackType.GetMethod('InitAttacks', $any)) $attackType.GetProperty('IsFullAttack', $any).GetSetMethod($true).MetadataToken); $asks = [array]::IndexOf($plan, 'call get_ForceFullAttack'); $refused = [array]::IndexOf($plan, 'call IsFullAttackRestricted')
function Target([string]$Row) { if ($Row -cnotmatch '^brtrue (\d+)$') { return '' }; return [string]$plan[[int]$Matches[1]] + '; ' + [string]$plan[[int]$Matches[1] + 1] }
Check ($asks -gt 0 -and $asks -lt $refused -and ($plan[($asks + 1)..($asks + 2)] -join '; ') -ceq 'ldloc.0; or' -and (Target $plan[$asks + 3]) -ceq 'ldc.i4.1; call set_IsFullAttack' -and
    $plan[$plan.Count - 1] -ceq 'call set_IsFullAttack' -and (Target $plan[$refused + 1]) -clike 'ldc.i4.0; br *') 'mount Pounce: ForceFullAttack makes the plan full before the refusal is asked, and the refusal alone would make it one attack'
$mode = $combatState.GetProperty('IsFullAttackRestrictedBecauseOfMoveAction').GetGetMethod()
Check (@(Calls $mode $turnType.GetProperty('EnabledFullAttack', $any).GetGetMethod($true).MetadataToken).Count -eq 1) 'mount Pounce: the attack mode is asked in the getter alone, which that charge skips'
# In real time only a Move command that is no walking sets the time that forbids a full attack: a ride never does, and what does is left alone.
$lastMove = $combatState.GetField('m_LastUsageOfMoveActionTime', $any).MetadataToken; $walk = (GameType 'Kingmaker.UnitLogic.Commands.UnitMoveTo').MetadataToken
$movers = @($combatState.GetMethods($declared) | Where-Object { $null -ne $_.GetMethodBody() -and @(Fields $_ 0x7D $lastMove).Count }); $acted = $combatState.GetMethod('HandleUnitCommandDidAct', $any)
Check ($movers.Count -eq 2 -and @($movers | ForEach-Object Name) -ccontains 'HandleUnitCommandDidAct' -and @(Fields $acted 0x75 $walk).Count -eq 1 -and @(Fields $acted 0x75 $walk)[0] -lt @(Fields $acted 0x7D $lastMove)[0] -and
    @(Fields ($combatState.GetProperty('IsFullAttackRestrictedBecauseOfMoveAction').GetGetMethod()) 0x7B $lastMove).Count -eq 1) 'mount Pounce: in real time a move action other than walking forbids a full attack, a ride does not'
$switchers = New-Object Collections.ArrayList; $forces = @{}
foreach ($type in @($kmc.GetTypes() | Where-Object { $_.Namespace -ceq 'KingmakerMountedCombat.Integration' })) { foreach ($m in $type.GetMethods($declared)) {
    if ($null -eq $m.GetMethodBody()) { continue }; $il = $m.GetMethodBody().GetILAsByteArray()
    for ($i = 0; $i -le $il.Length - 5; $i++) { if (($il[$i] -eq 0x28 -or $il[$i] -eq 0x6F) -and $il[$i + 4] -eq 0x0A) { $token = [BitConverter]::ToInt32($il, $i + 1); if (-not $forces.ContainsKey($token)) { $name = $null; try { $name = $kmc.ManifestModule.ResolveMember($token).Name } catch { }; $forces[$token] = $name -ceq 'set_ForceFullAttack' }; if ($forces[$token]) { [void]$switchers.Add($type.Name + '.' + $m.Name) } } }
} }
Check ((@($switchers | Sort-Object -Unique) -join ',') -ceq 'MountedPairAttackCommand.StartNativeAttack' -and $switchers.Count -eq 2) 'mount Pounce: the mod sets the switch for its own strike''s native start and takes it back there'
Write-Host ('Mounted alpha 2 native contract (orders) PASS=' + $script:passed + ' FAIL=0')
