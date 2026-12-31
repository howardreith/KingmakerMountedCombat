using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Diagnostics
{
    // Companion recovery (lab-only): one ordered record of everything that happens to the life of the named units, from the first declared death
    // (or from before the load) to the end of the run. A revival counts for a rest only if it stands inside the game's own recovery call of that
    // rest, so the four native methods of a rest and the one that resurrects are watched beside the game's events. Every patch here only writes a
    // row: no argument, result or flag is touched, nothing is skipped, and all of them are gone when the log is disposed.
    internal sealed class CompanionRecoveryLog : IUnitLifeStateChanged, IUnitFinallyDeadHandler, IUnitResurrectedHandler, IUnitRestHandler, IRestFinishedHandler, IDisposable
    {
        private const string HarmonyId = "KingmakerMountedCombat.Diagnostics.CompanionRecoveryLog";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        internal const int Limit = 4000;

        // RestController.UseSpells brings the dead back and then lets the party cast; ApplyRestInterval calls it again and gives each living member
        // the night; StartScripted is the rest of a scene.
        private static readonly MethodInfo Recover = typeof(RestController).GetMethod("UseSpells", Any, null, Type.EmptyTypes, null);
        private static readonly MethodInfo Interval = typeof(RestController).GetMethod("ApplyRestInterval", Any, null, Type.EmptyTypes, null);
        private static readonly MethodInfo Scripted = typeof(RestController).GetMethod("StartScripted", Any, null, new[] { typeof(bool) }, null);
        private static readonly MethodInfo Night = typeof(RestController).GetMethod("HealAndApplyRest", Any, null, new[] { typeof(UnitEntityData), typeof(RestStatus) }, null);
        private static readonly MethodInfo Resurrect = typeof(UnitDescriptor).GetMethod("Resurrect", Any, null, new[] { typeof(float), typeof(bool), typeof(bool) }, null);
        // The game's own answer to a moving unit in turn-based combat, in every frame: for how much of the frame it may still walk.
        private static readonly MethodInfo Allowed = typeof(UnitMovementAgent).GetMethod("CanMoveInTurnBased", Any, null, new[] { typeof(float).MakeByRefType() }, null);
        private static readonly FieldInfo IsScripted = typeof(RestController).GetField("m_ScriptedRest", Any);
        private static CompanionRecoveryLog active;

        private readonly Func<UnitEntityData, string> name;
        private readonly Func<int> frame;
        private readonly Func<double> seconds;
        private readonly Func<UnitEntityData, JObject> vital;
        private readonly Func<IEnumerable<UnitEntityData>> roster;
        private readonly HarmonyInstance harmony = HarmonyInstance.Create(HarmonyId);
        private readonly IDisposable subscription;
        private JObject recovering, resting, scene;
        private UnitEntityData[] asked;
        private readonly Dictionary<string, double[]> walked = new Dictionary<string, double[]>();

        internal readonly JArray Rows = new JArray();
        internal readonly JObject Record;
        // The plan's step, or the loading run's, that is under way.
        internal string Step = "";
        internal int Count => Rows.Count;
        // Rows of one kind after the row from, and whether one of them is a native call that came to its end.
        internal int Since(int from, string kind) => Rows.Skip(from).Count(row => (string)row["k"] == kind);

        // name: the plan's name of a unit, null for everybody else, who gets no row. roster: whom the native recovery goes through.
        internal CompanionRecoveryLog(Func<UnitEntityData, string> name, Func<int> frame, Func<double> seconds, Func<UnitEntityData, JObject> vital, Func<IEnumerable<UnitEntityData>> roster)
        {
            if (active != null) throw new InvalidOperationException("A recovery log is already kept");
            if (new object[] { Recover, Interval, Scripted, Night, Resurrect, Allowed }.Contains(null) || IsScripted?.FieldType != typeof(bool)) throw new MissingMethodException("The native recovery of a rest, or the native turn-based movement, changed");
            this.name = name; this.frame = frame; this.seconds = seconds; this.vital = vital; this.roster = roster;
            Record = new JObject { ["rows"] = Rows, ["overflow"] = false, ["released"] = false };
            active = this;
            try
            {
                Watch(Recover, nameof(BeforeRecover), nameof(AfterRecover));
                Watch(Interval, nameof(BeforeInterval), nameof(AfterInterval));
                Watch(Scripted, nameof(BeforeScripted), nameof(AfterScripted));
                Watch(Night, nameof(BeforeNight), null);
                Watch(Resurrect, nameof(BeforeResurrect), nameof(AfterResurrect));
                harmony.Patch(Allowed, null, new HarmonyMethod(typeof(CompanionRecoveryLog).GetMethod(nameof(AfterAllowed), Any)) { prioritiy = Priority.Last });
                subscription = EventBus.Subscribe(this);
            }
            catch { Dispose(); throw; }
        }

        private void Watch(MethodInfo method, string before, string after) => harmony.Patch(method,
            new HarmonyMethod(typeof(CompanionRecoveryLog).GetMethod(before, Any)), after == null ? null : new HarmonyMethod(typeof(CompanionRecoveryLog).GetMethod(after, Any)));

        public void Dispose()
        {
            if (!ReferenceEquals(active, this)) return;
            active = null;
            try { subscription?.Dispose(); }
            finally
            {
                harmony.UnpatchAll(HarmonyId);
                Record["released"] = !new[] { Recover, Interval, Scripted, Night, Resurrect, Allowed }.Any(Patched);
            }
            // A watch that stays in the game is a failed cleanup of the run, not only a note in its record.
            if (!(bool)Record["released"]) throw new InvalidOperationException("The watch over the native rest was not taken back");
        }

        private bool Patched(MethodInfo method)
        {
            try { return harmony.GetPatchInfo(method)?.Owners.Contains(HarmonyId) == true; }
            catch (NullReferenceException) { return false; }
        }

        // ---- rows

        private JObject Add(string kind)
        {
            // More than the longest declared run can need: a record that was cut proves nothing and says so.
            if (Rows.Count >= Limit) { Record["overflow"] = true; return new JObject(); }
            var row = new JObject { ["n"] = Rows.Count + 1, ["f"] = frame(), ["s"] = Math.Round(seconds(), 3), ["step"] = Step, ["k"] = kind };
            Rows.Add(row);
            return row;
        }

        // The unit and the other of the two, owner or companion, as both are in this moment.
        private JObject Of(string kind, UnitEntityData unit)
        {
            var called = unit == null ? null : name(unit);
            if (called == null) return null;
            var row = Add(kind);
            row["unit"] = called; row["id"] = unit.UniqueId;
            row["is"] = Look(unit);
            row["other"] = Look(unit.Descriptor?.Master.Value ?? unit.Descriptor?.Pet);
            // A native call that threw never came to its end: what follows it in a later frame is not its own.
            if (Under(recovering)) row["recovery"] = recovering["n"];
            if (Under(resting)) row["interval"] = resting["n"];
            return row;
        }

        private bool Under(JObject call) => call != null && (int?)call["f"] == frame();

        private JObject Look(UnitEntityData unit)
        {
            if (unit == null) return null;
            try { return vital(unit); }
            catch (Exception error) { return new JObject { ["id"] = unit.UniqueId, ["fault"] = error.GetType().Name + ": " + error.Message }; }
        }

        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState previous) => Safely("life", log =>
        {
            var row = Of("life", unit);
            if (row != null) { row["state"] = unit.Descriptor.State.LifeState.ToString(); row["was"] = previous.ToString(); }
        });

        public void HandleUnitBecameFinallyDead(UnitEntityData unit) => Safely("finally", log => Of("finally", unit));

        public void HandleUnitResurrected(UnitEntityData unit) => Safely("resurrected", log => Of("resurrected", unit));

        public void HandleUnitRest(UnitEntityData unit) => Safely("rest", log => Of("rest", unit));

        public void HandleRestFinished(RestStatus status) => Safely("finished", log =>
        {
            var row = Add("finished");
            row["result"] = status.Result.ToString(); row["succeeded"] = status.RestSucceeded; row["applied"] = status.ApplyRest; row["skipped"] = status.SkipTime;
            row["sleepHours"] = Math.Round(status.SleepTime.TotalHours, 3); row["nightEncounter"] = status.NightRandomEncounter; row["huntingEncounter"] = status.HuntingRandomEncounter;
            row["rationsNeeded"] = status.RationsNeeded; row["special"] = status.SpecialCampingEncounter == null ? null : status.SpecialCampingEncounter.AssetGuid;
        });

        private JObject Call(string kind, RestController rest)
        {
            var row = Add(kind);
            row["phase"] = rest.CurrentPhase.ToString(); row["scripted"] = (bool)IsScripted.GetValue(rest);
            return row;
        }

        // Every member of the native roster that the plan names, with the two things the native choice asks (finally dead, and marked for a rest) and
        // with both of its pair as they are in this moment: whom the choice then passes over is seen here and nowhere else.
        private void Chosen(JObject row)
        {
            var all = roster().ToArray();
            asked = all.Where(unit => name(unit) != null).ToArray();
            row["others"] = all.Length - asked.Length;
            // Whom the plan does not name, by identity: a former companion or a summoned creature is shown to be among them, or not in the roster at all.
            row["strangers"] = new JArray(all.Where(unit => name(unit) == null).Select(unit => (object)new JObject { ["id"] = unit.UniqueId, ["blueprint"] = unit.Blueprint?.AssetGuid,
                ["finallyDead"] = unit.Descriptor.State.IsFinallyDead, ["resurrectOnRest"] = unit.Descriptor.State.ResurrectOnRest.Count }).ToArray());
            row["roster"] = Members();
        }
        // The same members when the call is over. A revival itself returns with the life state still Dead: the recovery call sets it Conscious and the
        // damage to one hit point short of all only afterwards, by hand and without an event, so this is the first moment in which either can be seen.
        private JArray Members() => new JArray(asked.Select(unit => (object)new JObject { ["unit"] = name(unit), ["id"] = unit.UniqueId,
            ["finallyDead"] = unit.Descriptor.State.IsFinallyDead, ["resurrectOnRest"] = unit.Descriptor.State.ResurrectOnRest.Count,
            ["is"] = Look(unit), ["other"] = Look(unit.Descriptor.Master.Value ?? unit.Descriptor.Pet) }).ToArray());

        // ---- the native calls. A fault of the record is written into it and never reaches the game.

        private static void Safely(string what, Action<CompanionRecoveryLog> write)
        {
            var log = active;
            if (log == null) return;
            try { write(log); }
            catch (Exception error) { log.Record["fault"] = log.Record["fault"] ?? what + ": " + error.GetType().Name + ": " + error.Message; }
        }

        // What the walking agent was allowed at last, after everybody who has a say in it: the seconds, the metres they are worth at its speed in that
        // moment, and the frames. The action cooldown that is charged for the walk is not read here: the two are compared by whoever judges the run.
        private static void AfterAllowed(UnitMovementAgent __instance, float deltaTime, bool __result) => Safely("allowed", log =>
        {
            var unit = __instance.Unit?.EntityData;
            if (!__result || unit == null || !CombatController.IsInTurnBasedCombat()) return;
            log.Walked(unit, deltaTime, unit.CurrentSpeedMps);
        });

        private void Walked(UnitEntityData unit, float allowed, float speed)
        {
            var called = name(unit);
            if (called == null) return;
            double[] sum;
            if (!walked.TryGetValue(called, out sum)) walked[called] = sum = new double[3];
            sum[0] += allowed; sum[1] += allowed * speed; sum[2]++;
        }

        // One unit's sum so far, and what came to it since an earlier one.
        internal double[] Walked(string unit) => walked.TryGetValue(unit, out var sum) ? (double[])sum.Clone() : new double[3];
        internal JArray Walked(string unit, double[] since) { var now = Walked(unit); return new JArray(Math.Round(now[0] - since[0], 4), Math.Round(now[1] - since[1], 3), (int)(now[2] - since[2])); }

        private void Done(JObject row) { if (row != null) row["done"] = Rows.Count; }

        private static void BeforeRecover(RestController __instance) => Safely("recover", log => { log.recovering = null; var row = log.Call("recover", __instance); log.Chosen(row); if (log.Under(log.resting)) row["interval"] = log.resting["n"]; log.recovering = row; });
        private static void AfterRecover(bool __result) => Safely("recovered", log => { log.Done(log.recovering); if (log.recovering != null) { log.recovering["cast"] = __result; log.recovering["ended"] = log.Members(); } log.recovering = null; });
        private static void BeforeInterval(RestController __instance) => Safely("interval", log => { log.resting = null; log.resting = log.Call("interval", __instance); });
        private static void AfterInterval() => Safely("interval", log => { log.Done(log.resting); log.resting = null; });
        private static void BeforeScripted(RestController __instance, bool immediate) => Safely("scene", log => { log.scene = log.Call("scene", __instance); log.scene["immediate"] = immediate; });
        private static void AfterScripted() => Safely("scene", log => { log.Done(log.scene); log.scene = null; });
        private static void BeforeNight(UnitEntityData unit) => Safely("night", log => log.Of("night", unit));
        private static void BeforeResurrect(UnitDescriptor __instance, ref JObject __state)
        {
            JObject row = null;
            Safely("try", log => row = log.Of("try", __instance.Unit));
            __state = row;
        }
        private static void AfterResurrect(UnitDescriptor __instance, JObject __state) => Safely("tried", log => { log.Done(__state); if (__state != null) __state["left"] = log.Look(__instance.Unit); });

        // ---- one unit

        // Read only. party: whether its owner (or itself) is one of the party; the game keeps no companion in Player.Party.
        internal static JObject Vital(UnitEntityData unit, long? generation)
        {
            var d = unit.Descriptor;
            var state = d.State;
            var game = Game.Instance;
            var owner = d.Master.Value ?? unit;
            return new JObject
            {
                ["id"] = unit.UniqueId, ["blueprint"] = unit.Blueprint.AssetGuid, ["life"] = state.LifeState.ToString(), ["conscious"] = state.IsConscious, ["dead"] = state.IsDead, ["finallyDead"] = state.IsFinallyDead,
                ["deathDoor"] = state.HasCondition(UnitCondition.DeathDoor), ["resurrectOnRest"] = state.ResurrectOnRest.Count, ["forceKill"] = (bool)state.ForceKill,
                ["hp"] = unit.HPLeft, ["damage"] = unit.Damage, ["nonLethal"] = unit.DamageNonLethal, ["maxHp"] = unit.Stats.HitPoints.ModifiedValue, ["constitution"] = unit.Stats.Constitution.ModifiedValue,
                ["negativeLevels"] = d.Get<UnitPartNegativeLevels>()?.Count ?? 0,
                ["conditions"] = new JArray(Enum.GetValues(typeof(UnitCondition)).Cast<UnitCondition>().Where(state.HasCondition).Select(condition => (object)condition.ToString()).ToArray()),
                ["isPet"] = d.IsPet, ["master"] = d.Master.Value?.UniqueId, ["pet"] = d.Pet?.UniqueId, ["generation"] = generation,
                ["party"] = game.Player.PartyCharacters.Any(one => ReferenceEquals(one.Value, owner)), ["listed"] = game.Player.AllCharacters.Contains(unit),
                ["inGame"] = unit.IsInGame, ["inState"] = unit.IsInState, ["awake"] = game.State.AwakeUnits.Contains(unit), ["hidden"] = unit.IsHiddenBecauseDead, ["view"] = unit.View != null,
                ["controllable"] = unit.IsDirectlyControllable, ["area"] = game.CurrentlyLoadedArea?.AssetGuidThreadSafe
            };
        }
    }
}
