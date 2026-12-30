using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using KingmakerMountedCombat.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;

// MMR-01 production seat attachment harness (reviews R1-F12, R5-F3, R5-F4). The facade's RiderMovementAgent keeps the rider
// root on the owned position anchor as production's does (InitialConfiguration in Configure, then every frame before the
// adapter's LateUpdate), the Horse Chest may animate per frame, and Unity's Time.deltaTime and the native AnimationManager's
// Disabled flag are facades so paused (time scale 0) and disabled animation can be driven. The ACTUAL KingmakerMountedPairRuntime attach/restore/
// replacement members and the ACTUAL MountedRiderPoseAdapter rig resolution, baseline lease, saddle calibration, frame,
// seat and deconfiguration members are spliced in by scripts/Test-MountedAlpha2SeatAttachment.ps1 and compiled with the
// real Domain sources (ScopedTransformAttachmentLease, ScopedPoseBaselineLease, AnimatedSaddlePosition,
// AnimatedSaddleCalibration with SettledSeatSampler, MountedRiderPoseProfile, PoseVector3) and the actual
// SupportedMountedProfile settled-seat expression. Only Unity itself is a facade: the hierarchy semantics of AttachmentSlotRuntimeTemplate.cs plus
// translation-only world positions. ApplyPose is actual (profile pelvis offsets, the animated seat, then the legs); the one
// adapter member that is not actual is ApplyLeg (two-bone leg IK needs Unity rotation math): its stub counts calls and keeps the legs it was given. The
// native animation stages the rest predicate reads (no locomotion handle, zero weight, the contributing idle) follow the
// installed contract pinned by Test-MmrHorseSeatNativeContract.ps1. Offline evidence only: it
// proves the attachment wiring and seat arithmetic, never the rendered pose.

namespace UnityEngine
{
    public enum HideFlags { None = 0, HideAndDontSave = 61 }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0f, 0f, 0f);
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(float scale, Vector3 a) => new Vector3(a.x * scale, a.y * scale, a.z * scale);
        public static Vector3 operator *(Vector3 a, float scale) => new Vector3(a.x * scale, a.y * scale, a.z * scale);
        public static float Distance(Vector3 a, Vector3 b) { var d = a - b; return (float)Math.Sqrt(d.x * d.x + d.y * d.y + d.z * d.z); }
        public override string ToString() => "(" + x + "," + y + "," + z + ")";
    }

    public struct Quaternion
    {
        public float yaw;
        public static Quaternion identity => new Quaternion();
        public static Quaternion Euler(Vector3 euler) => new Quaternion { yaw = euler.y };
        public static Quaternion AngleAxis(float angle, Vector3 axis) => new Quaternion { yaw = angle * axis.y };
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion { yaw = a.yaw + b.yaw };
        public static float Angle(Quaternion a, Quaternion b) => Math.Abs(a.yaw - b.yaw);
    }

    public class Object
    {
        private static int nextId;
        internal readonly int id = ++nextId;
        internal bool destroyed;
        public string name { get; set; }
        public HideFlags hideFlags { get; set; }
        public int GetInstanceID() => id;
        private static bool IsNull(Object value) => ReferenceEquals(value, null) || value.destroyed;
        private static bool CompareBaseObjects(Object a, Object b)
        {
            var aNull = IsNull(a); var bNull = IsNull(b);
            if (aNull || bNull) return aNull && bNull;
            return a.id == b.id;
        }
        public static bool operator ==(Object a, Object b) => CompareBaseObjects(a, b);
        public static bool operator !=(Object a, Object b) => !CompareBaseObjects(a, b);
        public static implicit operator bool(Object value) => !IsNull(value);
        public override bool Equals(object other)
        {
            var otherObject = other as Object;
            if (otherObject == null && other != null && !(other is Object)) return false;
            return CompareBaseObjects(this, otherObject);
        }
        public override int GetHashCode() => id;
        public static void Destroy(Object target) => Engine.Destroy(target);
        public static void DontDestroyOnLoad(Object target) => Engine.DontDestroyOnLoad(target);
    }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> components = new List<Component>();
        public GameObject(string name)
        {
            this.name = name;
            transform = new Transform(this);
            components.Add(transform);
            activeSelf = true;
            Engine.AddRoot(transform, Engine.Active);
        }
        public Transform transform { get; }
        public bool activeSelf { get; private set; }
        public void SetActive(bool value) { activeSelf = value; }
        public SceneManagement.Scene scene => Engine.SceneOf(transform);
        public T AddComponent<T>() where T : Component, new()
        {
            var component = new T();
            component.Bind(this);
            components.Add(component);
            return component;
        }
        public T[] GetComponents<T>() where T : Component => components.Where(item => item is T && !item.destroyed).Cast<T>().ToArray();
        public void GetComponents<T>(List<T> results) where T : Component { results.AddRange(GetComponents<T>()); }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; private set; }
        public Transform transform => gameObject.transform;
        internal void Bind(GameObject owner) { gameObject = owner; name = owner.name; }
        public T[] GetComponents<T>() where T : Component => gameObject.GetComponents<T>();
        public void GetComponents<T>(List<T> results) where T : Component => gameObject.GetComponents(results);
    }

    public class Behaviour : Component
    {
        public bool enabled { get; set; } = true;
        public bool isActiveAndEnabled => enabled && gameObject.activeSelf;
    }

    // Unity's frame delta: 0 while Kingmaker's pause suspends Time.timeScale (TimeController.Suspend).
    public static class Time
    {
        public static float deltaTime = 1f / 60f;
        public static float unscaledDeltaTime = 1f / 60f;
    }

    // The installed Unity enum the adapter compares (Kingmaker sets AlwaysAnimate for every unit view).
    public enum AnimatorCullingMode { AlwaysAnimate = 0, CullUpdateTransforms = 1, CullCompletely = 2 }

    public class MonoBehaviour : Behaviour { }

    public sealed class Transform : Component
    {
        internal Transform parentNode;
        internal readonly List<Transform> children = new List<Transform>();
        internal int rootScene;
        internal int failSiblingWrites;
        internal Transform(GameObject owner) { Bind(owner); }
        public Transform parent => parentNode;
        public int childCount => children.Count;
        public Transform GetChild(int index) => children[index];
        // Hierarchy of translations and scales (MMR-01 seat harness): a world position is the parent's world position plus the local
        // position at the parent's world scale, as Unity's for unrotated parents. Rotation stays per node, unchained.
        private Vector3 local;
        public Vector3 localPosition { get { return local; } set { local = value; } }
        public Vector3 position
        {
            get { return parentNode == null ? local : parentNode.TransformPoint(local); }
            set { local = parentNode == null ? value : parentNode.InverseTransformPoint(value); }
        }
        public Quaternion rotation { get; set; }
        public Vector3 localScale { get; set; } = Vector3.one;
        public Vector3 lossyScale => parentNode == null ? localScale : Times(parentNode.lossyScale, localScale);
        private static Vector3 Times(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        private static Vector3 Over(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);
        public Quaternion localRotation { get; set; }
        public Vector3 TransformPoint(Vector3 point) => position + Times(lossyScale, point);
        public Vector3 InverseTransformPoint(Vector3 point) => Over(point - position, lossyScale);
        // Unrotated in this double: a direction is the same in every frame.
        public Vector3 TransformDirection(Vector3 direction) => direction;
        public Vector3 InverseTransformDirection(Vector3 direction) => direction;
        public bool IsChildOf(Transform parent)
        {
            for (var node = this; node != null; node = node.parentNode) if (ReferenceEquals(node, parent)) return true;
            return false;
        }
        public void SetParent(Transform parent, bool worldPositionStays)
        {
            var world = position; var size = lossyScale;
            Engine.SetParent(this, parent);
            if (worldPositionStays) { localScale = parentNode == null ? size : Over(size, parentNode.lossyScale); position = world; }
        }
        // The game's own player keeps no order of scene roots: a parentless transform always reads 0, and placing it does nothing.
        public int GetSiblingIndex() => parentNode == null ? 0 : Engine.Container(this).IndexOf(this);
        public void SetSiblingIndex(int index)
        {
            if (failSiblingWrites > 0) { failSiblingWrites--; throw new InvalidOperationException("injected sibling index failure"); }
            if (parentNode == null) return;
            var list = Engine.Container(this);
            list.Remove(this);
            list.Insert(Math.Max(0, Math.Min(index, list.Count)), this);
        }
    }

    internal static class Engine
    {
        internal const int Active = 1, Area = 2, Mounts = 3, DontDestroy = 4;
        internal static readonly Dictionary<int, List<Transform>> Roots = new Dictionary<int, List<Transform>>();
        internal static readonly HashSet<int> Unloaded = new HashSet<int>();
        private static readonly List<Object> pending = new List<Object>();

        internal static void Reset()
        {
            Roots.Clear();
            Unloaded.Clear();
            pending.Clear();
            foreach (var handle in new[] { Active, Area, Mounts, DontDestroy }) Roots[handle] = new List<Transform>();
            KingmakerMountedCombat.Integration.Game.Instance.DynamicRoot = new GameObject("[dynamic objects]").transform;
        }

        internal static List<Transform> SceneRoots(int handle) => Roots[handle];

        internal static void AddRoot(Transform transform, int scene)
        {
            transform.parentNode = null;
            transform.rootScene = scene;
            Roots[scene].Add(transform);
        }

        internal static SceneManagement.Scene SceneOf(Transform transform)
        {
            var root = transform;
            while (root.parentNode != null) root = root.parentNode;
            return new SceneManagement.Scene(root.rootScene);
        }

        internal static List<Transform> Container(Transform transform) =>
            transform.parentNode != null ? transform.parentNode.children : Roots[transform.rootScene];

        internal static void SetParent(Transform transform, Transform parent)
        {
            if (transform.destroyed) throw new InvalidOperationException("MissingReferenceException: " + transform.name);
            if (ReferenceEquals(parent, null) ? transform.parentNode == null : ReferenceEquals(parent, transform.parentNode)) return;
            if (!ReferenceEquals(parent, null) && parent.destroyed) throw new InvalidOperationException("Destroyed parent.");
            var scene = SceneOf(transform).handle;
            Container(transform).Remove(transform);
            if (ReferenceEquals(parent, null))
            {
                AddRoot(transform, scene);
                return;
            }
            transform.parentNode = parent;
            parent.children.Add(transform);
        }

        internal static void MoveToScene(GameObject gameObject, SceneManagement.Scene scene)
        {
            var transform = gameObject.transform;
            if (transform.parentNode != null) throw new ArgumentException("Gameobject is not a root in a scene");
            if (transform.rootScene == scene.handle) return;
            Roots[transform.rootScene].Remove(transform);
            AddRoot(transform, scene.handle);
        }

        internal static void DontDestroyOnLoad(Object target)
        {
            var gameObject = target as GameObject ?? (target as Component)?.gameObject;
            if (gameObject.transform.parentNode != null) throw new InvalidOperationException("DontDestroyOnLoad only works for root GameObjects.");
            MoveToScene(gameObject, new SceneManagement.Scene(DontDestroy));
        }

        internal static void Destroy(Object target)
        {
            if (!ReferenceEquals(target, null) && !target.destroyed && !pending.Contains(target)) pending.Add(target);
        }

        internal static void EndOfFrame()
        {
            foreach (var target in pending.ToArray())
            {
                var gameObject = target as GameObject;
                if (gameObject != null)
                {
                    Container(gameObject.transform).Remove(gameObject.transform);
                    DestroyHierarchy(gameObject.transform);
                }
                else
                {
                    target.destroyed = true;
                    ((Component)target).gameObject.components.Remove((Component)target);
                }
            }
            pending.Clear();
        }

        private static void DestroyHierarchy(Transform transform)
        {
            foreach (var child in transform.children.ToArray()) DestroyHierarchy(child);
            transform.gameObject.destroyed = true;
            foreach (var component in transform.gameObject.components) component.destroyed = true;
        }
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        private readonly int value;
        internal Scene(int handle) { value = handle; }
        public int handle => value;
        public int rootCount => Engine.SceneRoots(value).Count;
        public bool IsValid() => Engine.Roots.ContainsKey(value);
        public bool isLoaded => IsValid() && !Engine.Unloaded.Contains(value);
        public static bool operator ==(Scene a, Scene b) => a.value == b.value;
        public static bool operator !=(Scene a, Scene b) => a.value != b.value;
        public override bool Equals(object other) => other is Scene && ((Scene)other).value == value;
        public override int GetHashCode() => value;
    }

    public static class SceneManager
    {
        public static void MoveGameObjectToScene(GameObject gameObject, Scene scene) => Engine.MoveToScene(gameObject, scene);
    }
}

namespace KingmakerMountedCombat.Logging
{
    internal interface IModLogger { void Info(string message); void Warning(string message); }
}

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed class DiagnosticSettings
    {
        public float RiderOffsetX, RiderOffsetY, RiderOffsetZ, RiderYawDegrees;
    }

    internal static class SixPairAttachmentObservation
    {
        internal static bool IsActive;
        internal static void Record(string phase, string rider, Transform node, Transform capturedParent, int capturedIndex, Transform anchor) { }
    }
}

namespace KingmakerMountedCombat.Integration
{
    using KingmakerMountedCombat.Diagnostics;
    using KingmakerMountedCombat.Logging;

    // Facade of the native humanoid surface the adapter reads: a live Animator and the CharacterAvatar under which the rig is.
    // Mirror: the game sets it once, when it builds the view of a left-handed unit, and then draws that whole body mirrored.
    internal sealed class Character : MonoBehaviour { public bool Mirror { get; set; } }

    // Facade of the native UnitAnimationManager surface the adapter reads, with the installed member shapes: Disabled,
    // enabled/active as a Behaviour, its Animator (enabled, cullingMode), its PlayableGraph (IsValid, IsPlaying),
    // CanRunIdleAction and ActiveAnimations (Handle.IsReleased, Handle.Action.IsAdditive, GetWeight). CanRunIdleAction is
    // modelled on the installed IL pinned by Test-MmrHorseSeatNativeContract.ps1 (Speed <= 0 and no active action other than
    // the locomotion handle, an additive or a released one); the harness drives its inputs, not its result.
    internal sealed class HarnessAnimationManager : MonoBehaviour
    {
        public bool Disabled { get; set; }
        public HarnessAnimator Animator { get; } = new HarnessAnimator();
        public bool GraphPlaying = true;
        public HarnessPlayableGraph PlayableGraph => new HarnessPlayableGraph(GraphPlaying);
        public float Speed;
        public bool ActionActive;
        public bool CanRunIdleAction() => !(Speed > 0f) && !ActionActive;
        public float BlendingOutWeight;
        // PR-3 R1-F1: the installed stages before the resting animation contributes (see BaseStage).
        public BaseStage Stage;
        public List<HarnessAnimation> ActiveAnimations
        {
            get
            {
                switch (Stage)
                {
                    case BaseStage.Absent: return new List<HarnessAnimation>();
                    case BaseStage.ZeroWeight: return new List<HarnessAnimation> { new HarnessAnimation(new HarnessHandle(false, false), 0f) };
                    case BaseStage.NullAction: return new List<HarnessAnimation> { new HarnessAnimation(new HarnessHandle(false, false, UnitAnimationType.LocoMotion, false), 1f) };
                    case BaseStage.NonLocomotion: return new List<HarnessAnimation> { new HarnessAnimation(new HarnessHandle(false, false, UnitAnimationType.Clip), 1f) };
                    case BaseStage.Stale:
                        // The handle's earlier composition still at weight, then the composition that replaced it (its ActiveAnimation) at zero.
                        var replaced = new HarnessHandle(false, false);
                        var earlier = new HarnessAnimation(replaced, 1f);
                        var current = new HarnessAnimation(replaced, 0f);
                        return new List<HarnessAnimation> { earlier, current };
                }
                return BlendingOutWeight > 0f
                    ? new List<HarnessAnimation> { HarnessAnimation.Locomotion, new HarnessAnimation(new HarnessHandle(true, false), BlendingOutWeight) }
                    : new List<HarnessAnimation> { HarnessAnimation.Locomotion };
            }
        }
    }

    internal sealed class HarnessAnimator
    {
        public bool enabled = true;
        public bool isActiveAndEnabled => enabled;
        public UnityEngine.AnimatorCullingMode cullingMode = UnityEngine.AnimatorCullingMode.AlwaysAnimate;
    }

    internal struct HarnessPlayableGraph
    {
        private readonly bool playing;
        public HarnessPlayableGraph(bool playing) { this.playing = playing; }
        public bool IsValid() => true;
        public bool IsPlaying() => playing;
    }

    // Installed stages of the native resting animation (Test-MmrHorseSeatNativeContract.ps1): Absent, before TickInternal binds an
    // AnimationSet and executes the locomotion handle; ZeroWeight, the idle composition added (handle.ActiveAnimation set) at the
    // start of its TransitionIn; Contributing, its weight ramped above zero. NullAction, NonLocomotion and Stale are the shapes the
    // predicate must not count: an unreleased handle without an action, a non-locomotion base action, and a composition its
    // locomotion handle has replaced.
    internal enum BaseStage { Contributing, Absent, ZeroWeight, NullAction, NonLocomotion, Stale }
    internal enum UnitAnimationType { Clip = 0, LocoMotion = 1 }
    internal class UnitAnimationAction { public bool IsAdditive; public UnitAnimationType Type; }

    internal sealed class HarnessHandle
    {
        public HarnessHandle(bool released, bool additive, UnitAnimationType type = UnitAnimationType.LocoMotion, bool hasAction = true)
        {
            IsReleased = released;
            Action = hasAction ? new UnitAnimationAction { IsAdditive = additive, Type = type } : null;
        }
        public bool IsReleased { get; }
        public UnitAnimationAction Action { get; }
        public HarnessAnimation ActiveAnimation { get; set; }
    }

    internal sealed class HarnessAnimation
    {
        public static readonly HarnessAnimation Locomotion = new HarnessAnimation(new HarnessHandle(false, false), 1f);
        private readonly float weight;
        // The handle's ActiveAnimation is its latest composition (installed AddAnimationClip sets it on each add).
        public HarnessAnimation(HarnessHandle handle, float weight) { Handle = handle; this.weight = weight; handle.ActiveAnimation = this; }
        public HarnessHandle Handle { get; }
        public float GetWeight() => weight;
    }

    internal sealed class UnitEntityView : MonoBehaviour
    {
        public object Animator => this;
        public Vector3 OriginalScale => Vector3.one;
        public float SizeScale = 1f;
        public float GetSizeScale() => SizeScale;
        public Character CharacterAvatar { get; set; }
        public HarnessAnimationManager AnimationManager { get; set; }
    }

    internal sealed class UnitEntityData
    {
        internal UnitEntityData(string id) { UniqueId = id; }
        public string UniqueId { get; }
        public UnitEntityView View { get; set; }
    }

    // Facade of the one native member the runtime reads: the root native places the views of the units it creates under.
    internal sealed class Game
    {
        internal static Game Instance = new Game();
        public Transform DynamicRoot { get; set; }
    }

    internal sealed class MountedPair
    {
        internal MountedPair(string rider, string mount) { RiderId = rider; MountId = mount; }
        public string RiderId { get; }
        public string MountId { get; }
    }

    internal sealed class DeclaredSmallRiderBody { }

    internal static class SupportedMountedProfiles
    {
        /* HORSE_GUID */
        /* MAMMOTH_GUID */
        internal const string RidingDogBlueprintGuid = "b7a14f25d3c94e0d8e6f1a2c5d90e431";
    }

    // The fields AttachPresentation reads, with the production Horse/Mammoth/Small values supplied by the program; the
    // settled-seat flag is the ACTUAL SupportedMountedProfile.SettlesSeatFromIdlePose expression.
    internal sealed class SupportedMountedProfile
    {
        public string Id, BlueprintGuid, DisplayName, SourceAnchorName;
        public bool UsesDiagnosticMammothOffsets, UsesAnimatedSaddle;
        public PoseVector3 SourceAnchorOffset, RiderEulerOffset, MountRootPositionOffset, AnimatedSeatCorrection;
        public MountedRiderPoseProfile RiderPoseProfile;
        public DeclaredSmallRiderBody SmallRiderBody;
        public BarebackSeatProfile Bareback;
        /* SETTLED_SEAT */
        /* SHORT_LEG_SEAT */
        /* OUTGROWN_SADDLE */
        /* RESTING_SEAT */
        /* GROWN_BACK */
        /* ORDINARY_SCALE */
    }

    internal sealed class SmallRiderRigCompletion : IDisposable
    {
        internal static int Live;
        internal SmallRiderRigCompletion(Character avatar, IModLogger logger) { Live++; }
        public void Dispose() { Live--; }
    }

    // Production RiderMovementAgent.Synchronize writes the rider root to anchor.TransformPoint(offset) at configuration and in
    // its own Update/LateUpdate, before the pose adapter's LateUpdate (execution order 32000).
    internal sealed class RiderMovementAgent : MonoBehaviour
    {
        internal int Deconfigures;
        private Transform anchor;
        private Vector3 anchorOffset;
        public void Configure(UnitEntityData mount, Transform mountAnchor, Vector3 offset, Vector3 euler)
        {
            anchor = mountAnchor; anchorOffset = offset; Sync();
        }
        internal void Sync() { if (anchor != null) transform.position = anchor.TransformPoint(anchorOffset); }
        public void Deconfigure() { Deconfigures++; anchor = null; }
    }

    internal sealed class MountedRiderPoseAdapter : MonoBehaviour
    {
        /* ADAPTER_STATE */
        /* ADAPTER_RESTORE_STATE */
        /* ADAPTER_RESIDUE */
        /* ADAPTER_CONFIGURE */
        /* ADAPTER_PRIME */
        /* ADAPTER_SADDLE */
        /* ADAPTER_CALIBRATION */
        /* ADAPTER_SETTLE */
        /* ADAPTER_NORMALIZED */
        /* ADAPTER_ADVANCE */
        /* ADAPTER_REST */
        /* ADAPTER_NOTIFY */
        /* ADAPTER_SCALE */
        /* ADAPTER_FOLLOW_SIZE */
        /* ADAPTER_GROWN_ANCHOR */
        /* ADAPTER_SEAT_ON_BONE */
        /* ADAPTER_BAREBACK_CONFIGURE */
        /* ADAPTER_MOUNT_SCALE */
        /* ADAPTER_THIGH_LENGTH */
        /* ADAPTER_LEG_LENGTH */
        /* ADAPTER_HIP_WIDTH */
        /* ADAPTER_ANCHOR_WORLD_SCALE */
        /* ADAPTER_BAREBACK_ANCHOR */
        /* ADAPTER_BAREBACK_FIRST_ANCHOR */
        /* ADAPTER_BAREBACK_SEAT */
        /* ADAPTER_SHORT_LEG_CONFIGURE */
        /* ADAPTER_OUTGROWN_CONFIGURE */
        /* ADAPTER_SHORT_LEGS */
        /* ADAPTER_MIRRORED */
        /* ADAPTER_OWN_SIDE */
        /* ADAPTER_OBSERVE_BACK */
        /* ADAPTER_SEAT_HIPS */
        /* ADAPTER_HIP_CENTRE */
        /* ADAPTER_RESIDUAL */
        /* ADAPTER_DECONFIGURE */
        /* ADAPTER_UPDATE */
        /* ADAPTER_LATE_UPDATE */
        /* ADAPTER_SEAT */
        /* ADAPTER_VALIDATE */
        /* ADAPTER_LATCH */
        /* ADAPTER_RESOLVE */
        /* ADAPTER_RESOLVE_LEG */
        /* ADAPTER_FIND_UNIQUE */
        /* ADAPTER_FIND */
        /* ADAPTER_TO_POSE */
        /* ADAPTER_TO_UNITY */
        /* ADAPTER_TICKS */
        /* ADAPTER_CREATE_LEASE */
        /* ADAPTER_LEG_BINDING */
        /* ADAPTER_VECTOR_COMPARER */
        /* ADAPTER_QUATERNION_COMPARER */

        /* ADAPTER_APPLY_POSE */
        // Harness stub (not actual): the two-bone leg IK needs Unity rotation math; it is counted, in the actual ApplyPose order.
        internal int HarnessLegWrites;
        internal readonly System.Collections.Generic.Dictionary<string, MountedRiderLegPoseProfile> HarnessLegs = new System.Collections.Generic.Dictionary<string, MountedRiderLegPoseProfile>();
        private void ApplyLeg(LegBinding binding, MountedRiderLegPoseProfile legProfile) { HarnessLegWrites++; HarnessLegs[legProfile.ThighBoneName] = legProfile; }

        // One engine frame: Update before the animator, the animator's own pelvis write, then LateUpdate.
        internal void HarnessFrame(Action animator)
        {
            Update();
            animator();
            LateUpdate();
        }
    }

    // Records what the runtime logs, so the seat lines are read from the actual logging path.
    internal sealed class Logger : IModLogger
    {
        internal static readonly List<string> Lines = new List<string>();
        public void Info(string message) { Lines.Add(message); }
        public void Warning(string message) { Lines.Add(message); }
    }

    internal sealed class KingmakerMountedPairRuntime
    {
        private readonly IModLogger logger;
        private readonly DiagnosticSettings settings;
        private readonly ScopedTransformAttachmentLease<Transform, Vector3, Quaternion, Vector3> riderAttachmentLease;
        private UnitEntityData rider;
        private UnitEntityData mount;
        private SupportedMountedProfile supportedProfile;
        private UnitEntityView riderView;
        private UnitEntityView mountView;
        private object riderStockAgent;
        private bool movementAuthorityConfigured;
        private bool mountAiLeaseOwned;
        private bool avoidanceLeaseOwned;
        private bool riderForbidRotationLeaseOwned;
        private RiderMovementAgent riderOverride;
        private bool overrideComponentOwned;
        private bool overrideInstalled;
        private Transform sourceAnchor;
        private GameObject positionAnchorObject;
        private Transform positionAnchor;
        private MountedRiderPoseAdapter poseAdapter;
        private bool poseComponentOwned;
        private bool poseBaselineRestoreVerified;
        private bool replacementRiderViewReleaseVerified;
        private bool presentationConfigured;
        private SmallRiderRigCompletion smallRiderRig;

        /* CONSTRUCTOR */

        // Test seam replacing AcquireMovementAuthority's view and override capture (as the slot harness does).
        internal void Seed(UnitEntityData riderUnit, UnitEntityData mountUnit, SupportedMountedProfile profile)
        {
            rider = riderUnit; mount = mountUnit; supportedProfile = profile;
            riderView = rider.View; mountView = mount.View;
            riderOverride = riderView.gameObject.AddComponent<RiderMovementAgent>();
        }

        internal MountedRiderPoseAdapter PoseAdapter => poseAdapter;
        // Harness: the frame's rider-root synchronization by the movement agent (production order: before the adapter LateUpdate).
        internal void HarnessSync() => riderOverride?.Sync();
        internal bool PoseComponentOwned => poseComponentOwned;
        internal bool ReplacementReleased => replacementRiderViewReleaseVerified;

        /* HAS_RESIDUE */
        /* NO_RESIDUE */
        /* CUSTODY */
        /* ATTACH */
        /* RESTORE */
        /* OBSERVE */
        /* RELEASE_REFERENCES */
        /* RELEASE_REPLACEMENT */
        /* REQUIRE_PAIR */
        /* FIND_TRANSFORM */
        /* TO_UNITY */
        /* NATIVE_ROOT */
        /* SIBLING_CONTAINER */
        /* MOVE_TO_CONTAINER */
        /* CREATE_RESERVATION */
        /* RESERVATION_EXISTS */
        /* DESTROY_RESERVATION */
        /* VECTOR_COMPARER */
        /* QUATERNION_COMPARER */
    }
}

internal static class Program
{
    private static int pass, fail;
    private const float Tolerance = 0.00001f;

    private static void Check(string name, Func<bool> check)
    {
        try
        {
            if (!check()) throw new Exception("predicate false");
            pass++;
            Console.WriteLine("PASS " + name);
        }
        catch (Exception exception)
        {
            fail++;
            Console.WriteLine("FAIL " + name + ": " + exception.GetType().Name + ": " + exception.Message);
        }
    }

    private static bool Near(Vector3 a, Vector3 b) => Vector3.Distance(a, b) <= Tolerance;
    // Settled seats are the mean of a stable window: exact for a stationary idle, within 0.25 mm for a breathing one.
    private const float SeatTolerance = 0.00025f;
    private static bool NearSeat(Vector3 a, Vector3 b) => Vector3.Distance(a, b) <= SeatTolerance;
    // Stable idle variation (a breathing idle, 0.3 mm), used only where variation itself is under test.
    private const float Breath = 0.0003f;
    private static float Breathe(float height, int frame) => height + Breath * (float)Math.Sin(frame * 0.35);
    private static Vector3 U(PoseVector3 value) => new Vector3(value.X, value.Y, value.Z);

    // Production profile values (SupportedMountedProfiles.Horse/Mammoth and a declared Small profile); the compiled values
    // themselves are checked by Test-MountedAlpha2NativeContract.ps1.
    private static KingmakerMountedCombat.Integration.SupportedMountedProfile Horse() => new KingmakerMountedCombat.Integration.SupportedMountedProfile
    {
        Id = "medium-humanoid-horse-v1", BlueprintGuid = KingmakerMountedCombat.Integration.SupportedMountedProfiles.HorseBlueprintGuid,
        DisplayName = "Horse", SourceAnchorName = "Chest",
        MountRootPositionOffset = MountedRiderPoseProfiles.MediumHumanoidOnHorseMountRootPositionOffset,
        UsesAnimatedSaddle = true, AnimatedSeatCorrection = MountedRiderPoseProfiles.HorseAnimatedSeatCorrection,
        RiderPoseProfile = MountedRiderPoseProfiles.MediumHumanoidOnHorse
    };

    private static KingmakerMountedCombat.Integration.SupportedMountedProfile Mammoth() => new KingmakerMountedCombat.Integration.SupportedMountedProfile
    {
        Id = "medium-humanoid-mammoth-v1", BlueprintGuid = "e7aa96d15a45238438ae4cfb476f6bb9", DisplayName = "Mammoth",
        SourceAnchorName = "Spine", MountRootPositionOffset = MountedRiderPoseProfiles.MediumHumanoidOnMammothMountRootPositionOffset,
        UsesDiagnosticMammothOffsets = true, UsesAnimatedSaddle = false, RiderPoseProfile = MountedRiderPoseProfiles.MediumHumanoidOnMammoth
    };

    // Production profile values of the stock Bear (SupportedMountedProfiles.Bear and a declared Small rig on it).
    private static KingmakerMountedCombat.Integration.SupportedMountedProfile Bear(bool small = false) => new KingmakerMountedCombat.Integration.SupportedMountedProfile
    {
        Id = small ? "small-halfling-male-bear-v1" : "medium-humanoid-bear-v1", BlueprintGuid = MountedRiderPoseProfiles.BearBlueprintGuid, DisplayName = "Bear",
        SourceAnchorName = MountedRiderPoseProfiles.BearBack.AnchorBoneName, UsesAnimatedSaddle = false, Bareback = MountedRiderPoseProfiles.BearBack,
        RiderPoseProfile = small ? MountedRiderPoseProfiles.BarebackPose("small-halfling-male-bear-v1") : MountedRiderPoseProfiles.MediumHumanoidOnBear,
        SmallRiderBody = small ? new KingmakerMountedCombat.Integration.DeclaredSmallRiderBody() : null
    };

    private static PoseVector3 HarnessAhead(BarebackSeatProfile back)
    {
        PoseVector3 right, up, forward; BarebackSeatSolver.BackFrame(back.UpInAnchorBone, back.ForwardInAnchorBone, out right, out up, out forward); return forward;
    }

    // A rider whose hip joints are on opposite sides of its pelvis, as a real rig's are (the bareback seat centres their midpoint).
    private const float BarebackThigh = 0.45f, BarebackShin = 0.40f, BarebackHipDrop = 0.10f;
    private static Rider NewStraddlingRider(string id, MountedRiderPoseProfile profile, Vector3 root, float pelvisHeight)
    {
        var rider = NewRider(id, profile, root, pelvisHeight);
        rider.Pelvis.GetChild(0).localPosition = new Vector3(-0.1f, -BarebackHipDrop, 0f);
        rider.Pelvis.GetChild(1).localPosition = new Vector3(0.1f, -BarebackHipDrop, 0f);
        return rider;
    }

    private static readonly PoseVector3 SmallCorrection = new PoseVector3(0f, -0.05f, 0.02f);

    private static KingmakerMountedCombat.Integration.SupportedMountedProfile Small() => new KingmakerMountedCombat.Integration.SupportedMountedProfile
    {
        Id = "small-harness-v1", BlueprintGuid = "small-harness-mount", DisplayName = "Small", SourceAnchorName = "Chest",
        UsesAnimatedSaddle = true, AnimatedSeatCorrection = SmallCorrection,
        RiderPoseProfile = MountedRiderPoseProfiles.MediumHumanoidOnHorse,
        SmallRiderBody = new KingmakerMountedCombat.Integration.DeclaredSmallRiderBody()
    };

    private sealed class Rider
    {
        internal KingmakerMountedCombat.Integration.UnitEntityData Unit;
        internal Transform Pelvis;
    }

    // A rider view with its native humanoid surface: CharacterAvatar > pelvis > thigh > lower leg > foot per side, named by
    // the production pose profile (the adapter's actual rig resolution finds them).
    private static Rider NewRider(string id, MountedRiderPoseProfile profile, Vector3 root, float pelvisHeight)
    {
        var view = new GameObject(id);
        view.transform.SetParent(KingmakerMountedCombat.Integration.Game.Instance.DynamicRoot, true);   // as every view native creates
        view.transform.position = root;
        var avatar = new GameObject(id + "-avatar");
        avatar.transform.SetParent(view.transform, false);
        var pelvis = new GameObject(profile.PelvisBoneName);
        pelvis.transform.SetParent(avatar.transform, false);
        pelvis.transform.localPosition = new Vector3(0f, pelvisHeight, 0f);
        foreach (var leg in new[] { profile.LeftLeg, profile.RightLeg })
        {
            var thigh = new GameObject(leg.ThighBoneName); thigh.transform.SetParent(pelvis.transform, false);
            thigh.transform.localPosition = new Vector3(0.1f, -0.1f, 0f);
            var lower = new GameObject(leg.LowerLegBoneName); lower.transform.SetParent(thigh.transform, false);
            lower.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            var foot = new GameObject(leg.FootBoneName); foot.transform.SetParent(lower.transform, false);
            foot.transform.localPosition = new Vector3(0f, -0.4f, 0f);
        }
        var unit = new KingmakerMountedCombat.Integration.UnitEntityData(id) { View = view.AddComponent<KingmakerMountedCombat.Integration.UnitEntityView>() };
        unit.View.CharacterAvatar = avatar.AddComponent<KingmakerMountedCombat.Integration.Character>();
        unit.View.AnimationManager = view.AddComponent<KingmakerMountedCombat.Integration.HarnessAnimationManager>();
        return new Rider { Unit = unit, Pelvis = pelvis.transform };
    }

    private sealed class Mount
    {
        internal KingmakerMountedCombat.Integration.UnitEntityData Unit;
        internal Transform Root;
        internal Transform Chest;
    }

    // The Chest at rest, where production puts the rider anchor from: only then is the rider root the profile offset under it.
    private static readonly Vector3 ChestLocal = U(MountedRiderPoseProfiles.HorseRestingSeat);

    private static Mount NewMount(string id, string sourceName, Vector3 root)
    {
        var view = new GameObject(id);
        SceneManager.MoveGameObjectToScene(view, new Scene(Engine.Mounts));
        view.transform.position = root;
        // The companion Mammoth is drawn at this scale while it is Large; the Horse and the Bear at 1.
        if (sourceName == MountedRiderPoseProfiles.MammothBack.AnchorBoneName) view.transform.localScale = Vector3.one * MountedRiderPoseProfiles.MammothOrdinaryScale;
        var source = new GameObject(sourceName);
        source.transform.SetParent(view.transform, false);
        source.transform.localPosition = ChestLocal;
        return new Mount { Unit = new KingmakerMountedCombat.Integration.UnitEntityData(id) { View = view.AddComponent<KingmakerMountedCombat.Integration.UnitEntityView>() }, Root = view.transform, Chest = source.transform };
    }

    private static int Adapters(GameObject view) => view.GetComponents<KingmakerMountedCombat.Integration.MountedRiderPoseAdapter>().Length;
    private static int ConfiguredAdapters(GameObject view) =>
        view.GetComponents<KingmakerMountedCombat.Integration.MountedRiderPoseAdapter>().Count(adapter => adapter.IsConfigured);

    // One frame of the full rig: the Horse Chest height (mount-root-local Y), the rider's animated pelvis height, the frame delta
    // (0 = paused: Kingmaker suspends Time.timeScale) and the native state the adapter reads this frame: whether the Animator
    // evaluated (disabled = not), whether an action is active (attack, cast, idle variant), whether the pair moves (animation
    // Speed > 0) and the weight of a released action still blending out.
    private struct RigFrame
    {
        public float Pelvis, ChestY, Delta, Blend;
        public bool Unevaluated, Action, Moving;
        public KingmakerMountedCombat.Integration.BaseStage Stage;
        public RigFrame(float pelvis, float chestY, float delta) { Pelvis = pelvis; ChestY = chestY; Delta = delta; Blend = 0f; Unevaluated = false; Action = false; Moving = false; Stage = KingmakerMountedCombat.Integration.BaseStage.Contributing; }
    }

    private static void Apply(KingmakerMountedCombat.Integration.HarnessAnimationManager manager, RigFrame frame)
    {
        manager.Animator.enabled = !frame.Unevaluated;
        manager.ActionActive = frame.Action;
        manager.Speed = frame.Moving ? 1f : 0f;
        manager.BlendingOutWeight = frame.Blend;
        manager.Stage = frame.Stage;
    }

    // The rider view's native animation manager facade: the nearest UnitEntityView above the pelvis.
    private static KingmakerMountedCombat.Integration.HarnessAnimationManager ManagerOf(Transform pelvis)
    {
        for (var node = pelvis; node != null; node = node.parent)
        {
            var views = node.GetComponents<KingmakerMountedCombat.Integration.UnitEntityView>();
            if (views.Length > 0) return views[0].AnimationManager;
        }
        throw new InvalidOperationException("No rider view above the pelvis.");
    }

    private static void Rest(KingmakerMountedCombat.Integration.HarnessAnimationManager manager) => Apply(manager, new RigFrame(0f, 0f, Dt));

    // Engine frames while mounted: the movement agent keeps the rider root on its anchor, then the animator writes its own
    // pelvis pose before the adapter's LateUpdate. Plain heights are resting frames.
    private static Vector3 Frames(KingmakerMountedCombat.Integration.KingmakerMountedPairRuntime runtime, Transform pelvis, IEnumerable<float> animatedHeights) =>
        Frames(runtime, pelvis, animatedHeights.Select(height => new RigFrame(height, 0f, Dt)));

    private static Vector3 Frames(KingmakerMountedCombat.Integration.KingmakerMountedPairRuntime runtime, Transform pelvis, IEnumerable<RigFrame> frames)
    {
        var manager = ManagerOf(pelvis);
        foreach (var frame in frames)
        {
            Time.deltaTime = frame.Delta;
            Apply(manager, frame);
            var f = frame;
            runtime.PoseAdapter.HarnessFrame(() => { runtime.HarnessSync(); pelvis.localPosition = new Vector3(0f, f.Pelvis, 0f); });
        }
        Time.deltaTime = Dt; Rest(manager);
        return pelvis.position;
    }

    private static Vector3 Drive(KingmakerMountedCombat.Integration.KingmakerMountedPairRuntime runtime, Transform pelvis, Mount mount, IEnumerable<RigFrame> frames)
    {
        var manager = ManagerOf(pelvis);
        foreach (var frame in frames)
        {
            Time.deltaTime = frame.Delta;
            Apply(manager, frame);
            mount.Chest.localPosition = new Vector3(ChestLocal.x, frame.ChestY, ChestLocal.z);
            var f = frame;
            runtime.PoseAdapter.HarnessFrame(() => { runtime.HarnessSync(); pelvis.localPosition = new Vector3(0f, f.Pelvis, 0f); });
        }
        Time.deltaTime = Dt; Rest(manager);
        return pelvis.position;
    }

    private const float Dt = 1f / 60f;
    // A stationary resting pose (no motion at all): the positive case the sampler must accept.
    private static IEnumerable<RigFrame> Rig(float pelvis, float chestY, int frames, float delta = Dt) =>
        Enumerable.Range(0, frames).Select(frame => new RigFrame(pelvis, chestY, delta));

    private static IEnumerable<RigFrame> Breathing(float pelvis, float chestY, int frames) =>
        Enumerable.Range(0, frames).Select(frame => new RigFrame(Breathe(pelvis, frame), chestY, Dt));

    // Not evaluated: the game clock advances but the rider's Animator does not evaluate (the pose stays where it was).
    private static IEnumerable<RigFrame> Unevaluated(float pelvis, float chestY, int frames) =>
        Enumerable.Range(0, frames).Select(frame => new RigFrame(pelvis, chestY, Dt) { Unevaluated = true });

    // An evaluated action pose (attack, cast, idle variant), lightly animated around the held height.
    private static IEnumerable<RigFrame> Acting(float pelvis, float chestY, int frames) =>
        Enumerable.Range(0, frames).Select(frame => new RigFrame(Breathe(pelvis, frame), chestY, Dt) { Action = true });

    private static IEnumerable<float> Hold(float height, int frames) => Enumerable.Repeat(height, frames);

    // A Mount Companion cast: an active action animating for the given frames, then its release blending into a stationary idle.
    private static IEnumerable<RigFrame> CastThenIdle(float cast, float idle, int castFrames, int idleFrames, float chestY = 0f)
    {
        if (chestY == 0f) chestY = ChestLocal.y;
        for (var frame = 0; frame < castFrames; frame++) yield return new RigFrame(cast + 0.04f * (float)Math.Sin(frame * 0.7), chestY, Dt) { Action = true };
        for (var frame = 1; frame <= 10; frame++) yield return new RigFrame(cast + (idle - cast) * frame / 10f, chestY, Dt) { Blend = 1f - frame / 10f + 0.05f };
        for (var frame = 0; frame < idleFrames; frame++) yield return new RigFrame(idle, chestY, Dt);
    }

    private const float IdleHeight = 0.95f;

    // The settled seat is the rider's own idle pelvis (its world position in the anchored rider frame) plus the accepted
    // Horse correction: derived from the rider pose fed to the animator, not from any literal basis.
    private static Vector3 ExpectedSettledSeat(Transform pelvis, float idleHeight) =>
        pelvis.parent.position + new Vector3(0f, idleHeight, 0f) + U(MountedRiderPoseProfiles.MediumHumanoidOnHorse.PelvisPositionOffset) +
        U(MountedRiderPoseProfiles.HorseAnimatedSeatCorrection);

    private static KingmakerMountedCombat.Integration.KingmakerMountedPairRuntime NewRuntime() =>
        new KingmakerMountedCombat.Integration.KingmakerMountedPairRuntime(new KingmakerMountedCombat.Integration.Logger(),
            new KingmakerMountedCombat.Diagnostics.DiagnosticSettings());

    private static KingmakerMountedCombat.Integration.MountedPair PairOf(Rider rider, Mount mount) =>
        new KingmakerMountedCombat.Integration.MountedPair(rider.Unit.UniqueId, mount.Unit.UniqueId);

    private static List<string> SeatLines(string riderId) =>
        KingmakerMountedCombat.Integration.Logger.Lines.Where(line => line.StartsWith("Horse seatCalibration:", StringComparison.Ordinal) &&
            line.Contains("rider=" + riderId + ";")).ToList();

    private static int Main()
    {
        Engine.Reset();
        var mountRoot = new Vector3(10f, 0f, 5f);
        var minimumFrames = (int)Math.Ceiling(SettledSeatSampler.MinimumAnimationSeconds / Dt);
        var settleBudget = (int)Math.Ceiling((SettledSeatSampler.MinimumAnimationSeconds + SettledSeatSampler.StableWindowSeconds) / Dt) + 60;

        Check("first mount from an animated cast pose settles on the rider's own idle pose: provisional then settled seat, both logged", () =>
        {
            var mount = NewMount("horse-a", "Chest", mountRoot);
            var cast = NewRider("rider-cast", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.20f);
            var runtime = NewRuntime();
            runtime.Seed(cast.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(cast, mount));
            var provisional = Frames(runtime, cast.Pelvis, Hold(1.20f, 1));
            var settling = runtime.PoseAdapter.SeatCalibrationSettles && !runtime.PoseAdapter.SeatCalibrationSettled;
            var settled = Frames(runtime, cast.Pelvis, CastThenIdle(1.20f, IdleHeight, minimumFrames + 10, settleBudget));
            var expected = ExpectedSettledSeat(cast.Pelvis, IdleHeight);
            var lines = SeatLines("rider-cast");
            Console.WriteLine("  provisional=" + provisional + " settled=" + settled + " expected=" + expected +
                " frames=" + runtime.PoseAdapter.SeatSettleFrames + " lines=" + string.Join(" | ", lines));
            var ok = settling && runtime.PoseAdapter.SeatCalibrationSettled && NearSeat(settled, expected) && provisional.y - settled.y > 0.2f &&
                runtime.PoseAdapter.SeatSettleFrames > minimumFrames + 10 &&
                lines.Count == 2 && lines[0].Contains("phase=attach") && lines[0].Contains("observedSeatFromSource=") &&
                lines[0].Contains("appliedSeatFromSource=") && lines[1].Contains("phase=settled") && lines[1].Contains("frames=" + runtime.PoseAdapter.SeatSettleFrames) &&
                Math.Abs(runtime.PoseAdapter.CalibrationAppliedSeatFromSource.Y - runtime.PoseAdapter.CalibrationObservedSeatFromSource.Y + 0.25f) < 0.0005f;
            runtime.RestorePresentation(PairOf(cast, mount));
            Engine.EndOfFrame();
            return ok;
        });

        Check("area entry with a high bind pose displays the rider's evaluated idle seat before final calibration", () =>
        {
            var mount = NewMount("horse-entry", "Chest", mountRoot);
            var rider = NewRider("rider-entry", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.25f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var first = Drive(runtime, rider.Pelvis, mount, Unevaluated(1.25f, ChestLocal.y, 1));
            var expected = ExpectedSettledSeat(rider.Pelvis, IdleHeight);
            var early = Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, 2));
            var stillObserving = !runtime.PoseAdapter.SeatCalibrationSettled;
            var duringAction = Drive(runtime, rider.Pelvis, mount, Acting(1.20f, ChestLocal.y, 4));
            var final = Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var ok = first.y - expected.y > 0.2f && stillObserving && NearSeat(early, expected) &&
                NearSeat(duringAction, expected) && runtime.PoseAdapter.SeatCalibrationSettled && NearSeat(final, expected);
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            return ok;
        });

        Check("dismount through the runtime restores the exact pelvis baseline and rider placement and destroys the adapter", () =>
        {
            var mount = NewMount("horse-b", "Chest", mountRoot);
            var rider = NewRider("rider-b", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(8f, 0f, 3f), 0.95f);
            var parent = rider.Unit.View.transform.parent;
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var mounted = Adapters(rider.Unit.View.gameObject) == 1 && runtime.PoseAdapter.IsHealthy &&
                rider.Unit.View.transform.parent != parent;
            Frames(runtime, rider.Pelvis, Hold(0.95f, settleBudget));
            var settled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            return mounted && settled && Near(rider.Pelvis.localPosition, new Vector3(0f, 0.95f, 0f)) &&
                Near(rider.Unit.View.transform.position, new Vector3(8f, 0f, 3f)) && rider.Unit.View.transform.parent == parent &&
                Adapters(rider.Unit.View.gameObject) == 0 && !runtime.HasPresentationAttachmentResidue && runtime.NoPreparedPairResidue;
        });

        Check("first mount (cast), remount from idle at a different baseline and a mounted load's bind-pose first frame settle on one seat, one adapter", () =>
        {
            var mount = NewMount("horse-c", "Chest", mountRoot);
            var rider = NewRider("rider-c", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.25f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var first = Frames(runtime, rider.Pelvis, CastThenIdle(1.25f, IdleHeight, minimumFrames, settleBudget));
            var firstSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            var restoredFirst = Near(rider.Pelvis.localPosition, new Vector3(0f, 1.25f, 0f));
            // Remount from an idle stance with a different pelvis baseline. The facade does not model RiderMovementAgent snapping
            // the rider root to the saddle anchor, so the rider stands where it stood for the first mount (the snap's result).
            rider.Pelvis.localPosition = new Vector3(0f, 0.80f, 0f);
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var remount = Frames(runtime, rider.Pelvis, Hold(IdleHeight, settleBudget));
            var oneAdapter = Adapters(rider.Unit.View.gameObject) == 1 && ConfiguredAdapters(rider.Unit.View.gameObject) == 1 &&
                runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            // A mounted load: the view's first evaluated frame is the bind pose (pelvis high), then the animator's idle.
            rider.Pelvis.localPosition = new Vector3(0f, 1.30f, 0f);
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var load = Frames(runtime, rider.Pelvis, new[] { 1.30f }.Concat(Hold(IdleHeight, settleBudget)));
            var loadSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            var expected = ExpectedSettledSeat(rider.Pelvis, IdleHeight);
            Console.WriteLine("  first=" + first + " remount=" + remount + " load=" + load + " expected=" + expected + " restoredFirst=" + restoredFirst + " firstSettled=" + firstSettled + " oneAdapter=" + oneAdapter + " loadSettled=" + loadSettled);
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            return restoredFirst && firstSettled && oneAdapter && loadSettled && NearSeat(first, remount) && NearSeat(remount, load) && NearSeat(load, expected) &&
                Near(rider.Pelvis.localPosition, new Vector3(0f, 1.30f, 0f)) && Adapters(rider.Unit.View.gameObject) == 0;
        });

        Check("view replacement restores the old view exactly; the new view settles on its own rider-frame idle seat with one configured adapter", () =>
        {
            var mount = NewMount("horse-d", "Chest", mountRoot);
            var rider = NewRider("rider-d", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(7f, 0f, 2f), 0.95f);
            var oldView = rider.Unit.View.gameObject;
            var oldParent = oldView.transform.parent;
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var before = Frames(runtime, rider.Pelvis, Hold(IdleHeight, settleBudget));
            var beforeExpected = ExpectedSettledSeat(rider.Pelvis, IdleHeight);
            // Native Polymorph.TryReplaceView parents the replacement under the old view's parent: the owned anchor.
            var replacement = NewRider("rider-d-replacement", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(0f, 0f, 0f), 1.05f);
            replacement.Unit.View.transform.SetParent(oldView.transform.parent, false);
            var replacementWorld = replacement.Unit.View.transform.position;
            rider.Unit.View = replacement.Unit.View;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            var oldRestored = oldView.transform.parent == oldParent && Near(oldView.transform.position, new Vector3(7f, 0f, 2f)) &&
                Near(rider.Pelvis.localPosition, new Vector3(0f, 0.95f, 0f)) && Adapters(oldView) == 0 && runtime.ReplacementReleased &&
                replacement.Unit.View.transform.parent == oldParent && Near(replacement.Unit.View.transform.position, replacementWorld);
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var after = Frames(runtime, replacement.Pelvis, new[] { 1.05f }.Concat(Hold(IdleHeight, settleBudget)));
            var afterExpected = ExpectedSettledSeat(replacement.Pelvis, IdleHeight);
            Console.WriteLine("  before=" + before + " beforeExpected=" + beforeExpected + " after=" + after + " afterExpected=" + afterExpected);
            var single = ConfiguredAdapters(replacement.Unit.View.gameObject) == 1 && Adapters(replacement.Unit.View.gameObject) == 1 &&
                Adapters(oldView) == 0 && runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            // Each view settles on its own rider-frame idle seat (the facade places the replacement at the anchor, the old view
            // where it stood), so each is compared with its own expected settled seat.
            return oldRestored && single && NearSeat(before, beforeExpected) && NearSeat(after, afterExpected) &&
                Near(replacement.Pelvis.localPosition, new Vector3(0f, 1.05f, 0f)) &&
                !runtime.HasPresentationAttachmentResidue;
        });

        Check("a pose that never holds still keeps the provisional attachment seat and logs that it did not settle", () =>
        {
            var mount = NewMount("horse-g", "Chest", mountRoot);
            var rider = NewRider("rider-g", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.10f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var restless = Enumerable.Range(0, (int)Math.Ceiling(SettledSeatSampler.UnsettledNoticeSeconds / Dt) + 5).Select(frame => (frame % 2) == 0 ? 1.10f : 1.11f);
            var seat = Frames(runtime, rider.Pelvis, restless);
            var expectedProvisional = rider.Pelvis.parent.position + new Vector3(0f, 1.10f, 0f) + U(MountedRiderPoseProfiles.MediumHumanoidOnHorse.PelvisPositionOffset) +
                U(MountedRiderPoseProfiles.HorseAnimatedSeatCorrection);
            var lines = SeatLines("rider-g");
            var noticed = !runtime.PoseAdapter.SeatCalibrationSettled && Near(seat, expectedProvisional) &&
                lines.Count == 2 && lines[1].Contains("phase=unsettled");
            // Not exhausted: a resting idle after the notice still settles, once.
            var later = Frames(runtime, rider.Pelvis, Hold(IdleHeight, settleBudget));
            lines = SeatLines("rider-g");
            var ok = noticed && runtime.PoseAdapter.SeatCalibrationSettled && NearSeat(later, ExpectedSettledSeat(rider.Pelvis, IdleHeight)) &&
                lines.Count == 3 && lines[2].Contains("phase=settled");
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            return ok;
        });

        // R5-F3. The pelvis relative to the Chest once both rigs reach identical idle geometry (Chest at its idle height, rider
        // pelvis at its idle height), in the mount root frame.
        Func<Mount, Rider, Vector3> pelvisFromChest = (m, r) => r.Pelvis.position - m.Chest.position;
        var expectedFromChest = U(MountedRiderPoseProfiles.MediumHumanoidOnHorseMountRootPositionOffset) + new Vector3(0f, IdleHeight, 0f) +
            U(MountedRiderPoseProfiles.MediumHumanoidOnHorse.PelvisPositionOffset) + U(MountedRiderPoseProfiles.HorseAnimatedSeatCorrection);
        Check("R5-F3: two attachments with the Chest at different heights, rider root synchronized as production does, settle on the same pelvis relative to the Chest", () =>
        {
            var mount = NewMount("horse-h", "Chest", mountRoot);
            var rider = NewRider("rider-h", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), IdleHeight);
            var runtime = NewRuntime();
            // First attachment: the Horse breathes in (Chest 6 cm high) in the frame Mount Companion fires.
            mount.Chest.localPosition = ChestLocal + new Vector3(0f, 0.06f, 0f);
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var anchorHigh = rider.Unit.View.transform.position;
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var high = pelvisFromChest(mount, rider);
            var highSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            // Second attachment: the Chest 4 cm low at attachment; afterwards both rigs run the identical idle geometry.
            mount.Chest.localPosition = ChestLocal - new Vector3(0f, 0.04f, 0f);
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var anchorLow = rider.Unit.View.transform.position;
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var low = pelvisFromChest(mount, rider);
            var lowSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            var lines = SeatLines("rider-h");
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            // The rider roots (anchors) are one place since the anchor is put from the Chest's resting place; until 0.3.3 they
            // differed by the 10 cm Chest displacement, which a raw pelvis-minus-current-Chest sample would have carried into the seat.
            var anchorDifference = anchorHigh.y - anchorLow.y;
            Console.WriteLine("  high=" + high + " low=" + low + " expected=" + expectedFromChest + " anchorDifference=" + anchorDifference +
                " lines=" + string.Join(" | ", lines));
            return highSettled && lowSettled && NearSeat(high, low) && NearSeat(high, expectedFromChest) && Math.Abs(anchorDifference) < 0.0001f &&
                lines.Count == 4 && lines.All(line => line.Contains("anchorFromSource=(0.0000,-0.0800,0.0000)")) &&
                Near(rider.Pelvis.localPosition, new Vector3(0f, IdleHeight, 0f));
        });

        Check("R5-F3: after view replacement the new view, attached with yet another Chest height, settles on the same pelvis relative to the Chest", () =>
        {
            var mount = NewMount("horse-i", "Chest", mountRoot);
            var rider = NewRider("rider-i", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(7f, 0f, 2f), IdleHeight);
            var oldView = rider.Unit.View.gameObject;
            var runtime = NewRuntime();
            mount.Chest.localPosition = ChestLocal + new Vector3(0f, 0.05f, 0f);
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var before = pelvisFromChest(mount, rider);
            var replacement = NewRider("rider-i-replacement", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(0f, 0f, 0f), 1.05f);
            replacement.Unit.View.transform.SetParent(oldView.transform.parent, false);
            rider.Unit.View = replacement.Unit.View;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            mount.Chest.localPosition = ChestLocal - new Vector3(0f, 0.03f, 0f);
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, replacement.Pelvis, mount, new[] { new RigFrame(1.05f, ChestLocal.y, Dt) }.Concat(Rig(IdleHeight, ChestLocal.y, settleBudget)));
            var after = pelvisFromChest(mount, replacement);
            var single = ConfiguredAdapters(replacement.Unit.View.gameObject) == 1 && Adapters(oldView) == 0 && runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            Console.WriteLine("  before=" + before + " after=" + after + " expected=" + expectedFromChest);
            return single && NearSeat(before, expectedFromChest) && NearSeat(after, expectedFromChest) && !runtime.HasPresentationAttachmentResidue;
        });

        Check("R5-F4: a high cast held through 120 paused updates never settles; resumed to idle it settles there and matches the remount control", () =>
        {
            var mount = NewMount("horse-j", "Chest", mountRoot);
            var rider = NewRider("rider-j", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.20f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            // Paused (time scale 0) through 120 render updates with the cast pose held, then 60 more with the animation manager disabled.
            Drive(runtime, rider.Pelvis, mount, Rig(1.20f, ChestLocal.y, 120, 0f));
            rider.Unit.View.AnimationManager.Disabled = true;
            Drive(runtime, rider.Pelvis, mount, Rig(1.20f, ChestLocal.y, 60));
            rider.Unit.View.AnimationManager.Disabled = false;
            var pausedSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            var ignored = runtime.PoseAdapter.SeatIgnoredFrames;
            var held = pelvisFromChest(mount, rider);
            // Resumed: the cast animates on, blends, then idle.
            Drive(runtime, rider.Pelvis, mount, CastThenIdle(1.20f, IdleHeight, 60, settleBudget));
            var resumed = pelvisFromChest(mount, rider);
            var resumedSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            // Remount control from idle.
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var control = pelvisFromChest(mount, rider);
            var controlSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            Console.WriteLine("  held=" + held + " ignored=" + ignored + " resumed=" + resumed + " control=" + control);
            return !pausedSettled && ignored == 180 && held.y - expectedFromChest.y > 0.2f && resumedSettled && controlSettled &&
                NearSeat(resumed, control) && NearSeat(resumed, expectedFromChest);
        });

        Check("R5-F4: sub-2 mm per-frame pelvis drift does not settle while drifting; once still it settles there and matches the remount control", () =>
        {
            var mount = NewMount("horse-k", "Chest", mountRoot);
            var rider = NewRider("rider-k", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), IdleHeight + 0.36f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            // 1.5 mm per frame for 240 frames (4 s of animation, well past the minimum), sinking to idle.
            var drift = Enumerable.Range(0, 240).Select(frame => new RigFrame(IdleHeight + 0.0015f * (240 - frame), ChestLocal.y, Dt));
            Drive(runtime, rider.Pelvis, mount, drift);
            var driftSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var still = pelvisFromChest(mount, rider);
            var stillSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            // PR-3 review R1-F2: compared directly with an actual remount that settles on the stationary idle.
            var remountRuntime = NewRuntime();
            remountRuntime.Seed(rider.Unit, mount.Unit, Horse());
            remountRuntime.AttachPresentation(PairOf(rider, mount));
            Drive(remountRuntime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var remount = pelvisFromChest(mount, rider);
            var remountSettled = remountRuntime.PoseAdapter.SeatCalibrationSettled;
            remountRuntime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            Console.WriteLine("  driftSettled=" + driftSettled + " still=" + still + " remount=" + remount + " expected=" + expectedFromChest);
            return !driftSettled && stillSettled && remountSettled && NearSeat(still, remount) && NearSeat(remount, expectedFromChest);
        });

        // Remount control shared by the cases below: a fresh attachment that settles on the stationary idle.
        Func<Rider, Mount, KingmakerMountedCombat.Integration.KingmakerMountedPairRuntime, Vector3> remountControl = (r, m, rt) =>
        {
            rt.Seed(r.Unit, m.Unit, Horse());
            rt.AttachPresentation(PairOf(r, m));
            Drive(rt, r.Pelvis, m, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var control = pelvisFromChest(m, r);
            var settled = rt.PoseAdapter.SeatCalibrationSettled;
            rt.RestorePresentation(PairOf(r, m));
            Engine.EndOfFrame();
            return settled ? control : new Vector3(float.NaN, float.NaN, float.NaN);
        };
        var longFrames = (int)Math.Ceiling(31.5f / Dt);

        Check("R5-F4: 31.5 s without skeleton evaluation (Animator disabled, game time advancing) at a high pose: no settle, nothing consumed; evaluation and rest return and it settles on idle matching the remount control", () =>
        {
            var mount = NewMount("horse-l", "Chest", mountRoot);
            var rider = NewRider("rider-l", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.20f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Unevaluated(1.20f, ChestLocal.y, longFrames));
            var frozenSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            var ignored = runtime.PoseAdapter.SeatIgnoredFrames;
            var held = pelvisFromChest(mount, rider);
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var resumed = pelvisFromChest(mount, rider);
            var resumedSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            var lines = SeatLines("rider-l");
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            var control = remountControl(rider, mount, runtime);
            Console.WriteLine("  ignored=" + ignored + " held=" + held + " resumed=" + resumed + " control=" + control + " lines=" + string.Join(" | ", lines));
            return !frozenSettled && ignored == longFrames && held.y - expectedFromChest.y > 0.2f && resumedSettled &&
                NearSeat(resumed, control) && NearSeat(resumed, expectedFromChest) && lines.Count == 2 && lines[1].Contains("phase=settled");
        });

        Check("R5-F4: 31.5 s of evaluated cast pose (an action active) logs unsettled once without exhausting calibration; the later resting idle settles and matches the remount control", () =>
        {
            var mount = NewMount("horse-m", "Chest", mountRoot);
            var rider = NewRider("rider-m", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.20f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Acting(1.20f, ChestLocal.y, longFrames));
            var castSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            var ineligible = runtime.PoseAdapter.SeatIneligibleFrames;
            Drive(runtime, rider.Pelvis, mount, CastThenIdle(1.20f, IdleHeight, 0, settleBudget));
            var resumed = pelvisFromChest(mount, rider);
            var lines = SeatLines("rider-m");
            var settled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            var control = remountControl(rider, mount, runtime);
            Console.WriteLine("  ineligible=" + ineligible + " resumed=" + resumed + " control=" + control + " lines=" + string.Join(" | ", lines));
            return !castSettled && ineligible == longFrames && settled && NearSeat(resumed, control) &&
                lines.Count == 3 && lines[1].Contains("phase=unsettled") && lines[2].Contains("phase=settled");
        });

        Check("R7-F2: a cast followed by a completely stationary evaluated idle (pelvis fixed) settles on it; first mount equals the remount control; a frozen-high unevaluated pose and a breathing idle are the controls", () =>
        {
            var mount = NewMount("horse-o", "Chest", mountRoot);
            var rider = NewRider("rider-o", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.25f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, CastThenIdle(1.25f, IdleHeight, 90, settleBudget));
            var first = pelvisFromChest(mount, rider);
            var firstSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            var control = remountControl(rider, mount, runtime);
            // Negative control: the same high pose never evaluated for the same span does not settle.
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Unevaluated(1.25f, ChestLocal.y, settleBudget));
            var frozenSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            // Breathing idle: stable variation settles on its mean.
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Breathing(IdleHeight, ChestLocal.y, settleBudget));
            var breathing = pelvisFromChest(mount, rider);
            var breathingSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            Console.WriteLine("  first=" + first + " control=" + control + " breathing=" + breathing + " frozenSettled=" + frozenSettled);
            return firstSettled && Near(first, control) && Near(first, expectedFromChest) && !frozenSettled && breathingSettled && NearSeat(breathing, expectedFromChest);
        });

        Check("R7-F3: a confirmed idle seat survives two held action poses (1.20 m then 1.10 m, lightly animated, one second each) and the return to idle; it matches the idle remount control", () =>
        {
            var mount = NewMount("horse-p", "Chest", mountRoot);
            var rider = NewRider("rider-p", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), IdleHeight);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var confirmed = runtime.PoseAdapter.CalibrationAppliedSeatFromSource;
            Drive(runtime, rider.Pelvis, mount, Acting(1.20f, ChestLocal.y, 60).Concat(Acting(1.10f, ChestLocal.y, 60)));
            var afterActions = runtime.PoseAdapter.CalibrationAppliedSeatFromSource;
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var final = pelvisFromChest(mount, rider);
            var lines = SeatLines("rider-p");
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            var control = remountControl(rider, mount, runtime);
            Console.WriteLine("  confirmed=" + U(confirmed) + " afterActions=" + U(afterActions) + " final=" + final + " control=" + control);
            return Near(U(confirmed), U(afterActions)) && Near(final, control) && lines.Count == 2 && lines[1].Contains("phase=settled");
        });

        Check("rest eligibility from native stages: a waiting order (no action, not moving) settles; the pair moving on an unstarted approach and a released action blending out do not, and the seat settles once both end", () =>
        {
            var mount = NewMount("horse-q", "Chest", mountRoot);
            var rider = NewRider("rider-q", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), IdleHeight);
            var runtime = NewRuntime();
            // Waiting: an order waits in its slot while the rider plays no action and the pair stands: rest, settles.
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var waiting = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            // Moving: an approach that has not started its attack already moves the pair (Speed > 0) with a steady pelvis.
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Drive(runtime, rider.Pelvis, mount, Rig(1.02f, ChestLocal.y, settleBudget).Select(f => { f.Moving = true; return f; }));
            var movingSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            // A released action still blending out with a steady pelvis is a transition, not rest.
            Drive(runtime, rider.Pelvis, mount, Rig(1.08f, ChestLocal.y, settleBudget).Select(f => { f.Blend = 0.4f; return f; }));
            var blendSettled = runtime.PoseAdapter.SeatCalibrationSettled;
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var after = pelvisFromChest(mount, rider);
            var settled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            return waiting && !movingSettled && !blendSettled && settled && Near(after, expectedFromChest);
        });

        Check("the actual adapter refuses a second configuration of the same rider view while mounted", () =>
        {
            var mount = NewMount("horse-e", "Chest", mountRoot);
            var rider = NewRider("rider-e", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 0.95f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var refused = false;
            try { runtime.PoseAdapter.Configure(rider.Unit.View, MountedRiderPoseProfiles.MediumHumanoidOnHorse); }
            catch (InvalidOperationException) { refused = true; }
            var stillOne = Adapters(rider.Unit.View.gameObject) == 1 && runtime.PoseAdapter.IsHealthy;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            return refused && stillOne && Adapters(rider.Unit.View.gameObject) == 0;
        });

        Check("PR-3 R1-F1: the high bind pose held beyond the settle interval (graph playing, positive game delta) through each installed stage before the locomotion idle contributes (no handle, zero weight) and each shape that is not the resting contributor (missing action, non-locomotion base, replaced composition) never settles; the contributing stationary idle then settles and matches a remount", () =>
        {
            var mount = NewMount("horse-b1", "Chest", mountRoot);
            var rider = NewRider("rider-b1", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 1.30f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            var stagesIneligible = true;
            foreach (var stage in new[] { KingmakerMountedCombat.Integration.BaseStage.Absent, KingmakerMountedCombat.Integration.BaseStage.ZeroWeight,
                KingmakerMountedCombat.Integration.BaseStage.NullAction, KingmakerMountedCombat.Integration.BaseStage.NonLocomotion, KingmakerMountedCombat.Integration.BaseStage.Stale })
            {
                var before = runtime.PoseAdapter.SeatIneligibleFrames;
                Drive(runtime, rider.Pelvis, mount, Rig(1.30f, ChestLocal.y, settleBudget * 2).Select(f => { f.Stage = stage; return f; }));
                var counted = runtime.PoseAdapter.SeatIneligibleFrames - before;
                Console.WriteLine("  stage " + stage + ": frames=" + (settleBudget * 2) + " ineligible=" + counted + " settled=" + runtime.PoseAdapter.SeatCalibrationSettled);
                stagesIneligible &= counted == settleBudget * 2 && !runtime.PoseAdapter.SeatCalibrationSettled;
            }
            var heldSettled = !stagesIneligible || runtime.PoseAdapter.SeatCalibrationSettled;
            Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
            var idle = pelvisFromChest(mount, rider);
            var settled = runtime.PoseAdapter.SeatCalibrationSettled;
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            var control = remountControl(rider, mount, runtime);
            Console.WriteLine("  heldSettled=" + heldSettled + " settled=" + settled + " idle=" + idle + " control=" + control);
            return !heldSettled && settled && NearSeat(idle, control);
        });

        Check("PR-3 R1-F2: repeated attachment of one rider view (three times) through the actual ApplyPose: the Horse profile pelvis offset is applied exactly once beneath the settled seat, the seat is the final pelvis write, the actual leg calls are reached, and dismount restores the original local pelvis (view replacement: the replacement cases above)", () =>
        {
            var mount = NewMount("horse-b2", "Chest", mountRoot);
            var rider = NewRider("rider-b2", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), IdleHeight);
            var ok = true;
            for (var attach = 0; attach < 3; attach++)
            {
                var runtime = NewRuntime();
                runtime.Seed(rider.Unit, mount.Unit, Horse());
                runtime.AttachPresentation(PairOf(rider, mount));
                var seat = Frames(runtime, rider.Pelvis, Hold(IdleHeight, settleBudget));
                var adapter = runtime.PoseAdapter;
                var expected = ExpectedSettledSeat(rider.Pelvis, IdleHeight);
                var finalWrite = Near(rider.Pelvis.position, adapter.LastAnimatedSeatPosition);
                var legs = adapter.HarnessLegWrites;
                var settledHere = adapter.SeatCalibrationSettled;
                runtime.RestorePresentation(PairOf(rider, mount));
                Engine.EndOfFrame();
                var restored = Near(rider.Pelvis.localPosition, new Vector3(0f, IdleHeight, 0f));
                Console.WriteLine("  attach" + attach + ": seat=" + seat + " expected(offset once)=" + expected + " finalWrite=" + finalWrite + " legCalls=" + legs + " restored=" + restored);
                ok &= settledHere && NearSeat(seat, expected) && finalWrite && legs > 0 && legs % 2 == 0 && restored;
            }
            return ok;
        });

        Check("PR-3 R1-F4: the presentation seat-calibration fields: a settled Medium Horse prints the seat-from-Chest basis projected from the posed fixture, a Small fixed seat prints exactly its fixed basis (SmallCorrection), the Mammoth no animated saddle", () =>
        {
            var mount = NewMount("horse-b4", "Chest", mountRoot);
            var rider = NewRider("rider-b4", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), IdleHeight);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mount.Unit, Horse());
            runtime.AttachPresentation(PairOf(rider, mount));
            Frames(runtime, rider.Pelvis, Hold(IdleHeight, settleBudget));
            var horse = KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.FormatSeatCalibration(runtime.PoseAdapter);
            // Projected from the posed fixture (unrotated): the settled pelvis (rider frame idle plus the profile offset) relative to the Chest.
            var seatFromChest = rider.Pelvis.parent.position + new Vector3(0f, IdleHeight, 0f) + U(MountedRiderPoseProfiles.MediumHumanoidOnHorse.PelvisPositionOffset) - mount.Chest.position;
            var horseBasis = AnimatedSaddleCalibration.Format(new PoseVector3(seatFromChest.x, seatFromChest.y, seatFromChest.z));
            var horseExpected = "settled;observedSeatFromSource=" + horseBasis + ";appliedSeatFromSource=" + horseBasis + ";";
            runtime.RestorePresentation(PairOf(rider, mount));
            Engine.EndOfFrame();
            var small = NewMount("small-b4", "Chest", mountRoot);
            var smallRider = NewRider("rider-small-b4", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 0.70f);
            var smallRuntime = NewRuntime();
            smallRuntime.Seed(smallRider.Unit, small.Unit, Small());
            smallRuntime.AttachPresentation(PairOf(smallRider, small));
            Frames(smallRuntime, smallRider.Pelvis, new[] { 0.70f, 0.9f });
            var smallText = KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.FormatSeatCalibration(smallRuntime.PoseAdapter);
            var smallBasis = smallRuntime.PoseAdapter.CalibrationAppliedSeatFromSource;
            smallRuntime.RestorePresentation(PairOf(smallRider, small));
            Engine.EndOfFrame();
            var mammoth = NewMount("mammoth-b4", "Spine", mountRoot);
            var mammothRider = NewRider("rider-m-b4", MountedRiderPoseProfiles.MediumHumanoidOnMammoth, new Vector3(9f, 0f, 4f), 0.95f);
            var mammothRuntime = NewRuntime();
            mammothRuntime.Seed(mammothRider.Unit, mammoth.Unit, Mammoth());
            mammothRuntime.AttachPresentation(PairOf(mammothRider, mammoth));
            Frames(mammothRuntime, mammothRider.Pelvis, Hold(1.17f, 1));
            var mammothText = KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.FormatSeatCalibration(mammothRuntime.PoseAdapter);
            mammothRuntime.RestorePresentation(PairOf(mammothRider, mammoth));
            Engine.EndOfFrame();
            var smallExpected = "fixed;observedSeatFromSource=<not-measured>;appliedSeatFromSource=" + AnimatedSaddleCalibration.Format(SmallCorrection);
            Console.WriteLine("  horse=" + horse + " expected prefix=" + horseExpected + " small=" + smallText + " expected=" + smallExpected + " mammoth=" + mammothText);
            return horse.StartsWith(horseExpected, StringComparison.Ordinal) && smallText == smallExpected && smallBasis.Magnitude > 0.01f && mammothText == "none(no animated saddle)";
        });

        Check("unaffected profiles: the Mammoth has no animated saddle (the pelvis keeps its animation) and a Small profile keeps its fixed-from-source seat", () =>
        {
            var mammoth = NewMount("mammoth-f", "Spine", mountRoot);
            var rider = NewRider("rider-f", MountedRiderPoseProfiles.MediumHumanoidOnMammoth, new Vector3(9f, 0f, 4f), 0.95f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, mammoth.Unit, Mammoth());
            runtime.AttachPresentation(PairOf(rider, mammoth));
            var animated = Frames(runtime, rider.Pelvis, Hold(1.17f, 1));
            // The actual ApplyPose adds the Mammoth profile's pelvis offset to the animated pelvis (no animated saddle, no seat write).
            var mammothPelvis = new Vector3(0f, 1.17f, 0f) + U(MountedRiderPoseProfiles.MediumHumanoidOnMammoth.PelvisPositionOffset);
            Console.WriteLine("  mammoth local=" + rider.Pelvis.localPosition + " expected=" + mammothPelvis + " animated=" + animated);
            var mammothFollows = KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 1 && Near(rider.Pelvis.localPosition, mammothPelvis) && Near(animated, rider.Pelvis.parent.position + mammothPelvis) &&
                !runtime.PoseAdapter.SeatCalibrationSettles && runtime.PoseAdapter.AnimatedSaddleSampleCount == 0 && SeatLines("rider-f").Count == 0;
            runtime.RestorePresentation(PairOf(rider, mammoth));
            Engine.EndOfFrame();
            var small = NewMount("small-f", "Chest", mountRoot);
            var smallRider = NewRider("rider-small", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), 0.70f);
            var smallRuntime = NewRuntime();
            smallRuntime.Seed(smallRider.Unit, small.Unit, Small());
            smallRuntime.AttachPresentation(PairOf(smallRider, small));
            var smallSeat = Frames(smallRuntime, smallRider.Pelvis, new[] { 0.70f, 0.9f });
            Console.WriteLine("  smallSeat=" + smallSeat + " expected=" + (small.Root.position + ChestLocal + U(SmallCorrection)) + " live=" + KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live);
            var smallFixed = !smallRuntime.PoseAdapter.SeatCalibrationSettles &&
                KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 1 &&
                Near(smallSeat, small.Root.position + ChestLocal + U(SmallCorrection)) && SeatLines("rider-small").Count == 0;
            smallRuntime.RestorePresentation(PairOf(smallRider, small));
            Engine.EndOfFrame();
            return mammothFollows && smallFixed && KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 0 &&
                Adapters(smallRider.Unit.View.gameObject) == 0;
        });

        Check("Mammoth: mounted while its back swings, the rider gets the same place as mounted at rest, and keeps the declared resting place", () =>
        {
            // Run 52160319971: the back bone stood 0.17 ahead of its rest and 0.02 to one side when a human mounted, and the seat stayed there for the ride.
            var places = new List<Vector3>(); var ok = true;
            foreach (var swing in new[] { Vector3.zero, new Vector3(0.0173f, 0f, 0.173f), new Vector3(-0.0534f, -0.04f, 0.0817f) })
            {
                var mammoth = NewMount("mammoth-swing-" + places.Count, "Spine", mountRoot);
                mammoth.Chest.localPosition = mammoth.Chest.localPosition + swing;
                var rider = NewRider("rider-swing-" + places.Count, MountedRiderPoseProfiles.MediumHumanoidOnMammoth, new Vector3(9f, 0f, 4f), 0.95f);
                var runtime = NewRuntime();
                runtime.Seed(rider.Unit, mammoth.Unit, Mammoth());
                runtime.AttachPresentation(PairOf(rider, mammoth));
                Frames(runtime, rider.Pelvis, Hold(0.95f, 3));
                places.Add(mammoth.Root.InverseTransformPoint(rider.Unit.View.transform.position));
                runtime.RestorePresentation(PairOf(rider, mammoth));
                Engine.EndOfFrame();
            }
            Console.WriteLine("  places=" + string.Join(" ", places));
            return ok && places.All(place => Near(place, places[0])) && Near(places[0], U(MountedRiderPoseProfiles.MammothRestingSeat)) && Small().RestingSeat == null && Bear().RestingSeat == null;
        });

        Check("Horse and Riding Dog: mounted while the back swings, the rider's place for the rules is the declared one, and the drawn rider sits on the back as before", () =>
        {
            // Run 52252457084: 24 mountings on one Horse put the rider's point between 0.133 and 0.475 along the back, and what it threatens ahead between 1.74 and 2.08 m.
            Func<KingmakerMountedCombat.Integration.SupportedMountedProfile> smallHorse = () => { var p = Small(); p.BlueprintGuid = Horse().BlueprintGuid; return p; };
            Func<KingmakerMountedCombat.Integration.SupportedMountedProfile> dog = () => { var p = Small(); p.BlueprintGuid = KingmakerMountedCombat.Integration.SupportedMountedProfiles.RidingDogBlueprintGuid; p.MountRootPositionOffset = new PoseVector3(0f, -0.40f, 0f); p.SourceAnchorName = "UpperTorso"; return p; };
            var ok = ReferenceEquals(dog().OutgrownSaddle, SaddleSeat.RidingDogSaddled) && Horse().OutgrownSaddle == null && smallHorse().OutgrownSaddle == null && Mammoth().OutgrownSaddle == null && Bear().OutgrownSaddle == null; var number = 0;
            foreach (var make in new[] { Horse, smallHorse, dog })
            {
                var places = new List<Vector3>(); var seats = new List<Vector3>(); var declared = make();
                foreach (var swing in new[] { Vector3.zero, new Vector3(0.0353f, -0.03f, -0.342f), new Vector3(-0.05f, 0.04f, 0.03f) })
                {
                    var mount = NewMount("horse-swing-" + number, declared.SourceAnchorName, mountRoot);
                    mount.Chest.localPosition = ChestLocal + swing;
                    var rider = NewRider("rider-back-" + number++, MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), IdleHeight);
                    var runtime = NewRuntime();
                    runtime.Seed(rider.Unit, mount.Unit, make());
                    runtime.AttachPresentation(PairOf(rider, mount));
                    places.Add(rider.Unit.View.transform.position - mount.Root.position);
                    mount.Chest.localPosition = ChestLocal;
                    Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, ChestLocal.y, settleBudget));
                    seats.Add(pelvisFromChest(mount, rider));
                    runtime.RestorePresentation(PairOf(rider, mount));
                    Engine.EndOfFrame();
                }
                Console.WriteLine("  places=" + string.Join(" ", places) + " seats=" + string.Join(" ", seats));
                ok &= places.All(place => Near(place, U(declared.RestingSeat.Value + declared.MountRootPositionOffset))) &&
                    seats.All(seat => NearSeat(seat, declared.SmallRiderBody == null ? expectedFromChest : U(SmallCorrection)));
            }
            return ok;
        });

        foreach (var onHorse in new[] { true, false })
        {
            var animal = onHorse ? "Horse" : "Mammoth";
            // Places in world metres from the mount's own point.
            Check("a Medium rider on a growing " + animal + ": mounted before or after the growth, through two cycles, they keep their own size and one seat, and dismounting puts all back", () =>
            {
                var profile = onHorse ? Horse() : Mammoth(); var back = onHorse ? MountedRiderPoseProfiles.HorseSaddle : MountedRiderPoseProfiles.MammothBack; var usual = profile.OrdinaryMountScale;
                var ok = ReferenceEquals(profile.GrownBack, back) && Bear().GrownBack == null && Near(new Vector3(usual, 0f, 0f), new Vector3(onHorse ? 1f : 1.5152f, 0f, 0f));
                var seen = new Dictionary<string, Vector3>(); var parts = new List<string>();
                foreach (var startsHuge in new[] { false, true })
                {
                    // The frames move the bone called Chest; the measured back has its own, as both animals do.
                    var mount = NewMount("grows-" + animal + startsHuge, "Chest", mountRoot);
                    var bone = new GameObject(back.AnchorBoneName).transform; bone.SetParent(mount.Root, false);
                    bone.localPosition = U(back.MechanicsSeat - back.SeatTopInAnchorBone);
                    var rider = NewStraddlingRider("rider-grows-" + animal + startsHuge, profile.RiderPoseProfile, new Vector3(9f, 0f, 4f), IdleHeight);
                    Action<float> size = grown => mount.Root.localScale = Vector3.one * (usual * grown);
                    size(startsHuge ? 1.5151f : 1f);
                    var runtime = NewRuntime();
                    runtime.Seed(rider.Unit, mount.Unit, profile);
                    runtime.AttachPresentation(PairOf(rider, mount));
                    var anchor = rider.Unit.View.transform.parent; var last = Vector3.zero; var jump = 0f; var first = true;
                    Func<float, int, Vector3> ride = (grown, frames) =>
                    {
                        size(grown);
                        var pelvis = Drive(runtime, rider.Pelvis, mount, Rig(IdleHeight, mount.Chest.localPosition.y, frames));
                        var place = pelvis - mount.Root.position;
                        if (!first) jump = Math.Max(jump, Vector3.Distance(place, last)); first = false; last = place;
                        // The rider stands at the world's own scale at every moment.
                        ok &= Near(rider.Unit.View.transform.lossyScale, Vector3.one) && Near(rider.Unit.View.transform.localScale, Vector3.one) && runtime.PoseAdapter.IsHealthy && (!onHorse || runtime.PoseAdapter.ObserveCurrentAnimatedSeatResidual() < 0.0001);
                        return place;
                    };
                    Action<string, Vector3> look = (what, place) =>
                    {
                        parts.Add(startsHuge + " " + what + " seat=" + place + " rules=" + anchor.localPosition);
                        Vector3 before; if (seen.TryGetValue(what, out before)) ok &= NearSeat(before, place); else seen[what] = place;
                        if (seen.TryGetValue(what + "-rules", out before)) ok &= Near(before, anchor.localPosition); else seen[what + "-rules"] = anchor.localPosition;
                    };
                    foreach (var what in startsHuge ? new[] { "huge", "large", "huge", "large" } : new[] { "large", "huge", "large", "huge", "large" })
                    {
                        // The game changes the size over some frames.
                        for (var step = 1; step < 40; step++) if (!first) ride(what == "huge" ? 1f + 0.5151f * step / 40f : 1.5151f - 0.5151f * step / 40f, 1);
                        look(what, ride(what == "huge" ? 1.5151f : 1f, settleBudget));
                    }
                    parts.Add("jump=" + jump); ok &= jump < 0.03f;
                    runtime.RestorePresentation(PairOf(rider, mount));
                    Engine.EndOfFrame();
                    ok &= Adapters(rider.Unit.View.gameObject) == 0 && Near(rider.Unit.View.transform.localScale, Vector3.one) && runtime.NoPreparedPairResidue;
                    if (startsHuge) continue;
                    // As far from the back's top as at the ordinary size, in metres.
                    ok &= NearSeat(seen["huge"] - U(back.MechanicsSeat) * (usual * 1.5151f), seen["large"] - U(back.MechanicsSeat) * usual);
                }
                Console.WriteLine("  " + string.Join(Environment.NewLine + "  ", parts));
                // Metres from the mount's own point: the Horse's as at the ordinary size, the Mammoth's as far from its back.
                ok &= Math.Abs(seen["huge-rules"].z * usual * 1.5151f) <= (onHorse ? 0.4681f : 0.70f) && !Near(seen["huge-rules"], seen["large-rules"]);
                return ok;
            });
        }

        Check("every mount: a Medium rider on the Horse and on the Mammoth gets the native merge repair once per ride, and loses it on dismounting", () =>
        {
            var ok = KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 0;
            foreach (var profile in new[] { Horse(), Mammoth() })
            {
                var onHorse = ReferenceEquals(profile.RiderPoseProfile, MountedRiderPoseProfiles.MediumHumanoidOnHorse);
                var mount = NewMount("repair-" + onHorse, onHorse ? "Chest" : "Spine", mountRoot);
                var rider = NewRider("rider-repair-" + onHorse, profile.RiderPoseProfile, new Vector3(9f, 0f, 4f), 0.95f);
                foreach (var ride in new[] { 0, 1 })
                {
                    var runtime = NewRuntime();
                    runtime.Seed(rider.Unit, mount.Unit, profile);
                    runtime.AttachPresentation(PairOf(rider, mount));
                    ok &= KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 1;
                    runtime.RestorePresentation(PairOf(rider, mount));
                    Engine.EndOfFrame();
                    ok &= KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 0;
                }
            }
            return ok;
        });

        Check("bareback Bear: the seat rides on the spine bone with the rider's own clearance, and nothing is taken from the mounting frame", () =>
        {
            var back = MountedRiderPoseProfiles.BearBack;
            var expectedAnchor = U(BarebackSeatSolver.MechanicsAnchor(back, BarebackThigh, BarebackThigh + BarebackShin));
            var clearance = new Vector3(0f, back.SeatPadFraction * BarebackThigh, 0f);
            var seats = new List<Vector3>(); var anchors = new List<Vector3>(); var ok = true;
            // Three mounts of the same pair: the bone at rest, the bone mid-swing, and the rider in a high cast pose.
            foreach (var attempt in new[] { new[] { 0f, 0f, 0f, 0.95f }, new[] { 0.3f, 0.4f, -0.2f, 0.95f }, new[] { 0f, 0f, 0f, 1.30f } })
            {
                var bear = NewMount("bear-" + seats.Count, back.AnchorBoneName, mountRoot);
                var displaced = ChestLocal + new Vector3(attempt[0], attempt[1], attempt[2]);
                bear.Chest.localPosition = displaced;
                var rider = NewStraddlingRider("rider-bear-" + seats.Count, MountedRiderPoseProfiles.MediumHumanoidOnBear, new Vector3(9f, 0f, 4f), attempt[3]);
                var runtime = NewRuntime();
                runtime.Seed(rider.Unit, bear.Unit, Bear());
                runtime.AttachPresentation(PairOf(rider, bear));
                anchors.Add(rider.Unit.View.transform.parent.localPosition);
                // The rider's root was moved onto the anchor once, after the anchor was lowered to its final place.
                ok &= Near(rider.Unit.View.transform.position, rider.Unit.View.transform.parent.position);
                // The bone returns to rest; the animator writes whatever pelvis height it likes.
                bear.Chest.localPosition = ChestLocal;
                var pelvis = Frames(runtime, rider.Pelvis, new[] { attempt[3], 0.80f });
                seats.Add(pelvis);
                var hips = pelvis - new Vector3(0f, BarebackHipDrop, 0f);
                ok &= Near(hips, bear.Root.position + ChestLocal + U(back.SeatTopInAnchorBone) + clearance);
                // A stride moves the bone: the seat follows it exactly, in the same frame.
                bear.Chest.localPosition = ChestLocal + new Vector3(0.05f, -0.11f, 0.02f);
                var stride = Frames(runtime, rider.Pelvis, Hold(0.95f, 1));
                ok &= Near(stride, pelvis + new Vector3(0.05f, -0.11f, 0.02f));
                var text = KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.FormatSeatCalibration(runtime.PoseAdapter);
                ok &= text.StartsWith("bareback;observedSeatFromSource=<not-measured>;backTopMountLocal=", StringComparison.Ordinal) &&
                    !runtime.PoseAdapter.SeatCalibrationSettles && runtime.PoseAdapter.IsHealthy && runtime.PoseAdapter.HarnessLegWrites >= 6 &&
                    KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 1 && SeatLines(rider.Unit.UniqueId).Count == 0;
                runtime.RestorePresentation(PairOf(rider, bear));
                Engine.EndOfFrame();
                // Dismounting returns the pelvis to the animation pose it had when it was mounted.
                ok &= Adapters(rider.Unit.View.gameObject) == 0 && Near(rider.Pelvis.localPosition, new Vector3(0f, attempt[3], 0f));
            }
            Console.WriteLine("  anchors=" + string.Join(" ", anchors) + " expected=" + expectedAnchor + " seats=" + string.Join(" ", seats));
            return ok && anchors.All(anchor => Near(anchor, expectedAnchor)) && seats.All(seat => Near(seat, seats[0]));
        });

        Check("saddled Bear: the hips stand at the saddle's own height on every size of animal, and without a saddle the rider sits bareback", () =>
        {
            var back = MountedRiderPoseProfiles.BearBack; var ok = true; var worn = 0.9f; Transform asked = null;
            KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.SaddleWorn = root => { asked = root; return worn; };
            try
            {
                var bear = NewMount("bear-saddled", back.AnchorBoneName, mountRoot);
                var rider = NewStraddlingRider("rider-bear-saddled", MountedRiderPoseProfiles.MediumHumanoidOnBear, new Vector3(9f, 0f, 4f), 0.95f);
                var runtime = NewRuntime();
                runtime.Seed(rider.Unit, bear.Unit, Bear());
                runtime.AttachPresentation(PairOf(rider, bear));
                var place = bear.Root.position + ChestLocal + U(back.SeatTopInAnchorBone);
                var hips = Frames(runtime, rider.Pelvis, Hold(0.95f, 2)) - new Vector3(0f, BarebackHipDrop, 0f);
                // This harness turns no bone, so the back's upright is the bone's own axis: the saddle's lift follows it, the rider's own thickness does not.
                ok &= Near(hips, place + U(back.UpInAnchorBone.Normalized) * (0.30f * worn) - U(HarnessAhead(back)) * (0.06f * worn) + new Vector3(0f, 0.30f * BarebackThigh, 0f)) && ReferenceEquals(asked, bear.Root) && runtime.PoseAdapter.SaddleSize == worn && runtime.PoseAdapter.IsHealthy;
                // The saddle goes, as for a companion that shrank or an installation whose tack cannot be read: the older seat, at once and exactly.
                worn = 0f;
                hips = Frames(runtime, rider.Pelvis, Hold(0.95f, 1)) - new Vector3(0f, BarebackHipDrop, 0f);
                ok &= Near(hips, place + new Vector3(0f, back.SeatPadFraction * BarebackThigh, 0f)) && runtime.PoseAdapter.SaddleSize == 0f && runtime.PoseAdapter.IsHealthy;
                runtime.RestorePresentation(PairOf(rider, bear));
                Engine.EndOfFrame();
                return ok && Adapters(rider.Unit.View.gameObject) == 0 && Near(rider.Pelvis.localPosition, new Vector3(0f, 0.95f, 0f));
            }
            finally { KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.SaddleWorn = null; }
        });

        Check("a reduced rider stays on the Bear as its saddle comes off and goes back on without a sudden drop", () =>
        {
            var back = MountedRiderPoseProfiles.BearBack;
            const float drawn = 1.2f, reduced = 0.66f, fitted = SaddleSeat.MediumScale * reduced * drawn;
            var worn = fitted;
            KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.SaddleWorn = root => worn;
            try
            {
                var bear = NewMount("bear-size-change", back.AnchorBoneName, mountRoot);
                bear.Root.localScale = Vector3.one * drawn;
                var rider = NewStraddlingRider("reduced-human", MountedRiderPoseProfiles.MediumHumanoidOnBear, new Vector3(9f, 0f, 4f), 0.95f);
                rider.Unit.View.transform.localScale = Vector3.one * reduced;
                var runtime = NewRuntime();
                runtime.Seed(rider.Unit, bear.Unit, Bear());
                runtime.AttachPresentation(PairOf(rider, bear));
                var start = Frames(runtime, rider.Pelvis, Hold(0.95f, 2));
                // The facade keeps the anchor bone unrotated, so use its declared up and forward just as above.
                var bare = bear.Root.position + (ChestLocal + U(back.SeatTopInAnchorBone)) * drawn +
                    new Vector3(0f, reduced * (BarebackHipDrop + back.SeatPadFraction * BarebackThigh), 0f);
                var previous = start;
                var anchor = rider.Unit.View.transform.parent.position;
                var ok = runtime.PoseAdapter.SaddleSize == fitted;
                var largest = 0f;
                foreach (var size in new[] { 0f, fitted })
                {
                    worn = size;
                    for (var frame = 0; frame < 30; frame++)
                    {
                        var now = Frames(runtime, rider.Pelvis, Hold(0.95f, 1));
                        largest = Math.Max(largest, Vector3.Distance(now, previous));
                        ok &= largest < 0.07f && Near(rider.Unit.View.transform.parent.position, anchor);
                        previous = now;
                    }
                    ok &= runtime.PoseAdapter.SaddleSize == size && runtime.PoseAdapter.IsHealthy;
                    ok &= Near(previous, size == 0f ? bare : start);
                    Console.WriteLine("  reduced seat worn=" + size + " seated=" + runtime.PoseAdapter.SaddleSize + " largest=" + largest + " start=" + start + " now=" + previous + " bare=" + bare + " ok=" + ok);
                }
                runtime.RestorePresentation(PairOf(rider, bear));
                Engine.EndOfFrame();
                return ok && Near(rider.Unit.View.transform.localScale, Vector3.one * reduced);
            }
            finally { KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.SaddleWorn = null; }
        });

        Check("a Bear loses its saddle as Reduce Person takes effect before the rider's model shrinks", () =>
        {
            var back = MountedRiderPoseProfiles.BearBack;
            var worn = SaddleSeat.MediumScale;
            KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.SaddleWorn = root => worn;
            try
            {
                var bear = NewMount("bear-shrinking", back.AnchorBoneName, mountRoot);
                bear.Root.localScale = Vector3.one * (1f / 0.66f);
                var rider = NewStraddlingRider("reducing-human", MountedRiderPoseProfiles.MediumHumanoidOnBear, new Vector3(9f, 0f, 4f), 0.95f);
                var runtime = NewRuntime();
                runtime.Seed(rider.Unit, bear.Unit, Bear());
                runtime.AttachPresentation(PairOf(rider, bear));
                var previous = Frames(runtime, rider.Pelvis, Hold(0.95f, 2));
                // The pair is already Small on Medium. Both views still have their old scale on the first frame.
                rider.Unit.View.SizeScale = 0.66f;
                worn = 0f;
                var largest = 0f;
                for (var i = 0; i <= 60; i++)
                {
                    var scale = 1f - (1f - rider.Unit.View.SizeScale) * i / 60f;
                    rider.Unit.View.transform.localScale = Vector3.one * scale;
                    bear.Root.localScale = Vector3.one * (scale / 0.66f);
                    var current = Frames(runtime, rider.Pelvis, Hold(0.95f, 1));
                    largest = Math.Max(largest, Vector3.Distance(current, previous));
                    previous = current;
                }
                var bare = bear.Root.position + ChestLocal + U(back.SeatTopInAnchorBone) +
                    new Vector3(0f, 0.66f * (BarebackHipDrop + back.SeatPadFraction * BarebackThigh), 0f);
                Console.WriteLine("  simultaneous reduction largest step=" + largest + " final=" + previous + " bare=" + bare);
                var ok = largest < 0.07f && Near(previous, bare) && runtime.PoseAdapter.SaddleSize == 0f && runtime.PoseAdapter.IsHealthy;
                runtime.RestorePresentation(PairOf(rider, bear));
                Engine.EndOfFrame();
                return ok && Near(rider.Unit.View.transform.localScale, Vector3.one * 0.66f);
            }
            finally { KingmakerMountedCombat.Integration.MountedRiderPoseAdapter.SaddleWorn = null; }
        });

        Check("bareback Bear: a grown mount keeps the rider's own size, clearance and height, and a Small rig gets its merge repair", () =>
        {
            var back = MountedRiderPoseProfiles.BearBack;
            var bear = NewMount("bear-grow", back.AnchorBoneName, mountRoot);
            var rider = NewStraddlingRider("rider-bear-grow", MountedRiderPoseProfiles.MediumHumanoidOnBear, new Vector3(9f, 0f, 4f), 0.95f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, bear.Unit, Bear(true));
            runtime.AttachPresentation(PairOf(rider, bear));
            var anchor = rider.Unit.View.transform.parent;
            Frames(runtime, rider.Pelvis, Hold(0.95f, 1));
            var repaired = KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 1;
            var before = Near(anchor.localScale, Vector3.one) &&
                Near(anchor.localPosition, U(BarebackSeatSolver.MechanicsAnchor(back, BarebackThigh, BarebackThigh + BarebackShin)));
            // Native growth by one size category: the view's scale becomes 1/0.66.
            const float grown = 1f / 0.66f;
            bear.Root.localScale = new Vector3(grown, grown, grown);
            var pelvis = Frames(runtime, rider.Pelvis, Hold(0.95f, 1));
            var hips = pelvis - new Vector3(0f, BarebackHipDrop, 0f);
            var after = Near(anchor.localScale, new Vector3(1f / grown, 1f / grown, 1f / grown)) &&
                Near(anchor.localPosition, U(BarebackSeatSolver.MechanicsAnchor(back, BarebackThigh / grown, (BarebackThigh + BarebackShin) / grown))) &&
                Near(hips, bear.Root.position + (ChestLocal + U(back.SeatTopInAnchorBone)) * grown + new Vector3(0f, back.SeatPadFraction * BarebackThigh, 0f));
            Console.WriteLine("  repaired=" + repaired + " before=" + before + " after=" + after + " anchor=" + anchor.localPosition + " scale=" + anchor.localScale);
            runtime.RestorePresentation(PairOf(rider, bear));
            Engine.EndOfFrame();
            return repaired && before && after && KingmakerMountedCombat.Integration.SmallRiderRigCompletion.Live == 0 &&
                Adapters(rider.Unit.View.gameObject) == 0;
        });

        Check("bareback Bear: mounting an already enlarged animal starts the rider's anchor at the world's own scale and keeps it there", () =>
        {
            var back = MountedRiderPoseProfiles.BearBack; const float grown = 1f / 0.66f;
            var bear = NewMount("bear-already", back.AnchorBoneName, mountRoot);
            bear.Root.localScale = new Vector3(grown, grown, grown);
            var rider = NewStraddlingRider("rider-bear-already", MountedRiderPoseProfiles.MediumHumanoidOnBear, new Vector3(9f, 0f, 4f), 0.95f);
            var runtime = NewRuntime();
            runtime.Seed(rider.Unit, bear.Unit, Bear(true));
            runtime.AttachPresentation(PairOf(rider, bear));
            var anchor = rider.Unit.View.transform.parent;
            var inverse = new Vector3(1f / grown, 1f / grown, 1f / grown);
            var atOnce = Near(anchor.localScale, inverse);
            Frames(runtime, rider.Pelvis, Hold(0.95f, 1));
            var kept = Near(anchor.localScale, inverse);
            // The growth ends while mounted: the anchor follows back to one.
            bear.Root.localScale = Vector3.one;
            Frames(runtime, rider.Pelvis, Hold(0.95f, 1));
            var returned = Near(anchor.localScale, Vector3.one);
            Console.WriteLine("  atOnce=" + atOnce + " kept=" + kept + " returned=" + returned);
            runtime.RestorePresentation(PairOf(rider, bear));
            Engine.EndOfFrame();
            return atOnce && kept && returned;
        });

        foreach (var animal in new[] { "Horse", "Riding Dog" })
        {
            Check("a resized Halfling on the " + animal + " keeps the same clearance in proportion to the rider", () =>
            {
                var declared = MountedRiderProfileCatalog.Small.Single(entry => entry.Body.SkeletonName == "MaleHalfling" && entry.MountDisplayName == animal);
                var profile = Small();
                profile.Id = declared.Body.ProfileId; profile.BlueprintGuid = declared.Body.MountBlueprintGuid;
                profile.SourceAnchorName = declared.MountAnchorName; profile.DisplayName = animal;
                profile.RiderPoseProfile = declared.Pose; profile.AnimatedSeatCorrection = declared.AnimatedSeatCorrection;
                profile.MountRootPositionOffset = declared.MountRootOffset;
                var mount = NewMount("fixed-" + animal, profile.SourceAnchorName, mountRoot);
                mount.Chest.localPosition = U(profile.RestingSeat.Value);
                var rider = NewRider("fixed-rider-" + animal, profile.RiderPoseProfile, new Vector3(9f, 0f, 4f), 0.418f);
                var body = rider.Unit.View.transform;
                var runtime = NewRuntime();
                runtime.Seed(rider.Unit, mount.Unit, profile);
                runtime.AttachPresentation(PairOf(rider, mount));
                var surface = animal == "Horse" ? 1.82f : 0.89f + SaddleSeat.RidingDogScale * SaddleSeat.RidingDogLiftPerScale;
                var clearance = (animal == "Horse" ? 1.95f : 1.05f) - surface;
                var ok = true;
                foreach (var petScale in new[] { 1f, 1f / 0.66f, 1f / 0.4356f, 1f })
                foreach (var scale in new[] { 0.66f, 1f / 0.66f, 1f })
                {
                    if (petScale == 1f && scale > 1f && animal == "Riding Dog") continue;
                    mount.Root.localScale = Vector3.one * petScale;
                    body.localScale = Vector3.one * scale;
                    var pelvis = Frames(runtime, rider.Pelvis, Hold(0.418f, 3));
                    var expected = mount.Chest.position + U(declared.AnimatedSeatCorrection) * petScale +
                        new Vector3(0f, clearance * (scale - petScale), 0f);
                    ok &= NearSeat(pelvis, expected) && Near(body.lossyScale, Vector3.one * scale) && runtime.PoseAdapter.IsHealthy;
                }
                runtime.RestorePresentation(PairOf(rider, mount));
                Engine.EndOfFrame();
                return ok;
            });
        }

        Check("dismount retry keeps a rider's latest size, even when a spell ends during cleanup", () =>
        {
            const float grown = 1f / 0.66f;
            foreach (var end in new[] { grown, 1f })
            {
                var mount = NewMount("retry-grown-horse", "Chest", mountRoot);
                mount.Root.localScale = Vector3.one * grown;
                var rider = NewRider("retry-rider", MountedRiderPoseProfiles.MediumHumanoidOnHorse, new Vector3(9f, 0f, 4f), IdleHeight);
                var body = rider.Unit.View.transform;
                var parent = body.parent;
                var slot = body.GetSiblingIndex();
                var runtime = NewRuntime();
                runtime.Seed(rider.Unit, mount.Unit, Horse());
                runtime.AttachPresentation(PairOf(rider, mount));
                body.localScale = Vector3.one * 1.25f;
                body.failSiblingWrites = 1;
                var failed = false;
                try { runtime.RestorePresentation(PairOf(rider, mount)); }
                catch (InvalidOperationException) { failed = true; }
                if (!failed || body.parent != parent || !Near(body.localScale, Vector3.one * 1.25f)) return false;
                body.localScale = Vector3.one * end;
                runtime.RestorePresentation(PairOf(rider, mount));
                Engine.EndOfFrame();
                if (!Near(body.localScale, Vector3.one * end) || body.parent != parent || body.GetSiblingIndex() != slot ||
                    Adapters(rider.Unit.View.gameObject) != 0) return false;
            }
            return true;
        });

        foreach (var mammoth in new[] { true, false })
        {
            var animal = mammoth ? "Mammoth" : "Boar";
            Check("a Gargantuan rider on a Colossal " + animal + " can attack in every direction without leaving the seat", () =>
            {
                var profile = mammoth ? Mammoth() : new KingmakerMountedCombat.Integration.SupportedMountedProfile
                {
                    Id = "medium-humanoid-boar-v1", BlueprintGuid = MountedRiderPoseProfiles.BoarBlueprintGuid, DisplayName = animal,
                    SourceAnchorName = MountedRiderPoseProfiles.BoarBack.AnchorBoneName, Bareback = MountedRiderPoseProfiles.BoarBack,
                    RiderPoseProfile = MountedRiderPoseProfiles.MediumHumanoidOnBoar
                };
                var back = profile.GrownBack ?? profile.Bareback;
                var mount = NewMount("colossal-" + animal, profile.SourceAnchorName, mountRoot);
                mount.Chest.localPosition = U(mammoth ? profile.RestingSeat.Value : back.MechanicsSeat - back.SeatTopInAnchorBone);
                var rider = NewStraddlingRider("gargantuan-" + animal, profile.RiderPoseProfile, new Vector3(9f, 0f, 4f), IdleHeight);
                var body = rider.Unit.View.transform;
                const float step = 1f / 0.66f, giant = step * step * step;
                var ordinary = mammoth ? profile.OrdinaryMountScale : step;
                var runtime = NewRuntime();
                mount.Root.localScale = Vector3.one * (ordinary * giant);
                body.localScale = Vector3.one * giant;
                runtime.Seed(rider.Unit, mount.Unit, profile);
                runtime.AttachPresentation(PairOf(rider, mount));
                var ok = true;
                Vector3? seat = null;
                foreach (var growth in new[] { giant, 1f, step, giant })
                {
                    mount.Root.localScale = Vector3.one * (ordinary * growth);
                    body.localScale = Vector3.one * growth;
                    var pelvis = Frames(runtime, rider.Pelvis, Hold(IdleHeight, 3));
                    var relative = (pelvis - mountRoot) * (1f / growth);
                    if (!seat.HasValue) seat = relative;
                    ok &= NearSeat(relative, seat.Value) && runtime.PoseAdapter.IsHealthy;
                    var offset = body.position - mountRoot;
                    const float reach = 5f, far = reach + MountedCombatSpatialPolicy.RangeTolerance;
                    for (var i = 0; i < 72; i++)
                    {
                        var angle = i * Math.PI / 36;
                        var dx = Math.Sin(angle) * far - offset.x;
                        var dz = Math.Cos(angle) * far - offset.z;
                        ok &= MountedCombatSpatialPolicy.TryCalculateNativeExecutorAdmissionRadius(reach, far, (float)Math.Sqrt(dx * dx + dz * dz), out _);
                    }
                }
                runtime.RestorePresentation(PairOf(rider, mount));
                Engine.EndOfFrame();
                return ok;
            });
        }

        foreach (var horse in new[] { true, false })
        {
            var where = horse ? "Horse" : "Mammoth";
            Check("a resized rider on the " + where + " keeps a consistent seat before and after mounting and through dismount", () =>
            {
                const float grown = 1f / 0.66f;
                var profile = horse ? Horse() : Mammoth();
                var mount = NewMount("grown-" + where, profile.SourceAnchorName, mountRoot);
                mount.Chest.localPosition = U(profile.RestingSeat.Value);
                var usual = profile.OrdinaryMountScale;
                var back = U(profile.GrownBack.MechanicsSeat);
                var rider = NewStraddlingRider("grown-rider-" + where, profile.RiderPoseProfile, new Vector3(9f, 0f, 4f), IdleHeight);
                var body = rider.Unit.View.transform;
                var parent = body.parent;
                var ok = true;
                Vector3? clearance = null;
                foreach (var start in new[] { grown, 1f })
                {
                    mount.Root.localScale = Vector3.one * (usual * grown);
                    body.localScale = Vector3.one * start;
                    var runtime = NewRuntime();
                    runtime.Seed(rider.Unit, mount.Unit, profile);
                    runtime.AttachPresentation(PairOf(rider, mount));
                    var anchor = body.parent;
                    var place = anchor.localPosition;
                    ok &= anchor.parent == mount.Root && Near(anchor.lossyScale, Vector3.one) && Near(body.lossyScale, Vector3.one * start);
                    Frames(runtime, rider.Pelvis, Hold(IdleHeight, settleBudget));
                    // One seat for the same proportions, whether the spell was on before mounting or cast during the ride.
                    var end = start == 1f ? grown : 1f;
                    foreach (var scale in new[] { start, 1.25f, 1f, 0.66f, 1f, grown, end })
                    {
                        body.localScale = Vector3.one * scale;
                        var pelvis = Frames(runtime, rider.Pelvis, Hold(IdleHeight, 2));
                        var relative = (pelvis - mount.Root.TransformPoint(back)) * (1f / scale);
                        if (!clearance.HasValue) clearance = relative;
                        ok &= NearSeat(clearance.Value, relative) && Near(anchor.localPosition, place) &&
                            Near(body.lossyScale, Vector3.one * scale) && runtime.PoseAdapter.IsHealthy;
                    }
                    runtime.RestorePresentation(PairOf(rider, mount));
                    Engine.EndOfFrame();
                    ok &= body.parent == parent && Near(body.localScale, Vector3.one * end) && Adapters(rider.Unit.View.gameObject) == 0;
                }
                return ok;
            });
            Check("a left-handed Medium rider on the " + where + " is the exact mirror of the same body right-handed, and that one keeps the measured numbers to the last digit", () =>
            {
                var profile = horse ? Horse() : Mammoth(); var pose = profile.RiderPoseProfile;
                var seats = new Vector3[2]; var anchors = new Vector3[2]; var legs = new Dictionary<string, MountedRiderLegPoseProfile>[2]; var lines = new List<string>[2]; var ok = true;
                for (var hand = 0; hand < 2; hand++)
                {
                    var mount = NewMount("mirror-" + where + hand, horse ? "Chest" : "Spine", mountRoot);
                    var id = "rider-mirror-" + where + hand;
                    var rider = NewRider(id, pose, new Vector3(9f, 0f, 4f), IdleHeight);
                    // The game mirrors the body itself: what the standing pose holds on one side it then holds on the other.
                    rider.Unit.View.CharacterAvatar.Mirror = hand == 1;
                    Action idle = () => rider.Pelvis.localPosition = new Vector3(hand == 1 ? 0.17f : -0.17f, IdleHeight, 0.01f);
                    idle();
                    var runtime = NewRuntime();
                    runtime.Seed(rider.Unit, mount.Unit, profile);
                    runtime.AttachPresentation(PairOf(rider, mount));
                    anchors[hand] = rider.Unit.View.transform.parent.localPosition;
                    for (var frame = 0; frame < settleBudget; frame++) { UnityEngine.Time.deltaTime = Dt; runtime.PoseAdapter.HarnessFrame(idle); }
                    seats[hand] = rider.Pelvis.position - mount.Root.position;
                    legs[hand] = runtime.PoseAdapter.HarnessLegs; lines[hand] = SeatLines(id);
                    ok &= runtime.PoseAdapter.IsHealthy && (!horse || runtime.PoseAdapter.SeatCalibrationSettled);
                    runtime.RestorePresentation(PairOf(rider, mount));
                    Engine.EndOfFrame();
                }
                Console.WriteLine("  right=" + seats[0] + " left=" + seats[1] + " " + string.Join(" | ", lines[0].Concat(lines[1])));
                foreach (var leg in new[] { pose.LeftLeg, pose.RightLeg })
                {
                    var right = legs[0][leg.ThighBoneName]; var left = legs[1][leg.ThighBoneName];
                    ok &= ReferenceEquals(right, leg) && left.FootTargetFromThigh.X == -leg.FootTargetFromThigh.X && left.KneeHintFromThigh.X == -leg.KneeHintFromThigh.X &&
                        left.FootTargetFromThigh.Y == leg.FootTargetFromThigh.Y && left.FootTargetFromThigh.Z == leg.FootTargetFromThigh.Z &&
                        left.KneeHintFromThigh.Y == leg.KneeHintFromThigh.Y && left.KneeHintFromThigh.Z == leg.KneeHintFromThigh.Z;
                }
                // The place for the rules is the same for both hands.
                ok &= anchors[0].x == anchors[1].x && anchors[0].y == anchors[1].y && anchors[0].z == anchors[1].z;
                if (!horse) return ok && Near(seats[1], new Vector3(-seats[0].x, seats[0].y, seats[0].z)) && lines[0].Count == 0 && lines[1].Count == 0;
                // Each notice names the correction it really used: the measured one, and its mirror image.
                var measured = "seatCorrection=" + AnimatedSaddleCalibration.Format(MountedRiderPoseProfiles.HorseAnimatedSeatCorrection);
                var mirrored = "seatCorrection=" + AnimatedSaddleCalibration.Format(new PoseVector3(-0.19f, -0.16f, -0.18f));
                return ok && Math.Abs(seats[0].x - 0.02f) < 0.0001f && Near(seats[1], new Vector3(-seats[0].x, seats[0].y, seats[0].z)) &&
                    lines[0].Count == 2 && lines[1].Count == 2 && lines[0].All(line => line.Contains(measured)) && lines[1].All(line => line.Contains(mirrored));
            });
            Check("dwarf on the " + where + ": the hips rest on the measured back, a human keeps the old seat, and the rule position is the same for both", () =>
            {
                var profile = horse ? Horse() : Mammoth(); var back = horse ? MountedRiderPoseProfiles.HorseSaddle : MountedRiderPoseProfiles.MammothBack;
                var ok = ReferenceEquals(profile.ShortLegSeat, back) && Small().ShortLegSeat == null && Bear().ShortLegSeat == null;
                var anchors = new List<Vector3>(); var parts = new List<string>(); var human = Vector3.zero;
                // The human with and without the measured back (a mount view without that bone): the same seat to the last digit.
                foreach (var run in new[] { "human", "human-no-bone", "dwarf" })
                {
                    var mount = NewMount("short-" + where + run, horse ? "Chest" : run == "human-no-bone" ? "Spine" : back.AnchorBoneName, mountRoot);
                    Transform bone = mount.Chest;
                    if (horse && run != "human-no-bone")
                    {
                        var torso = new GameObject(back.AnchorBoneName); torso.transform.SetParent(mount.Root, false); torso.transform.localPosition = ChestLocal + new Vector3(0f, -0.1f, 0.1f);
                        bone = torso.transform;
                    }
                    var rider = NewStraddlingRider("rider-short-" + where + run, profile.RiderPoseProfile, new Vector3(9f, 0f, 4f), run == "dwarf" ? 0.60f : 0.95f);
                    if (run == "dwarf")
                        for (var side = 0; side < 2; side++)
                        {
                            rider.Pelvis.GetChild(side).GetChild(0).localPosition = new Vector3(0f, -0.25f, 0f);
                            rider.Pelvis.GetChild(side).GetChild(0).GetChild(0).localPosition = new Vector3(0f, -0.25f, 0f);
                        }
                    var runtime = NewRuntime();
                    runtime.Seed(rider.Unit, mount.Unit, profile);
                    runtime.AttachPresentation(PairOf(rider, mount));
                    anchors.Add(rider.Unit.View.transform.parent.localPosition);
                    var pelvis = Frames(runtime, rider.Pelvis, Hold(run == "dwarf" ? 0.60f : 0.95f, 60));
                    ok &= runtime.PoseAdapter.IsHealthy && runtime.PoseAdapter.HarnessLegWrites >= 6;
                    var residual = runtime.PoseAdapter.ObserveCurrentAnimatedSeatResidual();
                    parts.Add(run + ":healthy=" + runtime.PoseAdapter.IsHealthy + ",failure=" + runtime.PoseAdapter.LastFailure + ",legs=" + runtime.PoseAdapter.HarnessLegWrites + ",residual=" + residual +
                        ",pelvis=" + pelvis + ",bone=" + bone.position + ",back=" + (runtime.PoseAdapter.SeatedBack != null));
                    if (horse)
                    {
                        // The horse moves after placement. Reading the gap must not move the rider or put the bone back.
                        var source = run == "dwarf" ? bone : mount.Chest;
                        var original = source.position;
                        var moved = original + new Vector3(0f, 0.08f, 0f);
                        source.position = moved;
                        var gap = runtime.PoseAdapter.ObserveCurrentAnimatedSeatResidual();
                        parts.Add(run + ":gap=" + gap);
                        ok &= residual < 0.0001 && gap.HasValue && Math.Abs(gap.Value - 0.08) < 0.0001 &&
                            Near(source.position, moved) && Near(rider.Pelvis.position, pelvis);
                        source.position = original;
                    }
                    if (run == "dwarf")
                    {
                        var hips = pelvis - new Vector3(0f, BarebackHipDrop, 0f);
                        ok &= ReferenceEquals(runtime.PoseAdapter.SeatedBack, back) &&
                            Near(hips, bone.position + U(back.SeatTopInAnchorBone) * profile.OrdinaryMountScale + new Vector3(0f, back.SeatPadFraction * 0.25f, 0f));
                        // The game finishes a longer skeleton after the attachment: the same ride goes back to the ordinary seat.
                        runtime.PoseAdapter.HarnessFrame(() =>
                        {
                            rider.Pelvis.localPosition = new Vector3(0f, 0.60f, 0f);
                            for (var side = 0; side < 2; side++) rider.Pelvis.GetChild(side).GetChild(0).localPosition = new Vector3(0f, -0.60f, 0f);
                        });
                        parts.Add("longer:" + (runtime.PoseAdapter.SeatedBack == null) + ",failure=" + runtime.PoseAdapter.LastFailure);
                        ok &= runtime.PoseAdapter.SeatedBack == null;
                    }
                    else
                    {
                        ok &= runtime.PoseAdapter.SeatedBack == null;
                        if (run == "human") human = pelvis; else ok &= Near(human, pelvis);
                    }
                    runtime.RestorePresentation(PairOf(rider, mount));
                    Engine.EndOfFrame();
                    ok &= Adapters(rider.Unit.View.gameObject) == 0 && Near(rider.Pelvis.localPosition, new Vector3(0f, run == "dwarf" ? 0.60f : 0.95f, 0f));
                }
                Console.WriteLine("  anchors=" + string.Join(" ", anchors) + " human=" + human + " " + string.Join(" ", parts));
                return ok && anchors.All(anchor => Near(anchor, anchors[0]));
            });
        }

        Console.WriteLine("TOTAL PASS=" + pass + " FAIL=" + fail);
        return fail == 0 ? 0 : 1;
    }
}
