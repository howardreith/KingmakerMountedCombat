using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.DirectSerialization;
using Kingmaker.Blueprints.GameDifficulties;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem;
using Kingmaker.Formations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.Controllers.Rest;
using Kingmaker.PubSubSystem;
using Kingmaker.TurnBasedMode;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UI.Selection;
using Kingmaker.UI.SettingsUI;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Kingmaker.Visual.CharacterSystem;
using Pathfinding;
using UnityEngine;
using UnityModManagerNet;

// Access to the engine's private state, by name.
static class Engine
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static FieldInfo Field(Type type, string name)
    {
        for (var owner = type; owner != null; owner = owner.BaseType)
        {
            var field = owner.GetField(name, Declared) ?? owner.GetField("<" + name + ">k__BackingField", Declared);
            if (field != null) return field;
        }
        throw new MissingFieldException(type.FullName, name);
    }

    public static T Set<T>(this T target, string name, object value) where T : class
    {
        Field(target.GetType(), name).SetValue(target, value);
        return target;
    }

    public static object Get(this object target, string name)
    {
        for (var type = target.GetType(); type != null; type = type.BaseType)
        {
            var property = type.GetProperty(name, Declared);
            if (property != null) return property.GetValue(target, null);
        }
        return Field(target.GetType(), name).GetValue(target);
    }

    public static object Call(this object target, string name, params object[] arguments)
    {
        for (var type = target as Type ?? target.GetType(); type != null; type = type.BaseType)
            foreach (var method in type.GetMethods(Declared))
                if (method.Name == name && Accepts(method, arguments)) return method.Invoke(target is Type ? null : target, arguments);
        throw new MissingMethodException(target + "." + name);
    }

    private static bool Accepts(MethodInfo method, object[] arguments)
    {
        var parameters = method.GetParameters();
        return parameters.Length == arguments.Length && parameters.Select((parameter, index) => arguments[index] == null
            ? !parameter.ParameterType.IsValueType || Nullable.GetUnderlyingType(parameter.ParameterType) != null : parameter.ParameterType.IsInstanceOfType(arguments[index])).All(accepted => accepted);
    }
}

// Pathfinding needs a scene's navigation mesh. In its place the scenario's ground answers: a straight line, unless the scenario
// says otherwise. As in the game, the answer arrives on a later frame.
static class Ground
{
    public static readonly List<Action> Answers = new List<Action>();
    // Where a straight line from one point to another is stopped, as a share of it; null where it is free.
    public static Func<Vector3, Vector3, float?> Barrier = (from, to) => null;
    // A place the way may lead by when the straight one is not free.
    public static Vector3? Around;
    // How often a way was searched and there was none.
    public static int Blocked;
    // Where one can stand, and what one can see past.
    public static Func<Vector3, bool> Open = place => true;
    public static Func<Vector3, Vector3, bool> Hidden = (eye, thing) => false;
    // Things with a body of their own that hides them from whoever does not say what they are looking for: a door in its frame.
    public static readonly List<Transform> Bodies = new List<Transform>();

    // From one point to another, first and last point included. A way that ends short is a blocked one.
    private static List<Vector3> Way(Vector3 from, Vector3 to)
    {
        var stop = Barrier(from, to);
        if (stop == null) return new List<Vector3> { from, to };
        if (Around != null && Barrier(from, Around.Value) == null && Barrier(Around.Value, to) == null) return new List<Vector3> { from, Around.Value, to };
        Blocked++;
        return new List<Vector3> { from, Vector3.Lerp(from, to, stop.Value) };
    }

    public static void Install()
    {
        var harmony = HarmonyInstance.Create("kmc.tests.ground");
        Replace(harmony, typeof(Seeker).GetMethod("StartPath", new[] { typeof(Vector3), typeof(Vector3), typeof(OnPathDelegate), typeof(int) }), nameof(Search));
        Replace(harmony, typeof(Seeker).GetMethod("StartPath", new[] { typeof(Path), typeof(OnPathDelegate), typeof(int) }), nameof(SearchByPath));
        Replace(harmony, typeof(Kingmaker.TurnBasedMode.Pathfinding.SeekerWithClearance).GetMethod("StartPathWithClerance"), nameof(SearchInATurn));
        Replace(harmony, typeof(ObstacleAnalyzer).GetMethod("AddNavmeshObstacles"), nameof(NoObstacles));
        Replace(harmony, typeof(ObstacleAnalyzer).GetMethod("GetNearestNode", new[] { typeof(Vector3) }), nameof(EverywhereWalkable));
        Replace(harmony, typeof(AstarPath).GetMethod("GetNearest", new[] { typeof(Vector3), typeof(NNConstraint), typeof(GraphNode) }), nameof(NearestWalkable));
        Replace(harmony, typeof(TurnBased.Controllers.TurnController).GetMethod("InvokeCursorUpdate", BindingFlags.Instance | BindingFlags.NonPublic), nameof(Nothing));
        Replace(harmony, typeof(PathVisualizer).GetMethod("CalculatePathForCommand"), nameof(MeasureWay));
        Replace(harmony, typeof(PointerController).GetProperty("InGui").GetGetMethod(), nameof(IsOverWindow));
        // Weapons are held without being shown or drawn.
        foreach (var showing in new[] { "HandleAttackCommandRun", "HandleAttackCommandEnd", "HandleEquipmentSlotUpdated" }) Replace(harmony, typeof(UnitEntityView).GetMethod(showing), nameof(Nothing));
        foreach (var drawing in new[] { "UpdateVisualPath", "UpdateActionStatesFromPath", "ClearPath", "CommitRealPath" }) Replace(harmony, typeof(PathVisualizer).GetMethod(drawing), nameof(Nothing));
        Replace(harmony, typeof(TurnBased.Controllers.CombatController).GetMethod("UpdateNavigationGridTags", BindingFlags.Instance | BindingFlags.NonPublic), nameof(Nothing));
        Replace(harmony, typeof(AstarPath).GetMethod("UpdateGraphs", new[] { typeof(GraphUpdateObject) }), nameof(Nothing));
        Replace(harmony, typeof(FreePlaceSelector).GetMethod("UpdateNavmeshArea", BindingFlags.Static | BindingFlags.NonPublic), nameof(Nothing));
        Replace(harmony, typeof(ObstacleAnalyzer).GetMethod("TraceAlongNavmesh"), nameof(ToTheBarrier));
        Replace(harmony, typeof(ObstacleAnalyzer).GetMethod("TraceAlongNavmeshWithWallSlide"), nameof(ToTheBarrier));
        Replace(harmony, typeof(ObstacleAnalyzer).GetMethod("IsPointInsideNavMesh"), nameof(IsOpen));
        Replace(harmony, typeof(Kingmaker.Visual.FogOfWar.LineOfSightGeometry).GetMethod("HasObstacle", new[] { typeof(Vector3), typeof(Vector3), typeof(int) }), nameof(IsHidden));
        Replace(harmony, typeof(PointerController).GetMethod("Tick"), nameof(PlayerActs));
    }

    private static void Replace(HarmonyInstance harmony, MethodBase native, string stand)
    {
        if (native == null) throw new MissingMethodException(stand);
        harmony.Patch(native, new HarmonyMethod(typeof(Ground).GetMethod(stand, BindingFlags.Static | BindingFlags.NonPublic)));
    }

    // Another mod's fault in the search for a way.
    public static bool SearchFails;

    private static bool Search(Vector3 start, Vector3 end, OnPathDelegate callback, ref Path __result)
    {
        if (SearchFails) throw new InvalidOperationException(Table.AFault);
        var path = new ForcedPath(Way(start, end));
        __result = path;
        Answers.Add(() => callback(path));
        return false;
    }

    private static bool SearchByPath(Path p, OnPathDelegate callback, ref Path __result)
    {
        var search = p as ABPath;
        if (search == null) throw new NotSupportedException("No ground for " + p);
        if (SearchFails) throw new InvalidOperationException(Table.AFault);
        // Who asks with a path of their own waits for that very path, which stays claimed until it is delivered.
        search.Claim(Answers);
        search.vectorPath = Way(search.originalStartPoint, search.originalEndPoint);
        __result = search;
        search.Set("pathCompleteState", PathCompleteState.Complete);
        Answers.Add(() => { callback(search); search.Release(Answers, true); });
        return false;
    }

    private static bool SearchInATurn(Vector3 start, Vector3 end, OnPathDelegate callback, ref Path __result) => Search(start, end, callback, ref __result);

    private static bool NoObstacles() => false;

    private static bool Nothing() => false;

    // The mouse is over a window: a portrait, a button, the local map. There the game shows no way (PathVisualizer.Update) and previews nothing.
    public static bool OverWindow;

    private static bool IsOverWindow(ref bool __result)
    {
        __result = OverWindow;
        return false;
    }

    public static void MouseToWindow()
    {
        OverWindow = true;
        PathVisualizer.Instance.Set("m_CurrentPath", null).Set("m_IsOutOfRange", false);
    }

    // The way the cursor shows, without drawing it: how long it is, and where it ends.
    private static bool MeasureWay(PathVisualizer __instance, ActionsState actionsState)
    {
        // A way runs on the ground, wherever the walker sits.
        var from = Game.Instance.TurnBasedCombatController.CurrentTurn.Unit.Position;
        var way = Way(new Vector3(from.x, 0, from.z), new Vector3(actionsState.ApproachPoint.x, 0, actionsState.ApproachPoint.z));
        var length = 0f;
        for (var next = 1; next < way.Count; next++)
        {
            var step = (way[next] - way[next - 1]).magnitude;
            var left = Kingmaker.Utility.GeometryUtils.MechanicsDistance(way[next - 1], actionsState.ApproachPoint) - Mathf.Max(0, actionsState.ApproachRadius - 0.05f);
            if (next == way.Count - 1 && step > Mathf.Max(0, left)) way[next] = Vector3.MoveTowards(way[next - 1], way[next], step = Mathf.Max(0, left));
            length += step;
        }
        var path = (Path)FormatterServices.GetUninitializedObject(typeof(ABPath));
        path.vectorPath = way;
        __instance.Set("m_CurrentPath", path).Set("m_TotalPathLength", length);
        return false;
    }

    private static bool ToTheBarrier(Vector3 start, Vector3 end, ref Vector3 __result)
    {
        __result = Vector3.Lerp(start, end, Barrier(start, end) ?? 1);
        return false;
    }

    private static bool IsOpen(Vector3 point, ref bool __result)
    {
        __result = Open(point);
        return false;
    }

    private static bool IsHidden(Vector3 from, Vector3 to, int ignoreBlockerId, ref bool __result)
    {
        __result = Hidden(from, to) || Bodies.Any(body => body != null && body.GetInstanceID() != ignoreBlockerId && new Vector2(body.position.x - to.x, body.position.z - to.z).magnitude < 0.5f);
        return false;
    }

    // What the player does with the mouse, the gamepad and the keyboard reaches the game here in the frame.
    public static readonly Queue<Action> Input = new Queue<Action>();
    public static Exception InputFailure;

    private static bool PlayerActs()
    {
        try { while (Input.Count > 0) Input.Dequeue()(); }
        catch (Exception error) { InputFailure = error; }
        return false;
    }

    // All open ground hangs together.
    private static readonly GraphNode OpenNode = Connected();

    private static GraphNode Connected()
    {
        var node = (GraphNode)FormatterServices.GetUninitializedObject(typeof(GridNode));
        node.Walkable = true;
        return node;
    }

    private static Vector3 Nearest(Vector3 place)
    {
        for (var radius = 0f; radius < 5; radius += 0.05f)
            for (var side = 0; side < 16; side++)
            {
                var candidate = place + Quaternion.AngleAxis(side * 22.5f, Vector3.up) * Vector3.forward * radius;
                if (Open(candidate)) return candidate;
            }
        throw new NotSupportedException("No open ground near " + place);
    }

    private static bool NearestWalkable(Vector3 position, ref NNInfo __result) => EverywhereWalkable(position, ref __result);

    private static bool EverywhereWalkable(Vector3 pos, ref NNInfo __result)
    {
        __result = new NNInfo { clampedPosition = Nearest(pos), node = OpenNode };
        return false;
    }
}

// The errors the game reports about itself; a scenario that causes one fails.
sealed class ErrorLog : UberLogger.ILogger
{
    public static readonly List<string> Errors = new List<string>();

    public static void Install()
    {
        // The logger's own stack reader cannot name the frames of a patched method.
        var reader = typeof(UberLogger.Logger).GetMethod("GetCallstack", BindingFlags.Static | BindingFlags.NonPublic);
        HarmonyInstance.Create("kmc.tests.log").Patch(reader, new HarmonyMethod(typeof(ErrorLog).GetMethod(nameof(NoCallstack), BindingFlags.Static | BindingFlags.NonPublic)));
        UberLogger.Logger.AddLogger(new ErrorLog(), false);
        // What the mod catches and reports goes to the mod manager's log.
        var reports = typeof(UnityModManager.ModEntry.ModLogger);
        Listen(reports.GetMethod("Log", new[] { typeof(string) }), nameof(ModLine));
        Listen(reports.GetMethod("Error"), nameof(ModError));
        Listen(reports.GetMethod("Critical"), nameof(ModError));
        Listen(reports.GetMethod("LogException", new[] { typeof(string), typeof(Exception) }), nameof(ModException));
        AppDomain.CurrentDomain.FirstChanceException += (sender, thrown) => LastThrown = !(thrown.Exception is NullReferenceException) ? LastThrown : thrown.Exception.GetType().Name + "\n" + new System.Diagnostics.StackTrace(1);
    }

    // The game logs what it catches without saying where it was thrown.
    public static string LastThrown = "";

    private static void Listen(MethodBase report, string listener) =>
        HarmonyInstance.Create("kmc.tests.modlog").Patch(report, new HarmonyMethod(typeof(ErrorLog).GetMethod(listener, BindingFlags.Static | BindingFlags.NonPublic)));

    // What the mod writes down for whoever reads the log.
    public static readonly List<string> Lines = new List<string>();
    private static void ModLine(string str) => Lines.Add(str);
    private static void ModError(string str) => Errors.Add("the mod: " + str);
    private static void ModException(string key, Exception e) => Errors.Add("the mod: " + key + ": " + e);

    private static bool NoCallstack(ref List<UberLogger.LogStackFrame> callstack, ref bool __result)
    {
        __result = true;
        callstack = new List<UberLogger.LogStackFrame>();
        return false;
    }

    void UberLogger.ILogger.Log(UberLogger.LogInfo entry)
    {
        if (entry.Severity == UberLogger.LogSeverity.Error) Errors.Add(entry.Message + "\n" + new System.Diagnostics.StackTrace(4) + "last thrown: " + LastThrown);
    }

    void UberLogger.ILogger.Destroy() { }
}

// The installed game with the mod loaded through its own entry point, and one empty area. Its clock, unit movement and command
// controllers are the game's and tick in the game's order.
sealed class GameWorld
{
    public const float FrameSeconds = 0.05f;

    private readonly Dictionary<string, BlueprintScriptableObject> library = new Dictionary<string, BlueprintScriptableObject>();
    private readonly BlueprintRoot root;
    private readonly UnityModManager.ModEntry mod;
    private readonly Assembly modAssembly;
    private readonly GameMode mode;
    private readonly SceneEntitiesState scene;
    private readonly BlueprintFaction townsfolk, bandits;
    private readonly ClickPointerManager markers;
    private readonly Kingmaker.Controllers.Combat.UnitCombatPrepareController prepare;

    public static Game Game => Game.Instance;

    public GameWorld(string modPath)
    {
        ErrorLog.Install();
        Ground.Install();
        root = Blueprint<BlueprintRoot>("root");
        FillAssets(root, 0);
        var resources = ScriptableObject.CreateInstance<LibraryScriptableObject>().Set("BlueprintsByAssetId", library).Set("m_Root", new BlueprintReference(root));
        Engine.Field(typeof(ResourcesLibrary), "s_LibraryObject").SetValue(null, resources);

        modAssembly = Assembly.LoadFrom(modPath);
        mod = LoadMod(modPath);

        root.Set("PlayerFaction", Blueprint<BlueprintFaction>("player-faction", faction => faction.IsDirectlyControllable = true));
        townsfolk = Blueprint<BlueprintFaction>("townsfolk", faction => faction.Peaceful = true);
        bandits = Blueprint<BlueprintFaction>("bandits", faction => faction.AttackFactions = new[] { root.PlayerFaction });
        var area = Blueprint<BlueprintArea>("area");
        Game.Get("m_SceneLoader").Set("CurrentlyLoadedArea", area).Set("DynamicRoot", new GameObject("dynamic").transform);
        Game.State.LoadedAreaState = new AreaPersistentState(area);
        scene = Game.State.LoadedAreaState.MainState;
        Game.Player.Set("GameId", "test-campaign");
        // In the first seconds of a minute the game takes everybody for a surprise attacker.
        Game.Player.GameTime = new TimeSpan(10, 0, 20);

        var graphs = new AstarData().Set("graphs", new NavGraph[] { new RecastGraph(), new GridGraph() });
        AstarPath.active = ((AstarPath)FormatterServices.GetUninitializedObject(typeof(AstarPath))).Set("astarData", graphs);
        new GameObject("selection").AddComponent<SelectionManager>();
        root.DifficultyList = Blueprint<BlueprintDifficultyList>("difficulties", list =>
            list.StatsAdjustmentPresets = new[] { new BlueprintDifficultyList.StatsAdjustmentPreset { Preset = Game.Player.Difficulty.StatsAdjustmentsType } });
        // Side by side, two metres apart.
        Game.Player.SelectedFormation = Blueprint<BlueprintPartyFormation>("formation", formation => formation.Positions = Enumerable.Range(0, 8).Select(place => new Vector2(place * 2f, 0)).ToArray());
        root.UITutorials = Blueprint<BlueprintUITutorials>("tutorials");
        FillAssets(root.UITutorials, 0);
        var sounds = ScriptableObject.CreateInstance<UISoundManager>();
        sounds.Sounds.Add(new UISoundManager.UISound { Type = UISoundType.ButtonClick });
        sounds.Sounds.Add(new UISoundManager.UISound { Type = UISoundType.AddPoint });
        Game.UI.Common = UnityStandIn.AddAsleep<UICommon>(new GameObject("interface")).Set("UISound", sounds);
        var camera = UnityStandIn.AddAsleep<CameraRig>(new GameObject("camera"));
        camera.Right = Vector3.right;
        camera.Up = Vector3.forward;
        camera.Set("Camera", UnityStandIn.AddAsleep<Camera>(camera.gameObject));
        Game.UI.SetCameraRig(camera);
        Engine.Field(typeof(PathVisualizer), "Instance").SetValue(null, UnityStandIn.AddAsleep<PathVisualizer>(new GameObject("paths")));
        markers = new GameObject("markers").AddComponent<ClickPointerManager>();
        markers.PreviewArrow = new GameObject("arrow");

        // GameModesFactory's order for the controllers an interaction needs. The pointer's input is the scenario's.
        var hands = new UnitHandEquipmentController();
        prepare = new Kingmaker.Controllers.Combat.UnitCombatPrepareController();
        var zones = Hidden("Kingmaker.Controllers.MapObjects.ScriptZoneController");
        mode = new GameMode(GameModeType.Default, new IController[] { Game.TimeController, new PointerController(), Hidden("TurnBased.Controllers.TurnBasedCommandCancelController"), Game.TurnBasedCombatController,
            new UnitMoveController(), new Kingmaker.Controllers.Combat.UnitCombatJoinController(), prepare, new Kingmaker.Controllers.Combat.UnitCombatCooldownsController(),
            new Kingmaker.Controllers.Combat.UnitCombatEngagementController(), new UnitActionController(), Game.GroupCommands, hands, zones });
        ((Stack<GameMode>)Game.Get("m_GameModes")).Push(mode);
        Game.Set("HandsEquipmentController", hands);
        Game.Set("CameraController", new CameraController()).Set("ClickEventsController", Game.DefaultPointerController);
        mode.OnActivate();
    }

    private static IController Hidden(string controller) => (IController)Activator.CreateInstance(typeof(Game).Assembly.GetType(controller, true), true);

    private UnityModManager.ModEntry LoadMod(string modPath)
    {
        var info = new UnityModManager.ModInfo { Id = "KingmakerMountedCombat", Version = "0" };
        var entry = (UnityModManager.ModEntry)Activator.CreateInstance(typeof(UnityModManager.ModEntry), info, System.IO.Path.GetDirectoryName(modPath) + "\\");
        var load = modAssembly.GetType("KingmakerMountedCombat.Main", true).GetMethod("Load");
        if (!(bool)load.Invoke(null, new object[] { entry }) || !entry.OnToggle(entry, true)) throw new InvalidOperationException("The mod did not load.");
        return entry;
    }

    public T Blueprint<T>(string id, Action<T> fill = null) where T : BlueprintScriptableObject
    {
        var blueprint = ScriptableObject.CreateInstance<T>();
        blueprint.name = id;
        blueprint.AssetGuid = id;
        library[id] = blueprint;
        if (fill != null) fill(blueprint);
        return blueprint;
    }

    // A shield of the heavy kind, worn in the other hand.
    public void Shield(UnitEntityData unit)
    {
        var type = Blueprint<Kingmaker.Blueprints.Items.Armors.BlueprintShieldType>("heavy-shield", shield => shield.Set("m_ArmorBonus", 2).Set("m_MaxDexterityBonus", 99).Set("m_ProficiencyGroup", Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.HeavyShield));
        var armor = Blueprint<Kingmaker.Blueprints.Items.Armors.BlueprintItemArmor>("heavy-shield-armor", shield => shield.Set("m_Type", type));
        var item = Blueprint<Kingmaker.Blueprints.Items.Shields.BlueprintItemShield>("heavy-shield-item", shield => shield.Set("m_ArmorComponent", armor));
        unit.Descriptor.Proficiencies.Add(Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.HeavyShield);
        unit.Body.SecondaryHand.InsertItem(new Kingmaker.Items.ItemEntityShield(item));
    }

    // A shipped blueprint: it has a name beside its id, and stands in the library's list of all blueprints.
    public T Shipped<T>(string id, string name, Action<T> fill = null) where T : BlueprintScriptableObject
    {
        var blueprint = Blueprint(id, fill);
        blueprint.name = name;
        ResourcesLibrary.LibraryObject.GetAllBlueprints().Add(blueprint);
        return blueprint;
    }

    public T Find<T>(string id) where T : BlueprintScriptableObject => library.ContainsKey(id) ? library[id] as T : null;

    public BlueprintFaction PlayerFaction => root.PlayerFaction;

    // One of the mod's services.
    public object Service(string name) => Engine.Field(modAssembly.GetType("KingmakerMountedCombat.Main", true), "root").GetValue(null).Get(name);

    // A language pack without a text.
    public void Speak()
    {
        var pack = new Kingmaker.Localization.LocalizationPack();
        pack.Set("Strings", new Dictionary<string, string>());
        typeof(Kingmaker.Localization.LocalizationManager).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).First(field => field.FieldType == typeof(Kingmaker.Localization.LocalizationPack)).SetValue(null, pack);
    }

    // The settings and root assets the game ships: empty instances, so every value has its type's default.
    private static void FillAssets(object target, int depth)
    {
        if (target == null || depth > 5) return;
        for (var type = target.GetType(); type != null && type != typeof(ScriptableObject) && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                var kind = field.FieldType;
                if (field.IsInitOnly || field.IsNotSerialized) continue;
                if (typeof(ScriptableObject).IsAssignableFrom(kind) && !kind.IsAbstract)
                {
                    if (field.GetValue(target) != null || typeof(BlueprintScriptableObject).IsAssignableFrom(kind) && !kind.Name.EndsWith("Root")) continue;
                    var asset = ScriptableObject.CreateInstance(kind);
                    asset.name = field.Name;
                    field.SetValue(target, asset);
                    if (asset is SettingsEntityDropdownBase) OfferOneValue(asset);
                    FillAssets(asset, depth + 1);
                }
                else if (kind.IsClass && kind.IsSerializable && kind != typeof(string) && !kind.IsArray && !kind.IsGenericType &&
                    kind.Namespace != null && kind.Namespace.StartsWith("Kingmaker")) FillAssets(field.GetValue(target), depth + 1);
            }
        }
    }

    // A choice setting reads its value from its list, so the list needs its first entry.
    private static void OfferOneValue(ScriptableObject setting)
    {
        var values = setting.GetType().GetField("m_Values", BindingFlags.Instance | BindingFlags.NonPublic);
        var entry = values == null ? null : values.FieldType.GetElementType();
        if (entry == null || entry == typeof(string)) return;
        var offered = Array.CreateInstance(entry, 1);
        offered.SetValue(UnityStandIn.Create(entry), 0);
        values.SetValue(setting, offered);
    }

    // ---- Units ----

    public UnitEntityData Person(string name, float x, float z, bool ours) => Unit(name, x, z, Blueprint<BlueprintUnit>(name, Mortal(ours, Size.Medium, 30)), null);

    public Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType Club() => Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType>("club", club => club.Set("m_AttackType", Kingmaker.RuleSystem.AttackType.Melee).Set("m_AttackRange", new Feet(5)).Set("m_VisualParameters", new Kingmaker.Blueprints.Items.Weapons.WeaponVisualParameters()));

    // A plain weapon for one hand.
    public void Arm(UnitEntityData unit)
    {
        var type = Club();
        var weapon = Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>("a club", club => club.Set("m_Type", type).Set("m_VisualParameters", new Kingmaker.Blueprints.Items.Weapons.WeaponVisualParameters()));
        unit.Body.PrimaryHand.InsertItem(new Kingmaker.Items.ItemEntityWeapon(weapon));
    }

    public UnitEntityData Enemy(string name, float x, float z) => Unit(name, x, z, Blueprint<BlueprintUnit>(name, blueprint =>
    {
        Mortal(false, Size.Medium, 30)(blueprint);
        blueprint.Faction = bandits;
    }), null);

    // The bones are where this animal's saddle goes.
    public UnitEntityData Animal(string name, float x, float z, string blueprint, params string[] bones)
    {
        // An animal of the mod's own registration is that animal.
        var known = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintUnit>().FirstOrDefault(unit => unit.AssetGuid == blueprint);
        var animal = Unit(name, x, z, known ?? Blueprint<BlueprintUnit>(blueprint, Mortal(true, Size.Large, 50)), bones.Length > 0 ? bones : new[] { "Spine" });
        // The game draws the companion Mammoth at this scale, the others at 1; the mod seats the rider by it.
        if (blueprint == Table.Mounts["Mammoth"][0]) animal.View.transform.localScale = Vector3.one * 1.5152f;
        return animal;
    }

    private Action<BlueprintUnit> Mortal(bool ours, Size size, int speedFeet) => blueprint =>
    {
        blueprint.Faction = ours ? root.PlayerFaction : townsfolk;
        blueprint.Speed = new Feet(speedFeet);
        blueprint.Size = size;
    };

    private UnitEntityData Unit(string name, float x, float z, BlueprintUnit blueprint, string[] animalBones)
    {
        var unit = new UnitEntityData(name, true, blueprint);
        var body = new GameObject(name);
        var view = body.AddComponent<UnitEntityView>();
        view.UniqueId = name;
        view.Set("IsVisible", true);
        Engine.Field(typeof(EntityDataBase), "View").SetValue(unit, view);
        Engine.Field(typeof(EntityViewBase), "m_Data").SetValue(view, unit);
        view.Set("AgentASP", body.GetComponent<UnitMovementAgent>()).Set("Animator", UnityStandIn.AddAsleep<Animator>(body));
        view.AgentASP.Init(body);
        if (animalBones != null) foreach (var bone in animalBones) Bone(body.transform, bone, 0, 1.5f, 0);
        else
        {
            view.Set("CharacterAvatar", UnityStandIn.AddAsleep<Character>(body));
            Legs(Bone(body.transform, "Pelvis", 0, 1, 0));
        }
        view.Set("m_Highlighter", UnityStandIn.AddAsleep<Kingmaker.Visual.UnitMultiHighlight>(body));
        // The mark on the ground that shows where the unit is going.
        var marker = UnityStandIn.AddAsleep<ClickPointerPrefab>(new GameObject("marker of " + name));
        marker.Decals = new Kingmaker.Visual.Decals.GUIDecal[0];
        markers.UnitMarks.Add(unit, marker);
        scene.AddEntityData(unit);
        Game.State.Units.Add(unit);
        Game.State.AwakeUnits.Add(unit);
        unit.Position = body.transform.position = new Vector3(x, 0, z);
        return unit;
    }

    // The game ends a unit (EntityDestructionController) and disposes of it; whoever kept the object keeps something that is over.
    public void End(UnitEntityData unit)
    {
        unit.Destroyed = true;
        EventBus.RaiseEvent<IUnitHandler>(handler => handler.HandleUnitDestroyed(unit));
        markers.UnitMarks.Remove(unit);
        // Disposes of it, too.
        scene.RemoveEntityData(unit);
        ((HashSet<UnitEntityData>)Game.State.Units.Get("m_Entities")).Remove(unit);
        ((Dictionary<string, UnitEntityData>)Game.State.Units.Get("m_EntitiesById")).Remove(unit.UniqueId);
        Game.State.AwakeUnits.Remove(unit);
    }

    // The same character as another object: its id, its blueprint and its place, and nothing else.
    public UnitEntityData Again(UnitEntityData ended, params string[] bones) =>
        Unit(ended.UniqueId, ended.Position.x, ended.Position.z, ended.Blueprint, bones.Length == 0 ? null : bones);

    // What a load leaves of the player: another object that knows its characters by their ids alone.
    public void AnotherPlayer()
    {
        var old = Game.Player;
        var now = (Player)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(old, null);
        foreach (var list in new[] { "PartyCharacters", "RemoteCompanions", "DetachedPartyCharacters", "ExCompanions" })
            now.Set(list, ((List<UnitReference>)old.Get(list)).Select(unit => Unread(unit.UniqueId)).ToList());
        now.Set("m_MainCharacter", Unread(((UnitReference)old.Get("m_MainCharacter")).UniqueId));
        Game.State.Set("PlayerState", now);
        now.InvalidateCharacterLists();
    }

    private static UnitReference Unread(string id) => (UnitReference)Activator.CreateInstance(typeof(UnitReference), BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { id }, null);

    // A turn-based fight in which everybody acts in the order given.
    public void Fight(params UnitEntityData[] order)
    {
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
        Game.Player.UISettings.DefaultTimeScaleInPlayerTurn = Game.Player.UISettings.DefaultTimeScaleInNonPlayerTurn = 1;
        var initiative = (Dictionary<string, int>)Game.TurnBasedCombatController.Get("m_KnownInitiative");
        StartFighting(order);
        for (var place = 0; place < order.Length; place++) initiative[order[place].UniqueId] = 30 - place;
        prepare.Tick();
    }

    // The same without turns.
    public void FightInRealTime(params UnitEntityData[] fighters)
    {
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
        StartFighting(fighters);
    }

    private void StartFighting(UnitEntityData[] fighters)
    {
        // UnitEntityData.JoinCombat without the drawn weapon.
        foreach (var unit in fighters)
        {
            unit.CombatState.JoinCombat();
            EventBus.RaiseEvent<IUnitCombatHandler>(handler => handler.HandleUnitJoinCombat(unit));
        }
        Game.Player.UpdateIsInCombat();
        EventBus.RaiseEvent<IPartyCombatHandler>(handler => handler.HandlePartyCombatStateChanged(true));
    }

    private static Transform Bone(Transform parent, string name, float x, float y, float z)
    {
        var bone = new GameObject(name).transform;
        bone.SetParent(parent, false);
        bone.localPosition = new Vector3(x, y, z);
        return bone;
    }

    private static void Legs(Transform pelvis)
    {
        foreach (var side in new[] { "L", "R" })
        {
            var thigh = Bone(pelvis, side + "_Up_leg", side == "L" ? -0.1f : 0.1f, 0, 0);
            Bone(Bone(Bone(thigh, side + "_leg", 0, -0.45f, 0), side + "_foot", 0, -0.45f, 0), side + "_toe", 0, 0, 0.1f);
        }
    }

    public void Join(UnitEntityData unit)
    {
        var player = Game.Player;
        player.PartyCharacters.Add(unit);
        if (player.PartyCharacters.Count == 1) player.Set("m_MainCharacter", (UnitReference)unit);
        player.InvalidateCharacterLists();
    }

    // A click on one portrait, or a frame drawn around several.
    public void Select(params UnitEntityData[] units)
    {
        if (units.Length == 1) SelectionManager.Instance.SelectUnit(units[0].View);
        else SelectionManager.Instance.MultiSelect(units.Select(unit => unit.View).ToArray());
    }

    // The mod manager's switch.
    public void SwitchOff()
    {
        if (!mod.OnToggle(mod, false)) throw new InvalidOperationException("The mod did not switch off.");
        riding.Clear();
    }

    // Mounting and dismounting: the mod's own, as its actions run them.
    public void Mount(UnitEntityData rider, UnitEntityData mount)
    {
        mount.Descriptor.SetMaster(rider);
        riding.Add(rider, PairService(rider, mount));
        Settled(riding[rider].Call("MountRiderOn", rider, mount));
    }

    public void Dismount(UnitEntityData rider)
    {
        var manual = Enum.ToObject(modAssembly.GetType("KingmakerMountedCombat.Domain.CleanupTrigger"), 0);
        Settled(riding[rider].Call("Dismount", manual));
        riding.Remove(rider);
    }

    private readonly Dictionary<UnitEntityData, object> riding = new Dictionary<UnitEntityData, object>();

    private object PairService(UnitEntityData rider, UnitEntityData mount)
    {
        var world = Engine.Field(modAssembly.GetType("KingmakerMountedCombat.Main"), "root").GetValue(null).Get("world");
        return world.Call("GetOrCreateAdmission", rider, mount);
    }

    private static void Settled(object transition)
    {
        if (!(bool)transition.Get("Succeeded")) throw new InvalidOperationException("Mounting failed: " + string.Join("; ", ((IEnumerable<string>)transition.Get("Errors")).ToArray()));
    }

    // ---- Map objects ----

    // A map object as a scene holds it: its parts are authored before anything of it runs.
    public T Place<T>(string name, float x, float z, Action<T> author) where T : MapObjectComponent
    {
        var body = new GameObject(name);
        body.SetActive(false);
        body.transform.position = new Vector3(x, 0, z);
        author(body.AddComponent<T>());
        Enter(body.GetComponent<MapObjectView>() ?? body.AddComponent<MapObjectView>());
        return body.GetComponent<T>();
    }

    public void Enter(MapObjectView view)
    {
        view.UniqueId = view.name;
        view.gameObject.SetActive(true);
        ((EntityViewBase)view).Data = view.CreateEntityData(false);
        view.Data.IsRevealed = true;
        view.Data.Set("IsPerceptionCheckPassed", true);
        scene.AddEntityData(view.Data);
        Game.State.MapObjects.Add(view.Data);
        foreach (var part in view.Interactions) UnityStandIn.Message(part, "Start");
        view.OnAreaDidLoad();
    }

    // A place in this area where the party can be put down.
    public BlueprintAreaEnterPoint ArrivalAt(string name, float x, float z)
    {
        var point = Blueprint<BlueprintAreaEnterPoint>(name, place => place.Area = Game.CurrentlyLoadedArea);
        var body = new GameObject(name);
        body.SetActive(false);
        body.transform.position = new Vector3(x, 0, z);
        body.AddComponent<AreaEnterPoint>().Blueprint = point;
        body.SetActive(true);
        // The light of the hour and the sounds of a loading screen are not looked at here.
        var quiet = (Kingmaker.Visual.Sound.SoundState)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Visual.Sound.SoundState));
        Engine.Field(typeof(Kingmaker.Visual.Sound.SoundState), "s_Instance").SetValue(null, quiet.Set("m_State", Kingmaker.Visual.Sound.SoundStateType.LoadingScreen));
        Game.Set("m_MatchTimeOfDayScheduled", true);
        return point;
    }

    // ---- Time ----

    // One frame: Unity's clock, the answers of last frame's path searches, the game's controllers, the mod's update and the
    // mod's own components on the units.
    public void Frame()
    {
        UnityStandIn.Advance(FrameSeconds);
        var answers = Ground.Answers.ToArray();
        Ground.Answers.Clear();
        foreach (var answer in answers) answer();
        // While the game loads its controllers rest.
        var loading = LoadingProcess.Instance.IsLoadingInProcess;
        if (loading) UnityStandIn.Message(LoadingProcess.Instance, "Update");
        // The controllers of a pause take input, but move nobody and act for nobody.
        else if (!Game.IsPaused) mode.Tick();
        else Game.DefaultPointerController.Tick();
        if (Ground.InputFailure != null) throw Ground.InputFailure is CheckFailed ? Ground.InputFailure : new InvalidOperationException("The input failed.", Ground.InputFailure);
        mod.OnUpdate(mod, FrameSeconds);
        // The rider hangs below the mount, so what is found below each of them is found twice.
        foreach (var message in new[] { "Update", "LateUpdate" })
            foreach (var behaviour in Game.State.Units.ToArray().SelectMany(unit => UnityStandIn.EnabledBehaviours(unit.View.gameObject)).Distinct().ToArray())
                if (behaviour.GetType().Assembly == modAssembly) UnityStandIn.Message(behaviour, message);
    }
}
