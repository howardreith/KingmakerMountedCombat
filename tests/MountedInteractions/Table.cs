using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Items;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI;
using Kingmaker.UI.MapObjectOvertip;
using Kingmaker.UI.Selection;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer;
using Kingmaker.UI._ConsoleUI.Models;
using Kingmaker.UI._ConsoleUI.Overtips;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Interaction;
using Kingmaker.UnitLogic.Parts;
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
    public Vector3 Position => Body.transform.position;
}

// One mounted pair in an empty area, what the player can do with it, and what the player and the world see of it.
// Scenarios use only this: nothing here names a class of the mod.
sealed class Table : IInteractionHandler, ILootInterractionHandler, IWarningNotificationUIHandler, IGlobalSubscriber, IGlobalRulebookHandler<RuleSkillCheck>
{
    public static string ModPath;
    private const string Mammoth = "e7aa96d15a45238438ae4cfb476f6bb9";
    public const string Horse = Mammoth;

    // Everything an order can have as its object. A person and a corpse are units, the others are map objects.
    public const string Chest = "Chest", Door = "Door", SkillCheck = "SkillCheck", Button = "Button", Trap = "Trap", Person = "Person", Corpse = "Corpse";

    public readonly GameWorld World = new GameWorld(ModPath);
    public readonly UnitEntityData Rider, Mount;
    // Who walks: the mount, or the rider when the scenario is played on foot.
    public readonly UnitEntityData Walker;
    // Every completed interaction, in order: "user:target".
    public readonly List<string> Used = new List<string>();
    public readonly List<string> Warnings = new List<string>();
    // Every order an object refused, and every skill check rolled: "user:object", "user:skill".
    public readonly List<string> Refused = new List<string>(), Rolls = new List<string>();

    public Table(bool mounted = true)
    {
        Rider = Companion("Rider", 0, 0);
        Mount = World.Animal("Mount", 1, 0, Mammoth);
        World.Join(Mount);
        if (mounted) World.Mount(Rider, Mount);
        Walker = mounted ? Mount : Rider;
        World.Select(Rider);
        EventBus.Subscribe(this);
        Frames(2);
    }

    // The table a case is played at; a case played on foot loses that addition to its name.
    public static Table For(ref string item)
    {
        var mounted = !item.EndsWith(ScenarioAttribute.OnFoot);
        if (!mounted) item = item.Substring(0, item.Length - ScenarioAttribute.OnFoot.Length);
        return new Table(mounted);
    }

    // ---- What the world offers ----

    // Another member of the party, on foot.
    public UnitEntityData Companion(string name, float x, float z)
    {
        var unit = World.Person(name, x, z, true);
        World.Join(unit);
        unit.Stats.SkillThievery.BaseValue = 20;
        return unit;
    }

    // From now on every way ends where it meets a wall across the whole area at this x.
    public void Wall(float x) => Ground.Way = (from, to) => (from.x < x) == (to.x < x) ? Ground.StraightLine(from, to) : new List<Vector3> { from, Vector3.Lerp(from, to, (x - from.x) / (to.x - from.x) - 0.05f) };

    public void NoWall() => Ground.Way = Ground.StraightLine;

    public Target Place(string kind, float x, float z, string name = null, Action<GameObject> lockedBy = null)
    {
        name = name ?? kind;
        switch (kind)
        {
            case Chest: return Thing<LootComponent>(name, x, z, chest =>
            {
                chest.LootContainerType = LootContainerType.Chest;
                if (lockedBy != null) lockedBy(chest.gameObject);
            });
            case SkillCheck: return Thing<InteractionSkillCheck>(name, x, z, check => check.Skill = StatType.SkillAthletics);
            case Button: return Thing<StandardButton>(name, x, z, button => { });
            case Door: return Thing<StandardDoor>(name, x, z, door =>
            {
                UnityStandIn.AddAsleep<Animator>(door.gameObject);
                door.ObstacleAnimation = new AnimationClip();
                if (lockedBy != null) lockedBy(door.gameObject);
            });
            case Trap: return PlaceTrap(name, x, z);
            case Person: return PlacePerson(name, x, z);
            case Corpse: return PlaceCorpse(name, x, z);
            default: throw new ArgumentException(kind);
        }
    }

    private Target Thing<T>(string name, float x, float z, Action<T> fill) where T : InteractionComponent
    {
        var part = World.Place<T>(name, x, z, component => { component.Type = InteractionType.Approach; component.ProximityRadius = 2f; fill(component); });
        return new Target { Name = name, Body = part.gameObject, Part = part };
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
        return new Target { Name = name, Body = body, Part = body.GetComponent<DisableTrapInteractionComponent>() };
    }

    private Target PlacePerson(string name, float x, float z)
    {
        var unit = World.Person(name, x, z, false);
        unit.Ensure<UnitPartInteractions>().AddInteraction(new Conversation(user => Used.Add(user.UniqueId + ":" + name)));
        return new Target { Name = name, Body = unit.View.gameObject, Unit = unit };
    }

    private Target PlaceCorpse(string name, float x, float z)
    {
        var unit = World.Person(name, x, z, false);
        unit.Inventory.Add(new ItemEntitySimple(World.Blueprint<BlueprintItem>("Coin")));
        unit.Descriptor.State.IsFinallyDead = true;
        return new Target { Name = name, Body = unit.View.gameObject, Unit = unit };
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

    // The mouse on the thing itself.
    public void Click(Target target)
    {
        var accepted = target.Part != null
            ? ClickMapObjectHandler.Interact(target.Body, new List<UnitEntityData>(Game.Instance.UI.SelectionManager.SelectedUnits))
            : new ClickUnitHandler().OnClick(target.Body, target.Position, 0);
        Check(accepted, "the game accepts the click on " + target.Name);
    }

    // The mouse on the icon the game shows above a map object.
    public void ClickIcon(Target target) => new GameObject("icon").AddComponent<InteractiveObjectOvertipController>().Set("m_InteractionComponent", target.Part).Call("OnClick");

    // The gamepad's confirm button with the target chosen.
    public void PressPad(Target target)
    {
        TakePad();
        Uninitialized<InGameInputLayer>().Set("m_ChoosenInteractableObject", target.Body).OnInteract();
    }

    // The gamepad on the label the game shows above a map object.
    public void PressPadLabel(Target target)
    {
        TakePad();
        Uninitialized<EntityOvertipVM>().Interact(target.Part);
    }

    public void PressLabelOrPad(Target target)
    {
        if (target.Part != null) PressPadLabel(target);
        else PressPad(target);
    }

    // The gamepad's stick, held in one direction and let go.
    public void HoldStick(float x, float z, double seconds)
    {
        TakePad();
        var stick = Uninitialized<InGameInputLayer>().Set("m_InteractableObjects", new List<GameObject>());
        for (var frame = 0; frame < seconds / GameWorld.FrameSeconds; frame++) Push(stick, new Vector2(x, z).normalized);
        Push(stick, Vector2.zero);
        Frames(2);
    }

    private void Push(InGameInputLayer stick, Vector2 direction)
    {
        stick.Set("m_MoveVector", direction).Call("UpdateMovement");
        World.Frame();
    }

    private void TakePad()
    {
        if (Game.Instance.IsControllerGamepad) return;
        Game.Instance.Set("m_ControllerMode", Game.ControllerModeType.Gamepad);
        Only(Uninitialized<RewiredCursorController>());
        Only(Uninitialized<UnitSelectionManager>()).Set("CurrentSelectUnit", new UniRx.ReactiveProperty<UnitEntityData>(Rider)).Set("m_GroupedUnits", new List<UnitEntityData>());
    }

    private static T Uninitialized<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));

    private static T Only<T>(T instance)
    {
        Engine.Field(typeof(T), "Instance").SetValue(null, instance);
        return instance;
    }

    // A click on the ground, for everyone selected.
    public void Walk(float x, float z) => new ClickGroundHandler().OnClick(null, new Vector3(x, 0, z), 0, false, false);

    // Somebody walks there on their own.
    public void Send(UnitEntityData unit, float x, float z) => unit.Commands.Run(new UnitMoveTo(new Vector3(x, 0, z), 0.3f));

    // A click on the ground, and time to get there.
    public void WalkAndArrive(float x, float z)
    {
        Walk(x, z);
        Until(() => DistanceTo(x, z) < 0.6f && Idle, 15, "the pair arrives at " + x + ", " + z);
    }

    // A cutscene's order to the rider.
    public void OrderFromAScene(Target target)
    {
        var order = target.Part != null ? (UnitCommand)new UnitInteractWithObject(target.Part) : target.Unit.IsDeadAndHasLoot ? new UnitLootUnit(target.Unit) : (UnitCommand)new UnitInteractWithUnit(target.Unit);
        Rider.Commands.Run(order.Set("Cutscene", true));
    }

    public void Pause(bool paused) => Game.Instance.IsPaused = paused;

    // The Stop button.
    public void Stop() => Game.Instance.UI.SelectionManager.Stop();

    // ---- Time ----

    public void Frames(int count) { for (var frame = 0; frame < count; frame++) World.Frame(); }

    public void Seconds(double seconds) => Frames((int)Math.Ceiling(seconds / GameWorld.FrameSeconds));

    public void Until(Func<bool> reached, double seconds, string what)
    {
        for (var frame = 0; frame < seconds / GameWorld.FrameSeconds; frame++)
        {
            if (reached()) return;
            World.Frame();
        }
        Check(reached(), "not within " + seconds + " s: " + what);
    }

    public void UntilUsed(Target target, double seconds = 8) => Until(() => Uses(target) > 0, seconds, target.Name + " is used");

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
        Click(next);
        UntilUsed(next);
        UsedOnce(next);
    }

    public int Uses(Target target) => Used.Count(use => use.EndsWith(":" + target.Name));
    public float Distance(Target target) => Level(Walker.Position - target.Position).magnitude;
    public float DistanceTo(float x, float z) => Level(Walker.Position - new Vector3(x, 0, z)).magnitude;
    public bool Idle => !Orders(Rider).Any() && !Orders(Mount).Any();
    public static IEnumerable<UnitCommand> Orders(UnitEntityData unit) => unit.Commands.Raw.Where(command => command != null && !command.IsFinished).Concat(unit.Commands.Queue);
    private static Vector3 Level(Vector3 v) => new Vector3(v.x, 0, v.z);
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
        Seconds(2);
        Check(Used.Count(use => use == "Rider:" + target.Name) == 1 && Uses(target) == 1, target.Name + " is used exactly once, by the rider");
        Check(Idle, "nothing is left to do");
    }

    void IInteractionHandler.OnInteract(UnitEntityData user, InteractionComponent interaction) => Used.Add(user.UniqueId + ":" + interaction.gameObject.name);
    void IInteractionHandler.OnInteractionRestricted(UnitEntityData user, InteractionComponent interaction) => Refused.Add(user.UniqueId + ":" + interaction.gameObject.name);
    void IRulebookHandler<RuleSkillCheck>.OnEventAboutToTrigger(RuleSkillCheck check) { }
    void IRulebookHandler<RuleSkillCheck>.OnEventDidTrigger(RuleSkillCheck check) => Rolls.Add(check.Initiator.UniqueId + ":" + check.StatType);
    void ILootInterractionHandler.HandleLootInterraction(UnitEntityData unit, EntityViewBase[] objects, LootContainerType containerType, Action closeCallback)
    {
        if (containerType == LootContainerType.Unit) Used.Add(unit.UniqueId + ":" + objects[0].gameObject.name);
    }
    void ILootInterractionHandler.HandleLootInterraction(UnitEntityData unit, ItemsCollection loot, string containerName) { }
    void ILootInterractionHandler.HandleZoneLootInterraction(AreaTransition areaTransition) { }
    void IWarningNotificationUIHandler.HandleWarning(WarningNotificationType warningType, bool addToLog) => Warnings.Add(warningType.ToString());
    void IWarningNotificationUIHandler.HandleWarning(string text, bool addToLog) => Warnings.Add(text);
}
