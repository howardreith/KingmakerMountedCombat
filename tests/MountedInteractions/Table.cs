using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.DirectSerialization;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI;
using Kingmaker.UI.MapObjectOvertip;
using Kingmaker.UI.Selection;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer;
using Kingmaker.UI._ConsoleUI.Models;
using Kingmaker.UI._ConsoleUI.Overtips;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Interaction;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Kingmaker.View.MapObjects.SriptZones;
using Pathfinding;
using UnityEngine;

// Something in the world the rider can be told to use.
sealed class Target
{
    public string Name;
    public GameObject Body;
    // A map object; null for a person or a corpse.
    public InteractionComponent Part;
    public UnitEntityData Unit;
    // How often the rider's use of it had its effect on the thing itself, where there is one to see: loot shown, a door moved, a
    // check rolled, a trap made safe. The game's notice that something was used is counted apart from it.
    public Func<int> Effects;
    public Vector3 Position { get; private set; }

    // From how far away it can be used.
    public void Reach(float metres) { if (Part != null) Part.ProximityRadius = metres; }

    public Target(GameObject body) { Body = body; Name = body.name; Position = body.transform.position; }

    // Where a person is changes.
    public Target Follow() { Position = Body.transform.position; return this; }
}

// One mounted pair in an empty area, what the player can do with it, and what the player and the world see of it.
// Scenarios use only this: nothing here names a class of the mod.
sealed class Table : IInteractionHandler, ILootInterractionHandler, IWarningNotificationUIHandler, IGlobalSubscriber, IGlobalRulebookHandler<RuleSkillCheck>, IGlobalRulebookHandler<RuleCastSpell>
{
    public static string ModPath;
    private const string Mammoth = "e7aa96d15a45238438ae4cfb476f6bb9";
    public const string Horse = Mammoth;

    // Everything an order can have as its object. A person and a corpse are units, the others are map objects.
    public const string Chest = "Chest", OldChest = "OldChest", Door = "Door", SkillCheck = "SkillCheck", Button = "Button", Trap = "Trap", Person = "Person", Corpse = "Corpse";

    public readonly GameWorld World;
    public readonly UnitEntityData Rider, Mount;
    // Whether the rider is, and has to stay, in the saddle.
    private bool mounted;
    // Who walks: the mount, or the rider when the scenario is played on foot.
    public UnitEntityData Walker => mounted ? Mount : Rider;
    // Every completed interaction, in order: "user:target".
    public readonly List<string> Used = new List<string>();
    public readonly List<string> Warnings = new List<string>();
    // Every order an object refused, and every skill check rolled: "user:object", "user:skill".
    public readonly List<string> Refused = new List<string>(), Rolls = new List<string>();
    // Every time the contents of a chest are shown: "user:object".
    public readonly List<string> Opened = new List<string>();
    // Uses that found the rider out of the saddle.
    private readonly List<string> unseated = new List<string>();
    private bool rode;
    // Things whose effect moves the pair or parts it: the game tells of the use only after that.
    private readonly HashSet<string> movers = new HashSet<string>();

    // The animals a Medium rider can ride: the game's own blueprint and the bones of its model that carry the saddle.
    public static readonly Dictionary<string, string[]> Mounts = new Dictionary<string, string[]>
    {
        { "Mammoth", new[] { Mammoth, "Spine" } }, { "Horse", new[] { "4016c7db400ab721ff125aef9e65e202", "Chest", "UpperTorso" } },
        { "Bear", new[] { "a207eff7953731b44acf1a3fa4354c2d", "Spine1_M" } }, { "Boar", new[] { "3eb6ad60c8b9fe34fafa32e1f429ff5b", "MiddleTorso" } },
        { "Dog", new[] { "918939943bf32ba4a95470ea696c2ba5", "LowerTorso" } }, { "Wolf", new[] { "eab864d9ca3415644a792792fd81bf87", "spine_0" } },
        { "Ekundayo's Wolf", new[] { "ef4e6551044872b4cb99dff10f707971", "spine_0" } }, { "Elk", new[] { "8e43d402ca1a2ad44ac9d2c9fe99f32c", "cent_back1_jnt" } },
        { "Smilodon", new[] { "8a6986e17799d7d4b90f0c158b31c5b9", "LowerTorso" } }, { "Leopard", new[] { "54cf380dee486ff42b803174d1b9da1b", "UpperTorso" } },
        { "Monitor Lizard", new[] { "57381165c3f4b4740a872e54f62c3a14", "cent_spine1_jnt" } }
    };

    private readonly string animal;

    // before: what the world has to hold before its first unit.
    public Table(bool mounted = true, string animal = "Mammoth", Action<GameWorld> before = null)
    {
        World = new GameWorld(ModPath);
        this.animal = animal;
        before?.Invoke(World);
        Rider = Companion("Rider", 0, 0);
        Mount = World.Animal("Mount", 1, 0, Mounts[animal][0], Mounts[animal].Skip(1).ToArray());
        World.Join(Mount);
        if (mounted) GetOn();
        EventBus.Subscribe(this);
        Ground.IsRiddenBy = (rider, mount) => rider == Rider && mount == Mount && Riding;
        Select(Rider);
        Frames(2);
    }

    // The table a case is played at; a case played on foot loses that addition to its name.
    public static Table For(ref string item)
    {
        var mounted = !item.EndsWith(ScenarioAttribute.OnFoot);
        if (!mounted) item = item.Substring(0, item.Length - ScenarioAttribute.OnFoot.Length);
        return new Table(mounted);
    }

    // ---- The pair ----

    public void GetOn()
    {
        World.Mount(Rider, Mount);
        mounted = true;
    }

    public void GetOff()
    {
        World.Dismount(Rider);
        mounted = false;
    }

    // The player switches the mod off in the mod manager.
    public void SwitchOff()
    {
        World.SwitchOff();
        mounted = false;
    }

    public void MountDies()
    {
        Mount.Descriptor.State.IsFinallyDead = true;
        mounted = false;
    }

    // Up on the Mammoth. The fitted saddles have no true height on a stand-in skeleton: there, a carried rider has no walk of their own.
    public bool Riding => Level(Rider.Position - Mount.Position).magnitude < 0.8f &&
        (animal == "Mammoth" ? Rider.Position.y > Mount.Position.y + 1 : !Rider.View.AgentASP.enabled);

    // ---- What the world offers ----

    // Another member of the party, on foot.
    public UnitEntityData Companion(string name, float x, float z)
    {
        var unit = World.Person(name, x, z, true);
        World.Join(unit);
        unit.Stats.SkillThievery.BaseValue = 20;
        return unit;
    }

    // From now on a wall across the whole area stands at this x, or one that leaves the area beyond this z free.
    public void Wall(float x, float endsAt = float.MaxValue)
    {
        Ground.Barrier = (from, to) =>
        {
            if ((from.x < x) == (to.x < x)) return null;
            var share = (x - from.x) / (to.x - from.x);
            return Mathf.Lerp(from.z, to.z, share) < endsAt ? share - 0.05f : (float?)null;
        };
        Ground.Around = endsAt < float.MaxValue ? new Vector3(x, 0, endsAt + 1) : (Vector3?)null;
    }

    public void NoWall() => Ground.Barrier = (from, to) => null;

    // How often a way was searched and there was none.
    public int BlockedWays => Ground.Blocked;

    public Target Place(string kind, float x, float z, string name = null, Action<GameObject> lockedBy = null)
    {
        name = name ?? kind;
        switch (kind)
        {
            case Chest: return Shows(Thing<LootComponent>(name, x, z, chest =>
            {
                chest.LootContainerType = LootContainerType.Chest;
                if (lockedBy != null) lockedBy(chest.gameObject);
            }));
            case OldChest: return Shows(Thing<StandardChest>(name, x, z, chest =>
            {
                chest.Set("m_Loot", new List<GameobjectLootEntry> { new GameobjectLootEntry { m_ItemReference = new BlueprintReference(NewItem("Coin")) } });
                if (lockedBy != null) lockedBy(chest.gameObject);
            }));
            case SkillCheck:
                var rolled = Thing<InteractionSkillCheck>(name, x, z, check => check.Skill = StatType.SkillAthletics);
                rolled.Effects = () => Rolls.Count(roll => roll == "Rider:SkillAthletics");
                return rolled;
            case Button: return Thing<StandardButton>(name, x, z, button => { });
            case Door:
                var moves = Thing<StandardDoor>(name, x, z, door =>
                {
                    UnityStandIn.AddAsleep<Animator>(door.gameObject);
                    door.ObstacleAnimation = new AnimationClip();
                    if (lockedBy != null) lockedBy(door.gameObject);
                });
                moves.Effects = () => ((StandardDoor)moves.Part).GetState() ? 1 : 0;
                Ground.Bodies.Add(moves.Body.transform);
                return moves;
            case Trap: return PlaceTrap(name, x, z);
            case Person: return PlacePerson(name, x, z);
            case Corpse: return PlaceCorpse(name, x, z);
            default: throw new ArgumentException(kind);
        }
    }

    private Target Shows(Target chest)
    {
        chest.Effects = () => Opened.Count(opened => opened == "Rider:" + chest.Name);
        return chest;
    }

    private Target Thing<T>(string name, float x, float z, Action<T> fill) where T : InteractionComponent
    {
        var part = World.Place<T>(name, x, z, component => { component.Type = InteractionType.Approach; component.ProximityRadius = 2f; fill(component); });
        return new Target(part.gameObject) { Part = part };
    }

    public BlueprintItem NewItem(string name) => World.Blueprint<BlueprintItem>(name);

    // A trap on an object, found by the party.
    public TrapObjectView TrapOn(Target target)
    {
        var body = new GameObject("trap on " + target.Name);
        body.SetActive(false);
        body.transform.position = target.Position;
        var trap = body.AddComponent<TrapObjectView>();
        trap.Blueprint = World.Blueprint<BlueprintTrap>(body.name, blueprint => blueprint.DisableDC = 1);
        World.Enter(trap);
        target.Part.Trap = trap;
        trap.TrappedObject = target.Part;
        return trap;
    }

    // Whoever tries this skill check brings the whole party there, whatever the roll.
    public void LeadsTo(Target check, float x, float z)
    {
        var point = new BlueprintReference(World.ArrivalAt("beyond " + check.Name, x, z));
        movers.Add(check.Name);
        check.Part.Set("m_TeleportOnSuccess", point).Set("m_TeleportOnFail", point);
    }

    // What this skill check sets off while it is being used, whatever the roll.
    public void SetsOff(Target check, Action deed, bool movesThePair)
    {
        if (movesThePair) movers.Add(check.Name);
        var deeds = ScriptableObject.CreateInstance<ActionsHolder>();
        var one = ScriptableObject.CreateInstance<Deed>();
        one.Does = deed;
        deeds.Actions.Actions = new GameAction[] { one };
        check.Part.Set("CheckPassedActions", deeds).Set("CheckFailedActions", deeds);
    }

    private sealed class Deed : GameAction
    {
        public Action Does;
        public override void RunAction() => Does();
        public override string GetCaption() => "a deed";
    }

    // Another mod's fault: right after the door has moved, or the chest has shown what is in it, it throws, and with "loses" it has also taken the order out of the rider's
    // hands without ending it. Only the first time.
    public void FailsDuringUse(Target target, bool loses)
    {
        faulty = target.Part;
        user = loses ? Rider : null;
        Harmony12.HarmonyInstance.Create("kmc.tests.fault").Patch(target.Part is StandardDoor ? typeof(StandardDoor).GetMethod("Open") : target.Part.GetType().GetMethod("OnInteract", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), null, new Harmony12.HarmonyMethod(typeof(Table).GetMethod(nameof(Fault), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
    }

    private static InteractionComponent faulty;
    private static UnitEntityData user;

    private static void Fault(InteractionComponent __instance)
    {
        if (!ReferenceEquals(__instance, faulty)) return;
        faulty = null;
        if (user != null) Loses(user);
        throw new InvalidOperationException(AFault);
    }

    public const string AFault = "a fault of another mod";

    // Another mod empties the unit's hands: the orders are gone without having ended.
    public static void Loses(UnitEntityData unit)
    {
        var slots = unit.Commands.Raw;
        for (var slot = 0; slot < slots.Length; slot++) slots[slot] = null;
    }

    // Exactly the fault of the other mod was reported, and nothing else. It may be reported again from now on.
    public void CheckFault()
    {
        Check(ErrorLog.Errors.Count == 1 && ErrorLog.Errors[0].Contains(AFault), "the game reported the fault, and nothing else went wrong");
        ErrorLog.Errors.Clear();
    }

    // A scene puts everybody there at once.
    public Action PartyGoesTo(float x, float z)
    {
        var point = World.ArrivalAt("where the party goes", x, z);
        return () => Game.Instance.Player.MoveCharacters(point);
    }

    // While this door is shut nobody can stand in it.
    public void Doorway(StandardDoor door, float width, float depth)
    {
        var cut = UnityStandIn.AddAsleep<NavmeshCut>(door.gameObject);
        cut.rectangleSize = new Vector2(depth, width);
        cut.height = 2;
        cut.Set("tr", cut.transform);
        door.DisableNavmeshCutWhenOpen = true;
    }

    // How far the ground reaches that sets off a trap.
    public const float TrapReach = 2f;

    private Target PlaceTrap(string name, float x, float z)
    {
        var ground = new GameObject(name + " ground");
        ground.SetActive(false);
        ground.transform.position = new Vector3(x, 0, z);
        ground.AddComponent<ScriptZoneCylinder>().Radius = TrapReach;
        var zone = ground.AddComponent<ScriptZone>();
        World.Enter(zone);
        var body = new GameObject(name);
        body.SetActive(false);
        body.transform.position = new Vector3(x, 0, z);
        var trap = body.AddComponent<TrapObjectView>();
        trap.Blueprint = World.Blueprint<BlueprintTrap>(name, blueprint => blueprint.DisableDC = 1);
        trap.ScriptZoneTrigger = zone;
        body.AddComponent<DisableTrapInteractionComponent>().Type = InteractionType.Approach;
        World.Enter(trap);
        return new Target(body) { Part = body.GetComponent<DisableTrapInteractionComponent>(), Effects = () => trap.TrapActive ? 0 : 1 };
    }

    private Target PlacePerson(string name, float x, float z)
    {
        var unit = World.Person(name, x, z, false);
        unit.Ensure<UnitPartInteractions>().AddInteraction(new Conversation(user => Use(user, name)));
        return new Target(unit.View.gameObject) { Unit = unit };
    }

    private Target PlaceCorpse(string name, float x, float z)
    {
        var unit = World.Person(name, x, z, false);
        unit.Inventory.Add(new ItemEntitySimple(World.Blueprint<BlueprintItem>("Coin")));
        unit.Descriptor.State.IsFinallyDead = true;
        return new Target(unit.View.gameObject) { Unit = unit };
    }

    private sealed class Conversation : IUnitInteraction
    {
        private readonly Action<UnitEntityData> begin;
        public Conversation(Action<UnitEntityData> begin) { this.begin = begin; }
        public float Distance => 2f;
        public bool IsApproach => false;
        public float ApproachCooldown => 0f;
        public bool MainPlayerPrefered => true;
        public bool IsAvailable(UnitEntityData initiator, UnitEntityData target) => true;
        public UnitCommand.ResultType Interact(UnitEntityData user, UnitEntityData target)
        {
            begin(user);
            return UnitCommand.ResultType.Success;
        }
    }

    // ---- What the player does ----
    // It reaches the game in the next frame, in the order given, where the game reads the mouse.

    internal static void Input(Action act) => Ground.Input.Enqueue(act);

    // A click on one portrait, or a frame drawn around several.
    public void Select(params UnitEntityData[] units) => Input(() =>
    {
        MouseOnWindow();
        World.Select(units);
    });

    // In a turn it matters where the mouse is: a walk follows the way the game shows, if it shows one.
    private void MouseOnWindow()
    {
        if (!TurnBased.Controllers.CombatController.IsInTurnBasedCombat() || Turn == null) return;
        Ground.MouseToWindow();
        Game.Instance.DefaultPointerController.Set("PointerOn", null);
        Turn.Set("m_HighlightedObject", null).Set("m_HighlightedUnit", null).Set("m_NeedNewPredictions", true);
    }

    // The player sees this one selected, and nobody else.
    public void CheckSelected(UnitEntityData unit) => Input(() =>
        Check(Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == unit, unit.UniqueId + " alone is selected"));

    // At this point of what the player does, the rider has exactly this left to do. The order itself, to ask later what became of it.
    public Func<UnitCommand> CheckWaits<T>() where T : UnitCommand
    {
        UnitCommand found = null;
        Input(() =>
        {
            Check(Orders(Rider).Count() == 1 && Orders(Rider).All(order => order is T && !order.IsStarted), "only the order waits");
            found = Orders(Rider).Single();
        });
        return () => found;
    }

    // Neither in a slot nor in the queue, and never carried out.
    public void CheckGone(Func<UnitCommand> order) => Input(() => Check(order() != null && !order().IsStarted && !Orders(Rider).Contains(order()), "the older order is gone"));

    // The mouse on the thing itself.
    public void Click(Target target)
    {
        if (TurnBased.Controllers.CombatController.IsInTurnBasedCombat())
        {
            // In a turn the game takes a click only on what the mouse has rested on, as long as nobody is busy.
            Hover(target);
            var predicted = Turn.ActionsStates.ApproachPoint;
            Check(Level(predicted - target.Position).magnitude < TrapReach + 1.5f, "the game shows the way to " + target.Name);
            Input(() => Check(!Turn.IgnoreClick(), "the game takes a click on " + target.Name + " now"));
        }
        Input(() => Check((target.Part != null
        ? new ClickMapObjectHandler().OnClick(target.Body, target.Position, 0) : new ClickUnitHandler().OnClick(target.Body, target.Position, 0)),
        "the game accepts the click on " + target.Name));
    }

    // Something the rider can do to one of their own from this many metres away.
    public AbilityData Teach(string name, float metres, UnitCommand.CommandType takes = UnitCommand.CommandType.Standard)
    {
        var blueprint = World.Blueprint<BlueprintAbility>(name, ability =>
        {
            ability.Type = AbilityType.Extraordinary;
            ability.ActionType = takes;
            ability.Range = AbilityRange.Custom;
            ability.CustomRange = new Feet(metres / 0.3048f);
            ability.CanTargetFriends = true;
            ability.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
        });
        // Empty hands: casting puts away what is in them.
        Rider.View.Set("HandsEquipment", new Kingmaker.View.Equipment.UnitViewHandsEquipment(Rider, null));
        return ((Ability)Rider.Descriptor.Abilities.AddFact(blueprint, null)).Data;
    }

    // The ability chosen, and the mouse on somebody.
    public void Cast(AbilityData ability, UnitEntityData on) => Input(() =>
        Check(new ClickWithSelectedAbilityHandler().Set("Ability", ability).OnClick(on.View.gameObject, on.Position, 0), "the game accepts " + ability.Blueprint.name + " on " + on.UniqueId));

    // How often the ability was used.
    public int Casts(AbilityData ability) => casts.Count(cast => cast == ability.Blueprint.name);
    private readonly List<string> casts = new List<string>();

    // The mouse on something the game may refuse.
    public void TryClick(Target target) => Input(() =>
    {
        if (target.Part != null) new ClickMapObjectHandler().OnClick(target.Body, target.Position, 0);
        else new ClickUnitHandler().OnClick(target.Body, target.Position, 0);
    });

    // The mouse on the icon the game shows above a map object.
    public void ClickIcon(Target target) => Input(() => new GameObject("icon").AddComponent<InteractiveObjectOvertipController>().Set("m_InteractionComponent", target.Part).Call("OnClick"));

    // The gamepad's confirm button with the target chosen.
    public void PressPad(Target target)
    {
        TakePad();
        Input(() => Uninitialized<InGameInputLayer>().Set("m_ChoosenInteractableObject", target.Body).OnInteract());
    }

    // The gamepad on the label the game shows above a map object.
    public void PressPadLabel(Target target)
    {
        TakePad();
        Input(() => Uninitialized<EntityOvertipVM>().Interact(target.Part));
    }

    public void PressLabelOrPad(Target target)
    {
        if (target.Part != null) PressPadLabel(target);
        else PressPad(target);
    }

    // The gamepad's stick, held in one direction and let go.
    public void HoldStick(float x, float z, double seconds, Action halfway = null, Action atTheEnd = null, int thenFrames = 2)
    {
        TakePad();
        var stick = Uninitialized<InGameInputLayer>().Set("m_InteractableObjects", new List<GameObject>());
        for (var time = 0d; time < seconds; time += GameWorld.FrameSeconds)
        {
            if (halfway != null && time >= seconds / 2)
            {
                halfway();
                halfway = null;
            }
            Push(stick, new Vector2(x, z).normalized);
        }
        if (atTheEnd != null) atTheEnd();
        Push(stick, Vector2.zero);
        Frames(thenFrames);
    }

    // How often the game's own stick code threw, because the unit could not follow at once.
    public int Stumbles { get; private set; }

    private void Push(InGameInputLayer stick, Vector2 direction)
    {
        Input(() =>
        {
            try { stick.Set("m_MoveVector", direction).Call("UpdateMovement"); }
            // The game stumbles when the unit does not take the stick's command at once: it is queued, or somebody refused it. It asks again on the next frame.
            catch (System.Reflection.TargetInvocationException error) when (error.InnerException is NullReferenceException && Walker.Commands.MoveContiniously == null) { Stumbles++; }
        });
        Frames(1);
    }

    // The game asks once at its start whether a pad is there, and then loads another window scene, with another keeper of who is selected; the mouse's is not in it.
    public void TakePad()
    {
        if (Game.Instance.IsControllerGamepad) return;
        var selected = Game.Instance.UI.SelectionManager.SelectedUnits.ToArray();
        Game.Instance.Set("m_ControllerMode", Game.ControllerModeType.Gamepad);
        Only(Uninitialized<RewiredCursorController>());
        // The pad's cursor is not drawn.
        foreach (var drawn in new[] { "SetCursor", "SetOutOfRangeState", "SetAbility", "SetText" })
            Harmony12.HarmonyInstance.Create("kmc.tests.pad").Patch(typeof(RewiredCursorController).GetMethod(drawn), new Harmony12.HarmonyMethod(typeof(Table).GetMethod(nameof(NotDrawn), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
        Only(Uninitialized<UnitSelectionManager>()).Set("CurrentSelectUnit", new UniRx.ReactiveProperty<UnitEntityData>(Rider)).Set("m_GroupedUnits", new List<UnitEntityData>()).Set("m_CombatGroupedUnits", new List<UnitEntityData>()).Set("m_DetachedUnits", new List<UnitEntityData>()).Set("m_UnitMarks", new List<Kingmaker.UI.Selection.CharacterUIDecal>());
        typeof(Kingmaker.UI.Selection.SelectionManager).GetProperty("Instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly).GetSetMethod(true).Invoke(null, new object[] { null });
        World.Select(selected);
    }

    private static bool NotDrawn() => false;

    private static T Uninitialized<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));

    private static T Only<T>(T instance)
    {
        Engine.Field(typeof(T), "Instance").SetValue(null, instance);
        return instance;
    }

    // A click on the ground, for everyone selected.
    public void Walk(float x, float z) => Input(() => new ClickGroundHandler().OnClick(null, new Vector3(x, 0, z), 0, false, false));

    // A right click on the local map. It orders the walk itself, also while somebody is on the way: the game's rule that a unit with an
    // order takes no click (TurnController.IgnoreClick) is only asked for the mouse in the world.
    public void WalkByMap(float x, float z) => Input(() =>
    {
        MouseOnWindow();
        ClickGroundHandler.MoveSelectedUnitsToPoint(new Vector3(x, 0, z));
    });

    // The same, but the game's click ends in a fault right after it has given the order: showing where the walk goes fails.
    public void WalkByMapWithAFault(float x, float z, bool again = false) => Input(() =>
    {
        MouseOnWindow();
        Ground.SearchFails = true;
        try { ClickGroundHandler.MoveSelectedUnitsToPoint(new Vector3(x, 0, z)); Check(false, "the click ends in a fault"); }
        catch (InvalidOperationException error) when (error.Message == AFault) { }
        finally { Ground.SearchFails = false; }
        if (again) ClickGroundHandler.MoveSelectedUnitsToPoint(new Vector3(x, 0, z));
    });

    // The mouse on open ground in a turn: the game shows the way there first, and takes the click only if it would. Says whether it did.
    public Func<bool> ClickGround(float x, float z)
    {
        var taken = false;
        Ground.OverWindow = false;
        Game.Instance.DefaultPointerController.Set("PointerOn", null).Set("WorldPosition", new Vector3(x, 0, z));
        Turn.Set("m_HighlightedObject", null).Set("m_HighlightedUnit", null).Set("m_NeedNewPredictions", true);
        Frames(3);
        Input(() =>
        {
            if (Turn.IgnoreClick()) return;
            taken = true;
            new ClickGroundHandler().OnClick(null, new Vector3(x, 0, z), 0, false, false);
        });
        return () => taken;
    }

    // A click on an enemy.
    public void Attack(UnitEntityData enemy) => Input(() => new ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0));

    // Somebody walks there on their own; the player did not order it.
    public void Send(UnitEntityData unit, float x, float z) => unit.Commands.Run(new UnitMoveTo(new Vector3(x, 0, z), 0.3f));

    // For a while the rider can walk but not do anything.
    public void RiderCannotAct(bool sick)
    {
        if (sick) Rider.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.Nauseated);
        else Rider.Descriptor.State.RemoveCondition(Kingmaker.UnitLogic.UnitCondition.Nauseated);
    }

    // The mount does something else, on the spot, until it is told to be done. Nobody of the party ordered it.
    public Occupation Occupy() => Occupy(Mount, UnitCommand.CommandType.Free);

    public Occupation Occupy(UnitEntityData unit, UnitCommand.CommandType type)
    {
        var occupation = new Occupation(type);
        unit.Commands.Run(occupation);
        Frames(2);
        Check(occupation.IsStarted && !occupation.IsFinished, unit.UniqueId + " is busy");
        return occupation;
    }

    public sealed class Occupation : UnitCommand
    {
        private bool over;
        public Occupation(CommandType type) : base(type) { }
        public override bool IsInterruptible => false;
        protected override void TriggerAnimation() { }
        protected override ResultType OnAction() => ResultType.None;
        protected override void OnTick()
        {
            base.OnTick();
            if (over) ForceFinish(ResultType.Success);
        }
        // One that never began gets no tick of its own: the game takes it away as soon as it is finished.
        public void Over()
        {
            over = true;
            if (!IsStarted) ForceFinish(ResultType.Success);
        }
    }

    // A click on the ground, and time to get there.
    public void WalkAndArrive(float x, float z)
    {
        Walk(x, z);
        Frames(2);
        Until(() => DistanceTo(x, z) < 0.6f && Idle, 15, "the pair arrives at " + x + ", " + z);
    }

    // Somebody is suddenly elsewhere, at this point of what the player does.
    public void Moves(UnitEntityData unit, float x, float z) => Input(() => unit.Position = unit.View.transform.position = new Vector3(x, 0, z));

    // An order that is not given with the mouse, at this point of what the player does.
    public void Gives(UnitEntityData unit, UnitCommand order) => Input(() => unit.Commands.Run(order));

    // A cutscene's order to the rider.
    public void OrderFromAScene(Target target)
    {
        var order = target.Part != null ? (UnitCommand)new UnitInteractWithObject(target.Part) : target.Unit.IsDeadAndHasLoot ? new UnitLootUnit(target.Unit) : (UnitCommand)new UnitInteractWithUnit(target.Unit);
        Rider.Commands.Run(order.Set("Cutscene", true));
    }

    public void Pause(bool paused)
    {
        Game.Instance.IsPaused = paused;
        Check(Game.Instance.IsPaused == paused, "the game is " + (paused ? "paused" : "running"));
    }

    // The Stop button.
    public void Stop() => Input(() => Game.Instance.UI.SelectionManager.Stop());

    // The Hold button.
    public void Hold() => Input(() => Game.Instance.UI.SelectionManager.Hold());

    // ---- Time ----

    // Looked at after every frame.
    public Action Watch = () => { };

    public void Frames(int count) { for (var frame = 0; frame < count; frame++) NextFrame(); }

    // The same as an input, so many seconds from now, while something else goes on.
    public void Later(double seconds, Action act)
    {
        if (seconds <= 0) Input(act);
        else later.Add(new KeyValuePair<int, Action>(frames + (int)Math.Ceiling(seconds / GameWorld.FrameSeconds), act));
    }
    private readonly List<KeyValuePair<int, Action>> later = new List<KeyValuePair<int, Action>>();
    private int frames;

    private void NextFrame()
    {
        frames++;
        foreach (var due in later.Where(due => due.Key <= frames).ToArray())
        {
            later.Remove(due);
            Input(due.Value);
        }
        Vector3 rider = Rider.Position, mount = Mount.Position;
        World.Frame();
        foreach (var unit in start.Keys.ToArray())
        {
            walked[unit] += Level(unit.Position - last[unit]).magnitude;
            last[unit] = unit.Position;
        }
        rode = Riding;
        still = Rider.Position == rider && Mount.Position == mount;
        Watch();
    }

    public void Seconds(double seconds) => Frames((int)Math.Ceiling(seconds / GameWorld.FrameSeconds));

    public void Until(Func<bool> reached, double seconds, string what)
    {
        for (var frame = 0; frame < seconds / GameWorld.FrameSeconds; frame++)
        {
            if (reached()) return;
            NextFrame();
        }
        Check(reached(), "not within " + seconds + " s: " + what);
    }

    public void UntilUsed(Target target, double seconds = 8) => Until(() => Uses(target) > 0, seconds, target.Name + " is used");

    // The walk to the target has begun and has not ended: what comes next meets a live order.
    public void OnTheWay(Target target)
    {
        var from = Distance(target);
        Until(() => Distance(target) < from - 1.5f, 3, "on the way to " + target.Name);
        Check(!Idle && Uses(target) == 0, "the order is still under way");
    }

    // ---- A fight in turns ----

    public TurnBased.Controllers.TurnController Turn => Game.Instance.TurnBasedCombatController.CurrentTurn;

    // Everybody acts in this order.
    public void Fight(params UnitEntityData[] order)
    {
        World.Fight(order);
        Check(Game.Instance.TurnBasedCombatController.SortedUnits.Where(order.Contains).SequenceEqual(order), "they act in the order given");
        foreach (var unit in order) Begins(unit);
        TurnOf(Rider);
    }

    public void FightInRealTime(params UnitEntityData[] fighters)
    {
        World.FightInRealTime(fighters);
        foreach (var unit in fighters) Begins(unit);
    }

    // The others end their turns until it is this one's.
    public void TurnOf(UnitEntityData unit)
    {
        for (var frame = 0; frame < 2000 && !(Turn != null && Turn.Unit == unit && (Turn.Status == TurnBased.Controllers.TurnController.TurnStatus.Preparing || Turn.Status == TurnBased.Controllers.TurnController.TurnStatus.Acting)); frame++)
        {
            Check(!Riding || Turn == null || Turn.Unit != Mount, "the mount has no turn of its own");
            if (Turn != null && Turn.Unit != unit && Turn.Status != TurnBased.Controllers.TurnController.TurnStatus.Ending) Turn.ForceToEnd();
            NextFrame();
        }
        Check(Turn != null && Turn.Unit == unit, "it is the turn of " + unit.UniqueId);
        foreach (var one in start.Keys.ToArray()) Begins(one);
    }

    private void Begins(UnitEntityData unit)
    {
        start[unit] = last[unit] = unit.Position;
        walked[unit] = 0;
    }

    // The mouse rests on the thing, and the game works out what a click would do.
    public void Hover(Target target)
    {
        // What the player did before, on a portrait for instance, comes first; it would take the mouse away again.
        if (Ground.Input.Count > 0) Frames(1);
        Ground.OverWindow = false;
        Game.Instance.DefaultPointerController.Set("PointerOn", target.Body);
        if (target.Part != null) Turn.Set("m_HighlightedObject", target.Body.GetComponent<MapObjectView>().Data);
        else Turn.Set("m_HighlightedUnit", target.Unit);
        Turn.Set("m_NeedNewPredictions", true);
        Frames(3);
    }

    private readonly Dictionary<UnitEntityData, Vector3> start = new Dictionary<UnitEntityData, Vector3>(), last = new Dictionary<UnitEntityData, Vector3>();
    private readonly Dictionary<UnitEntityData, float> walked = new Dictionary<UnitEntityData, float>();

    // How far a unit has walked since this turn began, every step of it, and how many seconds of movement that costs it.
    public float Came(UnitEntityData unit) => walked[unit];
    // How far it is from where it began.
    public float Away(UnitEntityData unit) => Level(unit.Position - start[unit]).magnitude;
    public float CostOf(float metres) => metres / (Walker.Blueprint.Speed.Meters / 3);

    // What a unit has spent of its actions, in the seconds the game counts them in.
    public static float Standard(UnitEntityData unit) => unit.CombatState.Cooldown.StandardAction;
    public static float Walked(UnitEntityData unit) => unit.CombatState.Cooldown.MoveAction;

    // ---- What is seen ----

    // Walking up to a target whose order is over does not bring the order back.
    public void PassingDoesNothing(Target target)
    {
        var before = Uses(target);
        WalkAndArrive(target.Position.x - 1, target.Position.z + 1);
        Seconds(3);
        Check(Uses(target) == before, "standing beside " + target.Name + " later does not use it");
    }

    // The next order works as if nothing had been before it.
    public void NextOrderWorks()
    {
        var next = Place(Chest, Walker.Position.x - 8, Walker.Position.z - 3, "Next");
        Select(Rider);
        Click(next);
        UntilUsed(next);
        UsedOnce(next);
    }

    public int Uses(Target target) => Used.Count(use => use.EndsWith(":" + target.Name));
    public float Distance(Target target) => Level(Walker.Position - (target.Unit != null ? target.Follow() : target).Position).magnitude;
    public float DistanceTo(float x, float z) => Level(Walker.Position - new Vector3(x, 0, z)).magnitude;
    // No order, no way being searched, nobody walking.
    public bool Idle => !Orders(Rider).Any() && !Orders(Mount).Any() && Ground.Answers.Count == 0 && still;
    private bool still = true;
    public static IEnumerable<UnitCommand> Orders(UnitEntityData unit) => unit.Commands.Raw.Where(command => command != null && !command.IsFinished).Concat(unit.Commands.Queue);
    internal static Vector3 Level(Vector3 v) => new Vector3(v.x, 0, v.z);
    private static string Names(UnitEntityData unit) => string.Join(", ", Orders(unit).Select(order => order.GetType().Name + (order.IsStarted ? "*" : "")).ToArray());

    public string State() => "rider " + Rider.Position + " [" + Names(Rider) + "], mount " + Mount.Position + " [" + Names(Mount) +
        "], used [" + string.Join(", ", Used.ToArray()) + "], told [" + string.Join(" | ", Warnings.ToArray()) + "]";

    public void Check(bool holds, string expectation)
    {
        if (!holds) throw new CheckFailed("Expected: " + expectation + "\n    " + State());
    }

    public void NotUsed(Target target) => Check(Uses(target) == 0, target.Name + " is not used");

    // The rider used the target exactly once and nothing is left over.
    public void UsedOnce(Target target)
    {
        // Longer than anything the mod still has to settle afterwards.
        Seconds(3.5);
        Check(Used.Count(use => use == "Rider:" + target.Name) == 1 && Uses(target) == 1, target.Name + " is used exactly once, by the rider");
        Check(target.Effects == null || target.Effects() == 1, "it had its effect once");
        Check(unseated.Count == 0 && Riding == mounted, mounted ? "the rider stayed in the saddle" : "the rider is on foot");
        Check(Idle, "nothing is left to do");
    }

    private void Use(UnitEntityData user, string target)
    {
        Used.Add(user.UniqueId + ":" + target);
        // The game tells of a use after its effects, and one of them may just have moved everybody.
        if (user == Rider && mounted && !Riding && !(movers.Contains(target) && rode)) unseated.Add(target);
    }

    void IInteractionHandler.OnInteract(UnitEntityData user, InteractionComponent interaction) => Use(user, interaction.gameObject.name);
    void IInteractionHandler.OnInteractionRestricted(UnitEntityData user, InteractionComponent interaction) => Refused.Add(user.UniqueId + ":" + interaction.gameObject.name);
    void IRulebookHandler<RuleSkillCheck>.OnEventAboutToTrigger(RuleSkillCheck check) { }
    void IRulebookHandler<RuleSkillCheck>.OnEventDidTrigger(RuleSkillCheck check) => Rolls.Add(check.Initiator.UniqueId + ":" + check.StatType);
    void IRulebookHandler<RuleCastSpell>.OnEventAboutToTrigger(RuleCastSpell cast) { }
    void IRulebookHandler<RuleCastSpell>.OnEventDidTrigger(RuleCastSpell cast) => casts.Add(cast.Spell.Blueprint.name);
    void ILootInterractionHandler.HandleLootInterraction(UnitEntityData unit, EntityViewBase[] objects, LootContainerType containerType, Action closeCallback)
    {
        if (containerType == LootContainerType.Unit) Use(unit, objects[0].gameObject.name);
        else Opened.Add(unit.UniqueId + ":" + objects[0].gameObject.name);
    }
    void ILootInterractionHandler.HandleLootInterraction(UnitEntityData unit, ItemsCollection loot, string containerName) => Opened.Add(unit.UniqueId + ":" + OldChest);
    void ILootInterractionHandler.HandleZoneLootInterraction(AreaTransition areaTransition) { }
    void IWarningNotificationUIHandler.HandleWarning(WarningNotificationType warningType, bool addToLog) => Warnings.Add(warningType.ToString());
    void IWarningNotificationUIHandler.HandleWarning(string text, bool addToLog) => Warnings.Add(text);
}
