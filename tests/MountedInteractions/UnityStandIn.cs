using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using UnityEngine;
using Object = UnityEngine.Object;

// Names the native Unity method a stand-in replaces (see UnityRewriter).
[AttributeUsage(AttributeTargets.Method)]
public sealed class NativeAttribute : Attribute
{
    public NativeAttribute(string method) { }
}

// What Unity's native side keeps for the game code under test: objects and their components, transforms, serialized default
// values, the clock. Everything else (rendering, physics, animation, audio) does nothing and answers with default values.
public static class UnityStandIn
{
    private sealed class State
    {
        public int Id;
        public bool Destroyed;
        public string Name = "";
        public HideFlags Flags;
        // A component
        public GameObject Owner;
        public bool Enabled = true;
        // Unity wakes a script when its object is first active, not before.
        public bool Asleep;
        // A game object
        public List<Component> Components;
        public bool Active = true;
        public int Layer;
        public string Tag = "Untagged";
        // A transform
        public Transform Parent;
        public readonly List<Transform> Children = new List<Transform>();
        public Vector3 Position = Vector3.zero, Scale = Vector3.one;
        public Quaternion Rotation = new Quaternion(0, 0, 0, 1);
    }

    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    private static readonly ConditionalWeakTable<object, State> States = new ConditionalWeakTable<object, State>();
    private static readonly System.Random Dice = new System.Random(1);
    private static int lastId;

    public static float Now = 100f, Delta = 0.05f;
    public static int Frame = 1;
    public static string DataFolder = ".";

    public static void Advance(float seconds)
    {
        Delta = seconds;
        Now += seconds;
        Frame++;
    }

    private static State Of(object target)
    {
        State state;
        if (!States.TryGetValue(target, out state)) States.Add(target, state = new State { Id = ++lastId });
        return state;
    }

    // Unity calls a component's message on the most derived type that declares it.
    public static void Message(object target, string name)
    {
        for (var type = target.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
        {
            var method = type.GetMethod(name, Declared, null, Type.EmptyTypes, null);
            if (method == null) continue;
            method.Invoke(target, null);
            return;
        }
    }

    public static MonoBehaviour[] EnabledBehaviours(GameObject target) =>
        Below(target, typeof(MonoBehaviour)).Cast<MonoBehaviour>().Where(behaviour => Of(behaviour).Enabled).ToArray();

    // A component whose own start-up is presentation only: attached, not awakened.
    public static T AddAsleep<T>(GameObject owner) where T : Component => (T)Attach(owner, typeof(T));

    private static Component Attach(GameObject owner, Type type)
    {
        var component = (Component)Create(type);
        Of(component).Owner = owner;
        ComponentsOf(owner).Add(component);
        return component;
    }

    // An instance as Unity's serializer makes it.
    public static object Create(Type type)
    {
        var created = Construct(type);
        FillSerialized(created, 0);
        return created;
    }

    private static object Construct(Type type)
    {
        var constructor = type.GetConstructor(Declared, null, Type.EmptyTypes, null);
        return constructor != null ? constructor.Invoke(null) : FormatterServices.GetUninitializedObject(type);
    }

    // Unity gives every serialized field a value: an empty string, array or list, a default instance of a serializable class.
    // References to assets stay null.
    private static void FillSerialized(object target, int depth)
    {
        if (depth > 6) return;
        for (var type = target.GetType(); type != null && type != typeof(MonoBehaviour) && type != typeof(ScriptableObject) && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(Declared))
            {
                if (field.IsInitOnly || field.IsNotSerialized || field.FieldType.IsValueType || field.GetValue(target) != null) continue;
                if (!field.IsPublic && !field.IsDefined(typeof(SerializeField), false)) continue;
                var value = SerializedDefault(field.FieldType, depth);
                if (value != null) field.SetValue(target, value);
            }
        }
    }

    private static object SerializedDefault(Type type, int depth)
    {
        if (type == typeof(string)) return "";
        if (type.IsArray) return type.GetArrayRank() == 1 ? Array.CreateInstance(type.GetElementType(), 0) : null;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) return Activator.CreateInstance(type);
        if (type.IsAbstract || type.IsInterface || !type.IsSerializable || type.Assembly == typeof(object).Assembly ||
            typeof(Object).IsAssignableFrom(type) || typeof(Delegate).IsAssignableFrom(type)) return null;
        var value = Construct(type);
        FillSerialized(value, depth + 1);
        return value;
    }

    // The native methods the game asked that nothing here answers; they gave the default of their type.
    public static readonly HashSet<string> Unanswered = new HashSet<string>();

    // Asked by the scenarios and reviewed: the default is what Unity would say here, or nobody listens to it.
    public static readonly HashSet<string> Harmless = new HashSet<string>
    {
        // Drawing.
        "UnityEngine.AnimationCurve::Internal_Create", "UnityEngine.Gradient::Init", "UnityEngine.Debug::DrawLine_Injected", "UnityEngine.Shader::PropertyToID",
        // No key is pressed, nothing is remembered, and no body stands in the way of a sphere cast.
        "UnityEngine.Input::GetKeyInt", "UnityEngine.PlayerPrefs::HasKey", "UnityEngine.Physics::get_defaultPhysicsScene_Injected", "UnityEngine.Physics::Query_SphereCast_Injected",
        // The camera is put where it is told: no ground is found below it.
        "UnityEngine.PhysicsScene::Internal_RaycastNonAlloc_Injected",
        // Nothing is scattered at random, and the scene has no name.
        "UnityEngine.Random::GetRandomUnitCircle", "UnityEngine.SceneManagement.Scene::GetNameInternal", "UnityEngine.SceneManagement.SceneManager::GetActiveScene_Injected",
        // A door's animation takes no time.
        "UnityEngine.AnimationClip::get_length", "UnityEngine.Animations.AnimationClipPlayable::CreateHandleInternal_Injected",
        "UnityEngine.Animations.AnimationPlayableGraphExtensions::InternalCreateAnimationOutput", "UnityEngine.Animator::GetCurrentGraph",
        "UnityEngine.Playables.PlayableGraph::Create_Injected", "UnityEngine.Playables.PlayableGraph::IsValid_Injected", "UnityEngine.Playables.PlayableGraph::SetTimeUpdateMode_Injected",
        "UnityEngine.Playables.PlayableHandle::GetTime_Injected", "UnityEngine.Playables.PlayableHandle::IsValid_Injected", "UnityEngine.Playables.PlayableHandle::SetDuration_Injected",
        "UnityEngine.Playables.PlayableHandle::SetSpeed_Injected", "UnityEngine.Playables.PlayableHandle::SetTime_Injected",
        "UnityEngine.Playables.PlayableOutputHandle::IsValid_Injected", "UnityEngine.Playables.PlayableOutputHandle::SetSourceOutputPort_Injected",
        "UnityEngine.Playables.PlayableOutputHandle::SetSourcePlayable_Injected",
    };

    [Native("")]
    public static void NoAnswer(string native) { lock (Unanswered) Unanswered.Add(native); }

    // Nobody holds a mouse button.
    [Native("UnityEngine.Input::GetMouseButton")] public static bool GetMouseButton(int button) => false;

    // Settings are taken and forgotten.
    [Native("UnityEngine.PlayerPrefs::TrySetSetString")] public static bool KeepText(string key, string value) => true;
    [Native("UnityEngine.PlayerPrefs::TrySetInt")] public static bool KeepNumber(string key, int value) => true;
    [Native("UnityEngine.PlayerPrefs::TrySetFloat")] public static bool KeepFraction(string key, float value) => true;

    // ---- Object ----

    [Native("UnityEngine.Object::GetInstanceID()")] public static int InstanceId(Object o) => Of(o).Destroyed ? 0 : Of(o).Id;
    [Native("UnityEngine.Object::GetCachedPtr()")] public static IntPtr CachedPointer(Object o) => Of(o).Destroyed ? IntPtr.Zero : new IntPtr(1);
    [Native("UnityEngine.Object::CurrentThreadIsMainThread")] public static bool OnMainThread() => true;
    [Native("UnityEngine.Object::GetName")] public static string GetName(Object o) => Of(NameHolder(o)).Name;
    [Native("UnityEngine.Object::SetName")] public static void SetName(Object o, string name) => Of(NameHolder(o)).Name = name;
    [Native("UnityEngine.Object::ToString(UnityEngine.Object)")] public static string Text(Object o) => GetName(o) + " (" + o.GetType().Name + ")";
    [Native("UnityEngine.Object::get_hideFlags")] public static HideFlags GetHideFlags(Object o) => Of(o).Flags;
    [Native("UnityEngine.Object::set_hideFlags")] public static void SetHideFlags(Object o, HideFlags flags) => Of(o).Flags = flags;
    [Native("UnityEngine.Object::Destroy(UnityEngine.Object,System.Single)")] public static void Destroy(Object o, float delay) => End(o);
    [Native("UnityEngine.Object::DestroyImmediate(UnityEngine.Object,System.Boolean)")] public static void DestroyImmediate(Object o, bool assets) => End(o);
    [Native("UnityEngine.Object::FindObjectsOfType(System.Type)")] public static Object[] FindObjects(Type type) => (Object[])Array.CreateInstance(type, 0);
    [Native("UnityEngine.Resources::FindObjectsOfTypeAll(System.Type)")] public static Object[] FindAllObjects(Type type) => (Object[])Array.CreateInstance(type, 0);

    [Native("UnityEngine.Object::Internal_CloneSingle")]
    public static Object Clone(Object source)
    {
        var copy = (Object)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(source, null);
        Of(copy).Name = GetName(source);
        return copy;
    }

    [Native("UnityEngine.ScriptableObject::CreateScriptableObjectInstanceFromType")]
    public static ScriptableObject NewAsset(Type type)
    {
        var asset = (ScriptableObject)Create(type);
        Message(asset, "OnEnable");
        return asset;
    }

    private static object NameHolder(Object o) => o is Component ? (object)Of(o).Owner : o;

    private static void End(Object target)
    {
        if ((object)target == null || Of(target).Destroyed) return;
        var gameObject = target as GameObject;
        if ((object)gameObject != null)
        {
            var transform = TransformOf(gameObject);
            foreach (var child in Of(transform).Children.ToArray()) End(Of(child).Owner);
            foreach (var component in ComponentsOf(gameObject).ToArray()) End(component);
            if ((object)Of(transform).Parent != null) Of(Of(transform).Parent).Children.Remove(transform);
        }
        else if (target is MonoBehaviour)
        {
            Message(target, "OnDisable");
            Message(target, "OnDestroy");
            if ((object)Of(target).Owner != null) ComponentsOf(Of(target).Owner).Remove((Component)target);
        }
        Of(target).Destroyed = true;
    }

    // ---- Game objects and components ----

    private static List<Component> ComponentsOf(GameObject owner)
    {
        var state = Of(owner);
        if (state.Components != null) return state.Components;
        var transform = (Transform)FormatterServices.GetUninitializedObject(typeof(Transform));
        Of(transform).Owner = owner;
        return state.Components = new List<Component> { transform };
    }

    private static Transform TransformOf(GameObject owner) => (Transform)ComponentsOf(owner)[0];
    private static Component First(GameObject owner, Type type) => (object)owner == null ? null : ComponentsOf(owner).FirstOrDefault(type.IsInstanceOfType);

    private static IEnumerable<Component> Below(GameObject owner, Type type)
    {
        foreach (var component in ComponentsOf(owner)) if (type.IsInstanceOfType(component)) yield return component;
        foreach (var child in Of(TransformOf(owner)).Children)
            foreach (var component in Below(Of(child).Owner, type)) yield return component;
    }

    private static IEnumerable<Component> Above(GameObject owner, Type type)
    {
        for (var transform = TransformOf(owner); (object)transform != null; transform = Of(transform).Parent)
            foreach (var component in ComponentsOf(Of(transform).Owner)) if (type.IsInstanceOfType(component)) yield return component;
    }

    private static Array Hand(IEnumerable<Component> found, Type elementType, object into)
    {
        var components = found.ToArray();
        var list = into as IList;
        if (list != null)
        {
            list.Clear();
            foreach (var component in components) list.Add(component);
            return null;
        }
        var result = Array.CreateInstance(elementType, components.Length);
        Array.Copy(components, result, components.Length);
        return result;
    }

    [Native("UnityEngine.GameObject::Internal_CreateGameObject")]
    public static void NewGameObject(GameObject created, string name)
    {
        Of(created).Name = name ?? "";
        ComponentsOf(created);
    }

    [Native("UnityEngine.GameObject::Internal_AddComponentWithType")]
    public static Component AddComponent(GameObject owner, Type type)
    {
        foreach (RequireComponent needs in type.GetCustomAttributes(typeof(RequireComponent), true))
            foreach (var needed in new[] { needs.m_Type0, needs.m_Type1, needs.m_Type2 })
                if (needed != null && !needed.IsAbstract && (object)First(owner, needed) == null) AddComponent(owner, needed);
        var component = Attach(owner, type);
        if (!(component is MonoBehaviour)) return component;
        Of(component).Asleep = true;
        if (IsActiveInHierarchy(owner)) Wake(component);
        return component;
    }

    private static void Wake(Component script)
    {
        if (Of(script).Asleep) Message(script, "Awake");
        Of(script).Asleep = false;
        if (Of(script).Enabled) Message(script, "OnEnable");
    }

    [Native("UnityEngine.GameObject::SetActive")]
    public static void SetActive(GameObject g, bool active)
    {
        if (Of(g).Active == active) return;
        var before = Below(g, typeof(MonoBehaviour)).Where(script => IsActiveInHierarchy(Of(script).Owner)).ToArray();
        Of(g).Active = active;
        foreach (var script in before) if (Of(script).Enabled) Message(script, "OnDisable");
        foreach (var script in Below(g, typeof(MonoBehaviour)).ToArray()) if (IsActiveInHierarchy(Of(script).Owner)) Wake(script);
    }

    [Native("UnityEngine.GameObject::get_transform")] public static Transform GameObjectTransform(GameObject g) => TransformOf(g);
    [Native("UnityEngine.Component::get_transform")] public static Transform ComponentTransform(Component c) => (object)Of(c).Owner == null ? null : TransformOf(Of(c).Owner);
    [Native("UnityEngine.Component::get_gameObject")] public static GameObject ComponentGameObject(Component c) => Of(c).Owner;
    [Native("UnityEngine.GameObject::GetComponent(System.Type)")] public static Component Get(GameObject g, Type type) => First(g, type);
    [Native("UnityEngine.GameObject::GetComponent()")] public static T Get<T>(GameObject g) => (T)(object)First(g, typeof(T));
    [Native("UnityEngine.Component::GetComponent()")] public static T GetBeside<T>(Component c) => (T)(object)First(Of(c).Owner, typeof(T));
    [Native("UnityEngine.GameObject::GetComponentInChildren(System.Type,System.Boolean)")] public static Component GetBelow(GameObject g, Type type, bool inactive) => Below(g, type).FirstOrDefault();
    [Native("UnityEngine.GameObject::GetComponentInParent(System.Type)")] public static Component GetAbove(GameObject g, Type type) => Above(g, type).FirstOrDefault();
    [Native("UnityEngine.Component::GetComponentsForListInternal")] public static void ListBeside(Component c, Type type, object into) => Hand(ComponentsOf(Of(c).Owner).Where(type.IsInstanceOfType), type, into);

    [Native("UnityEngine.GameObject::GetComponentsInternal")]
    public static Array GetMany(GameObject g, Type type, bool typedArray, bool recursive, bool inactive, bool upwards, object into) =>
        Hand(!recursive ? ComponentsOf(g).Where(type.IsInstanceOfType) : upwards ? Above(g, type) : Below(g, type), typedArray ? type : typeof(Component), into);

    [Native("UnityEngine.GameObject::get_activeSelf")] public static bool IsActive(GameObject g) => Of(g).Active;
    [Native("UnityEngine.GameObject::get_layer")] public static int GetLayer(GameObject g) => Of(g).Layer;
    [Native("UnityEngine.GameObject::set_layer")] public static void SetLayer(GameObject g, int layer) => Of(g).Layer = layer;
    [Native("UnityEngine.GameObject::get_tag")] public static string GetTag(GameObject g) => Of(g).Tag;
    [Native("UnityEngine.GameObject::set_tag")] public static void SetTag(GameObject g, string tag) => Of(g).Tag = tag;

    [Native("UnityEngine.GameObject::get_activeInHierarchy")]
    public static bool IsActiveInHierarchy(GameObject g)
    {
        for (var transform = TransformOf(g); (object)transform != null; transform = Of(transform).Parent)
            if (!Of(Of(transform).Owner).Active) return false;
        return true;
    }

    [Native("UnityEngine.Behaviour::get_enabled")] public static bool IsEnabled(Behaviour b) => Of(b).Enabled;
    [Native("UnityEngine.Behaviour::get_isActiveAndEnabled")] public static bool IsActiveAndEnabled(Behaviour b) => Of(b).Enabled && (object)Of(b).Owner != null && IsActiveInHierarchy(Of(b).Owner);

    [Native("UnityEngine.Behaviour::set_enabled")]
    public static void SetEnabled(Behaviour b, bool enabled)
    {
        if (Of(b).Enabled == enabled) return;
        Of(b).Enabled = enabled;
        if (b is MonoBehaviour) Message(b, enabled ? "OnEnable" : "OnDisable");
    }

    // ---- Transform ----

    private static Vector3 Multiply(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
    private static Vector3 Divide(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);
    private static Quaternion Opposite(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
    private static Vector3 WorldPosition(Transform t) => (object)Of(t).Parent == null ? Of(t).Position : ToWorld(Of(t).Parent, Of(t).Position);
    private static Quaternion WorldRotation(Transform t) => (object)Of(t).Parent == null ? Of(t).Rotation : WorldRotation(Of(t).Parent) * Of(t).Rotation;
    private static Vector3 WorldScale(Transform t) => (object)Of(t).Parent == null ? Of(t).Scale : Multiply(WorldScale(Of(t).Parent), Of(t).Scale);
    private static Vector3 ToWorld(Transform t, Vector3 point) => WorldPosition(t) + WorldRotation(t) * Multiply(WorldScale(t), point);
    private static Vector3 ToLocal(Transform t, Vector3 point) => Divide(Opposite(WorldRotation(t)) * (point - WorldPosition(t)), WorldScale(t));

    [Native("UnityEngine.Transform::get_position_Injected")] public static void GetPosition(Transform t, out Vector3 r) => r = WorldPosition(t);
    [Native("UnityEngine.Transform::set_position_Injected")] public static void SetPosition(Transform t, ref Vector3 v) => Of(t).Position = (object)Of(t).Parent == null ? v : ToLocal(Of(t).Parent, v);
    [Native("UnityEngine.Transform::get_localPosition_Injected")] public static void GetLocalPosition(Transform t, out Vector3 r) => r = Of(t).Position;
    [Native("UnityEngine.Transform::set_localPosition_Injected")] public static void SetLocalPosition(Transform t, ref Vector3 v) => Of(t).Position = v;
    [Native("UnityEngine.Transform::get_rotation_Injected")] public static void GetRotation(Transform t, out Quaternion r) => r = WorldRotation(t);
    [Native("UnityEngine.Transform::set_rotation_Injected")] public static void SetRotation(Transform t, ref Quaternion v) => Of(t).Rotation = (object)Of(t).Parent == null ? v : Opposite(WorldRotation(Of(t).Parent)) * v;
    [Native("UnityEngine.Transform::get_localRotation_Injected")] public static void GetLocalRotation(Transform t, out Quaternion r) => r = Of(t).Rotation;
    [Native("UnityEngine.Transform::set_localRotation_Injected")] public static void SetLocalRotation(Transform t, ref Quaternion v) => Of(t).Rotation = v;
    [Native("UnityEngine.Transform::get_localScale_Injected")] public static void GetLocalScale(Transform t, out Vector3 r) => r = Of(t).Scale;
    [Native("UnityEngine.Transform::set_localScale_Injected")] public static void SetLocalScale(Transform t, ref Vector3 v) => Of(t).Scale = v;
    [Native("UnityEngine.Transform::get_lossyScale_Injected")] public static void GetLossyScale(Transform t, out Vector3 r) => r = WorldScale(t);
    [Native("UnityEngine.Transform::TransformPoint_Injected")] public static void TransformPoint(Transform t, ref Vector3 p, out Vector3 r) => r = ToWorld(t, p);
    [Native("UnityEngine.Transform::InverseTransformPoint_Injected")] public static void InverseTransformPoint(Transform t, ref Vector3 p, out Vector3 r) => r = ToLocal(t, p);
    [Native("UnityEngine.Transform::TransformDirection_Injected")] public static void TransformDirection(Transform t, ref Vector3 d, out Vector3 r) => r = WorldRotation(t) * d;
    [Native("UnityEngine.Transform::InverseTransformDirection_Injected")] public static void InverseTransformDirection(Transform t, ref Vector3 d, out Vector3 r) => r = Opposite(WorldRotation(t)) * d;
    [Native("UnityEngine.Transform::TransformVector_Injected")] public static void TransformVector(Transform t, ref Vector3 v, out Vector3 r) => r = ToWorld(t, v) - ToWorld(t, Vector3.zero);
    [Native("UnityEngine.Transform::InverseTransformVector_Injected")] public static void InverseTransformVector(Transform t, ref Vector3 v, out Vector3 r) => r = ToLocal(t, v) - ToLocal(t, Vector3.zero);
    [Native("UnityEngine.Transform::GetParent()")] public static Transform GetParent(Transform t) => Of(t).Parent;
    [Native("UnityEngine.Transform::get_childCount")] public static int GetChildCount(Transform t) => Of(t).Children.Count;
    [Native("UnityEngine.Transform::GetChild")] public static Transform GetChild(Transform t, int index) => Of(t).Children[index];
    [Native("UnityEngine.Transform::SetSiblingIndex")]
    public static void SetSiblingIndex(Transform t, int index)
    {
        if ((object)Of(t).Parent == null) return;
        var children = Of(Of(t).Parent).Children;
        children.Remove(t);
        children.Insert(Math.Max(0, Math.Min(index, children.Count)), t);
    }

    [Native("UnityEngine.Transform::GetSiblingIndex")] public static int GetSiblingIndex(Transform t) => (object)Of(t).Parent == null ? 0 : Of(Of(t).Parent).Children.IndexOf(t);

    [Native("UnityEngine.Transform::SetPositionAndRotation_Injected")]
    public static void SetPositionAndRotation(Transform t, ref Vector3 position, ref Quaternion rotation)
    {
        SetRotation(t, ref rotation);
        SetPosition(t, ref position);
    }

    [Native("UnityEngine.Transform::GetRoot")]
    public static Transform GetRoot(Transform t)
    {
        while ((object)Of(t).Parent != null) t = Of(t).Parent;
        return t;
    }

    [Native("UnityEngine.Transform::IsChildOf")]
    public static bool IsChildOf(Transform t, Transform parent)
    {
        for (; (object)t != null; t = Of(t).Parent) if (ReferenceEquals(t, parent)) return true;
        return false;
    }

    [Native("UnityEngine.Transform::SetParent(UnityEngine.Transform,System.Boolean)")]
    public static void SetParent(Transform t, Transform parent, bool keepWorldPlace)
    {
        var position = WorldPosition(t);
        var rotation = WorldRotation(t);
        if ((object)Of(t).Parent != null) Of(Of(t).Parent).Children.Remove(t);
        Of(t).Parent = parent == null ? null : parent;
        if ((object)Of(t).Parent != null) Of(Of(t).Parent).Children.Add(t);
        if (keepWorldPlace) SetPositionAndRotation(t, ref position, ref rotation);
    }

    // ---- What is drawn: kept as it was given, never drawn ----

    private static readonly ConditionalWeakTable<object, Dictionary<string, object>> Drawn = new ConditionalWeakTable<object, Dictionary<string, object>>();
    private static T Kept<T>(object o, string name, T otherwise) { object value; return Drawn.GetOrCreateValue(o).TryGetValue(name, out value) ? (T)value : otherwise; }
    private static void Keep(object o, string name, object value) => Drawn.GetOrCreateValue(o)[name] = value;

    // How many copies of a material fail from now on, as when the graphics card has just lost it.
    public static int MaterialsFail;

    [Native("UnityEngine.Renderer::get_sharedMaterial()")] public static Material GetRendererSharedMaterial(Renderer o) => Kept<Material>(o, "sharedMaterial", null);
    [Native("UnityEngine.Renderer::set_sharedMaterial(UnityEngine.Material)")] public static void SetRendererSharedMaterial(Renderer o, Material value) => Keep(o, "sharedMaterial", value);
    [Native("UnityEngine.Renderer::get_sharedMaterials()")] public static Material[] GetRendererSharedMaterials(Renderer o) => new[] { GetRendererSharedMaterial(o) };
    [Native("UnityEngine.Renderer::get_enabled()")] public static bool GetRendererEnabled(Renderer o) => Kept(o, "enabled", true);
    [Native("UnityEngine.Renderer::set_enabled(System.Boolean)")] public static void SetRendererEnabled(Renderer o, bool value) => Keep(o, "enabled", value);
    [Native("UnityEngine.Renderer::get_receiveShadows()")] public static bool GetRendererReceiveShadows(Renderer o) => Kept(o, "receiveShadows", default(bool));
    [Native("UnityEngine.Renderer::set_receiveShadows(System.Boolean)")] public static void SetRendererReceiveShadows(Renderer o, bool value) => Keep(o, "receiveShadows", value);
    [Native("UnityEngine.Renderer::get_shadowCastingMode()")] public static UnityEngine.Rendering.ShadowCastingMode GetRendererShadowCastingMode(Renderer o) => Kept(o, "shadowCastingMode", default(UnityEngine.Rendering.ShadowCastingMode));
    [Native("UnityEngine.Renderer::set_shadowCastingMode(UnityEngine.Rendering.ShadowCastingMode)")] public static void SetRendererShadowCastingMode(Renderer o, UnityEngine.Rendering.ShadowCastingMode value) => Keep(o, "shadowCastingMode", value);
    [Native("UnityEngine.SkinnedMeshRenderer::get_sharedMesh()")] public static Mesh GetSkinnedMeshRendererSharedMesh(SkinnedMeshRenderer o) => Kept<Mesh>(o, "sharedMesh", null);
    [Native("UnityEngine.SkinnedMeshRenderer::set_sharedMesh(UnityEngine.Mesh)")] public static void SetSkinnedMeshRendererSharedMesh(SkinnedMeshRenderer o, Mesh value) => Keep(o, "sharedMesh", value);
    [Native("UnityEngine.SkinnedMeshRenderer::get_bones()")] public static Transform[] GetSkinnedMeshRendererBones(SkinnedMeshRenderer o) => Kept(o, "bones", new Transform[0]);
    [Native("UnityEngine.SkinnedMeshRenderer::set_bones(UnityEngine.Transform[])")] public static void SetSkinnedMeshRendererBones(SkinnedMeshRenderer o, Transform[] value) => Keep(o, "bones", value);
    [Native("UnityEngine.SkinnedMeshRenderer::get_rootBone()")] public static Transform GetSkinnedMeshRendererRootBone(SkinnedMeshRenderer o) => Kept<Transform>(o, "rootBone", null);
    [Native("UnityEngine.SkinnedMeshRenderer::set_rootBone(UnityEngine.Transform)")] public static void SetSkinnedMeshRendererRootBone(SkinnedMeshRenderer o, Transform value) => Keep(o, "rootBone", value);
    [Native("UnityEngine.SkinnedMeshRenderer::get_quality()")] public static SkinQuality GetSkinnedMeshRendererQuality(SkinnedMeshRenderer o) => Kept(o, "quality", default(SkinQuality));
    [Native("UnityEngine.SkinnedMeshRenderer::set_quality(UnityEngine.SkinQuality)")] public static void SetSkinnedMeshRendererQuality(SkinnedMeshRenderer o, SkinQuality value) => Keep(o, "quality", value);
    [Native("UnityEngine.SkinnedMeshRenderer::get_updateWhenOffscreen()")] public static bool GetSkinnedMeshRendererUpdateWhenOffscreen(SkinnedMeshRenderer o) => Kept(o, "updateWhenOffscreen", default(bool));
    [Native("UnityEngine.SkinnedMeshRenderer::set_updateWhenOffscreen(System.Boolean)")] public static void SetSkinnedMeshRendererUpdateWhenOffscreen(SkinnedMeshRenderer o, bool value) => Keep(o, "updateWhenOffscreen", value);
    [Native("UnityEngine.SkinnedMeshRenderer::get_localBounds()")] public static Bounds GetSkinnedMeshRendererLocalBounds(SkinnedMeshRenderer o) => Kept(o, "localBounds", default(Bounds));
    [Native("UnityEngine.SkinnedMeshRenderer::set_localBounds(UnityEngine.Bounds)")] public static void SetSkinnedMeshRendererLocalBounds(SkinnedMeshRenderer o, Bounds value) => Keep(o, "localBounds", value);
    [Native("UnityEngine.Mesh::Internal_Create")] public static void NewMesh(Mesh o) { }
    [Native("UnityEngine.Mesh::get_isReadable()")] public static bool IsReadable(Mesh o) => true;
    [Native("UnityEngine.Mesh::get_vertexCount()")] public static int VertexCount(Mesh o) => GetMeshVertices(o).Length;
    [Native("UnityEngine.Mesh::RecalculateTangents()")] public static void Tangents(Mesh o) { }
    [Native("UnityEngine.Mesh::RecalculateBounds()")] public static void Measure(Mesh o) { }
    [Native("UnityEngine.Mesh::get_vertices()")] public static Vector3[] GetMeshVertices(Mesh o) => Kept(o, "vertices", new Vector3[0]);
    [Native("UnityEngine.Mesh::set_vertices(UnityEngine.Vector3[])")] public static void SetMeshVertices(Mesh o, Vector3[] value) => Keep(o, "vertices", value);
    [Native("UnityEngine.Mesh::get_normals()")] public static Vector3[] GetMeshNormals(Mesh o) => Kept(o, "normals", new Vector3[0]);
    [Native("UnityEngine.Mesh::set_normals(UnityEngine.Vector3[])")] public static void SetMeshNormals(Mesh o, Vector3[] value) => Keep(o, "normals", value);
    [Native("UnityEngine.Mesh::get_uv()")] public static Vector2[] GetMeshUv(Mesh o) => Kept(o, "uv", new Vector2[0]);
    [Native("UnityEngine.Mesh::set_uv(UnityEngine.Vector2[])")] public static void SetMeshUv(Mesh o, Vector2[] value) => Keep(o, "uv", value);
    [Native("UnityEngine.Mesh::get_boneWeights()")] public static BoneWeight[] GetMeshBoneWeights(Mesh o) => Kept(o, "boneWeights", new BoneWeight[0]);
    [Native("UnityEngine.Mesh::set_boneWeights(UnityEngine.BoneWeight[])")] public static void SetMeshBoneWeights(Mesh o, BoneWeight[] value) => Keep(o, "boneWeights", value);
    [Native("UnityEngine.Mesh::get_bindposes()")] public static Matrix4x4[] GetMeshBindposes(Mesh o) => Kept(o, "bindposes", new Matrix4x4[0]);
    [Native("UnityEngine.Mesh::set_bindposes(UnityEngine.Matrix4x4[])")] public static void SetMeshBindposes(Mesh o, Matrix4x4[] value) => Keep(o, "bindposes", value);
    [Native("UnityEngine.Mesh::get_triangles()")] public static int[] GetMeshTriangles(Mesh o) => Kept(o, "triangles", new int[0]);
    [Native("UnityEngine.Mesh::set_triangles(System.Int32[])")] public static void SetMeshTriangles(Mesh o, int[] value) => Keep(o, "triangles", value);
    [Native("UnityEngine.Material::CreateWithMaterial")]
    public static void CopyMaterial(Material made, Material source)
    {
        if (source == null) throw new ArgumentNullException("source");
        if (MaterialsFail > 0) { MaterialsFail--; throw new InvalidOperationException("the material is lost"); }
        foreach (var pair in Drawn.GetOrCreateValue(source)) Keep(made, pair.Key, pair.Value);
    }
    [Native("UnityEngine.Material::get_shader()")] public static Shader GetShader(Material o) => Kept<Shader>(o, "shader", null);
    [Native("UnityEngine.Material::set_shader(UnityEngine.Shader)")] public static void SetShader(Material o, Shader value) => Keep(o, "shader", value);
    [Native("UnityEngine.Material::GetTexturePropertyNames()")] public static string[] TextureNames(Material o) => new[] { "_MainTex", "_BumpMap" };
    [Native("UnityEngine.Material::SetTexture(System.String,UnityEngine.Texture)")] public static void SetTexture(Material o, string name, Texture value) => Keep(o, name, value);
    [Native("UnityEngine.Material::SetTextureScale(System.String,UnityEngine.Vector2)")] public static void SetTextureScale(Material o, string name, Vector2 value) { }
    [Native("UnityEngine.Material::SetTextureOffset(System.String,UnityEngine.Vector2)")] public static void SetTextureOffset(Material o, string name, Vector2 value) { }
    [Native("UnityEngine.Material::HasProperty(System.String)")] public static bool HasProperty(Material o, string name) => false;
    [Native("UnityEngine.Texture::set_wrapMode(UnityEngine.TextureWrapMode)")] public static void SetWrap(Texture o, TextureWrapMode value) { }
    [Native("UnityEngine.Texture::set_filterMode(UnityEngine.FilterMode)")] public static void SetFilter(Texture o, FilterMode value) { }
    [Native("UnityEngine.Texture::set_anisoLevel(System.Int32)")] public static void SetAniso(Texture o, int value) { }
    [Native("UnityEngine.Texture2D::LoadRawTextureData(System.Byte[])")] public static void LoadPixels(Texture2D o, byte[] pixels) { }
    [Native("UnityEngine.Texture2D::SetPixels32(UnityEngine.Color32[])")] public static void SetPixels(Texture2D o, Color32[] pixels) { }
    [Native("UnityEngine.Texture2D::Apply(System.Boolean,System.Boolean)")] public static void Apply(Texture2D o, bool smaller, bool forget) { }

    [Native("UnityEngine.Transform::get_localToWorldMatrix_Injected")]
    public static void ToWorldMatrix(Transform t, out Matrix4x4 r)
    {
        var at = WorldPosition(t); r = Matrix4x4.identity;
        for (var c = 0; c < 3; c++) { var axis = Vector3.zero; axis[c] = 1f; var to = ToWorld(t, axis) - at; for (var k = 0; k < 3; k++) r[k, c] = to[k]; r[c, 3] = at[c]; }
    }
    [Native("UnityEngine.Transform::get_worldToLocalMatrix_Injected")]
    public static void ToLocalMatrix(Transform t, out Matrix4x4 r)
    {
        var at = ToLocal(t, Vector3.zero); r = Matrix4x4.identity;
        for (var c = 0; c < 3; c++) { var axis = Vector3.zero; axis[c] = 1f; var to = ToLocal(t, axis) - at; for (var k = 0; k < 3; k++) r[k, c] = to[k]; r[c, 3] = at[c]; }
    }
    [Native("UnityEngine.Matrix4x4::Inverse_Injected")]
    public static void Inverse(ref Matrix4x4 m, out Matrix4x4 r)
    {
        // Gauss and Jordan, on the matrix beside the one that changes nothing.
        var a = new double[4, 8];
        for (var i = 0; i < 4; i++) { for (var k = 0; k < 4; k++) a[i, k] = m[i, k]; a[i, 4 + i] = 1; }
        for (var i = 0; i < 4; i++)
        {
            var best = i; for (var k = i + 1; k < 4; k++) if (Math.Abs(a[k, i]) > Math.Abs(a[best, i])) best = k;
            for (var k = 0; k < 8; k++) { var held = a[i, k]; a[i, k] = a[best, k]; a[best, k] = held; }
            var by = a[i, i]; for (var k = 0; k < 8; k++) a[i, k] /= by;
            for (var j = 0; j < 4; j++) if (j != i) { var times = a[j, i]; for (var k = 0; k < 8; k++) a[j, k] -= times * a[i, k]; }
        }
        r = Matrix4x4.identity; for (var i = 0; i < 4; i++) for (var k = 0; k < 4; k++) r[i, k] = (float)a[i, 4 + k];
    }

    // ---- Pictures: read, never seen ----

    [Native("UnityEngine.Texture2D::Internal_CreateImpl")]
    public static bool NewTexture(Texture2D mono, int w, int h, UnityEngine.Experimental.Rendering.GraphicsFormat format, UnityEngine.Experimental.Rendering.TextureCreationFlags flags, IntPtr nativeTex) => true;
    [Native("UnityEngine.SystemInfo::SupportsTextureFormatNative")] public static bool SupportsFormat(TextureFormat format) => true;
    [Native("UnityEngine.Experimental.Rendering.GraphicsFormatUtility::IsCompressedTextureFormat")] public static bool IsCompressed(TextureFormat format) => false;
    [Native("UnityEngine.Experimental.Rendering.GraphicsFormatUtility::GetGraphicsFormat_Native_TextureFormat")]
    public static UnityEngine.Experimental.Rendering.GraphicsFormat FormatOf(TextureFormat format, bool isSRGB) => UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm;
    private static readonly ConditionalWeakTable<Texture, int[]> PictureSizes = new ConditionalWeakTable<Texture, int[]>();
    [Native("UnityEngine.ImageConversion::LoadImage")]
    public static bool LoadImage(Texture2D tex, byte[] data, bool markNonReadable)
    {
        // A picture that cannot be decoded is refused, as by Unity.
        try
        {
            using (var picture = System.Drawing.Image.FromStream(new System.IO.MemoryStream(data), false, true))
            {
                PictureSizes.Remove(tex);
                PictureSizes.Add(tex, new[] { picture.Width, picture.Height });
                return true;
            }
        }
        catch (ArgumentException) { return false; }
    }
    [Native("UnityEngine.Texture::GetDataWidth")] public static int PictureWidth(Texture t) { int[] size; return PictureSizes.TryGetValue(t, out size) ? size[0] : 0; }
    [Native("UnityEngine.Texture::GetDataHeight")] public static int PictureHeight(Texture t) { int[] size; return PictureSizes.TryGetValue(t, out size) ? size[1] : 0; }
    private static readonly ConditionalWeakTable<Sprite, Texture2D> Pictures = new ConditionalWeakTable<Sprite, Texture2D>();
    [Native("UnityEngine.Sprite::get_texture")] public static Texture2D PictureOf(Sprite s) { Texture2D picture; return Pictures.TryGetValue(s, out picture) ? picture : null; }

    [Native("UnityEngine.Sprite::CreateSprite_Injected")]
    public static Sprite NewSprite(Texture2D texture, ref Rect rect, ref Vector2 pivot, float pixelsPerUnit, uint extrude, SpriteMeshType meshType, ref Vector4 border, bool generateFallbackPhysicsShape)
    {
        var sprite = (Sprite)Create(typeof(Sprite));
        Pictures.Add(sprite, texture);
        return sprite;
    }

    // ---- Boxes ----

    [Native("UnityEngine.Bounds::Contains_Injected")]
    public static bool Contains(ref Bounds box, ref Vector3 point) => SqrDistance(ref box, ref point) == 0;

    [Native("UnityEngine.Bounds::SqrDistance_Injected")]
    public static float SqrDistance(ref Bounds box, ref Vector3 point)
    {
        Vector3 nearest;
        ClosestPoint(ref box, ref point, out nearest);
        return (nearest - point).sqrMagnitude;
    }

    [Native("UnityEngine.Bounds::ClosestPoint_Injected")]
    public static void ClosestPoint(ref Bounds box, ref Vector3 point, out Vector3 nearest) => nearest = Vector3.Max(box.min, Vector3.Min(box.max, point));

    // ---- The ground: flat, at height zero ----

    [Native("UnityEngine.PhysicsScene::Internal_Raycast_Injected")]
    public static bool Raycast(ref PhysicsScene scene, ref Ray ray, float distance, ref RaycastHit hit, int layers, QueryTriggerInteraction triggers)
    {
        if (ray.direction.y >= 0 || ray.origin.y < 0) return false;
        var length = -ray.origin.y / ray.direction.y;
        if (length > distance) return false;
        hit = new RaycastHit { point = ray.GetPoint(length), normal = Vector3.up, distance = length };
        return true;
    }

    // ---- Mathematics ----

    private static Quaternion Around(Vector3 axis, double radians)
    {
        var unit = axis.normalized;
        var sine = (float)Math.Sin(radians / 2);
        return new Quaternion(unit.x * sine, unit.y * sine, unit.z * sine, (float)Math.Cos(radians / 2));
    }

    private static double ArcCosine(double value) => Math.Acos(Math.Max(-1, Math.Min(1, value)));

    [Native("UnityEngine.Quaternion::AngleAxis_Injected")] public static void AngleAxis(float degrees, ref Vector3 axis, out Quaternion r) => r = Around(axis, degrees * Mathf.Deg2Rad);
    [Native("UnityEngine.Quaternion::FromToRotation_Injected")]
    public static void FromTo(ref Vector3 from, ref Vector3 to, out Quaternion r)
    {
        var axis = Vector3.Cross(from, to);
        var opposite = Vector3.Dot(from, to) < 0;
        if (axis.sqrMagnitude < 1e-10f) axis = opposite ? Vector3.Cross(from, Mathf.Abs(from.x) > Mathf.Abs(from.y) ? Vector3.up : Vector3.right) : Vector3.up;
        r = Around(axis, Vector3.Angle(from, to) * Mathf.Deg2Rad);
    }
    [Native("UnityEngine.Quaternion::Inverse_Injected")] public static void Inverse(ref Quaternion q, out Quaternion r) => r = Opposite(q);
    [Native("UnityEngine.Quaternion::Internal_FromEulerRad_Injected")] public static void FromEuler(ref Vector3 e, out Quaternion r) => r = Around(Vector3.up, e.y) * Around(Vector3.right, e.x) * Around(Vector3.forward, e.z);

    [Native("UnityEngine.Quaternion::Internal_ToEulerRad_Injected")]
    public static void ToEuler(ref Quaternion q, out Vector3 r)
    {
        var forward = q * Vector3.forward;
        var x = (float)(ArcCosine(forward.y) - Math.PI / 2);
        var y = (float)Math.Atan2(forward.x, forward.z);
        var up = Opposite(Around(Vector3.up, y) * Around(Vector3.right, x)) * (q * Vector3.up);
        r = new Vector3(x, y, (float)Math.Atan2(-up.x, up.y));
    }

    [Native("UnityEngine.Quaternion::LookRotation_Injected")]
    public static void LookRotation(ref Vector3 forward, ref Vector3 up, out Quaternion r)
    {
        var level = Math.Sqrt(forward.x * forward.x + forward.z * forward.z);
        r = Around(Vector3.up, Math.Atan2(forward.x, forward.z)) * Around(Vector3.right, Math.Atan2(-forward.y, level));
    }

    [Native("UnityEngine.Quaternion::Slerp_Injected")]
    public static void Slerp(ref Quaternion a, ref Quaternion b, float t, out Quaternion r)
    {
        var turn = Opposite(a) * b;
        if (turn.w < 0) turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w);
        var axis = new Vector3(turn.x, turn.y, turn.z);
        r = axis.sqrMagnitude < 1e-12f ? b : a * Around(axis, 2 * ArcCosine(turn.w) * Mathf.Clamp01(t));
    }

    [Native("UnityEngine.Vector3::RotateTowards_Injected")]
    public static void RotateTowards(ref Vector3 current, ref Vector3 target, float maxRadians, float maxLength, out Vector3 r)
    {
        float from = current.magnitude, to = target.magnitude;
        if (from < 1e-6f || to < 1e-6f) { r = Vector3.MoveTowards(current, target, maxLength); return; }
        var length = Mathf.MoveTowards(from, to, maxLength);
        if (ArcCosine(Vector3.Dot(current, target) / (from * to)) <= maxRadians) { r = target / to * length; return; }
        var axis = Vector3.Cross(current, target);
        r = Around(axis.sqrMagnitude < 1e-9f ? Vector3.up : axis, maxRadians) * (current / from) * length;
    }

    [Native("UnityEngine.Random::Range(System.Single,System.Single)")] public static float RandomRange(float low, float high) => low + (high - low) * (float)Dice.NextDouble();
    [Native("UnityEngine.Random::RandomRangeInt")] public static int RandomRange(int low, int high) => high <= low ? low : Dice.Next(low, high);
    [Native("UnityEngine.Random::get_value")] public static float RandomValue() => (float)Dice.NextDouble();

    // ---- Clock and application ----

    [Native("UnityEngine.Time::get_time")] public static float Time() => Now;
    [Native("UnityEngine.Time::get_unscaledTime")] public static float UnscaledTime() => Now;
    [Native("UnityEngine.Time::get_realtimeSinceStartup")] public static float RealTime() => Now;
    [Native("UnityEngine.Time::get_deltaTime")] public static float DeltaTime() => Delta;
    [Native("UnityEngine.Time::get_unscaledDeltaTime")] public static float UnscaledDeltaTime() => Delta;
    [Native("UnityEngine.Time::get_timeScale")] public static float TimeScale() => 1f;
    [Native("UnityEngine.Time::get_frameCount")] public static int FrameCount() => Frame;
    [Native("UnityEngine.Application::get_isPlaying")] public static bool IsPlaying() => true;
    [Native("UnityEngine.Application::get_persistentDataPath")] public static string PersistentDataPath() => DataFolder + "/persistent";
    [Native("UnityEngine.Application::get_dataPath")] public static string DataPath() => DataFolder + "/Kingmaker_Data";
    [Native("UnityEngine.Application::get_streamingAssetsPath")] public static string StreamingAssetsPath() => DataFolder + "/Kingmaker_Data/StreamingAssets";
    [Native("UnityEngine.Application::get_unityVersion")] public static string UnityVersion() => "2018.4.10f1";
    [Native("UnityEngine.Application::get_version")] public static string GameVersion() => "2.1.7b";
}
