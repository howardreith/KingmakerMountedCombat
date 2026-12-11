using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Harmony12;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Diagnostic build only (BuildIdentity.RangedProvocationTrace; a release never constructs it). Owner report 2026-12-11, Wolf
    // Lair (docs/PROPER-FLANKING-COVER-COMPATIBILITY.md): bounded log lines, each about a mounted pair member, that say for one
    // playtest where an attack of opportunity around a mounted pair goes:
    //   - a ranged attack roll by a pair member, and whether native queued the shooter for provocation;
    //   - native's provocation walk for a queued pair member: who threatens it, who threatens its partner (an empty list is
    //     written as []), and how many the mounted ranged provocation repair added;
    //   - each request native makes (UnitCombatState.AttackOfOpportunity, not simulated) by or against a pair member: the
    //     reactions left before and after, Proper Flanking's cover answer to it, the partner contribution removed from that
    //     answer and what it was, whether Mounted Combat's own guard refused it, and the answer;
    //   - each attack of opportunity native started (IAttackOfOpportunityHandler) and resolved (RuleAttackWithWeapon with
    //     IsAttackOfOpportunity) by or against a pair member;
    //   - a cover answer outside a request (Proper Flanking's armour-class check) from which a partner was removed.
    // Everything is observed where native or Proper Flanking already runs it: no rule, check or request is made a second time
    // to see what it would say, and nothing is written back. Every observer catches its own failures.
    internal sealed class MountedReactionTrace : IDisposable, IAttackOfOpportunityHandler, IGlobalRulebookHandler<RuleAttackWithWeapon>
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
        private readonly string harmonyId;
        private readonly List<Request> requests = new List<Request>();
        private readonly List<CoverCall> covers = new List<CoverCall>();
        private HarmonyInstance harmony;
        private IDisposable subscription;
        private RuleAttackRoll queuedRoll;
        private int lines, coverLines, sequence;
        private bool disposed;

        // roleOf: "rider" or "mount" for a member of a current mounted pair, otherwise null. partnerOf: the other member, or null.
        internal MountedReactionTrace(Func<UnitEntityData, string> roleOf, Func<UnitEntityData, UnitEntityData> partnerOf, Action<string> write,
            Func<int> frame, Func<bool> turnBased, string harmonyId)
        {
            this.roleOf = roleOf ?? throw new ArgumentNullException(nameof(roleOf));
            this.partnerOf = partnerOf ?? throw new ArgumentNullException(nameof(partnerOf));
            this.write = write ?? throw new ArgumentNullException(nameof(write));
            this.frame = frame ?? throw new ArgumentNullException(nameof(frame));
            this.turnBased = turnBased ?? throw new ArgumentNullException(nameof(turnBased));
            this.harmonyId = string.IsNullOrEmpty(harmonyId) ? ProductHarmonyId : harmonyId;
        }

        internal int Lines => lines;

        internal string LastLine { get; private set; }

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
                if (request == null || roll == null) throw new MissingMethodException("The native request or ranged roll handler was not found.");
                harmony.Patch(request,
                    new HarmonyMethod(typeof(MountedReactionTrace).GetMethod(nameof(RequestPrefix), flags)) { prioritiy = Priority.First },
                    new HarmonyMethod(typeof(MountedReactionTrace).GetMethod(nameof(RequestPostfix), flags)) { prioritiy = Priority.Last }, null);
                harmony.Patch(roll, null, new HarmonyMethod(typeof(MountedReactionTrace).GetMethod(nameof(RollPostfix), flags)) { prioritiy = Priority.Last }, null);
                subscription = EventBus.Subscribe(this);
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

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (ReferenceEquals(installed, this)) installed = null;
            try { subscription?.Dispose(); } catch (Exception) { }
            subscription = null;
            harmony?.UnpatchAll(harmonyId);
            harmony = null;
            requests.Clear();
            covers.Clear();
        }

        // ---- the ranged roll --------------------------------------------------------------------------------------------------------

        // The bound roll site calls this right after native's own ProvokeAttackOfOpportunity for the roll it is handling.
        internal void RollQueued(UnitEntityData unit, RuleAttackRoll rule)
        {
            queuedRoll = rule;
        }

        private static void RollPostfix(RuleAttackRoll evt) => installed?.RollObserved(evt);

        private void RollObserved(RuleAttackRoll rule)
        {
            try
            {
                if (disposed || rule == null) return;
                var queued = ReferenceEquals(queuedRoll, rule);
                if (queued) queuedRoll = null;
                if (rule.AttackType != AttackType.Ranged && rule.AttackType != AttackType.RangedTouch) return;
                var shooter = rule.Initiator;
                if (roleOf(shooter) == null) return;
                Write("ranged roll: shooter=" + Name(shooter) + "; target=" + Name(rule.Target) + "; weapon=" + (rule.Weapon?.Blueprint?.name ?? "<none>") +
                    "; attackType=" + rule.AttackType + "; doNotProvoke=" + YesNo(rule.DoNotProvokeAttacksOfOpportunity) +
                    "; nativeQueuedShooter=" + YesNo(queued) + "; " + Context());
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        // ---- native's provocation walk -------------------------------------------------------------------------------------------

        // The bound tick site calls this after it decided what native's loop asks for the queued unit. native is the collection
        // native read for that unit (enumerated here once more, read only); added is how many units the repair handed over beside it.
        internal void WalkStarting(UnitEntityData unit, IEnumerable<UnitEntityData> native, long added)
        {
            try
            {
                if (disposed || roleOf(unit) == null) return;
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
                if (disposed || state?.Unit == null || target == null) return;
                var attacker = state.Unit;
                var attackerRole = roleOf(attacker);
                var targetRole = roleOf(target);
                if (attackerRole == null && targetRole == null) return;
                // A request whose postfix never ran (another prefix threw) is let go here, once the stack is full.
                if (requests.Count >= MaximumOpen) requests.RemoveAt(0);
                // A simulated request (a preview) is followed too, only so that Proper Flanking's answer to it is not taken for
                // another check's; it writes nothing.
                requests.Add(simulate
                    ? new Request { State = state, Attacker = attacker, Target = target, Simulated = true }
                    : new Request
                    {
                        State = state, Attacker = attacker, Target = target, Number = ++sequence,
                        ReactionsBefore = Safe(() => state.AttackOfOpportunityCount),
                        PerRound = Safe(() => state.AttackOfOpportunityPerRound),
                        Readings = Readings(state, target)
                    });
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        // Mounted Combat's own stock guard (MountedPatchController.AttackOfOpportunityPrefix) refused the request.
        internal void RequestRefusedByMountedCombat(UnitCombatState state, UnitEntityData target)
        {
            // The innermost open request of that unit against that target (Mounted Combat's guard runs inside it).
            for (var index = requests.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(requests[index].State, state) && ReferenceEquals(requests[index].Target, target))
                {
                    requests[index].MountedCombatRefused = true;
                    return;
                }
            }
        }

        private void RequestReturned(UnitCombatState state, UnitEntityData target, bool simulate, bool accepted)
        {
            try
            {
                if (disposed) return;
                var request = Open(state, target, simulate);
                if (request == null) return;
                requests.Remove(request);
                if (simulate) return;
                var after = Safe(() => state.AttackOfOpportunityCount);
                string refusedBy;
                if (accepted) refusedBy = "-";
                else if (request.CoverAsked && MountedCoverPartnerPolicy.RefusesOpportunity(request.Cover)) refusedBy = "proper-flanking-cover";
                else if (request.MountedCombatRefused) refusedBy = "mounted-combat-guard";
                else refusedBy = "native-eligibility-or-another-patch";
                Write("request #" + request.Number + ": attacker=" + Name(request.Attacker) + "; target=" + Name(request.Target) +
                    "; reactionsBefore=" + request.ReactionsBefore + "/" + request.PerRound + "; " + request.Readings +
                    "; properFlankingCover=" + (request.CoverAsked ? MountedCoverPartnerPolicy.Describe(request.Cover) : "not-asked") +
                    "; partnerCoverRemoved=[" + string.Join(",", request.Removed.ToArray()) + "]" +
                    "; answer=" + (accepted ? "accepted" : "refused") + "; refusedBy=" + refusedBy + "; reactionsAfter=" + after +
                    (accepted && after < request.ReactionsBefore ? " (spent)" : string.Empty) + "; " + Context());
            }
            catch (Exception)
            {
                // Observation only.
            }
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

        // What native's own eligibility reads, as they stand when the request starts (properties and the threat hand only).
        private static string Readings(UnitCombatState state, UnitEntityData target)
        {
            return "canActInCombat=" + YesNo(Safe(() => state.CanActInCombat)) +
                "; threatHand=" + YesNo(Safe(() => state.Unit.GetThreatHand() != null)) +
                "; targetRemembersAttacker=" + YesNo(Safe(() => target.Memory.Contains(state.Unit)));
        }

        // ---- Proper Flanking's cover answers (only while its compatibility rewrite is bound) ---------------------------------------

        internal void CoverCallStarting(UnitEntityData unit, UnitEntityData attacker, int attackType)
        {
            try
            {
                if (disposed) return;
                if (covers.Count >= MaximumOpen) covers.RemoveAt(0);
                covers.Add(new CoverCall { Unit = unit, Attacker = attacker, AttackType = attackType });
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
                if (disposed || covers.Count == 0) return;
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
                if (disposed || covers.Count == 0) return;
                var call = covers[covers.Count - 1];
                covers.RemoveAt(covers.Count - 1);
                if (!ReferenceEquals(call.Unit, unit) || !ReferenceEquals(call.Attacker, attacker)) return;
                // Proper Flanking's attack-of-opportunity prefix asks about the request's own target and attacker before native
                // runs; the first such answer inside an open request is that request's.
                for (var index = requests.Count - 1; index >= 0; index--)
                {
                    var request = requests[index];
                    if (!request.CoverAsked && ReferenceEquals(request.Target, unit) && ReferenceEquals(request.Attacker, attacker))
                    {
                        request.CoverAsked = true;
                        request.Cover = mask;
                        request.Removed.AddRange(call.Removed);
                        return;
                    }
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

        // ---- the attacks native started and resolved -----------------------------------------------------------------------------

        public void HandleAttackOfOpportunity(UnitEntityData attacker, UnitEntityData target)
        {
            try
            {
                if (disposed || roleOf(attacker) == null && roleOf(target) == null) return;
                Write("attack of opportunity started by native: attacker=" + Name(attacker) + "; target=" + Name(target) + "; " + Context());
            }
            catch (Exception)
            {
                // Observation only.
            }
        }

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
        {
        }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            try
            {
                if (disposed || evt == null || !evt.IsAttackOfOpportunity || roleOf(evt.Initiator) == null && roleOf(evt.Target) == null) return;
                Write("attack of opportunity resolved: attacker=" + Name(evt.Initiator) + "; target=" + Name(evt.Target) + "; weapon=" +
                    (evt.Weapon?.Blueprint?.name ?? "<none>") + "; hit=" + YesNo(Safe(() => evt.AttackRoll != null && evt.AttackRoll.IsHit)) + "; " + Context());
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
                if (lines == MaximumLines) write(Prefix + MaximumLines + " lines written; nothing more is written this session.");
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
            internal bool CoverAsked, MountedCombatRefused, Simulated;
            internal readonly List<string> Removed = new List<string>();
        }

        private sealed class CoverCall
        {
            internal UnitEntityData Unit, Attacker;
            internal int AttackType;
            internal readonly List<string> Removed = new List<string>();
        }
    }
}
