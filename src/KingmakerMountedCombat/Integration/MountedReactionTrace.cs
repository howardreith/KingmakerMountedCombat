using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Reflection;
using Harmony12;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Diagnostic build only (BuildIdentity.RangedProvocationTrace; a release never constructs it). Owner report 2026-12-11, Wolf
    // Lair (docs/PROPER-FLANKING-COVER-COMPATIBILITY.md): bounded log lines, each about a mounted pair member, that say for one
    // playtest where an attack of opportunity around a mounted pair goes:
    //   - a ranged attack roll by a pair member, and whether native queued the shooter for provocation (unknown when the roll
    //     site is not bound);
    //   - native's provocation walk for a queued pair member: who threatens it, who threatens its partner (an empty list is
    //     written as []), and how many the mounted ranged provocation repair added;
    //   - each request native makes (UnitCombatState.AttackOfOpportunity, not simulated) by or against a pair member: the
    //     reactions before and after, Proper Flanking's cover answer TO THAT REQUEST (the hasCoverFrom call made inside Proper
    //     Flanking's own reaction prefix for that request, observed when the compatibility is bound), the partner contribution
    //     removed from it, Proper Flanking's decision (native asked or refused), whether Mounted Combat's own guard refused it,
    //     and the final answer;
    //   - each attack of opportunity resolved (native's RuleAttackWithWeapon with IsAttackOfOpportunity; the units and their
    //     roles read before it runs) by or against a pair member, and whether it hit (no-roll when no attack roll was made);
    //   - a cover answer outside a reaction decision (Proper Flanking's armour-class check) from which a partner was removed.
    // Everything is observed where native or Proper Flanking already runs it: no rule, check or request is made a second time
    // to see what it would say, and nothing is written back. Every observer catches its own failures, and stops collecting once
    // the session's lines are written. It has no EventBus subscription (the reviewed subscriber inventory is unchanged).
    internal sealed class MountedReactionTrace : IDisposable
    {
        internal const string ProductHarmonyId = "KingmakerMountedCombat.ReactionTrace";
        internal const int MaximumLines = 400;
        internal const int MaximumCoverLines = 120;
        private const int MaximumOpen = 16;
        private const string Prefix = "Mounted reaction trace: ";

        private static MountedReactionTrace installed;

        private readonly Func<UnitEntityData, string> roleOf;
        private readonly Func<UnitEntityData, UnitEntityData> partnerOf;
        private readonly Action<string> write;
        private readonly Func<int> frame;
        private readonly Func<bool> turnBased;
        private readonly Func<bool> rollSiteBound;
        private readonly string harmonyId;
        private readonly List<Request> requests = new List<Request>();
        private readonly List<Decision> decisions = new List<Decision>();
        private readonly List<CoverCall> covers = new List<CoverCall>();
        private readonly List<Attack> attacks = new List<Attack>();
        private readonly HashSet<RuleAttackRoll> queuedRolls = new HashSet<RuleAttackRoll>();
        private HarmonyInstance harmony;
        private int lines, coverLines, sequence, openFrame = int.MinValue;
        private bool disposed, queueOverflow;

        // roleOf: "rider" or "mount" for a member of a current mounted pair, otherwise null. partnerOf: the other member, or null.
        // rollSiteBound: whether the ranged roll handler's call site (which reports native's queueing) is bound.
        internal MountedReactionTrace(Func<UnitEntityData, string> roleOf, Func<UnitEntityData, UnitEntityData> partnerOf, Action<string> write,
            Func<int> frame, Func<bool> turnBased, Func<bool> rollSiteBound, string harmonyId)
        {
            this.roleOf = roleOf ?? throw new ArgumentNullException(nameof(roleOf));
            this.partnerOf = partnerOf ?? throw new ArgumentNullException(nameof(partnerOf));
            this.write = write ?? throw new ArgumentNullException(nameof(write));
            this.frame = frame ?? throw new ArgumentNullException(nameof(frame));
            this.turnBased = turnBased ?? throw new ArgumentNullException(nameof(turnBased));
            this.rollSiteBound = rollSiteBound ?? throw new ArgumentNullException(nameof(rollSiteBound));
            this.harmonyId = string.IsNullOrEmpty(harmonyId) ? ProductHarmonyId : harmonyId;
        }

        internal int Lines => lines;

        internal string LastLine { get; private set; }

        private bool Full => disposed || lines >= MaximumLines;
        // Only a scoped lab observer subscribes. A missing pair of request
        // callbacks must never count as evidence of a non-provoking move.
        internal event Action<int, UnitEntityData, UnitEntityData, int, int, bool, string> ObservedRequest;
        internal event Action<int, UnitEntityData, UnitEntityData> ObservedRequestStart;
        private bool requestGap;
        internal bool RequestCoverage => installed == this && !Full && !requestGap && requests.Count == 0;
        internal bool CoversRequests(UnitEntityData rider, UnitEntityData mount)
        {
            if (!RequestCoverage || !MountedPatchController.ObservesReactionVeto(this) ||
                ObservedRequest == null || ObservedRequestStart == null || roleOf(rider) == null || roleOf(mount) == null) return false;
            var method = typeof(UnitCombatState).GetMethod("AttackOfOpportunity", new[] { typeof(UnitEntityData), typeof(bool) });
            var info = harmony.GetPatchInfo(method);
            return info != null &&
                info.Prefixes.Count(p => p.owner == harmonyId && p.patch.DeclaringType == typeof(MountedReactionTrace) &&
                    p.patch.Name == nameof(RequestPrefix)) == 1 &&
                info.Postfixes.Count(p => p.owner == harmonyId && p.patch.DeclaringType == typeof(MountedReactionTrace) &&
                    p.patch.Name == nameof(RequestPostfix)) == 1 &&
                info.Prefixes.Any(p => p.patch.DeclaringType?.DeclaringType == typeof(MountedPatchController) &&
                    p.patch.Name == "AttackOfOpportunityPrefix");
        }

        // The request observer runs first and last around everything else on the method (whatever another mod's load order), so it
        // sees the reactions before any prefix and the final answer after every postfix.
        internal void Install()
        {
            harmony = HarmonyInstance.Create(harmonyId);
            try
            {
                const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
                var request = typeof(UnitCombatState).GetMethod("AttackOfOpportunity", BindingFlags.Instance | BindingFlags.Public, null,
                    new[] { typeof(UnitEntityData), typeof(bool) }, null);
                var roll = typeof(UnitCombatEngagementController).GetMethod("OnEventDidTrigger", BindingFlags.Instance | BindingFlags.Public, null,
                    new[] { typeof(RuleAttackRoll) }, null);
                var attack = typeof(RuleAttackWithWeapon).GetMethod("OnTrigger", BindingFlags.Instance | BindingFlags.Public, null,
                    new[] { typeof(RulebookEventContext) }, null);
                if (request == null || roll == null || attack == null) throw new MissingMethodException("A native method the trace observes was not found.");
                harmony.Patch(request,
                    new HarmonyMethod(typeof(MountedReactionTrace).GetMethod(nameof(RequestPrefix), flags)) { prioritiy = Priority.First },
                    new HarmonyMethod(typeof(MountedReactionTrace).GetMethod(nameof(RequestPostfix), flags)) { prioritiy = Priority.Last }, null);
                harmony.Patch(roll, null, new HarmonyMethod(typeof(MountedReactionTrace).GetMethod(nameof(RollPostfix), flags)) { prioritiy = Priority.Last }, null);
                harmony.Patch(attack,
                    new HarmonyMethod(typeof(MountedReactionTrace).GetMethod(nameof(AttackPrefix), flags)) { prioritiy = Priority.First },
                    new HarmonyMethod(typeof(MountedReactionTrace).GetMethod(nameof(AttackPostfix), flags)) { prioritiy = Priority.Last }, null);
                installed = this;
                Write("on (at most " + MaximumLines + " lines a session). Lines name units as Name#id and their mounted role in brackets.");
            }
            catch
            {
                harmony.UnpatchAll(harmonyId);
                harmony = null;
                throw;
            }
        }

        // Removes the trace's patches. A removal Harmony refuses is thrown and nothing is let go, so a later Dispose tries again.
        public void Dispose()
        {
            if (disposed) return;
            if (harmony != null)
            {
                harmony.UnpatchAll(harmonyId);
                harmony = null;
            }
            disposed = true;
            if (ReferenceEquals(installed, this)) installed = null;
            requests.Clear();
            decisions.Clear();
            covers.Clear();
            attacks.Clear();
            queuedRolls.Clear();
        }

        // Observations left open by a call whose postfix never ran (another patch threw) end with the frame they were opened in.
        private void ForgetEarlierFrames()
        {
            var now = Safe(frame);
            if (now == openFrame) return;
            openFrame = now;
            if (requests.Count != 0) requestGap = true;
            requests.Clear();
            decisions.Clear();
            covers.Clear();
            attacks.Clear();
            queuedRolls.Clear();
        }

        // ---- the ranged roll --------------------------------------------------------------------------------------------------------

        // The bound roll site calls this right after native's own ProvokeAttackOfOpportunity for the roll it is handling.
        internal void RollQueued(UnitEntityData unit, RuleAttackRoll rule)
        {
            try
            {
                if (Full || rule == null) return;
                ForgetEarlierFrames();
                if (queuedRolls.Count < MaximumOpen) queuedRolls.Add(rule);
                else queueOverflow = true;
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        private static void RollPostfix(RuleAttackRoll evt) => installed?.RollObserved(evt);

        private void RollObserved(RuleAttackRoll rule)
        {
            try
            {
                if (Full || rule == null) return;
                ForgetEarlierFrames();
                var queued = queuedRolls.Remove(rule);
                var overflow = queueOverflow && !queued;
                if (queuedRolls.Count == 0) queueOverflow = false;
                if (rule.AttackType != AttackType.Ranged && rule.AttackType != AttackType.RangedTouch) return;
                var shooter = rule.Initiator;
                if (roleOf(shooter) == null) return;
                Write("ranged roll: shooter=" + Name(shooter) + "; target=" + Name(rule.Target) + "; weapon=" + (rule.Weapon?.Blueprint?.name ?? "<none>") +
                    "; attackType=" + rule.AttackType + "; doNotProvoke=" + YesNo(rule.DoNotProvokeAttacksOfOpportunity) +
                    "; nativeQueuedShooter=" + (queued ? "yes" : overflow ? "unknown (too many open rolls)" : Safe(rollSiteBound) ? "no" : "unknown (roll site not bound)") +
                    "; " + Context());
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        // ---- native's provocation walk -------------------------------------------------------------------------------------------

        // The bound tick site calls this after it decided what native's loop asks for the queued unit. native is the collection
        // native read for that unit (enumerated here once more, read only); added is how many units the repair handed over beside it.
        // The partner's holders are read through the game's own getter (read only).
        internal void WalkStarting(UnitEntityData unit, IEnumerable<UnitEntityData> native, long added)
        {
            try
            {
                if (Full || roleOf(unit) == null) return;
                var partner = partnerOf(unit);
                Write("provocation walk: provoker=" + Name(unit) + "; threatenProvoker=[" + Names(native) + "]; partner=" + Name(partner) +
                    "; threatenPartner=[" + (partner?.CombatState == null ? "<unknown>" : Names(partner.CombatState.EngagedBy)) + "]; addedByMountedRepair=" +
                    added.ToString(CultureInfo.InvariantCulture) + "; " + Context());
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        // ---- each request --------------------------------------------------------------------------------------------------------

        private static void RequestPrefix(UnitCombatState __instance, UnitEntityData target, bool simulate) =>
            installed?.RequestStarting(__instance, target, simulate);

        private static void RequestPostfix(UnitCombatState __instance, UnitEntityData target, bool simulate, bool __result) =>
            installed?.RequestReturned(__instance, target, simulate, __result);

        private void RequestStarting(UnitCombatState state, UnitEntityData target, bool simulate)
        {
            try
            {
                if (Full || state?.Unit == null || target == null) return;
                ForgetEarlierFrames();
                var attacker = state.Unit;
                if (roleOf(attacker) == null && roleOf(target) == null) return;
                if (requests.Count >= MaximumOpen) { requestGap = true; requests.RemoveAt(0); }
                // A preview (simulated request) has a silent scope of its own, so Proper Flanking's answer to it is never taken
                // for an enclosing real request's.
                requests.Add(simulate
                    ? new Request { State = state, Attacker = attacker, Target = target, Simulated = true }
                    : new Request
                    {
                        State = state, Attacker = attacker, Target = target, Number = ++sequence,
                        ReactionsBefore = Safe(() => state.AttackOfOpportunityCount),
                        PerRound = Safe(() => state.AttackOfOpportunityPerRound),
                        Readings = Readings(state, target)
                    });
                if (!simulate) ObservedRequestStart?.Invoke(sequence, attacker, target);
            }
            catch (Exception)
            {
                requestGap = true;
            }
        }

        // Mounted Combat's own stock guard (MountedPatchController.AttackOfOpportunityPrefix) refused the request.
        internal void RequestRefusedByMountedCombat(UnitCombatState state, UnitEntityData target)
        {
            var request = Open(state, target);
            if (request != null) request.MountedCombatRefused = true;
        }

        private void RequestReturned(UnitCombatState state, UnitEntityData target, bool simulate, bool accepted)
        {
            try
            {
                if (Full) return;
                var request = Open(state, target, simulate);
                if (request == null)
                {
                    if (roleOf(state?.Unit) != null || roleOf(target) != null) requestGap = true;
                    return;
                }
                requests.Remove(request);
                if (simulate) return;
                var after = Safe(() => state.AttackOfOpportunityCount);
                string decision = !request.DecisionObserved ? "not-observed" : request.ProperFlankingRunsNative ? "allowed" : "refused";
                string refusedBy;
                if (accepted) refusedBy = "-";
                else if (request.DecisionObserved && !request.ProperFlankingRunsNative) refusedBy = "proper-flanking-cover";
                else if (request.MountedCombatRefused) refusedBy = "mounted-combat-guard";
                else refusedBy = "native-eligibility-or-another-patch";
                ObservedRequest?.Invoke(request.Number, request.Attacker, request.Target,
                    request.ReactionsBefore, after, accepted, refusedBy);
                Write("request #" + request.Number + ": attacker=" + Name(request.Attacker) + "; target=" + Name(request.Target) +
                    "; reactionsBefore=" + request.ReactionsBefore + "/" + request.PerRound + "; " + request.Readings +
                    "; properFlankingCover=" + (request.CoverAsked ? MountedCoverPartnerPolicy.Describe(request.Cover) : request.DecisionObserved ? "not-asked" : "not-observed") +
                    "; partnerCoverRemoved=[" + string.Join(",", request.Removed.ToArray()) + "]; properFlankingDecision=" + decision +
                    "; answer=" + (accepted ? "accepted" : "refused") + "; refusedBy=" + refusedBy + "; reactionsAfter=" + after +
                    (after < request.ReactionsBefore ? " (spent)" : string.Empty) + "; " + Context());
            }
            catch (Exception)
            {
                requestGap = true;
            }
        }

        // The innermost open scope of that unit against that target (a preview's included).
        private Request Open(UnitCombatState state, UnitEntityData target)
        {
            for (var index = requests.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(requests[index].State, state) && ReferenceEquals(requests[index].Target, target)) return requests[index];
            }
            return null;
        }

        private Request Open(UnitCombatState state, UnitEntityData target, bool simulated)
        {
            for (var index = requests.Count - 1; index >= 0; index--)
            {
                var request = requests[index];
                if (ReferenceEquals(request.State, state) && ReferenceEquals(request.Target, target) && request.Simulated == simulated) return request;
            }
            return null;
        }

        // What native's own eligibility reads, as they stand when the request starts (properties only).
        private static string Readings(UnitCombatState state, UnitEntityData target)
        {
            return "canActInCombat=" + YesNo(Safe(() => state.CanActInCombat)) +
                "; targetRemembersAttacker=" + YesNo(Safe(() => target.Memory.Contains(state.Unit)));
        }

        // ---- Proper Flanking's reaction decision and cover answers (while its compatibility rewrite is bound) ------------------------

        // Proper Flanking's prefix on UnitCombatState.AttackOfOpportunity starts deciding a request (it runs for previews too).
        internal void ReactionDecisionStarting(UnitCombatState state, UnitEntityData target)
        {
            try
            {
                if (Full || state == null) return;
                ForgetEarlierFrames();
                if (decisions.Count >= MaximumOpen) decisions.RemoveAt(0);
                decisions.Add(new Decision { State = state, Target = target });
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        internal void ReactionDecisionReturned(UnitCombatState state, UnitEntityData target, bool runsNative)
        {
            try
            {
                if (Full) return;
                for (var index = decisions.Count - 1; index >= 0; index--)
                {
                    if (!ReferenceEquals(decisions[index].State, state) || !ReferenceEquals(decisions[index].Target, target)) continue;
                    decisions.RemoveAt(index);
                    break;
                }
                var request = Open(state, target);
                if (request == null || request.DecisionObserved) return;
                request.DecisionObserved = true;
                request.ProperFlankingRunsNative = runsNative;
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        internal void CoverCallStarting(UnitEntityData unit, UnitEntityData attacker, int attackType)
        {
            try
            {
                if (Full) return;
                ForgetEarlierFrames();
                if (covers.Count >= MaximumOpen) covers.RemoveAt(0);
                // A cover question asked inside a reaction decision about that decision's own target and reacting unit is the decision's.
                Decision owner = null;
                if (decisions.Count != 0)
                {
                    var top = decisions[decisions.Count - 1];
                    if (ReferenceEquals(top.Target, unit) && ReferenceEquals(top.State?.Unit, attacker)) owner = top;
                }
                covers.Add(new CoverCall { Unit = unit, Attacker = attacker, AttackType = attackType, Decision = owner });
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        internal void CoverPartnerExcluded(UnitEntityData provider, UnitEntityData partnerOfProvider, UnitEntityData unit, UnitEntityData attacker, int contribution)
        {
            try
            {
                if (Full || covers.Count == 0) return;
                covers[covers.Count - 1].Removed.Add(Name(provider) + " (partner of " + Name(partnerOfProvider) + "): " + MountedCoverPartnerPolicy.Describe(contribution));
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        internal void CoverCallReturned(UnitEntityData unit, UnitEntityData attacker, int mask)
        {
            try
            {
                if (Full || covers.Count == 0) return;
                var call = covers[covers.Count - 1];
                covers.RemoveAt(covers.Count - 1);
                if (!ReferenceEquals(call.Unit, unit) || !ReferenceEquals(call.Attacker, attacker)) return;
                if (call.Decision != null)
                {
                    // The answer Proper Flanking's reaction decision got (a preview's has no request and is not written).
                    var request = Open(call.Decision.State, call.Decision.Target);
                    if (request != null && !request.CoverAsked)
                    {
                        request.CoverAsked = true;
                        request.Cover = mask;
                        request.Removed.AddRange(call.Removed);
                    }
                    return;
                }
                // Any other answer (its armour-class check): written only when a partner's contribution was removed from it.
                if (call.Removed.Count == 0 || coverLines >= MaximumCoverLines) return;
                coverLines++;
                Write("cover (armour class or other check): target=" + Name(unit) + "; attacker=" + Name(attacker) + "; attackType=" +
                    (AttackType)call.AttackType + "; partnerCoverRemoved=[" + string.Join(",", call.Removed.ToArray()) + "]; properFlankingCover=" +
                    MountedCoverPartnerPolicy.Describe(mask) + " (armour-class reading " + MountedCoverPartnerPolicy.ArmourClassReading(mask) + "); " + Context());
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        // ---- the attacks native resolved --------------------------------------------------------------------------------------

        private static void AttackPrefix(RuleAttackWithWeapon __instance) => installed?.AttackStarting(__instance);

        private static void AttackPostfix(RuleAttackWithWeapon __instance) => installed?.AttackResolved(__instance);

        // The units are named, with their roles, before the attack runs (a hit may end a pair).
        private void AttackStarting(RuleAttackWithWeapon evt)
        {
            try
            {
                if (Full || evt == null || !evt.IsAttackOfOpportunity) return;
                ForgetEarlierFrames();
                if (roleOf(evt.Initiator) == null && roleOf(evt.Target) == null) return;
                if (attacks.Count >= MaximumOpen) attacks.RemoveAt(0);
                attacks.Add(new Attack { Rule = evt, Attacker = Name(evt.Initiator), Target = Name(evt.Target), Weapon = evt.Weapon?.Blueprint?.name ?? "<none>" });
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        private void AttackResolved(RuleAttackWithWeapon evt)
        {
            try
            {
                if (Full || evt == null) return;
                for (var index = attacks.Count - 1; index >= 0; index--)
                {
                    var attack = attacks[index];
                    if (!ReferenceEquals(attack.Rule, evt)) continue;
                    attacks.RemoveAt(index);
                    var roll = evt.AttackRoll;
                    Write("attack of opportunity resolved: attacker=" + attack.Attacker + "; target=" + attack.Target + "; weapon=" + attack.Weapon +
                        "; hit=" + (roll == null ? "no-roll" : YesNo(Safe(() => roll.IsHit))) + "; " + Context());
                    return;
                }
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        // ---- writing ----------------------------------------------------------------------------------------------------------

        private void Write(string text)
        {
            try
            {
                if (lines >= MaximumLines) return;
                lines++;
                LastLine = Prefix + text;
                write(LastLine);
                if (lines == MaximumLines)
                {
                    // Nothing more is collected: let go of every open observation (rules and units) now.
                    requests.Clear();
                    decisions.Clear();
                    covers.Clear();
                    attacks.Clear();
                    queuedRolls.Clear();
                    write(Prefix + MaximumLines + " lines written; nothing more is written this session.");
                }
            }
            catch (Exception)
            {
                // A failing log sink changes nothing.
            }
        }

        private string Context()
        {
            return "frame=" + Safe(frame) + "; mode=" + (Safe(turnBased) ? "turn-based" : "real-time");
        }

        private string Name(UnitEntityData unit)
        {
            if (unit == null) return "<none>";
            string name, id, role;
            try { name = unit.CharacterName; } catch (Exception) { name = null; }
            try { id = unit.UniqueId; } catch (Exception) { id = null; }
            try { role = roleOf(unit); } catch (Exception) { role = null; }
            return (string.IsNullOrEmpty(name) ? "<unnamed>" : name) + "#" + (id == null ? "?" : id.Length > 8 ? id.Substring(0, 8) : id) +
                (role == null ? string.Empty : "[" + role + "]");
        }

        private string Names(IEnumerable<UnitEntityData> units)
        {
            if (units == null) return "<none>";
            var parts = new List<string>();
            foreach (var unit in units)
            {
                if (unit != null) parts.Add(Name(unit));
            }
            return string.Join(",", parts.ToArray());
        }

        private static string YesNo(bool value) => value ? "yes" : "no";

        private static T Safe<T>(Func<T> read)
        {
            try
            {
                return read();
            }
            catch (Exception)
            {
                return default(T);
            }
        }

        private sealed class Request
        {
            internal UnitCombatState State;
            internal UnitEntityData Attacker, Target;
            internal int Number, ReactionsBefore, PerRound, Cover;
            internal string Readings;
            internal bool CoverAsked, MountedCombatRefused, DecisionObserved, ProperFlankingRunsNative, Simulated;
            internal readonly List<string> Removed = new List<string>();
        }

        private sealed class Decision
        {
            internal UnitCombatState State;
            internal UnitEntityData Target;
        }

        private sealed class CoverCall
        {
            internal UnitEntityData Unit, Attacker;
            internal int AttackType;
            internal Decision Decision;
            internal readonly List<string> Removed = new List<string>();
        }

        private sealed class Attack
        {
            internal RuleAttackWithWeapon Rule;
            internal string Attacker, Target, Weapon;
        }
    }
}
