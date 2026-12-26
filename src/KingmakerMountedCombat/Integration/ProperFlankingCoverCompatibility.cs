using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Optional compatibility with Proper Flanking 2 (owner report 2026-12-11, Wolf Lair; docs/PROPER-FLANKING-COVER-COMPATIBILITY.md).
    //
    // Proper Flanking 2's Cover.hasCoverFrom(target, attacker, attackType, weapon) asks every unit around the midpoint of the two
    // for its contribution (Cover.providesCoverToFrom), counts the providers, combines their flags and returns early once the cover
    // is full. A mounted pair's partners always stand inside each other's body, so each counted as cover for the other: its
    // attack-of-opportunity prefix refused every request against or by either of them, and its armour-class prefix could give a
    // soft-cover bonus out of the pair's own partner.
    //
    // This class rewrites exactly one call site of that one method, by Harmony12, without touching the assembly's files: right
    // after Proper Flanking's own call of providesCoverToFrom for one provider, the contribution passes through Contribution,
    // which returns none when the provider is the mounted partner of the target or of the attacker, and the contribution
    // unchanged otherwise. Proper Flanking's counting, combining, early return and one-provider exemption then run on that
    // value as written. providesCoverToFrom itself, and its other caller (the Coordinated Shot patch), are not changed.
    //
    // Proper Flanking is never required. It is found whether it loaded before or after this mod (a scan at start, then the
    // AppDomain's AssemblyLoad event, acted on at the next Poll; a second copy loaded later makes the binding ambiguous and removes it).
    // A version whose members, flag values, callers of hasCoverFrom or call site differ is left untouched and reported; nothing here
    // can stop this mod from loading. Bound follows every rebuild Harmony makes of the method.
    internal sealed class ProperFlankingCoverCompatibility : IDisposable
    {
        internal const string AssemblySimpleName = "ProperFlanking20";
        internal const string CoverTypeName = "ProperFlanking20.Cover";
        internal const string CoverMethodName = "hasCoverFrom";
        internal const string ProviderMethodName = "providesCoverToFrom";
        internal const string ProductHarmonyId = "KingmakerMountedCombat.ProperFlankingCover";
        internal const string ReactionPatchTypeName = "ProperFlanking20.UnitCombatState__AttackOfOpportunity__Patch";
        // Proper Flanking 2 1.2.3-2.1 as qualified (scripts/Test-ProperFlankingCoverCompatibility.ps1). Another build binds only when it
        // has the same members, flag values, call site and callers; the binding line says which.
        internal static readonly Guid QualifiedMvid = new Guid("980f03cb-a29f-4ed1-9903-086f5ab23328");
        internal const string ExpectedFlags = "Center=8,Full=14,High=16,Left=2,Low=1,NoCover=17,None=0,Right=4";
        internal const string ExpectedCoverCallers = "RuleCalculateAC__OnTrigger__CoverFix.Prefix, UnitCombatState__AttackOfOpportunity__Patch.Prefix";
        private const int MaximumReportedFaults = 8;

        // The instance whose rewrite is registered (null when none is): the rewritten method's only link to this mod.
        private static ProperFlankingCoverCompatibility active;
        // The transpiler's input while the rewrite is registered, and its last verdict (the game's main thread, one Patch call at a time).
        private static MethodInfo expectedProvider;
        private static string transpileVerdict;

        private readonly Func<UnitEntityData, UnitEntityData, bool> samePair;
        private readonly Action<string> info;
        private readonly Action<string> warning;
        private readonly MountedReactionTrace trace;
        private readonly string harmonyId;
        private readonly HashSet<Assembly> attempted = new HashSet<Assembly>();
        private HarmonyInstance harmony;
        private volatile bool loadHeard;
        // True while Bind's own Patch call runs (its transpiler run is the binding, not a rebuild).
        private bool binding;
        private bool subscribed;
        private bool disposed;
        private int reportedFaults;

        // samePair: whether two distinct units are the two members of one current mounted pair. trace: the diagnostic build's
        // trace, or null (a release). harmonyId: this owner's Harmony id (the product's, or a check's own).
        internal ProperFlankingCoverCompatibility(Func<UnitEntityData, UnitEntityData, bool> samePair, Action<string> info, Action<string> warning,
            MountedReactionTrace trace, string harmonyId)
        {
            this.samePair = samePair ?? throw new ArgumentNullException(nameof(samePair));
            this.info = info ?? throw new ArgumentNullException(nameof(info));
            this.warning = warning ?? throw new ArgumentNullException(nameof(warning));
            this.trace = trace;
            this.harmonyId = string.IsNullOrEmpty(harmonyId) ? ProductHarmonyId : harmonyId;
        }

        internal string Status { get; private set; } = "waiting: Proper Flanking 2 is not loaded";

        internal bool Bound { get; private set; }

        internal MethodBase BoundMethod { get; private set; }

        // Contributions removed since binding (the partner's own, non-zero ones).
        internal long ExcludedContributions { get; private set; }

        // The same count of the owner in effect, for diagnostics; -1 when none is.
        internal static long ActiveExcludedContributions => active?.ExcludedContributions ?? -1;

        internal long Faults { get; private set; }

        // Whether a rewrite is registered AND in effect (a registration whose site another transpiler hides is not).
        internal static bool AnyBound => active != null && active.Bound;
        internal static HarmonyInstance BoundHarmony => AnyBound ? active.harmony : null;

        internal void Start()
        {
            if (disposed) return;
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            subscribed = true;
            TryBind();
        }

        // Called once a frame: acts on a Proper Flanking assembly that loaded since the last call (a first one binds; another one
        // beside a bound one makes the binding ambiguous and removes it).
        internal void Poll()
        {
            if (disposed || !loadHeard) return;
            loadHeard = false;
            TryBind();
        }

        // Removes the rewrite and its observers. When Harmony fails to remove them, the failure is thrown and nothing is let go:
        // the instance still owns its patches and a later Dispose tries again (the caller must not report an unload as done).
        public void Dispose()
        {
            if (disposed) return;
            if (subscribed)
            {
                try { AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad; } catch (Exception) { }
                subscribed = false;
            }
            if (harmony != null)
            {
                harmony.UnpatchAll(harmonyId);
                harmony = null;
            }
            if (ReferenceEquals(active, this))
            {
                active = null;
                expectedProvider = null;
            }
            disposed = true;
            Bound = false;
            BoundMethod = null;
            Status = "removed";
        }

        // The event only notes the load; binding waits for the next Poll, outside the loader.
        private void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            try
            {
                if (!disposed && IsProperFlanking(args?.LoadedAssembly)) loadHeard = true;
            }
            catch (Exception)
            {
                // Nothing of the loader is touched.
            }
        }

        private static bool IsProperFlanking(Assembly assembly) =>
            assembly != null && string.Equals(assembly.GetName().Name, AssemblySimpleName, StringComparison.Ordinal);

        private void TryBind()
        {
            if (disposed) return;
            try
            {
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(IsProperFlanking).ToList();
                if (loaded.Count == 0) return;
                if (loaded.Count > 1)
                {
                    // Two copies: which one the game runs cannot be told here. A binding already in place is removed.
                    if (harmony != null) Unbind();
                    Refuse("ambiguous: " + loaded.Count + " assemblies named " + AssemblySimpleName + " are loaded");
                    return;
                }
                if (harmony != null || !attempted.Add(loaded[0])) return;
                Bind(loaded[0]);
            }
            catch (Exception error)
            {
                Unbind();
                Refuse("not bound: " + error.GetType().Name + ": " + error.Message);
            }
        }

        private void Bind(Assembly assembly)
        {
            var identity = Identity(assembly);
            string reason;
            MethodInfo cover, provider;
            if (!Resolve(assembly, out cover, out provider, out reason))
            {
                Refuse("incompatible Proper Flanking (" + identity + "): " + reason);
                return;
            }
            harmony = HarmonyInstance.Create(harmonyId);
            // Kept while the rewrite is registered: Harmony runs every transpiler of a method again whenever another owner patches it.
            active = this;
            expectedProvider = provider;
            transpileVerdict = "the rewrite was not applied";
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            var prefix = trace == null ? null : new HarmonyMethod(typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(CoverCallStarting), flags));
            var postfix = trace == null ? null : new HarmonyMethod(typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(CoverCallReturned), flags));
            binding = true;
            try
            {
                harmony.Patch(cover, prefix, postfix, new HarmonyMethod(typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(CoverTranspiler), flags)));
            }
            finally
            {
                binding = false;
            }
            if (transpileVerdict != "bound")
            {
                Unbind();
                Refuse("incompatible Proper Flanking (" + identity + "): " + transpileVerdict);
                return;
            }
            Bound = true;
            BoundMethod = cover;
            Status = "bound";
            var observed = trace == null ? string.Empty : ObserveReactionDecision(assembly);
            Say(info, "Proper Flanking 2 compatibility bound (" + identity + (assembly.ManifestModule.ModuleVersionId == QualifiedMvid ? ", the qualified build" :
                ", not the qualified build: same members, call site and callers") + "): a mounted pair's rider and mount no longer count as cover " +
                "for each other in Proper Flanking's cover check (attacks of opportunity and soft-cover armour class); cover from any " +
                "other creature is unchanged." + (trace == null ? string.Empty : " Diagnostic trace on" + observed + "."));
        }

        // Diagnostic build only: Proper Flanking's own reaction decision (its prefix on UnitCombatState.AttackOfOpportunity) is observed
        // where it runs, so the trace ties a cover answer to the request that asked for it. Failing that, the rewrite stays bound.
        private string ObserveReactionDecision(Assembly assembly)
        {
            try
            {
                var decision = assembly.GetType(ReactionPatchTypeName, false)?.GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (decision == null) return "; Proper Flanking's reaction decision not found";
                var flags = BindingFlags.Static | BindingFlags.NonPublic;
                harmony.Patch(decision, new HarmonyMethod(typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(DecisionStarting), flags)),
                    new HarmonyMethod(typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(DecisionReturned), flags)), null);
                return string.Empty;
            }
            catch (Exception error)
            {
                return "; Proper Flanking's reaction decision not observed (" + error.GetType().Name + ")";
            }
        }

        // The exact members this rewrite relies on, by name, signature, flag values and callers; anything else is incompatible.
        internal static bool Resolve(Assembly assembly, out MethodInfo cover, out MethodInfo provider, out string reason)
        {
            cover = null;
            provider = null;
            var type = assembly.GetType(CoverTypeName, false);
            if (type == null)
            {
                reason = "no " + CoverTypeName;
                return false;
            }
            const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var covers = type.GetMethods(any).Where(method => method.Name == CoverMethodName).ToArray();
            var providers = type.GetMethods(any).Where(method => method.Name == ProviderMethodName).ToArray();
            if (covers.Length != 1 || providers.Length != 1)
            {
                reason = covers.Length + " " + CoverMethodName + " and " + providers.Length + " " + ProviderMethodName + " methods (one of each expected)";
                return false;
            }
            var mask = covers[0].ReturnType;
            if (!mask.IsEnum || Enum.GetUnderlyingType(mask) != typeof(int) || providers[0].ReturnType != mask || FlagText(mask) != ExpectedFlags)
            {
                reason = "the cover flags are not " + ExpectedFlags + " returned by both methods";
                return false;
            }
            if (!Parameters(covers[0], typeof(UnitEntityData), typeof(UnitEntityData), typeof(AttackType), typeof(ItemEntityWeapon)) ||
                !Parameters(providers[0], typeof(UnitEntityData), typeof(UnitEntityData), typeof(UnitEntityData), typeof(AttackType)))
            {
                reason = "unexpected parameters";
                return false;
            }
            // Who sees the changed answers: exactly the reaction and armour-class prefixes (Coordinated Shot asks providesCoverToFrom).
            var found = CallersOf(assembly, covers[0]);
            if (found == null)
            {
                reason = "the callers of " + CoverMethodName + " could not all be read";
                return false;
            }
            var callers = string.Join(", ", found.OrderBy(name => name, StringComparer.Ordinal).ToArray());
            if (callers != ExpectedCoverCallers)
            {
                reason = CoverMethodName + " is called by [" + callers + "], not exactly [" + ExpectedCoverCallers + "]";
                return false;
            }
            cover = covers[0];
            provider = providers[0];
            reason = null;
            return true;
        }

        private static string FlagText(Type mask) =>
            string.Join(",", Enum.GetNames(mask).Select(name => name + "=" + Convert.ToInt32(Enum.Parse(mask, name))).OrderBy(text => text, StringComparer.Ordinal).ToArray());

        // Every method body of the assembly that calls the target, as Type.Method, by an instruction walk of its IL. Null when the
        // scan is incomplete (a type that does not load, a body that cannot be read, an instruction the walk does not know): an
        // unseen caller cannot be ruled out, so the binding is refused.
        internal static List<string> CallersOf(Assembly assembly, MethodInfo target)
        {
            var callers = new List<string>();
            Type[] types;
            try { types = assembly.GetTypes(); }
            catch (ReflectionTypeLoadException) { return null; }
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var type in types)
            {
                foreach (var method in type.GetMethods(all).Cast<MethodBase>().Concat(type.GetConstructors(all)))
                {
                    byte[] il;
                    try { il = method.GetMethodBody()?.GetILAsByteArray(); }
                    catch (Exception) { return null; }
                    if (il == null) continue;
                    var calls = Calls(il, target.MetadataToken);
                    if (!calls.HasValue) return null;
                    if (calls.Value) callers.Add(type.Name + "." + method.Name);
                }
            }
            return callers;
        }

        private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (OpCode)field.GetValue(null)).GroupBy(code => code.Value).ToDictionary(group => group.Key, group => group.First());

        // Whether the body calls the token; null when the walk meets an instruction it does not know.
        private static bool? Calls(byte[] il, int token)
        {
            var index = 0;
            while (index < il.Length)
            {
                short value = il[index] == 0xFE && index + 1 < il.Length ? (short)(0xFE00 | il[index + 1]) : il[index];
                OpCode code;
                if (!OpCodesByValue.TryGetValue(value, out code)) return null;
                index += code.Size;
                if ((code == OpCodes.Call || code == OpCodes.Callvirt || code == OpCodes.Newobj || code == OpCodes.Ldftn || code == OpCodes.Ldvirtftn) &&
                    index + 4 <= il.Length && BitConverter.ToInt32(il, index) == token) return true;
                switch (code.OperandType)
                {
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar: index += 1; break;
                    case OperandType.InlineVar: index += 2; break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR: index += 8; break;
                    case OperandType.InlineSwitch: index += 4 + 4 * (index + 4 <= il.Length ? BitConverter.ToInt32(il, index) : 0); break;
                    default: index += 4; break;
                }
            }
            return false;
        }

        private static bool Parameters(MethodInfo method, params Type[] expected)
        {
            var parameters = method.GetParameters();
            if (parameters.Length != expected.Length) return false;
            for (var index = 0; index < expected.Length; index++)
            {
                if (parameters[index].ParameterType != expected[index]) return false;
            }
            return true;
        }

        private static string Identity(Assembly assembly)
        {
            try
            {
                return assembly.GetName().Name + " " + assembly.GetName().Version + ", mvid " + assembly.ManifestModule.ModuleVersionId;
            }
            catch (Exception)
            {
                return AssemblySimpleName;
            }
        }

        // Removes this owner's patches. The instance stops being the active one either way, so the rewritten site, if Harmony
        // keeps it, returns Proper Flanking's own values; when Harmony refuses the removal, the handle is kept and the failure
        // reported, so Dispose (an unload) tries again rather than report success with a patch left.
        private void Unbind()
        {
            try
            {
                harmony?.UnpatchAll(harmonyId);
                harmony = null;
            }
            catch (Exception error)
            {
                Fault("the Proper Flanking rewrite was not removed (it is inert; an unload tries again)", error);
            }
            if (ReferenceEquals(active, this))
            {
                active = null;
                expectedProvider = null;
            }
            Bound = false;
            BoundMethod = null;
        }

        private void Refuse(string reason)
        {
            Status = reason;
            Say(warning, "Proper Flanking 2 compatibility not bound: " + reason + ". Proper Flanking keeps its own cover rules, so a mounted " +
                "pair's rider and mount still count as cover for each other there; Mounted Combat is otherwise unaffected.");
        }

        private static void Say(Action<string> sink, string message)
        {
            try
            {
                sink(message);
            }
            catch (Exception)
            {
                // A failing log sink changes nothing.
            }
        }

        private void Fault(string what, Exception error)
        {
            Faults++;
            if (reportedFaults >= MaximumReportedFaults) return;
            reportedFaults++;
            Say(warning, "Proper Flanking 2 compatibility: " + what + " (" + error.GetType().Name + ": " + error.Message + ").");
        }

        // The one rewrite. In Proper Flanking 1.2.3 the site is
        //     ldloc <provider>; ldarg.0; ldarg.1; ldarg.2; call providesCoverToFrom; stloc <contribution>
        // and becomes
        //     ldloc <provider>; ldarg.0; ldarg.1; ldarg.2; call providesCoverToFrom;
        //     ldloc <provider>; ldarg.0; ldarg.1; call Contribution; stloc <contribution>
        // Anything else (no such call, more than one, other loads, a branch landing between the call and the store) is left
        // exactly as found, and the verdict says why.
        private static IEnumerable<CodeInstruction> CoverTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var list = instructions.ToList();
            transpileVerdict = Rewrite(list, expectedProvider);
            // Harmony rebuilds the method, with every transpiler, when another owner patches it or removes its patch. Bound follows
            // each rebuild: an earlier transpiler that hides the site loses the rewrite, and one removed later gives it back. (A later
            // transpiler that removes the inserted instructions is not seen here.)
            var owner = active;
            if (owner != null && owner.harmony != null && !owner.binding) owner.Rebuilt(transpileVerdict);
            return list;
        }

        private void Rebuilt(string verdict)
        {
            if (verdict == "bound")
            {
                if (Bound) return;
                Bound = true;
                Status = "bound";
                Say(info, "Proper Flanking 2 compatibility: the rewrite is applied again after the method was patched again.");
                return;
            }
            if (!Bound) return;
            Bound = false;
            Refuse("the rewrite was lost when the method was patched again: " + verdict);
        }

        internal static string Rewrite(List<CodeInstruction> list, MethodInfo provider)
        {
            if (provider == null) return "no provider method to bind";
            var sites = new List<int>();
            for (var index = 0; index < list.Count; index++)
            {
                if ((list[index].opcode == OpCodes.Call || list[index].opcode == OpCodes.Callvirt) && Equals(list[index].operand, provider)) sites.Add(index);
            }
            if (sites.Count != 1) return sites.Count + " calls of " + ProviderMethodName + " (one expected)";
            var site = sites[0];
            if (site < 4 || site + 1 >= list.Count) return "the call has no complete site";
            var load = list[site - 4];
            if (!IsLocalLoad(load.opcode) || list[site - 3].opcode != OpCodes.Ldarg_0 || list[site - 2].opcode != OpCodes.Ldarg_1 ||
                list[site - 1].opcode != OpCodes.Ldarg_2)
                return "the call's arguments are not `ldloc <provider>; ldarg.0; ldarg.1; ldarg.2`";
            var store = list[site + 1];
            if (!IsLocalStore(store.opcode) || store.labels.Count != 0 || list[site].labels.Count != 0 ||
                list[site - 3].labels.Count != 0 || list[site - 2].labels.Count != 0 || list[site - 1].labels.Count != 0)
                return "the call's result is not stored straight into a local";
            var filter = typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(Contribution), BindingFlags.Static | BindingFlags.NonPublic);
            list.InsertRange(site + 1, new[]
            {
                new CodeInstruction(load.opcode, load.operand),
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Call, filter)
            });
            return "bound";
        }

        private static bool IsLocalLoad(OpCode code) =>
            code == OpCodes.Ldloc || code == OpCodes.Ldloc_S || code == OpCodes.Ldloc_0 || code == OpCodes.Ldloc_1 || code == OpCodes.Ldloc_2 || code == OpCodes.Ldloc_3;

        private static bool IsLocalStore(OpCode code) =>
            code == OpCodes.Stloc || code == OpCodes.Stloc_S || code == OpCodes.Stloc_0 || code == OpCodes.Stloc_1 || code == OpCodes.Stloc_2 || code == OpCodes.Stloc_3;

        // Called by the rewritten site with Proper Flanking's own contribution of one provider (its CoverType, as the 32-bit value it
        // is). Returns it unchanged unless the provider is the mounted partner of the target or of the attacker. A failure returns
        // Proper Flanking's own value.
        internal static int Contribution(int contribution, UnitEntityData provider, UnitEntityData target, UnitEntityData attacker)
        {
            var owner = active;
            if (owner == null || contribution == MountedCoverPartnerPolicy.None) return contribution;
            return owner.Filter(contribution, provider, target, attacker);
        }

        private int Filter(int contribution, UnitEntityData provider, UnitEntityData target, UnitEntityData attacker)
        {
            bool withTarget, withAttacker;
            try
            {
                if (CavalierLiegeRedirect.Exposes(target, attacker)) return MountedCoverPartnerPolicy.None;
                withTarget = samePair(provider, target);
                withAttacker = !withTarget && samePair(provider, attacker);
            }
            catch (Exception error)
            {
                Fault("a cover provider's pair was not read; Proper Flanking's own value was kept", error);
                return contribution;
            }
            var result = MountedCoverPartnerPolicy.Contribution(contribution, withTarget, withAttacker);
            if (result != contribution)
            {
                ExcludedContributions++;
                trace?.CoverPartnerExcluded(provider, withTarget ? target : attacker, target, attacker, contribution);
            }
            return result;
        }

        // Diagnostic build only: observation of each cover question and of Proper Flanking's own answer to it. The answer is read
        // as the boxed value Harmony hands over; nothing is written back.
        // Proper Flanking's reaction prefix is static and has its own parameters named __instance and __result: its UnitCombatState is
        // read by position (__0), and __result here is that prefix's return value (true: native is asked).
        private static void DecisionStarting(UnitCombatState __0, UnitEntityData target) =>
            active?.trace?.ReactionDecisionStarting(__0, target);

        private static void DecisionReturned(UnitCombatState __0, UnitEntityData target, bool __result) =>
            active?.trace?.ReactionDecisionReturned(__0, target, __result);

        private static void CoverCallStarting(UnitEntityData unit, UnitEntityData attacker, AttackType attack_type) =>
            active?.trace?.CoverCallStarting(unit, attacker, (int)attack_type);

        private static void CoverCallReturned(UnitEntityData unit, UnitEntityData attacker, object __result)
        {
            var observer = active?.trace;
            if (observer == null) return;
            int mask;
            try
            {
                mask = Convert.ToInt32(__result);
            }
            catch (Exception)
            {
                mask = -1;
            }
            observer.CoverCallReturned(unit, attacker, mask);
        }
    }
}
