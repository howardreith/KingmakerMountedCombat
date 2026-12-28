// scripts/Test-MountedRangedMovementBehavior.ps1 replaces the method markers with
// production callbacks. The game, installed blueprints and unrelated controllers
// are stand-ins. The pair registry, movement readers and rule handler are real.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;
using UnityEngine;

namespace UnityEngine
{
    static class Time { public static int frameCount; }
    struct Vector3 { public float x, y, z; }
    class Transform { public Vector3 position; }
}

namespace Kingmaker.View
{
    class UnitEntityView
    {
        internal UnitEntityData EntityData;
        internal UnitMovementAgent MovementAgent;
    }

    class UnitMovementAgent
    {
        internal UnitEntityView Unit;
        internal bool IsCharging;
        internal readonly Transform transform = new Transform();
        private bool m_IsInForceMode;
        internal bool Forced { get => m_IsInForceMode; set => m_IsInForceMode = value; }
    }
}

namespace TurnBased.Controllers
{
    class CombatController
    {
        internal static bool IsTurnBased;
        internal static bool IsInTurnBasedCombat() => IsTurnBased;
        internal int RoundNumber = 8;
        internal TimeSpan RoundStartTime = TimeSpan.Zero;
    }
}

namespace Kingmaker.Enums { enum WeaponCategory { Longbow, Ray, Touch, KineticBlast, Bomb } }
namespace Kingmaker.GameModes { enum GameModeType { Default, Pause, Cutscene } }
namespace Kingmaker
{
    class Game
    {
        internal static Game Instance = new Game();
        internal readonly Player Player = new Player();
        internal bool IsPaused;
        internal GameModeType CurrentMode;
        internal readonly Clock TimeController = new Clock();
        internal readonly CombatController TurnBasedCombatController = new CombatController();
    }
    class Player { internal bool IsInCombat = true; }
    class Clock { internal float GameDeltaTime; }
}

namespace Kingmaker.EntitySystem.Entities
{
    class UnitEntityData
    {
        internal readonly string UniqueId = Guid.NewGuid().ToString("N");
        internal bool IsInCombat = true;
        internal readonly UnitCommands Commands = new UnitCommands();
        internal readonly Descriptor Descriptor = new Descriptor();
        internal readonly UnitEntityView View;
        internal UnitEntityData()
        {
            View = new UnitEntityView { EntityData = this };
            View.MovementAgent = new UnitMovementAgent { Unit = View };
        }
    }
    class Descriptor { internal readonly Progression Progression = new Progression(); }
    class Progression { internal readonly FeatureList Features = new FeatureList(); }
    class FeatureList : HashSet<object> { internal bool HasFact(object item) => Contains(item); }
}

namespace Kingmaker.UnitLogic.Commands.Base
{
    abstract class UnitCommand
    {
        internal UnitEntityData Executor;
        internal bool Cutscene, CreatedByPlayer, IsStarted, IsFinished, IsMoveUnit;
        internal object AiAction;
    }
}
namespace Kingmaker.UnitLogic.Commands
{
    class UnitMoveTo : UnitCommand { }
    class UnitUseAbility : UnitCommand { }
    class UnitAttack : UnitCommand
    {
        internal UnitEntityData TargetUnit;
        internal readonly AttackHandInfo PlannedAttack = new AttackHandInfo();
    }
    class AttackHandInfo { internal Kingmaker.RuleSystem.Rules.Weapon Weapon; }
    class UnitCommands
    {
        internal UnitCommand Move, Standard;
        internal UnitCommand[] Raw => new[] { Move, Standard };
        internal readonly LinkedList<UnitCommand> Queue = new LinkedList<UnitCommand>();
    }
}

namespace Kingmaker.Blueprints.Facts { class Fact { } }
namespace Kingmaker.PubSubSystem
{
    interface IGlobalRulebookHandler<T> { void OnEventAboutToTrigger(T evt); void OnEventDidTrigger(T evt); }
    interface IPartyCombatHandler { void HandlePartyCombatStateChanged(bool inCombat); }
    interface IUnitCombatHandler { void HandleUnitLeaveCombat(UnitEntityData unit); void HandleUnitJoinCombat(UnitEntityData unit); }
    static class EventBus
    {
        private static readonly HashSet<object> subscribers = new HashSet<object>();
        internal static void Subscribe(object handler) => subscribers.Add(handler);
        internal static void Unsubscribe(object handler) => subscribers.Remove(handler);
        internal static void Raise<T>(Action<T> deliver)
        {
            foreach (var handler in subscribers.OfType<T>()) deliver(handler);
        }
    }
}

namespace Kingmaker.RuleSystem
{
    static class Rulebook { internal static readonly Context CurrentContext = new Context(); }
    class Context { internal object PreviousEvent; }
}
namespace Kingmaker.RuleSystem.Rules
{
    class Rule
    {
        internal UnitEntityData Initiator;
        internal UnitEntityData Target;
        internal Weapon Weapon;
    }
    class RuleAttackWithWeapon { internal bool IsAttackOfOpportunity; }
    class RuleAttackRoll : Rule
    {
        internal RuleCalculateAttackBonus AttackBonusRule;
        internal RuleAttackWithWeapon RuleAttackWithWeapon;
    }
    class RuleCalculateAttackBonus : Rule
    {
        internal readonly List<BonusSource> BonusSources = new List<BonusSource>();
        internal void AddBonus(int value, Fact source) => BonusSources.Add(new BonusSource { Bonus = value, Source = source });
    }
    class BonusSource { internal int Bonus; internal Fact Source; }
    class Weapon { internal Descriptor Wielder; internal readonly Blueprint Blueprint = new Blueprint(); }
    class Blueprint
    {
        internal string name = "Longbow";
        internal bool IsRanged = true, IsNatural;
        internal WeaponCategory Category = WeaponCategory.Longbow;
    }
}

namespace KingmakerMountedCombat.Integration
{
    sealed class HorseCompanionBlueprintService
    {
        internal readonly object MountedArcheryFeature = new object();
        internal bool Available = true;
        internal bool IsMountedArcheryAvailable() => Available;
        internal readonly Fact MountedRangedMovementSource = new Fact(), MountedRangedMovementReducedSource = new Fact();
    }

    class Lifecycle : IUnitCombatHandler, IPartyCombatHandler
    {
        private MountedWorldService service => PatchBridge.World;
        private MountedPersistenceService persistence => PatchBridge.Persistence;
        private bool IsPairUnit(UnitEntityData unit) => service.ResolveActorOwner(unit) != null;
        private enum NativeLifecycleBoundary { CombatEnded, CombatStarted }
        private void Observe(NativeLifecycleBoundary boundary, string description) { }
        private void VisitCombatOwners(Action<GameMountedRelationshipService> action) => service.Visit(pair => action(pair.Relationship));
        /* HandleUnitJoinCombat */
        /* HandleUnitLeaveCombat */
        /* HandlePartyCombatStateChanged */
    }

    // A rider's ability can delegate the approach to a player-marked move on the mount.
    sealed class MountedCarriedApproach
    {
        internal UnitCommand Command;
        internal UnitMoveTo DelegatedMove;
        internal bool IsLive => !Command.IsFinished;
    }

    sealed class GameMountedRelationshipService
    {
        internal GameMountedRelationshipService CombatOwner => this;
        private GameMountedRelationshipService relationship => this;
        internal GameMountedRelationshipService Interactions => this;
        internal MountedCarriedApproach approach;
        private bool HasLiveApproach => approach != null && approach.IsLive;
        /* CommandCarriedBy */
        internal int Cancellations;
        internal void Cancel(string reason) => Cancellations++;
        internal readonly UnitEntityData Rider = new UnitEntityData(), Mount = new UnitEntityData();
        internal MountedPair MountingInstance;
        internal RelationshipState State = RelationshipState.Mounted;
        internal void MountAgain() => MountingInstance = new MountedPair(Rider.UniqueId, Mount.UniqueId);
        internal void BeginNativeMovementUpdate() { }

        private GameMountedRelationshipService coordinator => this;
        internal bool nativeTurnBasedExitAiLeaseReassertionPending, nativeTurnBasedExitUiLeaseRestorePending;
        internal int NativeTurnBasedExitAiLeaseReassertionArmedCount, NativeTurnBasedExitUiLeaseRestoreArmedCount;
        internal string NativeTurnBasedExitAiLeaseReassertionResult, NativeTurnBasedExitUiLeaseRestoreResult;
        /* ObserveNativeTurnBasedModeChanged */
    }

    class MountedPairServices
    {
        internal readonly GameMountedRelationshipService Relationship = new GameMountedRelationshipService();
        internal UnitEntityData AdmissionRider, AdmissionMount;
        internal object AdmissionSession;
        internal bool PairedLifecycleEnabled => true;
        internal PairedActivation<UnitEntityData, object> activation;
        /* CurrentPairedGrant */
    }

    class MountedWorldService
    {
        private readonly List<MountedPairServices> pairs = new List<MountedPairServices>();
        private readonly MountedPairRegistry<UnitEntityData, GameMountedRelationshipService> Registry =
            new MountedPairRegistry<UnitEntityData, GameMountedRelationshipService>(actor => actor.UniqueId);
        internal readonly UnifiedMountedTurnCoordinator UnifiedTurn;
        internal MountedWorldService() { UnifiedTurn = new UnifiedMountedTurnCoordinator(this); }
        internal int PairCount => pairs.Count;
        internal MountedPairServices PairAt(int index) => pairs[index];
        internal GameMountedRelationshipService ResolveActorOwner(UnitEntityData unit) => Registry.FindActive(unit)?.Boundary;
        private MountedPairServices Find(GameMountedRelationshipService owner) => pairs.SingleOrDefault(p => p.Relationship == owner);
        internal void Visit(Action<MountedPairServices> action) { foreach (var pair in pairs) action(pair); }
        /* ForActor */

        internal GameMountedRelationshipService AddPair()
        {
            var pair = new MountedPairServices();
            var owner = pair.Relationship;
            owner.MountAgain();
            pair.AdmissionMount = owner.Mount;
            pair.AdmissionRider = owner.Rider;
            pair.AdmissionSession = Game.Instance.Player;
            if (!Registry.TryReserve(Game.Instance.Player, "encounter", owner.Rider, owner.Mount, 1, owner,
                () => false, () => true, () => true, out var reservation, out var refusal))
                throw new InvalidOperationException(refusal);
            Registry.Commit(reservation);
            pairs.Add(pair);
            return owner;
        }
    }

    // Supply an allocation as input to the production turn reader. Expiring
    // native allocations and preparing turns are outside this test.
    internal sealed partial class MountedMovementStateAdapter
    {
        internal class Allocation
        {
            internal object Controller;
            internal long RoundStart;
            internal int Round;
            internal string GrantIdentity;
            internal MountedMovementState Movement;
        }
        private static readonly FieldInfo ForceModeField = typeof(UnitMovementAgent).GetField("m_IsInForceMode", BindingFlags.Instance | BindingFlags.NonPublic);
        internal readonly Dictionary<UnitEntityData, Allocation> allocations = new Dictionary<UnitEntityData, Allocation>();
        private void MaintainLifetimes() { }
    }

    class UnifiedMountedTurnCoordinator
    {
        private readonly MountedWorldService world;
        private readonly MountedMovementStateAdapter movementState = new MountedMovementStateAdapter();
        private bool disposed => false;
        private bool PairedLifecycleEnabled => true;
        internal UnifiedMountedTurnCoordinator(MountedWorldService world) { this.world = world; }
        private MountedPairServices Find(UnitEntityData rider) => world.ForActor(rider);
        /* TryReadCurrentMountTravel */

        internal void Grant(GameMountedRelationshipService pair, float travel, float step = 0f, float force = 0f, bool stale = false)
        {
            var activation = new PairedActivation<UnitEntityData, object>(pair.Rider, pair.Mount);
            Find(pair.Rider).activation = activation;
            var boundary = new object();
            activation.Begin(boundary);
            activation.BeginActorPreparation(pair.Rider, boundary);
            activation.BeginActorPreparation(pair.Mount, boundary);
            var controller = Game.Instance.TurnBasedCombatController;
            movementState.allocations[pair.Mount] = new MountedMovementStateAdapter.Allocation
            {
                Controller = controller, Round = controller.RoundNumber, RoundStart = controller.RoundStartTime.Ticks,
                GrantIdentity = stale ? "stale" : activation.Identity,
                Movement = new MountedMovementState { TimeMoved = travel, TimeStepped = step, TimeForced = force }
            };
        }
    }

    class MountedPersistenceService
    {
        internal void ObservePartyCombat(bool fighting) { }
        internal bool CombatRestorationPending;
        internal void AdvancePendingRangedTravel(int frame, float delta) { }
        internal void ClearPendingRangedTravel() { }
    }
    static class PatchBridge
    {
        internal static MountedWorldService World;
        internal static GameMountedRelationshipService Service => null;
        internal static readonly MountedPersistenceService Persistence = new MountedPersistenceService();
    }
    static class Hooks
    {
        /* NativeMovementUpdatePrefix */
        /* RangedMovementPrefix */
        /* RangedMovementPostfix */
    }
}
