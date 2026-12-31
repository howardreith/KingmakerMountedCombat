[CmdletBinding()]
param([string]$RepositoryRoot, [string]$GameAssembly, [string]$DllPath, [string]$Configuration = 'Release')
# A game method short enough to be copied into its callers has to be patched before any caller we patch: a patched method is not copied any more, and a
# patched caller is compiled at once. The other way round our patch may never be reached from that caller. Reads the installed game and the registrations of
# the built mod, in the order its constructor makes them. Loads both for reading only and starts nothing.
# Not covered: callers that only other mods patch, callers compiled before the mod loads, and the hooks that the optional integrations and the test tools add.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
if (-not $RepositoryRoot) { $RepositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')) }
if (-not $DllPath) {
    # The checked file must be the one built from these sources: the order cannot be told from the source text or the number of registrations.
    . (Join-Path $PSScriptRoot 'LoaderInputStamp.ps1'); Assert-KmcLoaderInputStamp $RepositoryRoot $Configuration
    $DllPath = Join-Path $RepositoryRoot "bin/$Configuration/KingmakerMountedCombat.dll"
}
if (-not $GameAssembly) {
    $props = [xml](Get-Content -Raw (Join-Path $RepositoryRoot 'LocalGamePaths.props'))
    $install = [string]($props.Project.PropertyGroup | Where-Object { $_.PSObject.Properties['KingmakerInstallDir'] } | Select-Object -First 1).KingmakerInstallDir
    $GameAssembly = Join-Path $install 'Kingmaker_Data/Managed/Assembly-CSharp.dll'
}
Add-Type -TypeDefinition @'
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Reflection.Emit;
public sealed class Registration { public int Token; public string Hooks = ""; public bool Skippable; }
public static class PatchOrderReader {
    static readonly Dictionary<short, OpCode> Codes = new Dictionary<short, OpCode>();
    static PatchOrderReader() { foreach (var f in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)) { var c = (OpCode)f.GetValue(null); Codes[c.Value] = c; } }
    static Module game, mod; const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    public static void Open(string gamePath, string modPath) {
        var managed = Path.GetDirectoryName(Path.GetFullPath(gamePath));
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var n = new AssemblyName(e.Name).Name + ".dll";
            foreach (var d in new[] { managed, Path.Combine(managed, "UnityModManager") }) { var p = Path.Combine(d, n); if (File.Exists(p)) return Assembly.LoadFrom(p); } return null; };
        game = Assembly.LoadFrom(Path.GetFullPath(gamePath)).ManifestModule; mod = Assembly.LoadFrom(Path.GetFullPath(modPath)).ManifestModule;
    }
    struct Step { public OpCode Code; public int Operand; public int At; public int Target; }
    static List<Step> Read(MethodBase m) {
        var steps = new List<Step>(); var body = m.GetMethodBody(); if (body == null) return steps; var il = body.GetILAsByteArray(); int i = 0;
        while (i < il.Length) {
            int at = i; short v = il[i++]; if (v == 0xFE) v = (short)(0xFE00 | il[i++]); var step = new Step { Code = Codes[v], At = at, Target = -1 };
            switch (step.Code.OperandType) {
                case OperandType.InlineNone: break;
                case OperandType.ShortInlineBrTarget: step.Target = i + 1 + (sbyte)il[i]; i += 1; break;
                case OperandType.InlineBrTarget: step.Target = i + 4 + BitConverter.ToInt32(il, i); i += 4; break;
                case OperandType.ShortInlineI: case OperandType.ShortInlineVar: i += 1; break;
                case OperandType.InlineVar: i += 2; break;
                case OperandType.InlineI8: case OperandType.InlineR: i += 8; break;
                case OperandType.InlineSwitch: i += 4 + 4 * BitConverter.ToInt32(il, i); break;
                default: step.Operand = BitConverter.ToInt32(il, i); i += 4; break;
            }
            steps.Add(step);
        }
        return steps;
    }
    static MethodInfo One(Type t, string name) { var m = t.GetMethod(name, All); if (m == null) throw new MissingMethodException(t.FullName, name); return m; }
    // Every registration the constructor makes, with the token and the names of our methods it was given. A helper that registers one patch is followed.
    public static Registration[] Registrations() {
        var t = mod.GetType("KingmakerMountedCombat.Integration.MountedPatchController", true); var found = new List<Registration>();
        var ctors = t.GetConstructors(All); if (ctors.Length != 2 && ctors.Length != 1) throw new InvalidOperationException("unexpected constructors");
        int exact = One(t, "PatchExact").MetadataToken, cavalier = One(t, "PatchCavalier").MetadataToken, click = One(t, "PatchUnitClick").MetadataToken; display = One(t, "PatchDisplay").MetadataToken;
        foreach (var c in ctors) if (!c.IsStatic) Collect(c, exact, cavalier, click, found);
        return found.ToArray();
    }
    // Skippable: a jump may pass the call, or the method may return before it.
    static int display;
    static void Collect(MethodBase m, int exact, int cavalier, int click, List<Registration> found) {
        var next = new Registration(); int beyond = -1; bool left = false;
        foreach (var s in Read(m)) {
            if (s.Target > beyond) beyond = s.Target; if (s.Code == OpCodes.Ret || s.Code == OpCodes.Switch) left = true;
            if (s.Code == OpCodes.Ldc_I4 && (s.Operand >> 24) == 6) { if (next.Token != 0) throw new InvalidOperationException("two game tokens before one registration"); next.Token = s.Operand; }
            else if (s.Code == OpCodes.Ldstr) next.Hooks += mod.ResolveString(s.Operand) + ";";
            else if (s.Code == OpCodes.Call || s.Code == OpCodes.Callvirt) {
                if (s.Operand == click) { Collect(mod.ResolveMethod(click), exact, cavalier, click, found); next = new Registration(); }
                else if (s.Operand == exact || s.Operand == cavalier || s.Operand == display) { if (next.Token == 0) throw new InvalidOperationException("a registration without a game token after " + found.Count); next.Skippable = left || beyond > s.At; found.Add(next); next = new Registration(); }
            }
        }
    }
    public static string Name(int token) { var m = game.ResolveMethod(token); return m.DeclaringType.Name + "." + m.Name; }
    // The runtime's own limit: fewer than 20 bytes and no exception handling. A virtual method is called through the object.
    public static bool Short(int token) { var b = game.ResolveMethod(token).GetMethodBody(); return b != null && b.GetILAsByteArray().Length < 20 && b.ExceptionHandlingClauses.Count == 0; }
    public static int[] Calls(int token) {
        var found = new List<int>();
        foreach (var s in Read(game.ResolveMethod(token))) if ((s.Code == OpCodes.Call || s.Code == OpCodes.Callvirt) && (s.Operand >> 24) == 6) {
            var called = game.ResolveMethod(s.Operand); if (s.Code != OpCodes.Callvirt || !called.IsVirtual || called.IsFinal) found.Add(s.Operand); }
        return found.ToArray();
    }
}
'@
[PatchOrderReader]::Open($GameAssembly, $DllPath)
$round = 0x0600939D; $prepare = 0x06000C3C; $tick = 0x0600934A; $run = 0x060026B2; $ground = 0x060093DC
# CleanupBadSlots (06003004) calls SetSlot (06002FFF), but our transpiler sends all three calls through a method of our own, so there is nothing to copy.
$replaced = @("$(0x06003004)>$(0x06002FFF)")
# What is wrong with one order of registrations. An empty answer is a sound order.
function Find-Faults([object[]]$Order) {
    $first = @{}; for ($i = 0; $i -lt $Order.Count; $i++) { if (-not $first.ContainsKey($Order[$i].Token)) { $first[$Order[$i].Token] = $i } }
    foreach ($needed in @(@($round, @('NativeRoundStatePrefix'), @($prepare, $tick)), @($run, @('UnitCommandRunPrefix','UnitCommandRunPostfix','NativeRunScopeTranspiler'), @($ground)))) {
        $made = @($Order | Where-Object { $_.Token -eq $needed[0] })
        if ($made.Count -ne 1) { "$([PatchOrderReader]::Name($needed[0])) is patched $($made.Count) times"; continue }
        foreach ($hook in $needed[1]) { if (@($made[0].Hooks -csplit ';') -cnotcontains $hook) { "$([PatchOrderReader]::Name($needed[0])) is patched without $hook" } }
        if ($made[0].Skippable) { "$([PatchOrderReader]::Name($needed[0])) is patched only under a condition" }
        foreach ($caller in $needed[2]) {
            if ([PatchOrderReader]::Calls($caller) -cnotcontains $needed[0]) { "$([PatchOrderReader]::Name($caller)) does not call $([PatchOrderReader]::Name($needed[0])) any more" }
            if (-not $first.ContainsKey($caller)) { "$([PatchOrderReader]::Name($caller)) is not patched" }
        }
    }
    foreach ($caller in @($first.Keys)) { foreach ($called in @([PatchOrderReader]::Calls($caller) | Select-Object -Unique)) {
        if ($first.ContainsKey($called) -and $first[$called] -gt $first[$caller] -and $replaced -cnotcontains "$caller>$called" -and [PatchOrderReader]::Short($called)) {
            "$([PatchOrderReader]::Name($called)) is patched after its caller $([PatchOrderReader]::Name($caller))" }
    } }
}
$pass = 0; $fail = 0
function Test-Order([string]$What, [string]$Fault, [object[]]$Order) {
    $said = @(Find-Faults $Order)
    if ($(if ($Fault) { $said -ccontains $Fault } else { $said.Count -eq 0 })) { $script:pass++; "PASS $What" } else { $script:fail++; "FAIL ${What}: $(if ($said.Count) { $said -join '; ' } else { 'accepted' })" }
}
$order = @([PatchOrderReader]::Registrations())
$source = [IO.File]::ReadAllText((Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Integration/MountedPatchController.cs'))
$written = [regex]::Matches($source, '(?m)^ +Patch(?:Exact|Cavalier|Display|UnitClick)\((?!Type type|string group)').Count - 1   # PatchUnitClick's own body is not a second one
if ($order.Count -eq $written) { $pass++; "PASS all $written registrations are read" } else { $fail++; "FAIL $($order.Count) registrations read, $written written: build the mod first" }
Test-Order 'every short method is patched before the callers we patch' '' $order
$without = { param($Token) @($order | Where-Object { $_.Token -ne $Token }) }; $only = { param($Token) @($order | Where-Object { $_.Token -eq $Token }) }
Test-Order 'refused: OnNewRound as in 0.2.30, after Prepare' 'UnitCombatState.OnNewRound is patched after its caller TurnController.Prepare' @((& $without $round) + (& $only $round))
Test-Order 'refused: OnNewRound not patched' 'UnitCombatState.OnNewRound is patched 0 times' (& $without $round)
Test-Order 'refused: Run as in 0.2.30, after the ground order' 'UnitCommands.Run is patched after its caller ClickGroundHandler.RunCommand' @((& $without $run) + (& $only $run))
Test-Order 'refused: Run not patched' 'UnitCommands.Run is patched 0 times' (& $without $run)
$changed = { param($Token, $Hooks, $Skippable) @($order | ForEach-Object { if ($_.Token -ne $Token) { $_ } else { [pscustomobject]@{ Token = $_.Token; Skippable = $Skippable; Hooks = $(if ($null -eq $Hooks) { $_.Hooks } else { $Hooks }) } } }) }
Test-Order 'refused: Run with its postfix alone' 'UnitCommands.Run is patched without NativeRunScopeTranspiler' (& $changed $run 'Run;UnitCommandRunPostfix;' $false)
Test-Order 'refused: OnNewRound patched only under a condition' 'UnitCombatState.OnNewRound is patched only under a condition' (& $changed $round $null $true)
Test-Order 'refused: Prepare not patched' 'TurnController.Prepare is not patched' (& $without $prepare)
"TOTAL PASS=$pass FAIL=$fail"
if ($fail) { exit 1 }
