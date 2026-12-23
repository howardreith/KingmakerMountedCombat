// X05 (Hunting Grounds, 2026-12-22): an attacker killed between two hits of its full attack.
// scripts/Test-DeferredSaveWait.ps1 splices the production readiness evaluation, command predicate and snapshot-barrier
// retirement in verbatim. The engine side (command ticking, death, the interruption that skips an acted command, the
// resurrection) is a model of Kingmaker 2.1.7b; scripts/Test-PersistenceContracts.ps1 checks the same facts against the real
// native types. Induced stall, never a natural reproduction and never gameplay evidence.
using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    enum UnitLifeState { Conscious, Unconscious, Dead }
    class UnitState
    {
        internal UnitLifeState LifeState;
        internal bool IsFinallyDead;
        internal bool IsDead => LifeState == UnitLifeState.Dead;
    }
    class UnitDescriptor { internal UnitState State = new UnitState(); }
    class Animation { internal bool IsFinished; }

    class UnitCommand
    {
        internal enum ResultType { None, Success, Interrupt }
        internal UnitEntityData Executor;
        internal int Slot;
        internal bool IsStarted, IsActed, IsFinished;
        internal ResultType Result;
        internal Animation Animation;
        internal int Owed = 1, Delivered;
        internal bool IsRunning => IsStarted && !IsFinished;
        internal bool IsInterruptible => !(IsStarted && IsActed && Animation != null) || Animation.IsFinished;
        // One native step: a hit whose animation then has to finish before the next one starts.
        internal void Tick()
        {
            if (Animation != null && !Animation.IsFinished) { Animation.IsFinished = true; return; }
            if (Delivered < Owed) { Delivered++; IsActed = true; Animation = new Animation(); if (Delivered == Owed) Result = ResultType.Success; return; }
            IsFinished = true;
        }
        internal void Interrupt() { if (IsFinished || Result == ResultType.Interrupt) return; Result = ResultType.Interrupt; IsFinished = true; Program.Ended.Add(this); }
    }
    class UnitMoveContiniously : UnitCommand { }
    class UnitAttack : UnitCommand { }
    class UnitAttackOfOpportunity : UnitCommand { }
    class AbilityData { }
    class Ability { internal AbilityData Data; }
    class UnitPartTouch { internal Ability Ability; }
    class UnitUseAbility : UnitCommand { internal AbilityData Spell; }
    class MountedPairAttackCommand : UnitAttack { internal bool NativeSequenceStarted; }

    class UnitCommands
    {
        internal readonly UnitCommand[] Raw = new UnitCommand[4];
        internal readonly LinkedList<UnitCommand> Queue = new LinkedList<UnitCommand>();
        // Native death: an acted command whose animation still plays is skipped.
        // The queue is cleared only when nothing was skipped.
        internal void InterruptAll()
        {
            var skipped = false;
            for (var i = 0; i < Raw.Length; i++)
            {
                if (Raw[i] == null || Raw[i].IsFinished) continue;
                if (!Raw[i].IsInterruptible) { skipped = true; continue; }
                Raw[i].Interrupt(); Raw[i] = null;
            }
            if (!skipped) Queue.Clear();
        }
        internal void InterruptAll(Func<UnitCommand, bool> pred)
        {
            for (var i = 0; i < Raw.Length; i++)
                if (Raw[i] != null && pred(Raw[i])) { Raw[i].Interrupt(); Raw[i] = null; }
            for (var node = Queue.First; node != null;)
            {
                var next = node.Next;
                if (pred(node.Value)) { node.Value.Interrupt(); Queue.Remove(node); }
                node = next;
            }
        }
    }

    class UnitEntityData
    {
        internal readonly string Name;
        internal readonly UnitDescriptor Descriptor = new UnitDescriptor();
        internal readonly UnitCommands Commands = new UnitCommands();
        internal UnitPartTouch Touch;
        internal UnitEntityData(string name) { Name = name; }
        internal T Get<T>() where T : class => Touch as T;
        internal TCommand Run<TCommand>(TCommand command, int slot = 0) where TCommand : UnitCommand
        {
            if (Descriptor.State.LifeState != UnitLifeState.Conscious) throw new InvalidOperationException("native Run refuses a unit that is not conscious");
            command.Executor = this; command.Slot = slot; command.IsStarted = true; Commands.Raw[slot] = command;
            return command;
        }
        internal TCommand Enqueue<TCommand>(TCommand command, int slot = 0) where TCommand : UnitCommand
        {
            command.Executor = this; command.Slot = slot; Commands.Queue.AddLast(command);
            return command;
        }
        internal void Kill(bool final)
        {
            Descriptor.State.LifeState = UnitLifeState.Dead; Descriptor.State.IsFinallyDead = final;
            Commands.InterruptAll();
        }
        internal void Resurrect() { Descriptor.State.IsFinallyDead = false; Descriptor.State.LifeState = UnitLifeState.Conscious; }
        // UnitActionController skips the dead; UnitLifeController skips only the finally dead and repeats the interruption.
        internal void NativeTick()
        {
            var state = Descriptor.State;
            if (state.IsDead) { foreach (var c in Commands.Raw) if (c?.Animation != null && !state.IsFinallyDead) c.Animation.IsFinished = true; if (!state.IsFinallyDead) Commands.InterruptAll(); return; }
            for (var i = 0; i < Commands.Raw.Length; i++)
            {
                if (Commands.Raw[i] == null) continue;
                Commands.Raw[i].Tick();
                if (Commands.Raw[i].IsFinished) Commands.Raw[i] = null;
            }
            var first = Commands.Queue.First?.Value;
            if (first != null && Commands.Raw[first.Slot] == null) { Commands.Queue.RemoveFirst(); Run(first, first.Slot); }
        }
    }

    class Player { }
    class WorldState { internal List<UnitEntityData> Units = new List<UnitEntityData>(); }
    class Game
    {
        internal static Game Instance = new Game();
        internal Player Player = new Player();
        internal WorldState State = new WorldState();
    }
    class GameMountedRelationshipService { internal string PairSaveRefusal; }
    class MountedPairOwner<TActor, TBoundary> where TActor : class where TBoundary : class { internal TBoundary Boundary; }
    class Relationship { internal MountedPairOwner<UnitEntityData, GameMountedRelationshipService> FirstUnreadySaveOwner => null; }
    class UnifiedTurn { internal bool HasUnsettledPreparation; }
    class Controls
    {
        internal bool HasUnsettledRelationshipTransition;
        internal bool HasUnsettledShellFor(GameMountedRelationshipService boundary) => false;
        internal bool OwnsUnsettledRelationshipShell(UnitCommand command) => false;
    }
    class Logger
    {
        internal readonly List<string> Lines = new List<string>();
        internal void Info(string line) { Lines.Add(line); }
        internal void Exception(string line, Exception error) { Lines.Add("ERROR " + line + ": " + error.Message); }
    }

    static class NativeSaveEffectBoundary
    {
        internal static object Projectile, Process;
        internal static object FirstUnresolvedProjectile(out bool pending) { pending = false; return Projectile; }
        internal static object FirstUnresolvedAbility() => Process;
        internal static string DescribeCommand(UnitEntityData owner, UnitCommand command, bool queued) => owner.Name + "'s " + command.GetType().Name;
__PREDICATE_METHODS__
    }

    class Persistence
    {
        internal Relationship relationship = new Relationship();
        internal UnifiedTurn unifiedTurn = new UnifiedTurn();
        internal Controls controls = new Controls();
        internal GameMountedRelationshipService[] WorldRelationships = new GameMountedRelationshipService[0];
        internal readonly Logger logger = new Logger();
        // The snapshot barrier's own order (PinWorldSaveScope): accept the world, then retire.
        internal void Snapshot()
        {
            if (!SaveEffectsReady()) throw new InvalidOperationException("not settled");
            RetireStrandedCommands();
        }
__READINESS_TYPE__
__READY_METHOD__
__EVALUATE_METHOD__
__RETIRE_METHOD__
    }

    static class Program
    {
        internal static readonly List<UnitCommand> Ended = new List<UnitCommand>();
        static int pass, fail;
        static Persistence save;
        static UnitEntityData Unit(string name) { var unit = new UnitEntityData(name); Game.Instance.State.Units.Add(unit); return unit; }
        static void Ticks(int count) { for (var i = 0; i < count; i++) foreach (var unit in Game.Instance.State.Units) unit.NativeTick(); }
        static void True(bool condition, string message) { if (!condition) throw new Exception(message); }
        static void Check(string name, Action test)
        {
            Game.Instance = new Game(); save = new Persistence(); Ended.Clear();
            NativeSaveEffectBoundary.Projectile = null; NativeSaveEffectBoundary.Process = null;
            try { test(); pass++; Console.WriteLine("PASS " + name); }
            catch (Exception exception) { fail++; Console.WriteLine("FAIL " + name + " :: " + exception.Message); }
        }
        // The attacker has delivered one of its hits and that hit's animation still plays.
        static UnitAttack MidSwing(UnitEntityData unit, int owed = 3)
        {
            var attack = unit.Run(new UnitAttack { Owed = owed });
            attack.Tick();
            True(attack.IsActed && attack.Delivered == 1 && attack.IsRunning && attack.Result == UnitCommand.ResultType.None, "fixture is not between two hits");
            return attack;
        }

        static int Main()
        {
            Check("an attacker killed for good between two hits no longer blocks a save", () =>
            {
                var attack = MidSwing(Unit("wyvern"));
                True(!save.SaveEffectsReady(), "the live attack did not hold the save");
                attack.Executor.Kill(true);
                Ticks(1000);
                True(attack.IsRunning && attack.Delivered == 1, "the fixture did not strand the attack");
                True(save.SaveEffectsReady(), "the stranded attack still blocks: " + save.EvaluateSaveEffects().Kind);
                save.Snapshot();
            });
            Check("a living attacker with the same visible state holds the save until every owed hit lands exactly once", () =>
            {
                var attack = MidSwing(Unit("hunter"));
                for (var i = 0; i < 1000; i++) True(!save.SaveEffectsReady(), "a paused live attack stopped holding the save");
                var held = 0;
                while (!save.SaveEffectsReady()) { Ticks(1); True(++held < 50, "the live attack never settled"); }
                save.Snapshot();
                True(attack.Delivered == 3 && attack.Result == UnitCommand.ResultType.Success && Ended.Count == 0, "owed hits: " + attack.Delivered);
            });
            Check("a second live attacker behind the stranded one stays protected and is the one named", () =>
            {
                var stranded = MidSwing(Unit("wyvern")); stranded.Executor.Kill(true);
                var live = MidSwing(Unit("hunter"));
                var readiness = save.EvaluateSaveEffects();
                True(!readiness.Ready && ReferenceEquals(readiness.Subject, live) && ReferenceEquals(readiness.Unit, live.Executor), "the live attack hid behind the stranded one");
                Ticks(10);
                True(save.SaveEffectsReady() && live.Delivered == 3 && stranded.Delivered == 1, "delivery changed");
            });
            Check("effects a dead unit already launched, and its mounted wrapper, stay protected", () =>
            {
                var rider = Unit("rider");
                var mounted = rider.Run(new MountedPairAttackCommand { NativeSequenceStarted = true, Owed = 3 }); mounted.Tick();
                rider.Kill(true);
                True(ReferenceEquals(save.EvaluateSaveEffects().Subject, mounted), "a mounted wrapper was skipped");
                rider.Commands.Raw[0] = null;
                MidSwing(Unit("wyvern")).Executor.Kill(true);
                NativeSaveEffectBoundary.Projectile = new object();
                True(save.EvaluateSaveEffects().Kind == SaveWaitBlockerKind.Projectile, "a projectile in flight was skipped");
                NativeSaveEffectBoundary.Projectile = null; NativeSaveEffectBoundary.Process = new object();
                True(save.EvaluateSaveEffects().Kind == SaveWaitBlockerKind.Ability, "a running ability was skipped");
            });
            Check("a reaction queued behind the stranded attack is stranded with it, and is protected while its unit lives", () =>
            {
                foreach (var final in new[] { true, false })
                {
                    Game.Instance = new Game(); Ended.Clear();
                    var attack = MidSwing(Unit("wyvern")); var wyvern = attack.Executor;
                    var reaction = wyvern.Enqueue(new UnitAttackOfOpportunity());
                    attack.Animation.IsFinished = true; attack.IsFinished = true; wyvern.Commands.Raw[0] = null;
                    True(ReferenceEquals(save.EvaluateSaveEffects().Subject, reaction), "a living unit's queued reaction was skipped");
                    attack.IsFinished = false; attack.Animation.IsFinished = false; wyvern.Commands.Raw[0] = attack;
                    if (final)
                    {
                        wyvern.Kill(true); Ticks(100);
                        True(wyvern.Commands.Queue.Contains(reaction) && !reaction.IsStarted, "the fixture did not strand the queue");
                        True(save.SaveEffectsReady(), "the queued reaction of a finally dead unit still blocks: " + save.EvaluateSaveEffects().Subject);
                        save.Snapshot();
                        True(wyvern.Commands.Queue.Count == 0 && reaction.Delivered == 0 && Ended.Count == 2, "the queue was not ended with it");
                        wyvern.Resurrect(); Ticks(10);
                        True(reaction.Delivered == 0 && attack.Delivered == 1, "a revived unit resumed the queue");
                        continue;
                    }
                    Ticks(20);
                    True(reaction.Delivered == 1 && attack.Delivered == 3 && save.SaveEffectsReady(), "the living unit's owed effects changed");
                }
            });
            Check("a committed touch whose clip outlived its caster is stranded, and is protected while the caster lives", () =>
            {
                var caster = Unit("caster"); var data = new AbilityData(); caster.Touch = new UnitPartTouch { Ability = new Ability { Data = data } };
                var touch = caster.Run(new UnitUseAbility { Spell = data }); touch.Tick();
                True(ReferenceEquals(save.EvaluateSaveEffects().Subject, touch), "a living caster's touch was skipped");
                caster.Kill(true); Ticks(100);
                True(touch.IsRunning && save.SaveEffectsReady(), "the touch of a finally dead caster still blocks");
                save.Snapshot();
                True(touch.IsFinished && caster.Commands.Raw[0] == null && touch.Delivered == 1, "the touch was not ended once");
            });
            Check("a dead unit that is not finally dead holds the save until native death settles it", () =>
            {
                var companion = MidSwing(Unit("companion")); companion.Executor.Kill(false);
                True(!save.SaveEffectsReady(), "a recoverable unit's attack stopped holding the save");
                Ticks(1);
                True(save.SaveEffectsReady() && companion.Result == UnitCommand.ResultType.Interrupt && companion.Delivered == 1, "native death did not settle it");
            });
            Check("the snapshot ends the stranded attack once, so a revived unit resumes nothing", () =>
            {
                var attack = MidSwing(Unit("wyvern")); var wyvern = attack.Executor; wyvern.Kill(true);
                var bystander = Unit("bystander"); var walk = bystander.Run(new UnitMoveContiniously(), 1);
                save.Snapshot();
                True(attack.IsFinished && attack.Result == UnitCommand.ResultType.Interrupt && wyvern.Commands.Raw[0] == null && Ended.Count == 1, "not ended exactly once");
                True(walk.IsRunning && ReferenceEquals(bystander.Commands.Raw[1], walk), "an unrelated command was ended");
                True(save.logger.Lines.Count == 1 && save.logger.Lines[0].Contains("wyvern's UnitAttack"), "not reported: " + string.Join(" | ", save.logger.Lines));
                wyvern.Resurrect(); Ticks(10);
                True(attack.Delivered == 1 && save.SaveEffectsReady(), "a revived unit resumed hits the save had left out");
                save.Snapshot();
                True(Ended.Count == 1 && save.logger.Lines.Count == 1, "retired twice");
            });
            Check("a unit revived before any save resumes natively and holds the save again", () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true);
                True(save.SaveEffectsReady() && attack.IsRunning, "reading readiness ended the attack or still blocked");
                attack.Executor.Resurrect();
                True(!save.SaveEffectsReady(), "a revived unit's live attack did not hold the save");
                Ticks(10);
                True(attack.Delivered == 3 && save.SaveEffectsReady(), "native resumption changed");
            });
            Console.WriteLine("STRANDED COMMAND ACTUAL METHODS PASS=" + pass + " FAIL=" + fail + "; induced stall over a modelled engine; no native gameplay claim");
            return fail == 0 ? 0 : 1;
        }
    }
}
