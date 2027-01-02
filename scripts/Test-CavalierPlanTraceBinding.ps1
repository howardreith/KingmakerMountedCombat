param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$ProductDll)
# The plan trace hooks four native methods for opportunity attacks. The installed Call of the Wild and Proper Flanking 2 rewrite two of them.
# Their own transpilers run here on the installed game's methods, in the game's order, before the trace is built. Offline: no game, no save.
$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$layout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data\Managed'; $mods = Join-Path $layout.kingmakerInstallDir 'Mods'
if (-not $ProductDll) { $ProductDll = Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll') }
$script:pass = 0; $script:fail = 0
function Check([bool]$Value, [string]$Label) { if ($Value) { $script:pass++; Write-Output "PASS $Label" } else { $script:fail++; Write-Output "FAIL $Label" } }
$script:resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
    $short = ($eventArgs.Name -split ',')[0]
    if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1
    if ($loaded) { return $loaded }
    $script:resolving[$short] = $true
    try {
        foreach ($dir in $managed, (Join-Path $managed 'UnityModManager'), (Join-Path $mods 'CallOfTheWild')) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFrom($path) } }
        return $null
    } finally { $script:resolving.Remove($short) } })
$game = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll')); $h12 = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityModManager\0Harmony12.dll'))
$kmc = [Reflection.Assembly]::LoadFile([IO.Path]::GetFullPath($ProductDll)); $any = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
Add-Type -ReferencedAssemblies (Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'Assembly-CSharp-firstpass.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityModManager\0Harmony12.dll'), 'System.Core.dll' -TypeDefinition @'
using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Reflection.Emit;
using Harmony12; using Kingmaker.EntitySystem.Entities; using Kingmaker.RuleSystem; using Kingmaker.RuleSystem.Rules; using Kingmaker.UnitLogic.Commands.Base;
public static class KmcTraceBinding {
    const BindingFlags F = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static int Die(int rolls, DiceType dice) { return 1; }
    static RuleAttackWithWeapon Extra(RuleAttackWithWeapon rule) { return rule; }
    static bool Other(RuleAttackWithWeapon rule) { return true; }
    // A second call of the same shape, and a call of another shape in native's place.
    public static IEnumerable<CodeInstruction> Twice(IEnumerable<CodeInstruction> code) { return Edit(code, true); }
    public static IEnumerable<CodeInstruction> Changed(IEnumerable<CodeInstruction> code) { return Edit(code, false); }
    static IEnumerable<CodeInstruction> Edit(IEnumerable<CodeInstruction> code, bool twice) {
        foreach (var line in code) {
            var call = line.operand as MethodInfo;
            if (call != null && call.ReturnType == typeof(RuleAttackWithWeapon)) {
                if (twice) yield return new CodeInstruction(OpCodes.Call, typeof(KmcTraceBinding).GetMethod("Extra", F));
                else { line.opcode = OpCodes.Call; line.operand = typeof(KmcTraceBinding).GetMethod("Other", F); }
            }
            yield return line;
        }
    }
    // Builds the trace as the plan does and takes it down again. Returns what refused it.
    public static string Bind(Assembly product) {
        var type = product.GetType("KingmakerMountedCombat.Diagnostics.CavalierPlanTrace", true); object trace = null;
        try {
            trace = Activator.CreateInstance(type, F, null, new object[] { typeof(KmcTraceBinding).GetMethod("Die", F), (Func<UnitEntityData, string>)(u => null), (Func<int>)(() => 1), (Func<bool>)(() => true),
                new UnitEntityData[0], (Func<RuleAttackWithWeapon, UnitCommand>)(a => null) }, null);
            return "";
        } catch (TargetInvocationException error) { return error.InnerException.Message; }
        finally { if (trace != null) ((IDisposable)trace).Dispose(); }
    }
}
'@
$method = @{
    Reaction = $game.GetType('Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity', $true).GetMethod('OnAction', $any)
    Opportunity = $game.GetType('Kingmaker.Controllers.Combat.UnitCombatState', $true).GetMethod('AttackOfOpportunity', $any)
    Tick = $game.GetType('Kingmaker.Controllers.Combat.UnitCombatEngagementController', $true).GetMethod('Tick', $any)
}
$create = $h12.GetType('Harmony12.HarmonyInstance', $true); $hook = $h12.GetType('Harmony12.HarmonyMethod', $true)
$patch = @($create.GetMethods() | Where-Object { $_.Name -ceq 'Patch' -and $_.GetParameters().Count -eq 4 })[0]
# Applies transpilers under a throwaway owner, builds the trace over them and takes everything back.
function Over([object[]]$Rewrites) {
    $id = 'kmc.check.trace-binding.' + [Guid]::NewGuid().ToString('N'); $harmony = $create.GetMethod('Create').Invoke($null, @($id))
    try {
        foreach ($rewrite in $Rewrites) { [void]$patch.Invoke($harmony, @($method[$rewrite[0]], $null, $null, [Activator]::CreateInstance($hook, @($rewrite[1])))) }
        return [KmcTraceBinding]::Bind($kmc)
    } finally { [void]$create.GetMethod('UnpatchAll').Invoke($harmony, @($id)) }
}
$own = [KmcTraceBinding]
$why = Over @(); Check ($why -ceq '') "the trace binds the game's own four methods$(if ($why) { ": $why" })"
$changed = 'The native forced opportunity path changed: {0} sites in UnitAttackOfOpportunity.OnAction.'
Check ((Over @(, @('Reaction', $own.GetMethod('Changed')))) -ceq ($changed -f 0)) 'a call of another shape in the place of the native trigger is refused'
Check ((Over @(, @('Reaction', $own.GetMethod('Twice')))) -ceq ($changed -f 2)) 'two calls that could trigger the attack are refused'
$tick = $kmc.GetType('KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods', $true).GetMethod('ProvocationTickTranspiler', $any)
$why = Over @(, @('Tick', $tick)); Check ($why -ceq '') "the trace binds over the product's own engagement tick$(if ($why) { ": $why" })"
$status = [string]$kmc.GetType('KingmakerMountedCombat.Integration.MountedRangedProvocationSeam', $true).GetProperty('TickSitesStatus', $any).GetValue($null, $null)
Check ($status -ceq 'bound') "that rewrite really took its two sites ($status)"
$reads = $tick.DeclaringType.GetMethod('ForcedOpportunityTranspiler', $any)
$why = Over @(@('Tick', $tick), @('Tick', $reads)); Check ($why -ceq '') "the trace binds over the product's reads in native's own loop$(if ($why) { ": $why" })"
$pf2Dll = Join-Path $mods 'ProperFlanking2\ProperFlanking20.dll'; $cotwDll = Join-Path $mods 'CallOfTheWild\CallOfTheWild.dll'
if ((Test-Path -LiteralPath $pf2Dll) -and (Test-Path -LiteralPath $cotwDll)) {
    $cotw = [Reflection.Assembly]::LoadFrom($cotwDll); $pf2 = [Reflection.Assembly]::LoadFrom($pf2Dll)
    $threat = $cotw.GetType('CallOfTheWild.AooMechanics.Patch_UnitCombatState_AttackOfOpportunity_Transpiler', $true).GetMethod('Transpiler', $any)
    $maneuver = @($pf2.GetTypes() | Where-Object { $_.Name -ceq 'UnitAttackOfOpportunity__OnAction__Patch' })[0].GetMethod('Transpiler', $any)
    $why = Over @(, @('Reaction', $maneuver)); Check ($why -ceq '') "the trace binds over the installed Proper Flanking 2$(if ($why) { ": $why" })"
    $why = Over @(@('Opportunity', $threat), @('Reaction', $maneuver)); Check ($why -ceq '') "the trace binds over the installed Call of the Wild and Proper Flanking 2 together$(if ($why) { ": $why" })"
    $why = Over @(@('Tick', $tick), @('Tick', $reads), @('Opportunity', $threat), @('Reaction', $maneuver)); Check ($why -ceq '') "and over all of them, as in the game$(if ($why) { ": $why" })"
    Check ((Over @(@('Reaction', $maneuver), @('Reaction', $own.GetMethod('Twice')))) -ceq ($changed -f 2)) 'a second trigger beside Proper Flanking 2 is still refused'
} else { Write-Output 'SKIP the installed rewrites: Call of the Wild or Proper Flanking 2 is not installed here' }
Write-Output "Cavalier plan trace binding PASS=$($script:pass) FAIL=$($script:fail), offline"
if ($script:fail -or !$script:pass) { exit 1 }
