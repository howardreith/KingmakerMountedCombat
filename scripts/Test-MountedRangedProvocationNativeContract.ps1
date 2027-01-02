[CmdletBinding()]
param([string]$Configuration = 'Release')
# Mounted ranged provocation (owner report 2026-12-09; docs/MOUNTED-RANGED-AOO-PROVOCATION.md): installed-contract and production-path
# checks of the three call sites the repair is bound at.
#   1. The installed chain, by exact token and IL: UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll) 06009352 queues the
#      initiator of a ranged or ranged-touch roll unless the roll's DoNotProvokeAttacksOfOpportunity is set, through its one call of
#      ProvokeAttackOfOpportunity 06009353; Tick 0600934C refreshes engagement (TickUnit) and then asks each queued unit's own
#      CombatState.EngagedBy, one read, through UnitCombatState.AttackOfOpportunity 060093A1; native engagement measures reach against
#      the engaged unit's own position and body (UnitEngagementExtension.IsReach); Point-Blank Master writes the roll's flag.
#   2. The native members the production bridge reads.
#   3. The product's rewrites (MountedRangedProvocationSeam) on the exact methods and on methods another transpiler changed: a
#      method that is not exactly the installed one is left untouched and reported, never half-rewritten, and nothing acts unless both bind.
#   4. The same rewrites applied through the installed Harmony12 to the REAL installed methods in this detached process, read back and
#      unpatched.
#   5. Where Call of the Wild is installed (the owner's game runs it): its own engagement patches applied to the real methods, and the
#      product's rewrites and observers applied beside them.
#   6. The same for the one check a spell makes of its caster (UnitUseAbility.OnTick 06002734, MountedCastingProvocationSeam).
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
# The method's branches as 'from>to;...' in instruction indices (IlText names the opcodes; this names where each branch lands).
function IlTargets([Reflection.MethodBase]$Method) {
    $il = $Method.GetMethodBody().GetILAsByteArray(); $i = 0; $at = @{}; $branches = New-Object 'System.Collections.Generic.List[object]'; $n = 0
    while ($i -lt $il.Length) {
        $at[$i] = $n; $c = $il[$i]; $i++
        if ($c -eq 0xFE) { $op = $script:opTwo[[int]$il[$i]]; $i++ } else { $op = $script:opOne[[int]$c] }
        switch ($op.OperandType.ToString()) {
            'InlineNone' { }
            'ShortInlineBrTarget' { $rel = [int]$il[$i]; if ($rel -gt 127) { $rel -= 256 }; $i += 1; $branches.Add(@($n, ($i + $rel))) }
            'InlineBrTarget' { $rel = [BitConverter]::ToInt32($il, $i); $i += 4; $branches.Add(@($n, ($i + $rel))) }
            { $_ -in 'ShortInlineI','ShortInlineVar' } { $i += 1 }
            'InlineVar' { $i += 2 }
            'InlineI8' { $i += 8 }
            'InlineR' { $i += 8 }
            'InlineSwitch' { $count = [BitConverter]::ToInt32($il, $i); $i += 4 + 4 * $count }
            default { $i += 4 }
        }
        $n++
    }
    (@($branches | ForEach-Object { [string]$_[0] + '>' + [string]$at[$_[1]] }) -join ';')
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
$loopBody = ';newobj .ctor;stloc.s 5;ldloc.s 5;ldloca.s 4;call get_Current;stfld unit;ldloc.s 5;ldfld unit;callvirt get_CombatState;callvirt get_EngagedBy;ldloc.s 5;ldftn <Tick>b__0;newobj .ctor;call ForEach;'
Check ((Count $tickText ';callvirt get_EngagedBy;') -eq 1 -and (Count $tickText $loopBody) -eq 1 -and
    $null -ne $closureCall -and (IlText $closureCall) -ceq ';ldarg.1;callvirt get_CombatState;ldarg.0;ldfld unit;ldc.i4.0;callvirt AttackOfOpportunity;pop;ret;') 'installed Tick: the provocation loop puts the queued unit (the queue enumerator''s Current) in one closure, reads that unit''s own CombatState.EngagedBy exactly once and asks each of its units through AttackOfOpportunity(unit, false); no other collection is consulted for a provocation'
$queueField = $controller.GetField('m_UnitsProvokeAttackOfOpportunity', $any)
$queueClear = ';ldarg.0;ldfld m_UnitsProvokeAttackOfOpportunity;callvirt Clear;'
$engagedRead = $tickText.IndexOf(';callvirt get_EngagedBy;'); $refresh = $tickText.IndexOf(';call TickUnit;'); $clear = $tickText.IndexOf($queueClear)
Check ($null -ne $queueField -and $queueField.FieldType.Name -ceq 'HashSet`1' -and $queueField.FieldType.GetGenericArguments()[0] -eq $unit -and
    (Count $tickText $queueClear) -eq 1 -and $refresh -ge 0 -and $refresh -lt $engagedRead -and $clear -gt $engagedRead -and
    $tickText.IndexOf(';callvirt set_PreventAttacksOfOpporunityNextFrame;') -gt $clear) 'installed Tick order: engagement refresh (TickUnit) for every unit, then the provocation loop, then exactly one `ldarg.0; ldfld m_UnitsProvokeAttackOfOpportunity; callvirt Clear` (a HashSet<UnitEntityData>), and only after it the pass that resets the per-frame prevention flags (the records end at the clear, not at the method''s end)'
$queueLoop = ';ldarg.0;ldfld m_UnitsProvokeAttackOfOpportunity;callvirt GetEnumerator;stloc.s 4;br.s' + $loopBody + 'ldloca.s 4;call MoveNext;brtrue.s;leave.s;'
Check ((Count $tickText $queueLoop) -eq 1 -and (Count $tickText ';ldfld m_UnitsProvokeAttackOfOpportunity;callvirt GetEnumerator;') -eq 1) 'installed Tick: the provocation loop is `ldarg.0; ldfld m_UnitsProvokeAttackOfOpportunity; callvirt GetEnumerator; stloc.s 4`, the body reading that enumerator''s Current, then `ldloca.s 4; call MoveNext; brtrue` back to the body (the unit whose candidates are read is the current element of native''s provocation queue and of nothing else)'
$engagedBy = $state.GetProperty('EngagedBy')
$unitEnumerable = [System.Collections.Generic.IEnumerable``1].MakeGenericType($unit)
Check ($null -ne $engagedBy -and $unitEnumerable.IsAssignableFrom($engagedBy.PropertyType) -and $state.GetField('Unit').FieldType -eq $unit) 'UnitCombatState.EngagedBy is an IEnumerable<UnitEntityData> (the helper''s return type) and UnitCombatState.Unit is its unit'
$extension = GameType 'Kingmaker.Controllers.Combat.UnitEngagementExtension'
$isReach = @($extension.GetMethods($any) | Where-Object { $_.Name -ceq 'IsReach' -and @($_.GetParameters()).Count -eq 3 })[0]
$isEngage = $extension.GetMethod('IsEngage', $any); $threatHand = $extension.GetMethod('GetThreatHand', $any)
$reachText = IlText $isReach; $engageText = IlText $isEngage
Check ($reachText -ceq ';ldarg.2;callvirt get_Weapon;callvirt get_AttackRange;stloc.1;ldloca.s 1;call get_Meters;stloc.0;ldarg.0;ldarg.1;callvirt DistanceTo;ldarg.0;callvirt get_View;callvirt get_Corpulence;ldarg.1;callvirt get_View;callvirt get_Corpulence;add;ldloc.0;add;bge.un.s;ldarg.0;ldarg.1;callvirt HasLOS;ret;ldc.i4.0;ret;' -and
    $engageText -ceq ';ldarg.0;callvirt get_Descriptor;ldfld State;callvirt get_CanAct;brtrue.s;ldc.i4.0;ret;ldarg.0;call GetThreatHand;stloc.0;ldloc.0;brtrue.s;ldc.i4.0;ret;ldarg.0;ldarg.1;ldloc.0;call IsReach;brtrue.s;ldc.i4.0;ret;ldarg.0;ldarg.1;ldc.i4.0;call Calculate;ldc.i4.2;ceq;ldc.i4.0;ceq;ret;') 'installed engagement (the cause), instruction for instruction: IsEngage is CanAct, a threat hand, IsReach, and Calculate(unit, enemy) not 2 (total concealment); IsReach is DistanceTo(enemy) strictly below the unit''s corpulence plus the enemy''s plus hand.Weapon.AttackRange.Meters, and then HasLOS(enemy): the OTHER unit''s own position and body, and sight of that unit (the bridge evaluates these terms with the distance taken to the mount and sight and concealment taken to the rider)'
Check ((IlTargets $isReach) -ceq '19>24' -and (IlTargets $isEngage) -ceq '4>7;11>14;18>21' -and (IlTargets $handler) -ceq '3>8;7>15;10>15') 'installed branch destinations: IsReach leaves to `return false` only when the distance test fails (19>24); IsEngage returns false after each failed term (4>7, 11>14, 18>21); the roll handler''s three branches land on the exemption test and the return (3>8, 7>15, 10>15)'
$tickUnit = MemberAt 0x0600934D; $clearState = MemberAt 0x060093A4
Check ($tickUnit.Name -ceq 'TickUnit' -and $tickUnit.DeclaringType -eq $controller -and $tickUnit.ReturnType -eq [void] -and
    ((@($tickUnit.GetParameters() | ForEach-Object { $_.ParameterType.Name + ' ' + $_.Name }) -join ',') -ceq 'UnitEntityData unit') -and
    (IlText $tickUnit) -ceq ';ldarg.1;callvirt get_Memory;callvirt get_Enemies;callvirt GetEnumerator;stloc.0;br.s;ldloca.s 0;call get_Current;callvirt get_Unit;stloc.1;ldloc.1;callvirt get_Descriptor;ldfld State;callvirt get_IsConscious;brfalse.s;ldarg.1;ldloc.1;call IsEngage;brfalse.s;ldarg.1;callvirt get_CombatState;ldloc.1;callvirt Engage;ldloca.s 0;call MoveNext;brtrue.s;leave.s;ldloca.s 0;constrained. Enumerator;callvirt Dispose;endfinally;ldarg.1;callvirt get_CombatState;callvirt get_EngagedUnits;callvirt GetEnumerator;stloc.2;br.s;ldloca.s 2;call get_Current;stloc.3;ldarg.1;ldloc.3;call IsEngage;brtrue.s;ldarg.0;ldfld m_UnitsForDisengage;ldloc.3;callvirt Add;ldloca.s 2;call MoveNext;brtrue.s;leave.s;ldloca.s 2;constrained. Enumerator;callvirt Dispose;endfinally;ldc.i4.0;stloc.s 4;br.s;ldarg.1;callvirt get_CombatState;ldarg.0;ldfld m_UnitsForDisengage;ldloc.s 4;callvirt get_Item;callvirt Disengage;ldloc.s 4;ldc.i4.1;add;stloc.s 4;ldloc.s 4;ldarg.0;ldfld m_UnitsForDisengage;callvirt get_Count;blt.s;ldarg.0;ldfld m_UnitsForDisengage;callvirt Clear;ret;' -and
    (IlTargets $tickUnit) -ceq '5>23;14>23;18>23;25>6;26>31;36>48;43>48;50>37;51>56;58>70;74>59') '0600934D is void UnitCombatEngagementController.TickUnit(UnitEntityData unit), instruction for instruction and branch for branch: each of the unit''s remembered enemies that is conscious and that the unit IsEngage is engaged (admission); each unit it holds engaged that it no longer IsEngage is disengaged (retention needs IsEngage only, not memory or consciousness). The rule the bridge applies at the pair''s body, in the postfix of this method'
$writers = @(@($state.GetMethods($any)) + @($state.GetConstructors($any)) | Where-Object { $null -ne $_.GetMethodBody() } | Where-Object { $text = IlText $_; ($text.Contains(';ldfld m_EngagedBy;') -or $text.Contains(';ldfld m_EngagedUnits;')) -and ($text.Contains(';callvirt Add;') -or $text.Contains(';callvirt Remove;') -or $text.Contains(';callvirt Clear;')) } | ForEach-Object { $_.Name } | Sort-Object)
$clearCallers = @(@($state.GetMethods($any)) + @($state.GetConstructors($any)) | Where-Object { $null -ne $_.GetMethodBody() -and (IlText $_).Contains(';call Clear;') } | ForEach-Object { $_.Name } | Sort-Object)
Check ($clearState.Name -ceq 'Clear' -and $clearState.DeclaringType -eq $state -and $clearState.IsPrivate -and @($clearState.GetParameters()).Count -eq 0 -and
    ($writers -join ',') -ceq 'Clear,Disengage,Engage' -and ($clearCallers -join ',') -ceq '.ctor,LeaveCombat' -and
    (IlText $clearState).Contains(';ldfld m_EngagedUnits;callvirt get_Keys;callvirt GetEnumerator;stloc.0;br.s;ldloca.s 0;call get_Current;callvirt get_CombatState;ldfld m_EngagedBy;ldarg.0;ldfld Unit;callvirt Remove;pop;') -and
    (IlText $clearState).Contains(';ldfld m_EngagedBy;callvirt get_Keys;callvirt GetEnumerator;stloc.0;br.s;ldloca.s 0;call get_Current;callvirt get_CombatState;ldfld m_EngagedUnits;ldarg.0;ldfld Unit;callvirt Remove;pop;') -and
    (IlText $clearState).Contains(';ldfld m_EngagedUnits;callvirt Clear;ldarg.0;ldfld m_EngagedBy;callvirt Clear;')) '060093A4 is private UnitCombatState.Clear(): the engagement dictionaries are written by Engage, Disengage and Clear only, and Clear (the unit removed from the m_EngagedBy of each unit it engages and from the m_EngagedUnits of each unit that engages it, then both of its own dictionaries emptied) is called by LeaveCombat and the constructor only. The bridge ends a unit''s holds in the postfix of this method'
# Every method body of the assembly, decoded instruction by instruction (no byte search): the callers of one method token, and how
# many members could not be read (which must be none for the claim to be about the whole assembly).
if (-not ('KmcCallerScan2' -as [type])) { Add-Type -TypeDefinition 'using System; using System.Collections.Generic; using System.Reflection; using System.Reflection.Emit; public static class KmcCallerScan2 { static readonly OpCode[] one = new OpCode[256]; static readonly OpCode[] two = new OpCode[256]; static KmcCallerScan2() { foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Static | BindingFlags.Public)) { var op = (OpCode)field.GetValue(null); if (op.Size == 1) one[op.Value & 0xFF] = op; else two[op.Value & 0xFF] = op; } } public static int Skipped; public static int Bodies; public static string[] Callers(Assembly assembly, int token) { Skipped = 0; Bodies = 0; var found = new List<string>(); Type[] types; try { types = assembly.GetTypes(); } catch (ReflectionTypeLoadException error) { types = error.Types; foreach (var type in types) if (type == null) Skipped++; } const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly; foreach (var type in types) { if (type == null) continue; var members = new List<MethodBase>(); try { members.AddRange(type.GetMethods(all)); members.AddRange(type.GetConstructors(all)); } catch (Exception) { Skipped++; continue; } foreach (var member in members) { byte[] il; try { var body = member.GetMethodBody(); if (body == null) continue; il = body.GetILAsByteArray(); } catch (Exception) { Skipped++; continue; } Bodies++; var i = 0; var calls = false; while (i < il.Length) { OpCode op; if (il[i] == 0xFE) { op = two[il[i + 1]]; i += 2; } else { op = one[il[i]]; i += 1; } switch (op.OperandType) { case OperandType.InlineNone: break; case OperandType.ShortInlineBrTarget: case OperandType.ShortInlineI: case OperandType.ShortInlineVar: i += 1; break; case OperandType.InlineVar: i += 2; break; case OperandType.InlineI8: case OperandType.InlineR: i += 8; break; case OperandType.InlineSwitch: i += 4 + 4 * BitConverter.ToInt32(il, i); break; default: if ((op == OpCodes.Call || op == OpCodes.Callvirt || op == OpCodes.Newobj || op == OpCodes.Ldftn || op == OpCodes.Ldvirtftn || op == OpCodes.Jmp) && BitConverter.ToInt32(il, i) == token) calls = true; i += 4; break; } } if (calls) found.Add(type.FullName + "." + member.Name); } } found.Sort(StringComparer.Ordinal); return found.ToArray(); } }' }
$engageCallers = [KmcCallerScan2]::Callers($game, $state.GetMethod('Engage', [Type[]]@($unit)).MetadataToken); $engageSkipped = [KmcCallerScan2]::Skipped; $scannedBodies = [KmcCallerScan2]::Bodies
$disengageCallers = [KmcCallerScan2]::Callers($game, $state.GetMethod('Disengage', [Type[]]@($unit)).MetadataToken); $disengageSkipped = [KmcCallerScan2]::Skipped
$clearCallersEverywhere = [KmcCallerScan2]::Callers($game, $clearState.MetadataToken); $clearSkipped = [KmcCallerScan2]::Skipped
Check (($engageCallers -join ',') -ceq 'Kingmaker.Controllers.Combat.UnitCombatEngagementController.TickUnit' -and ($disengageCallers -join ',') -ceq 'Kingmaker.Controllers.Combat.UnitCombatEngagementController.TickUnit' -and
    ($clearCallersEverywhere -join ',') -ceq 'Kingmaker.Controllers.Combat.UnitCombatState..ctor,Kingmaker.Controllers.Combat.UnitCombatState.LeaveCombat' -and
    $engageSkipped -eq 0 -and $disengageSkipped -eq 0 -and $clearSkipped -eq 0 -and $scannedBodies -gt 10000) ('in the whole installed assembly (' + $scannedBodies + ' method bodies decoded instruction by instruction, ' + ($engageSkipped + $disengageSkipped + $clearSkipped) + ' types or members unreadable in the three scans), UnitCombatState.Engage and Disengage are called, or taken as delegates, by TickUnit and by nothing else, and Clear by LeaveCombat and the constructor only: native engagement changes in TickUnit and Clear only, the two places the bridge observes')
$tickUnitText = IlText ($controller.GetMethod('TickUnit', $any))
Check ($tickUnitText.Contains(';callvirt get_Memory;callvirt get_Enemies;') -and $tickUnitText.Contains(';callvirt get_IsConscious;') -and
    $tickUnitText.Contains(';call IsEngage;') -and $tickUnitText.Contains(';callvirt Engage;') -and $tickUnitText.Contains(';callvirt Disengage;') -and
    $tickText.Contains(';callvirt get_IsDead;') -and $tickText.Contains(';callvirt get_IsInCombat;')) 'installed Tick refreshes only living units in combat; TickUnit engages each remembered conscious enemy the unit IsEngage, and disengages the rest (the terms the bridge evaluates for the rider: alive, in combat, memory, consciousness, able to act, threat hand, reach, sight, concealment)'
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
$gameType = GameType 'Kingmaker.Game'; $gameState = $gameType.GetField('State'); $gameUnits = if ($null -eq $gameState) { $null } else { $gameState.FieldType.GetField('Units') }
$slotWeapon = $isReach.GetParameters()[2].ParameterType.GetProperty('Weapon', [Reflection.BindingFlags]'Instance,Public,DeclaredOnly')
$unitState = $unit.GetProperty('Descriptor').PropertyType.GetField('State').FieldType
$stateIsEngage = $state.GetMethod('IsEngage', [Type[]]@($unit))
Check ($null -ne $stateIsEngage -and $stateIsEngage.ReturnType -eq [bool] -and (IlText $stateIsEngage) -ceq ';ldarg.0;ldfld m_EngagedUnits;callvirt get_Keys;ldarg.1;call Contains;ret;' -and
    $tickText.Contains(';call get_Instance;ldfld State;ldfld Units;callvirt GetEnumerator;') -and $tickText.Contains(';ldarg.0;ldloc.1;call TickUnit;') -and
    $null -ne $slotWeapon -and $slotWeapon.PropertyType.GetProperty('AttackRange').PropertyType.GetProperty('Meters').PropertyType -eq [single] -and
    [int][Enum]::Parse($calculate.ReturnType, 'Total') -eq 2 -and
    $unitState.GetProperty('IsDead').PropertyType -eq [bool] -and $unitState.GetProperty('IsConscious').PropertyType -eq [bool] -and $unitState.GetProperty('CanAct').PropertyType -eq [bool]) 'the bridge''s terms exist as compiled: UnitCombatState.IsEngage(UnitEntityData) is native''s own record that a unit holds another (membership of m_EngagedUnits; read after native refreshed the unit, never recomputed), Tick calls TickUnit(unit) once for each unit of Game.State.Units it refreshes, WeaponSlot.Weapon.AttackRange.Meters (float), Concealment.Total = 2, and Descriptor.State.IsDead, IsConscious, CanAct'
Check ($null -ne $info -and $info.GetProperty('Unit').PropertyType -eq $unit -and
    $null -ne $unit.GetMethod('HasLOS', [Type[]]@($unit)) -and $unit.GetProperty('IsInCombat').PropertyType -eq [bool] -and
    $null -ne $unit.GetMethod('DistanceTo', [Type[]]@($unit)) -and $unit.GetProperty('View', [Reflection.BindingFlags]'Instance,Public,DeclaredOnly').PropertyType.GetProperty('Corpulence').PropertyType -eq [single] -and
    $null -ne $calculate -and $calculate.ReturnType.FullName -ceq 'Kingmaker.Enums.Concealment' -and [Enum]::IsDefined($calculate.ReturnType, 'Total') -and
    (@($calculate.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ',') -ceq 'UnitEntityData,UnitEntityData,Boolean' -and $calculate.GetParameters()[2].IsOptional -and
    $null -ne $withWeapon -and $withWeapon.PropertyType.FullName -ceq 'Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon' -and
    $null -ne $roll.GetProperty('Weapon') -and $null -ne $initiator -and $initiator.FieldType -eq $unit) 'the bridge''s native reads exist as compiled: UnitEntityData.Memory.Enemies[].Unit, IsInCombat, DistanceTo(UnitEntityData), View.Corpulence, HasLOS(UnitEntityData), UnitPartConcealment.Calculate(...) with Concealment.Total, RuleAttackRoll.RuleAttackWithWeapon and Weapon, RulebookEvent.Initiator'
Check ($isReach.IsPublic -and $isReach.IsStatic -and $isReach.ReturnType -eq [bool] -and
    ((@($isReach.GetParameters() | ForEach-Object { $_.ParameterType.Name + ' ' + $_.Name }) -join ',') -ceq 'UnitEntityData unit,UnitEntityData enemy,WeaponSlot hand') -and
    $null -ne $threatHand -and $threatHand.IsPublic -and $threatHand.IsStatic -and $threatHand.ReturnType.Name -ceq 'WeaponSlot' -and
    ((@($threatHand.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ',') -ceq 'UnitEntityData')) 'native''s threat hand is read through native''s own public static WeaponSlot GetThreatHand(UnitEntityData); public static bool IsReach(UnitEntityData unit, UnitEntityData enemy, WeaponSlot hand) is as pinned above (the bridge computes no reach of its own: it reads native''s registration of the mount, which native decided with this method, and the rider''s own sight and concealment)'
$weaponRule = GameType 'Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon'
$weaponRuleText = (@($weaponRule.GetMethods($any) | Where-Object { $null -ne $_.GetMethodBody() } | ForEach-Object { IlText $_ }) -join '')
Check ($weaponRuleText.Contains(';callvirt set_RuleAttackWithWeapon;')) 'installed RuleAttackWithWeapon marks the RuleAttackRoll it triggers (RuleAttackWithWeapon set): a weapon attack''s roll is told from a spell''s ranged touch roll, which has none'

# ---- 3. the product's rewrites on synthetic methods ------------------------------------------------------------------------------------
$queueClearMethod = $queueField.FieldType.GetMethod('Clear', [Type[]]@())
$patches = KmcType 'KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods'
$seam = KmcType 'KingmakerMountedCombat.Integration.MountedRangedProvocationSeam'
$rollTranspiler = $patches.GetMethod('RangedRollProvocationTranspiler', $any); $tickTranspiler = $patches.GetMethod('ProvocationTickTranspiler', $any)
$rollHelper = $patches.GetMethod('NativeRangedRollProvocation', $any); $candidatesHelper = $patches.GetMethod('NativeProvocationCandidates', $any)
$clearedHelper = $patches.GetMethod('NativeProvocationQueueCleared', $any); $requestPostfix = $patches.GetMethod('OpportunityRequestPostfix', $any)
function Signature($Method) { if ($null -eq $Method) { '' } else { $Method.ReturnType.Name + ' (' + (@($Method.GetParameters() | ForEach-Object { $_.ParameterType.Name + ' ' + $_.Name }) -join ',') + ')' } }
Check ((Signature $rollHelper) -ceq 'Void (UnitCombatEngagementController controller,UnitEntityData unit,RuleAttackRoll rule)' -and
    (IlText $rollHelper).StartsWith(';ldarg.0;ldarg.1;callvirt ProvokeAttackOfOpportunity;') -and (Count (IlText $rollHelper) 'ProvokeAttackOfOpportunity;') -eq 1) 'the roll site''s helper takes (controller, unit, rule) and its first act is native''s own ProvokeAttackOfOpportunity(unit), once (an exception from it propagates as before; the observation follows)'
Check ($candidatesHelper.ReturnType -eq $unitEnumerable -and
    ((@($candidatesHelper.GetParameters() | ForEach-Object { $_.ParameterType.Name + ' ' + $_.Name }) -join ',') -ceq 'UnitCombatState state,UnitCombatEngagementController controller') -and
    (IlText $candidatesHelper).StartsWith(';ldarg.0;callvirt get_EngagedBy;')) 'the tick''s candidates helper takes (state, controller), returns IEnumerable<UnitEntityData>, and its first act is native''s own EngagedBy read'
Check ((Signature $clearedHelper) -ceq 'Void (HashSet`1 queue,UnitCombatEngagementController controller)' -and $clearedHelper.GetParameters()[0].ParameterType -eq $queueField.FieldType -and
    (IlText $clearedHelper).StartsWith(';ldarg.0;callvirt Clear;') -and (Count (IlText $clearedHelper) 'callvirt Clear;') -eq 1) 'the tick''s queue helper takes (queue, controller) and its first act is native''s own Clear of that queue, once'
$tickPrefix = $patches.GetMethod('EngagementTickPrefix', $any); $tickPostfix = $patches.GetMethod('EngagementTickPostfix', $any)
$refreshedPostfix = $patches.GetMethod('EngagementRefreshedPostfix', $any); $clearedPostfix = $patches.GetMethod('EngagementClearedPostfix', $any)
$refreshingPrefix = $patches.GetMethod('EngagementRefreshingPrefix', $any)
Check ((Signature $requestPostfix) -ceq 'Void (UnitCombatState __instance,UnitEntityData target,Boolean simulate,Boolean __result)' -and
    (Signature $tickPrefix) -ceq 'Void (UnitCombatEngagementController __instance)' -and (Signature $tickPostfix) -ceq 'Void (UnitCombatEngagementController __instance)' -and
    (Signature $refreshedPostfix) -ceq 'Void (UnitCombatEngagementController __instance,UnitEntityData unit)' -and (Signature $clearedPostfix) -ceq 'Void (UnitCombatState __instance)' -and
    (Signature $refreshingPrefix) -ceq 'Void (UnitCombatEngagementController __instance,UnitEntityData unit)' -and
    [int]$seam.GetField('EngagementRefreshToken', $any).GetRawConstantValue() -eq 0x0600934D -and [int]$seam.GetField('EngagementClearToken', $any).GetRawConstantValue() -eq 0x060093A4) 'the six observers bind by the installed names and are observation only (void, no ref parameter, no result, no skip): AttackOfOpportunity(__instance, target, simulate, __result); the tick''s prefix and postfix (__instance); TickUnit''s prefix and postfix (__instance, unit) on 0600934D; UnitCombatState.Clear''s postfix (__instance) on 060093A4'
$queueHolds = $seam.GetMethod('QueueHolds', $any); $liveController = [Activator]::CreateInstance($controller)
$someUnit = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($unit); $otherUnit = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($unit)
$emptyAnswer = [bool]$queueHolds.Invoke($null, @($liveController, $someUnit)); [void]$provoke.Invoke($liveController, @($someUnit))
$queuedAnswer = [bool]$queueHolds.Invoke($null, @($liveController, $someUnit)); $otherAnswer = [bool]$queueHolds.Invoke($null, @($liveController, $otherUnit))
[void]$queueClearMethod.Invoke($queueField.GetValue($liveController), @()); $clearedAnswer = [bool]$queueHolds.Invoke($null, @($liveController, $someUnit))
Check ([bool]$seam.GetProperty('QueueResolved', $any).GetValue($null, $null) -and -not $emptyAnswer -and $queuedAnswer -and -not $otherAnswer -and -not $clearedAnswer -and
    -not [bool]$queueHolds.Invoke($null, @($null, $someUnit))) 'the seam reads native''s own provocation queue on a real installed controller: a unit is held after native''s ProvokeAttackOfOpportunity(unit) and not before, not after the queue''s Clear, and no other unit is (a record lives only while this says its rider is queued)'
$ci = $rollTranspiler.GetParameters()[0].ParameterType.GetGenericArguments()[0]
$ops = [Reflection.Emit.OpCodes]
$labelSource = (New-Object Reflection.Emit.DynamicMethod('kmcLabels', [void], [Type[]]@())).GetILGenerator()
function New-Ci($Op, $Operand) { [Activator]::CreateInstance($ci, @($Op, $Operand)) }
function Invoke-Rewrite($Transpiler, [object[]]$Items) {
    $list = [Activator]::CreateInstance([System.Collections.Generic.List``1].MakeGenericType($ci)); foreach ($item in $Items) { [void]$list.Add($item) }
    , @($Transpiler.Invoke($null, [object[]]@(, $list)) | ForEach-Object { $_ })
}
function Shape($Items) { (@($Items | ForEach-Object { $_.opcode.Name + $(if ($_.operand -is [Reflection.MemberInfo]) { ' ' + $_.operand.Name } elseif ($_.operand -is [int]) { ' ' + $_.operand } else { '' }) + $(if ($_.labels.Count -ne 0) { '@' } else { '' }) }) -join ';') }
# As Shape, with each branch's destination (the index of the instruction that carries its label), the number of labels on each
# instruction and each exception marker's kind: what "left exactly as found" is compared by.
function ShapeFull($Items) {
    $at = @{}; for ($k = 0; $k -lt $Items.Count; $k++) { foreach ($label in $Items[$k].labels) { $at[$label.GetHashCode()] = $k } }
    $parts = New-Object 'System.Collections.Generic.List[string]'
    for ($k = 0; $k -lt $Items.Count; $k++) {
        $item = $Items[$k]
        $operand = if ($item.operand -is [Type]) { ' ' + $item.operand.AssemblyQualifiedName } elseif ($item.operand -is [Reflection.MemberInfo]) { ' ' + $item.operand.Module.ModuleVersionId + ':' + $item.operand.MetadataToken + ':' + [string]$item.operand.DeclaringType + ':' + [string]$item.operand } elseif ($item.operand -is [int]) { ' ' + $item.operand } elseif ($item.operand -is [Reflection.Emit.Label]) { ' >' + $at[$item.operand.GetHashCode()] } else { '' }
        $labels = if ($item.labels.Count -ne 0) { '@' + $item.labels.Count } else { '' }
        $blocks = if ($item.blocks.Count -ne 0) { '[' + (@($item.blocks | ForEach-Object { [string]$_.blockType + $(if ($null -ne $_.catchType) { ':' + $_.catchType.AssemblyQualifiedName } else { '' }) }) -join ',') + ']' } else { '' }
        $parts.Add($item.opcode.Name + $operand + $labels + $blocks)
    }
    $parts -join ';'
}
function Status([string]$Name) { [string]$seam.GetProperty($Name, $any).GetValue($null, $null) }
function Bound { [bool]$seam.GetProperty('Bound', $any).GetValue($null, $null) }
$getAttackType = $roll.GetProperty('AttackType').GetGetMethod(); $getExempt = $roll.GetProperty('DoNotProvokeAttacksOfOpportunity').GetGetMethod()
# The installed handler, instruction for instruction, with its three branches landing on their two targets.
function New-Handler {
    $toExempt = $labelSource.DefineLabel(); $toReturnA = $labelSource.DefineLabel(); $toReturnB = $labelSource.DefineLabel()
    $code = @((New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Callvirt $getAttackType), (New-Ci $ops::Ldc_I4_2 $null), (New-Ci $ops::Beq_S $toExempt),
        (New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Callvirt $getAttackType), (New-Ci $ops::Ldc_I4_3 $null), (New-Ci $ops::Bne_Un_S $toReturnA),
        (New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Callvirt $getExempt), (New-Ci $ops::Brtrue_S $toReturnB),
        (New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Ldfld $initiator), (New-Ci $ops::Call $provoke), (New-Ci $ops::Ret $null))
    [void]$code[8].labels.Add($toExempt); [void]$code[15].labels.Add($toReturnA); [void]$code[15].labels.Add($toReturnB)
    , $code
}
$rollBound = Invoke-Rewrite $rollTranspiler (New-Handler); $rollBoundStatus = Status 'RollSiteStatus'
Check ((Shape $rollBound) -ceq 'ldarg.1;callvirt get_AttackType;ldc.i4.2;beq.s;ldarg.1;callvirt get_AttackType;ldc.i4.3;bne.un.s;ldarg.1@;callvirt get_DoNotProvokeAttacksOfOpportunity;brtrue.s;ldarg.0;ldarg.1;ldfld Initiator;ldarg.1;call NativeRangedRollProvocation;ret@' -and $rollBoundStatus -ceq 'bound') ('roll handler rewrite: only the installed handler, whole, is accepted; its `call ProvokeAttackOfOpportunity` becomes `ldarg.1; call NativeRangedRollProvocation` and nothing else moves (status ' + $rollBoundStatus + ')')
$admitsMelee = New-Handler; foreach ($k in 4..7) { $admitsMelee[$k] = New-Ci $ops::Nop $null }
$exemptIgnored = New-Handler; $exemptIgnored[10] = New-Ci $ops::Pop $null
$wrongTarget = New-Handler; $wrongTarget[7].operand = $wrongTarget[3].operand
$strayLabel = New-Handler; [void]$strayLabel[14].labels.Add($labelSource.DefineLabel())
$otherUnit = New-Handler; $otherUnit[12] = New-Ci $ops::Ldarg_0 $null
$twoCalls = New-Handler; $twoCalls = @($twoCalls[0..14]) + @((New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldarg_1 $null), (New-Ci $ops::Ldfld $initiator), (New-Ci $ops::Call $provoke), $twoCalls[15])
$noCall = New-Handler; $noCall[14] = New-Ci $ops::Pop $null
$rollCases = [ordered]@{
    'the ranged-touch comparison removed (an earlier transpiler admitting other rolls)' = $admitsMelee
    'the exemption branch removed' = $exemptIgnored
    'a guard branch landing on another instruction' = $wrongTarget
    'a branch target on the queueing call' = $strayLabel
    'a queueing call whose unit is not the roll''s Initiator stack' = $otherUnit
    'two queueing calls' = $twoCalls
    'no queueing call' = $noCall
}
foreach ($entry in $rollCases.GetEnumerator()) {
    $before = ShapeFull $entry.Value; $after = Invoke-Rewrite $rollTranspiler $entry.Value; $status = Status 'RollSiteStatus'
    Check ((ShapeFull $after) -ceq $before -and $status.StartsWith('unbound: ') -and -not (Bound)) ('roll handler with ' + $entry.Key + ': left exactly as found and reported (' + $status + ')')
}
$combatStateGet = $unit.GetProperty('CombatState').GetGetMethod(); $engagedByGet = $engagedBy.GetGetMethod()
$closureUnit = $closure.GetField('unit', $any); $closureCtor = $closure.GetConstructor($any, $null, [Type[]]@(), $null)
$enumeratorCurrent = $queueField.FieldType.GetNestedType('Enumerator').MakeGenericType($unit).GetProperty('Current').GetGetMethod()
$forEach = @((GameType 'Kingmaker.Utility.LinqExtensions').GetMethods() | Where-Object { $_.Name -ceq 'ForEach' -and $_.IsGenericMethodDefinition -and @($_.GetParameters()).Count -eq 2 -and $_.GetParameters()[0].ParameterType.Name -ceq 'IEnumerable`1' })[0].MakeGenericMethod($unit)
$actionCtor = [Action``1].MakeGenericType($unit).GetConstructors()[0]
$otherClear = [System.Collections.Generic.List``1].MakeGenericType($unit).GetMethod('Clear', [Type[]]@())
$forcedField = $controller.GetField('m_ForceAttackOfOpportunity', $any)
# The installed provocation loop, whole (queue enumerator, protected region, body, condition, exit, the finally that disposes the
# enumerator) and the two clears its exit lands on; the rest of Tick is not the seam's concern and is represented by the final ret.
$queueEnumerator = $queueField.FieldType.GetMethod('GetEnumerator', [Type[]]@())
$enumeratorType = $queueField.FieldType.GetNestedType('Enumerator').MakeGenericType($unit)
$enumeratorMoveNext = $enumeratorType.GetMethod('MoveNext', [Type[]]@())
$disposeMethod = [IDisposable].GetMethod('Dispose', [Type[]]@()); $forcedClearMethod = $forcedField.FieldType.GetMethod('Clear', [Type[]]@())
$blockType = $ci.Assembly.GetType('Harmony12.ILCopying.ExceptionBlock', $true); $blockKind = $ci.Assembly.GetType('Harmony12.ILCopying.ExceptionBlockType', $true)
function New-Block([string]$Kind) { [Activator]::CreateInstance($blockType, @([Enum]::Parse($blockKind, $Kind), $null)) }
function New-Tick {
    $toCondition = $labelSource.DefineLabel(); $toBody = $labelSource.DefineLabel(); $toExit = $labelSource.DefineLabel()
    $code = @((New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldfld $queueField), (New-Ci $ops::Callvirt $queueEnumerator), (New-Ci $ops::Stloc_S 4), (New-Ci $ops::Br_S $toCondition),
        (New-Ci $ops::Newobj $closureCtor), (New-Ci $ops::Stloc_S 5), (New-Ci $ops::Ldloc_S 5), (New-Ci $ops::Ldloca_S 4), (New-Ci $ops::Call $enumeratorCurrent),
        (New-Ci $ops::Stfld $closureUnit), (New-Ci $ops::Ldloc_S 5), (New-Ci $ops::Ldfld $closureUnit), (New-Ci $ops::Callvirt $combatStateGet), (New-Ci $ops::Callvirt $engagedByGet),
        (New-Ci $ops::Ldloc_S 5), (New-Ci $ops::Ldftn $closureCall), (New-Ci $ops::Newobj $actionCtor), (New-Ci $ops::Call $forEach),
        (New-Ci $ops::Ldloca_S 4), (New-Ci $ops::Call $enumeratorMoveNext), (New-Ci $ops::Brtrue_S $toBody), (New-Ci $ops::Leave_S $toExit),
        (New-Ci $ops::Ldloca_S 4), (New-Ci $ops::Constrained $enumeratorType), (New-Ci $ops::Callvirt $disposeMethod), (New-Ci $ops::Endfinally $null),
        (New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldfld $forcedField), (New-Ci $ops::Callvirt $forcedClearMethod),
        (New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldfld $queueField), (New-Ci $ops::Callvirt $queueClearMethod), (New-Ci $ops::Ret $null))
    [void]$code[5].labels.Add($toBody); [void]$code[19].labels.Add($toCondition); [void]$code[27].labels.Add($toExit)
    [void]$code[4].blocks.Add((New-Block 'BeginExceptionBlock')); [void]$code[23].blocks.Add((New-Block 'BeginFinallyBlock')); [void]$code[26].blocks.Add((New-Block 'EndExceptionBlock'))
    , $code
}
[void](Invoke-Rewrite $rollTranspiler (New-Handler))   # the roll handler bound again after its refused shapes above
$tickBound = Invoke-Rewrite $tickTranspiler (New-Tick); $tickBoundStatus = Status 'TickSitesStatus'
Check ((Shape $tickBound) -ceq 'ldarg.0;ldfld m_UnitsProvokeAttackOfOpportunity;callvirt GetEnumerator;stloc.s 4;br.s;newobj .ctor@;stloc.s 5;ldloc.s 5;ldloca.s 4;call get_Current;stfld unit;ldloc.s 5;ldfld unit;callvirt get_CombatState;ldarg.0;call NativeProvocationCandidates;ldloc.s 5;ldftn <Tick>b__0;newobj .ctor;call ForEach;ldloca.s 4@;call MoveNext;brtrue.s;leave.s;ldloca.s 4;constrained. Enumerator;callvirt Dispose;endfinally;ldarg.0@;ldfld m_ForceAttackOfOpportunity;callvirt Clear;ldarg.0;ldfld m_UnitsProvokeAttackOfOpportunity;ldarg.0;call NativeProvocationQueueCleared;ret' -and $tickBoundStatus -ceq 'bound' -and (Bound)) ('tick rewrite: `callvirt get_EngagedBy` becomes `ldarg.0; call NativeProvocationCandidates` and the queue''s `callvirt Clear` becomes `ldarg.0; call NativeProvocationQueueCleared`; the queue''s enumerator, the closure, the delegate and ForEach that ask each unit, the finally and the forced list''s clear stay native''s (status ' + $tickBoundStatus + ')')
$otherDelegateLocal = New-Tick; $otherDelegateLocal[15] = New-Ci $ops::Ldloc_S 6
$otherReadLocal = New-Tick; $otherReadLocal[11] = New-Ci $ops::Ldloc_S 6
$otherDelegate = New-Tick; $otherDelegate[16] = New-Ci $ops::Ldftn $provoke
$notFromEnumerator = New-Tick; $notFromEnumerator[9] = New-Ci $ops::Ldnull $null
$otherSet = New-Tick; $otherSet[1] = New-Ci $ops::Ldfld $closureUnit
$otherCurrentLocal = New-Tick; $otherCurrentLocal[8] = New-Ci $ops::Ldloca_S 6
$otherAdvanceLocal = New-Tick; $moved = New-Ci $ops::Ldloca_S 6; foreach ($label in $otherAdvanceLocal[19].labels) { [void]$moved.labels.Add($label) }; $otherAdvanceLocal[19] = $moved
$advanceElsewhere = New-Tick; $advanceElsewhere[21].operand = $advanceElsewhere[22].operand
# The enumerator local is filled from the queue as installed and then overwritten before the loop (any valid IL would do; here it is
# stored again): the verified acquisition no longer says what the loop walks.
$overwritten = New-Tick; $overwritten = @($overwritten[0..3]) + @((New-Ci $ops::Ldloc_S 4), (New-Ci $ops::Stloc_S 4)) + @($overwritten[4..33])
$insideCondition = New-Tick; $insideCondition = @($insideCondition[0..19]) + @((New-Ci $ops::Nop $null)) + @($insideCondition[20..33])
$secondEntry = New-Tick; [void]$secondEntry[5].labels.Add($labelSource.DefineLabel())
$noProtectedRegion = New-Tick; $noProtectedRegion[4].blocks.Clear()
$otherRegion = New-Tick; $otherRegion[4].blocks.Clear(); [void]$otherRegion[4].blocks.Add((New-Block 'BeginFaultBlock'))
$regionInside = New-Tick; [void]$regionInside[12].blocks.Add((New-Block 'BeginExceptionBlock'))
$notForEach = New-Tick; $notForEach[18] = New-Ci $ops::Pop $null
# A static method of the same name and signature that is not the game's own ForEach over a sequence.
if (-not ('KmcForEachLookalike' -as [type])) { Add-Type -TypeDefinition 'public static class KmcForEachLookalike { public static void ForEach<TSource>(this System.Collections.Generic.IEnumerable<TSource> source, System.Action<TSource> func) { } }' }
$otherForEach = New-Tick; $otherForEach[18] = New-Ci $ops::Call ([KmcForEachLookalike].GetMethod('ForEach').MakeGenericMethod($unit))
# The installed members with another call opcode than the installed one.
$callForcedClear = New-Tick; $callForcedClear[29] = New-Ci $ops::Call $forcedClearMethod
$callvirtCurrent = New-Tick; $callvirtCurrent[9] = New-Ci $ops::Callvirt $enumeratorCurrent
$labelledRead = New-Tick; [void]$labelledRead[14].labels.Add($labelSource.DefineLabel())
# The loop's exit jumps past the queue's clear (to the method's end): the finally still runs and the clear still follows in
# instruction order, but a completed loop no longer reaches it.
$exitSkipsClear = New-Tick; $past = $labelSource.DefineLabel(); [void]$exitSkipsClear[33].labels.Add($past); $exitSkipsClear[22].operand = $past
$noDisposal = New-Tick; $noDisposal[23].blocks.Clear(); $noDisposal[26].blocks.Clear()
$catchInsteadOfFinally = New-Tick; $catchInsteadOfFinally[23].blocks.Clear(); [void]$catchInsteadOfFinally[23].blocks.Add((New-Block 'BeginCatchBlock'))
$noForcedClear = New-Tick; $noForcedClear[29] = New-Ci $ops::Pop $null
$betweenClears = New-Tick; $betweenClears = @($betweenClears[0..29]) + @((New-Ci $ops::Nop $null)) + @($betweenClears[30..33])
$noClear = New-Tick; $noClear[32] = New-Ci $ops::Pop $null
$twoClears = New-Tick; $twoClears = @($twoClears[0..32]) + @((New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ldfld $queueField), (New-Ci $ops::Callvirt $queueClearMethod), $twoClears[33])
$otherQueue = New-Tick; $otherQueue[31] = New-Ci $ops::Ldfld $closureUnit
$clearBeforeLoop = New-Tick; $clearBeforeLoop = @($clearBeforeLoop[30..32]) + @($clearBeforeLoop[0..29]) + @($clearBeforeLoop[33])
$twoReads = New-Tick; $twoReads = @($twoReads[0..18]) + @($twoReads[11..18]) + @($twoReads[19..33])
$tickCases = [ordered]@{
    'the delegate built over another closure local (it would ask about another unit)' = $otherDelegateLocal
    'the EngagedBy read taken from another closure local' = $otherReadLocal
    'another method as the delegate' = $otherDelegate
    'a closure unit that is not an enumerator''s Current' = $notFromEnumerator
    'the enumerator taken from another set than native''s provocation queue' = $otherSet
    'Current read from another enumerator local' = $otherCurrentLocal
    'MoveNext on another enumerator local' = $otherAdvanceLocal
    'a MoveNext that does not return to the loop body' = $advanceElsewhere
    'the enumerator local written again between the acquisition and the loop' = $overwritten
    'an instruction inserted between the condition''s enumerator and its MoveNext' = $insideCondition
    'a second branch target on the loop body' = $secondEntry
    'no protected region beginning at the loop''s first branch' = $noProtectedRegion
    'a fault region instead of native''s protected region' = $otherRegion
    'an exception boundary inside the loop body' = $regionInside
    'an EngagedBy read that does not feed native''s ForEach' = $notForEach
    'a ForEach that is not the game''s own (another type''s static method of the same name and signature)' = $otherForEach
    'the forced list''s Clear called with `call` instead of the installed `callvirt`' = $callForcedClear
    'the enumerator''s Current read with `callvirt` instead of the installed `call`' = $callvirtCurrent
    'a branch target on the EngagedBy read' = $labelledRead
    'a loop exit that jumps past the queue''s clear' = $exitSkipsClear
    'no finally around the enumerator''s disposal' = $noDisposal
    'a catch handler where native''s finally is' = $catchInsteadOfFinally
    'no clear of the forced list between the exit and the queue''s clear' = $noForcedClear
    'an instruction inserted between the two clears' = $betweenClears
    'no Clear of the provocation queue' = $noClear
    'two Clears of the provocation queue' = $twoClears
    'a Clear of something other than the provocation queue' = $otherQueue
    'the queue cleared before the loop' = $clearBeforeLoop
    'two EngagedBy reads' = $twoReads
}
foreach ($entry in $tickCases.GetEnumerator()) {
    $before = ShapeFull $entry.Value; $after = Invoke-Rewrite $tickTranspiler $entry.Value; $status = Status 'TickSitesStatus'
    Check ((ShapeFull $after) -ceq $before -and $status.StartsWith('unbound: ') -and -not (Bound)) ('tick with ' + $entry.Key + ': left exactly as found, neither site rewritten, and reported (' + $status + ')')
}
[void](Invoke-Rewrite $rollTranspiler (New-Handler))
Check ((Status 'RollSiteStatus') -ceq 'bound' -and (Status 'TickSitesStatus').StartsWith('unbound: ') -and -not (Bound)) 'a bound roll handler with an unbound tick is not Bound: the helpers act only when both methods are bound (no half of the seam records or adds anything)'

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
# Where each label of an instruction list sits (label number -> instruction index).
function LabelPositions($Items) { $map = @{}; for ($k = 0; $k -lt $Items.Count; $k++) { foreach ($label in $Items[$k].labels) { $map[$label.GetHashCode()] = $k } }; $map }
# The same operand in both lists: a branch (or each branch of a switch) lands on the corresponding instruction, a local is the same
# slot, anything else is the same member or value.
function SameOperand($A, $B, $FromA, $FromB, $Moved) {
    if ($A -is [Reflection.Emit.Label]) { return $B -is [Reflection.Emit.Label] -and $FromA.ContainsKey($A.GetHashCode()) -and $FromB.ContainsKey($B.GetHashCode()) -and $Moved[$FromA[$A.GetHashCode()]] -eq $FromB[$B.GetHashCode()] }
    if ($A -is [Reflection.Emit.Label[]]) {
        if ($B -isnot [Reflection.Emit.Label[]] -or $A.Count -ne $B.Count) { return $false }
        for ($k = 0; $k -lt $A.Count; $k++) { if (-not (SameOperand $A[$k] $B[$k] $FromA $FromB $Moved)) { return $false } }
        return $true
    }
    if ($A -is [Reflection.LocalVariableInfo]) { return $B -is [Reflection.LocalVariableInfo] -and $A.LocalIndex -eq $B.LocalIndex -and $A.LocalType -eq $B.LocalType }
    if ($null -eq $A -or $null -eq $B) { return $null -eq $A -and $null -eq $B }
    [object]::Equals($A, $B)
}
# The same exception markers, in kind and catch type, in the same order.
function SameBlocks($A, $B) {
    if ($A.Count -ne $B.Count) { return $false }
    for ($k = 0; $k -lt $A.Count; $k++) { if ([string]$A[$k].blockType -cne [string]$B[$k].blockType -or $A[$k].catchType -ne $B[$k].catchType) { return $false } }
    $true
}
# The patched list is the original with each listed native call replaced by (its load, call helper) and nothing else changed: the
# same opcodes and the same operands in the same order everywhere else (short and long branch forms equated; every branch landing on
# the instruction it landed on before), the same number of labels and exception block markers on every surviving instruction, and no
# remaining direct use of a replaced member.
function Test-Sites($Real, [object[]]$Sites) {
    if ($null -eq $Real.Current -or $Real.Current.Count -ne $Real.Original.Count + $Sites.Count) { return $false }
    $moved = @{}; $at = 0
    for ($k = 0; $k -lt $Real.Original.Count; $k++) {
        $replaced = @($Sites | Where-Object { $Real.Original[$k].operand -is [Reflection.MethodBase] -and $Real.Original[$k].operand -eq $_.Replaced }).Count -ne 0
        if ($replaced) { $at++ }
        $moved[$k] = $at; $at++
    }
    $fromOriginal = LabelPositions $Real.Original; $fromCurrent = LabelPositions $Real.Current
    $c = 0; $seen = @{}
    for ($k = 0; $k -lt $Real.Original.Count; $k++) {
        $site = $null
        foreach ($candidate in $Sites) { if ($Real.Original[$k].operand -is [Reflection.MethodBase] -and $Real.Original[$k].operand -eq $candidate.Replaced) { $site = $candidate } }
        if ($null -ne $site) {
            if ($seen.ContainsKey($site.Helper.Name) -or $Real.Current[$c].opcode -ne $site.Load -or $Real.Current[$c].labels.Count -ne 0 -or $Real.Current[$c].blocks.Count -ne 0 -or
                $Real.Current[$c + 1].opcode -ne $ops::Call -or $Real.Current[$c + 1].operand -ne $site.Helper -or
                $Real.Current[$c + 1].labels.Count -ne $Real.Original[$k].labels.Count -or -not (SameBlocks $Real.Original[$k].blocks $Real.Current[$c + 1].blocks)) { return $false }
            $seen[$site.Helper.Name] = $true; $c += 2; continue
        }
        if ((Norm $Real.Original[$k].opcode) -cne (Norm $Real.Current[$c].opcode) -or $Real.Original[$k].labels.Count -ne $Real.Current[$c].labels.Count -or
            -not (SameBlocks $Real.Original[$k].blocks $Real.Current[$c].blocks) -or $moved[$k] -ne $c -or
            -not (SameOperand $Real.Original[$k].operand $Real.Current[$c].operand $fromOriginal $fromCurrent $moved)) { return $false }
        $c++
    }
    $c -eq $Real.Current.Count -and $seen.Count -eq $Sites.Count -and
        @($Real.Current | Where-Object { $instruction = $_; @($Sites | Where-Object { $instruction.operand -is [Reflection.MethodBase] -and $instruction.operand -eq $_.Replaced }).Count -ne 0 }).Count -eq 0
}
$realRoll = Invoke-RealTranspile $handler $rollTranspiler 'kmc.contract.ranged-provocation.roll'; $realRollStatus = Status 'RollSiteStatus'
Check ($null -eq $realRoll.Error -and $realRoll.Original.Count -eq 16 -and (Test-Sites $realRoll @(@{ Replaced = $provoke; Helper = $rollHelper; Load = $ops::Ldarg_1 })) -and $realRollStatus -ceq 'bound' -and $realRoll.OwnersAfter -eq 0) ('real transpile, ranged roll handler 06009352 (16 instructions as Harmony reads them): Harmony12 ' + $h12.GetName().Version + ' over HarmonyLib ' + $harmonyLib.GetName().Version + ' builds the method with exactly one `ldarg.1; call NativeRangedRollProvocation` where the ProvokeAttackOfOpportunity call was; every other instruction, operand, branch destination, label and exception marker is as it was; UnpatchAll leaves no patch (' + $(if ($realRoll.Direct) { 'detour into the live original performed' } else { 'detour into the live original skipped for this method only' }) + ')')
$realTick = Invoke-RealTranspile $tick $tickTranspiler 'kmc.contract.ranged-provocation.tick'; $realTickStatus = Status 'TickSitesStatus'
Check ($null -eq $realTick.Error -and (Test-Sites $realTick @(@{ Replaced = $engagedByGet; Helper = $candidatesHelper; Load = $ops::Ldarg_0 }, @{ Replaced = $queueClearMethod; Helper = $clearedHelper; Load = $ops::Ldarg_0 })) -and $realTickStatus -ceq 'bound' -and $realTick.OwnersAfter -eq 0 -and
    @($realTick.Current | Where-Object { $_.operand -is [Reflection.MethodBase] -and $_.operand.Name -ceq 'ForEach' }).Count -eq 1 -and
    @($realTick.Current | Where-Object { $_.operand -is [Reflection.MethodBase] -and $_.operand.Name -ceq 'Clear' }).Count -eq 1) ('real transpile, engagement tick 0600934C: exactly one `ldarg.0; call NativeProvocationCandidates` where the EngagedBy read was (inside native''s own try region and loop, native''s ForEach kept) and one `ldarg.0; call NativeProvocationQueueCleared` where the queue''s Clear was (the forced list''s Clear untouched); every other instruction, operand, branch destination, label and exception marker is as it was; UnpatchAll leaves no patch (' + $(if ($realTick.Direct) { 'detour into the live original performed' } else { 'detour into the live original skipped for this method only' }) + ')')
Check (Bound) 'the latest build of each method on the installed game is bound (otherwise the mod logs one warning and the helpers do nothing; the patches themselves were removed again above)'
# The observers through the installed Harmony12 on the real methods: Harmony resolves each parameter by name and builds the patched method.
function Invoke-RealObserver([Reflection.MethodBase]$Target, $Prefix, $Postfix, [string]$Id) {
    $harmony = $hiType.GetMethod('Create').Invoke($null, @($Id)); $boundaryId = $Id + '.boundary'; $boundary = $hiType.GetMethod('Create').Invoke($null, @($boundaryId))
    $pre = if ($null -eq $Prefix) { $null } else { [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo]$Prefix)) }
    $post = if ($null -eq $Postfix) { $null } else { [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo]$Postfix)) }
    $result = @{ Error = $null; Direct = $true; Owners = -1; OwnersAfter = -1 }
    try {
        $direct = $null
        try { [void]$patchMethod.Invoke($harmony, @($Target, $pre, $post, $null)) } catch { $direct = $_.Exception; while ($direct.InnerException) { $direct = $direct.InnerException } }
        if ($null -ne $direct) {
            $result.Direct = $false
            [KmcProvocationDetourBoundary]::Target = $Target; [KmcProvocationDetourBoundary]::Skipped = 0
            $detour = $harmonyLib.GetType('HarmonyLib.PatchTools', $true).GetMethod('DetourMethod', [Reflection.BindingFlags]'Static,Public,NonPublic')
            [void]$patchMethod.Invoke($boundary, @($detour, [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcProvocationDetourBoundary].GetMethod('SkipDetour'))), $null, $null))
            try { [void]$patchMethod.Invoke($harmony, @($Target, $pre, $post, $null)) }
            catch { $result.Error = $_.Exception; while ($result.Error.InnerException) { $result.Error = $result.Error.InnerException } }
        }
        $info = $hiType.GetMethod('GetPatchInfo').Invoke($harmony, @($Target)); $result.Owners = if ($null -eq $info) { 0 } else { @($info.Owners).Count }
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
$observers = [ordered]@{
    'the tick''s prefix and postfix on 0600934C' = @($tick, $tickPrefix, $tickPostfix)
    'TickUnit''s prefix and postfix on 0600934D' = @($tickUnit, $refreshingPrefix, $refreshedPostfix)
    'UnitCombatState.Clear''s postfix on 060093A4' = @($clearState, $null, $clearedPostfix)
    'AttackOfOpportunity''s postfix on 060093A1' = @($opportunity, $null, $requestPostfix)
}
foreach ($entry in $observers.GetEnumerator()) {
    $observed = Invoke-RealObserver $entry.Value[0] $entry.Value[1] $entry.Value[2] ('kmc.contract.ranged-provocation.observer.' + $entry.Value[0].Name)
    Check ($null -eq $observed.Error -and $observed.Owners -eq 1 -and $observed.OwnersAfter -eq 0) ('real patch, ' + $entry.Key + ': the installed Harmony12 accepts the observer''s parameters and builds the patched method; UnpatchAll leaves no patch (' + $(if ($observed.Direct) { 'detour into the live original performed' } else { 'detour into the live original skipped for this method only' }) + ')')
}
# The order of TickUnit's two observers among other mods' patches. The product gives its prefix the lowest Harmony priority and its
# postfix the highest, so that its prefix reads after every other mod's prefix (what native's refresh is about to see) and its postfix
# before every other mod's postfix (what native's refresh left). Here the product's two observers and a default-priority prefix and
# postfix of another owner are applied to the real TickUnit through the installed Harmony12, in both registration orders, and the order
# the installed Harmony runs them in is read from its own sorter.
if (-not ('KmcProvocationOrderProbe' -as [type])) { Add-Type -TypeDefinition 'public static class KmcProvocationOrderProbe { public static void Before() { } public static void After() { } }' }
$priorityType = $h12.GetType('Harmony12.Priority', $true)
$prefixPriority = [int]$seam.GetField('EngagementRefreshPrefixPriority', $any).GetRawConstantValue()
$postfixPriority = [int]$seam.GetField('EngagementRefreshPostfixPriority', $any).GetRawConstantValue()
# Production's own registration of a patch method (MountedPatchController.Registration, which PatchExact hands to Harmony): the probe
# below registers the product's two observers through it, so a production registration without the priorities fails here.
$registration = $patches.DeclaringType.GetMethod('Registration', $any)
$productionPrefix = if ($null -eq $registration) { $null } else { $registration.Invoke($null, @([Reflection.MethodInfo]$refreshingPrefix)) }
$productionPostfix = if ($null -eq $registration) { $null } else { $registration.Invoke($null, @([Reflection.MethodInfo]$refreshedPostfix)) }
$productionOther = if ($null -eq $registration) { $null } else { $registration.Invoke($null, @([Reflection.MethodInfo]$clearedPostfix)) }
Check ($prefixPriority -eq [int]$priorityType.GetField('Last').GetRawConstantValue() -and $postfixPriority -eq [int]$priorityType.GetField('First').GetRawConstantValue() -and
    $null -ne $productionPrefix -and $null -ne $productionPostfix -and $null -ne $productionOther -and
    [int]$hmType.GetField('prioritiy').GetValue($productionPrefix) -eq $prefixPriority -and [int]$hmType.GetField('prioritiy').GetValue($productionPostfix) -eq $postfixPriority -and
    [int]$hmType.GetField('prioritiy').GetValue($productionOther) -eq [int]$hmType.GetField('prioritiy').GetValue([Activator]::CreateInstance($hmType, @([Reflection.MethodInfo]$clearedPostfix)))) 'production''s own registration (MountedPatchController.Registration) gives TickUnit''s prefix the installed Harmony12''s Priority.Last and its postfix Priority.First, the seam''s two constants, and leaves another observer at Harmony''s default'
function Invoke-RealOrder([Reflection.MethodBase]$Target, [bool]$ProductFirst) {
    $ids = @('kmc.contract.ranged-provocation.order.product', 'kmc.contract.ranged-provocation.order.other', 'kmc.contract.ranged-provocation.order.boundary')
    $product = $hiType.GetMethod('Create').Invoke($null, @($ids[0])); $other = $hiType.GetMethod('Create').Invoke($null, @($ids[1])); $boundary = $hiType.GetMethod('Create').Invoke($null, @($ids[2]))
    $pre = $registration.Invoke($null, @([Reflection.MethodInfo]$refreshingPrefix)); $post = $registration.Invoke($null, @([Reflection.MethodInfo]$refreshedPostfix))
    $otherPre = [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcProvocationOrderProbe].GetMethod('Before')))
    $otherPost = [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcProvocationOrderProbe].GetMethod('After')))
    $steps = if ($ProductFirst) { @(, @($product, $pre, $post)) + @(, @($other, $otherPre, $otherPost)) } else { @(, @($other, $otherPre, $otherPost)) + @(, @($product, $pre, $post)) }
    $result = @{ Error = $null; Prefixes = ''; Postfixes = '' }
    $bounded = $false
    try {
        foreach ($step in $steps) {
            $failure = $null
            try { [void]$patchMethod.Invoke($step[0], @($Target, $step[1], $step[2], $null)) } catch { $failure = $_.Exception; while ($failure.InnerException) { $failure = $failure.InnerException } }
            if ($null -ne $failure -and -not $bounded) {
                # As above: where this detached process cannot write the jump into the live original, only that jump is skipped.
                [KmcProvocationDetourBoundary]::Target = $Target; [KmcProvocationDetourBoundary]::Skipped = 0
                $detour = $harmonyLib.GetType('HarmonyLib.PatchTools', $true).GetMethod('DetourMethod', [Reflection.BindingFlags]'Static,Public,NonPublic')
                [void]$patchMethod.Invoke($boundary, @($detour, [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcProvocationDetourBoundary].GetMethod('SkipDetour'))), $null, $null))
                $bounded = $true; $failure = $null
                try { [void]$patchMethod.Invoke($step[0], @($Target, $step[1], $step[2], $null)) } catch { $failure = $_.Exception; while ($failure.InnerException) { $failure = $failure.InnerException } }
            }
            if ($null -ne $failure) { $result.Error = $failure; break }
        }
        if ($null -eq $result.Error) {
            $libInfo = $harmonyLib.GetType('HarmonyLib.Harmony', $true).GetMethod('GetPatchInfo', [Reflection.BindingFlags]'Static,Public').Invoke($null, @($Target))
            $sorter = @($harmonyLib.GetType('HarmonyLib.PatchFunctions', $true).GetMethods([Reflection.BindingFlags]'Static,Public,NonPublic') | Where-Object { $_.Name -ceq 'GetSortedPatchMethods' })[0]
            $patchType = $harmonyLib.GetType('HarmonyLib.Patch', $true)
            foreach ($kind in 'Prefixes', 'Postfixes') {
                $list = @($libInfo.GetType().GetField($kind).GetValue($libInfo))
                $array = [Array]::CreateInstance($patchType, $list.Count); for ($index = 0; $index -lt $list.Count; $index++) { $array.SetValue($list[$index], $index) }
                $arguments = if ($sorter.GetParameters().Count -eq 3) { @($Target, $array, $false) } else { @($Target, $array) }
                $result[$kind] = (@($sorter.Invoke($null, $arguments)) | ForEach-Object { $_.Name }) -join ','
            }
        }
    }
    catch { $result.Error = $_.Exception; while ($result.Error.InnerException) { $result.Error = $result.Error.InnerException } }
    finally {
        [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($product, @($ids[0]))
        [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($other, @($ids[1]))
        [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($boundary, @($ids[2]))
        [KmcProvocationDetourBoundary]::Target = $null
    }
    $result
}
foreach ($productFirst in $true, $false) {
    $order = Invoke-RealOrder $tickUnit $productFirst
    Check ($null -eq $order.Error -and $order.Prefixes -ceq 'Before,EngagementRefreshingPrefix' -and $order.Postfixes -ceq 'EngagementRefreshedPostfix,After') ('real patch order on TickUnit 0600934D, the product''s observers as production registers them, applied ' + $(if ($productFirst) { 'before' } else { 'after' }) + ' another owner''s default-priority prefix and postfix: the installed Harmony runs the product''s prefix last and its postfix first (prefixes ' + $order.Prefixes + '; postfixes ' + $order.Postfixes + $(if ($null -ne $order.Error) { '; ' + $order.Error.Message } else { '' }) + ')')
}
# ---- 5. composition with the installed Call of the Wild (only where it is installed; the product has no dependency on it) ---------------
# The owner's game runs Call of the Wild. As installed, its assembly patches native engagement: the UnitCombatState.EngagedBy getter (a
# prefix that skips the original and returns the keys of a new dictionary without the queried unit's allies), UnitEngagementExtension.
# IsEngage (a prefix that replaces it), UnitCombatEngagementController.TickUnit (a prefix that has a unit whose "attacks of opportunity
# against allies" part is active engage every conscious unit it remembers and IsEngage's, allies included, before native TickUnit runs), UnitCombatState.Engage, ShouldAttackOnDisengage and IsFlanked, and a
# transpiler of UnitCombatState.AttackOfOpportunity. Here its own patch methods are applied through the installed Harmony12 to the real
# methods, and the product's rewrites and observers are applied on top: both sites still bind exactly (Call of the Wild patches the getter
# the tick calls, not the tick), every observer is accepted beside the other mod's patch, and removing the product's patches leaves the
# other mod's in place. What the two do together at run time is modelled in the attack-path harness (an EngagedBy getter that filters
# allies and returns a copy; a TickUnit prefix that registers an ally); no game is run here.
$cotwDll = Join-Path $layout.kingmakerInstallDir 'Mods\CallOfTheWild\CallOfTheWild.dll'
if (-not (Test-Path -LiteralPath $cotwDll -PathType Leaf)) {
    Write-Host 'SKIP composition with Call of the Wild: its assembly is not installed here (Mods\CallOfTheWild\CallOfTheWild.dll)'
} else {
    $cotwInfoPath = Join-Path (Split-Path -Parent $cotwDll) 'info.json'
    $cotwVersion = if (Test-Path -LiteralPath $cotwInfoPath) { [string](Get-Content -Raw -LiteralPath $cotwInfoPath | ConvertFrom-Json).Version } else { '<unknown>' }
    Write-Host ('INFO installed Call of the Wild ' + $cotwVersion + ', assembly sha256 ' + (Get-FileHash -Algorithm SHA256 -LiteralPath $cotwDll).Hash.ToLowerInvariant())
    $cotw = [Reflection.Assembly]::LoadFrom($cotwDll)
    $cotwPartial = $false
    $cotwTypes = try { $cotw.GetTypes() } catch [Reflection.ReflectionTypeLoadException] { $cotwPartial = $true; @($_.Exception.Types | Where-Object { $null -ne $_ }) }
    # The methods a method calls or constructs, by name (its own module's metadata; a token that does not resolve is left out).
    function CalledBy([Reflection.MethodBase]$Method) {
        $names = New-Object 'System.Collections.Generic.List[string]'
        $body = $Method.GetMethodBody(); if ($null -eq $body) { return $names }
        $il = $body.GetILAsByteArray(); $i = 0
        while ($i -lt $il.Length) {
            $op = if ($il[$i] -eq 0xFE) { $i++; $script:opTwo[[int]$il[$i]] } else { $script:opOne[[int]$il[$i]] }
            $i++
            if ($null -eq $op) { break }
            $size = switch ($op.OperandType) {
                'InlineNone' { 0 } 'ShortInlineBrTarget' { 1 } 'ShortInlineI' { 1 } 'ShortInlineVar' { 1 } 'InlineVar' { 2 } 'InlineI8' { 8 } 'InlineR' { 8 }
                'InlineSwitch' { 4 + 4 * [BitConverter]::ToInt32($il, $i) } default { 4 } }
            if ($op.OperandType -eq 'InlineMethod') {
                try { $names.Add($Method.Module.ResolveMethod([BitConverter]::ToInt32($il, $i), $(if ($Method.DeclaringType.IsGenericType) { $Method.DeclaringType.GetGenericArguments() } else { $null }), $(if ($Method.IsGenericMethod) { $Method.GetGenericArguments() } else { $null })).Name) } catch { }
            }
            $i += $size
        }
        return $names
    }
    # Every patch class the assembly declares by attribute against the three native engagement types, as 'Type.member'.
    $engagementTypes = @($controller, $state, $extension)
    $declared = New-Object 'System.Collections.Generic.List[string]'
    foreach ($type in $cotwTypes) {
        $target = $null; $member = $null
        foreach ($attribute in [Reflection.CustomAttributeData]::GetCustomAttributes($type)) {
            if ($attribute.Constructor.DeclaringType.Name -cne 'HarmonyPatch') { continue }
            foreach ($argument in $attribute.ConstructorArguments) {
                if ($argument.Value -is [Type]) { $target = $argument.Value } elseif ($argument.Value -is [string]) { $member = $argument.Value }
            }
        }
        if ($null -ne $target -and $engagementTypes -contains $target) { $declared.Add($target.Name + '.' + $member) }
    }
    $declaredText = (@($declared | Sort-Object) -join ', ')
    Check (-not $cotwPartial -and $declaredText -ceq 'UnitCombatEngagementController.TickUnit, UnitCombatState.AttackOfOpportunity, UnitCombatState.Engage, UnitCombatState.EngagedBy, UnitCombatState.IsFlanked, UnitCombatState.ShouldAttackOnDisengage, UnitEngagementExtension.IsEngage') ('installed Call of the Wild ' + $cotwVersion + ', every type of the assembly loaded: its patch classes declare, by attribute, these targets on the three native engagement types and no others: ' + $declaredText + ' (so, by attribute, neither the engagement tick 0600934C, nor the ranged roll handler 06009352, nor UnitCombatState.Clear 060093A4; a patch applied by code would not be listed here)')
    function CotwPatch([string]$Name, [string]$Method) { $cotw.GetType('CallOfTheWild.AooMechanics.' + $Name, $true).GetMethod($Method, $any) }
    $getterPrefix = CotwPatch 'Patch_UnitCombatState_EngagedBy' 'Prefix'
    Check ($null -ne $getterPrefix -and $getterPrefix.ReturnType -eq [bool] -and
        @($getterPrefix.GetParameters() | Where-Object { $_.Name -ceq '__result' -and $_.ParameterType.IsByRef -and $_.ParameterType.GetElementType() -eq $engagedByGet.ReturnType }).Count -eq 1 -and
        @($getterPrefix.GetParameters() | Where-Object { $_.Name -ceq '___m_EngagedBy' }).Count -eq 1) 'Call of the Wild''s EngagedBy patch, by its signature: a prefix that returns bool (so it can skip the original), takes the private m_EngagedBy dictionary and writes the getter''s result by reference'
    $getterCalls = @(CalledBy $getterPrefix)
    # The predicate handed to Where is the method the prefix loads (ldftn) last before it calls Where; the delegate's constructor
    # comes between the two.
    $whereAt = [Array]::IndexOf([string[]]$getterCalls, 'Where')
    $predicateName = ''
    for ($k = $whereAt - 1; $k -ge 0 -and $predicateName -ceq ''; $k--) { if ($getterCalls[$k] -cne '.ctor') { $predicateName = $getterCalls[$k] } }
    $predicate = @($cotwTypes | Where-Object { $_.DeclaringType -eq $getterPrefix.DeclaringType } | ForEach-Object { $_.GetMethods($any) } | Where-Object { $_.Name -ceq $predicateName }) | Select-Object -First 1
    [byte[]]$predicateIl = @()
    if ($null -ne $predicate) { $predicateIl = $predicate.GetMethodBody().GetILAsByteArray() }
    $getterIl = $getterPrefix.GetMethodBody().GetILAsByteArray()
    Check ($getterCalls -ccontains 'ToDictionary' -and $getterCalls -ccontains 'get_Keys' -and $null -ne $predicate -and (@(CalledBy $predicate) -ccontains 'IsAlly') -and
        $predicateIl.Length -ge 4 -and $predicateIl[$predicateIl.Length - 4] -eq 0x16 -and $predicateIl[$predicateIl.Length - 3] -eq 0xFE -and $predicateIl[$predicateIl.Length - 2] -eq 0x01 -and $predicateIl[$predicateIl.Length - 1] -eq 0x2A -and
        $getterIl.Length -ge 2 -and $getterIl[$getterIl.Length - 2] -eq 0x16 -and $getterIl[$getterIl.Length - 1] -eq 0x2A) ('Call of the Wild''s EngagedBy prefix, by its body: the predicate it hands to Where (' + $predicateName + ') calls IsAlly and ends `ldc.i4.0; ceq; ret` (it keeps the entries that are NOT allies); the prefix builds a new dictionary from them (ToDictionary), takes that dictionary''s Keys, and ends `ldc.i4.0; ret` (the original getter is skipped). What is checked is these calls and endings, not a run of the method (calls: ' + (($getterCalls | Select-Object -Unique) -join ', ') + ')')
    $foreign = @(
        @{ Name = 'the EngagedBy getter prefix'; Target = $engagedByGet; Prefix = $getterPrefix; Transpiler = $null },
        @{ Name = 'the IsEngage prefix'; Target = $isEngage; Prefix = (CotwPatch 'Patch_UnitEngagementExtension__IsEngage__Patch' 'Prefix'); Transpiler = $null },
        @{ Name = 'the TickUnit prefix'; Target = $tickUnit; Prefix = (CotwPatch 'Patch_UnitCombatEngagementControllern__TickUnit' 'Prefix'); Transpiler = $null },
        @{ Name = 'the Engage prefix'; Target = $state.GetMethod('Engage', $any); Prefix = (CotwPatch 'Patch_UnitCombatState__Engage' 'Prefix'); Transpiler = $null },
        @{ Name = 'the AttackOfOpportunity transpiler'; Target = $opportunity; Prefix = $null; Transpiler = (CotwPatch 'Patch_UnitCombatState_AttackOfOpportunity_Transpiler' 'Transpiler') })
    $foreignId = 'kmc.contract.ranged-provocation.call-of-the-wild'
    $foreignHarmony = $hiType.GetMethod('Create').Invoke($null, @($foreignId))
    function Owners([Reflection.MethodBase]$Target) { $info = $hiType.GetMethod('GetPatchInfo').Invoke($foreignHarmony, @($Target)); if ($null -eq $info) { 0 } else { @($info.Owners).Count } }
    try {
        foreach ($entry in $foreign) {
            $pre = if ($null -eq $entry.Prefix) { $null } else { [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo]$entry.Prefix)) }
            $trans = if ($null -eq $entry.Transpiler) { $null } else { [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo]$entry.Transpiler)) }
            $failure = $null
            try { [void]$patchMethod.Invoke($foreignHarmony, @($entry.Target, $pre, $null, $trans)) } catch { $failure = $_.Exception; while ($failure.InnerException) { $failure = $failure.InnerException } }
            if ($null -ne $failure) {
                # As above: where this detached process cannot write the jump into the live original, only that jump is skipped.
                $boundaryId = $foreignId + '.boundary'; $boundary = $hiType.GetMethod('Create').Invoke($null, @($boundaryId))
                [KmcProvocationDetourBoundary]::Target = $entry.Target; [KmcProvocationDetourBoundary]::Skipped = 0
                $detour = $harmonyLib.GetType('HarmonyLib.PatchTools', $true).GetMethod('DetourMethod', [Reflection.BindingFlags]'Static,Public,NonPublic')
                [void]$patchMethod.Invoke($boundary, @($detour, [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcProvocationDetourBoundary].GetMethod('SkipDetour'))), $null, $null))
                $failure = $null
                try { [void]$patchMethod.Invoke($foreignHarmony, @($entry.Target, $pre, $null, $trans)) } catch { $failure = $_.Exception; while ($failure.InnerException) { $failure = $failure.InnerException } }
                finally { [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($boundary, @($boundaryId)); [KmcProvocationDetourBoundary]::Target = $null }
            }
            Check ($null -eq $failure -and (Owners $entry.Target) -eq 1) ('Call of the Wild''s own patch method, ' + $entry.Name + ', is applied through the installed Harmony12 to the real ' + $entry.Target.DeclaringType.Name + '.' + $entry.Target.Name)
        }
        $patchedRequest = @($getCurrent.Invoke($null, @($opportunity, [int]::MaxValue, $null)))
        Check (@($patchedRequest | Where-Object { $_.operand -is [Reflection.MethodBase] -and $_.operand.Name -ceq 'canMakeAoo' }).Count -eq 1 -and
            @($patchedRequest | Where-Object { $_.operand -is [Reflection.MethodBase] -and $_.operand -eq $threatHand }).Count -eq 0) 'with it applied, native AttackOfOpportunity 060093A1 is the method Call of the Wild rewrote (its canMakeAoo in place of GetThreatHand): the product observes that method by a postfix and reads nothing of its body'
        $withTick = Invoke-RealTranspile $tick $tickTranspiler 'kmc.contract.ranged-provocation.cotw.tick'; $withTickStatus = Status 'TickSitesStatus'
        Check ($null -eq $withTick.Error -and (Test-Sites $withTick @(@{ Replaced = $engagedByGet; Helper = $candidatesHelper; Load = $ops::Ldarg_0 }, @{ Replaced = $queueClearMethod; Helper = $clearedHelper; Load = $ops::Ldarg_0 })) -and $withTickStatus -ceq 'bound') 'beside Call of the Wild''s patches, the engagement tick 0600934C is still the installed method and both of its sites bind exactly (Call of the Wild patches the getter the tick calls, not the tick)'
        $withRoll = Invoke-RealTranspile $handler $rollTranspiler 'kmc.contract.ranged-provocation.cotw.roll'; $withRollStatus = Status 'RollSiteStatus'
        Check ($null -eq $withRoll.Error -and (Test-Sites $withRoll @(@{ Replaced = $provoke; Helper = $rollHelper; Load = $ops::Ldarg_1 })) -and $withRollStatus -ceq 'bound' -and (Bound)) 'beside Call of the Wild''s patches, the ranged roll handler 06009352 binds exactly, and the seam is Bound'
        $beside = [ordered]@{
            'TickUnit''s prefix and postfix beside Call of the Wild''s TickUnit prefix' = @($tickUnit, $refreshingPrefix, $refreshedPostfix, 2, 1)
            'AttackOfOpportunity''s postfix on the method Call of the Wild rewrote' = @($opportunity, $null, $requestPostfix, 2, 1)
            'UnitCombatState.Clear''s postfix (not patched by Call of the Wild)' = @($clearState, $null, $clearedPostfix, 1, 0)
            'the tick''s prefix and postfix (not patched by Call of the Wild)' = @($tick, $tickPrefix, $tickPostfix, 1, 0)
        }
        foreach ($entry in $beside.GetEnumerator()) {
            $observed = Invoke-RealObserver $entry.Value[0] $entry.Value[1] $entry.Value[2] ('kmc.contract.ranged-provocation.cotw.observer.' + $entry.Value[0].Name)
            Check ($null -eq $observed.Error -and $observed.Owners -eq $entry.Value[3] -and $observed.OwnersAfter -eq $entry.Value[4]) ('real patch, ' + $entry.Key + ': accepted by the installed Harmony12 (' + $observed.Owners + ' patch owner(s) on the method while applied); removing the product''s patch leaves ' + $observed.OwnersAfter)
        }
    }
    finally {
        [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($foreignHarmony, @($foreignId))
    }
    Check (@($foreign | Where-Object { (Owners $_.Target) -ne 0 }).Count -eq 0) 'every Call of the Wild patch applied for this check was removed again'
}
# ---- 6. a spell's check: the one place where a caster is asked whether somebody threatens it (docs/MOUNTED-RANGED-AOO-PROVOCATION.md, "Spells") ----
$command = GameType 'Kingmaker.UnitLogic.Commands.UnitUseAbility'; $castTick = $command.GetMethod('OnTick', $any)
$castSeam = KmcType 'KingmakerMountedCombat.Integration.MountedCastingProvocationSeam'
$castTranspiler = $patches.GetMethod('CastProvocationTranspiler', $any); $engagedHelper = $patches.GetMethod('NativeCasterEngaged', $any); $castHelper = $patches.GetMethod('NativeCastProvocation', $any)
function CastStatus { [string]$castSeam.GetProperty('Status', $any).GetValue($null, $null) }
Check ($castTick.MetadataToken -eq 0x06002734 -and [int]$castSeam.GetField('CastTickToken', $any).GetRawConstantValue() -eq 0x06002734 -and
    (Count (IlText $castTick) ';ldarg.0;call get_Executor;callvirt get_CombatState;callvirt get_IsEngaged;brfalse.s;ldarg.0;call TryCastingDefensively;brtrue.s;call get_Instance;callvirt get_CombatEngagementController;ldarg.0;call get_Executor;callvirt ProvokeAttackOfOpportunity;ldarg.0;') -eq 1 -and
    (Count (IlText $castTick) 'get_IsEngaged;') -eq 1 -and (Count (IlText $castTick) ';callvirt ProvokeAttackOfOpportunity;') -eq 1) '06002734 is UnitUseAbility.OnTick: engaged, not cast defensively, then one ProvokeAttackOfOpportunity(Executor)'
Check ((Signature $engagedHelper) -ceq 'Boolean (UnitCombatState state)' -and (IlText $engagedHelper).StartsWith(';ldarg.0;callvirt get_IsEngaged;brtrue') -and
    (Signature $castHelper) -ceq 'Void (UnitCombatEngagementController controller,UnitEntityData unit)' -and
    (IlText $castHelper).StartsWith(';ldarg.0;ldarg.1;callvirt ProvokeAttackOfOpportunity;') -and (Count (IlText $castHelper) 'ProvokeAttackOfOpportunity;') -eq 1 -and (IlText $castHelper) -notmatch 'get_name|get_Blueprint') 'both helpers of the cast make native''s own call first, and a yes of native''s is final'
$isEngagedGet = $state.GetProperty('IsEngaged').GetGetMethod(); $executorGet = (GameType 'Kingmaker.UnitLogic.Commands.Base.UnitCommand').GetProperty('Executor').GetGetMethod()
$defensively = $command.GetMethod('TryCastingDefensively', $any); $gameType = GameType 'Kingmaker.Game'
$gameGet = $gameType.GetProperty('Instance').GetGetMethod(); $controllerGet = $gameType.GetProperty('CombatEngagementController').GetGetMethod()
function New-Cast {
    $toEndA = $labelSource.DefineLabel(); $toEndB = $labelSource.DefineLabel()
    $code = @((New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Call $executorGet), (New-Ci $ops::Callvirt $combatStateGet), (New-Ci $ops::Callvirt $isEngagedGet), (New-Ci $ops::Brfalse_S $toEndA),
        (New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Call $defensively), (New-Ci $ops::Brtrue_S $toEndB), (New-Ci $ops::Call $gameGet), (New-Ci $ops::Callvirt $controllerGet),
        (New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Call $executorGet), (New-Ci $ops::Callvirt $provoke), (New-Ci $ops::Ldarg_0 $null), (New-Ci $ops::Ret $null))
    [void]$code[13].labels.Add($toEndA); [void]$code[13].labels.Add($toEndB)
    , $code
}
$castBound = Invoke-Rewrite $castTranspiler (New-Cast)
Check ((CastStatus) -ceq 'bound' -and (Shape $castBound) -ceq 'ldarg.0;call get_Executor;callvirt get_CombatState;call NativeCasterEngaged;brfalse.s;ldarg.0;call TryCastingDefensively;brtrue.s;call get_Instance;callvirt get_CombatEngagementController;ldarg.0;call get_Executor;call NativeCastProvocation;ldarg.0@;ret') 'the cast''s two sites are rewritten together and nothing else is'
$noRoll = New-Cast; $noRoll[7] = New-Ci $ops::Pop $null
$otherCheck = New-Cast; $otherCheck[6] = New-Ci $ops::Call $executorGet
$castStray = New-Cast; [void]$castStray[8].labels.Add($labelSource.DefineLabel())
$otherExit = New-Cast; [void]$otherExit[13].labels.Clear(); [void]$otherExit[14].labels.Add($otherExit[4].operand); [void]$otherExit[14].labels.Add($otherExit[7].operand)
$twoEngaged = New-Cast; $twoEngaged = @($twoEngaged[0..3]) + @((New-Ci $ops::Pop $null)) + @($twoEngaged[0..14])
$noRequest = New-Cast; $noRequest[12] = New-Ci $ops::Pop $null
$castCases = [ordered]@{ 'the defensive roll ignored' = $noRoll; 'another question in place of the defensive roll' = $otherCheck; 'a branch target inside the check' = $castStray
    'the branches landing elsewhere' = $otherExit; 'two IsEngaged reads' = $twoEngaged; 'no provocation' = $noRequest }
foreach ($entry in $castCases.GetEnumerator()) {
    $before = ShapeFull $entry.Value; $after = Invoke-Rewrite $castTranspiler $entry.Value
    Check ((ShapeFull $after) -ceq $before -and (CastStatus).StartsWith('unbound: ') -and -not [bool]$castSeam.GetProperty('Bound', $any).GetValue($null, $null)) ('cast tick with ' + $entry.Key + ': left exactly as found and reported (' + (CastStatus) + ')')
}
$realCast = Invoke-RealTranspile $castTick $castTranspiler 'kmc.contract.casting-provocation'; $realCastStatus = CastStatus
# Every instruction as the installed one, but for the two calls and the one load before the second.
function Names($Items) { @($Items | ForEach-Object { (Norm $_.opcode) + $(if ($_.operand -is [Reflection.MemberInfo]) { ' ' + $_.operand.Name } else { '' }) + '@' + $_.labels.Count }) -join ';' }
$expectedCast = (Names $realCast.Original).Replace('callvirt get_IsEngaged@0', 'call NativeCasterEngaged@0').Replace('callvirt ProvokeAttackOfOpportunity@0', 'call NativeCastProvocation@0')
Check ($null -eq $realCast.Error -and $realCastStatus -ceq 'bound' -and (Names $realCast.Current) -ceq $expectedCast -and $expectedCast.Contains('call NativeCastProvocation@0') -and $realCast.OwnersAfter -eq 0) 'the installed Harmony12 rewrites the real UnitUseAbility.OnTick 06002734 at both sites, and the method is as it was after unpatching'
Write-Host ('Mounted ranged provocation native contract PASS=' + $script:passed + ' FAIL=0')
