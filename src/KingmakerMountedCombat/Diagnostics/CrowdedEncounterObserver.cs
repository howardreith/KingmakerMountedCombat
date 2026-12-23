using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Controllers.Units;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // One disposable step. Nothing in the shipping or assigned-input paths arms this.
    // The external witness must independently attest display, operator and hardware
    // edges. A non-simulated engine call alone is never a hardware observation.
    internal sealed class CrowdedEncounterObserver : IDisposable, ICombatUpdateActionPredictions
    {
        private const string Owner = "KingmakerMountedCombat.Diagnostics.CrowdedEncounter";
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static CrowdedEncounterObserver active;
        private readonly HarmonyInstance patches;
        private readonly IDisposable prediction;
        private readonly CavalierPlanTrace plan;
        private readonly MountedCombatController pair;
        private readonly UnitEntityData rider, horse, foe;
        private readonly Func<JObject> witness;
        private readonly MountedReactionTrace reactions;
        private readonly bool recovery;
        private readonly string previousTarget;
        private int predicting, simulating;
        private readonly JArray rows = new JArray();
        private readonly int firstEvent;
        private string error;
        private int lastTick = -1;
        private bool ticking, down, released;

        internal CrowdedEncounterObserver(CavalierPlanTrace plan, MountedCombatController pair,
            UnitEntityData rider, UnitEntityData horse, UnitEntityData foe,
            Func<JObject> witness, MountedReactionTrace reactions = null, bool recovery = false)
        {
            if (active != null || plan == null || rider == null || horse == null || foe == null ||
                witness == null || rider == horse || horse == foe || rider == foe ||
                recovery && (pair == null || reactions != null))
                throw new InvalidOperationException("Invalid encounter observation scope.");
            this.plan = plan;
            this.pair = pair; // null on foot
            this.rider = rider;
            this.horse = horse;
            this.foe = foe;
            this.witness = witness;
            this.reactions = reactions;
            this.recovery = recovery;
            previousTarget = MountedPairSingleAttack.ObservedTarget;
            firstEvent = plan.Events.Count;
            patches = HarmonyInstance.Create(Owner);
            active = this;
            try
            {
                MountedPairSingleAttack.ObservedTarget = foe.UniqueId;
                if (pair != null) pair.IntentObserved += OnIntent;
                if (reactions != null)
                {
                    reactions.ObservedRequest += OnRequest;
                    reactions.ObservedRequestStart += OnRequestStart;
                    if (!reactions.CoversRequests(rider, horse))
                        throw new InvalidOperationException("Missing request or veto observation.");
                }
                prediction = EventBus.Subscribe(this);
                Hook(typeof(PointerController), "Tick", 0x060093BA, nameof(Enter), nameof(Leave));
                Hook(typeof(PointerController), "SimulateClick", 0x060093C7, nameof(Simulated), nameof(SimulationEnd));
                Hook(typeof(TurnController), "UpdateActionPredictions", 0x06000C6E, nameof(Predict), nameof(Predicted));
                Hook(typeof(TurnController), "IgnoreClick", 0x06000C2F, nameof(Predict), nameof(Ignore));
                Hook(typeof(ClickUnitHandler), "OnClick", 0x060093ED, nameof(Handler), nameof(Handled));
                Hook(typeof(UnitCommands), "Run", 0x060026B3, nameof(Run), nameof(Ran));
                Hook(typeof(UnitCommand), "OnEnded", 0x060027B2, null, nameof(End));
                Hook(typeof(UnitActionController), "UpdateCooldowns", 0x06009120, nameof(Paying), nameof(Paid));
                var local = typeof(MountedPatchController).GetNestedType("PatchMethods", Flags);
                Hook(local, "PairedIgnoreClickPostfix", null, nameof(Pricing), nameof(Priced));
                Hook(local, "DispatchStoredClick", null, nameof(Dispatch), nameof(Dispatched));
                Record("armed", row => {
                    if ((bool)Read(Game.Instance.DefaultPointerController, "m_MouseDown"))
                        error = "Already pressed";
                });
            }
            catch { Dispose(); throw; }
        }

        private void Hook(Type type, string method, int? token, string before, string after)
        {
            var target = type.GetMethods(Flags).Single(m => m.Name == method && (!token.HasValue || m.MetadataToken == token));
            HarmonyMethod Callback(string name, int priority) => name == null ? null :
                new HarmonyMethod(typeof(CrowdedEncounterObserver).GetMethod(name, Flags)) { prioritiy = priority };
            patches.Patch(target, Callback(before, Priority.First), Callback(after, Priority.Last));
        }

        public void Dispose()
        {
            if (active != this) return;
            MountedPairSingleAttack.ObservedTarget = previousTarget;
            if (pair != null) pair.IntentObserved -= OnIntent;
            if (reactions != null)
            {
                reactions.ObservedRequestStart -= OnRequestStart;
                reactions.ObservedRequest -= OnRequest;
            }
            try { prediction?.Dispose(); }
            finally { patches.UnpatchAll(Owner); active = null; }
        }

        private static object Read(object instance, string name) => instance.GetType().GetField(name, Flags).GetValue(instance);
        private static int Id(object value) => CavalierPlanTrace.Id(value);

        // Tick consumes two native collections independently of the mod's
        // deferred reactions. Missing fields cannot establish quiescence.
        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo Provoked = typeof(UnitCombatEngagementController)
            .GetField("m_UnitsProvokeAttackOfOpportunity", InstanceFields);
        private static readonly FieldInfo Forced = typeof(UnitCombatEngagementController)
            .GetField("m_ForceAttackOfOpportunity", InstanceFields);
        private static JArray XYZ(Vector3 value) => new JArray(value.x, value.y, value.z);
        private static string Hit(GameObject hit) => hit?.GetComponent<Kingmaker.View.UnitEntityView>()?.EntityData?.UniqueId;

        private void Record(string kind, Action<JObject> fill = null)
        {
            if (error != null || active != this || simulating > 0) return;
            try
            {
                if (rows.Count >= 2048) { error = "Encounter overflow"; return; }
                var current = Game.Instance.TurnBasedCombatController.CurrentTurn;
                var partner = pair?.PairedPartnerContext;
                var order = pair?.CurrentPairCommand;
                var slot = horse.Commands.GetCommand(UnitCommand.CommandType.Move);
                var proof = pair?.PendingClickProofForDiagnostics ?? pair?.IntentClickProofForDiagnostics;
                var horseTurn = current?.Unit == horse ? current : partner?.Unit == horse ? partner : null;
                var stepInput = pair?.ObservedMovementInput;
                var commandsEmpty = plan.CommandsDrained;
                var engagement = Game.Instance.CombatEngagementController;
                var provoked = Provoked?.GetValue(engagement) as HashSet<UnitEntityData>;
                var forced = Forced?.GetValue(engagement) as System.Collections.IList;
                if (provoked == null || forced == null) throw new InvalidOperationException("Unknown opportunity queues.");
                var reactionsEmpty = provoked.Count == 0 && forced.Count == 0 && plan.ReactionsDrained;
                var row = new JObject {
                    ["n"] = rows.Count + 1, ["f"] = Time.frameCount, ["frame"] = plan.Frame,
                    ["kind"] = kind, ["tick"] = ticking, ["sim"] = PointerController.SimulatingClick,
                    ["eventCount"] = plan.Events.Count - firstEvent,
                    ["turn"] = Id(current), ["actor"] = current?.Unit?.UniqueId, ["partner"] = partner?.Unit?.UniqueId,
                    ["rider"] = XYZ(rider.Position), ["horse"] = XYZ(horse.Position), ["target"] = XYZ(foe.Position),
                    ["eye"] = XYZ(rider.EyePosition), ["heading"] = horse.Orientation,
                    ["standard"] = rider.CombatState.Cooldown.StandardAction,
                    ["horseStandard"] = horse.CombatState.Cooldown.StandardAction,
                    ["movement"] = new JArray(rider.CombatState.Cooldown.MoveAction, horse.CombatState.Cooldown.MoveAction,
                        (current?.Unit == rider ? current : partner)?.MetersMovedByFiveFootStep,
                        (current?.Unit == horse ? current : partner)?.MetersMovedByFiveFootStep),
                    ["stepSelected"] = stepInput?.EnabledFiveFootStep,
                    ["stepActor"] = stepInput?.Unit?.UniqueId, ["stepLimit"] = TurnController.MetersOfFiveFootStep,
                    ["timeMoved"] = horseTurn?.TimeMoved, ["stepTime"] = horseTurn?.TimeMovedByFiveFootStep,
                    ["exactMovement"] = pair?.HasExactMountMovement,
                    ["slot"] = Id(slot), ["live"] = slot != null && !slot.IsFinished,
                    ["slotActor"] = slot?.Executor?.UniqueId,
                    ["horseSlot"] = Id(horse.Commands.Standard),
                    ["standardSlot"] = Id(rider.Commands.Standard),
                    ["onFootTarget"] = (rider.Commands.Standard as UnitAttack)?.Target?.UniqueId,
                    ["order"] = Id(order), ["carrier"] = Id(order?.DelegatedMove),
                    ["owner"] = order?.ActionActor?.UniqueId, ["victim"] = order?.Target?.UniqueId,
                    ["victimKey"] = order?.Target == null ? null : plan.Who(order.Target),
                    ["intents"] = pair?.StockAttackIntentStartCount, ["sent"] = pair?.StockAttackRiderDispatchCount,
                    ["mountSent"] = pair?.StockAttackMountDispatchCount, ["auto"] = pair?.AutomaticDispatchCount,
                    ["selected"] = pair?.CurrentStockIntentTarget?.UniqueId,
                    ["proof"] = proof?.Sequence, ["dispatch"] = proof?.Dispatch,
                    ["generation"] = pair?.ObservedIntentGeneration, ["proposals"] = pair?.AutomaticProposalCount,
                    ["pointerDispatch"] = pair?.ObservedPointerDispatch, ["admissions"] = pair?.ObservedClickAdmissions,
                    ["override"] = proof != null && ReferenceEquals(proof, pair?.ObservedPointerOverride),
                    ["proofTarget"] = proof?.Target?.UniqueId,
                    ["proofFrame"] = proof?.Frame, ["proofTurn"] = Id(proof?.Turn),
                    ["route"] = proof?.Route == null ? null : new JArray(proof.Route.Select(XYZ)),
                    ["decision"] = pair?.LastClickProofDisposition, ["revalidated"] = pair?.LastRouteRevalidation,
                    ["firstTick"] = pair?.LastFirstTickDecision, ["commits"] = pair?.FirstTickCommitCount,
                    ["firstAdapter"] = order?.FirstGate?.Decision, ["firstMinimum"] = order?.FirstGate?.Minimum,
                    ["shifted"] = order?.FirstGate?.Shifted, ["firstInRange"] = order?.FirstGate?.InRange,
                    ["directSight"] = order?.FirstGate?.DirectSight,
                    ["strikeGate"] = order?.StrikeGate?.State.ToString(),
                    ["refusals"] = pair?.FirstTickRefusalCount, ["gate"] = order?.FirstGate?.State.ToString(),
                    ["released"] = order?.StrikeReleased, ["cause"] = order?.ObservedEndCause.ToString(),
                    ["commandsEmpty"] = commandsEmpty, ["reactionsEmpty"] = reactionsEmpty,
                    ["provoked"] = provoked.Count, ["forced"] = forced.Count,
                    ["idle"] = order == null && pair?.HasStockAttackIntent != true && commandsEmpty && reactionsEmpty
                };
                if (reactions != null)
                {
                    row["left"] = foe.CombatState.AttackOfOpportunityCount;
                    row["ready"] = foe.CombatState.CanActInCombat;
                    row["remembers"] = rider.Memory.Contains(foe);
                    row["threatRider"] = rider.CombatState.EngagedBy.Contains(foe);
                    row["threatHorse"] = horse.CombatState.EngagedBy.Contains(foe);
                }
                fill?.Invoke(row);
                rows.Add(row);
            }
            catch (Exception ex) { error = kind + " " + ex.GetType().Name; }
        }

        private static void Enter(PointerController __instance) => active?.Pointer(__instance, true);
        private static void Leave(PointerController __instance) => active?.Pointer(__instance, false);

        private void Pointer(PointerController pointer, bool entering)
        {
            if (pointer != Game.Instance.DefaultPointerController) return;
            if (entering)
            {
                if (ticking || lastTick >= 0 && Time.frameCount != lastTick + 1) error = "Missing pointer update";
                lastTick = Time.frameCount;
                ticking = true;
            }
            Record(entering ? "enter" : "leave", row => {
                var stored = Read(pointer, "m_MouseDownOn") as GameObject;
                var handler = Read(pointer, "m_MouseDownHandler");
                var held = (bool)Read(pointer, "m_MouseDown");
                var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                row["witness"] = witness().DeepClone();
                row["highlight"] = turn == null ? null : (Read(turn, "m_HighlightedUnit") as UnitEntityData)?.UniqueId;
                row["hover"] = Hit(pointer.PointerOn);
                row["world"] = XYZ(pointer.WorldPosition);
                row["held"] = held;
                row["handler"] = Id(handler);
                row["handlerType"] = handler?.GetType().FullName;
                row["object"] = Id(stored);
                row["stored"] = Hit(stored);
                row["point"] = XYZ((Vector3)Read(pointer, "m_MouseDownWorldPosition"));
                var pixel = (Vector2)Read(pointer, "m_MouseDownCoord");
                row["pixel"] = new JArray(pixel.x, pixel.y);
                if ((bool)Read(pointer, "m_MouseDrag") || entering && held != down) error = "Drag or missing edge";
                if (entering || held == down) return;
                if (released || held && (int)Read(pointer, "m_MouseDownButton") != 0) error = "Unexpected press";
                down = held;
                released = !held;
                row["edge"] = held ? "down" : "up";
            });
            if (!entering) ticking = false;
        }

        public void ClearPrediction() => Record("clear");
        public void ActionPrediction(UnitCommand command, Kingmaker.TurnBasedMode.ActionsState state,
            Kingmaker.TurnBasedMode.PathVisualizer.VisualPathElement element) => Record("prediction", row => {
                var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                var attack = command as UnitAttack;
                row["exact"] = attack?.GetType() == typeof(UnitAttack) && ReferenceEquals(state, turn.ActionsStates);
                row["by"] = attack?.Executor?.UniqueId;
                row["to"] = attack?.Target?.UniqueId;
                row["overused"] = state.Overused;
                row["outside"] = state.IsOutOfRange;
                row["approach"] = XYZ(state.ApproachPoint);
            });

        // IgnoreClick and action prediction both build temporary commands.
        // Suppress only that nested simulation. A free-standing simulation
        // invalidates the entire scope, even if it dispatches nothing.
        private static void Predict() { if (active != null) active.predicting++; }
        private static void Predicted() { if (active != null) active.predicting--; }
        private static void Simulated()
        {
            if (active == null) return;
            if (active.predicting == 0) active.error = "Unbound simulation";
            active.Record("preview");
            active.simulating++;
        }
        private static void SimulationEnd() { if (active != null) active.simulating--; }
        private static void Pricing(bool ignored, TurnController context, UnitAttack selected) => active?.Record("native", r => {
            r["ignored"] = ignored;
            r["context"] = Id(context);
            r["selection"] = Id(selected);
            r["by"] = selected?.Executor?.UniqueId;
            r["to"] = selected?.Target?.UniqueId;
        });
        private static void Priced(bool __result) => active?.Record("paired", r => r["ignored"] = __result);
        private static void Ignore(bool __result)
        {
            Predicted();
            active?.Record("ignore", r => r["ignored"] = __result);
        }
        private static void Dispatch(IClickEventHandler handler, GameObject hit, Vector3 point, int button, bool simulate, bool muteEvents) =>
            active?.Record("dispatch", r => {
                r["handler"] = Id(handler); r["object"] = Id(hit); r["to"] = Hit(hit);
                r["point"] = XYZ(point); r["button"] = button;
                r["simulate"] = simulate; r["muteEvents"] = muteEvents;
            });
        private static void Handler(ClickUnitHandler __instance, GameObject gameObject, bool simulate, bool muteEvents) =>
            active?.Record("handler", r => {
                r["handler"] = Id(__instance); r["object"] = Id(gameObject); r["to"] = Hit(gameObject);
                r["simulate"] = simulate; r["muteEvents"] = muteEvents;
            });
        private static void Handled(bool __result) => active?.Record("handled", r => r["accepted"] = __result);
        private static void Dispatched(bool __result) => active?.Record("dispatched", r => r["accepted"] = __result);
        private static void Run(UnitCommands __instance, UnitCommand cmd) => active?.Command("run", __instance, cmd);
        private static void Ran(UnitCommands __instance, UnitCommand cmd) => active?.Command("ran", __instance, cmd);
        private static void End(UnitCommand __instance) => active?.Command("end", __instance.Executor?.Commands, __instance);
        private static void Paying(UnitCommand command) => active?.Command("paying", command.Executor?.Commands, command);
        private static void Paid(UnitCommand command) => active?.Command("paid", command.Executor?.Commands, command);
        private void Command(string kind, UnitCommands commands, UnitCommand cmd)
        {
            if (cmd == null || commands != rider.Commands && commands != horse.Commands && commands != foe.Commands) return;
            Record(kind, row => {
                var unit = commands == horse.Commands ? horse : commands == rider.Commands ? rider :
                    commands == foe.Commands ? foe : null;
                row["by"] = unit?.UniqueId;
                row["executor"] = cmd.Executor?.UniqueId;
                row["command"] = Id(cmd);
                row["type"] = cmd.GetType().Name;
                row["to"] = (cmd as UnitAttack)?.Target?.UniqueId;
                if (cmd is UnitMoveTo move)
                {
                    var order = pair?.CurrentPairCommand;
                    row["move"] = Id(cmd);
                    row["owned"] = unit == horse && order?.Mount == horse && order.ActionActor == rider &&
                        (order.Target == foe || reactions != null) && order.IsOwnDelegatedMove(cmd);
                    row["destination"] = XYZ(move.ApproachPoint);
                    row["finished"] = cmd.IsFinished;
                    row["result"] = cmd.Result.ToString();
                    if (kind == "end" && cmd.IsFinished && order != null)
                        row["stoppedInRange"] = order.StoppedInRange(move);
                }
            });
        }

        private void OnIntent(string phase, long generation, UnitEntityData principal, UnitEntityData target, string reason) =>
            Record("intent", row => {
                row["phase"] = phase; row["generation"] = generation;
                row["by"] = principal?.UniqueId; row["to"] = target?.UniqueId; row["reason"] = reason;
            });

        private void OnRequestStart(int number, UnitEntityData attacker, UnitEntityData target) =>
            Record("request-start", row => {
                row["request"] = number; row["by"] = attacker.UniqueId; row["to"] = target.UniqueId;
            });

        private void OnRequest(int number, UnitEntityData attacker, UnitEntityData target,
            int before, int after, bool accepted, string veto) => Record("request", row => {
                row["request"] = number; row["by"] = attacker.UniqueId; row["to"] = target.UniqueId;
                row["before"] = before; row["after"] = after;
                row["accepted"] = accepted; row["veto"] = veto;
            });

        internal JObject Capture() => new JObject {
            ["rider"] = rider.UniqueId, ["mount"] = horse.UniqueId, ["foe"] = foe.UniqueId,
            ["riderKey"] = plan.Who(rider), ["horseKey"] = plan.Who(horse), ["foeKey"] = plan.Who(foe),
            ["firstEvent"] = firstEvent,
            ["roster"] = plan.EncounterRoster(), ["requestCoverage"] = reactions?.CoversRequests(rider, horse),
            ["error"] = error, ["events"] = new JArray(plan.Events.Skip(firstEvent).Select(e => e.DeepClone())),
            ["complete"] = active == this && error == null && !ticking && !down && plan.Errors.Count == 0 &&
                predicting == 0 && simulating == 0 && (reactions == null ? recovery || released : reactions.CoversRequests(rider, horse)),
            ["recovery"] = recovery,
            ["mounted"] = pair != null, ["reaction"] = reactions != null, ["rows"] = rows.DeepClone()
        };
    }
}
