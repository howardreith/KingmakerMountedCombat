namespace KingmakerMountedCombat.Domain
{
    // One admission, at most one weapon roll. The buff lifetime never depends on Pending.
    internal sealed class CavalierStrike
    {
        private readonly object rider, mount, target, command;
        private readonly long generation;
        internal bool Pending { get; private set; }

        internal static bool Eligible(int level, bool feature, bool mounted)
        {
            return level >= 3 && feature && mounted;
        }

        internal CavalierStrike(object rider, object mount, object target, object command, long generation)
        {
            this.rider = rider;
            this.mount = mount;
            this.target = target;
            this.command = command;
            this.generation = generation;
            Pending = rider != null && mount != null && target != null && command != null &&
                !ReferenceEquals(rider, mount) && !ReferenceEquals(rider, target) && !ReferenceEquals(mount, target);
        }

        internal bool CheckOwner(object currentRider, object currentMount, object currentTarget,
            object currentCommand, long currentGeneration, bool live)
        {
            if (!live || !ReferenceEquals(currentCommand, command) || !ReferenceEquals(currentTarget, target) ||
                !ReferenceEquals(currentRider, rider) || !ReferenceEquals(currentMount, mount) ||
                generation != currentGeneration) Revoke();
            return Pending;
        }

        internal int Take(object actor, object victim, object order, object weaponAttack, object lastAttack,
            bool melee, bool charge, bool opportunity)
        {
            if (!Pending || !ReferenceEquals(actor, rider) || !ReferenceEquals(command, order) || opportunity ||
                weaponAttack == null || !ReferenceEquals(weaponAttack, lastAttack)) return 0;
            Revoke();
            return ReferenceEquals(victim, target) && melee && charge ? 2 : 0;
        }

        internal static bool StockArmorApplies(bool qualifiedFact, bool stockComponent)
        {
            return !qualifiedFact || !stockComponent;
        }

        internal void Revoke() { Pending = false; }
    }
}
