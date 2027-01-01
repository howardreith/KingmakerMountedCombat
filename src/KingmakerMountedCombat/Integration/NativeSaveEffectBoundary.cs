using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;

namespace KingmakerMountedCombat.Integration
{
    // A projectile reaches its target in one controller and resolves effects in
    // another. A save barrier cannot infer completed effects from IsHit alone.
    internal static class NativeSaveEffectBoundary
    {
        private static readonly System.Reflection.FieldInfo Active =
            NativeCombatActorPersistence.Field(typeof(ProjectileController), "m_Projectiles",
                0x04005E2B, typeof(HashSet<Projectile>));
        private static readonly System.Reflection.FieldInfo Pending =
            NativeCombatActorPersistence.Field(typeof(ProjectileController), "m_NewProjectiles",
                0x04005E2C, typeof(List<Projectile>));
        private static readonly System.Reflection.FieldInfo Abilities =
            NativeCombatActorPersistence.Field(typeof(AbilityExecutionController), "m_Abilities",
                0x04005D50, typeof(List<AbilityExecutionProcess>));
        private static ConditionalWeakTable<Projectile, object> completed = new ConditionalWeakTable<Projectile, object>();
        private static readonly object completedMarker = new object();

        internal static void HitCompleted(Projectile projectile)
        {
            if (projectile != null) completed.GetValue(projectile, p => completedMarker);
        }
        internal static void Clear() => completed = new ConditionalWeakTable<Projectile, object>();

        internal static bool HasUnresolvedProjectiles() => HasUnresolvedProjectiles(Game.Instance?.ProjectileController);

        internal static bool HasUnresolvedProjectiles(ProjectileController controller) =>
            FirstUnresolvedProjectile(controller, out _) != null;

        // The single projectile predicate: the save barrier and its diagnostics
        // read the same first offender. pending is true when it is still in
        // m_NewProjectiles (launched, not yet ticked into the active set).
        internal static Projectile FirstUnresolvedProjectile(ProjectileController controller, out bool pending)
        {
            pending = false;
            if (controller == null) { Clear(); return null; }
            // Game-thread reads only. The public Projectiles iterator changes
            // m_Updating, even when nested inside an existing native iteration.
            var active = ((HashSet<Projectile>)Active.GetValue(controller)).FirstOrDefault(Unresolved);
            if (active != null) return active;
            var queued = ((List<Projectile>)Pending.GetValue(controller)).FirstOrDefault(Unresolved);
            pending = queued != null;
            return queued;
        }

        internal static Projectile FirstUnresolvedProjectile(out bool pending) =>
            FirstUnresolvedProjectile(Game.Instance?.ProjectileController, out pending);

        internal static Projectile[] CaptureUnresolvedProjectiles(ProjectileController controller)
        {
            if (controller == null) return new Projectile[0];
            return ((HashSet<Projectile>)Active.GetValue(controller))
                .Concat((List<Projectile>)Pending.GetValue(controller)).Distinct().Where(Unresolved).ToArray();
        }

        // Native spell delivery and spreading effects may outlive UnitUseAbility.
        // Observe their controller-owned process; never advance or reconstruct it.
        internal static bool HasUnresolvedAbilities() => HasUnresolvedAbilities(Game.Instance?.AbilityExecutor);
        internal static bool HasUnresolvedAbilities(AbilityExecutionController controller) =>
            FirstUnresolvedAbility(controller) != null;
        internal static AbilityExecutionProcess FirstUnresolvedAbility(AbilityExecutionController controller) =>
            controller == null ? null : ((List<AbilityExecutionProcess>)Abilities.GetValue(controller)).FirstOrDefault(p => !p.IsEnded);
        internal static AbilityExecutionProcess FirstUnresolvedAbility() => FirstUnresolvedAbility(Game.Instance?.AbilityExecutor);

        // The exact original executor may own a process before RuleCastSpell or
        // UnitUseAbility receives it. Read only; no tick, removal or state write.
        internal static AbilityExecutionProcess[] CaptureAbilities(AbilityExecutionController controller, AbilityExecutionContext context) =>
            ((List<AbilityExecutionProcess>)Abilities.GetValue(controller)).Where(p => ReferenceEquals(p.Context, context)).ToArray();

        internal static bool CommandNeedsSettlement(UnitCommand command) => Unsettled(command) && !IsStrandedByFinalDeath(command);

        private static bool Unsettled(UnitCommand command) =>
            command != null && !command.IsFinished && command.GetType() != typeof(UnitMoveContiniously) &&
            // The mounted wrapper starts to own approach before UnitAttack.OnStart.
            // Match native unmounted approach: position/debt can snapshot until
            // the real attack sequence begins; never classify its effects as movement.
            (!(command is MountedPairAttackCommand mounted) || mounted.NativeSequenceStarted) &&
            (command.IsRunning || command is UnitAttackOfOpportunity || IsCommittedTouchDelivery(command));

        // X05: native death interrupts a unit's commands, but UnitCommands.InterruptAll skips one that has acted while its
        // animation still plays (the space between two hits of a full attack) and then also leaves the queue behind it.
        // UnitLifeController repeats that interruption every tick only until the unit is finally dead. UnitActionController,
        // the only caller that ticks commands or takes them from the queue, never visits a dead unit. A finally dead unit's
        // commands are therefore never started, ticked, finished or removed again: nothing they still owed can be delivered,
        // a charged reaction or a held touch included, and commands are not part of a save. They are not effects in flight.
        // Life state decides, never a name, time, visibility or the acted flag: a living, unconscious or not yet finally dead
        // unit's command still holds the save. Projectiles and ability processes already launched keep their own terms, and
        // the mounted attack wrapper is ended by its own pair's death cleanup.
        internal static bool IsStrandedByFinalDeath(UnitCommand command)
        {
            if (!Unsettled(command) || command is MountedPairAttackCommand) return false;
            var executor = command.Executor;
            var state = executor?.Descriptor?.State;
            return state != null && state.IsDead && state.IsFinallyDead && executor.Commands != null &&
                (System.Array.IndexOf(executor.Commands.Raw, command) >= 0 || executor.Commands.Queue.Contains(command));
        }

        internal static UnitCommand[] StrandedCommands(UnitEntityData unit) =>
            unit.Commands.Raw.Concat(unit.Commands.Queue).Where(IsStrandedByFinalDeath).ToArray();

        // Only a resurrection could make a stranded command tick again, and it would then deliver hits the snapshot has
        // already left out. The interruption that native death skipped is therefore completed for exactly these commands,
        // through the native overload that ends and removes the commands it is given, queue included. It spends, refunds and
        // delivers nothing. It raises native events, so the caller must read the world again afterwards.
        internal static void EndStrandedCommands(UnitEntityData unit)
        {
            endedForSave = unit;
            try { unit.Commands.InterruptAll(IsStrandedByFinalDeath); }
            finally { endedForSave = null; }
        }

        // KI03B3: AutoPauseController.HandleUnitCommandDidEnd does one thing: it asks for a pause when a spell was interrupted, if the player
        // wants that. A spell ended above was lost with its caster long ago, so that question alone is not put for it. Nobody's pause is
        // ever taken back: a pause asked for by anything else, at once or in a later tick, stays.
        private static UnitEntityData endedForSave;
        internal static bool IsEndedForSave(UnitCommand command) => endedForSave != null && ReferenceEquals(command?.Executor, endedForSave);

        // X05: the first blow of a battle, struck by or at the party. Party combat begins only once the other side notices,
        // and a blow that is held is never noticed, so waiting for the combat flag would keep the battle from starting.
        // A spell aimed at a unit counts only when that unit is an enemy; aimed at a place, when it harms enemies and does not
        // help allies. The game marks healing as harmful to enemies, for the undead, so that mark alone would let every heal
        // after a fight cost the player a waiting save. A burst around its caster cannot be told from a healing channel: held.
        internal static bool OpensBattle(UnitCommand command)
        {
            var executor = command.Executor;
            var target = command.TargetUnit;
            if (executor == null || !executor.IsPlayerFaction && (target == null || !target.IsPlayerFaction)) return false;
            if (command is UnitAttack) return target != null;
            return command is UnitUseAbility cast && cast.Spell != null &&
                (target != null ? executor.IsEnemy(target) : cast.Spell.Blueprint.EffectOnEnemy == AbilityEffectOnUnit.Harmful &&
                    cast.Spell.Blueprint.EffectOnAlly != AbilityEffectOnUnit.Helpful);
        }

        // Native reaction debt is charged when Run queues this command, before
        // Start. It must be allowed to deliver before a save can snapshot it.
        internal static bool MayStartDuringWait(UnitCommand command) =>
            command is UnitAttackOfOpportunity || IsCommittedTouchDelivery(command);

        // AbilityEffectStickyTouch spends the source spell, creates the actor's
        // native UnitPartTouch and queues its exact Ability.Data for delivery.
        // This is the second half of that commitment, not a new selected spell.
        internal static bool IsCommittedTouchDelivery(UnitCommand command) =>
            command is UnitUseAbility cast && !cast.IsFinished && cast.Spell != null &&
            ReferenceEquals(cast.Spell, cast.Executor?.Get<UnitPartTouch>()?.Ability?.Data);

        private static bool Unresolved(Projectile projectile) =>
            !projectile.Cleared && !completed.TryGetValue(projectile, out var marker);

        // Read-only descriptions for the deferred-save diagnostics. Field and
        // property reads only: nothing here ticks, removes, enumerates through a
        // native iterator or keeps a reference past the call.
        internal static string NameOf(UnitEntityData unit) =>
            unit == null ? "<none>" : (unit.CharacterName ?? "<unnamed>") + "(" + (unit.UniqueId ?? "?") + ")";

        // UnityEngine.Object.name is an engine internal call. Read it only for a
        // real asset and never inlined into the describers, so the describers
        // themselves stay callable (and testable) wherever the asset is absent.
        internal static string AssetName(UnityEngine.Object asset, string absent) =>
            ReferenceEquals(asset, null) ? absent : ReadAssetName(asset) ?? absent;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string ReadAssetName(UnityEngine.Object asset) => asset.name;

        internal static string DescribeTarget(Kingmaker.Utility.TargetWrapper target)
        {
            if (target == null) return "<none>";
            return target.Unit != null ? NameOf(target.Unit) : "point";
        }

        internal static string SummarizeProjectile(Projectile projectile) =>
            (projectile.Launcher?.CharacterName ?? "an unknown launcher") + "'s " + AssetName(projectile.Blueprint, "unnamed") + " projectile";

        internal static string DescribeProjectile(Projectile projectile, bool pending) =>
            "blueprint=" + AssetName(projectile.Blueprint, "<none>") + "; launcher=" + NameOf(projectile.Launcher) +
            "; target=" + DescribeTarget(projectile.Target) + "; membership=" + (pending ? "pending" : "active") +
            "; isHit=" + projectile.IsHit + "; cleared=" + projectile.Cleared + "; hitObserved=" +
            completed.TryGetValue(projectile, out var marker) + "; passedTime=" + projectile.PassedTime.ToString("0.00") +
            "; timeAfterHit=" + projectile.TimeAfterHit.ToString("0.00");

        // The refusing condition without timing (see ConditionOfReadiness).
        internal static string ConditionOfProjectile(Projectile projectile, bool pending) =>
            "membership=" + (pending ? "pending" : "active") + "; isHit=" + projectile.IsHit + "; cleared=" + projectile.Cleared +
            "; hitObserved=" + completed.TryGetValue(projectile, out var marker);

        internal static string ConditionOfCommand(UnitCommand command, bool queued) =>
            "ownership=" + (queued ? "queue" : "raw") + "; started=" + command.IsStarted + "; running=" + command.IsRunning +
            "; acted=" + command.IsActed + "; finished=" + command.IsFinished + "; result=" + command.Result +
            (command is MountedPairAttackCommand mounted ? "; mountedNativeSequence=" + mounted.NativeSequenceStarted : string.Empty) +
            "; " + DescribeLife(command.Executor);

        // X05: whether anything can still tick the executor's command. The incident's log could not tell. A command advances
        // only if the unit is awake (UnitActionController visits no other), the controller's own test accepts it, and its body
        // is neither under physics control nor getting up.
        private static string DescribeLife(UnitEntityData executor)
        {
            var state = executor?.Descriptor?.State;
            if (state == null) return "life=<none>";
            var life = "life=" + state.LifeState + "; finallyDead=" + state.IsFinallyDead + "; inGame=" + executor.IsInGame;
            try { life += "; actionTick=" + ActionTick.Accepts(executor); } catch (Exception) { life += "; actionTick=<unknown>"; }
            try { life += "; awake=" + IsAwake(executor); } catch (Exception) { life += "; awake=<unknown>"; }
            try { return life + "; body=" + DescribeBody(executor); } catch (Exception) { return life + "; body=<unknown>"; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool IsAwake(UnitEntityData unit) => Game.Instance.State.AwakeUnits.Contains(unit);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string DescribeBody(UnitEntityData unit)
        {
            var view = unit.View;
            if (ReferenceEquals(view, null)) return "<no view>";
            return view.RigidbodyController && view.RigidbodyController.IsControllingRigidbody ? "physics" : view.IsGetUp ? "gettingUp" : "free";
        }

        // The native decision itself, which reads the unit and nothing else. Its own class: a changed signature may only cost
        // this text.
        private static class ActionTick
        {
            private static readonly Func<UnitEntityData, bool> Test = (Func<UnitEntityData, bool>)Delegate.CreateDelegate(
                typeof(Func<UnitEntityData, bool>), new Kingmaker.Controllers.Units.UnitActionController(),
                typeof(Kingmaker.Controllers.Units.UnitActionController).GetMethod("ShouldTickOnUnit",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
            internal static bool Accepts(UnitEntityData unit) => Test(unit);
        }

        internal static string SummarizeAbility(AbilityExecutionProcess process)
        {
            var context = process.Context;
            return AssetName(context?.AbilityBlueprint, "an unnamed ability") + " cast by " + (context?.Caster?.CharacterName ?? "an unknown caster");
        }

        internal static string DescribeAbility(AbilityExecutionProcess process)
        {
            var context = process.Context;
            return "ability=" + AssetName(context?.AbilityBlueprint, "<none>") + "; caster=" + NameOf(context?.Caster) +
                "; ended=" + process.IsEnded + "; context=" + (context == null ? "<none>" :
                    RuntimeHelpers.GetHashCode(context).ToString("x8"));
        }

        internal static string SummarizeCommand(UnitCommand command) =>
            (command.Executor?.CharacterName ?? "an unknown unit") + "'s " + command.GetType().Name;

        internal static string DescribeCommand(UnitEntityData owner, UnitCommand command, bool queued)
        {
            var mounted = command as MountedPairAttackCommand;
            return "type=" + command.GetType().FullName + "; owner=" + NameOf(owner) + "; executor=" + NameOf(command.Executor) +
                "; ownership=" + (queued ? "queue" : "raw") + "; slot=" + command.Type + "; target=" + DescribeTarget(command.Target) +
                "; started=" + command.IsStarted + "; running=" + command.IsRunning + "; acted=" + command.IsActed +
                "; finished=" + command.IsFinished + "; result=" + command.Result + "; sinceStart=" +
                command.TimeSinceStart.ToString("0.00") + "s; reaction=" + (command is UnitAttackOfOpportunity) +
                "; committedTouch=" + IsCommittedTouchDelivery(command) +
                (mounted == null ? string.Empty : "; mountedNativeSequence=" + mounted.NativeSequenceStarted) +
                "; " + DescribeLife(command.Executor);
        }
    }
}
