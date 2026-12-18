using System;

namespace KingmakerMountedCombat.Domain
{
    // What the start of a turn means for a window that lasts through the end of its owner's next turn.
    internal enum FlameWindowStep { Keep, Enter, Rearm, Close }

    // Cavalier Sprint 07, Order of the Flame: the pure Glorious Challenge rules (charter C07A), free of game types and compiled from
    // source as C# 5 by the focused gates.
    internal static class CavalierFlameRules
    {
        internal const int RangeFeet = 15;
        internal const int BonusPerContinuation = 2;
        private const float MetersPerFoot = 0.3048f;

        // Chain count n: 0 for a paid opener, one more for each successful continuation, without a cap.
        internal static int Next(int count) { return count + 1; }
        internal static int DamageBonus(int count) { return BonusPerContinuation * Math.Max(0, count); }
        internal static int ArmorPenalty(int count) { return BonusPerContinuation * Math.Max(0, count); }

        // Inclusive, measured between centers and allowing for both footprints as native ranges do.
        internal static bool Within(int feet, float centers, float footprints) { return centers <= feet * MetersPerFoot + footprints + 0.001f; }

        // The cavalier's own attack took a conscious marked foe from positive hit points to 0 or below. Damage over time, areas and
        // effects without an attack roll are not his personal blow.
        internal static bool IsDrop(bool ownAttackRoll, bool fake, bool overTime, int damage, int before, int after)
        {
            return ownAttackRoll && !fake && !overTime && damage > 0 && before > 0 && after <= 0;
        }

        // entered: the owner's next turn has begun. A turn its owner delayed has not ended: it is entered again when it resumes.
        internal static FlameWindowStep OnTurnStarted(bool entered, bool ownersTurn, bool sameTurn, bool enteredTurnDelayed)
        {
            if (!entered) return ownersTurn ? FlameWindowStep.Enter : FlameWindowStep.Keep;
            if (ownersTurn && sameTurn) return FlameWindowStep.Keep;
            if (!ownersTurn && enteredTurnDelayed) return FlameWindowStep.Rearm;
            return FlameWindowStep.Close;
        }

        // The targets captured at the drop, in one saved text (a native component field saves no array).
        internal static string Capture(string[] ids) { return string.Join("|", ids); }
        internal static bool Captured(string targets, string id)
        {
            return !string.IsNullOrEmpty(targets) && !string.IsNullOrEmpty(id) && Array.IndexOf(targets.Split('|'), id) >= 0;
        }
    }
}
