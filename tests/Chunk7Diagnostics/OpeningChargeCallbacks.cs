// Offline facades supply native slots, game time, a paid execution process and geometry.
// The owner, shell iterator, admission policy, queue decisions, compensation and
// update callbacks are extracted from the reviewed sources by Test-OpeningChargeCallbacks.
using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;
using Kingmaker.Controllers.Combat;
using TurnBased.Controllers;
using Kingmaker;
using Kingmaker.UI.SettingsUI;

namespace KingmakerMountedCombat.Domain
{
    public enum MountedCombatRejectionCode
    {
        FeatureDisabled, RelationshipInvalidated, WrongActorOrSelection, LifecycleBoundary, WrongActionState,
        NotInCombat, TargetInvalid, TargetNotVisible, TargetNotHostile, TargetNotAttackable, NoEligibleWeapon,
        MountedRangedUnsupported, AlreadyActiveCommand, WrongTurn, OutsideSupportedRange, NoPath, CommandAdmissionFailure
    }
}
namespace Kingmaker.Controllers.Combat
{
    class UnitCombatState
    {
        public UnitEntityData Unit;
        public int AttackOfOpportunityCount = 1;
        public UnitEntityData ManualTarget;
        public bool CanActInCombat;
    }
}
namespace TurnBased.Controllers
{
    // The native answers the opener reads: the running turn and the unit native lets open the battle.
    class TurnController { public UnitEntityData Unit; public bool IsActing; }
    class CombatController
    {
        public static bool IsInTurnBasedCombat() => Game.Instance.Turn;
        public TurnController CurrentTurn;
        public bool Surprise;
        public bool IsSurprising(UnitEntityData unit) => Surprise;
    }
}
namespace Kingmaker.UI.SettingsUI
{
    class SettingsRoot
    {
        public static readonly SettingsRoot Instance = new SettingsRoot();
        public SettingsRoot EnableTurnBasedMode => this;
        public bool CurrentValue => Game.Instance.TurnSetting;
    }
}
namespace Kingmaker.PubSubSystem
{
    interface IUnitMakeOffensiveActionGlobalHandler { void HandleUnitMakeOffensiveAction(UnitEntityData unit, UnitEntityData target); }
    interface IUnitMakeOffensiveActionHandler { void HandleUnitMakeOffensiveAction(UnitEntityData target); }
    static class EventBus
    {
        sealed class Notices : IUnitMakeOffensiveActionGlobalHandler, IUnitMakeOffensiveActionHandler
        {
            public UnitEntityData Subject;
            public void HandleUnitMakeOffensiveAction(UnitEntityData unit, UnitEntityData target) => Game.Instance.Notices.Add(Tuple.Create("global",unit,target));
            public void HandleUnitMakeOffensiveAction(UnitEntityData target) => Game.Instance.Notices.Add(Tuple.Create("unit",Subject,target));
        }
        public static void RaiseEvent<T>(Action<T> raise) where T : class => raise((T)(object)new Notices());
        public static void RaiseEvent<T>(UnitEntityData subject, Action<T> raise) where T : class => raise((T)(object)new Notices { Subject = subject });
    }
}
namespace Kingmaker.GameModes { enum GameModeType { Default, Pause } }
namespace Kingmaker
{
    class Game
    {
        public static Game Instance;
        public PlayerFacts Player = new PlayerFacts();
        public bool Turn, TurnSetting;
        public readonly CombatController TurnBasedCombatController = new CombatController();
        public readonly List<Tuple<string,UnitEntityData,UnitEntityData>> Notices = new List<Tuple<string,UnitEntityData,UnitEntityData>>();
        public GameModes.GameModeType CurrentMode;
        public Game TimeController => this;
        public TimeSpan GameTime;
        public float GameDeltaTime = 0.5f;
    }
}
class Time { public static int frameCount; }
class PlayerFacts { public bool IsInCombat; }
class SelectionManager { public static SelectionManager Instance = new SelectionManager(); public readonly List<object> SelectedUnits = new List<object> { new object() }; }
class UnitEntityData
{
    public UnitCommands Commands = new UnitCommands();
    public UnitCombatState CombatState = new UnitCombatState();
    public UnitEntityData() { CombatState.Unit = this; }
    public UnitEntityData Unit => this;
    public string UniqueId = "unit";
    public bool IsInState = true, IsVisibleForPlayer = true, IsConscious = true, IsFinallyDead, IsInCombat;
    public UnitEntityData Descriptor => this;
    public UnitEntityData State => this;
    public bool IsEnemy(UnitEntityData target) => true;
    public bool CanAttack(UnitEntityData target) => IsConscious;
}
class UnitCommands
{
    public LinkedList<UnitCommand> Queue = new LinkedList<UnitCommand>();
    public UnitCommand Standard;
    public bool Empty => Standard == null;
    public UnitCommand GetCommand(int type) => Standard;
    public bool Locked;
    public bool HasUniterrapitble() => Locked;
    public bool Contains(UnitCommand c) => Standard == c;
    public Controller Combat;
    public UnitEntityData Owner;
    public int Immediate, Promotions, Clears;
    // Installed 060026BB -> B9. Only an occupied slot takes B8.
    public void AddToQueueFirst(UnitCommand command) => AddToQueueOrRun(command,true);
    public void AddToQueueOrRun(UnitCommand command, bool first)
    {
        if (!Combat.AdmitChargeEnqueueOrRun(this,command,first)) return;
        if (GetCommand(command.Type) == null) { Run(command,false,false); return; }
        if (!Combat.AdmitChargeCommand(this,command,MountedChargeRequestRoute.Enqueue)) return;
        if (command.Executor == null) command.Init(Owner);
        if (first) Queue.AddFirst(command); else Queue.AddLast(command);
    }
    // No previous command to merge, no special handler or slot lock.
    void Run(UnitCommand command, bool fromQueue, bool doNotClearQueue)
    {
        var route = fromQueue ? MountedChargeRequestRoute.QueuePromotion : MountedChargeRequestRoute.Run;
        if (!Combat.AdmitChargeCommand(this,command,route)) return;
        if (!fromQueue)
        {
            Immediate++;
            if (command.Executor == null) command.Init(Owner);
            if (!doNotClearQueue) { Clears++; Queue.Clear(); }
        }
        else Promotions++;
        Standard = command;
    }
    public void Promote()
    {
        if (Standard != null || Queue.Count == 0) return;
        var command = Queue.First.Value;
        Queue.RemoveFirst();
        Run(command,true,false);
    }
    public void InterruptAll(Func<UnitCommand,bool> match)
    {
        if (Standard != null && match(Standard)) { Standard.Interrupt(false); Standard = null; }
        foreach (var c in Queue.Where(match).ToArray()) { c.Interrupt(false); Queue.Remove(c); }
    }
}
class UnitAttackOfOpportunity : UnitCommand { }
class OrdinaryFollowUp : UnitCommand
{
    public UnitEntityData Target;
    public int Acts;
    // Only the admitted command on its native slot can reach the act callback.
    public void OnAct(UnitCommands commands)
    {
        if (commands.Standard != this || IsStarted || IsFinished || Executor != commands.Owner) return;
        IsStarted = IsActed = true;
        Acts++;
    }
}
class UnitCommand
{
    public enum ResultType { None, Interrupt, Success }
    public object AiAction;
    public bool IsStarted, IsActed, IsFinished;
    public int Type;
    public UnitEntityData Executor;
    public ResultType Result;
    public void Interrupt(bool unused) { IsFinished = true; Result = ResultType.Interrupt; }
    public void Init(UnitEntityData actor) { Executor = actor; }
}
class UnitUseAbility : UnitCommand
{
    public UnitUseAbility Spell => this;
    public UnitUseAbility Blueprint => this;
    public string AssetGuid => NativeMountedControlService.MountedChargeAbilityGuid;
    public UnitEntityData Caster => Executor;
    public TargetWrapper Target;
    public AbilityExecutionProcess ExecutionProcess;
    // Installed UnitUseAbility.OnAction and OnTick: only the shared component's answer tells an ability that outlives its action
    // from one that does not, and only as long as it answers so does the end of the delivery end the ability.
    public void NativeAct(bool engages) { IsActed = true; if (!engages) { IsFinished = true; Result = ResultType.Success; } }
    public void NativeTick(bool engages) { if (!IsFinished && engages && ExecutionProcess.IsEnded) { IsFinished = true; Result = ResultType.Success; } }
}
class AbilityExecutionProcess { public AbilityExecutionContext Context; public bool IsEnded; }
class RuleCastSpell : AbilityExecutionProcess { public AbilityExecutionProcess ExecutionProcess; }
class AbilityExecutionController { }
class AbilityExecutionContext { public UnitEntityData Caster; }
class TargetWrapper { public UnitEntityData Unit; }
class AbilityDeliveryTarget { public AbilityDeliveryTarget(TargetWrapper target) { } }
enum MountedAttackEndCause { Replaced, Cancelled }
class MountedPairAttackCommand : UnitCommand
{
    public bool OwnsChargeCarrier(UnitCommand command) => false;
    public bool ChargeCarrierDrained = true, ChargeCleanupComplete = true, ChargeLeaseRestored = true;
    public string ChargeCleanupDebt;
    public void RecordEndCause(MountedAttackEndCause cause, string text) { }
    public void RequestChargeCleanup() { }
    public void TryDrainChargeCarrier() { }
    public void TryDischargeChargeCleanupDebt() { }
}
class NativeSaveEffectBoundary
{
    public static AbilityExecutionProcess[] CaptureAbilities(object executor, object context) => new AbilityExecutionProcess[0];
}
class MountedChargeAdmissionFault { public static void FireCleanup(string step) { } }
enum MountedPairOwnershipState { Active }
class MountedPairOwner<T,U> { public MountedPairOwnershipState State; }
public enum RelationshipState { Mounted }
class GameMountedRelationshipService
{
    public RelationshipState State => RelationshipState.Mounted;
    public UnitEntityData Rider = new UnitEntityData(), Mount = new UnitEntityData();
    public long MountedPairGeneration = 1;
    public GameMountedRelationshipService Ownership => this;
    public World World;
    readonly MountedPairOwner<UnitEntityData,GameMountedRelationshipService> registration = new MountedPairOwner<UnitEntityData,GameMountedRelationshipService>();
    public bool IsExactActivePairUnit(UnitEntityData unit) => unit == Rider;
    public bool Owns(object owner) => owner == registration;
    public MountedPairOwner<UnitEntityData,GameMountedRelationshipService> FindActive(UnitEntityData unit) => registration;
}
abstract class Ability { public abstract IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target); }
class Delivery : Ability { /*DELIVERY*/ }
enum NativeMountedControlKind { MountedCharge, MountCompanion, Dismount }
enum MountedCombatClickResult { NotHandled, HandledAccepted, HandledRejected }
class DispatchRefusal { public NativeMountedControlKind Kind; public string CasterId, TargetId, Reason; }
class MountedPlayerActionController { public string LastFeedback; }
class Log { public void Info(string text) { } }
class World
{
    readonly Controller[] pairs;
    public World(params Controller[] all) { pairs = all; }
    Controller[] PairSnapshot => pairs;
    public Exception[] Visit(Action<Controller> action) { foreach (var pair in pairs) action(pair); return new Exception[0]; }
    /*HELD*/
}
class NativeMountedAbilityBridge { public static NativeMountedControlService Service; }

class NativeMountedControlService
{
    public const string MountedChargeAbilityGuid = "shell";
    readonly Controller owner;
    public NativeMountedControlService(Controller controller) { owner = controller; }
    public int Attempts, Delivered;
    public bool WaitForOpeningCharge(UnitEntityData rider, UnitEntityData target, AbilityExecutionContext context) =>
        owner.WaitForOpeningCharge(rider,target,context);
    public bool TryDispatch(NativeMountedControlKind kind, UnitEntityData rider, UnitEntityData target, AbilityExecutionContext context)
    {
        if (Attempts++ != 0) return false;
        if (owner.Dispatch(rider,target,context) != MountedCombatClickResult.HandledAccepted) { RejectDispatch(kind,rider,target,null,null,owner); return false; }
        Delivered++;
        return true;
    }
    readonly Log logger = new Log();
    int DispatchRejectedCount;
    DispatchRefusal LastDispatchRefusal;
    string DescribeRefusal(NativeMountedControlKind kind, UnitEntityData caster, UnitEntityData target) => "The mounted control target is no longer valid.";
    void RaiseWarning(string message) => owner.Warnings.Add(message);
    /*REJECT*/
}
class Controller
{
    /*OWNER*/
    readonly GameMountedRelationshipService relationship = new GameMountedRelationshipService();
    Controller settings => this;
    Controller pairedCommandScheduler => this;
    bool ChargeSerializationBusy, ChargeNativeBoundaryPending, ChargeNativeWorldLoading, disposed;
    bool EnableMountedCharge = true, EnableUnsafeMovementExperiment = true, routeClear = true;
    bool LastChargeCompensationComplete, LastChargeCompensationCommandResident, LastChargeCompensationLeaseRestored, LastChargeCompensationActiveCommandCleared;
    public string LastFeedback; string LastChargeCompensation, LastChargeCompensationUnmet;
    object LastDrainedChargeOwnership;
    // Which orders wait is the engine-bound classification; when one does is the production decision.
    bool playersOrder; readonly List<UnitCommand> held = new List<UnitCommand>();
    bool WaitsForCharge(UnitCommands container, UnitCommand command, MountedChargeRequestRoute route, bool attackWaiting) =>
        MountedChargeRequestPolicy.WaitsForCharge(route, playersOrder ? MountedChargeOrderKind.Order : MountedChargeOrderKind.Passing, true, attackWaiting);
    void HoldForCharge(UnitCommands container, UnitCommand command, bool mountContainer) { held.Add(command); }
    MountedPairAttackCommand activeCommand, finishedCommandPendingSweep, chargeMountStrike;
    public readonly List<string> Logs = new List<string>();
    void TryLog(Func<string> message) { Logs.Add(message()); }
    static string DescribeOpening(ChargeOwner owner) => "facts";
    readonly Log logger = new Log();
    static string DescribeChargeRequest(MountedChargeRequest request) => "";
    int MountedChargeRefusedCount;
    string LastMountedChargeRefusal;
    MountedCombatRejectionCode[] LastRejectionCodes;
    public bool LastMountedChargeRefusalShown;
    public Controller Combat => this;
    /*REFUSE*/
    void TryLogException(string message, Exception ex) { }
    public readonly List<string> Warnings = new List<string>();
    void WarnPlayer(string message, MountedCombatRejectionCode code) { LastFeedback = message; Warnings.Add(message); }
    // Whatever ends a paid charge before its delivery, the player reads one sentence, and never the mod's own words for it.
    bool ToldOnce(string text = null) => Warnings.Count == 1 && !Warnings[0].Contains("Mounted Charge") && !Warnings[0].Contains("native") &&
        (text == null || Warnings[0].Contains(text));
    ChargeOwner drainedCharge;
    bool HasStockAttackIntent, IsChargeFollowThroughOrder;
    // The hand-over itself is engine-bound; the drain must reach it exactly once, after it released the owner.
    public readonly List<string> Finished = new List<string>();
    void FinishDrainedCharge(ChargeOwner owner, string trigger) { Finished.Add((chargeOwner == null) + ":" + trigger); }
    void ResumeChargeNativeBoundaries() { }
    object DescribeChargeOwner(ChargeOwner owner) => null;
    void AbandonRegistration(object command, string reason) { }
    bool HasRegistration(object command) => false;
    sealed class RiderOrders { public void Release(string reason) { } }
    readonly RiderOrders Interactions = new RiderOrders();
    void InterruptOwnedCommand(UnitCommand c, MountedAttackEndCause cause, string message) { c.Interrupt(false); }
    UnitEntityData Rider => relationship.Rider;
    UnitEntityData Horse => relationship.Mount;
    float distance = 10f;
    readonly UnitEntityData enemy = new UnitEntityData();
    MountedChargeRequest CaptureMountedChargeRequest(UnitEntityData rider, UnitEntityData target, AbilityExecutionContext context = null, bool startingChild = false)
    {
        var mount = relationship.Mount;
        var delivering = startingChild || context != null && OwnsChargeDelivery(context);
        /*OPENING_FACTS*/
        return new MountedChargeRequest
        {
            /*OPENING_REQUEST*/
            MountCanMove = true, MountAddressable = true,
            RiderTurn = Game.Instance.TurnBasedCombatController.CurrentTurn?.Unit == Rider,
            TurnActingOrPreparing = Game.Instance.TurnBasedCombatController.CurrentTurn?.IsActing == true,
            FeatureEnabled = true, RelationshipMounted = true, ExactPair = rider == Rider && target == enemy,
            RiderDirectlyControllable = true, TurnBased = Game.Instance.Turn,
            RiderCanActInCombat = Rider.CombatState.CanActInCombat,
            DeliveringOwnShell = delivering, RiderStandardCooldown = delivering ? 6 : 0,
            TargetValid = target.IsConscious, TargetVisible = target.IsVisibleForPlayer, TargetHostile = true,
            TargetAttackable = true, WeaponPresent = true, MountCommandsIdle = true,
            Distance = distance, MinimumRange = 4, MaximumRange = 30, StraightRoute = routeClear
        };
    }
    // The pair's bodies are the game's; everything about the opener above is the production request's own text.
    static bool OpeningPairReady(UnitEntityData rider, UnitEntityData mount, bool delivering) => rider.IsConscious && mount.IsConscious;
    bool EnablePairedActivation = true;
    bool DrainBoundaryOwners(string reason) => TryDrainChargeOwnership(reason);
    // The start of a fight is never held back here, so its rolls are never owed to a save. The Restart scenarios play that.
    bool TellRolledInitiative() => true;
    void ObserveHeldStart() { }
    // The game has told the party of its battle: the production boundary decides what becomes of the charge.
    bool BattleBegins()
    {
        Game.Instance.Player.IsInCombat = true;
        return SettleCombatStart(Game.Instance.TurnBasedCombatController,"native-PartyCombat");
    }
    bool PairedLifecycleEnabled => true;
    Controller combat => this;
    int SharedTurnRetentionCount;
    bool partnerActs;
    bool PartnerHasAction(TurnController turn) => partnerActs;
    void ExtendTurn(TurnController turn, ref bool result)
    {
        /*EXTEND*/
    }
    bool Extended(TurnController turn) { var result = false; ExtendTurn(turn,ref result); return result; }
    // Which orders outside combat the production request lets open a turn-based battle.
    void AdmissionCase()
    {
        Func<string> refusal = () => { var answer = EvaluateMountedChargeRequest(CaptureMountedChargeRequest(Rider,enemy),Rider); return answer.IsAllowed ? null : answer.Reason; };
        var selected = SelectionManager.Instance.SelectedUnits;
        Game.Instance.TurnSetting = true;
        Check(refusal() == null, "a pair outside combat may open a turn-based battle");
        selected.Add(new object());
        Check(refusal()?.Contains("only while the rider alone is selected") == true, "not with a second unit selected: " + refusal());
        Game.Instance.TurnSetting = false;
        Check(refusal() == null, "in real time the selection does not matter");
        Game.Instance.TurnSetting = true; selected.RemoveAt(1); EnablePairedActivation = false;
        Check(refusal()?.Contains("only when the rider and the mount share one turn") == true, "not with separate turns: " + refusal());
        Rider.IsInCombat = true;
        Check(!CaptureMountedChargeRequest(Rider,enemy).TurnBasedSetting && !CaptureMountedChargeRequest(Rider,enemy).OpeningReady, "in combat it is no opener");
        Rider.IsInCombat = false; EnablePairedActivation = true; Horse.IsConscious = false;
        Check(refusal()?.Contains("ready pair") == true, "nor with a horse that is down: " + refusal());
    }
    static MountedChargeAvailability EvaluateMountedChargeRequest(MountedChargeRequest request, UnitEntityData rider) =>
        MountedChargePolicy.Evaluate(request);
    public MountedCombatClickResult Dispatch(UnitEntityData caster, UnitEntityData target, AbilityExecutionContext context)
    {
        /*REFUSAL*/
        var rider = caster;
        var command = chargeOwner.Command = activeCommand = new MountedPairAttackCommand();
        var queuedContainer = rider.Commands;
        /*HANDOFF*/
        return command.Executor == rider && (queuedContainer.Contains(command) || queuedContainer.Queue.Contains(command)) ?
            MountedCombatClickResult.HandledAccepted : MountedCombatClickResult.NotHandled;
    }
    // Execute the stock prefix and Run gate. The facade models the installed
    // Run-before-decrement ordering and a later rule for accepted requests.
    static class PatchBridge
    {
        internal static Controller Owner, UnifiedTurn, ReactionTrace;
        internal static Controller CombatFor(UnitEntityData unit) =>
            unit == Owner.Rider || unit == Owner.Horse ? Owner : null;
    }
    bool ShouldSuppressStepOpportunity(UnitEntityData target) => false;
    bool UseLegacyUnifiedTurn => false;
    bool HasActiveCommand => activeCommand != null;
    void RequestRefusedByMountedCombat(UnitCombatState state, UnitEntityData target) { refusals++; }
    /*OPPORTUNITY*/
    int runs, rules, refusals;
    UnitEntityData initiator, victim;
    bool StockRequest(UnitEntityData actor, UnitEntityData target)
    {
        PatchBridge.Owner = PatchBridge.ReactionTrace = this;
        var state = actor.CombatState;
        var result = true;
        if (!AttackOfOpportunityPrefix(state,target,ref result)) return result;
        if (state.AttackOfOpportunityCount == 0) return false;
        runs++;
        var allowed = AdmitChargeCommand(actor.Commands,new UnitCommand { Executor = actor });
        state.AttackOfOpportunityCount--;
        if (allowed) { rules++; initiator = actor; victim = target; }
        return true;
    }
    void Protected(string label)
    {
        var prior = refusals;
        var asked = runs;
        var released = rules;
        Check(!AdmitChargeCommand(Rider.Commands,new UnitCommand()) &&
            !AdmitChargeCommand(Horse.Commands,new UnitCommand()), "no competing Run " + label);
        Check(!StockRequest(Rider,enemy) && !StockRequest(Horse,enemy) &&
            Rider.CombatState.AttackOfOpportunityCount == 1 && Horse.CombatState.AttackOfOpportunityCount == 1 &&
            refusals == prior + 2 && runs == asked && rules == released, "stock refusal before spend " + label);
    }
    UnitUseAbility Shell() => new UnitUseAbility { Executor = Rider, Target = new TargetWrapper { Unit = enemy } };
    static int failures, passed;
    static void Check(bool valid, string label)
    {
        if (valid) passed++; else failures++;
        Console.WriteLine((valid ? "PASS " : "FAIL ") + label);
    }
    void QueueCase(bool first, string which)
    {
        var shell = Shell();
        var commands = Rider.Commands;
        var prior = new UnitCommand();
        var busy = new UnitCommand();
        if (which.Contains("older")) commands.Queue.AddLast(prior);
        if (which.Contains("busy")) commands.Standard = busy;
        if (which == "mount") Horse.Commands.Standard = busy;
        commands.Locked = which == "locked";
        var admitted = commands.Locked ? AdmitChargeCommand(commands,shell) : AdmitChargeEnqueueOrRun(commands, shell, first);
        if (admitted && commands.Standard != null && AdmitChargeCommand(commands, shell, MountedChargeRequestRoute.Enqueue))
        {
            if (first) commands.Queue.AddFirst(shell); else commands.Queue.AddLast(shell);
        }
        var clean = !admitted && chargeOwner == null && !busy.IsFinished && !shell.IsActed &&
            (!which.Contains("older") || commands.Queue.Single() == prior) &&
            (which != "mount" || Horse.Commands.Standard == busy);
        if (commands.Standard == busy) commands.Standard = null;
        for (int n = 0; n < 3 && commands.Queue.Count != 0; n++)
        {
            var next = commands.Queue.First.Value;
            commands.Queue.RemoveFirst();
            if (AdmitChargeCommand(commands,next,MountedChargeRequestRoute.QueuePromotion)) { next.IsStarted = true; break; }
        }
        Check((which == "idle" ? admitted && OwnedChargeShell == shell : clean) &&
            (!which.Contains("older") || prior.IsStarted), "queue " + which + " first=" + first + " predecessor=" + prior.IsStarted);
        if (which == "idle")
        {
            playersOrder = true;
            Check(AdmitChargeCommand(commands, new UnitCommand()) && held.Count == 0, "replacement before commitment");
            var order = new UnitCommand();
            shell.IsActed = true;
            Check(!AdmitChargeCommand(commands, order) && held.Single() == order && HasChargeOwnership && !shell.IsFinished, "an order after commitment waits and leaves the charge");
            chargeOwner.Opening = chargeOwner.Opening ?? new MountedChargeOpening(this, shell);
            chargeOwner.WaitStarted = 0;
            AdmitChargeCommand(commands, new UnitCommand());
            Check(held.Count == 1, "an opener that still waits for its initiative holds no order");
            chargeOwner.WaitStarted = null; shell.IsActed = false; playersOrder = false;
        }
        Check(TryDrainChargeOwnership("stop") && !HasChargeOwnership && !shell.IsActed, "unstarted retirement");
    }
    void DeliveryCase(string which)
    {
        var slots = Rider.Commands;
        slots.Combat = this;
        slots.Owner = Rider;
        bool following = which == "successor" || which == "resident";
        var service = NativeMountedAbilityBridge.Service = new NativeMountedControlService(this);
        var shell = Shell();
        if (!AdmitChargeCommand(Rider.Commands,shell)) throw new Exception("Missing lawful opener");
        Rider.Commands.Standard = shell;
        // Combat memory can be established in the input frame, before the
        // native FullRound command gets its first Start callback.
        bool earlyEntry = which == "both";
        if (earlyEntry && !KeepOpeningCharge(false)) throw new Exception("Entry lost the issued Standard before Start");
        shell.IsStarted = true;
        var close = BeginChargeNativeAction(shell);
        var context = new AbilityExecutionContext { Caster = Rider };
        CaptureChargeNativeRule(shell,new RuleCastSpell { Context = context },new AbilityExecutionController());
        shell.ExecutionProcess = new AbilityExecutionProcess { Context = context };
        shell.IsActed = true; // one native full-round commitment at the facade boundary
        close(true);
        var iterator = new Delivery().Deliver(context,shell.Target);
        bool before = which == "before" || which == "started" || which == "too-close", party = which == "party";
        if (!before && !earlyEntry && !KeepOpeningCharge(false)) throw new Exception("Entry lost exact shell");
        Rider.IsInCombat = !before && !party && which != "mount" && which != "pause";
        Horse.IsInCombat = !before && !party && which != "rider" && which != "pause";
        // Real time holds a paid opener only while the game is paused. Initiative that has not come up holds nothing.
        var initiativeOnly = which == "rider" || which == "mount" || which == "both";
        if (!before && !party && !initiativeOnly) Game.Instance.CurrentMode = Kingmaker.GameModes.GameModeType.Pause;
        Protected("before delivery, shell present " + which);
        if (which == "successor" || which == "stop-before")
        {
            shell.IsFinished = true;
            Rider.Commands.Standard = null;
            Protected("before delivery, shell clear");
            if (which == "stop-before")
            {
                TryDrainChargeOwnership("stop");
                Check(!iterator.MoveNext() && service.Delivered == 0 && ToldOnce(MountedChargeOpening.Cancelled), "Stop before delivery");
                shell.ExecutionProcess.IsEnded = true;
                UpdateChargeCleanup();
                Check(!HasChargeOwnership, "pre-poll stop drained");
                return;
            }
        }
        bool pending = iterator.MoveNext();
        bool valid = before || party || which == "rider" || which == "mount" || which == "both" || which == "pause" ||
            which == "just-in-time" || following;
        bool waited = pending && iterator.Current == null && service.Attempts == 0 && activeCommand == null;
        Check(waited == !(before || party || initiativeOnly), "only a pause holds a real-time opener " + which + " waited=" + waited);
        var follower = new OrdinaryFollowUp { Target = enemy };
        if (which == "started")
        {
            // Simulate Start with the command resident, before any displacement.
            Check(AllowChargeExecution(activeCommand), "ready at child Start");
            Rider.Commands.Queue.Remove(activeCommand);
            Rider.Commands.Standard = activeCommand;
            activeCommand.IsStarted = true;
            Horse.IsInCombat = true;
            Check(KeepOpeningCharge(false) && !Horse.CombatState.CanActInCombat && AllowChargeExecution(activeCommand),
                "post-Start entry retains the running child without re-pricing");
            Check(StockRequest(enemy,Rider) && enemy.CombatState.AttackOfOpportunityCount == 0 &&
                initiator == enemy && victim == Rider && runs == 1 && rules == 1 && !StockRequest(enemy,Rider),
                "hostile request against pair spends once");
        }
        else if (before)
        {
            if (!KeepOpeningCharge(false)) throw new Exception("Entry lost resident follow-up");
            Horse.IsInCombat = true;
            Check(AllowChargeExecution(activeCommand) && !Horse.CombatState.CanActInCombat && service.Delivered == 1,
                "the queued charge starts although the mount's initiative has not come up");
            Game.Instance.CurrentMode = Kingmaker.GameModes.GameModeType.Pause;
            Check(!AllowChargeExecution(activeCommand) && HasChargeOwnership && !chargeOwner.Ownership.CleanupRequested, "a pause holds the queued charge and keeps it");
            Game.Instance.CurrentMode = Kingmaker.GameModes.GameModeType.Default;
            if (which == "too-close") distance = 3f;
            Check(AllowChargeExecution(activeCommand) == (which != "too-close") && service.Delivered == 1,
                "rechecked child distance " + distance);
        }
        if (waited)
        {
            UpdateChargeCleanup();
            Protected("after wait " + which);
            if (which == "pause")
                Check(iterator.MoveNext() && iterator.Current == null && service.Attempts == 0, "paused simulation does not advance deadline");
            if (following)
            {
                Check((slots.Standard == null) == (which == "successor") && !AdmitChargeCommand(slots,new UnitCommand()) &&
                    !AdmitsReaction(slots), "committed shell owns the pending process " + which);
                slots.AddToQueueOrRun(follower,false);
                Check(slots.Queue.SingleOrDefault() == follower && follower.Executor == Rider && !follower.IsStarted,
                    "explicit follower waits " + which);
            }
            if (which == "player") Game.Instance.Player = new PlayerFacts();
            if (which == "stop") TryDrainChargeOwnership("stop");
            if (which == "target") enemy.IsConscious = false;
            if (which == "mode") Game.Instance.Turn = true;
            if (which == "save") AcquireChargeSaveFence(new object());
            if (which == "dismount") relationship.MountedPairGeneration++;
            if (which == "interrupt") shell.Interrupt(false);
            if (which == "route") routeClear = false;
            if (which == "incapable") Horse.IsConscious = false;
            if (which != "partial-reversal") Game.Instance.CurrentMode = Kingmaker.GameModes.GameModeType.Default;
            if (which == "just-in-time") Game.Instance.GameTime = TimeSpan.FromMilliseconds(11999);
            if (which == "deadline") Game.Instance.GameTime = TimeSpan.FromSeconds(12);
            if (which == "reversal") Game.Instance.GameTime = TimeSpan.FromSeconds(-1);
            if (which == "partial-reversal")
            {
                Game.Instance.GameTime = TimeSpan.FromSeconds(9);
                Check(iterator.MoveNext() && iterator.Current == null && service.Attempts == 0,
                    "still waiting at 9 s");
                Game.Instance.GameTime = TimeSpan.FromSeconds(2);
                Game.Instance.CurrentMode = Kingmaker.GameModes.GameModeType.Default;
            }
            if (which == "timeout") Game.Instance.GameTime = TimeSpan.FromSeconds(13);
            else Rider.CombatState.CanActInCombat = Horse.CombatState.CanActInCombat = true;
            pending = iterator.MoveNext();
        }
        Check((before || party || initiativeOnly || waited) && (valid ? pending && iterator.Current != null && service.Delivered == 1 :
            !pending && service.Delivered == 0) && !iterator.MoveNext() && service.Attempts <= 1 && shell.IsActed,
            "paid " + which + " waited=" + waited + " attempts=" + service.Attempts + " delivered=" + service.Delivered);
        var said = which == "timeout" || which == "deadline" || which == "reversal" || which == "partial-reversal" ? MountedChargeOpening.NotReadyInTime :
            which == "stop" || which == "dismount" || which == "interrupt" || which == "save" ? MountedChargeOpening.Cancelled : null;
        Check(valid ? Warnings.Count == 0 : ToldOnce(said), "one message " + which + ": " + string.Join("|",Warnings));
        if (valid && which != "started") Protected("child handoff " + which);
        if (which == "just-in-time")
        {
            Game.Instance.GameTime = TimeSpan.FromMilliseconds(12010);
            Check(activeCommand != null && AllowChargeExecution(activeCommand), "ready child inherits no expired wait");
        }
        if (following)
        {
            Check(slots.Queue.Count(c => c == follower) == 1 && slots.Queue.Last.Value == follower &&
                !follower.IsStarted && service.Delivered == 1 && slots.Clears == 0,
                "follow-up preserved through AddToQueueFirst " + which + " immediate=" + slots.Immediate);
            if (slots.Standard == shell) { shell.IsFinished = true; slots.Standard = null; }
            slots.Promote();
            Check(slots.Standard == activeCommand && AllowChargeExecution(activeCommand), "one resident child " + which);
            activeCommand.IsStarted = true;
        }
        shell.ExecutionProcess.IsEnded = true;
        if (activeCommand != null) activeCommand.IsFinished = true;
        UpdateChargeCleanup();
        Check(Finished.Count == 1 && Finished[0] == "True:" + MountedChargeFollowThroughPolicy.OrdinaryUpdate, "one hand-over after release: " + string.Join(",", Finished));
        Check(!HasChargeOwnership && (following ? slots.Queue.SingleOrDefault() == follower :
            slots.Queue.Count == 0), "settled " + which);
        if (following)
        {
            if (slots.Standard == activeCommand) slots.Standard = null;
            var promotions = slots.Promotions;
            slots.Promote();
            follower.OnAct(slots);
            slots.Promote();
            Check(slots.Promotions == promotions + 1 && slots.Standard == follower && slots.Queue.Count == 0 &&
                follower.Acts == 1 && follower.Executor == Rider && follower.Target == enemy, "follow-up promoted exactly once " + which);
            follower.IsFinished = true;
            slots.Standard = null;
            Check(StockRequest(Rider,enemy) && Rider.CombatState.AttackOfOpportunityCount == 0 &&
                runs == 1 && rules == 1 && initiator == Rider && victim == enemy, "stock request after retirement " + which);
        }
    }
    // What releases a finished charge before its own update does: only a player's order may be reported as one.
    void ReleaseCase(string which, bool queued)
    {
        var slots = Rider.Commands; slots.Combat = this; slots.Owner = Rider;
        var shell = Shell();
        if (!AdmitChargeCommand(slots,shell)) throw new Exception("Missing lawful opener");
        slots.Standard = null; shell.IsStarted = shell.IsActed = shell.IsFinished = true;
        chargeOwner.Command = activeCommand = new MountedPairAttackCommand { Executor = Rider, IsStarted = true, IsActed = true };
        UnitCommand request = which == "reaction" ? new UnitAttackOfOpportunity() : new UnitCommand();
        if (which == "brain") request.AiAction = new object();
        // Native queues a request while the landed strike cannot be interrupted, and promotes it once the strike is over.
        if (queued) slots.Queue.AddLast(request);
        activeCommand.IsFinished = true;
        if (queued) slots.Promote(); else Check(AdmitChargeCommand(slots,request), "request runs after the charge " + which);
        var expected = which == "reaction" ? MountedChargeFollowThroughPolicy.OverReaction : which == "brain" ? MountedChargeFollowThroughPolicy.OverAutomaticRequest :
            queued ? MountedChargeFollowThroughPolicy.OverSuccessor : MountedChargeFollowThroughPolicy.OverNewRequest;
        Check(Finished.Count == 1 && Finished[0] == "True:" + expected && !HasChargeOwnership && (!queued || slots.Standard == request) &&
            MountedChargeFollowThroughPolicy.IsNewerOrder(expected) == (which == "player"),
            "released by " + which + (queued ? " from the queue: " : " at once: ") + string.Join(",", Finished));
    }
    // A charge ordered in exploration with turn-based mode on. The battle, the opening turn and the end of the ability are native's
    // and are simulated; every decision is the production one.
    void TurnBasedCase(string which)
    {
        var game = Game.Instance;
        game.TurnSetting = which != "real-time order";
        var slots = Rider.Commands; slots.Combat = this; slots.Owner = Rider;
        var service = NativeMountedAbilityBridge.Service = new NativeMountedControlService(this);
        var shell = Shell();
        Check(AdmitChargeCommand(slots,shell) && chargeOwner.Opening.TurnBased == game.TurnSetting && !chargeOwner.AdmittedTurnBased,
            "TB opener admitted " + which);
        // What is selected after the order was given is native's to judge.
        SelectionManager.Instance.SelectedUnits.Add(new object());
        Check(!CaptureMountedChargeRequest(Rider,enemy).SeveralUnitsSelected, "a unit selected after the order does not count " + which);
        slots.Standard = shell;
        game.TurnSetting = true;
        if (which == "battle first" || which == "real-time order")
        {
            // An enemy noticed the party before the ability acted, or the mode was switched on after a real-time order.
            Rider.IsInCombat = Horse.IsInCombat = game.Turn = true;
            Check(BattleBegins() && !HasChargeOwnership && shell.IsFinished && !shell.IsActed &&
                game.Notices.Count == 0 && Logs.Count(l => l.Contains("cause=battle-first")) == (which == "battle first" ? 1 : 0) && Warnings.Count(w => w == MountedChargeOpening.BattleBeganFirst) == (which == "battle first" ? 1 : 0),
                "TB opener gives up unspent: " + which);
            return;
        }
        shell.IsStarted = true;
        var close = BeginChargeNativeAction(shell);
        var context = new AbilityExecutionContext { Caster = Rider };
        CaptureChargeNativeRule(shell,new RuleCastSpell { Context = context },new AbilityExecutionController());
        shell.ExecutionProcess = new AbilityExecutionProcess { Context = context };
        shell.IsActed = true;
        close(true);
        Check(HoldsOpeningShell, "TB opener keeps its ability running " + which);
        var iterator = new Delivery().Deliver(context,shell.Target);
        Check(iterator.MoveNext() && iterator.Current == null && iterator.MoveNext() && iterator.Current == null && service.Attempts == 0 &&
            game.Notices.Count == 2 && game.Notices.All(n => n.Item2 == Rider && n.Item3 == enemy) &&
            game.Notices.Select(n => n.Item1).SequenceEqual(new[] { "global","unit" }),
            "TB opener asks for the battle once and waits " + which + ": " + game.Notices.Count);
        UpdateChargeCleanup();
        Check(HasChargeOwnership && !AdmitChargeCommand(slots,new UnitCommand()), "TB opener is not displaced while it waits " + which);
        Action settle = () => { shell.ExecutionProcess.IsEnded = true; UpdateChargeCleanup(); };
        if (which == "no battle")
        {
            game.GameTime = TimeSpan.FromSeconds(2.9);
            Check(iterator.MoveNext(), "TB opener still waits at 2.9 s");
            game.GameTime = TimeSpan.FromSeconds(3);
            Check(!iterator.MoveNext() && service.Delivered == 0 && Warnings.Single() == MountedChargeOpening.NoBattle, "TB opener ends without a battle");
            Check(Logs.Any(l => l.StartsWith("Mounted charge opening: lost; cause=expired; waited=3.0;")), "TB opener logs its cause " + which);
            settle();
            Check(!HasChargeOwnership && shell.IsFinished && !HoldsOpeningShell && slots.Standard == null, "TB opener without a battle leaves nothing");
            return;
        }
        if (which == "target fell") enemy.IsConscious = false;
        if (which == "ability ended") shell.IsFinished = true;
        if (which == "mode off") game.TurnSetting = false;
        var partial = which == "party" || which == "rider" || which == "mount";
        Rider.IsInCombat = !partial || which == "rider"; Horse.IsInCombat = !partial || which == "mount"; game.Turn = game.TurnSetting;
        var kept = BattleBegins();
        if (which == "target fell" || which == "ability ended" || which == "mode off")
        {
            // Native ticks the ability once more before it is over.
            var refused = !iterator.MoveNext() && service.Delivered == 0;
            settle();
            Check(refused && !HasChargeOwnership && shell.IsFinished &&
                ToldOnce(MountedChargeOpening.Interrupted) && !HoldsOpeningShell, "TB opener ends at the battle start: " + which + " " + string.Join("|",Warnings));
            return;
        }
        Check(kept && HasChargeOwnership && chargeOwner.AdmittedTurnBased && HoldsOpeningShell && !shell.IsFinished, "TB opener keeps its charge into the battle " + which);
        Check(!KeepOpeningCharge(true), "TB opener joins one battle only " + which);
        UpdateChargeCleanup();
        Check(HasChargeOwnership, "TB opener outlives the update between start and turn " + which);
        if (partial || which == "never joins")
        {
            // Native announces the battle to the party. Should the rider be missing from it, native calls it neither surprising nor
            // ready. That is no answer yet, and neither is the ordinary rules' view of a pair outside combat.
            if (which == "never joins") Rider.IsInCombat = Horse.IsInCombat = false;
            game.TurnBasedCombatController.Surprise = which == "rider";
            game.GameTime = TimeSpan.FromSeconds(1);
            Check(iterator.MoveNext() && iterator.Current == null && Warnings.Count == 0, "TB opener waits for the missing half of the pair " + which);
            if (which == "never joins")
            {
                game.GameTime = TimeSpan.FromSeconds(1 + MountedChargeOpening.TurnWait);
                Check(!iterator.MoveNext() && ToldOnce(MountedChargeOpening.NoOpeningTurn) && Logs.Any(l => l.Contains("cause=expired")), "TB opener does not wait forever for its rider");
                settle(); Check(!HasChargeOwnership && shell.IsFinished, "TB opener without its rider leaves nothing");
                return;
            }
            Rider.IsInCombat = Horse.IsInCombat = true;
        }
        // Native decides whether there is a surprise round, and who acts first in it.
        game.TurnBasedCombatController.Surprise = which != "no surprise round";
        game.GameTime = TimeSpan.FromSeconds(4);
        if (which == "companion first" || which == "target falls to a companion" || which == "companion blocks the lane" || which.StartsWith("companion attacks first"))
        {
            Check(iterator.MoveNext() && iterator.Current == null, "TB opener waits for the first turn " + which);
            game.TurnBasedCombatController.CurrentTurn = new TurnController { Unit = new UnitEntityData(), IsActing = true };
            for (var second = 5; second < 90; second += 5)
            {
                game.GameTime = TimeSpan.FromSeconds(second);
                if (!iterator.MoveNext() || service.Attempts != 0) throw new Exception("TB opener gave up during a companion's turn");
            }
            routeClear = false;
            Check(iterator.MoveNext(), "TB opener keeps its charge while somebody crosses the lane " + which);
            routeClear = true;
            if (which.StartsWith("companion attacks first"))
            {
                // TurnBasedCommandCancelController interrupts the ability of every other party member, whatever it says of itself.
                shell.Interrupt(true);
                if (which.EndsWith("update")) { UpdateChargeCleanup(); Check(HasChargeOwnership, "TB opener settles only after its delivery has ended"); }
                Check(!iterator.MoveNext() && service.Delivered == 0 && ToldOnce(MountedChargeOpening.Interrupted), "TB opener delivers nothing once interrupted " + which);
                settle();
                Check(!HasChargeOwnership && slots.Standard == null && Warnings.Single() == MountedChargeOpening.Interrupted && !HoldsOpeningShell, "TB opener explains the interruption: " + string.Join("|",Warnings));
                UpdateChargeCleanup();
                Check(Warnings.Count == 1, "TB opener explains the interruption once");
                return;
            }
            if (which != "companion first")
            {
                if (which == "companion blocks the lane") game.TurnBasedCombatController.CurrentTurn = null;
                if (which == "target falls to a companion") enemy.IsConscious = false; else routeClear = false;
                Check(!iterator.MoveNext() && service.Delivered == 0 && Warnings.Count == 1 && ToldOnce(which == "target falls to a companion" ? "living target" : "obstructed") && Logs.Any(l => l.Contains("cause=obstacle")),
                    "TB opener ends before its turn is charged: " + which + ": " + string.Join("|",Warnings));
                settle();
                Check(!HasChargeOwnership && shell.IsFinished && slots.Standard == null, "TB opener leaves the rider's turn free: " + which);
                return;
            }
            game.TurnBasedCombatController.CurrentTurn = null;
            game.GameTime = TimeSpan.FromSeconds(95);
        }
        if (which == "no surprise round")
        {
            Check(!iterator.MoveNext() && service.Delivered == 0 && Warnings.Single() == MountedChargeOpening.NoOpeningTurn && Logs.Any(l => l.Contains("cause=lost")), "TB opener without a surprise round");
            settle();
            Check(!HasChargeOwnership && shell.IsFinished, "TB opener without a surprise round leaves nothing");
            return;
        }
        Check(iterator.MoveNext() && iterator.Current == null, "TB opener waits for its turn " + which);
        var turn = game.TurnBasedCombatController.CurrentTurn = new TurnController { Unit = Rider };
        Check(iterator.MoveNext() && iterator.Current == null, "TB opener waits while the turn prepares " + which);
        if (which == "stop") TryDrainChargeOwnership("stop");
        if (which == "never acts")
        {
            // The clock runs only while no unit has its turn.
            game.TurnBasedCombatController.CurrentTurn = null;
            Check(iterator.MoveNext(), "TB opener waits between turns");
            game.GameTime = TimeSpan.FromSeconds(29);
            Check(iterator.MoveNext(), "TB opener waits through slow initiatives");
            game.GameTime = TimeSpan.FromSeconds(40);
            Check(!iterator.MoveNext() && Warnings.Single() == MountedChargeOpening.NoOpeningTurn && service.Delivered == 0, "TB opener wait is bounded");
            settle(); Check(!HasChargeOwnership && shell.IsFinished, "TB opener bounded wait leaves nothing");
            return;
        }
        Rider.CombatState.CanActInCombat = Horse.CombatState.CanActInCombat = true;
        turn.IsActing = true;
        Check(!HoldsOpeningTurn(turn), "nothing is held before the charge has its turn " + which);
        if (which == "blocked") routeClear = false;
        var delivered = iterator.MoveNext() && iterator.Current != null;
        if (which == "stop" || which == "blocked")
        {
            Check(!delivered && service.Delivered == 0 && activeCommand == null && ToldOnce(which == "stop" ? MountedChargeOpening.Cancelled : "obstructed"),
                "TB opener refused in its turn: " + which + " " + string.Join("|",Warnings));
            settle(); Check(!HasChargeOwnership && shell.IsFinished && !HoldsOpeningTurn(turn), "TB opener refusal leaves nothing " + which);
            return;
        }
        Check(delivered && service.Delivered == 1 && slots.Queue.Single() == activeCommand && slots.Standard == shell && !iterator.MoveNext(),
            "TB opener delivers once, behind its own ability");
        Check(HoldsOpeningTurn(turn) && !HoldsOpeningTurn(new TurnController { Unit = Horse }) && !HoldsOpeningTurn(null), "opening turn held for the charge");
        shell.ExecutionProcess.IsEnded = true;
        shell.IsFinished = true; slots.Standard = null;
        Check(!HoldsOpeningShell, "ability released after delivery");
        slots.Promote();
        Check(slots.Standard == activeCommand && AllowChargeExecution(activeCommand), "the attack starts in the opening turn");
        activeCommand.IsStarted = activeCommand.IsActed = true;
        var finished = chargeOwner;
        activeCommand.IsFinished = true;
        // The strike's terminal retires the charge before the next update drains it.
        finished.Ownership.Retire();
        turn.IsActing = false; Check(!Extended(turn), "a turn that is not acting is not extended"); turn.IsActing = true;
        var native = true; ExtendTurn(turn,ref native);
        Check(native && SharedTurnRetentionCount == 0 && Extended(turn) && SharedTurnRetentionCount == 1, "opening turn held while the finished charge settles");
        partnerActs = true; Check(Extended(new TurnController { Unit = Rider, IsActing = true }), "any turn is held for a mount that can act"); partnerActs = false;
        UpdateChargeCleanup();
        Check(!HasChargeOwnership && Finished.Single() == "True:" + MountedChargeFollowThroughPolicy.OrdinaryUpdate && Warnings.Count == 0, "TB opener hands over to the mount");
        drainedCharge = finished;
        var handOver = HoldsOpeningTurn(turn);
        drainedCharge = null; HasStockAttackIntent = IsChargeFollowThroughOrder = true;
        var strike = HoldsOpeningTurn(turn);
        // Game time does not move during a turn; only the ticks do. Four half seconds have been held so far.
        var ticks = 4;
        while (ticks < 1000 && HoldsOpeningTurn(turn)) ticks++;
        HasStockAttackIntent = false;
        Check(handOver && strike && ticks * 0.5 == MountedChargeOpening.TurnHold && !HoldsOpeningTurn(turn) && !HoldsOpeningTurn(new TurnController { Unit = Rider }),
            "opening turn held through the mount's strike, within its bound: " + ticks);
        UpdateChargeCleanup();
        Check(openingTurn != null, "the opening turn is known until it ends");
        game.TurnBasedCombatController.CurrentTurn = null;
        UpdateChargeCleanup();
        Check(openingTurn == null && openingTurnOwner == null && Warnings.Count == 0, "nothing of the opener outlives its turn");
    }
    // The ability component is shared. While this pair's opener waits for its turn, the other pair's rider has one and charges.
    void SharedAnswerCase(Controller other, bool openerEnds)
    {
        var game = Game.Instance;
        var world = new World(this,other);
        game.TurnSetting = true;
        var waiting = Shell(); Rider.Commands.Combat = this; Rider.Commands.Owner = Rider;
        if (!AdmitChargeCommand(Rider.Commands,waiting)) throw new Exception("Missing lawful opener");
        Rider.Commands.Standard = waiting; waiting.IsStarted = true;
        var close = BeginChargeNativeAction(waiting);
        var context = new AbilityExecutionContext { Caster = Rider };
        CaptureChargeNativeRule(waiting,new RuleCastSpell { Context = context },new AbilityExecutionController());
        waiting.ExecutionProcess = new AbilityExecutionProcess { Context = context };
        waiting.NativeAct(world.HoldsOpeningShell); close(true);
        Check(!waiting.IsFinished, "the opener's ability outlives its action");
        Rider.IsInCombat = Horse.IsInCombat = other.Rider.IsInCombat = other.Horse.IsInCombat = game.Turn = true;
        relationship.World = world;
        if (!BattleBegins()) throw new Exception("Missing joined opener");
        other.Rider.CombatState.CanActInCombat = other.Horse.CombatState.CanActInCombat = true;
        game.TurnBasedCombatController.CurrentTurn = new TurnController { Unit = other.Rider, IsActing = true };
        other.OrdinaryChargeBeside(world,() => { if (openerEnds) { TryDrainChargeOwnership("stop"); waiting.ExecutionProcess.IsEnded = true; UpdateChargeCleanup(); } });
        Check(openerEnds ? !HasChargeOwnership && !world.HoldsOpeningShell : HasChargeOwnership && !waiting.IsFinished && world.HoldsOpeningShell, "the opener is unharmed by it, ends=" + openerEnds);
    }
    void OrdinaryChargeBeside(World world, Action between)
    {
        var slots = Rider.Commands; slots.Combat = this; slots.Owner = Rider;
        var service = NativeMountedAbilityBridge.Service = new NativeMountedControlService(this);
        var shell = Shell();
        Check(AdmitChargeCommand(slots,shell) && chargeOwner.Opening == null && chargeOwner.AdmittedTurnBased, "an ordinary charge beside an opener");
        slots.Standard = shell; shell.IsStarted = true;
        Check(!HoldsOpeningShell, "an ordinary charge does not ask to outlive its action");
        var close = BeginChargeNativeAction(shell);
        var context = new AbilityExecutionContext { Caster = Rider };
        CaptureChargeNativeRule(shell,new RuleCastSpell { Context = context },new AbilityExecutionController());
        shell.ExecutionProcess = new AbilityExecutionProcess { Context = context };
        shell.NativeAct(world.HoldsOpeningShell); close(true);
        var iterator = new Delivery().Deliver(context,shell.Target);
        Check(!shell.IsFinished && iterator.MoveNext() && iterator.Current != null && !iterator.MoveNext() && service.Delivered == 1 && slots.Queue.Single() == activeCommand,
            "its attack is queued once, behind its ability");
        shell.ExecutionProcess.IsEnded = true;
        between();
        UpdateChargeCleanup();
        shell.NativeTick(world.HoldsOpeningShell);
        Check(shell.IsFinished && shell.Result == UnitCommand.ResultType.Success && HasChargeOwnership, "its ability ends on the next tick");
        slots.Standard = null; slots.Promote();
        Check(slots.Standard == activeCommand && AllowChargeExecution(activeCommand), "its attack starts");
        activeCommand.IsStarted = activeCommand.IsActed = activeCommand.IsFinished = true;
        UpdateChargeCleanup();
        Check(!HasChargeOwnership && Finished.Single() == "True:" + MountedChargeFollowThroughPolicy.OrdinaryUpdate && Warnings.Count == 0, "it settles as ever");
    }
    static int Main()
    {
        Game.Instance = new Game();
        new Controller().AdmissionCase();
        foreach (var queued in new[] { false,true })
        foreach (var which in new[] { "player","brain","reaction" })
        {
            Game.Instance = new Game();
            new Controller().ReleaseCase(which,queued);
        }
        foreach (var which in new[] { "opening turn","battle first","real-time order","no battle","target fell","ability ended","mode off","no surprise round","companion first","target falls to a companion","companion blocks the lane","companion attacks first","companion attacks first, update",
            "party","rider","mount","never joins",
            "never acts","stop","blocked" })
        {
            Game.Instance = new Game(); SelectionManager.Instance = new SelectionManager();
            new Controller().TurnBasedCase(which);
            SelectionManager.Instance = new SelectionManager();
        }
        foreach (var ends in new[] { false,true })
        {
            Game.Instance = new Game();
            new Controller().SharedAnswerCase(new Controller(),ends);
        }
        foreach (bool first in new[] { false,true })
        foreach (var which in new[] { "idle","busy","older","busy older","mount","locked" })
        {
            Game.Instance = new Game();
            new Controller().QueueCase(first,which);
        }
        foreach (var which in new[] { "before","started","stop-before","party","rider","mount","both","pause","stop","target","mode","save",
            "dismount","interrupt","route","incapable","timeout","deadline","just-in-time","reversal","partial-reversal","successor","resident","player","too-close" })
        {
            Game.Instance = new Game();
            new Controller().DeliveryCase(which);
        }
        Console.WriteLine("Opening callbacks PASS=" + passed + " FAIL=" + failures);
        return failures == 0 ? 0 : 1;
    }
}
