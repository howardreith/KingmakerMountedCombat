[CmdletBinding()]
param([string]$RepositoryRoot, [string]$GameAssembly)
# A game method short enough to be copied into its callers has to be patched before any caller we patch: patching a method forbids further copies of it, and
# a patched caller is compiled at once. The other way round our patch is never reached from that caller. Reads the installed game; starts nothing.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
if (-not $RepositoryRoot) { $RepositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')) }
if (-not $GameAssembly) {
    $props = [xml](Get-Content -Raw (Join-Path $RepositoryRoot 'LocalGamePaths.props'))
    $install = [string]($props.Project.PropertyGroup | Where-Object { $_.PSObject.Properties['KingmakerInstallDir'] } | Select-Object -First 1).KingmakerInstallDir
    $GameAssembly = Join-Path $install 'Kingmaker_Data/Managed/Assembly-CSharp.dll'
}
Add-Type -TypeDefinition @'
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Reflection.Emit;
public static class PatchOrderReader {
    static readonly Dictionary<short, OpCode> Codes = new Dictionary<short, OpCode>();
    static PatchOrderReader() { foreach (var f in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)) { var c = (OpCode)f.GetValue(null); Codes[c.Value] = c; } }
    static Module module; static string folder;
    public static void Open(string path) {
        folder = Path.GetDirectoryName(path);
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var p = Path.Combine(folder, new AssemblyName(e.Name).Name + ".dll"); return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
        module = Assembly.LoadFrom(path).ManifestModule;
    }
    public static string Name(int token) { var m = module.ResolveMethod(token); return m.DeclaringType.Name + "." + m.Name; }
    // The runtime copies a method of fewer than 20 bytes without exception handling; a virtual one is called through the object.
    public static bool Short(int token) { var m = module.ResolveMethod(token); var b = m.GetMethodBody(); return b != null && b.GetILAsByteArray().Length < 20 && b.ExceptionHandlingClauses.Count == 0; }
    public static int[] Calls(int token) {
        var found = new List<int>(); var m = module.ResolveMethod(token); var body = m.GetMethodBody(); if (body == null) return found.ToArray();
        var il = body.GetILAsByteArray(); int i = 0;
        while (i < il.Length) {
            short v = il[i++]; if (v == 0xFE) v = (short)(0xFE00 | il[i++]);
            var c = Codes[v];
            if (c == OpCodes.Call || c == OpCodes.Callvirt) { var t = BitConverter.ToInt32(il, i); if ((t >> 24) == 6) { var called = module.ResolveMethod(t); if (c != OpCodes.Callvirt || !called.IsVirtual || called.IsFinal) found.Add(t); } }
            switch (c.OperandType) {
                case OperandType.InlineNone: break;
                case OperandType.ShortInlineBrTarget: case OperandType.ShortInlineI: case OperandType.ShortInlineVar: i += 1; break;
                case OperandType.InlineVar: i += 2; break;
                case OperandType.InlineI8: case OperandType.InlineR: i += 8; break;
                case OperandType.InlineSwitch: i += 4 + 4 * BitConverter.ToInt32(il, i); break;
                default: i += 4; break;
            }
        }
        return found.ToArray();
    }
}
'@
[PatchOrderReader]::Open($GameAssembly)
$source = [IO.File]::ReadAllText((Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Integration/MountedPatchController.cs'))
# Every registration in the order of the text, which is the order they are made in.
function Read-Order([string]$Text) {
    $order = New-Object Collections.Generic.List[int]
    foreach ($m in [regex]::Matches($Text, '(?s)\bPatch(?:Exact|Cavalier)\((?:(?!\bPatch(?:Exact|Cavalier)\().)*?\b0x(06[0-9A-Fa-f]{6})\b')) { $order.Add([Convert]::ToInt32($m.Groups[1].Value, 16)) }
    return ,$order
}
function Find-Late($Order) {
    $first = @{}; for ($i = 0; $i -lt $Order.Count; $i++) { if (-not $first.ContainsKey($Order[$i])) { $first[$Order[$i]] = $i } }
    foreach ($caller in @($first.Keys)) { foreach ($called in [PatchOrderReader]::Calls($caller)) {
        if ($first.ContainsKey($called) -and $first[$called] -gt $first[$caller] -and [PatchOrderReader]::Short($called)) { "$([PatchOrderReader]::Name($called)) is patched after its caller $([PatchOrderReader]::Name($caller))" }
    } }
}
$pass = 0; $fail = 0
$order = Read-Order $source
if ($order.Count -gt 150) { $pass++; "PASS $($order.Count) patches read" } else { $fail++; "FAIL only $($order.Count) patches read" }
# Seen reached in the game all the same: a real-time ground order of 2026-12-26 was observed by the patch on Run (its outcome became Pending).
$seen = @('UnitCommands.Run is patched after its caller ClickGroundHandler.RunCommand')
$late = @(Find-Late $order | Sort-Object -Unique | Where-Object { $seen -cnotcontains $_ })
if ($late.Count -eq 0) { $pass++; 'PASS every short method is patched before the callers we patch' } else { foreach ($l in $late) { $fail++; "FAIL $l" } }
# The order of 0.2.30, which left a mount without movement in turns when another mod had patched Prepare before.
$round = [Convert]::ToInt32('0600939D', 16); $old = New-Object Collections.Generic.List[int]; foreach ($t in $order) { if ($t -ne $round) { $old.Add($t) } }; $old.Add($round)
if (@(Find-Late $old) -ccontains 'UnitCombatState.OnNewRound is patched after its caller TurnController.Prepare') { $pass++; 'PASS the order of 0.2.30 is refused' } else { $fail++; 'FAIL the order of 0.2.30 is accepted' }
"TOTAL PASS=$pass FAIL=$fail"
if ($fail) { exit 1 }
