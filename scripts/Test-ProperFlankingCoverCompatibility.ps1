[CmdletBinding()]
param([string]$Configuration = 'Release', [string]$Child = '', [string]$Fake = '', [string]$Fake2 = '')
# Proper Flanking 2 compatibility (owner report 2026-12-11, Wolf Lair; docs/PROPER-FLANKING-COVER-COMPATIBILITY.md).
# Installed-contract and behavior checks of the product's optional rewrite of Proper Flanking 2's Cover.hasCoverFrom, run on the
# INSTALLED Proper Flanking 2 assembly through the INSTALLED Harmony12, in this detached process (no game is run):
#   1. The installed facts the diagnosis rests on, by IL: hasCoverFrom's one providesCoverToFrom call and the counting, combining,
#      early return and one-provider exemption around it; providesCoverToFrom starting from High (any standing creature counts);
#      the attack-of-opportunity prefix refusing on any non-zero mask; the armour-class prefix; Coordinated Shot calling
#      providesCoverToFrom directly; who calls the two methods; no turn-based or real-time reading in the decision.
#   2. The product's own binding code (ProperFlankingCoverCompatibility) applied to the real method: exactly four instructions
#      inserted after the one call, nothing else patched, removal restores the method.
#   3. Proper Flanking's real hasCoverFrom, attack-of-opportunity prefix and armour-class prefix RUN with the rewrite unbound and
#      bound under the same scripted conditions. Only their calls into the game are redirected to doubles
#      (tests/Fixtures/ProperFlankingCoverDoubles.cs); each provider's contribution is scripted, so the rows are provider
#      combinations, not measured geometry.
#   4. The diagnostic trace on and off: the same answers; the trace's lines.
#   5. Child processes: Proper Flanking absent, loaded after the product (bound at the next poll, then removed and bound again),
#      an incompatible call site, incompatible parameters, two assemblies of that name.
# Not covered: any game run; the native provocation chain around the request (Test-MountedAlpha2AttackPathHarness.ps1 and
# Test-MountedRangedProvocationNativeContract.ps1); the pair predicate's production reading (scripted here).
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab = [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))
$layout = (Get-Content -Raw -LiteralPath (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data\Managed'
$mods = Join-Path $layout.kingmakerInstallDir 'Mods'
$pf2Dll = Join-Path $mods 'ProperFlanking2\ProperFlanking20.dll'
$cotwDll = Join-Path $mods 'CallOfTheWild\CallOfTheWild.dll'
$productDll = Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
$script:passed = 0
function Check([bool]$Value, [string]$Label) { if (-not $Value) { throw ('Proper Flanking cover compatibility: ' + $Label) }; $script:passed++; Write-Host ('PASS ' + $Label) }
# Resolution from the game's managed folder, Unity Mod Manager's, and (only where a check asks for it by reference) Call of the Wild
# and Proper Flanking. Nothing here loads Proper Flanking by itself: the product does not reference it.
$script:resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
    $short = ($eventArgs.Name -split ',')[0]
    if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1
    if ($loaded) { return $loaded }
    $script:resolving[$short] = $true
    try {
        $dirs = @($managed, (Join-Path $managed 'UnityModManager'), (Join-Path $mods 'CallOfTheWild'))
        if ($short -eq 'ProperFlanking20' -and $script:allowPf2Resolve) { $dirs += (Join-Path $mods 'ProperFlanking2') }
        foreach ($dir in $dirs) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFrom($path) } }
        return $null
    } finally { $script:resolving.Remove($short) } })
$script:allowPf2Resolve = $false
$game = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll'))
$h12 = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityModManager\0Harmony12.dll'))
$kmc = [Reflection.Assembly]::LoadFile($productDll)
$any = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
$unitType = $game.GetType('Kingmaker.EntitySystem.Entities.UnitEntityData', $true)
$attackTypeType = $game.GetType('Kingmaker.RuleSystem.AttackType', $true)
$compatType = $kmc.GetType('KingmakerMountedCombat.Integration.ProperFlankingCoverCompatibility', $true)
$traceType = $kmc.GetType('KingmakerMountedCombat.Integration.MountedReactionTrace', $true)
$hiType = $h12.GetType('Harmony12.HarmonyInstance', $true); $hmType = $h12.GetType('Harmony12.HarmonyMethod', $true)
$patchMethod = @($hiType.GetMethods() | Where-Object { $_.Name -ceq 'Patch' -and $_.GetParameters().Count -eq 4 })[0]
$checkHarmony = $hiType.GetMethod('Create').Invoke($null, @('kmc.check.pf2-cover.redirect'))
# Patch information through Harmony's own library (the Harmony12 shim's GetPatchInfo throws for a method without patches).
$harmonyLib = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -ceq '0Harmony' }) | Select-Object -First 1
if ($null -eq $harmonyLib) { $harmonyLib = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityModManager\0Harmony.dll')) }
$libHarmony = $harmonyLib.GetType('HarmonyLib.Harmony', $true)
function PatchInfo([Reflection.MethodBase]$Method) { $libHarmony.GetMethod('GetPatchInfo', [Reflection.BindingFlags]'Static,Public').Invoke($null, @($Method)) }
function PatchedMethods { @($libHarmony.GetMethod('GetAllPatchedMethods', [Reflection.BindingFlags]'Static,Public').Invoke($null, @())) }
function Owners([Reflection.MethodBase]$Method) { $info = PatchInfo $Method; if ($null -eq $info) { @() } else { @($info.Owners) } }
function PatchCount([Reflection.MethodBase]$Method, [string]$Kind, [string]$Owner) { $info = PatchInfo $Method; if ($null -eq $info) { 0 } else { @($info.$Kind | Where-Object { $_.owner -ceq $Owner }).Count } }
function Prop($Object, [string]$Name) { $Object.GetType().GetProperty($Name, $any).GetValue($Object, $null) }
function Call($Object, [string]$Name) { [void]$Object.GetType().GetMethod($Name, $any).Invoke($Object, @()) }
function New-SamePair([Reflection.MethodInfo]$Method) { [Delegate]::CreateDelegate([Func[object, object, bool]].GetGenericTypeDefinition().MakeGenericType($unitType, $unitType, [bool]), $Method) }
# The product's binding object, as production builds it (samePair, info, warning, trace or null, Harmony id).
function New-Compatibility($SamePair, $Log, $Trace, [string]$Id) {
    $info = [Action[string]]{ param($m) $Log.Add('INFO ' + $m) }.GetNewClosure()
    $warn = [Action[string]]{ param($m) $Log.Add('WARN ' + $m) }.GetNewClosure()
    $compatType.GetConstructors([Reflection.BindingFlags]'Instance,NonPublic')[0].Invoke(@($SamePair, $info, $warn, $Trace, $Id))
}

# ---- children (section 5): one load situation each, in a process of its own ----------------------------------------------------------
if ($Child) {
    $productId = 'kmc.check.pf2-cover.child'
    $log = New-Object 'System.Collections.Generic.List[string]'
    # No pair in these processes: the predicate is never asked about one (object parameters bind contravariantly).
    Add-Type -TypeDefinition 'public static class KmcPf2ChildPair { public static bool Never(object a, object b) { return false; } }'
    $never = New-SamePair ([KmcPf2ChildPair].GetMethod('Never'))
    function Report([string]$Key, $Value) { Write-Host ('RESULT ' + $Key + '=' + $Value) }
    function Pf2Count { @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -ceq 'ProperFlanking20' }).Count }
    function ProductMethods { @(PatchedMethods | Where-Object { @((PatchInfo $_).Owners) -ccontains $productId }).Count }
    $compat = New-Compatibility $never $log $null $productId
    switch ($Child) {
        'absent' {
            Call $compat 'Start'; Call $compat 'Poll'; Call $compat 'Poll'; Call $compat 'Poll'
            Report 'pf2Loaded' (Pf2Count); Report 'bound' (Prop $compat 'Bound'); Report 'status' (Prop $compat 'Status'); Report 'productMethods' (ProductMethods); Report 'log' ($log.Count)
        }
        'kmc-first' {
            Call $compat 'Start'
            Report 'boundBeforeLoad' (Prop $compat 'Bound'); Report 'statusBeforeLoad' (Prop $compat 'Status')
            $pf2 = [Reflection.Assembly]::LoadFrom($pf2Dll)
            Report 'boundAfterLoadBeforePoll' (Prop $compat 'Bound')
            Call $compat 'Poll'
            $cover = $pf2.GetType('ProperFlanking20.Cover', $true).GetMethod('hasCoverFrom', $any)
            Report 'boundAfterPoll' (Prop $compat 'Bound'); Report 'statusAfterPoll' (Prop $compat 'Status')
            Report 'transpilersAfterPoll' (PatchCount $cover 'Transpilers' $productId); Report 'productMethods' (ProductMethods)
            Call $compat 'Dispose'
            Report 'ownersAfterDispose' (@(Owners $cover).Count); Report 'statusAfterDispose' (Prop $compat 'Status')
            $again = New-Compatibility $never $log $null $productId
            Call $again 'Start'
            Report 'reboundAtStart' (Prop $again 'Bound'); Report 'transpilersRebound' (PatchCount $cover 'Transpilers' $productId)
            Call $again 'Dispose'
            Report 'ownersAtEnd' (@(Owners $cover).Count); Report 'warnings' (@($log | Where-Object { $_.StartsWith('WARN') }).Count); Report 'infos' (@($log | Where-Object { $_.StartsWith('INFO') }).Count)
        }
        'ambiguous-after-bind' {
            $pf2 = [Reflection.Assembly]::LoadFrom($pf2Dll)
            Call $compat 'Start'
            $cover = $pf2.GetType('ProperFlanking20.Cover', $true).GetMethod('hasCoverFrom', $any)
            Report 'boundFirst' (Prop $compat 'Bound')
            [void][Reflection.Assembly]::LoadFile($Fake)
            Report 'boundBeforePoll' (Prop $compat 'Bound')
            Call $compat 'Poll'
            Report 'bound' (Prop $compat 'Bound'); Report 'status' (Prop $compat 'Status'); Report 'owners' (@(Owners $cover).Count); Report 'productMethods' (ProductMethods)
        }
        'incompatible' {
            $fakeAssembly = [Reflection.Assembly]::LoadFile($Fake)
            Call $compat 'Start'; Call $compat 'Poll'
            $cover = $fakeAssembly.GetType('ProperFlanking20.Cover', $true).GetMethod('hasCoverFrom', $any)
            Report 'bound' (Prop $compat 'Bound'); Report 'status' (Prop $compat 'Status'); Report 'owners' (@(Owners $cover).Count); Report 'productMethods' (ProductMethods)
            Report 'warnings' (@($log | Where-Object { $_.StartsWith('WARN') }).Count)
            Report 'warning' (@($log | Where-Object { $_.StartsWith('WARN') } | Select-Object -First 1) -join '')
        }
        'ambiguous' {
            [void][Reflection.Assembly]::LoadFile($Fake); [void][Reflection.Assembly]::LoadFile($Fake2)
            Call $compat 'Start'; Call $compat 'Poll'
            Report 'pf2Loaded' (Pf2Count); Report 'bound' (Prop $compat 'Bound'); Report 'status' (Prop $compat 'Status'); Report 'productMethods' (ProductMethods)
        }
        default { throw ('Unknown child ' + $Child) }
    }
    Call $compat 'Dispose'
    Report 'done' 'yes'
    exit 0
}

Check (Test-Path -LiteralPath $productDll -PathType Leaf) ('built product present: ' + $productDll)
$haveInstalled = (Test-Path -LiteralPath $pf2Dll -PathType Leaf) -and (Test-Path -LiteralPath $cotwDll -PathType Leaf)
if (-not $haveInstalled) {
    Write-Host 'SKIP sections 1 to 4 and the load-order child: Proper Flanking 2 (Mods\ProperFlanking2\ProperFlanking20.dll) or Call of the Wild is not installed here'
}
else {
    $pf2InfoPath = Join-Path (Split-Path -Parent $pf2Dll) 'Info.json'
    $pf2Version = if (Test-Path -LiteralPath $pf2InfoPath) { [string](Get-Content -Raw -LiteralPath $pf2InfoPath | ConvertFrom-Json).Version } else { '<unknown>' }
    $script:allowPf2Resolve = $true
    $pf2 = [Reflection.Assembly]::LoadFrom($pf2Dll)
    Write-Host ('INFO installed Proper Flanking 2 ' + $pf2Version + ', assembly ' + $pf2.GetName().Version + ', mvid ' + $pf2.ManifestModule.ModuleVersionId + ', sha256 ' + (Get-FileHash -Algorithm SHA256 -LiteralPath $pf2Dll).Hash.ToLowerInvariant())
    $refs = @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'),
        (Join-Path $managed 'UnityModManager\0Harmony12.dll'), $cotwDll, $pf2Dll, 'System.Core.dll')
    if (-not ('KmcPf2Double' -as [type])) { Add-Type -Path (Join-Path $repoRoot 'tests\Fixtures\ProperFlankingCoverDoubles.cs') -ReferencedAssemblies $refs }
    $coverType = $pf2.GetType('ProperFlanking20.Cover', $true)
    $hasCover = $coverType.GetMethod('hasCoverFrom', $any); $provides = $coverType.GetMethod('providesCoverToFrom', $any)
    $aooPatch = $pf2.GetType('ProperFlanking20.UnitCombatState__AttackOfOpportunity__Patch', $true); $aooPrefix = $aooPatch.GetMethod('Prefix', $any)
    $acPatch = $pf2.GetType('ProperFlanking20.RuleCalculateAC__OnTrigger__CoverFix', $true); $acPrefix = $acPatch.GetMethod('Prefix', $any)
    $coordinated = $pf2.GetType('ProperFlanking20.CoordinatedShotAttcakBonus_OnEventAboutToTrigger_Patch', $true).GetMethod('Prefix', $any)

    # ---- 1. the installed facts --------------------------------------------------------------------------------------------------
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
    $flags = [Enum]::GetNames($hasCover.ReturnType) | ForEach-Object { $_ + '=' + [int][Enum]::Parse($hasCover.ReturnType, $_) }
    Check (($flags -join ',') -ceq 'None=0,Low=1,Left=2,Right=4,Center=8,Full=14,High=16,NoCover=17') ('installed Cover.CoverType is the 32-bit flags the product names (MountedCoverPartnerPolicy): ' + ($flags -join ','))
    $resolveArgs = @($pf2, $null, $null, $null)
    $resolved = [bool]$compatType.GetMethod('Resolve', $any).Invoke($null, $resolveArgs)
    Check ($resolved -and $resolveArgs[1] -eq $hasCover -and $resolveArgs[2] -eq $provides) 'the product''s Resolve accepts the installed assembly and names exactly Cover.hasCoverFrom(UnitEntityData, UnitEntityData, AttackType, ItemEntityWeapon) and Cover.providesCoverToFrom(UnitEntityData, UnitEntityData, UnitEntityData, AttackType)'
    $hasText = IlText $hasCover
    $loop = ';ldloc.s 10;ldarg.0;ldarg.1;ldarg.2;call providesCoverToFrom;stloc.s 11;ldloc.s 11;call isNone;brtrue.s;ldloc.3;ldc.i4.1;add;stloc.3;ldloc.0;ldloc.s 11;or;stloc.0;ldloc.0;call isFull;brfalse.s;ldloc.s 5;brfalse.s;ldloc.3;ldc.i4.1;ble.s;ldloc.0;stloc.s 12;leave.s;'
    Check ((Count $hasText ';call providesCoverToFrom;') -eq 1 -and (Count $hasText $loop) -eq 1 -and (Count $hasText ';call GetTargetsAround;') -eq 1 -and
        (Count $hasText ';callvirt active;') -eq 1) 'installed hasCoverFrom: one GetTargetsAround around the midpoint, then for each unit exactly `ldloc.s 10; ldarg.0; ldarg.1; ldarg.2; call providesCoverToFrom; stloc.s 11`, a provider counted unless isNone, the flags or-ed, and an early return once isFull (unless the attacker ignores one provider and only one was counted); the one-provider exemption read once (UnitPartIgnoreCoverFromOneUnit.active)'
    Check ($hasText.EndsWith(';endfinally;ldloc.s 5;brfalse.s;ldloc.3;ldc.i4.1;ble.s;ldloc.0;ret;ldc.i4.0;ret;ldloc.s 12;ret;')) 'installed hasCoverFrom''s end: the combined mask, unless the one-provider exemption applies to a single counted provider (then None)'
    $providesText = IlText $provides
    Check ((Count $providesText ';ldc.i4.s 16;stloc.0;') -eq 1 -and (Count $providesText ';call GetTargetsAround;') -eq 0) 'installed providesCoverToFrom: after its exemptions (no-cover fact, ignore-cover, two sizes smaller, prone, dead, unconscious, condition 16) every provider starts from High (16), whatever the line tests add (the reason a mounted partner always counts)'
    $aooText = IlText $aooPrefix
    Check ($aooText.EndsWith(';call hasCoverFrom;brfalse.s;ldarg.2;ldc.i4.0;stind.i1;ldc.i4.0;ret;ldc.i4.1;ret;') -and (Count $aooText ';call hasCoverFrom;') -eq 1) 'installed attack-of-opportunity prefix: hasCoverFrom(target, the reacting unit, its first weapon''s attack type, that weapon), and on ANY non-zero mask `__result = false; return false` (the request is refused before native runs; High or Low alone refuse too)'
    $patchTargets = @([Reflection.CustomAttributeData]::GetCustomAttributes($aooPatch) | Where-Object { $_.Constructor.DeclaringType.Name -ceq 'HarmonyPatch' } | ForEach-Object { $_.ConstructorArguments | ForEach-Object { [string]$_.Value } })
    Check ($patchTargets -ccontains 'Kingmaker.Controllers.Combat.UnitCombatState' -and $patchTargets -ccontains 'AttackOfOpportunity') ('installed attack-of-opportunity patch class targets UnitCombatState.AttackOfOpportunity by attribute (' + ($patchTargets -join ', ') + ')')
    $acText = IlText $acPrefix
    Check ((Count $acText ';call hasCoverFrom;') -eq 1 -and (Count $acText ';call isFull;') -eq 1 -and (Count $acText ';call isPartial;') -eq 1 -and $acText.EndsWith(';ldc.i4.1;ret;')) 'installed armour-class prefix: one hasCoverFrom; cover_ac_bonus when isFull, partial_cover_ac_bonus when isPartial; native always runs (returns true)'
    $coordinatedText = IlText $coordinated
    Check ((Count $coordinatedText ';callvirt providesCoverToFrom;') + (Count $coordinatedText ';call providesCoverToFrom;') -eq 1 -and (Count $coordinatedText 'hasCoverFrom') -eq 0) 'installed Coordinated Shot prefix calls providesCoverToFrom directly (not hasCoverFrom): the product''s rewrite, inside hasCoverFrom only, does not reach it'
    # Who calls the two methods, across every method body of the assembly.
    $callers = @{ hasCoverFrom = New-Object 'System.Collections.Generic.List[string]'; providesCoverToFrom = New-Object 'System.Collections.Generic.List[string]' }
    $allTypes = try { $pf2.GetTypes() } catch [Reflection.ReflectionTypeLoadException] { @($_.Exception.Types | Where-Object { $null -ne $_ }) }
    $declared = $any -bor [Reflection.BindingFlags]::DeclaredOnly
    foreach ($type in $allTypes) {
        foreach ($method in @($type.GetMethods($declared)) + @($type.GetConstructors($declared))) {
            $body = try { $method.GetMethodBody() } catch { $null }
            if ($null -eq $body) { continue }
            $text = try { IlText $method } catch { '' }
            foreach ($name in 'hasCoverFrom', 'providesCoverToFrom') { if ($text.Contains(';call ' + $name + ';') -or $text.Contains(';callvirt ' + $name + ';')) { $callers[$name].Add($type.Name + '.' + $method.Name) } }
        }
    }
    $hasCallers = (@($callers.hasCoverFrom | Sort-Object) -join ', '); $providesCallers = (@($callers.providesCoverToFrom | Sort-Object) -join ', ')
    Check ($hasCallers -ceq 'RuleCalculateAC__OnTrigger__CoverFix.Prefix, UnitCombatState__AttackOfOpportunity__Patch.Prefix' -and
        $providesCallers -ceq 'CoordinatedShotAttcakBonus_OnEventAboutToTrigger_Patch.Prefix, Cover.hasCoverFrom') ('installed callers: hasCoverFrom by the attack-of-opportunity and armour-class prefixes only (' + $hasCallers + '); providesCoverToFrom by hasCoverFrom and Coordinated Shot only (' + $providesCallers + ')')
    Check (-not $hasText.Contains('TurnBased') -and -not $aooText.Contains('TurnBased') -and -not $providesText.Contains('TurnBased')) 'installed cover decision reads no turn-based or real-time state (the same answer in both modes)'

    # ---- 2. the product's binding on the real method ------------------------------------------------------------------------------
    $productId = 'kmc.check.pf2-cover.product'
    $processor = $harmonyLib.GetType('HarmonyLib.PatchProcessor', $true)
    $getCurrent = @($processor.GetMethods() | Where-Object { $_.Name -ceq 'GetCurrentInstructions' -and $_.IsStatic -and $_.GetParameters().Count -eq 3 })[0]
    $getOriginal = @($processor.GetMethods() | Where-Object { $_.Name -ceq 'GetOriginalInstructions' -and $_.IsStatic -and $_.GetParameters().Count -eq 2 })[0]
    # Whole instruction shapes: opcode (short and long forms alike: Harmony emits the long ones when it rebuilds a method), operand,
    # branch destination as an instruction index (mapped by $Map, for the inserted instructions), labels and exception blocks.
    function ShapeFull($Items, [scriptblock]$Map) {
        $list = @($Items); $at = @{}
        for ($k = 0; $k -lt $list.Count; $k++) { foreach ($label in $list[$k].labels) { $at[$label.GetHashCode()] = $k } }
        for ($k = 0; $k -lt $list.Count; $k++) {
            $item = $list[$k]; $operand = $item.operand
            $text = if ($operand -is [Reflection.MemberInfo]) { $operand.Name } elseif ($operand -is [Reflection.Emit.LocalBuilder]) { 'L' + $operand.LocalIndex }
                elseif ($operand -is [Reflection.Emit.Label]) { '@' + (& $Map $at[$operand.GetHashCode()]) }
                elseif ($operand -is [Reflection.Emit.Label[]]) { '@[' + ((@($operand) | ForEach-Object { & $Map $at[$_.GetHashCode()] }) -join ',') + ']' }
                elseif ($null -ne $operand) { [string]$operand } else { '' }
            ($item.opcode.Name -replace '\.s$', '') + ' ' + $text + ' {' + ((@($item.blocks) | ForEach-Object { $_.blockType.ToString() }) -join '+') + '} ' + $(if ($item.labels.Count -gt 0) { 'L' } else { '' })
        }
    }
    # Instruction shapes, short and long branch/local forms counted alike (Harmony emits the long forms when it rebuilds a method).
    function Shape($Items) { @($Items | ForEach-Object { ($_.opcode.Name -replace '\.s$', '') + $(if ($_.operand -is [Reflection.MemberInfo]) { ' ' + $_.operand.Name } elseif ($_.operand -is [Reflection.Emit.LocalBuilder]) { ' L' + $_.operand.LocalIndex } else { '' }) }) }
    $samePair = New-SamePair ([KmcPf2Double].GetMethod('SamePair'))
    $log = New-Object 'System.Collections.Generic.List[string]'
    Check (@(Owners $hasCover).Count -eq 0) 'before binding, the installed hasCoverFrom has no patch in this process'
    $compat = New-Compatibility $samePair $log $null $productId
    Call $compat 'Start'
    Check ((Prop $compat 'Bound') -and (Prop $compat 'Status') -ceq 'bound' -and (Prop $compat 'BoundMethod') -eq $hasCover -and
        @($log | Where-Object { $_.StartsWith('INFO Proper Flanking 2 compatibility bound (ProperFlanking20 ') }).Count -eq 1 -and @($log | Where-Object { $_.StartsWith('WARN') }).Count -eq 0) ('Proper Flanking already loaded: the product binds at Start (load order: Proper Flanking first) and logs one line: ' + ($log -join ' | '))
    # Crowded melee. Register the installed PF2 target-point postprocessor exactly as a loader would,
    # then prove that another owner touching the same method disqualifies the shortcut.
    if ($pf2.ManifestModule.ModuleVersionId -eq $compatType.GetField('QualifiedMvid', $any).GetValue($null)) {
        $pointMethod = $game.ManifestModule.ResolveMethod(0x060027A8)
        $reachPatch = $pf2.ManifestModule.ResolveMethod(0x0600006C)
        $readRule = $kmc.GetType('KingmakerMountedCombat.Integration.ProperFlankingReach',$true).GetMethod('ReachRule',$any)
        Check ($pointMethod.Name -ceq 'GetTargetPoint' -and $reachPatch.Name -ceq 'Postfix' -and
            $reachPatch.DeclaringType.Name -ceq 'Patch_UnitCommand__GetTargetPoint__Patch') 'Crowded: installed reach and target-point methods'
        $reach = $readRule.DeclaringType
        $settingsType = $pf2.GetType('ProperFlanking20.Main',$true).GetField('settings',$any).FieldType
        $options = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($settingsType)
        foreach ($value in @($false,$true)) {
            $settingsType.GetField('<reach_weapons_dead_zone>k__BackingField',$any).SetValue($options,$value)
            Check ($reach.GetMethod('Enabled',$any).Invoke($null,@($options)) -eq $value) "Crowded: installed minimum setting reads $value"
        }
        $part = $reach.GetMethod('ExemptionGetter',$any).Invoke($null,@($pf2)).ReturnType
        Check ($part.Name -ceq 'UnitPartIgnoreReachDeadZone' -and $part.GetMethod('active').ReturnType -eq [bool] -and
            $reach.GetMethod('DeadRange',$any).Invoke($null,@($pf2)).MetadataToken -eq 0x06000068) 'Crowded: installed exemption and size rule resolve'
        $reader = $compatType.GetProperty('BoundHarmony',$any).GetValue($null,$null)
        $reachId = 'kmc.check.pf2-reach'
        $installer = $hiType.GetMethod('Create').Invoke($null,@($reachId))
        try {
            [void]$patchMethod.Invoke($installer,@($pointMethod,$null,[Activator]::CreateInstance($hmType,@($reachPatch)),$null))
            Check ($readRule.Invoke($null,@($reader)) -eq $pf2) 'Crowded: the active installed PF2 target-point contract qualifies'
            & {
                # A detached native reach plan with the real registered postfix.
                # Only the in-memory fixture sees the temporary settings.
                function New-CrowdedShell([string]$Name) {
                    [Runtime.Serialization.FormatterServices]::GetUninitializedObject($game.GetType("Kingmaker.$Name",$true))
                }
                $attack = New-CrowdedShell 'UnitLogic.Commands.UnitAttack'
                $hand = New-CrowdedShell 'UnitLogic.Commands.AttackHandInfo'
                $slot = New-CrowdedShell 'Items.Slots.WeaponSlot'
                $item = New-CrowdedShell 'Items.ItemEntityWeapon'
                $bp = New-CrowdedShell 'Blueprints.Items.Weapons.BlueprintItemWeapon'
                $kind = New-CrowdedShell 'Blueprints.Items.Weapons.BlueprintWeaponType'
                $range = New-CrowdedShell 'Utility.Feet'
                $range.GetType().GetField('m_Value',$any).SetValue($range,[single]10)
                $game.GetType('Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType').GetField('m_AttackRange',$any).SetValue($kind,$range)
                $game.GetType('Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType').GetField('m_AttackType',$any).SetValue($kind,[Enum]::Parse($attackTypeType,'Melee'))
                $game.GetType('Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon').GetField('m_Type',$any).SetValue($bp,$kind)
                $game.GetType('Kingmaker.Items.ItemEntity').GetField('m_Blueprint',$any).SetValue($item,$bp)
                $baseSlot = $game.GetType('Kingmaker.Items.Slots.ItemSlot')
                $baseSlot.GetField('m_Item',$any).SetValue($slot,$item)
                $baseSlot.GetField('m_Active',$any).SetValue($slot,$true)
                $game.GetType('Kingmaker.UnitLogic.Commands.AttackHandInfo').GetField('Hand',$any).SetValue($hand,$slot)
                $list = $game.GetType('Kingmaker.UnitLogic.Commands.UnitAttack').GetField('m_AllAttacks',$any)
                $entries = [Activator]::CreateInstance($list.FieldType)
                $entries.Add($hand)
                $list.SetValue($attack,$entries)
                # PF2's type initializer reads its settings from the process's UMM path.
                $ummType = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityModManager\UnityModManager.dll')).GetType('UnityModManagerNet.UnityModManager',$true)
                $path = $ummType.GetProperty('modsPath',$any)
                $originalPath = $path.GetValue($null,$null)
                $fixture = Join-Path ([IO.Path]::GetTempPath()) ('kmc-reach-' + [Guid]::NewGuid().ToString('N'))
                $settingsDir = Join-Path $fixture 'ProperFlanking2'
                $configFile = Join-Path $settingsDir 'settings.json'
                [void][IO.Directory]::CreateDirectory($settingsDir)
                try {
                    [IO.File]::WriteAllText($configFile,'{"soft_cover_ac_bonus":4,"partial_soft_cover_ac_bonus":2,"reach_weapons_dead_zone":false}')
                    $path.SetValue($null,$fixture,$null)
                    # As in CavalierPlanWorld, give the two detached assets Unity's non-null marker.
                    $unity = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityEngine.CoreModule.dll')).GetType('UnityEngine.Object',$true)
                    $marker = $unity.GetField('m_CachedPtr',$any)
                    $marker.SetValue($bp,[IntPtr]1)
                    $marker.SetValue($kind,[IntPtr]1)
                    $inputs = [object[]]@($attack,$null,$null)
                    $minimum = $reach.GetMethod('Resolve',$any).Invoke($null,$inputs)
                    Check ($minimum -eq 0 -and $inputs[2] -ceq 'disabled') "Crowded: production adapter returned $minimum ($($inputs[2])) with reach disabled"
                    $field = $pf2.GetType('ProperFlanking20.Main').GetField('settings',$any)
                    $local = $field.GetValue($null)
                    $toggle = $settingsType.GetField('<reach_weapons_dead_zone>k__BackingField',$any)
                    try {
                        $toggle.SetValue($local,$true)
                        $actor = New-CrowdedShell 'EntitySystem.Entities.UnitEntityData'
                        $victim = New-CrowdedShell 'EntitySystem.Entities.UnitEntityData'
                        $descriptor = New-CrowdedShell 'UnitLogic.UnitDescriptor'
                        $state = New-CrowdedShell 'UnitLogic.UnitState'
                        $parts = New-CrowdedShell 'UnitLogic.UnitPartsManager'
                        $entriesField = $game.GetType('Kingmaker.UnitLogic.UnitPartsManager').GetField('m_Parts',$any)
                        $entriesField.SetValue($parts,[Activator]::CreateInstance($entriesField.FieldType))
                        $game.GetType('Kingmaker.UnitLogic.UnitDescriptor').GetField('m_Parts',$any).SetValue($descriptor,$parts)
                        $game.GetType('Kingmaker.UnitLogic.UnitState').GetField('m_Size',$any).SetValue($state,[Enum]::Parse($game.GetType('Kingmaker.Enums.Size'),'Medium'))
                        $game.GetType('Kingmaker.UnitLogic.UnitDescriptor').GetField('State',$any).SetValue($descriptor,$state)
                        $unitType.GetField('<Descriptor>k__BackingField',$any).SetValue($actor,$descriptor)
                        $game.GetType('Kingmaker.UnitLogic.Commands.Base.UnitCommand').GetField('<Executor>k__BackingField',$any).SetValue($attack,$actor)
                        $viewType = $game.GetType('Kingmaker.View.UnitEntityView')
                        foreach ($u in $actor,$victim) {
                            $view = New-CrowdedShell 'View.UnitEntityView'
                            $marker.SetValue($view,[IntPtr]1)
                            $viewType.GetField('<DisableSizeScaling>k__BackingField',$any).SetValue($view,$true)
                            $viewType.GetField('m_Corpulence',$any).SetValue($view,[single]0.5)
                            $game.GetType('Kingmaker.EntitySystem.EntityDataBase').GetField('<View>k__BackingField',$any).SetValue($u,$view)
                        }
                        $inputs = [object[]]@($attack,$victim,$null)
                        $minimum = $reach.GetMethod('Resolve',$any).Invoke($null,$inputs)
                        Check ([Math]::Abs($minimum-1.9144) -lt 0.0001 -and $inputs[2] -ceq 'enabled') "Crowded: production adapter returned $minimum ($($inputs[2])) for detached Medium reach"
                    } finally { $toggle.SetValue($local,$false) }
                } finally {
                    $path.SetValue($null,$originalPath,$null)
                    [IO.File]::Delete($configFile)
                    [IO.Directory]::Delete($settingsDir)
                    [IO.Directory]::Delete($fixture)
                }
            }
            Add-Type -TypeDefinition 'public static class OtherReachOwner { public static void Prefix() {} }'
            [void]$patchMethod.Invoke($installer,@($pointMethod,[Activator]::CreateInstance($hmType,@([OtherReachOwner].GetMethod('Prefix'))),$null,$null))
            Check ($null -eq $readRule.Invoke($null,@($reader))) 'Crowded: a competing target-point patch preserves the opaque native point'
        }
        finally { $installer.UnpatchAll($reachId) }
        Check (@(Owners $pointMethod).Count -eq 0) 'Crowded: detached reach patches removed'
    }
    $original = Shape @($getOriginal.Invoke($null, @($hasCover, $null))); $current = Shape @($getCurrent.Invoke($null, @($hasCover, [int]::MaxValue, $null)))
    $site = [Array]::IndexOf([string[]]$original, 'call providesCoverToFrom')
    $expected = @($original[0..$site]) + @('ldloc L10', 'ldarg.0', 'ldarg.1', 'call Contribution') + @($original[($site + 1)..($original.Count - 1)])
    Check ($site -gt 0 -and (($current -join ';') -ceq ($expected -join ';')) -and $original[$site - 4] -ceq 'ldloc L10') ('bound through the installed Harmony12, the real hasCoverFrom is its original IL with exactly `ldloc.s 10; ldarg.0; ldarg.1; call Contribution` inserted after its one providesCoverToFrom call (' + $original.Count + ' -> ' + $current.Count + ' instructions)')
    $fullOriginal = @(ShapeFull @($getOriginal.Invoke($null, @($hasCover, $null))) { param($index) if ($index -gt $site) { $index + 4 } else { $index } })
    $fullCurrent = @(ShapeFull @($getCurrent.Invoke($null, @($hasCover, [int]::MaxValue, $null))) { param($index) $index })
    $fullExpected = @($fullOriginal[0..$site]) + @('ldloc L10 {} ', 'ldarg.0  {} ', 'ldarg.1  {} ', 'call Contribution {} ') + @($fullOriginal[($site + 1)..($fullOriginal.Count - 1)])
    Check ((($fullCurrent -join "`n") -ceq ($fullExpected -join "`n")) -and @($fullOriginal | Where-Object { $_.Contains('{BeginExceptionBlock}') }).Count -eq 1 -and
        @($fullOriginal | Where-Object { $_.Contains('@') }).Count -ge 10) ('nothing else moved: every other instruction, operand, branch destination, label and exception block is the original''s (' + @($fullOriginal | Where-Object { $_.Contains('@') }).Count + ' branches compared)')
    Check ((PatchCount $hasCover 'Transpilers' $productId) -eq 1 -and (PatchCount $hasCover 'Prefixes' $productId) -eq 0 -and (PatchCount $hasCover 'Postfixes' $productId) -eq 0 -and
        @(Owners $provides).Count -eq 0 -and @(Owners $aooPrefix).Count -eq 0 -and @(Owners $acPrefix).Count -eq 0 -and @(Owners $coordinated).Count -eq 0 -and
        @(PatchedMethods | Where-Object { @((PatchInfo $_).Owners) -ccontains $productId }).Count -eq 1) 'without the trace, the product patches one method only (hasCoverFrom: one transpiler, no prefix or postfix); providesCoverToFrom, the attack-of-opportunity, armour-class and Coordinated Shot prefixes carry no patch'
    Call $compat 'Dispose'
    Check (@(Owners $hasCover).Count -eq 0 -and (Prop $compat 'Status') -ceq 'removed' -and -not (Prop $compat 'Bound') -and
        -not [bool]$compatType.GetProperty('AnyBound', $any).GetValue($null, $null) -and ((Shape @($getCurrent.Invoke($null, @($hasCover, [int]::MaxValue, $null)))) -join ';') -ceq ($original -join ';')) 'Dispose removes the rewrite: no patch, the original instructions, nothing bound'

    # ---- 3. Proper Flanking's own methods run, the rewrite unbound and then bound ---------------------------------------------------
    # This check's own redirection, at the lowest priority (it runs after the product's rewrite whenever both are applied).
    $redirect = [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcPf2Double].GetMethod('Redirect'))); $redirect.prioritiy = 0
    $sites = @()
    foreach ($method in $hasCover, $aooPrefix, $acPrefix) { $before = [KmcPf2Double]::Redirected; [void]$patchMethod.Invoke($checkHarmony, @($method, $null, $null, $redirect)); $sites += ([KmcPf2Double]::Redirected - $before) }
    Check (($sites -join ',') -ceq '11,6,15') ('only the calls into the game are redirected (hasCoverFrom ' + $sites[0] + ': positions, views, GetTargetsAround, the one-provider part and its active, providesCoverToFrom; attack-of-opportunity prefix ' + $sites[1] + ': first weapon, its blueprint, its attack type; armour-class prefix ' + $sites[2] + ': reason, its four AddBonus calls and its ten reads of Cover''s bonus values and facts; its target, initiator and attack type are the rule''s own fields)')
    function New-Unit([string]$Name) { $u = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($unitType); [KmcPf2Double]::Names[$u] = $Name; $u }
    $R = New-Unit 'Royon'; $M = New-Unit 'Horse'; $R2 = New-Unit 'rider2'; $M2 = New-Unit 'mount2'
    $W = New-Unit 'wolf'; $W2 = New-Unit 'wolf2'; $A = New-Unit 'ally'; $B = New-Unit 'ally2'; $X = New-Unit 'onFoot'; $H = New-Unit 'riderlessHorse'
    [KmcPf2Double]::IgnorePartInstance = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($coverType.GetNestedType('UnitPartIgnoreCoverFromOneUnit'))
    $pairs = [KmcPf2Double]::Pairs; $pairs.Add([object[]]@($R, $M)); $pairs.Add([object[]]@($R2, $M2))
    $melee = [Enum]::Parse($attackTypeType, 'Melee'); $ranged = [Enum]::Parse($attackTypeType, 'Ranged')
    $HIGH = 16; $LOW = 1; $PART = 24; $FULL = 30; $SIDES = 6
    # (A one-provider list is written @(,@(unit, mask)) so that PowerShell keeps it a list of one pair.)
    # Each row: who is the target and the attacker, the units around the midpoint in the order GetTargetsAround yields them with each
    # one's scripted contribution, whether the attacker ignores one provider, and Proper Flanking's answer unbound and bound.
    $rows = @(
        @{ Name = 'reaction against the rider, the Horse the only provider (High)'; T = $R; At = $W; Around = @(,@($M, $HIGH)); Ignore = $false; Unbound = 16; Bound = 0 },
        @{ Name = 'reaction against the rider, the Horse the only provider (full: High, Center, Left, Right)'; T = $R; At = $W; Around = @(,@($M, $FULL)); Ignore = $false; Unbound = 30; Bound = 0 },
        @{ Name = 'reaction against the rider, the Horse the only provider (Low only, raw mask)'; T = $R; At = $W; Around = @(,@($M, $LOW)); Ignore = $false; Unbound = 1; Bound = 0 },
        @{ Name = 'reaction against the rider, a ranged attack type, the Horse the only provider'; T = $R; At = $W; Around = @(,@($M, $HIGH)); Ignore = $false; Unbound = 16; Bound = 0; Type = 'ranged' },
        @{ Name = 'reaction against the rider, genuine third-party cover alone (partial)'; T = $R; At = $W; Around = @(,@($A, $PART)); Ignore = $false; Unbound = 24; Bound = 24 },
        @{ Name = 'reaction against the rider, the Horse (full) first, then genuine partial cover'; T = $R; At = $W; Around = @(@($M, $FULL), @($A, $PART)); Ignore = $false; Unbound = 30; Bound = 24 },
        @{ Name = 'reaction against the rider, genuine partial cover first, then the Horse (full)'; T = $R; At = $W; Around = @(@($A, $PART), @($M, $FULL)); Ignore = $false; Unbound = 30; Bound = 24 },
        @{ Name = 'reaction against the rider, two genuine providers that together are full'; T = $R; At = $W; Around = @(@($A, $PART), @($B, $SIDES)); Ignore = $false; Unbound = 30; Bound = 30 },
        @{ Name = 'reaction against the rider, the Horse (High) and two genuine providers'; T = $R; At = $W; Around = @(@($M, $HIGH), @($A, $PART), @($B, $SIDES)); Ignore = $false; Unbound = 30; Bound = 30 },
        @{ Name = 'reaction against the rider, a genuine provider Proper Flanking itself exempts (None) and the Horse'; T = $R; At = $W; Around = @(@($A, 0), @($M, $HIGH)); Ignore = $false; Unbound = 16; Bound = 0 },
        @{ Name = 'one-provider exemption: the Horse (partial) and one genuine partial provider'; T = $R; At = $W; Around = @(@($M, $PART), @($A, $PART)); Ignore = $true; Unbound = 24; Bound = 0 },
        @{ Name = 'one-provider exemption: two genuine partial providers'; T = $R; At = $W; Around = @(@($A, $PART), @($B, $PART)); Ignore = $true; Unbound = 24; Bound = 24 },
        @{ Name = 'one-provider exemption: one genuine partial provider'; T = $R; At = $W; Around = @(,@($A, $PART)); Ignore = $true; Unbound = 0; Bound = 0 },
        @{ Name = 'reaction against the Horse, the rider the only provider'; T = $M; At = $W; Around = @(,@($R, $HIGH)); Ignore = $false; Unbound = 16; Bound = 0 },
        @{ Name = 'reaction by the rider against a wolf, the Horse the only provider'; T = $W; At = $R; Around = @(,@($M, $HIGH)); Ignore = $false; Unbound = 16; Bound = 0 },
        @{ Name = 'reaction by the Horse against a wolf, the rider the only provider (partial)'; T = $W; At = $M; Around = @(,@($R, $PART)); Ignore = $false; Unbound = 24; Bound = 0 },
        @{ Name = 'the pair between two unrelated units keeps its cover'; T = $W; At = $A; Around = @(@($M, $PART), @($R, $HIGH)); Ignore = $false; Unbound = 24; Bound = 24 },
        @{ Name = 'another pair''s mount between the rider and a wolf keeps its cover'; T = $R; At = $W; Around = @(,@($M2, $PART)); Ignore = $false; Unbound = 24; Bound = 24 },
        @{ Name = 'second pair: its own partner removed, the first pair''s mount kept'; T = $R2; At = $W; Around = @(@($M2, $HIGH), @($M, $PART)); Ignore = $false; Unbound = 24; Bound = 24 },
        @{ Name = 'second pair: its own partner the only provider'; T = $R2; At = $W; Around = @(,@($M2, $HIGH)); Ignore = $false; Unbound = 16; Bound = 0 },
        @{ Name = 'unmounted control: a riderless horse beside a unit on foot keeps its cover'; T = $X; At = $W; Around = @(,@($H, $HIGH)); Ignore = $false; Unbound = 16; Bound = 16 },
        @{ Name = 'genuine full cover first: Proper Flanking returns before it asks the Horse'; T = $R; At = $W; Around = @(@($A, $FULL), @($M, $HIGH)); Ignore = $false; Unbound = 30; Bound = 30 },
        @{ Name = 'adjacent wolf survives the shot that killed another (dead units are not around): the Horse the only provider'; T = $R; At = $W; Around = @(,@($M, $HIGH)); Ignore = $false; Unbound = 16; Bound = 0 }
    )
    function Invoke-Cover($Row) {
        [KmcPf2Double]::Reset()
        foreach ($entry in $Row.Around) { [KmcPf2Double]::Around.Add($entry[0]); [KmcPf2Double]::Masks[$entry[0]] = [int]$entry[1] }
        [KmcPf2Double]::IgnoreOne = $Row.Ignore
        $type = if ($Row.ContainsKey('Type') -and $Row.Type -ceq 'ranged') { $ranged } else { $melee }
        $mask = [int]$hasCover.Invoke($null, @($Row.T, $Row.At, $type, $null))
        @{ Mask = $mask; Asked = ([KmcPf2Double]::ProviderCalls -join ',') }
    }
    $unitState = $game.GetType('Kingmaker.Controllers.Combat.UnitCombatState', $true)
    function Invoke-Reaction($Row) {
        [KmcPf2Double]::Reset()
        foreach ($entry in $Row.Around) { [KmcPf2Double]::Around.Add($entry[0]); [KmcPf2Double]::Masks[$entry[0]] = [int]$entry[1] }
        $state = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($unitState)
        $unitState.GetField('Unit', $any).SetValue($state, $Row.At)
        # The reacting unit's weapon attack type is the row's (ranged or melee); Proper Flanking passes it on to hasCoverFrom.
        [KmcPf2Double]::WeaponAttackType = $(if ($Row.ContainsKey('Type') -and $Row.Type -ceq 'ranged') { $ranged } else { $melee })
        $arguments = @($state, $Row.T, $true)
        $runsNative = [bool]$aooPrefix.Invoke($null, $arguments)
        @{ RunsNative = $runsNative; Result = [bool]$arguments[2]; AttackType = [string][KmcPf2Double]::LastAttackType }
    }
    $acType = $game.GetType('Kingmaker.RuleSystem.Rules.RuleCalculateAC', $true)
    function Invoke-ArmourClass($Row) {
        [KmcPf2Double]::Reset()
        foreach ($entry in $Row.Around) { [KmcPf2Double]::Around.Add($entry[0]); [KmcPf2Double]::Masks[$entry[0]] = [int]$entry[1] }
        $rule = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($acType)
        $game.GetType('Kingmaker.RuleSystem.RulebookTargetEvent', $true).GetField('Target', $any).SetValue($rule, $Row.T)
        $game.GetType('Kingmaker.RuleSystem.RulebookEvent', $true).GetField('Initiator', $any).SetValue($rule, $Row.At)
        $acType.GetField('AttackType', $any).SetValue($rule, $(if ($Row.ContainsKey('Type') -and $Row.Type -ceq 'ranged') { $ranged } else { $melee }))
        $runsNative = [bool]$acPrefix.Invoke($null, @($rule, $null))
        @{ RunsNative = $runsNative; Bonus = [KmcPf2Double]::AcBonus }
    }
    $reactionRows = @($rows | Where-Object { -not $_.Ignore })
    $acRows = @(
        @{ Name = 'attack on the rider, the Horse full and alone'; T = $R; At = $W; Around = @(,@($M, $FULL)); Unbound = 4; Bound = 0 },
        @{ Name = 'attack on the rider, the Horse full and a genuine partial provider'; T = $R; At = $W; Around = @(@($M, $FULL), @($A, $PART)); Unbound = 4; Bound = 2 },
        @{ Name = 'attack on the rider, genuine partial cover alone'; T = $R; At = $W; Around = @(,@($A, $PART)); Unbound = 2; Bound = 2 },
        @{ Name = 'the rider''s arrow at a wolf, the Horse full and alone'; T = $W; At = $R; Around = @(,@($M, $FULL)); Unbound = 4; Bound = 0; Type = 'ranged' },
        @{ Name = 'attack on the rider, the Horse High only (no armour-class cover either way)'; T = $R; At = $W; Around = @(,@($M, $HIGH)); Unbound = 0; Bound = 0 },
        @{ Name = 'attack on the Horse, the rider partial and alone'; T = $M; At = $W; Around = @(,@($R, $PART)); Unbound = 2; Bound = 0 }
    )
    $unbound = @{}; $unboundReaction = @{}; $unboundAc = @{}
    foreach ($row in $rows) { $unbound[$row.Name] = Invoke-Cover $row }
    foreach ($row in $reactionRows) { $unboundReaction[$row.Name] = Invoke-Reaction $row }
    foreach ($row in $acRows) { $unboundAc[$row.Name] = Invoke-ArmourClass $row }
    $log = New-Object 'System.Collections.Generic.List[string]'
    $compat = New-Compatibility $samePair $log $null $productId
    Call $compat 'Start'
    Check ((Prop $compat 'Bound') -and (PatchCount $hasCover 'Transpilers' $productId) -eq 1) 'bound again after removal (a disable and re-enable), beside this check''s redirection of the game calls'
    foreach ($row in $rows) {
        $before = $unbound[$row.Name]; $after = Invoke-Cover $row
        Check ($before.Mask -eq $row.Unbound -and $after.Mask -eq $row.Bound) ('hasCoverFrom, ' + $row.Name + ': unbound ' + $before.Mask + ' (asked ' + $before.Asked + '), bound ' + $after.Mask + ' (asked ' + $after.Asked + ')')
    }
    Check (((Invoke-Cover $rows[5]).Asked) -ceq 'Horse,ally' -and $unbound[$rows[5].Name].Asked -ceq 'Horse') 'the partner is still asked by Proper Flanking exactly once, in its own order; only its contribution is removed (unbound, its full cover returned early before the genuine provider was asked; bound, the genuine provider decides)'
    foreach ($row in $reactionRows) {
        $before = $unboundReaction[$row.Name]; $after = Invoke-Reaction $row
        $expectBefore = $row.Unbound -eq 0; $expectAfter = $row.Bound -eq 0
        $expectType = if ($row.ContainsKey('Type') -and $row.Type -ceq 'ranged') { 'Ranged' } else { 'Melee' }
        Check ($before.AttackType -ceq $expectType -and $after.AttackType -ceq $expectType -and $before.RunsNative -eq $expectBefore -and $after.RunsNative -eq $expectAfter -and ($before.RunsNative -or -not $before.Result) -and ($after.RunsNative -or -not $after.Result)) ('attack-of-opportunity prefix, ' + $row.Name + ': unbound ' + $(if ($before.RunsNative) { 'native asked' } else { 'refused' }) + ', bound ' + $(if ($after.RunsNative) { 'native asked' } else { 'refused' }))
    }
    foreach ($row in $acRows) {
        $before = $unboundAc[$row.Name]; $after = Invoke-ArmourClass $row
        Check ($before.Bonus -eq $row.Unbound -and $after.Bonus -eq $row.Bound -and $before.RunsNative -and $after.RunsNative) ('armour-class prefix, ' + $row.Name + ': unbound +' + $before.Bonus + ', bound +' + $after.Bonus)
    }
    # The pair is read when Proper Flanking asks: a dismount gives the partner its cover back, a remount removes it again.
    $live = $rows[0]
    $mounted = (Invoke-Cover $live).Mask; [void]$pairs.RemoveAt(0); $dismounted = (Invoke-Cover $live).Mask; $pairs.Insert(0, [object[]]@($R, $M)); $remounted = (Invoke-Cover $live).Mask
    Check ($mounted -eq 0 -and $dismounted -eq 16 -and $remounted -eq 0) ('the pair is read at each question: mounted ' + $mounted + ', after a dismount ' + $dismounted + ', after a remount ' + $remounted)
    Check ([long](Prop $compat 'ExcludedContributions') -gt 0 -and [long](Prop $compat 'Faults') -eq 0) ('removed contributions counted (' + (Prop $compat 'ExcludedContributions') + '), no fault')
    Call $compat 'Dispose'
    Check ((Invoke-Cover $live).Mask -eq 16 -and (PatchCount $hasCover 'Transpilers' $productId) -eq 0) 'after removal Proper Flanking''s own answer is back (the Horse counts again)'

    # ---- 4. the diagnostic trace ---------------------------------------------------------------------------------------------------
    $traceLines = New-Object 'System.Collections.Generic.List[string]'
    $roleOf = [Delegate]::CreateDelegate([Func[object, object]].GetGenericTypeDefinition().MakeGenericType($unitType, [string]), [KmcPf2Double].GetMethod('Role'))
    $partnerOf = [Delegate]::CreateDelegate([Func[object, object]].GetGenericTypeDefinition().MakeGenericType($unitType, $unitType), [KmcPf2Double].GetMethod('Partner'))
    $trace = $traceType.GetConstructors([Reflection.BindingFlags]'Instance,NonPublic')[0].Invoke(@($roleOf, $partnerOf, [Action[string]]{ param($m) $traceLines.Add($m) }, [Func[int]]{ 7 }, [Func[bool]]{ $true }, [Func[bool]]{ $true }, 'kmc.check.pf2-cover.trace'))
    $compat = New-Compatibility $samePair $log $trace $productId
    Call $compat 'Start'
    Check ((Prop $compat 'Bound') -and (PatchCount $hasCover 'Transpilers' $productId) -eq 1 -and (PatchCount $hasCover 'Prefixes' $productId) -eq 1 -and (PatchCount $hasCover 'Postfixes' $productId) -eq 1 -and
        (PatchCount $aooPrefix 'Prefixes' $productId) -eq 1 -and (PatchCount $aooPrefix 'Postfixes' $productId) -eq 1 -and @(Owners $coordinated).Count -eq 0 -and
        -not ($log[$log.Count - 1]).Contains('not observed')) 'with the trace, the same rewrite plus an observing prefix and postfix on hasCoverFrom (the postfix takes the answer as object) and on Proper Flanking''s own reaction prefix (its decision, by position and return value); the installed Harmony accepts them; Coordinated Shot untouched'
    # An earlier transpiler of another owner that hides the site: Bound follows Harmony's rebuild, and comes back when that owner leaves.
    $hider = $hiType.GetMethod('Create').Invoke($null, @('kmc.check.pf2-cover.hider'))
    $hide = [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcPf2Double].GetMethod('HideSite'))); $hide.prioritiy = 800
    [void]$patchMethod.Invoke($hider, @($hasCover, $null, $null, $hide))
    $hidden = Invoke-Cover $rows[0]; $boundHidden = [bool](Prop $compat 'Bound'); $statusHidden = [string](Prop $compat 'Status'); $anyHidden = [bool]$compatType.GetProperty('AnyBound', $any).GetValue($null, $null)
    [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($hider, @('kmc.check.pf2-cover.hider'))
    $back = Invoke-Cover $rows[0]
    Check ($hidden.Mask -eq 16 -and -not $boundHidden -and -not $anyHidden -and [bool]$compatType.GetProperty('AnyBound', $any).GetValue($null, $null) -and $statusHidden.StartsWith('the rewrite was lost when the method was patched again: 0 calls of providesCoverToFrom') -and
        $back.Mask -eq 0 -and (Prop $compat 'Bound') -and (Prop $compat 'Status') -ceq 'bound' -and @($log | Where-Object { $_.Contains('the rewrite is applied again') }).Count -eq 1) ('another owner''s earlier transpiler hides the call site: reported lost (' + $statusHidden + '), Proper Flanking''s own answer returns (' + $hidden.Mask + '); that owner removed: bound again and the partner removed again (' + $back.Mask + ')')
    # Another owner patching the method after the binding makes Harmony rebuild it with every transpiler: the rewrite is applied again.
    if (-not ('KmcPf2LaterOwner' -as [type])) { Add-Type -TypeDefinition 'public static class KmcPf2LaterOwner { public static int Calls; public static void Prefix() { Calls++; } }' }
    $laterOwner = $hiType.GetMethod('Create').Invoke($null, @('kmc.check.pf2-cover.later-owner'))
    [void]$patchMethod.Invoke($laterOwner, @($hasCover, [Activator]::CreateInstance($hmType, @([Reflection.MethodInfo][KmcPf2LaterOwner].GetMethod('Prefix'))), $null, $null))
    $rebuilt = Invoke-Cover $rows[0]
    Check ($rebuilt.Mask -eq 0 -and [KmcPf2LaterOwner]::Calls -eq 1 -and (Prop $compat 'Bound') -and (Prop $compat 'Status') -ceq 'bound') 'another owner''s later patch of hasCoverFrom (Harmony rebuilds the method with every transpiler): the rewrite is applied again, still bound, the partner still removed'
    [void]$hiType.GetMethod('UnpatchAll', [Type[]]@([string])).Invoke($laterOwner, @('kmc.check.pf2-cover.later-owner'))
    $traced = 0
    foreach ($row in $rows) {
        $count = $traceLines.Count; $after = Invoke-Cover $row
        # A line is due when a provider Proper Flanking actually asked was the target's or the attacker's partner and contributed something.
        $asked = @($after.Asked -split ',')
        $due = @($row.Around | Where-Object { $asked -ccontains [KmcPf2Double]::NameOf($_[0]) -and [int]$_[1] -ne 0 -and ([KmcPf2Double]::SamePair($_[0], $row.T) -or [KmcPf2Double]::SamePair($_[0], $row.At)) }).Count -gt 0
        $written = $traceLines.Count - $count
        Check ($after.Mask -eq $row.Bound -and $written -eq $(if ($due) { 1 } else { 0 })) ('trace on, hasCoverFrom, ' + $row.Name + ': bound ' + $after.Mask + ' as without the trace; ' + $written + ' trace line(s)')
        $traced += $written
    }
    $partnerLine = @($traceLines | Where-Object { $_.StartsWith('Mounted reaction trace: cover (armour class or other check): ') -and $_.Contains('[mount] (partner of ') -and $_.Contains('[rider]): High]') -and $_.Contains('properFlankingCover=None (armour-class reading none)') -and $_.Contains('mode=turn-based') })
    Check ($traced -ge 10 -and $partnerLine.Count -ge 1) ('the trace''s line names the partner, its removed contribution and the answer that remains (' + $traced + ' lines; e.g. ' + $partnerLine[0] + ')')
    # The trace's request lines: its request observers, called as its installed prefix and postfix call them, around Proper Flanking's
    # REAL reaction prefix (observed by the binding: its hasCoverFrom answer and its decision belong to that request). This check
    # cannot run native's request: whether native accepts once Proper Flanking lets it run is scripted ($NativeAccepts).
    $traceFlags = [Reflection.BindingFlags]'Instance,NonPublic'
    function TraceCall([string]$Name, [object[]]$Arguments) { [void]$traceType.GetMethod($Name, $traceFlags).Invoke($trace, $Arguments) }
    function New-State($Attacker) { $state = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($unitState); $unitState.GetField('Unit', $any).SetValue($state, $Attacker); $state }
    function Invoke-Request($Attacker, $Target, $Around, [bool]$NativeAccepts = $true, [bool]$Guard = $false, [bool]$Simulate = $false, $ArmourClassFirst = $null) {
        $count = $traceLines.Count; $state = New-State $Attacker
        TraceCall 'RequestStarting' @($state, $Target, $Simulate)
        # An armour-class question about the same two units asked while the request is open (not inside Proper Flanking's decision).
        if ($null -ne $ArmourClassFirst) { [void](Invoke-Cover @{ T = $Target; At = $Attacker; Around = $ArmourClassFirst; Ignore = $false }) }
        $runsNative = $true
        if ($Guard) { TraceCall 'RequestRefusedByMountedCombat' @($state, $Target); $runsNative = $false }
        elseif ($null -ne $Around) {
            [KmcPf2Double]::Reset()
            foreach ($entry in $Around) { [KmcPf2Double]::Around.Add($entry[0]); [KmcPf2Double]::Masks[$entry[0]] = [int]$entry[1] }
            $runsNative = [bool]$aooPrefix.Invoke($null, @($state, $Target, $true))
        }
        TraceCall 'RequestReturned' @($state, $Target, $Simulate, ($runsNative -and $NativeAccepts))
        @($traceLines | Select-Object -Skip $count)
    }
    $line = @(Invoke-Request $W $R @(,@($M, $HIGH)))
    Check ($line.Count -eq 1 -and $line[0].Contains('request #') -and $line[0].Contains('target=<unnamed>#?[rider]') -and $line[0].Contains('properFlankingCover=None;') -and
        $line[0].Contains('partnerCoverRemoved=[<unnamed>#?[mount] (partner of <unnamed>#?[rider]): High]; properFlankingDecision=allowed;') -and $line[0].Contains('answer=accepted; refusedBy=-')) ('trace request line, Proper Flanking''s real prefix, the Horse the only provider, native accepts: ' + ($line -join ''))
    $line = @(Invoke-Request $W $R @(,@($A, $PART)))
    Check ($line.Count -eq 1 -and $line[0].Contains('properFlankingCover=High|Center;') -and $line[0].Contains('partnerCoverRemoved=[]; properFlankingDecision=refused;') -and $line[0].Contains('answer=refused; refusedBy=proper-flanking-cover')) ('trace request line, genuine cover: Proper Flanking''s prefix refused: ' + ($line -join ''))
    $line = @(Invoke-Request $W $R $null $true $true)
    Check ($line.Count -eq 1 -and $line[0].Contains('properFlankingCover=not-observed') -and $line[0].Contains('properFlankingDecision=not-observed') -and $line[0].Contains('refusedBy=mounted-combat-guard')) ('trace request line, Mounted Combat''s own stock guard refused: ' + ($line -join ''))
    $line = @(Invoke-Request $W $R @(,@($M, $HIGH)) $false)
    Check ($line.Count -eq 1 -and $line[0].Contains('properFlankingCover=None;') -and $line[0].Contains('properFlankingDecision=allowed') -and $line[0].Contains('refusedBy=native-eligibility-or-another-patch')) ('trace request line, Proper Flanking let native run and native refused: ' + ($line -join ''))
    $line = @(Invoke-Request $W $R @(,@($M, $HIGH)) $true $false $false @(,@($A, $HIGH)))
    Check ($line.Count -eq 1 -and $line[0].Contains('properFlankingCover=None;') -and $line[0].Contains('properFlankingDecision=allowed') -and $line[0].Contains('answer=accepted')) ('an armour-class answer (High from a genuine provider) for the same units asked while the request is open is not taken for the decision''s: ' + ($line -join ''))
    $simulated = @(Invoke-Request $W $R @(,@($M, $HIGH)) $true $false $true)
    $unrelated = @(Invoke-Request $A $W @(,@($M, $PART)))
    Check ($simulated.Count -eq 0 -and $unrelated.Count -eq 0) 'no line for a simulated request (its decision''s cover answer is not written either), or for one with no mounted pair member on either side'
    # A preview of the same request nested inside it (genuine cover, refused) does not lend the real request its answer; and
    # Mounted Combat's guard refusing after Proper Flanking allowed is reported as the guard's refusal.
    function Invoke-Decision($State, $Target, $Around) {
        [KmcPf2Double]::Reset()
        foreach ($entry in $Around) { [KmcPf2Double]::Around.Add($entry[0]); [KmcPf2Double]::Masks[$entry[0]] = [int]$entry[1] }
        [bool]$aooPrefix.Invoke($null, @($State, $Target, $true))
    }
    $count = $traceLines.Count; $state = New-State $W
    TraceCall 'RequestStarting' @($state, $R, $false)
    TraceCall 'RequestStarting' @($state, $R, $true); [void](Invoke-Decision $state $R @(,@($A, $PART))); TraceCall 'RequestReturned' @($state, $R, $true, $false)
    $allowed = Invoke-Decision $state $R @(,@($M, $HIGH))
    TraceCall 'RequestReturned' @($state, $R, $false, $allowed)
    $line = @($traceLines | Select-Object -Skip $count)
    Check ($line.Count -eq 1 -and $line[0].Contains('properFlankingCover=None;') -and $line[0].Contains('properFlankingDecision=allowed') -and $line[0].Contains('answer=accepted')) ('a nested preview with genuine cover does not supply the real request''s answer: ' + ($line -join ''))
    $count = $traceLines.Count; $state = New-State $W
    TraceCall 'RequestStarting' @($state, $R, $false)
    [void](Invoke-Decision $state $R @(,@($M, $HIGH))); TraceCall 'RequestRefusedByMountedCombat' @($state, $R)
    TraceCall 'RequestReturned' @($state, $R, $false, $false)
    $line = @($traceLines | Select-Object -Skip $count)
    Check ($line.Count -eq 1 -and $line[0].Contains('properFlankingDecision=allowed') -and $line[0].Contains('refusedBy=mounted-combat-guard')) ('Proper Flanking allowed, then Mounted Combat''s guard refused: ' + ($line -join ''))
    Call $compat 'Dispose'
    # Installed on the real native methods: the request observer first and last around everything else, the roll observer last.
    $traceLines.Clear()
    TraceCall 'Install' @()
    $requestMethod = $unitState.GetMethod('AttackOfOpportunity', [Type[]]@($unitType, [bool]))
    $rollMethod = $game.GetType('Kingmaker.Controllers.Combat.UnitCombatEngagementController', $true).GetMethod('OnEventDidTrigger', [Type[]]@($game.GetType('Kingmaker.RuleSystem.Rules.RuleAttackRoll', $true)))
    $attackMethod = $game.GetType('Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon', $true).GetMethod('OnTrigger', [Type[]]@($game.GetType('Kingmaker.RuleSystem.RulebookEventContext', $true)))
    $requestInfo = PatchInfo $requestMethod; $rollInfo = PatchInfo $rollMethod; $attackInfo = PatchInfo $attackMethod
    Check ($null -ne $requestInfo -and @($requestInfo.Prefixes | Where-Object { $_.owner -ceq 'kmc.check.pf2-cover.trace' -and $_.priority -eq 800 }).Count -eq 1 -and
        @($requestInfo.Postfixes | Where-Object { $_.owner -ceq 'kmc.check.pf2-cover.trace' -and $_.priority -eq 0 }).Count -eq 1 -and
        @($rollInfo.Postfixes | Where-Object { $_.owner -ceq 'kmc.check.pf2-cover.trace' }).Count -eq 1 -and @($attackInfo.Postfixes | Where-Object { $_.owner -ceq 'kmc.check.pf2-cover.trace' }).Count -eq 1 -and $traceLines.Count -eq 1 -and $traceLines[0].StartsWith('Mounted reaction trace: on (at most 400 lines')) 'the trace installs on the real UnitCombatState.AttackOfOpportunity (prefix at priority First, postfix at Last) on the real ranged roll handler and on RuleAttackWithWeapon.OnTrigger (postfixes), through the installed Harmony12, with no EventBus subscription, and says once that it is on'
    $written = [int](Prop $trace 'Lines'); $notice = 'Mounted reaction trace: 400 lines written; nothing more is written this session.'
    for ($index = 0; $index -lt 410; $index++) { TraceCall 'Write' @('line ' + $index) }
    Check ([int](Prop $trace 'Lines') -eq 400 -and @($traceLines | Where-Object { $_ -ceq $notice }).Count -eq 1 -and $traceLines[$traceLines.Count - 1] -ceq $notice -and
        $traceLines[$traceLines.Count - 2] -ceq ('Mounted reaction trace: line ' + (400 - $written - 1))) ('the trace stops at 400 lines a session (' + $written + ' written before this; then ' + (400 - $written) + ' more) and says so once')
    Call $trace 'Dispose'
    foreach ($method in $hasCover, $aooPrefix, $acPrefix) { [void]$hiType.GetMethod('Unpatch', [Type[]]@([Reflection.MethodBase], [Reflection.MethodInfo])).Invoke($checkHarmony, @($method, [KmcPf2Double].GetMethod('Redirect'))) }
    Check (@(Owners $hasCover).Count -eq 0 -and @(Owners $aooPrefix).Count -eq 0 -and @(Owners $acPrefix).Count -eq 0 -and @(Owners $requestMethod).Count -eq 0 -and @(Owners $rollMethod).Count -eq 0 -and @(Owners $attackMethod).Count -eq 0) 'every patch this check applied, and the trace''s, was removed again'
}

# ---- 5. load situations, each in its own process ------------------------------------------------------------------------------------
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('kmc-pf2-cover-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($scratch)
try {
    function Invoke-ChildCheck([string]$Mode, [string]$FakePath = '', [string]$FakePath2 = '') {
        $arguments = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $PSCommandPath, '-Configuration', $Configuration, '-Child', $Mode)
        if ($FakePath) { $arguments += @('-Fake', $FakePath) }
        if ($FakePath2) { $arguments += @('-Fake2', $FakePath2) }
        $output = & powershell.exe @arguments 2>&1
        $result = @{ exit = $LASTEXITCODE }
        foreach ($line in $output) { $text = [string]$line; if ($text.StartsWith('RESULT ')) { $pair = $text.Substring(7); $at = $pair.IndexOf('='); $result[$pair.Substring(0, $at)] = $pair.Substring($at + 1) } }
        if ($result.exit -ne 0 -or -not $result.ContainsKey('done')) { throw ('child ' + $Mode + ' failed: ' + ($output -join [Environment]::NewLine)) }
        $result
    }
    $absent = Invoke-ChildCheck 'absent'
    Check ($absent.pf2Loaded -eq '0' -and $absent.bound -eq 'False' -and $absent.status -ceq 'waiting: Proper Flanking 2 is not loaded' -and $absent.productMethods -eq '0' -and $absent.log -eq '0') ('Proper Flanking absent: nothing bound, nothing patched, nothing logged, after a start and three polls (status ' + $absent.status + ')')
    $fakeRefs = @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'))
    # Stand-ins named ProperFlanking20, each differing from the installed contract in one way. $callers holds the classes that call
    # hasCoverFrom (the installed two by default), $flags the cover flags (the installed values by default).
    function New-Fake([string]$Name, [string]$Body, [string]$Arguments = 't, a, AttackType.Melee, null', [string]$Callers = '', [string]$Flags = 'None = 0, Low = 1, Left = 2, Right = 4, Center = 8, High = 16, Full = 14, NoCover = 17') {
        $dir = Join-Path $scratch $Name; [void][IO.Directory]::CreateDirectory($dir); $path = Join-Path $dir 'ProperFlanking20.dll'
        $caller = { param($type) 'public static class ' + $type + ' { public static Cover.CoverType Prefix(UnitEntityData t, UnitEntityData a) { return Cover.hasCoverFrom(' + $Arguments + '); } } ' }
        $source = 'using Kingmaker.EntitySystem.Entities; using Kingmaker.Items; using Kingmaker.RuleSystem; namespace ProperFlanking20 { ' +
            (& $caller 'UnitCombatState__AttackOfOpportunity__Patch') + (& $caller 'RuleCalculateAC__OnTrigger__CoverFix') + $(if ($Callers) { & $caller $Callers } else { '' }) +
            'public static class Cover { [System.Flags] public enum CoverType { ' + $Flags + ' } ' + $Body +
            ' internal static CoverType providesCoverToFrom(UnitEntityData cover, UnitEntityData unit, UnitEntityData attacker, AttackType attack_type) { return CoverType.High; } } }'
        Add-Type -TypeDefinition $source -ReferencedAssemblies $fakeRefs -OutputAssembly $path -OutputType Library
        $path
    }
    $fourParameters = 'internal static CoverType hasCoverFrom(UnitEntityData unit, UnitEntityData attacker, AttackType attack_type, ItemEntityWeapon weapon) { return providesCoverToFrom(attacker, unit, attacker, attack_type); }'
    $fakeCall = New-Fake 'call' 'internal static CoverType hasCoverFrom(UnitEntityData unit, UnitEntityData attacker, AttackType attack_type, ItemEntityWeapon weapon) { return unit == attacker ? CoverType.None : CoverType.High; }'
    $fakeParam = New-Fake 'parameters' 'internal static CoverType hasCoverFrom(UnitEntityData unit, UnitEntityData attacker, AttackType attack_type) { return providesCoverToFrom(attacker, unit, attacker, attack_type); }' 't, a, AttackType.Melee'
    $fakeCallers = New-Fake 'callers' $fourParameters 't, a, AttackType.Melee, null' 'CoordinatedShotAttcakBonus_OnEventAboutToTrigger_Patch'
    $fakeFlags = New-Fake 'flags' $fourParameters 't, a, AttackType.Melee, null' '' 'None = 0, Low = 1, Left = 2, Right = 4, Center = 8, High = 32, Full = 14, NoCover = 33'
    $expectedRefusals = [ordered]@{
        'hasCoverFrom without a providesCoverToFrom call: refused after Harmony applied the identity, the patch removed' = @($fakeCall, '): 0 calls of providesCoverToFrom (one expected)')
        'hasCoverFrom with other parameters: refused before any patch' = @($fakeParam, '): unexpected parameters')
        'a third caller of hasCoverFrom (Coordinated Shot would see the changed answers): refused before any patch' = @($fakeCallers, '): hasCoverFrom is called by [CoordinatedShotAttcakBonus_OnEventAboutToTrigger_Patch.Prefix, RuleCalculateAC__OnTrigger__CoverFix.Prefix, UnitCombatState__AttackOfOpportunity__Patch.Prefix], not exactly [RuleCalculateAC__OnTrigger__CoverFix.Prefix, UnitCombatState__AttackOfOpportunity__Patch.Prefix]')
        'other cover flag values: refused before any patch' = @($fakeFlags, '): the cover flags are not Center=8,Full=14,High=16,Left=2,Low=1,NoCover=17,None=0,Right=4 returned by both methods')
    }
    foreach ($entry in $expectedRefusals.GetEnumerator()) {
        $refused = Invoke-ChildCheck 'incompatible' $entry.Value[0]
        Check ($refused.bound -eq 'False' -and $refused.status.StartsWith('incompatible Proper Flanking (ProperFlanking20 0.0.0.0, mvid ') -and $refused.status.EndsWith($entry.Value[1]) -and $refused.owners -eq '0' -and
            $refused.productMethods -eq '0' -and $refused.warnings -eq '1' -and $refused.warning.Contains('Proper Flanking keeps its own cover rules')) ('an incompatible Proper Flanking, ' + $entry.Key + '; one warning; the product goes on (' + $refused.status + ')')
    }
    $ambiguous = Invoke-ChildCheck 'ambiguous' $fakeCall $fakeParam
    Check ($ambiguous.pf2Loaded -eq '2' -and $ambiguous.bound -eq 'False' -and $ambiguous.status -ceq 'ambiguous: 2 assemblies named ProperFlanking20 are loaded' -and $ambiguous.productMethods -eq '0') ('two assemblies named ProperFlanking20: refused as ambiguous, nothing patched')
    if ($haveInstalled) {
        $late = Invoke-ChildCheck 'ambiguous-after-bind' $fakeCall
        Check ($late.boundFirst -eq 'True' -and $late.boundBeforePoll -eq 'True' -and $late.bound -eq 'False' -and $late.status -ceq 'ambiguous: 2 assemblies named ProperFlanking20 are loaded' -and
            $late.owners -eq '0' -and $late.productMethods -eq '0') 'a second assembly named ProperFlanking20 loaded after the binding: at the next poll the binding is removed as ambiguous, nothing left patched'
    }
    if ($haveInstalled) {
        $order = Invoke-ChildCheck 'kmc-first'
        Check ($order.boundBeforeLoad -eq 'False' -and $order.statusBeforeLoad.StartsWith('waiting') -and $order.boundAfterLoadBeforePoll -eq 'False' -and $order.boundAfterPoll -eq 'True' -and
            $order.statusAfterPoll -ceq 'bound' -and $order.transpilersAfterPoll -eq '1' -and $order.productMethods -eq '1') 'load order: the product first, then Proper Flanking: the load is noted by the AssemblyLoad event, bound at the next poll (not inside the loader), one transpiler on the real hasCoverFrom'
        Check ($order.ownersAfterDispose -eq '0' -and $order.statusAfterDispose -ceq 'removed' -and $order.reboundAtStart -eq 'True' -and $order.transpilersRebound -eq '1' -and
            $order.ownersAtEnd -eq '0' -and $order.warnings -eq '0' -and $order.infos -eq '2') 'then removed (an unload) and bound again at the next start (a re-enable), and removed: no warning, one line per binding'
    }
}
finally {
    Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host ('Proper Flanking cover compatibility PASS=' + $script:passed + ' FAIL=0')
