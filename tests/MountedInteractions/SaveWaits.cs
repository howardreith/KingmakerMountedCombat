using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands.Base;

// What a waiting save sees of the mounted pair, in the game's own rules.
static class SaveWaits
{
    static bool fails, fallen;
    static int lasts;
    static System.Action atFault, atReport; static string whose;
    static void Fails(string message) { if (fails && message.Contains("Mounted combat command accepted") && message.Contains(whose)) { fails = false; atFault?.Invoke(); fallen = lasts != 0; throw new System.IO.IOException("the log fails"); } Down(); }
    // The log stays down: every further line fails too, the report of the refusal among them.
    static void Down() { if (fallen) throw new System.IO.IOException("the log fails"); }
    // The refusal is reported as soon as the order has been withdrawn.
    static void Fallen() { atReport?.Invoke(); Down(); }

    // As the production readiness asks it: is anything of these units still unsettled?
    static bool Holds(params UnitEntityData[] units)
    {
        var asks = System.AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType("KingmakerMountedCombat.Integration.NativeSaveEffectBoundary")).First(one => one != null).GetMethod("CommandNeedsSettlement", BindingFlags.Static | BindingFlags.NonPublic);
        return units.SelectMany(unit => unit.Commands.Raw.Concat(unit.Commands.Queue)).Any(command => (bool)asks.Invoke(null, new object[] { command }));
    }

    [Scenario("An attack order fails right after the game has taken it: it is refused, so nobody strikes and no save waits for it",
        "in real time", "in turns", "in real time, and the refusal cannot be reported either", "in turns, and the refusal cannot be reported either", "in real time, beside a reaction", "in turns, beside a reaction", "in real time, and the order is the mount's", "in real time, the mount's order, beside a reaction of the rider")]
    static void RefusedOrder(string kind)
    {
        var table = Restart.Ready(kind.StartsWith("in turns"), out var enemy, out var rolls);
        var log = System.AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType("KingmakerMountedCombat.Logging.UmmLogger")).First(one => one != null);
        HarmonyMethod by(string name) => new HarmonyMethod(typeof(SaveWaits).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        var harmony = HarmonyInstance.Create("kmc.tests.refusedorder");
        harmony.Patch(log.GetMethod("Info"), by(nameof(Fails)));
        foreach (var line in new[] { "Warning", "Error", "Exception" }) harmony.Patch(log.GetMethod(line), by(nameof(Fallen)));
        fails = true; lasts = kind.Contains("reported") ? 1 : 0;
        // In real time the rider strikes first and the mount after that: only the mount's order fails then.
        var mounts = kind.Contains("mount"); var actor = mounts ? table.Mount : table.Rider; whose = mounts ? "action=MountPrimaryNatural" : ""; if (mounts) Bite(table);
        UnitCommand refused = null; int struck = 0, others = 0; System.Func<System.Collections.Generic.IEnumerable<UnitCommand>> held = () => actor.Commands.Raw.Concat(actor.Commands.Queue);
        // The game's own reaction, paid and begun at the very moment the order fails.
        UnitCommand reaction = null; var fights = table.Rider.CombatState; fights.Cooldown.Initiative = 0; var given = 0; int afterPayment = -1, afterWithdrawal = -1; var beside = kind.Contains("reaction"); var begun = false;
        atFault = () =>
        {
            refused = held().Single(one => one != null && !one.IsFinished); struck = rolls.Of(table.Rider, enemy); others = Table.Orders(mounts ? table.Rider : table.Mount).Count();
            atReport = () => afterWithdrawal = fights.AttackOfOpportunityCount;
            if (!beside) { afterPayment = fights.AttackOfOpportunityCount; return; }
            if (fights.AttackOfOpportunityCount < 1) fights.AttackOfOpportunityCount = 1;
            var left = fights.AttackOfOpportunityCount;
            if (fights.AttackOfOpportunity(enemy)) reaction = Table.Orders(table.Rider).Single(one => one is Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity);
            afterPayment = fights.AttackOfOpportunityCount; given = left - afterPayment; begun = reaction?.IsFinished == false && !rolls.All.Contains("Rider>Enemy aoo");
        };
        var earlier = table.Warnings.Count; table.Attack(enemy); var escaped = false;
        for (var frame = 0; frame == 0 || mounts && fails && frame < 900; frame++)
            try { table.Frames(1); } catch (System.Exception error) when (error.ToString().Contains("the log fails")) { escaped = true; }
        table.Check(!fails, "the order was taken by the game before it failed");
        // What the click itself threw has been seen; the world goes on, with a log that works again.
        fallen = false; atFault = atReport = null; if (("" + Ground.InputFailure).Contains("the log fails")) Ground.InputFailure = null;
        var kept = table.World.Service("combat").Get("stockIntentTarget") != null;
        Runner.Trace("seen: the order of " + actor.UniqueId + " failed, orders of the other one " + others + ", the error reached the game's own click: " + escaped + "; a reaction beside it was given: " + begun + ", paid: " + given + ", and is now: " + (reaction == null ? "none" : reaction.IsFinished ? "" + reaction.Result : "under way") + "; reactions left to the Rider once it was paid " + afterPayment + ", once the order was withdrawn " + afterWithdrawal);
        table.Check(begun == beside && given == (beside ? 1 : 0), "the reaction was given and paid, and had not struck, when the order failed");
        table.Check(afterWithdrawal == afterPayment, "the withdrawal gives no reaction back and takes none");
        table.Frames(2);
        ErrorLog.Errors.RemoveAll(line => line.Contains("the log fails"));
        table.Seconds(4);
        // All of it is told before any of it is judged.
        var reactions = rolls.All.Count(roll => roll == "Rider>Enemy aoo"); int blows = rolls.Of(actor, enemy), more = rolls.Of(table.Rider, enemy) - struck, orders = Table.Orders(actor).Count(); var stays = held().Contains(refused); var paid = Table.Standard(actor); var holds = Holds(table.Rider, table.Mount); var cause = "" + refused.Get("ObservedEndCause"); var told = table.Warnings.Skip(earlier).ToArray();
        Runner.Trace("seen: the refused order kept to be given again: " + kept + "; in the 4 seconds after: blows by the " + actor.UniqueId + " " + blows + (mounts ? ", new ones by the Rider " + more : "") + ", standard action paid " + (paid > 0) + ", reactions landed " + reactions + "; at their end: that order is still there " + stays + ", unfinished orders of the " + actor.UniqueId + " " + orders + ", a save would wait " + holds + "; the order's end is put down to: " + cause + "; the player was told: " + string.Join(" | ", told));
        table.Check(!kept, "the refused order is not kept to be given again");
        table.Check(!escaped, "the game's own click goes on");
        table.Check(blows == 0 && paid == 0 && more == 0, "nobody strikes and nothing is paid");
        table.Check(others == 0 && refused.IsFinished && refused.Result == UnitCommand.ResultType.Interrupt, "that very order was ended: " + refused.Result);
        table.Check(cause == "Fault", "and its end is put down to the fault: " + cause);
        table.Check(told.Length == 1 && told[0].StartsWith("Mounted pair command failed closed: "), "the player is told once that the order was refused");
        table.Check(orders == 0 && !stays && !holds, "nothing is left to do, and no save waits");
        table.Check(reactions == (beside ? 1 : 0) && (!beside || reaction.IsFinished && reaction.Result == UnitCommand.ResultType.Success), "a reaction of its own lands once: " + reactions);
        table.Attack(enemy);
        table.Until(() => rolls.Of(table.Rider, enemy) > struck, 9, "the next order strikes");
        table.Check(Table.Standard(table.Rider) > 0, "and is paid");
    }

    // The game's own AutoPauseController hears of the command's end, for a player who wants a pause at every interrupted spell.
    [Scenario("Before a save the spell that a dead caster left behind is ended: that asks for no pause, and every other pause stays",
        "nothing else", "the save comes from within the game's tick", "the player had paused", "its end starts a battle that pauses", "its end starts a battle that pauses, from within the game's tick",
        "its end interrupts a living caster too", "the same spell interrupted without a save")]
    static void DeadCaster(string kind)
    {
        var table = new Table();
        var help = table.Teach("Help", 15);
        var caster = table.Companion("Caster", 4, 0); var living = table.Companion("Living", 8, 0);
        var wish = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.PauseSpellInterrupted;
        wish.Set("m_Values", new[] { new Kingmaker.UI.SettingsUI.SettingsEntityDropdownState.DropdownStringState { State = Kingmaker.UI.SettingsUI.SettingsEntityDropdownState.DropdownState.All } });
        wish.OverrideValues.Add("All");
        // The table has no pictures of spells.
        HarmonyInstance.Create("kmc.tests.deadcaster").Patch(typeof(Kingmaker.UnitLogic.Commands.UnitUseAbility).GetMethod("SpawnInterruptFx", BindingFlags.Instance | BindingFlags.NonPublic), new HarmonyMethod(typeof(SaveWaits).GetMethod(nameof(NoPicture), BindingFlags.Static | BindingFlags.NonPublic)));
        Kingmaker.PubSubSystem.EventBus.Subscribe(new Kingmaker.Controllers.AutoPauseController());
        Kingmaker.UnitLogic.Commands.UnitUseAbility casting(UnitEntityData unit, bool dead)
        {
            var spell = new Kingmaker.UnitLogic.Commands.UnitUseAbility(help, table.Rider);
            unit.View.Set("HandsEquipment", new Kingmaker.View.Equipment.UnitViewHandsEquipment(unit, null));
            spell.Init(unit); spell.Set("IsStarted", true).Set("IsActed", true);
            unit.Commands.Raw[(int)spell.Type] = spell;
            // The game asks for a pause when the caster can no longer act or has lost their concentration.
            if (dead) unit.Descriptor.State.LifeState = Kingmaker.UnitLogic.UnitLifeState.Dead; else spell.Set("ConcentrationCheckFailed", true);
            return spell;
        }
        var left = casting(caster, true); var other = casting(living, false);
        caster.Descriptor.State.IsFinallyDead = true;
        table.Check(living.Descriptor.State.IsConscious && !living.Descriptor.State.IsDead && left.IsRunning && other.IsRunning && !Holds(caster) && Holds(living), "the dead caster's spell still runs and holds no save, the other one does");
        if (kind == "the player had paused") Game.Instance.IsPaused = true;
        var ends = new OnEnd { Of = left, Then = () =>
        {
            if (kind.Contains("battle")) Game.Instance.IsPaused = true;
            if (kind.Contains("living")) other.Interrupt();
        } };
        Kingmaker.PubSubSystem.EventBus.Subscribe(ends);
        var inTick = kind.Contains("within"); if (inTick) Game.Instance.Set("m_GameModeTicking", true);
        if (kind.EndsWith("without a save")) left.Interrupt();
        else table.World.Service("persistence").GetType().GetMethod("RetireStrandedCommands", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(table.World.Service("persistence"), null);
        // What was asked for within the tick is done after it.
        if (inTick) { Game.Instance.Set("m_GameModeTicking", false); var later = (System.Collections.Generic.List<System.Action>)Game.Instance.Get("m_BeforeTickActions"); var all = later.ToArray(); later.Clear(); foreach (var one in all) one(); }
        table.Check(left.IsFinished && ends.Heard == 1, "it ended once, and everybody heard of it");
        Runner.Trace("seen: the game is paused afterwards: " + Game.Instance.IsPaused);
        var pauses = kind != "nothing else" && kind != "the save comes from within the game's tick";
        table.Check(Game.Instance.IsPaused == pauses, "the game is " + (pauses ? "paused" : "running"));
    }

    static bool NoPicture() => false;

    sealed class OnEnd : Kingmaker.PubSubSystem.IUnitCommandEndHandler
    {
        public UnitCommand Of; public System.Action Then; public int Heard;
        public void HandleUnitCommandDidEnd(UnitCommand command) { if (!ReferenceEquals(command, Of)) return; Heard++; Then(); }
    }

    // Something of a living unit that is under way and lasts as long as the scenario wants.
    sealed class Lasting : UnitCommand
    {
        public Lasting(UnitEntityData by) : base(CommandType.Free) { Init(by); this.Set("IsStarted", true).Set("IsActed", true); by.Commands.Raw[(int)Type] = this; }
        protected override void OnTick() { }
        protected override ResultType OnAction() => ResultType.None;
        public void Over() { Executor.Commands.Raw[(int)Type] = null; this.Set("IsFinished", true); }
    }

    static System.Collections.Generic.IEnumerator<object> Write(System.Action started) { started(); yield return null; yield return null; }

    // A save the player asks for, through the mod's own wrapper and the game's own loading queue. What the game would write is not here: only whether and when its writer begins.
    // Such a save ends with "before its snapshot"; no archive is made or claimed.
    sealed class Save
    {
        public bool Began; readonly System.Collections.IEnumerator operation;
        // The slot as it was before: a file of this run only.
        readonly string slot; readonly Kingmaker.EntitySystem.Persistence.SaveInfo info;
        public bool SlotUntouched => System.IO.File.ReadAllText(slot) == "earlier" && info.FolderName == slot;
        public Save(Table table, string name, Kingmaker.EntitySystem.Persistence.SaveInfo.SaveType type = Kingmaker.EntitySystem.Persistence.SaveInfo.SaveType.Quick, Save earlier = null)
        {
            slot = earlier?.slot ?? System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(SaveWaits).Assembly.Location), System.Guid.NewGuid().ToString("N") + ".zks");
            if (earlier == null) System.IO.File.WriteAllText(slot, "earlier");
            info = earlier?.info ?? new Kingmaker.EntitySystem.Persistence.SaveInfo { Name = name, FolderName = slot, Type = type };
            var service = table.World.Service("persistence");
            operation = (System.Collections.IEnumerator)service.GetType().GetMethod("WrapSaveRoutine", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(service, new object[] { Write(() => Began = true), info });
            Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance.StartLoadingProcess(operation, null, Kingmaker.EntitySystem.Persistence.LoadingProcessTag.Save);
        }
        public bool Waits => (bool)operation.Get("Waiting");
        public bool Over => (bool)operation.Get("Disposed");
        public string Why => (operation.Get("Failure") as System.Exception)?.Message;
    }

    // The game's loading queue sets the music, and here is no sound.
    static void NoSound()
    {
        var sound = typeof(Kingmaker.Visual.Sound.SoundState);
        sound.GetField("s_Instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, System.Runtime.Serialization.FormatterServices.GetUninitializedObject(sound));
        foreach (var name in new[] { "ResetState", "OnLoadingScreenShown" })
            HarmonyInstance.Create("kmc.tests.nosound").Patch(sound.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), new HarmonyMethod(typeof(SaveWaits).GetMethod(nameof(Unseen), BindingFlags.Static | BindingFlags.NonPublic)));
    }

    // A frame in which the game also works on its loading queue while its controllers run, as it does for a save that waits.
    static void Ticks(Table table, int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            var loading = Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance;
            if (!loading.IsLoadingInProcess) UnityStandIn.Message(loading, "Update");
            table.Frames(1);
        }
    }

    // While a save waits or is written: does it still hold back new orders, and the pair's charge?
    static string Fences(Table table) => "orders " + table.World.Service("persistence").Get("HasSaveAdmissionFence") + ", charge " + table.World.Service("combat").Get("ChargeAdmissionFenced");

    static int Hooks => HarmonyInstance.Create("kmc.tests.count").GetPatchedMethods().Count(method => { var info = HarmonyInstance.Create("kmc.tests.count").GetPatchInfo(method); return info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Any(one => one.owner.Contains("KingmakerMountedCombat") || one.patch.DeclaringType.Assembly.GetName().Name == "KingmakerMountedCombat"); });

    [Scenario("The mod manager's own unload is refused while a save waits or stands in the queue, and nothing of the mod is taken away; once none is left it unloads",
        "waiting, written and queued", "queued behind the game's own loading", "queued behind the game's own loading, the mod switched off")]
    static void Unload(string kind)
    {
        var table = new Table(); NoSound();
        var friend = table.Companion("Friend", 6, 0);
        var entry = (UnityModManagerNet.UnityModManager.ModEntry)table.World.Get("mod");
        var main = System.AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType("KingmakerMountedCombat.Main")).First(one => one != null);
        System.Func<object> root = () => main.GetField("root", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var off = kind.EndsWith("switched off"); if (off) { table.SwitchOff(); table.Frames(2); }
        var before = root(); var hooks = Hooks; var rides = table.Riding;
        table.Check(before != null && hooks > 50, "the mod is loaded: " + hooks);
        var writing = false;
        System.Action refused = () =>
        {
            var drains = (int)table.World.Service("persistence").Get("TeardownDrainCount"); var writes = (bool)table.World.Service("persistence").Get("HasActiveSaveScope") && writing;
            var held = Fences(table); var gone = entry.OnUnload(entry); var still = gone ? "" : Fences(table);
            table.Check(!gone, "the unload is refused");
            var counted = (int)table.World.Service("persistence").Get("TeardownDrainCount") - drains;
            Runner.Trace("seen: a writer is under way: " + writing + "; refusals counted: " + counted + "; called settled: " + table.World.Service("persistence").Get("LastTeardownDrainSettled") + "; held back before it: " + held + "; after it: " + still);
            table.Check(still == held, "what the save holds back stays held back");
            table.Check((!writing || writes && counted == 1) && false.Equals(table.World.Service("persistence").Get("LastTeardownDrainSettled")), "a refusal during the writing is counted once, and none is called settled");
            table.Check(ErrorLog.Errors.RemoveAll(line => line.Contains("A save is still waiting")) > 0, "and says why");
            table.Check(ReferenceEquals(root(), before) && Hooks == hooks && table.Riding == rides && rides != off && (bool)before.Get("IsEnabled") != off, "the mod, its hooks and the pair are still there: " + Hooks);
        };
        if (kind != "waiting, written and queued")
        {
            var loads = true;
            System.Collections.Generic.IEnumerator<object> own() { while (loads) yield return null; }
            Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance.StartLoadingProcess(own(), null, Kingmaker.EntitySystem.Persistence.LoadingProcessTag.Save);
            var behind = new Save(table, "behind"); Ticks(table, 3);
            table.Check(!behind.Waits && !behind.Over && !behind.Began, "the save stands behind the game's own loading");
            refused();
            loads = false; for (var frame = 0; frame < 30 && !behind.Over; frame++) Ticks(table, 1);
            table.Check(behind.Began && behind.Over, "the writer of the save had its turn: " + behind.Why);
            // The stand-in writer makes no archive. That is a failure like any other, and the player hears of it with the mod switched off too.
            Told(table, behind, "Native save ended before its snapshot");
            Ticks(table, 3);
            table.Check(entry.OnUnload(entry) && root() == null && Hooks == 0, "now it unloads, and nothing of it is left: " + Hooks);
            return;
        }
        var busy = new Lasting(friend);
        Save first = new Save(table, "first"), second = new Save(table, "second");
        Ticks(table, 3);
        table.Check(first.Waits && !first.Began && !second.Waits && !second.Over, "the first save waits, the second stands behind it");
        table.Check(Fences(table) == "orders True, charge True", "and holds back new orders and the pair's charge");
        refused();
        Ticks(table, 3);
        table.Check(first.Waits && !second.Over, "both saves go on as before");
        busy.Over();
        for (var frame = 0; frame < 30 && !first.Began; frame++) Ticks(table, 1);
        table.Check(first.Began && !first.Over && !second.Over, "the writer of the first save is under way");
        writing = true; refused(); writing = false;
        table.Check(first.Began && !first.Over, "and goes on");
        for (var frame = 0; frame < 30 && !first.Over; frame++) Ticks(table, 1);
        table.Check(first.Over && !second.Over, "the writer of the first save had its turn: " + first.Why);
        refused();
        for (var frame = 0; frame < 30 && !second.Over; frame++) Ticks(table, 1);
        table.Check(second.Began && second.Over, "the writer of the second save had its turn: " + second.Why);
        Ticks(table, 3);
        table.Check(entry.OnUnload(entry), "now it unloads");
        table.Check(root() == null && Hooks == 0, "and nothing of it is left: " + Hooks);
    }

    // What the player reads in the end, and the slot of before.
    static void Told(Table table, Save save, string why)
    {
        var told = table.Warnings.Where(line => line.StartsWith("Save did not")).ToList();
        Runner.Trace("seen: the player is told: " + string.Join(" | ", told.ToArray()));
        table.Check(told.Count == 1 && told[0].StartsWith("Save did not complete; the previous complete save is unchanged. " + why) && save.SlotUntouched, "the player is told once what became of the slot, and why");
    }

    [Scenario("A manual save from an open window, while something is under way: the player is told that the slot is unchanged and to close the window and save again; then its writer begins")]
    static void Window()
    {
        var table = new Table(); NoSound();
        var busy = new Lasting(table.Companion("Friend", 6, 0)); var type = Kingmaker.EntitySystem.Persistence.SaveInfo.SaveType.Manual;
        var modes = (System.Collections.Generic.Stack<Kingmaker.GameModes.GameMode>)Game.Instance.Get("m_GameModes");
        // While the window is open no controller runs; the game works on its loading queue only.
        modes.Push(new Kingmaker.GameModes.GameMode(Kingmaker.GameModes.GameModeType.FullScreenUi, new Kingmaker.Controllers.IController[0]));
        table.Check(Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.FullScreenUi, "a window is open");
        var save = new Save(table, "slot", type);
        for (var frame = 0; frame < 5 && !save.Over; frame++) UnityStandIn.Message(Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance, "Update");
        table.Check(save.Over && !save.Began, "the save is refused at once");
        Told(table, save, "Save was not written: it cannot wait for ");
        table.Check(table.Warnings.Single(line => line.StartsWith("Save did not")).EndsWith(" while this window is open. Close it and save again."), "and what to do");
        modes.Pop(); busy.Over(); Ticks(table, 3);
        table.Check(!save.Began, "it does not come back by itself");
        var again = new Save(table, "slot", type, save);
        for (var frame = 0; frame < 30 && !again.Over; frame++) Ticks(table, 1);
        table.Check(again.Began && again.SlotUntouched, "the same slot asked for again: its writer begins");
    }

    static bool Unseen() => false;
    static T Part<T>(System.Action<T> fill) where T : Kingmaker.Blueprints.BlueprintComponent { var part = UnityEngine.ScriptableObject.CreateInstance<T>(); fill(part); return part; }

    // The animal's one bite: the rider's club, but natural.
    static void Bite(Table table)
    {
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        var type = UnityEngine.Object.Instantiate(club.Type); type.name = "bite"; type.Set("m_IsNatural", true);
        var bite = UnityEngine.Object.Instantiate(club); bite.name = "bite"; bite.Set("m_Type", type);
        var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
        table.Mount.Body.AdditionalLimbs.Clear(); table.Mount.Body.AdditionalLimbs.Add(limb);
        limb.InsertItem(new Kingmaker.Items.ItemEntityWeapon(bite));
    }

    // Nobody fights yet, and the enemy knows nothing. The Charge effect is the game's own as it ships; without it the mod offers no Mounted Charge.
    static Table Quiet(float away, out UnitEntityData enemy, out Restart.Rolls rolls)
    {
        Restart.Install();
        HarmonyInstance.Create("kmc.tests.savecharge").Patch(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethod("HideOffWeapon"), new HarmonyMethod(typeof(SaveWaits).GetMethod(nameof(Unseen), BindingFlags.Static | BindingFlags.NonPublic)));
        var table = new Table(true, "Horse", world => { Stock.Register(world); Kingmaker.Blueprints.Root.BlueprintRoot.Instance.SystemMechanics.ChargeBuff = world.Shipped<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>("f36da144a379d534cad8e21667079066", "ChargeBuff", made => made.ComponentsArray = new Kingmaker.Blueprints.BlueprintComponent[]
        {
            Part<Kingmaker.UnitLogic.FactLogic.AddStatBonus>(part => { part.Stat = Kingmaker.EntitySystem.Stats.StatType.AC; part.Value = -2; }),
            Part<Kingmaker.UnitLogic.FactLogic.AddCondition>(part => part.Condition = Kingmaker.UnitLogic.UnitCondition.StealthForbidden),
            Part<Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus>(part => { part.NotAttackOfOpportunity = true; part.AttackBonus = 1; part.Value = new Kingmaker.UnitLogic.Mechanics.ContextValue { ValueType = Kingmaker.UnitLogic.Mechanics.ContextValueType.Simple, Value = 2 }; })
        }); });
        Game.Instance.TurnBasedCombatController.Set("m_Enabled", false);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
        var mode = table.World.Get("mode");
        var memory = new Kingmaker.Controllers.Units.UnitMemoryController();
        Kingmaker.PubSubSystem.EventBus.Subscribe(memory); Kingmaker.PubSubSystem.EventBus.Subscribe(new Kingmaker.Controllers.OffensiveActionsController());
        mode.Set("m_Controllers", new Kingmaker.Controllers.IController[] { memory }.Concat((Kingmaker.Controllers.IController[])mode.Get("m_Controllers"))
            .Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Units.UnitBuffsController(), Game.Instance.AbilityExecutor }).ToArray());
        enemy = table.World.Enemy("Enemy", table.Mount.Position.x + away, 0);
        Restart.Meet(table, enemy, out rolls);
        table.World.Arm(enemy);
        Bite(table);
        foreach (var unit in new[] { table.Rider, table.Mount }) { enemy.Memory.Remove(unit); unit.Memory.Remove(enemy); unit.Memory.Add(enemy); }
        // The rider knows the game's own Charge: without it the mod opens no fight with one.
        table.Rider.Descriptor.Abilities.AddFact(table.World.Blueprint<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>("c78506dd0e14f7c45a599990e4e65038", made =>
        {
            made.name = "ChargeAbility"; made.Range = Kingmaker.UnitLogic.Abilities.Blueprints.AbilityRange.DoubleMove; made.CanTargetEnemies = true; made.Type = Kingmaker.UnitLogic.Abilities.Blueprints.AbilityType.Special;
            made.ActionType = UnitCommand.CommandType.Standard; made.Set("m_IsFullRoundAction", true);
            made.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            made.ComponentsArray = new Kingmaker.Blueprints.BlueprintComponent[] { Part<Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge>(part => { }) };
        }), null);
        table.Select(table.Rider); table.Frames(5);
        return table;
    }

    // The order goes through the game's own click, the mod's admission of a charge and the game's own start of the command.
    [Scenario("Outside a fight a save waits: a Mounted Charge is refused, costs nothing and can be ordered again once the save has had its turn; a ride goes on and the save waits no longer for it", "a charge", "a ride", "a charge with no save")]
    static void Charge(string kind)
    {
        var table = Quiet(14, out var enemy, out var rolls); NoSound();
        var friend = table.Companion("Friend", -6, 0);
        friend.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        var order = table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_MountedChargeAbility").Data;
        var from = table.Mount.Position; var combat = table.World.Service("combat");
        System.Action give = () => { if (kind == "a ride") table.Walk(10, 0); else table.Gives(table.Rider, new Kingmaker.UnitLogic.Commands.UnitUseAbility(order, enemy) { CreatedByPlayer = true }); };
        table.Check(Restart.Charge(table, enemy).Contains("IsAllowed=True"), "the charge can be ordered");
        if (kind != "a charge with no save")
        {
            var busy = new Lasting(friend);
            var save = new Save(table, "save");
            Ticks(table, 3);
            table.Check(save.Waits && !Game.Instance.Player.IsInCombat, "the save waits, and nobody fights");
            table.Check(Restart.Charge(table, enemy).Contains("IsAllowed=False"), "the waiting save forbids the charge");
            give(); Ticks(table, 10);
            Runner.Trace("while the save waits: " + combat.Get("LastFeedback") + "; orders " + Table.Orders(table.Rider).Count() + "; " + save.Why);
            table.Check(save.Waits && !save.Over && combat.Get("chargeOwner") == null, "the save waits on and no charge was admitted");
            table.Check(((table.Mount.Position - from).magnitude > 0.5f) == (kind == "a ride"), "only a ride moves the pair");
            table.Check(rolls.Of(table.Rider, enemy) == 0 && Table.Standard(table.Rider) == 0 && !Game.Instance.Player.IsInCombat, "nobody strikes or pays");
            table.Check(kind == "a ride" || !Table.Orders(table.Rider).Any(), "and no charge is kept for later");
            busy.Over();
            for (var frame = 0; frame < 30 && !save.Over; frame++) Ticks(table, 1);
            table.Check(save.Began, "the writer of the save has its turn: " + save.Why);
            Ticks(table, 3);
        }
        if (kind == "a ride") { Ticks(table, 100); table.Check((table.Mount.Position - new UnityEngine.Vector3(10, 0, 0)).magnitude < 1, "the ride ends where it was sent"); return; }
        table.Check(Restart.Charge(table, enemy).Contains("IsAllowed=True"), "the charge can be ordered again");
        give();
        for (var frame = 0; frame < 400 && rolls.Of(table.Rider, enemy) == 0; frame++) Ticks(table, 1);
        Ticks(table, 20);
        table.Check(rolls.Of(table.Rider, enemy) >= 1 && (table.Mount.Position - from).magnitude > 5, "the charge is ridden and the rider strikes: " + rolls.Of(table.Rider, enemy) + " after " + (table.Mount.Position - from).magnitude);
    }

    // Outside a fight, through the game's own click and start of the command with the hooks as they are registered.
    [Scenario("While a save waits, help for a friend is held and given once afterwards; an attack on an enemy begins at once and the save is refused, to be asked for again", "help for a friend", "an attack on an enemy")]
    static void Order(string kind)
    {
        var table = Quiet(2.6f, out var enemy, out var rolls); NoSound();
        var friend = table.Companion("Friend", -3, 0); var other = table.Companion("Other", -9, 0);
        foreach (var one in new[] { friend, other }) one.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        var hands = table.Rider.View.Get("HandsEquipment"); var help = table.Teach("Help", 15); var attack = kind != "help for a friend"; if (attack) table.Rider.View.Set("HandsEquipment", hands);
        var busy = new Lasting(other); var save = new Save(table, "save");
        Ticks(table, 3);
        table.Check(save.Waits && !Game.Instance.Player.IsInCombat, "the save waits, and nobody fights");
        if (attack) table.Attack(enemy); else table.Cast(help, friend);
        Ticks(table, 60);
        var order = Table.Orders(table.Rider).FirstOrDefault();
        Runner.Trace("seen while the other one is busy: the save waits " + save.Waits + ", its writer began " + save.Began + ", ended " + save.Over + (save.Why == null ? "" : " (" + save.Why + ")") + "; order taken " + (order != null) + ", started " + (order?.IsStarted == true) + "; helped " + table.Casts(help) + ", blows " + rolls.Of(table.Rider, enemy));
        if (attack)
        {
            table.Check(save.Over && !save.Began && save.Why.Contains("combat began"), "the save is refused and says why: " + save.Why);
            Told(table, save, "Save was not written: combat began while it waited for ");
            for (var frame = 0; frame < 400 && rolls.Of(table.Rider, enemy) == 0; frame++) Ticks(table, 1);
            table.Check(rolls.Of(table.Rider, enemy) >= 1, "the attack strikes");
            busy.Over(); Ticks(table, 60);
            table.Check(!save.Began, "the refused save does not come back by itself");
            return;
        }
        table.Check(save.Waits && order != null && !order.IsStarted && table.Casts(help) == 0 && Table.Standard(table.Rider) == 0, "the help is ordered and held, and nothing is paid");
        busy.Over();
        for (var frame = 0; frame < 30 && !save.Over; frame++) { Ticks(table, 1); table.Check(save.Over || !order.IsStarted, "it is held until the save has ended"); }
        table.Check(save.Began, "the writer of the save has its turn: " + save.Why);
        for (var frame = 0; frame < 400 && table.Casts(help) == 0; frame++) Ticks(table, 1);
        Ticks(table, 120);
        table.Check(table.Casts(help) == 1 && order.IsFinished && order.Result == UnitCommand.ResultType.Success, "the very order that was held helps once: " + table.Casts(help));
    }
}
