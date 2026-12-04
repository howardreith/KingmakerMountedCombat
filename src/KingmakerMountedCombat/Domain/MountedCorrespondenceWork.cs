using System;

namespace KingmakerMountedCombat.Domain
{
    // PR-2 round 65 (Pro review of experiment 5A, 2026-12-04): one deterministic allowance of route-correspondence work for each
    // admission or redelivery decision. Correspondence is the comparison of a historical route with a fresh one: the retained
    // sight-sample search, the queued-stop search, witness construction and every nested comparison under them.
    //
    // One unit is one step of that work: one iteration of a correspondence loop over vertices, witnesses, anchors or candidate
    // pairs, or one evaluation in the represented-value bisection. Counts depend only on the route geometry, never on time.
    //
    // The decision that opens the allowance shares it with every candidate and retry it evaluates. A search that cannot decide
    // (ambiguity) returns as before, so an independently qualified alternative may still proceed while the allowance remains.
    // Exhaustion is different: it ends the whole decision at once with MountedCorrespondenceExhausted, and only the owning decision
    // turns that into its own lawful refusal.
    internal sealed class MountedCorrespondenceWork
    {
        // Production allowance per decision, measured on the connected harness with the allowance lifted (round-65 evidence):
        // every decision that ends in a strike used at most 122,664 units; the 64-edge parallel routes at X=128 use 1,194,052;
        // the costliest existing control, a blind refusal, uses 6,517,332. This allowance keeps every existing verdict and makes
        // the worst case finite. A smaller value would end those blind refusal searches earlier, as the same lawful refusal.
        internal const long DecisionAllowance = 8000000;

        [ThreadStatic] private static MountedCorrespondenceWork current;
        [ThreadStatic] private static string lastDecision;
        [ThreadStatic] private static long lastUsed;
        [ThreadStatic] private static bool lastExhausted;
        [ThreadStatic] private static long peakUsed;
        [ThreadStatic] private static long allowanceOverride;

        // Offline evidence only: when positive, the allowance of decisions opened afterwards on this thread. Production never sets
        // it. The connected harness uses it to force exhaustion through the real decision paths.
        internal static long AllowanceOverride
        {
            get => allowanceOverride;
            set => allowanceOverride = value;
        }

        private MountedCorrespondenceWork(string decision, long allowance)
        {
            Decision = decision;
            Allowance = allowance;
        }

        internal string Decision { get; }
        internal long Allowance { get; }
        internal long Used { get; private set; }

        // The work of the last decision that closed on this thread, for diagnostics and evidence.
        internal static string LastDecision => lastDecision;
        internal static long LastUsed => lastUsed;
        internal static bool LastExhausted => lastExhausted;
        // The most work any closed decision used on this thread since the last reset (diagnostics and evidence).
        internal static long PeakUsed => peakUsed;
        internal static void ResetPeak() => peakUsed = 0;
        internal static bool Active => current != null;

        // Joins the decision already open on this thread, or opens one owned by the caller.
        internal static Scope Enter(string decision)
        {
            if (current != null) return new Scope(current, false);
            current = new MountedCorrespondenceWork(decision, AllowanceOverride > 0 ? AllowanceOverride : DecisionAllowance);
            return new Scope(current, true);
        }

        // One unit of correspondence work. Outside a decision this is a programming error: every entry point opens or joins one.
        internal static void Charge() => Charge(1);

        // Units charged before the work they pay for: a route-sized scan or copy pays its vertex count first.
        internal static void Charge(long units)
        {
            var work = current;
            if (work == null) throw new InvalidOperationException("Route correspondence work outside an admission or redelivery decision.");
            if (units < 0) throw new ArgumentOutOfRangeException(nameof(units));
            work.Used += units;
            if (work.Used > work.Allowance) throw new MountedCorrespondenceExhausted(work.Decision, work.Used, work.Allowance);
        }

        internal struct Scope : IDisposable
        {
            private readonly MountedCorrespondenceWork work;
            internal Scope(MountedCorrespondenceWork work, bool owner)
            {
                this.work = work;
                Owner = owner;
            }

            // Only the owner converts exhaustion into its decision's outcome; a joined caller lets it reach the owner.
            internal bool Owner { get; }
            internal long Used => work.Used;
            internal long Allowance => work.Allowance;

            public void Dispose()
            {
                if (!Owner || !ReferenceEquals(current, work)) return;
                current = null;
                lastDecision = work.Decision;
                lastUsed = work.Used;
                lastExhausted = work.Used > work.Allowance;
                if (work.Used > peakUsed) peakUsed = work.Used;
            }
        }
    }

    internal sealed class MountedCorrespondenceExhausted : Exception
    {
        internal MountedCorrespondenceExhausted(string decision, long used, long allowance)
            : base("Route correspondence work exhausted: decision=" + decision + ", used=" + used + ", allowance=" + allowance + ".")
        {
            Decision = decision;
            Used = used;
            Allowance = allowance;
        }

        internal string Decision { get; }
        internal long Used { get; }
        internal long Allowance { get; }

        // A refusal reason distinct from every ambiguity and geometry outcome.
        internal string Reason => "correspondence-work-exhausted(decision=" + Decision + ";used=" + Used + ";allowance=" + Allowance + ")";
    }
}
