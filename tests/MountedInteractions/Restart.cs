using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities;
using TurnBased.Controllers;

// A scene in the middle of a fight takes everybody out of combat and hands them back to their enemies. The game notices the end of the
// fight only when the scene ends (UnitCombatJoinController.Activate) and starts the next fight in that same Game.Tick, so no update of
// the mod runs between the two. Fights end and begin here through the game's own mode switch and its own join controller.
static class Restart
{
    internal sealed class Rolls : IGlobalSubscriber, IGlobalRulebookHandler<RuleAttackWithWeapon>
    {
        public readonly List<string> All = new List<string>();
        public void OnEventAboutToTrigger(RuleAttackWithWeapon rule) { }
        // Only a blow for which the game threw its die.
        public void OnEventDidTrigger(RuleAttackWithWeapon rule)
        {
            if (rule.AttackRoll == null || (int)rule.AttackRoll.Roll < 1) return;
            // A rider's own blow counts only in that rider's own turn.
            var astray = !rule.IsAttackOfOpportunity && Fight.Initialized && (rule.Initiator.UniqueId == "Rider" || rule.Initiator.UniqueId == "Second") && Fight.CurrentTurn?.Unit != rule.Initiator;
            blows++;
            All.Add(rule.Initiator.UniqueId + ">" + rule.Target.UniqueId + (rule.IsAttackOfOpportunity ? " aoo" : astray ? " astray" : ""));
        }
        public int Of(UnitEntityData by, UnitEntityData on) => All.Count(roll => roll == by.UniqueId + ">" + on.UniqueId);
    }

    private static GameMode scene;
    private static bool SceneMode(GameModeType type, ref GameMode __result)
    {
        if (type != GameModeType.Cutscene) return true;
        __result = scene;
        return false;
    }
    private static bool Quiet() => false;

    // Every native end by the turn it ended, and every native preparation of the running fight by its round.
    internal static readonly List<TurnController> ends = new List<TurnController>();
    internal static readonly List<string> prepares = new List<string>();
    private static void Ending(TurnController __instance) { ends.Add(__instance); Chronicle.Add("ends", __instance.Unit, __instance); }
    private static void Beginning(UnitEntityData unit) { Chronicle.Add("begins", unit, null); }
    // Who was prepared, and so given back every cost, before the old costs had run out.
    internal static readonly List<string> early = new List<string>();
    private static void Preparing(TurnController __instance)
    {
        // Native gives the reactions and every cost back in here, and nobody before.
        if (spent.Remove(__instance.Unit) && __instance.Unit.CombatState.AttackOfOpportunityCount != 0) regained.Add(__instance.Unit.UniqueId);
        Weigh("before the preparation of " + __instance.Unit.UniqueId); closed = -1;
        if (kept != null && kept.Contains(__instance.Unit)) { var index = Array.IndexOf(kept, __instance.Unit); was[2 * index] = was[2 * index + 1] = 0; }
        if (purse != null && atThePreparation == null && purse.Take(2).Contains(__instance.Unit)) { atThePreparation = Purse(); preparedAt = Clock; debitsThen = debits.Count; }
        prepares.Add(Fight.RoundNumber + ":" + __instance.Unit.UniqueId);
        Chronicle.Add("prepared", __instance.Unit, __instance);
        var owed = __instance.Unit.CombatState.Cooldown;
        if (Math.Max(owed.StandardAction, Math.Max(owed.MoveAction, owed.SwiftAction)) > 0.01f) early.Add(prepares.Last() + " owes " + owed.StandardAction + "/" + owed.MoveAction + "/" + owed.SwiftAction);
    }
    private static double Clock => Game.Instance.TimeController.GameTime.TotalSeconds;
    // The costs of these units when a turn is first forced to its end, after the last end, and when one of the first two, the pair, is next prepared; null while nobody asks.
    private static UnitEntityData[] purse; private static float[] atTheEnd, afterTheEnd, atThePreparation; private static double endedAt, preparedAt; private static int debitsThen;
    private static float[] Purse() => purse.Select(unit => unit.CombatState.Cooldown).SelectMany(cost => new[] { cost.StandardAction, cost.MoveAction, cost.SwiftAction }).ToArray();
    // Who has no reaction left until the next preparation, and who got one before it.
    private static readonly List<UnitEntityData> spent = new List<UnitEntityData>(); private static readonly List<string> regained = new List<string>();
    // All blows and the number of them, and of the commands charged for, when the fight began.
    private static int blows, blowsThen, debitsAtStart;
    // While whole rounds are fought ("Kept"): Standard and Swift of these units when last looked at, the first thing wrong with them, and how many commands had been charged for when a turn was ended.
    private static UnitEntityData[] kept; private static float[] was; private static double wasAt; private static string taken; private static int closed;
    private static float[] Owed() => kept.Select(unit => unit.CombatState.Cooldown).SelectMany(cost => new[] { cost.StandardAction, cost.SwiftAction }).ToArray();
    private static void Weigh(string when)
    {
        if (kept == null) return;
        var now = Owed();
        for (var index = 0; index < now.Length; index++)
            if (taken == null && now[index] < Math.Max(0, was[index] - (Clock - wasAt)) - 0.06) taken = kept[index / 2].UniqueId + " owes " + now[index] + " " + when + ", and " + was[index] + " " + (Clock - wasAt) + " s earlier";
        if (taken == null && closed >= 0 && debits.Count != closed) taken = "the end of a turn is charged for, " + when + ": " + debits.Last().Executor?.UniqueId + " " + debits.Last().GetType().Name;
        was = now; wasAt = Clock;
    }
    // In these rounds a cost only runs out until its unit is prepared, the end of a turn is charged for with no command, every blow is paid once and nothing else is, and every turn ends.
    private static void Kept(Table table, Rolls rolls, UnitEntityData[] units, Action rounds)
    {
        kept = units; was = Owed(); wasAt = Clock; taken = null; closed = -1; var billed = debits.Count; var struck = rolls.All.Count;
        rounds(); Weigh("at the end"); kept = null;
        table.Check(taken == null, "no cost is given back and no end is charged for: " + taken);
        var paid = debits.Skip(billed).Where(order => order.Type != Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Move).ToArray();
        table.Check(paid.Length == rolls.All.Count - struck, "every blow is paid once, and nothing else: " + string.Join(", ", paid.Select(order => order.Executor?.UniqueId + " " + order.GetType().Name).ToArray()) + " for " + string.Join(", ", rolls.All.Skip(struck).ToArray()));
        table.Check(Unended(Chronicle.Record, Fight.RoundNumber) == null, "every turn of these rounds ended once: " + Unended(Chronicle.Record, Fight.RoundNumber));
    }
    // The first turn of a round before this one that was not prepared once and, after that, ended once; or null.
    private static string Unended(IList<Chronicle.Entry> record, int round)
    {
        foreach (var turn in record.Where(entry => entry.What == "prepared" || entry.What == "ends").GroupBy(entry => entry.Turn))
        {
            var said = string.Join(" ", turn.Select(entry => entry.What).ToArray());
            if (said != "prepared ends" && (turn.First().Round < round || said != "prepared")) return turn.First().Round + ":" + turn.First().Unit + " " + said;
        }
        return null;
    }
    private static void Forcing() { Weigh("before a turn is ended"); if (kept != null && closed < 0) closed = debits.Count; if (purse != null && atTheEnd == null) atTheEnd = Purse(); }
    private static void HasEnded() { Weigh("after a turn has ended"); if (purse != null) { afterTheEnd = Purse(); endedAt = Clock; } }
    private static string Say(float[] costs) => costs == null ? "nothing" : string.Join("/", costs.Select(cost => cost.ToString("0.###")).ToArray());
    // Costs only run out with the game's time: none has grown, and none has shrunk by more than the time that passed.
    private static bool OnlyRanOut(float[] then, float[] now, double passed) => then != null && now != null && then.Zip(now, (was, left) => left <= was + 0.001f && left >= Math.Max(0, was - passed) - 0.001f).All(right => right);
    // Every roll the turn controller is told, every die the game throws for one, and every command the game charges for.
    private static readonly List<string> told = new List<string>(); private static int thrown;
    internal static readonly List<Kingmaker.UnitLogic.Commands.Base.UnitCommand> debits = new List<Kingmaker.UnitLogic.Commands.Base.UnitCommand>();
    private static void Telling(Kingmaker.RuleSystem.Rules.RuleInitiativeRoll rule) => told.Add(((Kingmaker.RuleSystem.RulebookEvent)rule).Initiator.UniqueId + " " + rule.Result);
    private static void Rolling() => thrown++;
    // Those of them that cost a full round when they were charged for.
    internal static readonly HashSet<Kingmaker.UnitLogic.Commands.Base.UnitCommand> whole = new HashSet<Kingmaker.UnitLogic.Commands.Base.UnitCommand>();
    // And whoever paid for the command of another.
    internal static readonly List<string> misbilled = new List<string>();
    private static void Debiting(UnitEntityData __instance, Kingmaker.UnitLogic.Commands.Base.UnitCommand command)
    {
        debits.Add(command); if (command.Executor != __instance) misbilled.Add(__instance.UniqueId + " for " + command.Executor?.UniqueId + " " + command.GetType().Name);
        if (TurnBased.Utility.UnitCommandExtensions.IsFullRoundAction(command)) whole.Add(command);
    }
    // What the game's initiative tracker is given to show.
    internal static string[] Tracker()
    {
        var turns = Bridge("UnifiedTurn"); var entered = turns.GetType().GetMethod("BeginTrackerProjection", All).Invoke(turns, null);
        try { return Fight.SortedUnits.Select(unit => unit.UniqueId).ToArray(); }
        finally { turns.GetType().GetMethod("EndTrackerProjection", All).Invoke(turns, new[] { entered }); }
    }
    // Null if the tracker shows everybody whom the game will ask, in the game's order, and only these are left out.
    internal static string Mistracked(params string[] hidden)
    {
        var shown = Tracker(); var native = Fight.SortedUnits.Select(unit => unit.UniqueId).ToArray();
        return native.Intersect(hidden).Count() == hidden.Length && shown.SequenceEqual(native.Except(hidden)) ? null : "shown " + string.Join(", ", shown) + " of " + string.Join(", ", native);
    }
    private static void Starting() { blowsThen = blows; debitsAtStart = debits.Count; prepares.Clear(); Chronicle.Record.Clear(); }

    internal static void Install()
    {
        var watch = HarmonyInstance.Create("kmc.tests.turns");
        const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Action<Type, string, string> see = (type, native, stand) => watch.Patch(type.GetMethod(native, own), new HarmonyMethod(typeof(Restart).GetMethod(stand, BindingFlags.Static | BindingFlags.NonPublic)));
        see(typeof(TurnController), "End", nameof(Ending));
        see(typeof(TurnController), "Prepare", nameof(Preparing));
        see(typeof(CombatController), "StartTurn", nameof(Beginning));
        see(typeof(CombatController), "HandleCombatStart", nameof(Starting));
        see(typeof(TurnController), "ForceToEnd", nameof(Forcing));
        see(typeof(CombatController), "HandleUnitRollsInitiative", nameof(Telling));
        see(typeof(Kingmaker.RuleSystem.Rules.RuleInitiativeRoll), "OnTrigger", nameof(Rolling));
        see(typeof(UnitEntityData), "UpdateCooldowns", nameof(Debiting));
        watch.Patch(typeof(TurnController).GetMethod("End", own), null, new HarmonyMethod(typeof(Restart).GetMethod(nameof(HasEnded), BindingFlags.Static | BindingFlags.NonPublic)));
        var harmony = HarmonyInstance.Create("kmc.tests.scene");
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Action<MethodBase, string> replace = (native, stand) => harmony.Patch(native, new HarmonyMethod(typeof(Restart).GetMethod(stand, BindingFlags.Static | BindingFlags.NonPublic)));
        replace(typeof(GameModesFactory).GetMethod("Create", any), nameof(SceneMode));
        // Drawn weapons and their sounds.
        replace(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethod("OnCombatStateChanged", any), nameof(Quiet));
        // Sparks and blood where a blow lands.
        replace(typeof(Kingmaker.Visual.HitSystem.HitPlayer).GetMethod("PlayDamageHit", any), nameof(Quiet));
        // What native leaves for Unity's next frame.
        replace(typeof(UniRx.MainThreadDispatcher).GetMethod("Post", any), nameof(NextFrame));
        replace(typeof(AkSoundEngine).GetMethod("SetSwitch", new[] { typeof(string), typeof(string), typeof(UnityEngine.GameObject) }), nameof(Quiet));
        replace(typeof(AkGameObj).GetMethod("Awake", any), nameof(Quiet));
        replace(typeof(AkGameObj).GetMethod("OnEnable", any), nameof(Quiet));
    }

    private static bool NextFrame(Action<object> action, object state) { Ground.Answers.Add(() => action(state)); return false; }

    internal static CombatController Fight => Game.Instance.TurnBasedCombatController;

    static void Mode(Table table, string change, GameModeType type)
    {
        // The stand-in modes have no camera of their own.
        var camera = Game.Instance.CameraController;
        Game.Instance.Call(change, type);
        Game.Instance.Set("CameraController", camera);
        table.World.Set("mode", ((Stack<GameMode>)Game.Instance.Get("m_GameModes")).Peek());
    }

    static void Knows(UnitEntityData one, UnitEntityData other) { one.Memory.Add(other); other.Memory.Add(one); }

    internal static List<string> Lines(string start) => ErrorLog.Lines.Where(line => line.Contains(start)).ToList();
    internal static int Prepared => Lines("Paired activation prepared: ").Count;

    static void SceneStarts(Table table)
    {
        scene = new GameMode(GameModeType.Cutscene, new IController[] { Fight });
        Mode(table, "DoStartMode", GameModeType.Cutscene);
    }

    // As Game.Tick: the queued end of the scene, then the controllers of the ordinary mode, then the mod's update.
    static void SceneEnds(Table table)
    {
        Mode(table, "DoStopMode", GameModeType.Cutscene);
        Runner.Trace("scene over: party in combat " + Game.Instance.Player.IsInCombat + ", controller initialized " + Fight.Initialized);
    }

    // Everybody else passes until it is the rider's turn; who had one on the way.
    static List<string> RidersTurn(Table table)
    {
        var turns = new List<string>();
        for (var frame = 0; frame < 2000 && !(Fight.CurrentTurn != null && Fight.CurrentTurn.Unit == table.Rider && Fight.CurrentTurn.Status == TurnController.TurnStatus.Preparing); frame++)
        {
            var turn = Fight.CurrentTurn;
            if (turn != null && turn.Unit != table.Rider)
            {
                if (turns.Count == 0 || turns.Last() != turn.Unit.UniqueId) turns.Add(turn.Unit.UniqueId);
                if (turn.Status != TurnController.TurnStatus.Ending) turn.ForceToEnd();
            }
            table.Frames(1);
        }
        table.Check(Fight.CurrentTurn != null && Fight.CurrentTurn.Unit == table.Rider, "it is the rider's turn");
        table.Frames(3);
        return turns;
    }

    // The first fight, to the middle of the rider's full attack, and the scene that ends it.
    static Table Interrupted(bool mountLeavesFirst, bool peace, out UnitEntityData enemy, out Rolls rolls, bool mountFirst = false, bool leaves = true)
    {
        var table = Prepare();
        table.World.Arm(table.Rider);
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        club.Type.Set("m_DamageType", new DamageTypeDescription()).Set("m_BaseDamage", new DiceFormula(1, DiceType.D4)).Set("m_CriticalRollEdge", 20);
        club.Set("m_DamageType", new DamageTypeDescription());
        foreach (var looks in new object[] { club.Get("m_VisualParameters"), club.Type.VisualParameters })
            looks.Set("m_Projectiles", new Kingmaker.Blueprints.BlueprintProjectile[0]);
        enemy = table.World.Enemy("Enemy", 2.6f, 0);
        enemy.Stats.HitPoints.BaseValue = 100000;
        foreach (var one in new[] { table.Rider, table.Mount, enemy })
            one.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        rolls = new Rolls();
        EventBus.Subscribe(rolls);
        foreach (var one in new[] { table.Rider, table.Mount }) Knows(one, enemy);
        if (mountFirst) table.Fight(table.Mount, table.Rider, enemy); else table.Fight(table.Rider, table.Mount, enemy);
        table.Check(Prepared == 1, "the first fight begins with one paired turn");
        table.Attack(enemy);
        var by = table.Rider; var on = enemy; var seen = rolls;
        table.Until(() => Table.Standard(by) > 0 || seen.Of(by, on) > 0, 6, "the rider attacks in the first fight");
        if (!leaves) return table;
        SceneStarts(table);
        table.Frames(3);
        foreach (var unit in mountLeavesFirst ? new[] { table.Mount, table.Rider, enemy } : new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        table.Frames(5);
        table.Check(Game.Instance.Player.IsInCombat, "during the scene the game still takes the party for fighting");
        table.Check(!table.Rider.IsInCombat && !table.Mount.IsInCombat, "nobody is in combat");
        table.Check(table.Riding, "the rider stays in the saddle");
        rolls.All.Clear();
        if (peace)
        {
            enemy.Descriptor.State.IsIgnoredByCombat.Retain();
            SceneEnds(table);
            table.Frames(3);
            table.Check(!Game.Instance.Player.IsInCombat, "there is peace for a moment");
            enemy.Descriptor.State.IsIgnoredByCombat.Release();
            table.Frames(1);
        }
        else { SceneEnds(table); table.Frames(1); }
        table.Check(Game.Instance.Player.IsInCombat && table.Rider.IsInCombat && table.Mount.IsInCombat && Fight.Initialized, "the next fight has begun");
        table.Check(rolls.All.Count == 0, "no blow of the first fight is struck in the second");
        return table;
    }

    [Scenario("A scene ends one fight and the next begins at once: the rider attacks from the saddle", "rider leaves first", "mount leaves first", "peace between", "mount acts first")]
    static void Attack(string kind)
    {
        UnitEntityData enemy; Rolls rolls;
        var table = Interrupted(kind == "mount leaves first", kind == "peace between", out enemy, out rolls, kind == "mount acts first");
        var before = Prepared;
        var first = RidersTurn(table);
        Runner.Trace("turns " + string.Join(",", first.ToArray()) + "; prepared " + before + " -> " + Prepared + "; round " + Fight.RoundNumber);
        table.Check(Table.Standard(table.Rider) == 0, "the rider can act");
        table.Check(rolls.Of(table.Rider, enemy) == 0 && !Table.Orders(table.Rider).Any() && !Table.Orders(table.Mount).Any(), "nothing of the first fight goes on by itself");
        table.Attack(enemy);
        var foe = enemy;
        table.Until(() => rolls.Of(table.Rider, foe) > 0 || Lines("refused for its spent actor").Count > 0, 8, "the click is answered");
        foreach (var line in Lines("refused for its spent actor")) Runner.Trace("REFUSED " + line);
        table.Check(rolls.Of(table.Rider, enemy) > 0, "the rider's own blow falls on the enemy in this turn");
        table.Check(Prepared == before + 1, "one paired turn is prepared in the new fight");
        table.Check(Table.Standard(table.Mount) == 0, "the horse can act beside the rider");
        table.Check(!first.Contains(table.Mount.UniqueId), "the horse has no turn of its own before it");
        table.Check(Fight.CurrentTurn != null && Fight.CurrentTurn.Unit == table.Rider, "it is still the rider's turn");
        table.Check(Table.Standard(table.Rider) == 6, "the blow cost the rider a standard action");
        table.Check(table.Riding, "the rider stayed in the saddle");
        // The turn ends, the enemy acts, and the next one brings one new allocation: the horse never acts alone.
        table.TurnOf(enemy);
        var turns = new List<string>();
        table.Watch = () => { if (Fight.CurrentTurn != null && (turns.Count == 0 || turns.Last() != Fight.CurrentTurn.Unit.UniqueId)) turns.Add(Fight.CurrentTurn.Unit.UniqueId); };
        table.TurnOf(table.Rider);
        table.Frames(3);
        table.Check(!turns.Contains(table.Mount.UniqueId), "the horse has no turn of its own: " + string.Join(",", turns.ToArray()));
        table.Check(Prepared == before + 2 && Table.Standard(table.Rider) == 0, "the next turn is prepared once and the rider can act again");
    }

    // A loaded save hands every fighter its place in the fight before the game has put it into a group (SceneEntitiesState.PostLoad). A group counts its
    // fighters; one counted twice is in combat after its last one has died, and a fight in turns goes on (cav08-bearboar-cold-bear-saveturns-01 and -02).
    [Scenario("The last enemy dies: the fight in turns is over at once, a loaded one too", "not loaded", "loaded")]
    static void LoadedFightEnds(string kind)
    {
        var table = Prepare();
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        foreach (var one in new[] { table.Rider, table.Mount, enemy })
            one.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        foreach (var one in new[] { table.Rider, table.Mount }) Knows(one, enemy);
        table.Fight(table.Rider, table.Mount, enemy);
        table.Frames(3);
        var all = new[] { table.Rider, table.Mount, enemy };
        if (kind == "loaded")
        {
            var store = AppDomain.CurrentDomain.GetAssemblies().Single(one => one.GetName().Name == "KingmakerMountedCombat").GetType("KingmakerMountedCombat.Integration.NativeCombatActorPersistence", true);
            const BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
            var saved = all.Select(unit => store.GetMethod("Capture", hidden, null, new[] { typeof(UnitEntityData) }, null).Invoke(null, new object[] { unit })).ToArray();
            Game.Instance.UnitGroupsController.Clear();
            foreach (var unit in all)
            {
                EventBus.Unsubscribe(unit.CombatState);
                unit.Set("m_Group", null).Set("CombatState", new Kingmaker.Controllers.Combat.UnitCombatState(unit));
            }
            for (var index = 0; index < all.Length; index++) store.GetMethod("RestoreActor", hidden).Invoke(null, new object[] { all[index], saved[index], Game.Instance.TimeController.GameTime.Ticks });
        }
        foreach (var group in all.Select(unit => unit.Group).Distinct().ToArray())
        {
            var fighters = all.Count(unit => unit.Group == group && unit.IsInCombat);
            Runner.Trace(kind + ": group " + group.Id + " counts " + group.IsInCombat.GuardCount + " for " + fighters);
            table.Check(fighters > 0 && group.IsInCombat.GuardCount == fighters, "every fighter is counted once");
        }
        table.Check(Game.Instance.Player.IsInCombat && enemy.IsInCombat && Fight.Initialized, "the fight is on");
        enemy.Descriptor.State.Set("LifeState", Kingmaker.UnitLogic.UnitLifeState.Dead).Set("IsFinallyDead", true);
        enemy.LeaveCombat();
        var leave = new Kingmaker.Controllers.Combat.UnitCombatLeaveController();
        for (var frame = 0; frame < 5 && Game.Instance.Player.IsInCombat; frame++) { table.Frames(1); leave.Tick(); }
        table.Frames(1);
        table.Check(!Game.Instance.Player.IsInCombat && all.All(unit => !unit.IsInCombat), "the fight is over with its last enemy");
    }

    [Scenario("The rider dismounted in the first fight: both act for themselves in the next")]
    static void Dismounted()
    {
        UnitEntityData enemy; Rolls rolls;
        var table = Interrupted(false, false, out enemy, out rolls, false, false);
        table.GetOff();
        table.Frames(2);
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        // No update of the mod: the scene is over in the frame in which it began.
        SceneEnds(table);
        table.Frames(1);
        var turns = new List<string>();
        table.Watch = () => { if (Fight.CurrentTurn != null) { turns.Add(Fight.CurrentTurn.Unit.UniqueId); if (Fight.CurrentTurn.Unit != table.Rider || turns.Count > 3) Fight.CurrentTurn.ForceToEnd(); } };
        table.Until(() => turns.Contains(table.Rider.UniqueId) && turns.Contains(table.Mount.UniqueId) || Fight.RoundNumber > 1, 20, "both had a turn");
        table.Check(turns.Contains(table.Mount.UniqueId) && Fight.RoundNumber == 1, "the horse acts in the first round of the new fight: " + string.Join(",", turns.Distinct().ToArray()));
    }

    [Scenario("A scene inside one fight gives nobody a second turn")]
    static void SameFight()
    {
        UnitEntityData enemy; Rolls rolls;
        var table = Interrupted(false, false, out enemy, out rolls, false, false);
        table.Frames(5);
        var before = Prepared; var paid = Table.Standard(table.Rider);
        var turn = Fight.CurrentTurn;
        SceneStarts(table); table.Frames(5); SceneEnds(table); table.Frames(2);
        Runner.Trace("same turn " + (turn == Fight.CurrentTurn) + ", of " + (turn == null ? "nobody" : turn.Unit.UniqueId) + ", paid " + paid + " -> " + Table.Standard(table.Rider) + ", prepared " + before + " -> " + Prepared);
        table.Check(turn != null && turn.Unit == table.Rider && ReferenceEquals(turn, Fight.CurrentTurn), "the rider's turn goes on");
        table.Check(Game.Instance.Player.IsInCombat && Prepared == before && paid == 6 && Table.Standard(table.Rider) > 5.5f, "nothing is prepared or given back");
    }

    [Scenario("The rider alone leaves the fight and comes back while the enemy goes on: nothing is given back")]
    static void LeavesAndRejoins()
    {
        UnitEntityData enemy; Rolls rolls;
        var table = Interrupted(false, false, out enemy, out rolls, false, false);
        table.Frames(5);
        var before = Prepared;
        SceneStarts(table);
        table.Rider.LeaveCombat();
        table.Frames(3);
        table.Rider.JoinCombat();
        table.Frames(2);
        SceneEnds(table);
        table.Frames(3);
        table.Check(Game.Instance.Player.IsInCombat && Prepared == before, "no new paired turn is prepared for a rider who only stepped out");
    }

    [Scenario("The scene cuts the rider off in the middle of an attack: the next fight owes no blow, and a new order walks up and strikes")]
    static void MidAttackThenApproach()
    {
        var table = Prepare();
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls);
        table.Fight(table.Rider, table.Mount, enemy);
        table.Attack(enemy);
        table.Until(() => Table.Orders(table.Rider).Any(order => order.IsStarted), 4, "the attack has begun");
        table.Check(rolls.All.Count == 0, "no blow has fallen yet");
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        table.Frames(3);
        table.Moves(enemy, 9, 0); table.Frames(1);
        SceneEnds(table); table.Frames(1);
        var before = Prepared;
        RidersTurn(table);
        table.Seconds(1);
        table.Check(rolls.All.Count == 0 && !Table.Orders(table.Rider).Any() && !Table.Orders(table.Mount).Any(), "nothing of the first fight is left to do");
        table.Check(Prepared == before + 1, "one paired turn");
        var from = table.Mount.Position;
        var foe = enemy;
        table.Attack(enemy);
        table.Until(() => rolls.Of(table.Rider, foe) > 0 || Lines("refused for its spent actor").Count > 0, 10, "the click is answered");
        table.Check(rolls.Of(table.Rider, enemy) == 1 && (table.Mount.Position - from).magnitude > 2, "the horse walks up and the rider strikes");
        table.Check(Table.Standard(table.Rider) == 6 && Table.Walked(table.Mount) > 0 && Table.Standard(table.Mount) == 0, "the rider paid the blow, the horse the way");
    }

    // The one case in which the orders to things in the world and a restarted fight meet.
    [Scenario("The scene comes while the rider is on the way to a thing: the next fight brings no old order back, and a new one is used and paid once", Table.Chest, Table.Door, Table.SkillCheck, Table.Trap, AlsoOnFoot = true)]
    static void OnTheWayToAThing(string kind)
    {
        var table = Prepare(ref kind);
        var enemy = table.World.Enemy("Enemy", 0, -9);
        Rolls rolls; Meet(table, enemy, out rolls);
        table.Fight(table.Rider, table.Mount, enemy);
        var target = table.Place(kind, 7, 0);
        table.Click(target);
        table.OnTheWay(target);
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        table.Frames(3);
        SceneEnds(table); table.Frames(1);
        table.Check(Game.Instance.Player.IsInCombat && table.Rider.IsInCombat && table.Mount.IsInCombat && Fight.Initialized, "the next fight has begun");
        Runner.Trace("the next fight begins: " + table.State());
        var before = Prepared;
        var turns = RidersTurn(table);
        var place = table.Walker.Position;
        table.Seconds(3);
        Runner.Trace("turns before the rider's " + string.Join(",", turns.ToArray()) + "; " + table.State());
        table.NotUsed(target);
        table.Check(table.Idle && (table.Walker.Position - place).magnitude < 0.1f, "nothing of the first fight is left to do");
        table.Check(Table.Standard(table.Rider) == 0 && Table.Walked(table.Walker) == 0, "the new turn is whole");
        if (table.Walker == table.Mount) table.Check(!turns.Contains(table.Mount.UniqueId) && Prepared == before + 1, "the pair shares one turn");
        table.TurnOf(table.Rider);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        var walk = table.Walker == table.Rider ? 3 : table.CostOf(table.Came(table.Walker));
        table.Check(Table.Standard(table.Rider) == 6 && walk > 0 && Math.Abs(Table.Walked(table.Walker) - walk) < 0.1f, "the use and the walk are paid once: " + Table.Standard(table.Rider) + " and " + Table.Walked(table.Walker) + " for " + walk);
        if (table.Walker == table.Mount) table.Check(Table.Walked(table.Rider) == 0 && Table.Standard(table.Mount) == 0, "each paid for their own part only");
    }

    internal static Table Prepare() { var kind = Table.Chest; return Prepare(ref kind); }

    internal static Table Prepare(ref string kind)
    {
        // Before the mod loads: what it hooks is compiled then, with small calls such as the sound's built in.
        Install();
        var table = Table.For(ref kind);
        // As in the game, turn-based mode is on before any scene. Otherwise the scene's own activation switches it on and rebuilds the fight.
        Fight.Set("m_Enabled", true);
        return table;
    }

    internal static void Meet(Table table, UnitEntityData enemy, out Rolls rolls, params UnitEntityData[] more)
    {
        var party = new[] { table.Rider, table.Mount }.Concat(more).ToArray();
        foreach (var one in party) Knows(one, enemy);
        foreach (var one in party.Concat(new[] { enemy }))
            one.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        table.World.Arm(table.Rider);
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        club.Type.Set("m_DamageType", new DamageTypeDescription()).Set("m_BaseDamage", new DiceFormula(1, DiceType.D4)).Set("m_CriticalRollEdge", 20);
        club.Set("m_DamageType", new DamageTypeDescription());
        foreach (var looks in new object[] { club.Get("m_VisualParameters"), club.Type.VisualParameters }) looks.Set("m_Projectiles", new Kingmaker.Blueprints.BlueprintProjectile[0]);
        enemy.Stats.HitPoints.BaseValue = 100000;
        rolls = new Rolls();
        EventBus.Subscribe(rolls);
    }

    [Scenario("Two pairs: each has its one turn in the next fight")]
    static void TwoPairs()
    {
        var table = Prepare();
        var second = table.Companion("Second", 0, 6);
        var horse = table.World.Animal("SecondMount", 1, 6, Table.Mounts["Mammoth"][0], Table.Mounts["Mammoth"].Skip(1).ToArray());
        table.World.Join(horse);
        table.World.Mount(second, horse);
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls, second, horse);
        table.Fight(table.Rider, table.Mount, second, horse, enemy);
        var first = Prepared;
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, horse, table.Mount, second, enemy }) unit.LeaveCombat();
        table.Frames(3);
        SceneEnds(table); table.Frames(1);
        var turns = new List<string>();
        for (var frame = 0; frame < 3000 && Fight.RoundNumber < 2; frame++)
        {
            var turn = Fight.CurrentTurn;
            if (turn != null && turn.Status != TurnController.TurnStatus.Ending && turn.Status != TurnController.TurnStatus.Ended)
            {
                if (turns.Count == 0 || turns.Last() != turn.Unit.UniqueId) turns.Add(turn.Unit.UniqueId);
                if (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting) turn.ForceToEnd();
            }
            table.Frames(1);
        }
        Runner.Trace("turns " + string.Join(",", turns.ToArray()) + "; prepared " + first + " -> " + Prepared);
        table.Check(turns.Count == 3 && turns.Contains("Rider") && turns.Contains("Second") && turns.Contains("Enemy"), "one turn each: " + string.Join(",", turns.ToArray()));
        table.Check(Prepared == first + 2, "each pair is prepared once");
    }

    [Scenario("Turns switched off and on inside a fight, and the end of a fight reported twice, give nobody anything", "switch", "twice")]
    static void NothingExtra(string kind)
    {
        UnitEntityData enemy; Rolls rolls;
        if (kind == "switch")
        {
            var table = Interrupted(false, false, out enemy, out rolls, false, false);
            table.Frames(5);
            var before = Prepared; var settled = Lines("Paired encounter end settled").Count;
            var setting = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
            // Switching pauses the game; the stand-in pause has no camera of its own.
            var camera = Game.Instance.CameraController;
            foreach (var on in new[] { false, true })
            {
                setting.CurrentValue = on;
                EventBus.RaiseEvent<Kingmaker.PubSubSystem.ITurnBasedModeEnabledHandler>(handler => handler.HandleTurnBasedModeStateChanged(on));
                Game.Instance.IsPaused = false; Game.Instance.Set("CameraController", camera);
                table.Check(Fight.Initialized == on, "the switch is a real one");
            }
            table.Check(Lines("Paired encounter end settled").Count == settled && Prepared == before, "the fight goes on: nothing is registered or prepared by the switch");
            var waited = 0;
            for (; waited < 600 && Prepared == before; waited++) { if (Fight.CurrentTurn != null && Fight.CurrentTurn.Unit != table.Rider) Fight.CurrentTurn.ForceToEnd(); table.Frames(1); }
            Runner.Trace("next paired turn after " + waited * GameWorld.FrameSeconds + " s");
            table.Check(waited * GameWorld.FrameSeconds > 4, "a whole round passes before the pair acts again");
            return;
        }
        var again = Interrupted(false, false, out enemy, out rolls);
        var prepared = Prepared;
        RidersTurn(again);
        again.Check(Prepared == prepared + 1, "one paired turn");
        // A late or repeated notice of the old end while the new fight runs.
        foreach (var repeat in new[] { 1, 2 }) PostEnd();
        again.Frames(3);
        again.Check(Prepared == prepared + 1 && Fight.CurrentTurn != null && Fight.CurrentTurn.Unit == again.Rider, "the running turn is untouched");
    }

    // The mod's own end-of-fight hook, once more and out of order.
    static void PostEnd()
    {
        var patches = AppDomain.CurrentDomain.GetAssemblies().Single(one => one.GetName().Name == "KingmakerMountedCombat").GetTypes().Single(type => type.Name == "PatchMethods");
        var before = patches.GetMethod("NativeCombatEndPrefix", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        var after = patches.GetMethod("NativeCombatEndPostfix", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        var state = new object[] { null };
        before.Invoke(null, state);
        after.Invoke(null, new[] { Fight, state[0] });
    }

    // What the product answers when Mounted Charge is aimed at the enemy.
    static string Charge(Table table, UnitEntityData enemy)
    {
        var bridge = AppDomain.CurrentDomain.GetAssemblies().Single(one => one.GetName().Name == "KingmakerMountedCombat").GetTypes().Single(type => type.Name == "PatchBridge");
        var combat = bridge.GetField("Combat", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var answer = combat.GetType().GetMethod("ObserveMountedChargeTarget", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(combat, new object[] { table.Rider, enemy });
        var said = string.Join("; ", answer.GetType().GetProperties().Select(one => { var value = one.GetValue(answer, null); var list = value as System.Collections.IEnumerable;
            return one.Name + "=" + (value is string || list == null ? value : string.Join("|", list.Cast<object>().Select(x => "" + x).ToArray())); }).ToArray());
        Runner.Trace("CHARGE " + said);
        return said;
    }

    [Scenario("Mounted Charge is offered on the rider's first turn of the next fight as in any fight")]
    static void ChargeOffered()
    {
        var table = Prepare();
        var enemy = table.World.Enemy("Enemy", 9, 0);
        Rolls rolls; Meet(table, enemy, out rolls);
        table.Fight(table.Rider, table.Mount, enemy);
        RidersTurn(table);
        var before = Charge(table, enemy);
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        table.Frames(3);
        SceneEnds(table); table.Frames(1);
        RidersTurn(table);
        // The mod asks for the game's Charge buff last, after its own conditions. This table has no such buff.
        table.Check(before.Contains("Charge buff surface differs"), "only the missing buff stands against it in the first fight");
        table.Check(Charge(table, enemy) == before, "the same answer as in the first fight");
    }

    [Scenario("The same with turns switched off: after the scene turns are switched on and the pair has one turn")]
    static void RealTime()
    {
        var table = Prepare();
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls);
        var setting = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
        // Switching pauses the game; the stand-in pause has no camera of its own.
        var camera = Game.Instance.CameraController;
        Action<bool> turns = on => { setting.CurrentValue = on; EventBus.RaiseEvent<Kingmaker.PubSubSystem.ITurnBasedModeEnabledHandler>(handler => handler.HandleTurnBasedModeStateChanged(on)); Game.Instance.IsPaused = false; Game.Instance.Set("CameraController", camera); };
        table.Fight(table.Rider, table.Mount, enemy);
        table.Frames(5);
        turns(false);
        table.Frames(5);
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        table.Frames(3);
        SceneEnds(table); table.Frames(5);
        table.Check(Game.Instance.Player.IsInCombat && !Fight.Initialized, "the next fight runs in real time");
        turns(true);
        var had = RidersTurn(table);
        table.Check(!had.Contains(table.Mount.UniqueId), "the horse has no turn of its own: " + string.Join(",", had.ToArray()));
        var foe = enemy; var hits = rolls.Of(table.Rider, enemy);
        table.Attack(enemy);
        table.Until(() => rolls.Of(table.Rider, foe) > hits, 8, "the rider strikes");
    }

    [Scenario("The rider alone falls out of the fight and a scene interrupts it without ending it: the horse still waits for the next round", "falls out", "dismounts")]
    static void SplitThroughScene(string kind)
    {
        var table = Prepare();
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls);
        table.Fight(table.Rider, enemy, table.Mount);
        RidersTurn(table);
        var round = Fight.RoundNumber;
        if (kind == "falls out") table.Rider.LeaveCombat();
        table.GetOff();
        table.Frames(1);
        var same = Fight.CurrentTurn; State(table, "dismounted");
        SceneStarts(table); table.Frames(3); State(table, "in the scene"); SceneEnds(table); State(table, "scene over");
        Runner.Trace("SAME TURN " + (same == Fight.CurrentTurn) + "; split round " + Read(Turns, "splitReleaseRound") + "; " + Read(Turns, "<LastSplitObservation>k__BackingField"));
        table.Check(Fight.Initialized && Fight.RoundNumber == round, "the same fight and round go on");
        var early = false;
        for (var frame = 0; frame < 2000 && Fight.RoundNumber == round; frame++)
        {
            var turn = Fight.CurrentTurn;
            if (turn != null && turn.Unit == table.Mount && !early) { early = true; State(table, "early horse"); Runner.Trace("split round " + Read(Turns, "splitReleaseRound") + "; " + Read(Turns, "<LastSplitObservation>k__BackingField")); }
            if (turn != null && (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting)) turn.ForceToEnd();
            table.Frames(1);
        }
        table.Check(!early, "the horse has no turn in the round it shared");
    }

    const BindingFlags All = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static object Bridge(string field) => AppDomain.CurrentDomain.GetAssemblies().Single(one => one.GetName().Name == "KingmakerMountedCombat").GetTypes()
        .Single(type => type.Name == "PatchBridge").GetField(field, All).GetValue(null);
    static object Read(object from, string field)
    {
        for (var type = from.GetType(); type != null; type = type.BaseType) { var found = type.GetField(field, All); if (found != null) return found.GetValue(from); }
        throw new MissingFieldException(field);
    }
    static void Write(object to, string field, object value) => to.GetType().GetField(field, All).SetValue(to, value);
    static object Turns => ((System.Collections.IEnumerable)Read(Bridge("UnifiedTurn"), "participants")).Cast<object>().First();
    static object Pair => Read(Turns, "activation");
    // The animal that shares this rider's turn, in any pair; null if there is none.
    static UnitEntityData Shares(UnitEntityData rider)
    {
        foreach (var one in ((System.Collections.IEnumerable)Read(Bridge("UnifiedTurn"), "participants")).Cast<object>())
        {
            var relation = one.GetType().GetProperty("Relationship", All).GetValue(one, null);
            if (relation.GetType().GetProperty("Rider", All).GetValue(relation, null) == rider) return Read(one, "activation") == null ? null : ((TurnController)Read(one, "partnerContext"))?.Unit;
        }
        return null;
    }
    private static readonly HashSet<string> shares = new HashSet<string>();
    static TurnController Partner => (TurnController)Read(Turns, "partnerContext");
    static string Queue() => ("" + Bridge("Combat").GetType().GetMethod("CaptureChargeNativeBoundaries", All).Invoke(Bridge("Combat"), null)).Replace("\r\n", "");
    // What is held back, in its order.
    static string HeldBack()
    {
        var combat = Bridge("Combat");
        var queue = Read(combat.GetType().GetProperty("BoundaryCoordinator", All).GetValue(combat, null), "chargeBoundaries");
        return queue == null ? "" : string.Join(",", ((System.Collections.IEnumerable)Read(queue, "requests")).Cast<object>().Select(one => "" + Read(one, "Kind")).ToArray());
    }
    static string Paid(UnitEntityData unit)
    {
        var paid = unit.CombatState.Cooldown;
        return paid.StandardAction.ToString("0.###") + "/" + paid.MoveAction.ToString("0.###") + "/" + paid.SwiftAction.ToString("0.###");
    }
    static bool Drained => Queue().Contains("\"pending\": false") && Queue().Contains("\"fault\": null");

    // A charge of this pair whose native action is still running: the product's own owner and its own cleanup barrier. Returns its end.
    internal static Action UnfinishedCharge(Table table, UnitEntityData enemy) => UnfinishedCharge(Bridge("Combat"), table.Rider, table.Mount, enemy);
    static Action UnfinishedCharge(object combat, UnitEntityData rider, UnitEntityData mount, UnitEntityData enemy)
    {
        var generation = Read(combat, "relationship").GetType().GetProperty("MountedPairGeneration", All).GetValue(Read(combat, "relationship"), null);
        var owner = combat.GetType().GetMethod("CreateChargeOwner", All).Invoke(combat, new object[] { rider, mount, enemy, rider.Commands, mount.Commands, null, generation, 0 });
        Write(owner, "NativeActionInProgress", true);
        Write(owner, "AdmittedTurnBased", true);
        Write(combat, "chargeOwner", owner);
        return () => Write(owner, "NativeActionInProgress", false);
    }

    static string Costs(UnitEntityData unit)
    {
        var paid = unit.CombatState.Cooldown;
        return unit.UniqueId + " " + paid.StandardAction.ToString("0.##") + "/" + paid.MoveAction.ToString("0.##") + "/" + paid.SwiftAction.ToString("0.##") + " orders " + Table.Orders(unit).Count();
    }
    static void State(Table table, string when) => Runner.Trace("STATE " + when + ": " + Costs(table.Rider) + "; " + Costs(table.Mount) + "; old turn " +
        (Fight.CurrentTurn == null ? "none" : Fight.CurrentTurn.Unit.UniqueId + " " + Fight.CurrentTurn.Status) + "; pair " + (Pair != null) + "; armed " + (Read(Turns, "armedRider") != null) +
        "; party fights " + Game.Instance.Player.IsInCombat + "; queue " + Queue());

    // Everybody passes for some rounds: who had a turn, and what each could still spend when it began.
    static List<string> Rounds(Table table, int rounds)
    {
        var until = Fight.RoundNumber + rounds; var seen = new List<string>(); TurnController last = null; shares.Clear();
        for (var frame = 0; frame < 4000 && Fight.RoundNumber < until; frame++)
        {
            var turn = Fight.CurrentTurn;
            if (turn != null && turn != last && (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting))
            {
                last = turn; table.Frames(3);
                // Everything to spend: standard, move and swift, and for a shared turn the animal's too.
                var animal = Shares(turn.Unit); var shared = animal ?? turn.Unit;
                if (animal != null) shares.Add(Fight.RoundNumber + ":" + animal.UniqueId);
                seen.Add(Fight.RoundNumber + ":" + turn.Unit.UniqueId + (Paid(turn.Unit) == "0/0/0" && Paid(shared) == "0/0/0" ? "" : " spent " + Paid(turn.Unit) + " " + Paid(shared)));
                if (turn.Status != TurnController.TurnStatus.Ending && turn.Status != TurnController.TurnStatus.Ended) turn.ForceToEnd();
            }
            table.Frames(1);
        }
        Runner.Trace("ROUNDS " + string.Join(", ", seen.ToArray()));
        table.Check(Fight.RoundNumber >= until, "the rounds go on: " + string.Join(", ", seen.ToArray()) + " " + Queue());
        return seen;
    }

    // One full turn each in both rounds, and nobody else. An animal that shares its rider's turn is prepared once in each round as well.
    // A pair that began the fight apart shares its turn from the second round on: its animal (resuming) then has no turn of its own any more.
    static void Everybody(Table table, List<string> turns, string[] all, string[] sharing, params string[] resuming)
    {
        table.Check(early.Count(one => one.StartsWith("2:")) == 0, "nobody is prepared in the second round before their costs have run out: " + string.Join(", ", early.ToArray()));
        // Nobody is given an order in these rounds.
        table.Check(blows == blowsThen && debits.Count == debitsAtStart, "nobody strikes and nothing is charged for unasked: " + (blows - blowsThen) + " blows, " + string.Join(", ", debits.Skip(debitsAtStart).Select(order => order.Executor?.UniqueId + " " + order.GetType().Name).ToArray()));
        table.Check(Unended(Chronicle.Record, Fight.RoundNumber) == null, "every turn of these rounds ended once: " + Unended(Chronicle.Record, Fight.RoundNumber));
        Runner.Trace("PREPARED " + string.Join(", ", prepares.ToArray()));
        foreach (var round in new[] { "1:", "2:" })
        {
            var had = turns.Where(turn => turn.StartsWith(round)).Select(turn => turn.Substring(2)).OrderBy(turn => turn, StringComparer.Ordinal).ToArray();
            table.Check(had.SequenceEqual(round == "1:" ? all : all.Except(resuming)), "one full turn each in round " + round + " " + string.Join(", ", had));
            var ready = prepares.Where(one => one.StartsWith(round)).Select(one => one.Substring(2)).OrderBy(one => one, StringComparer.Ordinal).ToArray();
            table.Check(ready.SequenceEqual(all.Concat(sharing).OrderBy(one => one, StringComparer.Ordinal)), "each is prepared once in round " + round + " " + string.Join(", ", ready));
        }
    }

    // "ordinary": nothing is held back; the measure for the others. "at once": the next fight starts before any update. "one update": a quiet
    // moment with updates while the old turn stands. "no old turn": the same with no turn standing. "settles in peace": the held end is delivered.
    [Scenario("An unfinished charge holds back both removals and the end of the fight: every held event is worked off and the fights go on",
        "ordinary at once", "ordinary at once, mount leaves first", "ordinary peace", "at once", "at once, mount leaves first", "one update", "no old turn", "settles in peace", "settles in peace, mount leaves first")]
    static void Held(string kind)
    {
        const string reversed = ", mount leaves first";
        var mountFirst = kind.EndsWith(reversed);
        if (mountFirst) kind = kind.Substring(0, kind.Length - reversed.Length);
        var table = Prepare();
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls);
        table.Fight(table.Rider, table.Mount, enemy);
        var leaving = mountFirst ? new[] { table.Mount, table.Rider, enemy } : new[] { table.Rider, table.Mount, enemy };
        var quiet = kind != "at once" && kind != "ordinary at once";
        table.Check(Pair != null && Partner != null && Partner.Unit == table.Mount, "the pair is truly prepared, the horse has its own native context");
        var partner = Partner; var old = Fight.CurrentTurn; var oldPair = Pair;
        string ended = null;
        table.Watch = () => { if (ended == null && old.Status == TurnController.TurnStatus.Ended) ended = Paid(table.Rider) + " " + Paid(table.Mount); };
        if (kind == "no old turn")
        {
            old.ForceToEnd();
            for (var frame = 0; frame < 200 && Fight.CurrentTurn != null; frame++) table.Frames(1);
            table.Check(Fight.CurrentTurn == null, "nobody's turn stands");
        }
        else
        {
            table.Attack(enemy);
            table.Until(() => Table.Orders(table.Rider).Any(order => order.IsStarted), 4, "the rider's attack has begun");
        }
        table.Check(kind == "no old turn" || ReferenceEquals(old, Fight.CurrentTurn), "it is still the same turn");
        var release = kind.StartsWith("ordinary") ? null : UnfinishedCharge(table, enemy);
        State(table, "before");
        var struck = rolls.All.Count;
        SceneStarts(table);
        foreach (var unit in leaving) unit.LeaveCombat();
        // Without a delay the removals have ended the turn by now; the one who left last then left its costs behind too, by the game's own rule.
        var ordinary = Paid(table.Rider) + " " + Paid(table.Mount);
        table.Frames(3);
        State(table, "in the scene");
        table.Check(HeldBack() == (release == null ? "" : mountFirst ? "MountRemoval,RiderRemoval" : "RiderRemoval,MountRemoval"), "exactly the two removals are held back: " + HeldBack());
        if (quiet) enemy.Descriptor.State.IsIgnoredByCombat.Retain();
        SceneEnds(table);
        State(table, "scene over");
        table.Check(HeldBack() == (release == null ? "" : (mountFirst ? "MountRemoval,RiderRemoval" : "RiderRemoval,MountRemoval") + ",PartyCombat"), "exactly the end of the fight is held back too: " + HeldBack());
        var began = Prepared;
        if (!quiet) table.Frames(1);
        if (quiet)
        {
            table.Frames(1);
            State(table, "after one update");
            table.Check(!Game.Instance.Player.IsInCombat, "nobody fights for a moment");
            if (kind == "settles in peace") { release(); table.Frames(3); State(table, "settled"); table.Check(Drained && !Fight.Initialized && Fight.CurrentTurn == null, "the held end is delivered to the game: " + Queue()); }
            enemy.Descriptor.State.IsIgnoredByCombat.Release();
            table.Frames(2);
        }
        table.Check(Game.Instance.Player.IsInCombat, "the next fight has begun");
        State(table, "next fight");
        if (release != null && kind != "settles in peace") { release(); table.Frames(3); State(table, "charge settled"); }
        table.Check(Drained, "nothing is held back any more: " + Queue());
        Runner.Trace("OLD TURN " + old.Status + "; old partner " + partner.Status + "; pair finalized " +
            oldPair.GetType().GetProperty("Finalized", All).GetValue(oldPair, null));
        // The mod reports a charge that is not settled at once. That is what this scenario is about; any other report still fails it.
        ErrorLog.Errors.RemoveAll(line => release != null && (line.Contains("Mounted charge cleanup remains owned") || line.Contains("Mounted owner boundary did not settle")));
        table.Check(old.Status == TurnController.TurnStatus.Ended && partner.Status == TurnController.TurnStatus.Ended &&
            (bool)oldPair.GetType().GetProperty("Finalized", All).GetValue(oldPair, null), "native ended the old turn for both and the old pair is final");
        table.Check(ends.Count(one => ReferenceEquals(one, partner)) == 1 && ends.Count(one => ReferenceEquals(one, old)) == 1, "native ended each of the two exactly once");
        table.Check(!Table.Orders(table.Rider).Any() && !Table.Orders(table.Mount).Any(), "no order of the first fight is left");
        // Rider, then animal, standard/move/swift.
        var costs = release == null ? (mountFirst ? "0/0/0 6/3/6" : "6/3/6 0/0/0") : "6/3/6 6/3/6";
        table.Check((release == null ? ordinary : ended) == costs, "the turn was paid once, as native ends it: " + ordinary + " | " + ended);
        table.Watch = () => { };
        table.Check(rolls.All.Count == struck, "no blow of the first fight lands after it");
        var turns = Rounds(table, 2);
        table.Check(rolls.All.Count == struck, "nobody strikes unasked");
        table.Check(Prepared == began + 2, "the pair shares its turn in both rounds, the first included");
        table.Check(Lines("Paired turns resumed in a running fight").Count == (kind == "at once" || kind == "one update" ? 1 : 0), "only a pair that began over its old turn is bound late, and once");
        Everybody(table, turns, new[] { "Enemy", "Rider" }, new[] { "Mount" });
        // The rider gets off and on, and the next clean fight is shared again.
        table.GetOff(); table.Frames(2);
        table.Check(Read(Turns, "activation") == null || (bool)Pair.GetType().GetProperty("Split", All).GetValue(Pair, null), "the rider has dismounted");
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        enemy.Descriptor.State.IsIgnoredByCombat.Retain();
        table.Frames(5);
        table.Check(!Game.Instance.Player.IsInCombat, "the second fight is over");
        table.GetOn(); table.Frames(3);
        enemy.Descriptor.State.IsIgnoredByCombat.Release();
        var clean = Prepared;
        table.Frames(3);
        var had = RidersTurn(table);
        table.Check(Prepared == clean + 1 && !had.Contains("Mount"), "the next clean fight is shared again");
        table.Attack(enemy);
        var hits = rolls.Of(table.Rider, enemy); var foe = enemy;
        table.Until(() => rolls.Of(table.Rider, foe) > hits, 8, "the rider strikes from the saddle");
    }

    private static string broken;
    private static void Breaks(string str) { if (broken != null && str.Contains(broken)) throw new System.IO.IOException("the log fails"); }

    // Between the scene and the end of the charge: the player switches turns off and later on again, after the charge has ended or before it, with or without time passing; the rider does not come back into the fight;
    // every line about an ended turn fails to be written.
    [Scenario("Something else happens while the end of the fight is held back: nothing of the old fight reaches the next", "turns switched off", "turns switched off in peace", "turns off and on again", "turns off in peace and on again", "turns off and on within a frame", "turns off and on at once", "rider stays out", "log fails", "log fails in peace")]
    static void HeldAnd(string kind)
    {
        var table = Prepare();
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls);
        table.Fight(table.Rider, table.Mount, enemy);
        table.Check(Pair != null && Partner != null, "the pair is truly prepared");
        var old = Fight.CurrentTurn; var partner = Partner;
        var release = UnfinishedCharge(table, enemy);
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        table.Frames(3);
        if (kind == "rider stays out") table.Rider.Descriptor.State.IsIgnoredByCombat.Retain();
        if (kind.Contains("in peace")) enemy.Descriptor.State.IsIgnoredByCombat.Retain();
        SceneEnds(table); table.Frames(2);
        var setting = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
        var camera = Game.Instance.CameraController;
        Action<bool> turnBased = on => { setting.CurrentValue = on; EventBus.RaiseEvent<Kingmaker.PubSubSystem.ITurnBasedModeEnabledHandler>(handler => handler.HandleTurnBasedModeStateChanged(on)); Game.Instance.IsPaused = false; Game.Instance.Set("CameraController", camera); };
        if (kind.StartsWith("turns switched off") || kind == "turns off in peace and on again") turnBased(false);
        // The next fight begins behind the switch in the queue: the ended turn's pair has nobody left to remove it.
        if (kind.StartsWith("turns") && kind.Contains("in peace")) { enemy.Descriptor.State.IsIgnoredByCombat.Release(); table.Frames(2); }
        if (kind.StartsWith("log fails"))
        {
            HarmonyInstance.Create("kmc.tests.brokenlog").Patch(typeof(UnityModManagerNet.UnityModManager.ModEntry.ModLogger).GetMethod("Log", new[] { typeof(string) }),
                new HarmonyMethod(typeof(Restart).GetMethod(nameof(Breaks), BindingFlags.Static | BindingFlags.NonPublic)));
            broken = kind == "log fails" ? "Paired activation ended" : "ended";
        }
        // Before the old charge ends, switched off in peace or when the fight has begun: a second of real time in between, one frame whose input switches them on again before the mod's update, or none at all.
        var traced = kind.StartsWith("turns");
        if (kind.StartsWith("turns off"))
        {
            if (!kind.Contains("in peace")) turnBased(false); var clock = Clock;
            if (kind.EndsWith("frame")) { var on = false; table.Later(0, () => { turnBased(true); on = true; }); table.Frames(1); table.Check(on, "the input has been taken"); }
            else { if (kind.EndsWith("again")) table.Seconds(1); turnBased(true); }
            var ran = Clock - clock; table.Check(kind.EndsWith("again") ? ran > 0.9 : kind.EndsWith("frame") ? ran > 0.04 && ran < 0.06 : ran == 0, "the fight has run in real time, or not at all: " + ran + " s");
            table.Check(Queue().Contains("\"pending\": true") && Game.Instance.Player.IsInCombat, "and its start still waits: " + Queue());
        }
        var apart = traced && !kind.EndsWith("at once");
        State(table, "before the charge settles; held " + HeldBack());
        var waiting = "RiderRemoval,MountRemoval," + (kind == "turns switched off" || kind.StartsWith("turns off and on") ? "PartyCombat,Mode" : kind.StartsWith("turns") ? "Mode,PartyCombat" : "PartyCombat");
        table.Check(HeldBack() == waiting, "exactly these are held back, in this order: " + HeldBack());
        purse = new[] { table.Rider, table.Mount }; atTheEnd = afterTheEnd = atThePreparation = null;
        release(); table.Frames(3);
        broken = null; var price = afterTheEnd; var pricedAt = endedAt;
        State(table, "charge settled");
        ErrorLog.Errors.RemoveAll(line => Expected.Any(line.Contains));
        table.Check(Drained, "nothing is held back any more: " + Queue());
        table.Check(old.Status == TurnController.TurnStatus.Ended && partner.Status == TurnController.TurnStatus.Ended, "native ended the old turn for both");
        table.Check(ends.Count(one => ReferenceEquals(one, old)) == 1 && ends.Count(one => ReferenceEquals(one, partner)) == 1, "native ended each of the two exactly once");
        if (kind == "rider stays out") table.Check((int)Read(Turns, "pendingSplitRound") < 0, "the late removal makes the animal wait for nobody");
        if (kind.StartsWith("turns switched off"))
        {
            table.Check(!Fight.Initialized && Pair == null, "the fight goes on in real time without the old turn");
            table.Frames(5); turnBased(true); table.Frames(2);
        }
        if (kind == "log fails in peace") { table.Check(!Game.Instance.Player.IsInCombat, "peace"); enemy.Descriptor.State.IsIgnoredByCombat.Release(); table.Frames(2); }
        table.Check(Fight.Initialized, "a fight in turns");
        // Turns switched on again after real time: in that round the animal has a turn of its own and the tracker shows it; in the next one it shares its rider's.
        var begins = Fight.RoundNumber; var looked = new HashSet<string>(); var wrong = new HashSet<string>();
        // Until each of the two is prepared its initiative and then its costs only run out, from the price of the old turn on.
        string leap = null;
        Func<UnitEntityData, float[]> waits = unit => { var cost = unit.CombatState.Cooldown; return new[] { cost.Initiative, cost.Initiative + cost.StandardAction, cost.Initiative + cost.MoveAction, cost.Initiative + cost.SwiftAction }; };
        if (traced) table.Check(Say(price) == "6/3/6/6/3/6" && OnlyRanOut(price, Purse(), Clock - pricedAt + 0.06), "the end of the old turn sets its price, and nothing of it is given back: " + Say(price) + ", then " + Say(Purse()));
        var last = purse.Select(waits).ToArray(); var lastAt = Clock;
        Action ebbs = () =>
        {
            for (var index = 0; index < purse.Length; index++)
            {
                var now = waits(purse[index]);
                if (!prepares.Contains("1:" + purse[index].UniqueId) && !OnlyRanOut(last[index], now, Clock - lastAt) && leap == null) leap = purse[index].UniqueId + " " + Say(last[index]) + ", then " + Say(now) + " after " + (Clock - lastAt) + " s";
                last[index] = now;
            }
            lastAt = Clock;
        };
        if (traced) table.Watch = ebbs;
        if (apart) table.Watch = () =>
        {
            if (traced) ebbs();
            if (Fight.CurrentTurn == null || Fight.RoundNumber > begins + 1) return;
            var at = (Fight.RoundNumber - begins + 1) + ":" + Fight.CurrentTurn.Unit.UniqueId; looked.Add(at);
            var fault = Fight.RoundNumber == begins ? Mistracked() : Mistracked("Mount");
            if (fault != null) wrong.Add(at + " " + fault);
        };
        var turns = Rounds(table, 2); table.Watch = () => { };
        if (traced) table.Check(leap == null && prepares.Contains("1:Rider") && prepares.Contains("1:Mount"), "neither the initiative nor a cost of the two leaps on the way to their turn: " + leap);
        if (traced) table.Check(early.Count == 0, "and nobody is prepared before their costs have run out, in the first round either: " + string.Join(", ", early.ToArray()));
        if (apart)
            table.Check(wrong.Count == 0 && looked.Contains("1:Enemy") && looked.Contains("2:Enemy"), "the tracker shows the animal's own turn in the first round and hides it from the second on: " + string.Join("; ", wrong.ToArray()) + "; looked at " + string.Join(", ", looked.ToArray()));
        Everybody(table, turns, kind == "rider stays out" ? new[] { "Enemy", "Mount" } : !apart ? new[] { "Enemy", "Rider" } : new[] { "Enemy", "Mount", "Rider" },
            !apart && kind != "rider stays out" ? new[] { "Mount" } : new string[0], apart ? new[] { "Mount" } : new string[0]);
    }

    // A wait made by the late removal had no effect in either scenario, with one pair or two: the game starts another round while it removes the
    // rider, and that ends the wait. So "rider stays out" asks whether one was made at all.
    [Scenario("Two pairs with unfinished charges and one rider who stays out of the next fight: the animal does not wait there for the first one")]
    static void HeldPairs()
    {
        var table = Prepare();
        var second = table.Companion("Second", 0, 6);
        var horse = table.World.Animal("SecondMount", 1, 6, Table.Mounts["Mammoth"][0], Table.Mounts["Mammoth"].Skip(1).ToArray());
        table.World.Join(horse);
        table.World.Mount(second, horse);
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls, second, horse);
        table.Fight(table.Rider, table.Mount, second, horse, enemy);
        var world = Read(Bridge("Combat"), "relationship").GetType().GetProperty("World", All).GetValue(Read(Bridge("Combat"), "relationship"), null);
        var other = world.GetType().GetMethod("ForActor", All).Invoke(world, new object[] { second });
        var releases = new[] { UnfinishedCharge(table, enemy), UnfinishedCharge(Read(other, "Combat"), second, horse, enemy) };
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, table.Mount, second, horse, enemy }) unit.LeaveCombat();
        table.Frames(3);
        table.Check(HeldBack() == "RiderRemoval,MountRemoval,RiderRemoval,MountRemoval", "all four removals are held back: " + HeldBack());
        table.Rider.Descriptor.State.IsIgnoredByCombat.Retain();
        SceneEnds(table); table.Frames(2);
        foreach (var release in releases) release();
        table.Frames(3);
        ErrorLog.Errors.RemoveAll(line => Expected.Any(line.Contains));
        table.Check(Drained, "nothing is held back any more: " + Queue());
        Everybody(table, Rounds(table, 2), new[] { "Enemy", "Mount", "Second" }, new[] { "SecondMount" });
        table.Check(shares.OrderBy(one => one).SequenceEqual(new[] { "1:SecondMount", "2:SecondMount" }), "the second animal shares its rider's turn in both rounds, with everything to spend: " + string.Join(", ", shares.ToArray()));
    }

    // Who begins, in the order of the whole round, and when the second pair's shared turn does.
    [Scenario("Two pairs, and only the first is still finishing a charge when the next fight begins: the second, which owes nothing, has its turn when its rider's initiative says so, as in any new fight",
        "nobody charged", "the first charged", "nobody charged, mount acts first", "the first charged, mount acts first", "the first charged, another scene", "the first charged, another scene, mount acts first", "the first charged, then a save")]
    static void BesideTheCharge(string kind)
    {
        var table = Prepare();
        var second = table.Companion("Second", 0, 6);
        var horse = table.World.Animal("SecondMount", 1, 6, Table.Mounts["Mammoth"][0], Table.Mounts["Mammoth"].Skip(1).ToArray());
        table.World.Join(horse);
        table.World.Mount(second, horse);
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls, second, horse);
        table.Fight(table.Rider, table.Mount, second, horse, enemy);
        var release = kind.StartsWith("the first") ? UnfinishedCharge(table, enemy) : () => { };
        // The next fight's initiative: the game's own rolls, far enough apart. An end that is held back keeps the numbers of the first fight, and the game uses them again:
        // there the bonuses alone would give the opposite order.
        var order = kind.EndsWith("mount acts first") ? new[] { horse, enemy, second, table.Rider, table.Mount } : new[] { second, enemy, table.Rider, table.Mount, horse };
        for (var place = 0; place < order.Length; place++) order[place].Stats.Initiative.BaseValue = kind.StartsWith("the first") ? 100 * place : 500 - 100 * place;
        if (kind.StartsWith("the first")) { var known = (Dictionary<string, int>)Fight.Get("m_KnownInitiative"); for (var place = 0; place < order.Length; place++) known[order[place].UniqueId] = 500 - 100 * place; }
        SceneStarts(table);
        foreach (var unit in new[] { table.Rider, table.Mount, second, horse, enemy }) unit.LeaveCombat();
        table.Frames(3);
        table.Check(HeldBack() == (kind.StartsWith("the first") ? "RiderRemoval,MountRemoval" : ""), "only the first pair is held back: " + HeldBack());
        SceneEnds(table); table.Frames(2);
        table.Check(Game.Instance.Player.IsInCombat, "the next fight has begun");
        // The old charge is settled while another scene runs, and this fight goes on after it.
        if (kind.Contains("another scene")) SceneStarts(table);
        var totals = order.Select(unit => unit.UniqueId + " " + unit.CombatState.Initiative).ToArray();
        if (kind.StartsWith("the first")) table.Check(totals.SequenceEqual(order.Select((unit, place) => unit.UniqueId + " " + (500 - 100 * place))), "the game has used the old numbers: " + string.Join(", ", totals));
        told.Clear(); thrown = 0;
        // Right after the start is told, before the turn controller works again, a save begins; also while the other scene runs.
        var combat = Bridge("Combat"); var save = new object();
        Func<bool> saves = () => { var admitted = (bool)combat.GetType().GetMethod("AcquireChargeSaveFence", All).Invoke(combat, new[] { save }); combat.GetType().GetMethod("ReleaseChargeSaveFence", All).Invoke(combat, new[] { save }); return admitted; };
        release();
        if (kind.EndsWith("then a save"))
        {
            for (var frame = 0; frame < 3 && !Drained; frame++) table.Frames(1);
            table.Check(Drained && told.Count == 0 && Fight.CurrentTurn == null, "the start is told, the rolls are not yet: " + Queue() + " " + string.Join(", ", told.ToArray()));
            Func<string> owes = () => string.Join(" ", order.Select(unit => unit.UniqueId + " " + Paid(unit)).ToArray()) + ", charged for " + debits.Count;
            table.Check(Mistracked("Mount", "SecondMount") == null, "the tracker hides both animals before anybody is asked: " + Mistracked("Mount", "SecondMount"));
            var asked = false; var owed = owes(); Reacting(table, order, "the telling of the rolls", () => Waiting(table, order, "the telling of the rolls", () => asked = saves()));
            table.Check(owed == owes() && Paid(table.Rider) != "0/0/0" && Paid(table.Mount) != "0/0/0", "a save costs and gives back nothing: " + owed + ", then " + owes());
            table.Check(Mistracked("Mount", "SecondMount") == null, "and hides them when the rolls are told: " + Mistracked("Mount", "SecondMount"));
            table.Check(asked && told.Count == order.Length, "a save is admitted with the rolls told, not without them: " + string.Join(", ", told.ToArray()));
        }
        table.Frames(2);
        if (kind.Contains("another scene"))
        {
            table.Check(!saves() && told.Count == 0, "a save waits while the rolls cannot be told: " + string.Join(", ", told.ToArray()));
            table.Check(Drained && Fight.Initialized && Game.Instance.CurrentMode == GameModeType.Cutscene && Fight.CurrentTurn == null, "the start is told during the scene: " + Queue());
            SceneEnds(table); table.Frames(1);
        }
        ErrorLog.Errors.RemoveAll(line => Expected.Any(line.Contains));
        table.Check(Drained && Fight.Initialized, "nothing is held back any more: " + Queue());
        Runner.Trace("ORDER " + string.Join(", ", Fight.SortedUnits.Select(unit => unit.UniqueId + " in " + unit.GetTimeToNextTurn().ToString("0.##") + " s").ToArray()));
        table.Check(thrown == 0 && told.OrderBy(one => one).SequenceEqual(kind.StartsWith("the first") ? totals.OrderBy(one => one) : Enumerable.Empty<string>()), "the turn controller is told exactly the rolls of this fight, once each, and nobody rolls again: " + string.Join(", ", told.ToArray()) + "; dice " + thrown);
        double at = -1, from = Game.Instance.TimeController.GameTime.TotalSeconds; float first = second.GetTimeToNextTurn(), its = horse.GetTimeToNextTurn();
        table.Check(Math.Abs(first - (kind.EndsWith("mount acts first") ? 3 : 0)) < 0.2, "the second rider is ready when the rolls say so: " + first);
        // Whoever has not had a turn yet has no reaction left, for longer than these rounds take, until native prepares them.
        spent.Clear(); regained.Clear(); spent.AddRange(new[] { table.Rider, table.Mount, second, horse }.Where(unit => !prepares.Contains("1:" + unit.UniqueId))); var spare = string.Join(", ", spent.Select(unit => unit.UniqueId).ToArray());
        foreach (var unit in spent) { unit.CombatState.AttackOfOpportunityCount = 0; unit.CombatState.Cooldown.AttackOfOpportunity = 60; }
        table.Check(spent.Contains(table.Rider) && spent.Contains(table.Mount), "the first pair has not had its turn: " + spare);
        var shown = new HashSet<string>();
        table.Watch = () =>
        {
            if (at < 0 && Fight.CurrentTurn?.Unit == second) at = Game.Instance.TimeController.GameTime.TotalSeconds - from;
            if (Mistracked("Mount", "SecondMount") != null) shown.Add(Mistracked("Mount", "SecondMount") + (Fight.CurrentTurn == null ? " between the turns" : " in the turn of " + Fight.CurrentTurn.Unit.UniqueId));
        };
        var turns = Rounds(table, 2);
        Runner.Show(Chronicle.Tell(Chronicle.Record) + "; the second rider was ready after " + first.ToString("0.##") + " s, their animal after " + its.ToString("0.##") + " s, their shared turn came after " + at.ToString("0.##") + " s");
        table.Check(regained.Count == 0 && spent.Count == 0, "nobody gets a reaction back before their preparation, when the two are bound either: " + string.Join(", ", regained.ToArray()) + " of " + spare);
        table.Check(Math.Abs(at - first) < 0.1, "the second pair's turn comes with its rider's initiative: " + at + " for " + first + ", the animal's " + its);
        table.Check(turns.First(turn => turn.EndsWith(":Second") || turn.EndsWith(":Enemy")) == (kind.EndsWith("mount acts first") ? "1:Enemy" : "1:Second"), "and in its place: " + string.Join(", ", turns.ToArray()));
        table.Check(shown.Count == 0, "the tracker always shows everybody but the two animals, which share their riders' turns: " + string.Join("; ", shown.ToArray()));
        Everybody(table, turns, new[] { "Enemy", "Rider", "Second" }, new[] { "Mount", "SecondMount" });
        table.Check(shares.OrderBy(one => one).SequenceEqual(new[] { "1:Mount", "1:SecondMount", "2:Mount", "2:SecondMount" }), "both animals share their riders' turns in both rounds, with everything to spend: " + string.Join(", ", shares.ToArray()));
        Chronicle.Check(table);
    }

    // The game's own Charge effect as it ships. Without it the mod offers no Mounted Charge.
    static T Part<T>(Action<T> fill) where T : Kingmaker.Blueprints.BlueprintComponent { var part = UnityEngine.ScriptableObject.CreateInstance<T>(); fill(part); return part; }
    static T Copy<T>(T from, T to)
    {
        for (var type = typeof(T); type != typeof(Kingmaker.Blueprints.BlueprintScriptableObject); type = type.BaseType)
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)) field.SetValue(to, field.GetValue(from));
        return to;
    }
    static void ShipCharge(GameWorld world) => Kingmaker.Blueprints.Root.BlueprintRoot.Instance.SystemMechanics.ChargeBuff = world.Shipped<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>("f36da144a379d534cad8e21667079066", "ChargeBuff", made => made.ComponentsArray = new Kingmaker.Blueprints.BlueprintComponent[]
    {
        Part<Kingmaker.UnitLogic.FactLogic.AddStatBonus>(part => { part.Stat = Kingmaker.EntitySystem.Stats.StatType.AC; part.Value = -2; }),
        Part<Kingmaker.UnitLogic.FactLogic.AddCondition>(part => part.Condition = Kingmaker.UnitLogic.UnitCondition.StealthForbidden),
        Part<Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus>(part => { part.NotAttackOfOpportunity = true; part.AttackBonus = 1; part.Value = new Kingmaker.UnitLogic.Mechanics.ContextValue { ValueType = Kingmaker.UnitLogic.Mechanics.ContextValueType.Simple, Value = 2 }; })
    });

    // A table on which the rider can order a Mounted Charge: the game's effects run out and its abilities are delivered, and the animal bites.
    static Table ForCharge(float away, out UnitEntityData quarry, out UnitEntityData enemy, out Rolls rolls)
    {
        Install();
        // A weapon put away while an ability is used is not shown here.
        HarmonyInstance.Create("kmc.tests.charge").Patch(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethod("HideOffWeapon"), new HarmonyMethod(typeof(Restart).GetMethod(nameof(Quiet), BindingFlags.Static | BindingFlags.NonPublic)));
        var table = new Table(true, "Horse", world => { Stock.Register(world); ShipCharge(world); });
        Fight.Set("m_Enabled", true);
        var mode = table.World.Get("mode");
        mode.Set("m_Controllers", ((IController[])mode.Get("m_Controllers")).Concat(new IController[] { new Kingmaker.Controllers.Units.UnitBuffsController(), Game.Instance.AbilityExecutor }).ToArray());
        quarry = table.World.Enemy("Quarry", away, 0); enemy = table.World.Enemy("Enemy", 0, -4);
        Meet(table, quarry, out rolls);
        foreach (var one in new[] { table.Rider, table.Mount }) Knows(one, enemy);
        enemy.Stats.HitPoints.BaseValue = 100000;
        enemy.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
        table.Mount.Body.AdditionalLimbs.Clear(); table.Mount.Body.AdditionalLimbs.Add(limb);
        // The animal's one bite: the rider's club, but natural.
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        var type = Copy(club.Type, table.World.Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType>("bite type")); type.Set("m_IsNatural", true);
        var bite = Copy(club, table.World.Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>("bite")); bite.Set("m_Type", type);
        limb.InsertItem(new Kingmaker.Items.ItemEntityWeapon(bite));
        return table;
    }

    static AbilityData ChargeOrder(Table table) => table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_MountedChargeAbility").Data;
    static readonly string[] Expected = { "Mounted charge cleanup remains owned", "Mounted owner boundary did not settle" };
    // What an old charge may still be told after it is over: its native action ends, its attack is broken off, the mod's own end-of-fight hook runs once more.
    // Nobody else's order may suffer: the old target and the new one each have one waiting, and the rider the one that was just accepted.
    static Action LateNotices(Table table, object owner, params UnitEntityData[] enemies) => () => Reacting(table, new[] { table.Rider, table.Mount }.Concat(enemies).ToArray(), "what comes late", () => Untouched(table, owner, enemies, "what comes late", () =>
    {
        var combat = Bridge("Combat");
        combat.GetType().GetMethod("CompleteChargeNativeAction", All).Invoke(combat, new[] { owner, (object)true });
        ((Kingmaker.UnitLogic.Commands.Base.UnitCommand)Read(owner, "Command"))?.Interrupt(false);
        PostEnd();
    }));
    // Each has spent its reactions, and gets none back.
    static void Reacting(Table table, UnitEntityData[] units, string what, Action happens)
    {
        Func<string> left = () => string.Join(", ", units.Select(unit => unit.UniqueId + " " + unit.CombatState.AttackOfOpportunityCount + "/" + unit.CombatState.Cooldown.AttackOfOpportunity).ToArray());
        var had = units.Select(unit => new { Count = unit.CombatState.AttackOfOpportunityCount, Wait = unit.CombatState.Cooldown.AttackOfOpportunity }).ToArray();
        foreach (var unit in units) { unit.CombatState.AttackOfOpportunityCount = 0; unit.CombatState.Cooldown.AttackOfOpportunity = 6; }
        var spent = left(); happens();
        table.Check(left() == spent, what + " gives nobody a reaction: " + spent + ", then " + left());
        for (var index = 0; index < units.Length; index++) { units[index].CombatState.AttackOfOpportunityCount = had[index].Count; units[index].CombatState.Cooldown.AttackOfOpportunity = had[index].Wait; }
    }
    static void Untouched(Table table, object owner, UnitEntityData[] enemies, string what, Action happens)
    {
        var others = new[] { table.Rider, table.Mount }.SelectMany(Table.Orders).Where(order => !ReferenceEquals(order, Read(owner, "Command"))).ToArray();
        table.Check(enemies.Contains((UnitEntityData)Read(owner, "Target")), "the old target is one of them");
        Waiting(table, enemies, what, happens);
        table.Check(others.All(order => !order.IsFinished && new[] { table.Rider, table.Mount }.SelectMany(Table.Orders).Contains(order)), what + " leaves the orders of the pair alone: " + string.Join(", ", others.Select(order => order.GetType().Name).ToArray()));
    }
    // Each of these has an order waiting, and still has that very one afterwards.
    static void Waiting(Table table, UnitEntityData[] units, string what, Action happens)
    {
        var waits = units.Select(unit => { var order = new Kingmaker.UnitLogic.Commands.UnitMoveTo(unit.Position, 0.3f); order.Init(unit); unit.Commands.Queue.AddLast(order); return order; }).ToArray();
        happens();
        for (var index = 0; index < units.Length; index++)
        {
            table.Check(units[index].Commands.Queue.Count == 1 && ReferenceEquals(units[index].Commands.Queue.First.Value, waits[index]) && !waits[index].IsFinished && !waits[index].IsStarted, what + " leaves the waiting order of " + units[index].UniqueId + " alone");
            units[index].Commands.Queue.Remove(waits[index]);
        }
    }

    // The charge is ordered with the game's own click, admitted, paid and ridden; what it still owes are its blows at Quarry. Everything new is ordered against Enemy,
    // so each blow names its order. That the charge is not settled at once is the test's: it says that the charge's native action still runs.
    // "then dismounts": after the three rounds the rider gets off with the Dismount ability, in their own turn.
    [Scenario("A Mounted Charge that is paid and could still strike when the scene comes, and is settled only in the next fight: it strikes nobody any more, is paid once, and nothing of it touches the new orders",
        "no scene", "both blows to come", "both blows to come, one update", "both blows to come, then dismounts", "both blows to come, mount acts first", "the rider's blow to come")]
    static void RiddenCharge(string kind)
    {
        UnitEntityData quarry, enemy; Rolls rolls;
        var table = ForCharge(14, out quarry, out enemy, out rolls);
        table.Fight(table.Rider, table.Mount, quarry, enemy);
        // The next fight uses the numbers of this one again: the animal is the first of all to be asked, two enemies stand between it and its rider.
        if (kind.EndsWith("mount acts first")) { var known = (Dictionary<string, int>)Fight.Get("m_KnownInitiative"); known["Mount"] = 400; known["Quarry"] = 300; known["Enemy"] = 200; known["Rider"] = 100; }
        var old = Fight.CurrentTurn; var partner = Partner; var fight = Encounter; var from = table.Mount.Position;
        purse = new[] { table.Rider, table.Mount, quarry, enemy }; debits.Clear(); misbilled.Clear();
        var ridden = 0.0; var stood = table.Mount.Position;
        table.Watch = () => { if ((table.Mount.Position - stood).magnitude > 0.001f) ridden += GameWorld.FrameSeconds; stood = table.Mount.Position; };
        table.Cast(ChargeOrder(table), quarry);
        if (kind == "no scene")
        {
            table.Until(() => rolls.Of(table.Rider, quarry) > 0 && rolls.Of(table.Mount, quarry) > 0, 12, "both strike, not only " + string.Join(", ", rolls.All.ToArray()));
            table.Seconds(2);
            Runner.Show(string.Join(", ", rolls.All.ToArray()) + "; paid " + Paid(table.Rider) + " and " + Paid(table.Mount));
            table.Check(rolls.Of(table.Rider, quarry) == 1 && rolls.Of(table.Mount, quarry) == 1 && rolls.All.Count == 2, "left alone the charge gives each of the two one blow");
            table.Check(Paid(table.Rider) == "6/3/0" && Paid(table.Mount) == "6/3/0", "and costs each of them a full round");
            return;
        }
        if (kind.StartsWith("both")) table.Until(() => (table.Mount.Position - from).magnitude > 3, 8, "the charge is ridden");
        else table.Until(() => rolls.Of(table.Mount, quarry) > 0, 12, "the animal has struck");
        var owner = Read(Bridge("Combat"), "chargeOwner"); var attack = (Kingmaker.UnitLogic.Commands.Base.UnitCommand)Read(owner, "Command");
        table.Check((bool)owner.GetType().GetProperty("Committed", All).GetValue(owner, null) && attack != null && attack.IsStarted && !attack.IsFinished, "the charge is paid and its attack runs");
        table.Check(rolls.Of(table.Rider, quarry) == 0 && rolls.Of(table.Mount, quarry) == (kind.StartsWith("both") ? 0 : 1), "blows are still to come: " + string.Join(", ", rolls.All.ToArray()));
        var paid = Paid(table.Rider) + " and " + Paid(table.Mount); var struck = rolls.All.Count;
        var steps = table.Mount.CombatState.Cooldown;
        table.Check(kind.StartsWith("both") ? Paid(table.Rider) == "6/3/0" && steps.StandardAction == 0 && steps.SwiftAction == 0 && ridden > 0 && Math.Abs(steps.MoveAction - ridden) < 0.11 : paid == "6/3/0 and 6/3/0",
            "the rider has paid a full round, the animal its steps and the rest only with its blow: " + paid + " after " + ridden + " s of riding");
        var charged = debits.ToArray();
        Runner.Show("the game has charged for " + string.Join(", ", charged.Select(one => one.Executor.UniqueId + " " + one.GetType().Name + (ReferenceEquals(one, attack) ? " (the attack)" : ReferenceEquals(one, Read(owner, "Shell")) ? " (the ability)" : "")).ToArray()));
        table.Check(misbilled.Count == 0 && charged.Length == (kind.StartsWith("both") ? 1 : 2) && ReferenceEquals(charged[0], Read(owner, "Shell")) && charged[0].Executor == table.Rider &&
            charged.Skip(1).All(one => one.Executor == table.Mount && one is Kingmaker.UnitLogic.Commands.UnitAttack), "the rider pays once for the charge, the animal once for a blow that has landed, and nobody else anything: " + string.Join(", ", misbilled.ToArray()));
        Write(owner, "NativeActionInProgress", true);
        string ended = null;
        table.Watch = () => { if (ended == null && old.Status == TurnController.TurnStatus.Ended) ended = Paid(table.Rider) + " and " + Paid(table.Mount); };
        // The first attempt to end the old charge: it breaks the attack off and gives back what it held, while its target is still in the fight.
        Waiting(table, new[] { quarry, enemy }, "breaking off the old charge", () =>
        {
            var theirs = Purse().Skip(6).ToArray(); SceneStarts(table); table.Rider.LeaveCombat(); table.Mount.LeaveCombat();
            table.Check(theirs.SequenceEqual(Purse().Skip(6)), "it costs neither enemy anything: " + Say(theirs) + ", then " + Say(Purse().Skip(6).ToArray()));
            table.Check(attack.IsFinished && !(bool)Read(owner, "ManualTargetOwned") && ReferenceEquals(Read(Bridge("Combat"), "chargeOwner"), owner), "the old charge is broken off and not yet settled");
        });
        foreach (var unit in new[] { quarry, enemy }) unit.LeaveCombat();
        table.Frames(3);
        if (kind.EndsWith("one update")) { quarry.Descriptor.State.IsIgnoredByCombat.Retain(); enemy.Descriptor.State.IsIgnoredByCombat.Retain(); }
        SceneEnds(table); table.Frames(1);
        if (kind.EndsWith("one update")) { table.Check(!Game.Instance.Player.IsInCombat, "a quiet moment"); quarry.Descriptor.State.IsIgnoredByCombat.Release(); enemy.Descriptor.State.IsIgnoredByCombat.Release(); }
        table.Frames(20);
        table.Check(Game.Instance.Player.IsInCombat && Queue().Contains("\"pending\": true"), "the next fight has begun and the old one is still held back: " + Queue());
        table.Check(rolls.All.Count == struck && attack.IsFinished, "the old charge has been broken off and strikes nobody meanwhile");
        // The mod tries again with every update, and its try fails as long as the action of the old charge runs.
        Untouched(table, owner, new[] { quarry, enemy }, "an attempt that settles nothing", () => Bridge("Combat").GetType().GetMethod("UpdateChargeCleanup", All).Invoke(Bridge("Combat"), null));
        table.Check(ReferenceEquals(Read(Bridge("Combat"), "chargeOwner"), owner) && Queue().Contains("\"pending\": true"), "the old charge is still not settled: " + Queue());
        var waiting = Purse(); var then = Game.Instance.TimeController.GameTime.TotalSeconds; atTheEnd = afterTheEnd = atThePreparation = null;
        Write(owner, "NativeActionInProgress", false);
        // The mod's own update, at once: the old charge is settled in it.
        Untouched(table, owner, new[] { quarry, enemy }, "the cleanup", () => Bridge("Combat").GetType().GetMethod("UpdateChargeCleanup", All).Invoke(Bridge("Combat"), null));
        table.Check(Read(Bridge("Combat"), "chargeOwner") == null, "the old charge is settled");
        table.Frames(2);
        var passed = Game.Instance.TimeController.GameTime.TotalSeconds - then; var left = Purse();
        Runner.Show("costs while held back " + Say(waiting) + ", when the old turn is ended " + Say(atTheEnd) + ", after it " + Say(afterTheEnd) + ", " + passed.ToString("0.###") + " s later " + Say(left));
        table.Check(debits.SequenceEqual(charged) && misbilled.Count == 0, "the game has charged for nothing since the scene began: " + string.Join(", ", debits.Skip(charged.Length).Select(one => one.Executor.UniqueId + " " + one.GetType().Name).ToArray()));
        table.Check(OnlyRanOut(waiting, atTheEnd, passed), "cleaning up the old charge costs and gives back nothing, to the old target either: " + Say(waiting) + ", then " + Say(atTheEnd));
        table.Check(Say(afterTheEnd) == "6/3/6/6/3/6/0/0/0/0/0/0" && OnlyRanOut(afterTheEnd, left, passed), "the end of the old turn sets its price, and the start of the new fight only lets it run out: " + Say(afterTheEnd) + ", then " + Say(left));
        var price = afterTheEnd; var pricedAt = endedAt;
        ErrorLog.Errors.RemoveAll(line => Expected.Any(line.Contains));
        table.Check(Drained && Read(Bridge("Combat"), "chargeOwner") == null, "nothing is held back any more: " + Queue());
        table.Check(ends.Count(one => ReferenceEquals(one, old)) == 1 && ends.Count(one => ReferenceEquals(one, partner)) == 1 && ended == "6/3/6 and 6/3/6", "the old turn ended once for each of the two, at the price of an ended turn: " + ended);
        table.Check(!Table.Orders(table.Rider).Any() && !Table.Orders(table.Mount).Any(), "no order of the old fight is left");
        // From here to the first preparation every frame is compared with the one before it.
        // The game lets a unit's initiative run out first and its costs after that, so each cost is taken with the initiative before it.
        Func<float[]> waits = () => purse.Take(2).Select(unit => unit.CombatState.Cooldown).SelectMany(cost => new[] { cost.Initiative, cost.Initiative + cost.StandardAction, cost.Initiative + cost.MoveAction, cost.Initiative + cost.SwiftAction }).ToArray();
        var last = waits(); var lastAt = Clock; string leap = null;
        table.Watch = () =>
        {
            if (atThePreparation != null) return;
            var now = waits();
            if (leap == null && !OnlyRanOut(last, now, Clock - lastAt)) leap = Say(last) + ", then " + Say(now) + " after " + (Clock - lastAt) + " s";
            last = now; lastAt = Clock;
        };
        if (kind.EndsWith("mount acts first")) table.Check(Fight.SortedUnits.Select(unit => unit.UniqueId).SequenceEqual(new[] { "Mount", "Quarry", "Enemy", "Rider" }), "the animal stands first, its rider last: " + string.Join(", ", Fight.SortedUnits.Select(unit => unit.UniqueId).ToArray()));
        Kept(table, rolls, new[] { table.Rider, table.Mount, quarry, enemy }, () => Rejoin.WholeRounds(table, enemy, rolls, 1, 3, new[] { "Quarry" }, LateNotices(table, owner, quarry, enemy)));
        // One step of the game's time more: it counts the step in which the last of a cost runs out as a whole one.
        table.Check(leap == null, "neither the initiative nor a cost of the two leaps on the way to their turn: " + leap);
        table.Check(debitsThen == charged.Length, "and the game has charged for nothing until then: " + (debitsThen - charged.Length));
        Runner.Show("prepared " + (preparedAt - pricedAt).ToString("0.###") + " s after that end, owing " + Say(atThePreparation));
        // The six seconds of the old price, and the initiative of whoever of the two comes later: the animal second of all (two seconds), or the rider last (six).
        table.Check(OnlyRanOut(price, atThePreparation, preparedAt - pricedAt + 0.06) && Math.Abs(preparedAt - pricedAt - (kind.EndsWith("mount acts first") ? 12 : 8)) < 0.06, "and the first shared turn comes when the whole price and then the initiative have run out with the game's time: " + Say(atThePreparation) + " after " + (preparedAt - pricedAt) + " s");
        Runner.Show("paid before the scene " + paid + ", at the end of the old turn " + ended + "; blows " + string.Join(", ", rolls.All.ToArray()));
        table.Check(Encounter != null && Encounter != fight, "the new fight has an identity of its own: " + fight + ", " + Encounter);
        table.Check(rolls.Of(table.Rider, quarry) + rolls.Of(table.Mount, quarry) == struck && rolls.Of(table.Rider, enemy) == 3 && rolls.Of(table.Mount, enemy) == 3 && rolls.All.Count == struck + 6, "the old target is never struck again, the new one once by each of the two in each round: " + string.Join(", ", rolls.All.ToArray()));
        Chronicle.Check(table);
        if (kind.EndsWith("then dismounts"))
        {
            RidersTurn(table);
            table.Check(Paid(table.Rider) == "0/0/0" && Paid(table.Mount) == "0/0/0", "both can act");
            table.Cast(table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_DismountAbility").Data, table.Rider);
            table.Until(() => !table.Riding, 8, "the rider gets off");
            table.Seconds(1);
            Runner.Show("getting off cost the rider " + Paid(table.Rider) + ", the animal " + Paid(table.Mount));
            table.Check(Paid(table.Rider) == "0/3/0" && Paid(table.Mount) == "0/0/0", "for one Move of the rider: " + Paid(table.Rider) + ", " + Paid(table.Mount));
        }
    }

    // The identity of the fight the pair is bound in.
    static Guid? Encounter => (Guid?)Pair?.GetType().GetProperty("EncounterId", All).GetValue(Pair, null);

    // "told twice": the end of the old fight is reported again while it is held back. "told late": the same once the next fight has begun, while its start waits. "ordered": the
    // player clicks Quarry before the old charge is settled. New orders are against Enemy.
    [Scenario("The next fight begins while the old charge is still being cleaned up: the rider strikes from the saddle in every round from the first on, the fight ends and the pair rides away",
        "at once", "at once, mount leaves first", "one update", "told twice", "told late", "ordered")]
    static void HeldThenStrikes(string kind)
    {
        var table = Prepare();
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Rolls rolls; Meet(table, enemy, out rolls);
        // The old charge's target stands within reach too.
        var quarry = table.World.Enemy("Quarry", 1, 2.6f); quarry.Stats.HitPoints.BaseValue = 100000;
        foreach (var one in new[] { table.Rider, table.Mount }) Knows(one, quarry);
        quarry.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        table.Fight(table.Rider, table.Mount, enemy, quarry);
        var old = Fight.CurrentTurn; var partner = Partner; var fight = Encounter;
        table.Check(Pair != null && partner != null, "the pair is truly prepared");
        var release = UnfinishedCharge(table, quarry); var owner = Read(Bridge("Combat"), "chargeOwner");
        SceneStarts(table);
        foreach (var unit in kind.EndsWith("mount leaves first") ? new[] { table.Mount, table.Rider, enemy, quarry } : new[] { table.Rider, table.Mount, enemy, quarry }) unit.LeaveCombat();
        table.Frames(3);
        if (kind == "one update") foreach (var one in new[] { enemy, quarry }) one.Descriptor.State.IsIgnoredByCombat.Retain();
        SceneEnds(table);
        if (kind == "told twice") Fight.HandlePartyCombatStateChanged(false);
        table.Frames(1);
        if (kind == "one update") foreach (var one in new[] { enemy, quarry }) one.Descriptor.State.IsIgnoredByCombat.Release();
        table.Frames(2);
        table.Check(Game.Instance.Player.IsInCombat && Queue().Contains("\"pending\": true"), "the next fight has begun and the old one is still held back: " + Queue());
        if (kind == "told late") { Fight.HandlePartyCombatStateChanged(false); table.Check(HeldBack() == "RiderRemoval,MountRemoval,PartyCombat", "the start still waits: " + HeldBack()); }
        var struck = rolls.All.Count;
        if (kind == "ordered")
        {
            table.Attack(quarry); var given = new List<object>();
            table.Watch = () => { foreach (var order in table.Rider.Commands.Raw.Concat(table.Rider.Commands.Queue).Concat(table.Mount.Commands.Raw).Concat(table.Mount.Commands.Queue)) if (order != null) given.Add(order); };
            table.Frames(10);
            table.Check(table.Rider.CombatState.ManualTarget == quarry, "the game has taken the click on Quarry");
            table.Check(given.Count == 0, "but while the old charge is not settled it gives no order, now or later: the player clicks again. Orders: " + string.Join(", ", given.Select(one => "" + one).ToArray()));
            table.Watch = () => { };
        }
        table.Check(rolls.All.Count == struck && !Table.Orders(table.Rider).Any(order => order.IsStarted), "nobody strikes before the old turn has ended");
        release(); table.Frames(2);
        ErrorLog.Errors.RemoveAll(line => Expected.Any(line.Contains));
        table.Check(Drained && Fight.Initialized, "nothing is held back any more, and the game has been told of the fight: " + Queue());
        table.Check(old.Status == TurnController.TurnStatus.Ended && ends.Count(one => ReferenceEquals(one, old)) == 1 && ends.Count(one => ReferenceEquals(one, partner)) == 1, "the old turn ended once for each of the two");
        table.Check(rolls.All.Count == struck && !Table.Orders(table.Rider).Any() && !Table.Orders(table.Mount).Any(), "the old charge strikes nobody, and no order waits");
        Kept(table, rolls, new[] { table.Rider, table.Mount, quarry, enemy }, () => Rejoin.WholeRounds(table, enemy, rolls, 1, 3, new[] { "Quarry" }, LateNotices(table, owner, quarry, enemy)));
        table.Check(Encounter != null && Encounter != fight, "the new fight has an identity of its own: " + fight + ", " + Encounter);
        table.Check(rolls.Of(table.Rider, enemy) == 3 && rolls.Of(table.Rider, quarry) == 0, "three orders, three blows, all at the one that was clicked in this fight: " + string.Join(", ", rolls.All.ToArray()));
        table.Check(!rolls.All.Any(one => one.EndsWith("astray")), "no blow outside the rider's turn: " + string.Join(", ", rolls.All.ToArray()));
        Chronicle.Check(table);
        foreach (var unit in new[] { table.Rider, table.Mount, enemy, quarry }) unit.LeaveCombat();
        foreach (var one in new[] { enemy, quarry }) one.Descriptor.State.IsIgnoredByCombat.Retain();
        table.Frames(5);
        table.Check(!Game.Instance.Player.IsInCombat && !Fight.Initialized, "the fight ends");
        var from = table.Mount.Position;
        table.Walk(-6, 0); table.Seconds(3);
        table.Check((table.Mount.Position - from).magnitude > 3 && table.Riding, "the pair rides away");
    }

    // The judgement of the turns is only worth something if it notices a wrong fight.
    [Scenario("The check that every turn ended once notices every wrong one", "an end that is missing", "an end too many", "an end without a turn", "an end before the turn", "a turn prepared twice")]
    static void TheEndsAreNoticed(string kind)
    {
        var table = Prepare();
        Func<int, string, string, object, Chronicle.Entry> one = (round, unit, what, turn) => new Chronicle.Entry { Round = round, Unit = unit, What = what, Turn = turn };
        object a = "a", b = "b", c = "c";
        var record = new List<Chronicle.Entry> { one(1, "Rider", "prepared", a), one(1, "Mount", "prepared", b), one(1, "Mount", "ends", b), one(1, "Rider", "ends", a), one(2, "Rider", "prepared", c) };
        table.Check(Unended(record, 2) == null && Unended(record, 3) != null, "a right fight is right, and its last turn may still run only in its own round: " + Unended(record, 2));
        switch (kind)
        {
            case "an end that is missing": record.RemoveAt(2); break;
            case "an end too many": record.Add(one(2, "Mount", "ends", b)); break;
            case "an end without a turn": record.Add(one(1, "Enemy", "ends", "x")); break;
            case "an end before the turn": record.Reverse(0, 4); break;
            case "a turn prepared twice": record.Insert(1, one(1, "Rider", "prepared", a)); break;
        }
        table.Check(Unended(record, 2) != null, "it is noticed");
        Runner.Show(Unended(record, 2));
    }
}
