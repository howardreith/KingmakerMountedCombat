using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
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
    // AppDomain's AssemblyLoad event, acted on at the next Poll). A version whose methods or call site differ is left untouched
    // and reported; nothing here can stop this mod from loading.
    internal sealed class ProperFlankingCoverCompatibility : IDisposable
    {
        internal const string AssemblySimpleName = "ProperFlanking20";
        internal const string CoverTypeName = "ProperFlanking20.Cover";
        internal const string CoverMethodName = "hasCoverFrom";
        internal const string ProviderMethodName = "providesCoverToFrom";
        internal const string ProductHarmonyId = "KingmakerMountedCombat.ProperFlankingCover";
        private const int MaximumReportedFaults = 8;

        // The instance whose rewrite is in place (null when none is): the rewritten method's only link to this mod.
        private static ProperFlankingCoverCompatibility active;
        // The transpiler's input and verdict, for the one Patch call in progress (the game's main thread, one call at a time).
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

        internal long Faults { get; private set; }

        internal static bool AnyBound => active != null;

        internal void Start()
        {
            if (disposed) return;
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            subscribed = true;
            TryBind();
        }

        // Called once a frame: binds a Proper Flanking assembly that loaded after Start.
        internal void Poll()
        {
            if (disposed || Bound || !loadHeard) return;
            loadHeard = false;
            TryBind();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (subscribed)
            {
                try { AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad; } catch (Exception) { }
                subscribed = false;
            }
            if (ReferenceEquals(active, this)) active = null;
            if (harmony != null)
            {
                harmony.UnpatchAll(harmonyId);
                harmony = null;
                expectedProvider = null;
            }
            Bound = false;
            BoundMethod = null;
            Status = "removed";
        }

        // The event only notes the load; binding waits for the next Poll, outside the loader.
        private void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            try
            {
                if (!disposed && !Bound && IsProperFlanking(args?.LoadedAssembly)) loadHeard = true;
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
            if (disposed || Bound) return;
            try
            {
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(IsProperFlanking).ToList();
                if (loaded.Count == 0) return;
                if (loaded.Count > 1)
                {
                    Refuse("ambiguous: " + loaded.Count + " assemblies named " + AssemblySimpleName + " are loaded");
                    return;
                }
                if (!attempted.Add(loaded[0])) return;
                Bind(loaded[0]);
            }
            catch (Exception error)
            {
                Unpatch();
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
            // Kept while the rewrite is in place: Harmony runs every transpiler of a method again whenever another owner patches it.
            expectedProvider = provider;
            transpileVerdict = "the rewrite was not applied";
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            var prefix = trace == null ? null : new HarmonyMethod(typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(CoverCallStarting), flags));
            var postfix = trace == null ? null : new HarmonyMethod(typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(CoverCallReturned), flags));
            harmony.Patch(cover, prefix, postfix, new HarmonyMethod(typeof(ProperFlankingCoverCompatibility).GetMethod(nameof(CoverTranspiler), flags)));
            if (transpileVerdict != "bound")
            {
                Unpatch();
                Refuse("incompatible Proper Flanking (" + identity + "): " + transpileVerdict);
                return;
            }
            active = this;
            Bound = true;
            BoundMethod = cover;
            Status = "bound";
            info("Proper Flanking 2 compatibility bound (" + identity + "): a mounted pair's rider and mount no longer count as cover " +
                "for each other in Proper Flanking's cover check (attacks of opportunity and soft-cover armour class); cover from any " +
                "other creature is unchanged." + (trace == null ? string.Empty : " Diagnostic trace on."));
        }

        // The exact members this rewrite relies on, by name, signature and flag value; anything else is incompatible.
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
            if (!mask.IsEnum || Enum.GetUnderlyingType(mask) != typeof(int) || providers[0].ReturnType != mask ||
                !Enum.IsDefined(mask, "None") || Convert.ToInt32(Enum.Parse(mask, "None")) != MountedCoverPartnerPolicy.None)
            {
                reason = "the cover type is not a 32-bit flags enum with None = 0 returned by both methods";
                return false;
            }
            if (!Parameters(covers[0], typeof(UnitEntityData), typeof(UnitEntityData), typeof(AttackType), typeof(ItemEntityWeapon)) ||
                !Parameters(providers[0], typeof(UnitEntityData), typeof(UnitEntityData), typeof(UnitEntityData), typeof(AttackType)))
            {
                reason = "unexpected parameters";
                return false;
            }
            cover = covers[0];
            provider = providers[0];
            reason = null;
            return true;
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

        private void Unpatch()
        {
            try
            {
                harmony?.UnpatchAll(harmonyId);
            }
            catch (Exception error)
            {
                Fault("the Proper Flanking rewrite was not removed", error);
            }
            harmony = null;
            expectedProvider = null;
        }

        private void Refuse(string reason)
        {
            Status = reason;
            try
            {
                warning("Proper Flanking 2 compatibility not bound: " + reason + ". Proper Flanking keeps its own cover rules, so a mounted " +
                    "pair's rider and mount still count as cover for each other there; Mounted Combat is otherwise unaffected.");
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
            try
            {
                warning("Proper Flanking 2 compatibility: " + what + " (" + error.GetType().Name + ": " + error.Message + ").");
            }
            catch (Exception)
            {
                // As above.
            }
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
            // Harmony rebuilds the method, with every transpiler, when another owner patches it later. If that owner's change hides
            // the site, the method is rebuilt without the rewrite: say so rather than report a binding that is gone.
            var owner = active;
            if (owner != null && transpileVerdict != "bound") owner.Lost(transpileVerdict);
            return list;
        }

        private void Lost(string verdict)
        {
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
