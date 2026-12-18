namespace KingmakerMountedCombat.Diagnostics
{
    // Pure admission rule for a leased non-pair member's declared ordinary command
    // (DiagnosticNonPairPartyAiLease). The first declaration needs no history. A later
    // one is admitted only sequentially (the previous declaration closed), only for the
    // same exact member, and only within an explicit bound of at most two declarations
    // per lease (the row-57 prone fold: a healer's at most two native scroll attempts).
    internal static class DeclaredMemberCommandPolicy
    {
        internal const int MaximumSequentialSameMember = 2;

        internal static bool Admits(object openMember, object lastMember, int declaredCount, object unit, int maximumDeclarations)
        {
            if (unit == null || openMember != null || declaredCount < 0) return false;
            if (maximumDeclarations < 1 || maximumDeclarations > MaximumSequentialSameMember) return false;
            if (declaredCount == 0) return true;
            return declaredCount < maximumDeclarations && ReferenceEquals(unit, lastMember);
        }
    }

    // A prescribed command sequence for at most two leased members (cavalier-tactician-combat: hire A's four commands, then hire B's
    // one). Separate from the rule above, whose bound of two sequential declarations of one member is unchanged. The whole sequence is
    // declared once, each step by its exact member and its own name; steps open only in that order, one at a time, each once. Nothing
    // outside it is ever admitted, and an abandoned sequence admits nothing more.
    internal sealed class DeclaredMemberCommandPlan
    {
        internal const int MaximumMembers = 2;
        internal const int MaximumCommandsPerMember = 4;

        private readonly object[] members;
        private readonly string[] commands;
        private bool abandoned;

        private DeclaredMemberCommandPlan(object[] members, string[] commands) { this.members = members; this.commands = commands; }

        internal int Completed { get; private set; }
        internal object OpenMember { get; private set; }
        internal object OpenCommand { get; private set; }

        internal static DeclaredMemberCommandPlan Create(object[] members, string[] commands)
        {
            if (members == null || commands == null || members.Length == 0 || members.Length != commands.Length) return null;
            var distinct = 0;
            for (var i = 0; i < members.Length; i++)
            {
                if (members[i] == null || string.IsNullOrWhiteSpace(commands[i])) return null;
                int same = 0, earlier = 0;
                for (var j = 0; j < members.Length; j++)
                {
                    if (j != i && string.Equals(commands[j], commands[i], System.StringComparison.Ordinal)) return null;
                    if (!ReferenceEquals(members[j], members[i])) continue;
                    same++;
                    if (j < i) earlier++;
                }
                if (same > MaximumCommandsPerMember) return null;
                if (earlier == 0) distinct++;
            }
            return distinct > MaximumMembers ? null : new DeclaredMemberCommandPlan((object[])members.Clone(), (string[])commands.Clone());
        }

        internal bool Admits(object member, string name, object command) =>
            !abandoned && OpenMember == null && command != null && Completed < members.Length &&
            ReferenceEquals(members[Completed], member) && string.Equals(commands[Completed], name, System.StringComparison.Ordinal);

        internal bool Open(object member, string name, object command)
        {
            if (!Admits(member, name, command)) return false;
            OpenMember = member;
            OpenCommand = command;
            return true;
        }

        internal bool Close(object member, string name)
        {
            if (OpenMember == null || !ReferenceEquals(OpenMember, member) || !string.Equals(commands[Completed], name, System.StringComparison.Ordinal)) return false;
            OpenMember = null;
            OpenCommand = null;
            Completed++;
            return true;
        }

        internal void Abandon()
        {
            abandoned = true;
            OpenMember = null;
            OpenCommand = null;
        }
    }
}
