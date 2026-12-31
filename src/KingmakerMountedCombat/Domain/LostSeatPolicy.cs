namespace KingmakerMountedCombat.Domain
{
    public enum LostSeatDecision
    {
        // Something else owns the moment: a load, a scene, a cleanup that is not finished.
        Wait,
        // The rider is no longer where the ride left them, or there is nobody and nothing left to put right.
        Leave,
        // Onto the ground beside the mount, as after getting off.
        SetDownBesideMount,
        // The mount is gone: onto the ground where it stood.
        SetDownWhereMountStood
    }

    // KI08B. A ride that ends because a model was replaced or taken away ends in the middle of a native callback, in which nothing may be moved. The rider is
    // left at the height of the seat. Afterwards, in ordinary play, the rider is set down once, unless anybody else has moved them meanwhile.
    public static class LostSeatPolicy
    {
        // A rider the ride left alone stays within this of the saddle, seen from above. The height says nothing: the rider's own walking step may already have
        // let them down to the ground inside the mount.
        public const float SamePlaceMetres = 0.5f;

        public static bool LeavesRiderInTheAir(CleanupTrigger trigger) =>
            trigger == CleanupTrigger.ViewReplaced || trigger == CleanupTrigger.ViewDetached;

        public static LostSeatDecision Decide(bool sameWorld, bool riderInGame, bool seatReleased, bool ridesAgain, float metresFromSaddle, bool ordinaryPlay,
            bool mountInGame)
        {
            if (!sameWorld || !riderInGame || ridesAgain) return LostSeatDecision.Leave;
            if (!ordinaryPlay || !seatReleased) return LostSeatDecision.Wait;
            if (!(metresFromSaddle <= SamePlaceMetres)) return LostSeatDecision.Leave;
            return mountInGame ? LostSeatDecision.SetDownBesideMount : LostSeatDecision.SetDownWhereMountStood;
        }
    }
}
