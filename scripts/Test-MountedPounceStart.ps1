[CmdletBinding()]
param()
# A mount's Pounce in its rider's charge: the ACTUAL MountedPairAttackCommand.StartNativeAttack and the actual MountedChargeMountRules, compiled against a
# small stand-in for the game's attack planner. The stand-in asks what UnitAttack.InitAttacks and IsFullAttackRestricted ask (their installed code is bound by
# Test-MmrAttackOrdersNativeContract.ps1) and lets other attacks start inside the first one. It shows whom the full attack reaches: this command alone, for
# this start alone, against no restriction but its own travel on a turn. Offline; no game method runs.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')); $source = [IO.File]::ReadAllText((Join-Path $root 'src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs'))
$signature = 'private void StartNativeAttack()'; $at = $source.IndexOf($signature, [StringComparison]::Ordinal)
if ($at -lt 0 -or $source.IndexOf($signature, $at + 1, [StringComparison]::Ordinal) -ge 0) { throw 'StartNativeAttack is absent or ambiguous.' }
$depth = 0; $end = -1; for ($i = $source.IndexOf('{', $at); $i -lt $source.Length; $i++) { if ($source[$i] -eq '{') { $depth++ } elseif ($source[$i] -eq '}') { $depth--; if ($depth -eq 0) { $end = $i; break } } }
if ($end -lt 0) { throw 'StartNativeAttack is unbalanced.' }
$template = @'
using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;
namespace Kingmaker.UnitLogic { enum UnitCondition { Staggered } }
sealed class AttackHandInfo { }
sealed class Features { internal bool Pounce; }
sealed class State { internal readonly Features Features = new Features(); internal bool Staggered; internal bool HasCondition(Kingmaker.UnitLogic.UnitCondition c) { return Staggered; } }
sealed class Descriptor { internal readonly State State = new State(); }
sealed class Slots { internal object Standard; }
// Travel: what a ride leaves behind on a turn. SingleMode: the attack mode chosen with the cursor. MoveAction: a potion or the like in the last seconds of real time. LostMove: no move action at all.
sealed class Unit { internal readonly Descriptor Descriptor = new Descriptor(); internal bool IsInCombat = true, Travel, SingleMode, MoveAction, LostMove; internal readonly Slots Commands = new Slots(); internal int Weapons = 5; internal bool IsMoveActionRestricted() { return LostMove; } }
static class CombatController { internal static bool Turns; internal static bool IsInTurnBasedCombat() { return Turns; } }
enum MountedCombatActionKind { MountPrimaryNatural, RiderStrike }
// What the game's planner asks, in its order; the plan is so many blows.
class UnitAttack
{
    internal Unit Executor, Target; internal bool IsSingleAttack, IsCharge, IgnoresCooldown, ForceFullAttack, IsFullAttack, Interrupted; internal IList<AttackHandInfo> AllAttacks; internal Action Inside; internal bool Fails;
    internal void Plan()
    {
        var turn = CombatController.IsInTurnBasedCombat() && Executor.IsInCombat; var state = Executor.Descriptor.State;
        var restricted = !turn ? Executor.MoveAction : Executor.IsMoveActionRestricted() || !IgnoresCooldown && (Executor.Travel || Executor.SingleMode);
        IsFullAttack = ForceFullAttack || !IsSingleAttack && !restricted && !state.Staggered && (!IsCharge || state.Features.Pounce);
        AllAttacks = Enumerable.Range(0, IsFullAttack ? Executor.Weapons : 1).Select(i => new AttackHandInfo()).ToArray();
    }
    protected virtual void OnStart() { if (Inside != null) Inside(); if (Fails) throw new InvalidOperationException("start"); Plan(); if (Interrupted) return; }
    internal void Run() { OnStart(); }
}
sealed class MountedPairAttackCommand : UnitAttack
{
    internal readonly Unit mount; internal readonly MountedCombatActionKind action; internal Unit MountChargeTarget;
    internal MountedPairAttackCommand(Unit rider, Unit mount, Unit target, bool byMount, Unit charged) { this.mount = mount; action = byMount ? MountedCombatActionKind.MountPrimaryNatural : MountedCombatActionKind.RiderStrike; Executor = byMount ? mount : rider; Target = target; MountChargeTarget = charged; IsSingleAttack = true; Plan(); }
    internal bool mountPounce;
    internal bool? MountPounceAtStart { get; private set; }
    internal bool MountHadPounceAtStart { get; private set; }
    internal bool MountHeldSlotAtStart { get; private set; }
    internal bool MountStaggeredAtStart { get; private set; }
    internal IList<AttackHandInfo> MountPlanBeforeStart { get; private set; }
    protected override void OnStart() { StartNativeAttack(); }
    /*METHOD*/
}
static class Program
{
    static int passed;
    static void Is(string what, object have, object want) { if (!Equals(have, want)) throw new Exception("FAIL " + what + ": " + have + ", not " + want); passed++; Console.WriteLine("PASS " + what); }
    static Unit rider, cat, foe, other; static UnitAttack own_;
    static MountedPairAttackCommand Strike(bool turns, Action<Unit> set = null) { CombatController.Turns = turns; rider = new Unit { Weapons = 1 }; cat = new Unit { Travel = turns }; foe = new Unit(); other = new Unit(); cat.Descriptor.State.Features.Pounce = true; if (set != null) set(cat); var strike = new MountedPairAttackCommand(rider, cat, foe, true, foe); cat.Commands.Standard = strike; return strike; }
    static int Blows(UnitAttack a) { a.Run(); return a.AllAttacks.Count; }
    static void Clean(string what, UnitAttack a) { Is(what + ": the charge flag is gone", a.IsCharge, false); Is(what + ": the switch is gone", a.ForceFullAttack, false); }
    static int Main()
    {
        try
        {
            foreach (var turns in new[] { true, false })
            {
                var when = turns ? " on a turn" : " in real time"; var a = Strike(turns);
                Is("admitted with one blow" + when, a.AllAttacks.Count, 1); Is("a Pounce after the ride" + when, Blows(a), 5); Is("it is a Pounce" + when, a.mountPounce, true); Is("the admitted plan is kept" + when, a.MountPlanBeforeStart.Count, 1); Clean("after it" + when, a);
                a = Strike(turns, c => c.Descriptor.State.Features.Pounce = false); Is("no Pounce, one blow" + when, Blows(a), 1); Is("it is none" + when, a.mountPounce, false);
                a = Strike(turns, c => c.Descriptor.State.Staggered = true); Is("staggered, one blow" + when, Blows(a), 1);
                a = Strike(turns, c => c.LostMove = true); Is("a lost move action" + when, Blows(a), turns ? 1 : 5); Is("a Pounce only if native planned one" + when, a.mountPounce, !turns);
                a = Strike(turns); a.Target = other; Is("carried to another foe, one blow" + when, Blows(a), 1);
                a = Strike(turns); a = new MountedPairAttackCommand(rider, cat, foe, false, foe); rider.Descriptor.State.Features.Pounce = true; Is("the rider's own command is not the mount's" + when, Blows(a), 1); Clean("the rider's command" + when, a);
                a = Strike(turns); a.MountChargeTarget = null; Is("an ordinary order, one blow" + when, Blows(a), 1); Is("nothing noted of an ordinary order" + when, a.MountPounceAtStart, null);
                // A command that lost its slot, or never had it, plans one blow.
                a = Strike(turns); cat.Commands.Standard = new object(); Is("displaced from its slot, one blow" + when, Blows(a), 1); Is("and that is noted" + when, a.MountHeldSlotAtStart, false); Clean("a displaced command" + when, a);
                a = Strike(turns); cat.Commands.Standard = null; Is("without a slot, one blow" + when, Blows(a), 1);
                // The same plan as the game's own charge, which ignores cooldowns, under every restriction.
                for (var bits = 0; bits < 64; bits++)
                {
                    a = Strike(turns, c => { c.Travel = (bits & 1) != 0; c.SingleMode = (bits & 2) != 0; c.LostMove = (bits & 4) != 0; c.MoveAction = (bits & 8) != 0; c.Descriptor.State.Features.Pounce = (bits & 16) != 0; c.Descriptor.State.Staggered = (bits & 32) != 0; });
                    var stock = new UnitAttack { Executor = cat, Target = foe, IsCharge = true, IgnoresCooldown = true }; var want = Blows(stock); if (Blows(a) != want) throw new Exception("FAIL as the game's own charge" + when + ", restrictions " + bits + ": " + a.AllAttacks.Count + ", not " + want);
                }
                Is("as many blows as the game's own charge under 64 sets of restrictions" + when, true, true);
                a = Strike(turns, c => c.SingleMode = true); Is("the attack mode of the cursor does not cut a charge" + when, Blows(a), 5); own_ = new UnitAttack { Executor = cat, Target = foe }; Is("it does cut an ordinary attack" + when, Blows(own_), turns ? 1 : 5);
                // Other attacks that start while this one starts: the mount's own ordinary one, a reaction, another animal.
                a = Strike(turns); var own = new UnitAttack { Executor = cat, Target = foe }; var single = new UnitAttack { Executor = cat, Target = other, IsSingleAttack = true }; var tired = new UnitAttack { Executor = new Unit { Travel = true, MoveAction = true, Weapons = 3 }, Target = foe };
                a.Inside = () => { own.Run(); single.Run(); tired.Run(); };
                Is("a Pounce with others inside" + when, Blows(a), 5); Is("the mount's ordinary attack inside keeps native's answer" + when, own.AllAttacks.Count, turns ? 1 : 5); Is("a reaction inside is one blow" + when, single.AllAttacks.Count, 1); Is("another animal inside keeps its restriction" + when, tired.AllAttacks.Count, 1); Clean("the attacks inside" + when, own);
                // A start that throws, and one that is cancelled on its way.
                a = Strike(turns); a.Fails = true; var threw = false; try { a.Run(); } catch (InvalidOperationException) { threw = true; } Is("the fault reaches the caller" + when, threw, true); Clean("after a fault" + when, a);
                a = Strike(turns); var b = a; b.Inside = () => b.Interrupted = true; b.Run(); Clean("after a cancel" + when, b);
                // Afterwards.
                own = new UnitAttack { Executor = cat, Target = foe }; Is("the next ordinary attack keeps native's answer" + when, Blows(own), turns ? 1 : 5); a.Inside = null; a.MountChargeTarget = null; a.IsSingleAttack = true; Is("the same command started as an ordinary one" + when, Blows(a), 1);
            }
            var potion = Strike(false, c => c.MoveAction = true); Is("in real time a move action before the strike still forbids it", Blows(potion), 1); Is("and it is no Pounce", potion.mountPounce, false);
            Console.WriteLine("MOUNTED POUNCE START PASS=" + passed + " FAIL=0; a stand-in planner, no game method executed"); return 0;
        }
        catch (Exception e) { Console.WriteLine(e.Message); return 1; }
    }
}
'@
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-pounce-start-' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($folder)
try {
    $code = Join-Path $folder 'Start.cs'; $exe = Join-Path $folder 'Start.exe'; [IO.File]::WriteAllText($code, $template.Replace('/*METHOD*/', $source.Substring($at, $end - $at + 1)))
    $compiler = 'C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) { $compiler = [string](@(& (Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe') -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe') | Select-Object -First 1) }
    $said = & $compiler /nologo /langversion:7.3 /nowarn:0649 "/out:$exe" $code (Join-Path $root 'src/KingmakerMountedCombat/Domain/MountedChargeMountRules.cs'); if ($LASTEXITCODE -ne 0) { throw "The model does not compile: $($said -join ' ')" }
    & $exe; if ($LASTEXITCODE -ne 0) { throw 'The start of a mount''s Pounce fails its model.' }
} finally { Remove-Item -LiteralPath $folder -Recurse -Force }
