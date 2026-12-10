[CmdletBinding()]
param([string]$Configuration = 'Release')
# Mounted ranged provocation (owner report 2026-12-09; docs/MOUNTED-RANGED-AOO-PROVOCATION.md): installed-contract and production-path
# checks of the two call sites the repair is bound at.
#   1. The installed chain, by exact token and IL: UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll) 06009352 queues the
#      initiator of a ranged or ranged-touch roll unless the roll's DoNotProvokeAttacksOfOpportunity is set, through its one call of
#      ProvokeAttackOfOpportunity 06009353; Tick 0600934C refreshes engagement (TickUnit) and then asks each queued unit's own
#      CombatState.EngagedBy, one read, through UnitCombatState.AttackOfOpportunity 060093A1; native engagement measures reach against
#      the engaged unit's own position and body (UnitEngagementExtension.IsReach); Point-Blank Master writes the roll's flag.
#   2. The native members the production bridge reads.
#   3. The product's two call-site rewrites (MountedRangedProvocationSeam) on exact, missing, repeated and differently shaped sites: a
#      site that is not exactly the installed one is left untouched and reported, never half-rewritten.
#   4. The same rewrites applied through the installed Harmony12 to the REAL installed methods in this detached process, read back and
#      unpatched.
# Not covered: any game run. Behavior (who is asked, native's answers, cadence, lifecycle) is in Test-MountedAlpha2AttackPathHarness.ps1.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab = [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))
$layout = (Get-Content -Raw -LiteralPath (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$data = Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data'
$managed = Join-Path $data 'Managed'
$productDll = Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
$script:passed = 0
function Check([bool]$Value, [string]$Label) { if (-not $Value) { throw ('Mounted ranged provocation native contract: ' + $Label) }; $script:passed++; Write-Host ('PASS ' + $Label) }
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
$any = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
$module = $game.ManifestModule
function MemberAt([int]$Token) { $module.ResolveMember($Token) }
$script:opOne = @{}; $script:opTwo = @{}
foreach ($f in [Reflection.Emit.OpCodes].GetFields()) { $o = $f.GetValue($null); if ($o.Size -eq 1) { $script:opOne[[int]$o.Value] = $o } else { $script:opTwo[[int]($o.Value -band 0xFF)] = $o } }
# The method's IL as ';opcode operand;...' with member operands resolved by name (the form the other native contract scripts use).
function IlText([Reflection.MethodBase]$Method) {
    $il = $Method.GetMethodBody().GetILAsByteArray(); $i = 0; $out = New-Object 'System.Collections.Generic.List[string]'
    while ($i -lt $il.Length) {
        $c = $il[$i]; $i++
        if ($c -eq 0xFE) { $op = $script:opTwo[[int]$il[$i]]; $i++ } else { $op = $script:opOne[[int]$c] }
        $arg = ''
        switch ($op.OperandType.ToString()) {
            'InlineNone' { }
            'ShortInlineBrTarget' { $i += 1 }
            'InlineBrTarget' { $i += 4 }
            { $_ -in 'ShortInlineI','ShortInlineVar' } { $arg = $il[$i].ToString(); $i += 1 }
            'InlineVar' { $i += 2 }
            'InlineI' { $arg = [BitConverter]::ToInt32($il, $i).ToString(); $i += 4 }
            'InlineI8' { $i += 8 }
            'ShortInlineR' { $arg = [BitConverter]::ToSingle($il, $i).ToString('R'); $i += 4 }
            'InlineR' { $i += 8 }
            'InlineSwitch' { $n = [BitConverter]::ToInt32($il, $i); $i += 4 + 4 * $n }
            default { try { $arg = $Method.Module.ResolveMember([BitConverter]::ToInt32($il, $i)).Name } catch { $arg = '?' }; $i += 4 }
        }
        $out.Add(($op.Name + ' ' + $arg).Trim())
    }
    ';' + ($out -join ';') + ';'
}
function Count([string]$Text, [string]$Pattern) { @([regex]::Matches($Text, [regex]::Escape($Pattern))).Count }

# ---- 1. the installed chain ------------------------------------------------------------------------------------------------------------
$controller = GameType 'Kingmaker.Controllers.Combat.UnitCombatEngagementController'
$state = GameType 'Kingmaker.Controllers.Combat.UnitCombatState'
$unit = GameType 'Kingmaker.EntitySystem.Entities.UnitEntityData'
$roll = GameType 'Kingmaker.RuleSystem.Rules.RuleAttackRoll'
$handler = MemberAt 0x06009352; $provoke = MemberAt 0x06009353; $tick = MemberAt 0x0600934C; $opportunity = MemberAt 0x060093A1
Check ($handler.Name -ceq 'OnEventDidTrigger' -and $handler.DeclaringType -eq $controller -and @($handler.GetParameters()).Count -eq 1 -and
    $handler.GetParameters()[0].ParameterType -eq $roll) '06009352 is UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll) (the ranged roll handler)'
Check ($provoke.Name -ceq 'ProvokeAttackOfOpportunity' -and $provoke.DeclaringType -eq $controller -and $provoke.IsPublic -and @($provoke.GetParameters()).Count -eq 1 -and
    $provoke.GetParameters()[0].ParameterType -eq $unit -and $provoke.ReturnType -eq [void]) '06009353 is public UnitCombatEngagementController.ProvokeAttackOfOpportunity(UnitEntityData) (native''s queueing call; the helper calls it unchanged)'
Check ($tick.Name -ceq 'Tick' -and $tick.DeclaringType -eq $controller -and @($tick.GetParameters()).Count -eq 0) '0600934C is UnitCombatEngagementController.Tick()'
Check ($opportunity.Name -ceq 'AttackOfOpportunity' -and $opportunity.DeclaringType -eq $state -and $opportunity.ReturnType -eq [bool] -and
    ((@($opportunity.GetParameters() | ForEach-Object { $_.ParameterType.Name + ' ' + $_.Name }) -join ',') -ceq 'UnitEntityData target,Boolean simulate')) '060093A1 is bool UnitCombatState.AttackOfOpportunity(UnitEntityData target, bool simulate) (the names the observation postfix binds)'
$handlerText = IlText $handler
Check ($handlerText -ceq ';ldarg.1;callvirt get_AttackType;ldc.i4.2;beq.s;ldarg.1;callvirt get_AttackType;ldc.i4.3;bne.un.s;ldarg.1;callvirt get_DoNotProvokeAttacksOfOpportunity;brtrue.s;ldarg.0;ldarg.1;ldfld Initiator;call ProvokeAttackOfOpportunity;ret;') 'installed ranged roll handler: attack type 2 (Ranged) or 3 (RangedTouch), and not DoNotProvokeAttacksOfOpportunity, then exactly `ldarg.0; ldarg.1; ldfld Initiator; call ProvokeAttackOfOpportunity`; nothing else'
$attackType = GameType 'Kingmaker.RuleSystem.AttackType'
Check ([int][Enum]::Parse($attackType, 'Ranged') -eq 2 -and [int][Enum]::Parse($attackType, 'RangedTouch') -eq 3) 'installed AttackType.Ranged is 2 and RangedTouch is 3 (the two values the handler compares)'
$tickText = IlText $tick
$closure = $controller.GetNestedType('<>c__DisplayClass4_0', [Reflection.BindingFlags]'NonPublic')
$closureCall = if ($null -eq $closure) { $null } else { $closure.GetMethod('<Tick>b__0', $any) }
Check ((Count $tickText ';callvirt get_EngagedBy;') -eq 1 -and
    $tickText.Contains(';ldfld unit;callvirt get_CombatState;callvirt get_EngagedBy;ldloc.s 5;ldftn <Tick>b__0;newobj .ctor;call ForEach;') -and
    $null -ne $closureCall -and (IlText $closureCall) -ceq ';ldarg.1;callvirt get_CombatState;ldarg.0;ldfld unit;ldc.i4.0;callvirt AttackOfOpportunity;pop;ret;') 'installed Tick reads the queued unit''s own CombatState.EngagedBy exactly once and asks each of its units through AttackOfOpportunity(unit, false); no other collection is consulted for a provocation'
$engagedRead = $tickText.IndexOf(';callvirt get_EngagedBy;'); $refresh = $tickText.IndexOf(';call TickUnit;'); $clear = $tickText.LastIndexOf(';callvirt Clear;')
Check ($refresh -ge 0 -and $refresh -lt $engagedRead -and $clear -gt $engagedRead -and
    $tickText.IndexOf(';callvirt set_PreventAttacksOfOpporunityNextFrame;') -gt $clear) 'installed Tick order: engagement refresh (TickUnit) for every unit, then the provocation loop, then the queue is cleared and the per-frame prevention flags reset (candidates added at the EngagedBy read are asked inside native''s own window)'
$engagedBy = $state.GetProperty('EngagedBy')
$unitEnumerable = [System.Collections.Generic.IEnumerable``1].MakeGenericType($unit)
Check ($null -ne $engagedBy -and $unitEnumerable.IsAssignableFrom($engagedBy.PropertyType) -and $state.GetField('Unit').FieldType -eq $unit) 'UnitCombatState.EngagedBy is an IEnumerable<UnitEntityData> (the helper''s return type) and UnitCombatState.Unit is its unit'
$extension = GameType 'Kingmaker.Controllers.Combat.UnitEngagementExtension'
$isReach = @($extension.GetMethods($any) | Where-Object { $_.Name -ceq 'IsReach' -and @($_.GetParameters()).Count -eq 3 })[0]
$isEngage = $extension.GetMethod('IsEngage', $any)
$reachText = IlText $isReach; $engageText = IlText $isEngage
Check ($reachText.Contains(';callvirt DistanceTo;') -and (Count $reachText ';callvirt get_Corpulence;') -eq 2 -and $reachText.Contains(';callvirt HasLOS;') -and
    $engageText.Contains(';call IsReach;') -and $engageText.Contains(';call GetThreatHand;') -and $engageText.Contains(';call Calculate;')) 'installed engagement (the cause): a unit engages another when able to act with a threat hand, when the OTHER unit''s own position is nearer than both units'' own corpulences plus the threat weapon''s range with sight (IsReach), and not at total concealment'
$tickUnitText = IlText ($controller.GetMethod('TickUnit', $any))
Check ($tickUnitText.Contains(';callvirt get_Memory;callvirt get_Enemies;') -and $tickUnitText.Contains(';callvirt get_IsConscious;') -and
    $tickUnitText.Contains(';call IsEngage;') -and $tickUnitText.Contains(';callvirt Engage;') -and $tickUnitText.Contains(';callvirt Disengage;')) 'installed TickUnit engages each remembered conscious enemy the unit IsEngage, and disengages the rest (the rider-specific terms the bridge keeps: memory, consciousness, sight, concealment)'
foreach ($name in @('Kingmaker.Designers.Mechanics.Facts.PointBlankMaster', 'Kingmaker.Designers.Mechanics.Facts.PointBlankMasterParametrized')) {
    $about = (GameType $name).GetMethod('OnEventAboutToTrigger', [Type[]]@($roll))
    Check ($null -ne $about -and (IlText $about).Contains(';ldc.i4.1;callvirt set_DoNotProvokeAttacksOfOpportunity;')) ($name.Split('.')[-1] + '.OnEventAboutToTrigger(RuleAttackRoll) sets the roll''s DoNotProvokeAttacksOfOpportunity (the native exemption the handler then honours; the repair never reads or writes it)')
}

# ---- 2. the native members the bridge reads --------------------------------------------------------------------------------------------
$memory = $unit.GetProperty('Memory'); $enemies = if ($null -eq $memory) { $null } else { $memory.PropertyType.GetProperty('Enemies') }
$info = if ($null -eq $enemies) { $null } else { $enemies.PropertyType.GetGenericArguments()[0] }
$concealment = GameType 'Kingmaker.UnitLogic.Parts.UnitPartConcealment'
$calculate = $concealment.GetMethod('Calculate', [Reflection.BindingFlags]'Static,Public')
$withWeapon = $roll.GetProperty('RuleAttackWithWeapon')
$initiator = (GameType 'Kingmaker.RuleSystem.RulebookEvent').GetField('Initiator')
Check ($null -ne $info -and $info.GetProperty('Unit').PropertyType -eq $unit -and
    $null -ne $unit.GetMethod('HasLOS', [Type[]]@($unit)) -and
    $null -ne $calculate -and $calculate.ReturnType.FullName -ceq 'Kingmaker.Enums.Concealment' -and [Enum]::IsDefined($calculate.ReturnType, 'Total') -and
    (@($calculate.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ',') -ceq 'UnitEntityData,UnitEntityData,Boolean' -and $calculate.GetParameters()[2].IsOptional -and
    $null -ne $withWeapon -and $withWeapon.PropertyType.FullName -ceq 'Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon' -and
    $null -ne $roll.GetProperty('Weapon') -and $null -ne $initiator -and $initiator.FieldType -eq $unit) 'the bridge''s native reads exist as compiled: UnitEntityData.Memory.Enemies[].Unit, HasLOS(UnitEntityData), UnitPartConcealment.Calculate(...) with Concealment.Total, RuleAttackRoll.RuleAttackWithWeapon and Weapon, RulebookEvent.Initiator'
$weaponRule = GameType 'Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon'
$weaponRuleText = (@($weaponRule.GetMethods($any) | Where-Object { $null -ne $_.GetMethodBody() } | ForEach-Object { IlText $_ }) -join '')
Check ($weaponRuleText.Contains(';callvirt set_RuleAttackWithWeapon;')) 'installed RuleAttackWithWeapon marks the RuleAttackRoll it triggers (RuleAttackWithWeapon set): a weapon attack''s roll is told from a spell''s ranged touch roll, which has none'

# ---- 3. the product's rewrites on synthetic sites --------------------------------------------------------------------------------------
$patches = KmcType 'KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods'
$seam = KmcType 'KingmakerMountedCombat.Integration.MountedRangedProvocationSeam'
$rollTranspiler = $patches.GetMethod('RangedRollProvocationTranspiler', $any); $candidatesTranspiler = $patches.GetMethod('ProvocationCandidatesTranspiler', $any)
$rollHelper = $patches.GetMethod('NativeRangedRollProvocation', $any); $candidatesHelper = $patches.GetMethod('NativeProvocationCandidates', $any)
$tickPostfix = $patches.GetMethod('EngagementTickPostfix', $any); $requestPostfix = $patches.GetMethod('OpportunityRequestPostfix', $any)
function Signature($Method) { if ($null -eq $Method) { '' } else { $Method.ReturnType.Name + ' (' + (@($Method.GetParameters() | ForEach-Object { $_.ParameterType.Name + ' ' + $_.Name }) -join ',') + ')' } }
Check ((Signature $rollHelper) -ceq 'Void (UnitCombatEngagementController controller,UnitEntityData unit,RuleAttackRoll rule)' -and
    (IlText $rollHelper).StartsWith(';ldarg.0;ldarg.1;callvirt ProvokeAttackOfOpportunity;') -and (Count (IlText $rollHelper) 'ProvokeAttackOfOpportunity;') -eq 1) 'the roll site''s helper takes (controller, unit, rule) and its first act is native''s own ProvokeAttackOfOpportunity(unit), once (an exception from it propagates as before; the observation follows)'
Check ($candidatesHelper.ReturnType -eq $unitEnumerable -and
    ((@($candidatesHelper.GetParameters() | ForEach-Object { $_.ParameterType.Name + ' ' + $_.Name }) -join ',') -ceq 'UnitCombatState state,UnitCombatEngagementController controller') -and
    (IlText $candidatesHelper).StartsWith(';ldarg.0;callvirt get_EngagedBy;')) 'the tick site''s helper takes (state, controller), returns IEnumerable<UnitEntityData>, and its first act is native''s own EngagedBy read'
Check ((Signature $tickPostfix) -ceq 'Void (UnitCombatEngagementController __instance)' -and
    (Signature $requestPostfix) -ceq 'Void (UnitCombatState __instance,UnitEntityData target,Boolean simulate,Boolean __result)') 'the two postfixes bind by the installed names: Tick(__instance); AttackOfOpportunity(__instance, target, simulate, __result) (observation only: no ref parameter, no result write)'
$ci = $rollTranspiler.GetParameters()[0].ParameterType.GetGenericArguments()[0]
$ops = [Reflection.Emit.OpCodes]
function New-Ci($Op, $Operand) { [Activator]::CreateInstance($ci, @($Op, $Operand)) }
function Invoke-Rewrite($Transpiler, [object[]]$Items) {
    $list = [Activator]::CreateInstance([System.Collections.Generic.List``1].MakeGenericType($ci)); foreach ($item in $Items) { [void]$list.Add($item) }
    , @($Transpiler.Invoke($null, [object[]]@(, $list)) | ForEach-Object { $_ })
}
function Shape($Items) { (@($Items | ForEach-Object { $_.opcode.Name + $(if ($_.operand -is [Reflection.MemberInfo]) { ' ' + $_.operand.Name } else { '' }) }) -join ';') }
function Status([string]$Name) { [string]$seam.GetProperty($Name, $any).GetValue($null, $null) }
function New-RollSite { @((New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Ldfld $initiator), (New-Ci $ops::Call $provoke), (New-Ci $ops::Ret $null)) }
$rollBound = Invoke-Rewrite $rollTranspiler (New-RollSite); $rollBoundStatus = Status 'RollSiteStatus'
Check ((Shape $rollBound) -ceq 'ldarg.0;ldarg.1;ldfld Initiator;ldarg.1;call NativeRangedRollProvocation;ret' -and $rollBoundStatus -ceq 'bound') ('roll site rewrite: `ldarg.0; ldarg.1; ldfld Initiator; call ProvokeAttackOfOpportunity` becomes `...; ldarg.1; call NativeRangedRollProvocation` (status ' + $rollBoundStatus + ')')
$rollCases = [ordered]@{
    'no ProvokeAttackOfOpportunity call' = @((New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Ldfld $initiator), (New-Ci $ops::Pop $null), (New-Ci $ops::Pop $null), (New-Ci $ops::Ret $null))
    'two ProvokeAttackOfOpportunity calls' = @(New-RollSite) + @(New-RollSite)
    'a different argument shape' = @((New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Call $provoke), (New-Ci $ops::Ret $null))
}
foreach ($entry in $rollCases.GetEnumerator()) {
    $before = Shape $entry.Value; $after = Invoke-Rewrite $rollTranspiler $entry.Value; $status = Status 'RollSiteStatus'
    Check ((Shape $after) -ceq $before -and $status.StartsWith('unbound: ') -and -not [bool]$seam.GetProperty('Bound', $any).GetValue($null, $null)) ('roll site with ' + $entry.Key + ': left exactly as found and reported (' + $status + ')')
}
$combatStateGet = $unit.GetProperty('CombatState').GetGetMethod(); $engagedByGet = $engagedBy.GetGetMethod()
$displayUnit = $closure.GetField('unit', $any)
$forEach = @((GameType 'Kingmaker.Utility.LinqExtensions').GetMethods() | Where-Object { $_.Name -ceq 'ForEach' -and $_.IsGenericMethodDefinition -and @($_.GetParameters()).Count -eq 2 -and $_.GetParameters()[0].ParameterType.Name -ceq 'IEnumerable`1' })[0].MakeGenericMethod($unit)
$actionCtor = [Action``1].MakeGenericType($unit).GetConstructors()[0]
function New-TickSite { @((New-Ci $ops::Ldloc_S 5), (New-Ci $ops::Ldfld $displayUnit), (New-Ci $ops::Callvirt $combatStateGet), (New-Ci $ops::Callvirt $engagedByGet), (New-Ci $ops::Ldloc_S 5),
    (New-Ci $ops::Ldftn $closureCall), (New-Ci $ops::Newobj $actionCtor), (New-Ci $ops::Call $forEach), (New-Ci $ops::Ret $null)) }
$tickBound = Invoke-Rewrite $candidatesTranspiler (New-TickSite); $tickBoundStatus = Status 'CandidatesSiteStatus'
Check ((Shape $tickBound) -ceq 'ldloc.s;ldfld unit;callvirt get_CombatState;ldarg.0;call NativeProvocationCandidates;ldloc.s;ldftn <Tick>b__0;newobj .ctor;call ForEach;ret' -and $tickBoundStatus -ceq 'bound') ('tick site rewrite: `callvirt get_EngagedBy` becomes `ldarg.0; call NativeProvocationCandidates`; the delegate and ForEach that ask each unit stay native''s (status ' + $tickBoundStatus + ')')
$withoutForEach = @(New-TickSite); $withoutForEach[7] = New-Ci $ops::Pop $null
$otherOwner = @(New-TickSite); $otherOwner[2] = New-Ci $ops::Nop $null
$tickCases = [ordered]@{
    'no EngagedBy read' = @((New-Ci $ops::Ldloc_S 5), (New-Ci $ops::Ldfld $displayUnit), (New-Ci $ops::Callvirt $combatStateGet), (New-Ci $ops::Pop $null), (New-Ci $ops::Ret $null))
    'two EngagedBy reads' = @(New-TickSite) + @(New-TickSite)
    'an EngagedBy read that does not feed the native ForEach' = $withoutForEach
    'an EngagedBy read not taken from the queued unit''s CombatState' = $otherOwner
}
foreach ($entry in $tickCases.GetEnumerator()) {
    $before = Shape $entry.Value; $after = Invoke-Rewrite $candidatesTranspiler $entry.Value; $status = Status 'CandidatesSiteStatus'
    Check ((Shape $after) -ceq $before -and $status.StartsWith('unbound: ') -and -not [bool]$seam.GetProperty('Bound', $any).GetValue($null, $null)) ('tick site with ' + $entry.Key + ': left exactly as found and reported (' + $status + ')')
}

# ---- 4. the rewrites through the installed Harmony12 on the REAL installed methods ------------------------------------------------------
$h12 = $ci.Assembly
$hiType = $h12.GetType('Harmony12.HarmonyInstance', $true); $hmType = $h12.GetType('Harmony12.HarmonyMethod', $true)
$harmonyLib = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -ceq '0Harmony' }) | Select-Object -First 1
if ($null -eq $harmonyLib) { $harmonyLib = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityModManager\0Harmony.dll')) }
$processor = $harmonyLib.GetType('HarmonyLib.PatchProcessor', $true)
$getCurrent = @($processor.GetMethods() | Where-Object { $_.Name -ceq 'GetCurrentInstructions' -and $_.IsStatic -and $_.GetParameters().Count -eq 3 })[0]
$getOriginal = @($processor.GetMethods() | Where-Object { $_.Name -ceq 'GetOriginalInstructions' -and $_.IsStatic -and $_.GetParameters().Count -eq 2 })[0]
$patchMethod = @($hiType.GetMethods() | Where-Object { $_.Name -ceq 'Patch' -and $_.GetParameters().Count -eq 4 })[0]
if (-not ('KmcProvocationDetourBoundary' -as [type])) { Add-Type -TypeDefinition 'public static class KmcProvocationDetourBoundary { public static System.Reflection.MethodBase Target; public static int Skipped; public static bool SkipDetour(System.Reflection.MethodBase method) { if (Target == null || method != Target) return true; Skipped++; return false; } }' }
# Applies one product transpiler alone to one real installed method and returns the original and the patched instruction lists. Where this
# detached process cannot write the jump into the live original, only that jump is skipped for this method (the precedent of
# Test-GunslingerClickComposition.ps1 and Test-MmrTbApproachNativeContract.ps1): the transpiler and Harmony's replacement build still run.
function Invoke-RealTranspile([Reflection.MethodBase]$Target, [Reflection.MethodInfo]$Transpiler, [string]$Id) {
    $harmony = $hiType.GetMethod('Create').Invoke($null, @($Id)); $boundaryId = $Id + '.boundary'; $boundary = $hiType.GetMethod('Create').Invoke($null, @($boundaryId))
    $transpilerMethod = [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo]$Transpiler))
    $result = @{ Original = @($getOriginal.Invoke($null, @($Target, $null))); Current = $null; Error = $null; Direct = $true; OwnersAfter = -1 }
    try {
        $direct = $null
        try { [void]$patchMethod.Invoke($harmony, @($Target, $null, $null, $transpilerMethod)) } catch { $direct = $_.Exception; while ($direct.InnerException) { $direct = $direct.InnerException } }
        if ($null -ne $direct) {
            $result.Direct = $false
            Write-Host ('INFO real transpile of ' + $Target.Name + ': direct patch refused detached (' + $direct.GetType().Name + ': ' + $direct.Message + '); retrying with only the detour skipped')
            [KmcProvocationDetourBoundary]::Target = $Target; [KmcProvocationDetourBoundary]::Skipped = 0
            $detour = $harmonyLib.GetType('HarmonyLib.PatchTools', $true).GetMethod('DetourMethod', [Reflection.BindingFlags]'Static,Public,NonPublic')
            [void]$patchMethod.Invoke($boundary, @($detour, [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcProvocationDetourBoundary].GetMethod('SkipDetour'))), $null, $null))
            try { [void]$patchMethod.Invoke($harmony, @($Target, $null, $null, $transpilerMethod)) }
            catch { $result.Error = $_.Exception; while ($result.Error.InnerException) { $result.Error = $result.Error.InnerException } }
        }
        if ($null -eq $result.Error) { $result.Current = @($getCurrent.Invoke($null, @($Target, [int]::MaxValue, $null))) }
    }
    finally {
        [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($harmony, @($Id))
        $infoAfter = $hiType.GetMethod('GetPatchInfo').Invoke($harmony, @($Target))
        $result.OwnersAfter = if ($null -eq $infoAfter) { 0 } else { @($infoAfter.Owners).Count }
        [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($boundary, @($boundaryId))
        [KmcProvocationDetourBoundary]::Target = $null
    }
    $result
}
function Norm($Op) { $Op.Name -replace '\.s$', '' }
# The patched list is the original with the one site's call replaced by (inserted load, call helper): one instruction longer, the same
# opcodes everywhere else (short and long branch forms equated), and no remaining direct use of the replaced member.
function Test-OneSite($Real, [Reflection.MethodInfo]$Replaced, [Reflection.MethodInfo]$Helper, $InsertedLoad) {
    if ($null -eq $Real.Current -or $Real.Current.Count -ne $Real.Original.Count + 1) { return $false }
    $sites = @(0..($Real.Current.Count - 1) | Where-Object { $Real.Current[$_].opcode -eq $ops::Call -and $Real.Current[$_].operand -eq $Helper })
    $originalSites = @(0..($Real.Original.Count - 1) | Where-Object { $Real.Original[$_].operand -is [Reflection.MethodBase] -and $Real.Original[$_].operand -eq $Replaced })
    $remaining = @($Real.Current | Where-Object { $_.operand -is [Reflection.MethodBase] -and $_.operand -eq $Replaced }).Count
    if ($sites.Count -ne 1 -or $originalSites.Count -ne 1 -or $remaining -ne 0 -or $sites[0] -ne $originalSites[0] + 1 -or $Real.Current[$sites[0] - 1].opcode -ne $InsertedLoad) { return $false }
    for ($k = 0; $k -lt $Real.Original.Count; $k++) {
        if ($k -eq $originalSites[0]) { continue }
        $c = if ($k -lt $originalSites[0]) { $k } else { $k + 1 }
        if ((Norm $Real.Original[$k].opcode) -cne (Norm $Real.Current[$c].opcode)) { return $false }
    }
    $true
}
$realRoll = Invoke-RealTranspile $handler $rollTranspiler 'kmc.contract.ranged-provocation.roll'; $realRollStatus = Status 'RollSiteStatus'
Check ($null -eq $realRoll.Error -and (Test-OneSite $realRoll $provoke $rollHelper $ops::Ldarg_1) -and $realRollStatus -ceq 'bound' -and $realRoll.OwnersAfter -eq 0) ('real transpile, ranged roll handler 06009352: Harmony12 ' + $h12.GetName().Version + ' over HarmonyLib ' + $harmonyLib.GetName().Version + ' builds the method with exactly one `ldarg.1; call NativeRangedRollProvocation` where the ProvokeAttackOfOpportunity call was, one instruction longer, identical elsewhere; UnpatchAll leaves no patch (' + $(if ($realRoll.Direct) { 'detour into the live original performed' } else { 'detour into the live original skipped for this method only' }) + ')')
$realTick = Invoke-RealTranspile $tick $candidatesTranspiler 'kmc.contract.ranged-provocation.tick'; $realTickStatus = Status 'CandidatesSiteStatus'
Check ($null -eq $realTick.Error -and (Test-OneSite $realTick $engagedByGet $candidatesHelper $ops::Ldarg_0) -and $realTickStatus -ceq 'bound' -and $realTick.OwnersAfter -eq 0 -and
    @($realTick.Current | Where-Object { $_.operand -is [Reflection.MethodBase] -and $_.operand.Name -ceq 'ForEach' }).Count -eq 1) ('real transpile, engagement tick 0600934C: exactly one `ldarg.0; call NativeProvocationCandidates` where the EngagedBy read was, inside native''s own try region and loop, native''s ForEach kept; one instruction longer, identical elsewhere; UnpatchAll leaves no patch (' + $(if ($realTick.Direct) { 'detour into the live original performed' } else { 'detour into the live original skipped for this method only' }) + ')')
Check ([bool]$seam.GetProperty('Bound', $any).GetValue($null, $null)) 'both sites report bound on the installed game (the mod logs a warning and leaves the game unpatched at this seam otherwise)'
Write-Host ('Mounted ranged provocation native contract PASS=' + $script:passed + ' FAIL=0')
