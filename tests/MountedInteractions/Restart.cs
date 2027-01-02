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
using Kingmaker.UnitLogic.Commands.Base;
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
    private static readonly List<TurnController> ends = new List<TurnController>();
    private static readonly List<string> prepares = new List<string>();
    private static void Ending(TurnController __instance) { ends.Add(__instance); }
    private static void Preparing(TurnController __instance) { prepares.Add(Fight.RoundNumber + ":" + __instance.Unit.UniqueId); }
    private static void Starting() { prepares.Clear(); }

    internal static void Install()
    {
        var watch = HarmonyInstance.Create("kmc.tests.turns");
        const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Action<Type, string, string> see = (type, native, stand) => watch.Patch(type.GetMethod(native, own), new HarmonyMethod(typeof(Restart).GetMethod(stand, BindingFlags.Static | BindingFlags.NonPublic)));
        see(typeof(TurnController), "End", nameof(Ending));
        see(typeof(TurnController), "Prepare", nameof(Preparing));
        see(typeof(CombatController), "HandleCombatStart", nameof(Starting));
        see(typeof(Kingmaker.UI.ClickPointerManager), "AddPointer", nameof(Placing));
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

    static CombatController Fight => Game.Instance.TurnBasedCombatController;

    static void Mode(Table table, string change, GameModeType type)
    {
        // The stand-in modes have no camera of their own.
        var camera = Game.Instance.CameraController;
        Game.Instance.Call(change, type);
        Game.Instance.Set("CameraController", camera);
        table.World.Set("mode", ((Stack<GameMode>)Game.Instance.Get("m_GameModes")).Peek());
    }

    static void Knows(UnitEntityData one, UnitEntityData other) { one.Memory.Add(other); other.Memory.Add(one); }

    // Where and for which walk the game itself last placed a unit's pointer on the ground.
    internal sealed class Placed { public UnityEngine.Vector3 At; public UnitCommand For; public int Frame; }
    internal static readonly Dictionary<UnitEntityData, Placed> Placements = new Dictionary<UnitEntityData, Placed>();
    internal static bool NoPlacement;
    private static readonly List<UnitCommand> numbered = new List<UnitCommand>();
    internal static int Number(UnitCommand command) { if (!numbered.Contains(command)) numbered.Add(command); return numbered.IndexOf(command) + 1; }
    private static bool Placing(UnityEngine.Vector3 clickEventWorldPosition, UnitEntityData unit)
    {
        if (NoPlacement) return false;
        Placements[unit] = new Placed { At = clickEventWorldPosition, For = unit.Commands.Move ?? unit.Commands.Queue.OfType<Kingmaker.UnitLogic.Commands.UnitMoveTo>().FirstOrDefault(), Frame = UnityEngine.Time.frameCount };
        return true;
    }

    // The count of a step (the game's metres, the metres walked) as the mod held it when it last showed it to the game.
    internal static KeyValuePair<float, float> Charged { get; private set; }
    private static void Showing(object __instance, TurnController turn)
    {
        var allocations = (System.Collections.IDictionary)Read(__instance, "allocations");
        if (turn == null || !allocations.Contains(turn.Unit)) return;
        var movement = Read(allocations[turn.Unit], "Movement");
        Charged = new KeyValuePair<float, float>(Number(movement, "MetresStepped"), Number(movement, "MetresStepTravelled"));
    }
    internal static void WatchCharges() => HarmonyInstance.Create("kmc.tests.charges").Patch(Read(Turns, "movementState").GetType().GetMethod("CopyGrantedMovementToContext", All),
        new HarmonyMethod(typeof(Restart).GetMethod(nameof(Showing), BindingFlags.Static | BindingFlags.NonPublic)));
    // What a save made now would hold: the mod's own count, and the metres in the animal's turn.
    internal static KeyValuePair<float, float> SavedSteps(Table table)
    {
        var rows = (System.Collections.IEnumerable)Read(Turns, "movementState").GetType().GetMethod("CapturePersistence", All).Invoke(Read(Turns, "movementState"), null);
        object Part(object of, string name) => of.GetType().GetProperty(name, All)?.GetValue(of, null) ?? Read(of, name);
        var row = rows.Cast<object>().Single(one => (string)Part(one, "ActorId") == table.Mount.UniqueId);
        var turn = Part(Turns.GetType().GetMethod("CaptureParticipation", All, null, Type.EmptyTypes, null).Invoke(Turns, null), "Partner");
        return new KeyValuePair<float, float>(Number(Part(row, "Movement"), "MetresStepped"), Number(Part(turn, "Movement"), "MetresStepped"));
    }
    // What a save holds of the movement in this turn, put back as after a load: the metres walked are not in it, their time is.
    internal static void ReloadMovement(Table table)
    {
        var state = Read(Turns, "movementState");
        var rows = state.GetType().GetMethod("CapturePersistence", All).Invoke(state, null);
        state.GetType().GetMethod("RestorePersistence", All).Invoke(state, new[] { rows, new Dictionary<string, UnitEntityData> { { table.Mount.UniqueId, table.Mount }, { table.Rider.UniqueId, table.Rider } } });
    }
    // The pair's ground preview with the rider selected: the game's path writes what it predicts into the rider's turn, and the mod into the animal's.
    internal static void FillGroundPreview(Table table) =>
        Turns.GetType().GetMethod("FillPairedMountStates", All).Invoke(Turns, new object[] { Kingmaker.TurnBasedMode.PathVisualizer.Instance, table.Turn.ActionsStates });
    internal static Kingmaker.TurnBasedMode.Controllers.CombatAction ShownForTheAnimal(Kingmaker.TurnBasedMode.Controllers.CombatAction slot) =>
        (Kingmaker.TurnBasedMode.Controllers.CombatAction)Turns.GetType().GetMethod("PairedSlotAction", All).Invoke(Turns, new object[] { slot });
    internal static string LastRefusal => Lines("refused before the mount moves").LastOrDefault() ?? "none";

    static List<string> Lines(string start) => ErrorLog.Lines.Where(line => line.Contains(start)).ToList();
    static int Prepared => Lines("Paired activation prepared: ").Count;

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

    static Table Prepare() { var kind = Table.Chest; return Prepare(ref kind); }

    static Table Prepare(ref string kind)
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
    // The turn whose limit the walker obeys, as the game asks for it.
    internal static TurnController Walks(Table table) => table.Riding ? (TurnController)Turns.GetType().GetMethod("PairedMovementContext", All).Invoke(Turns, new object[] { table.Turn }) : table.Turn;
    static object Turns => ((System.Collections.IEnumerable)Read(Bridge("UnifiedTurn"), "participants")).Cast<object>().First();
    static object Pair => Read(Turns, "activation");
    internal static TurnController Partner => (TurnController)Read(Turns, "partnerContext");
    // What is left of the animal's step by the game's counter and by the way it has really come, as the product keeps both.
    internal static KeyValuePair<float, float> StepLeft(Table table)
    {
        var allocation = ((System.Collections.IDictionary)Read(Read(Turns, "movementState"), "allocations"))[table.Mount];
        var movement = allocation.GetType().GetProperty("Movement", All)?.GetValue(allocation, null) ?? Read(allocation, "Movement");
        return new KeyValuePair<float, float>(TurnController.MetersOfFiveFootStep - Number(movement, "MetresStepped"), TurnController.MetersOfFiveFootStep - Number(movement, "MetresStepTravelled"));
    }
    internal static string LastFeedback => "" + Bridge("Combat").GetType().GetProperty("LastFeedback", All).GetValue(Bridge("Combat"), null);
    static float Number(object from, string name) => (float)(from.GetType().GetProperty(name, All)?.GetValue(from, null) ?? Read(from, name));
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
        return Math.Round(paid.StandardAction) + "/" + Math.Round(paid.MoveAction) + "/" + Math.Round(paid.SwiftAction);
    }
    static bool Drained => Queue().Contains("\"pending\": false") && Queue().Contains("\"fault\": null");

    // A charge of this pair whose native action is still running: the product's own owner and its own cleanup barrier. Returns its end.
    static Action UnfinishedCharge(Table table, UnitEntityData enemy) => UnfinishedCharge(Bridge("Combat"), table.Rider, table.Mount, enemy);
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
        var until = Fight.RoundNumber + rounds; var seen = new List<string>(); TurnController last = null;
        for (var frame = 0; frame < 4000 && Fight.RoundNumber < until; frame++)
        {
            var turn = Fight.CurrentTurn;
            if (turn != null && turn != last && (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting))
            {
                last = turn; table.Frames(3);
                // Everything to spend: standard, move and swift, and for a shared turn the animal's too.
                var shared = Pair != null && Partner != null && turn.Unit == table.Rider ? Partner.Unit : turn.Unit;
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
    static void Everybody(Table table, List<string> turns, string[] all, params string[] sharing)
    {
        Runner.Trace("PREPARED " + string.Join(", ", prepares.ToArray()));
        foreach (var round in new[] { "1:", "2:" })
        {
            var had = turns.Where(turn => turn.StartsWith(round)).Select(turn => turn.Substring(2)).OrderBy(turn => turn, StringComparer.Ordinal).ToArray();
            table.Check(had.SequenceEqual(all), "one full turn each in round " + round + " " + string.Join(", ", had));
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
        var paired = Prepared > began;
        Runner.Trace((paired ? "PAIRED" : "FALLBACK") + "; warned " + Lines("without paired turns").Count);
        Everybody(table, turns, paired ? new[] { "Enemy", "Rider" } : new[] { "Enemy", "Mount", "Rider" }, paired ? new[] { "Mount" } : new string[0]);
        table.Check(paired == (kind != "at once" && kind != "one update"), "the fallback is only used while the old turn stands");
        // Out of the fallback by hand, and the next clean fight is shared again.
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

    // Between the scene and the end of the charge: the player switches turns off and later on again; the rider does not come back into the fight;
    // every line about an ended turn fails to be written.
    [Scenario("Something else happens while the end of the fight is held back: nothing of the old fight reaches the next", "turns switched off", "turns switched off in peace", "rider stays out", "log fails", "log fails in peace")]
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
        if (kind.EndsWith("in peace")) enemy.Descriptor.State.IsIgnoredByCombat.Retain();
        SceneEnds(table); table.Frames(2);
        var setting = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
        var camera = Game.Instance.CameraController;
        Action<bool> turnBased = on => { setting.CurrentValue = on; EventBus.RaiseEvent<Kingmaker.PubSubSystem.ITurnBasedModeEnabledHandler>(handler => handler.HandleTurnBasedModeStateChanged(on)); Game.Instance.IsPaused = false; Game.Instance.Set("CameraController", camera); };
        if (kind.StartsWith("turns switched off")) turnBased(false);
        // The next fight begins behind the switch in the queue: the ended turn's pair has nobody left to remove it.
        if (kind == "turns switched off in peace") { enemy.Descriptor.State.IsIgnoredByCombat.Release(); table.Frames(2); }
        if (kind.StartsWith("log fails"))
        {
            HarmonyInstance.Create("kmc.tests.brokenlog").Patch(typeof(UnityModManagerNet.UnityModManager.ModEntry.ModLogger).GetMethod("Log", new[] { typeof(string) }),
                new HarmonyMethod(typeof(Restart).GetMethod(nameof(Breaks), BindingFlags.Static | BindingFlags.NonPublic)));
            broken = kind == "log fails" ? "Paired activation ended" : "ended";
        }
        State(table, "before the charge settles; held " + HeldBack());
        var waiting = "RiderRemoval,MountRemoval," + (kind == "turns switched off" ? "PartyCombat,Mode" : kind == "turns switched off in peace" ? "Mode,PartyCombat" : "PartyCombat");
        table.Check(HeldBack() == waiting, "exactly these are held back, in this order: " + HeldBack());
        release(); table.Frames(3);
        broken = null;
        State(table, "charge settled");
        ErrorLog.Errors.RemoveAll(line => line.Contains("Mounted charge cleanup remains owned") || line.Contains("Mounted owner boundary did not settle"));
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
        var turns = Rounds(table, 2);
        Everybody(table, turns, kind == "rider stays out" ? new[] { "Enemy", "Mount" } : kind == "log fails in peace" ? new[] { "Enemy", "Rider" } : new[] { "Enemy", "Mount", "Rider" },
            kind == "log fails in peace" ? new[] { "Mount" } : new string[0]);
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
        ErrorLog.Errors.RemoveAll(line => line.Contains("Mounted charge cleanup remains owned") || line.Contains("Mounted owner boundary did not settle"));
        table.Check(Drained, "nothing is held back any more: " + Queue());
        Everybody(table, Rounds(table, 2), new[] { "Enemy", "Mount", "Second", "SecondMount" });
    }
}
