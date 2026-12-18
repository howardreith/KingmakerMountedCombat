using KingmakerMountedCombat.Diagnostics;

namespace KingmakerMountedCombat.Tests
{
    // b206 row 57: the prone fold's healer is a leased non-pair member; each of its at most two native
    // scroll attempts must be a declared lease command, sequential and for the same healer only.
    internal static class DeclaredMemberCommandPolicyTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("declared member command: the first declaration is admitted", () =>
            {
                var healer = new object();
                TestRunner.True(DeclaredMemberCommandPolicy.Admits(null, null, 0, healer, 1), "First single declaration refused.");
                TestRunner.True(DeclaredMemberCommandPolicy.Admits(null, null, 0, healer, 2), "First bounded declaration refused.");
            });
            runner.Run("declared member command: the default single-declaration lease refuses a second", () =>
            {
                var healer = new object();
                TestRunner.True(!DeclaredMemberCommandPolicy.Admits(null, healer, 1, healer, 1), "A second declaration passed the single bound.");
            });
            runner.Run("declared member command: a second sequential declaration of the same member is admitted within two", () =>
            {
                var healer = new object();
                TestRunner.True(DeclaredMemberCommandPolicy.Admits(null, healer, 1, healer, 2), "The bounded second attempt was refused.");
            });
            runner.Run("declared member command: overlap, another member, a third declaration or a wider bound are refused", () =>
            {
                var healer = new object(); var other = new object();
                TestRunner.True(!DeclaredMemberCommandPolicy.Admits(healer, healer, 1, healer, 2), "An overlapping declaration was admitted.");
                TestRunner.True(!DeclaredMemberCommandPolicy.Admits(null, healer, 1, other, 2), "Another member's second declaration was admitted.");
                TestRunner.True(!DeclaredMemberCommandPolicy.Admits(null, healer, 2, healer, 2), "A third declaration was admitted.");
                TestRunner.True(!DeclaredMemberCommandPolicy.Admits(null, null, 0, healer, 3), "A bound above two was admitted.");
                TestRunner.True(!DeclaredMemberCommandPolicy.Admits(null, null, 0, healer, 0), "A zero bound was admitted.");
                TestRunner.True(!DeclaredMemberCommandPolicy.Admits(null, null, 0, null, 1), "A null member was admitted.");
                TestRunner.True(!DeclaredMemberCommandPolicy.Admits(null, null, -1, healer, 1), "A negative count was admitted.");
            });
            // Pro review 2, F2: cavalier-tactician-combat's prescribed sequence (hire A four commands, hire B one) is its own declared plan; the
            // rule above and its bound of two are untouched.
            var planNames = new[] { "shareFirst.swift", "shareFirst.challenge", "challengeFirst.challenge", "challengeFirst.swift", "standardForm.standard" };
            runner.Run("declared command plan: the prescribed five commands open in order, one at a time, and no sixth", () =>
            {
                object a = new object(), b = new object(), command = new object();
                var plan = DeclaredMemberCommandPlan.Create(new[] { a, a, a, a, b }, planNames);
                TestRunner.True(plan != null, "The prescribed plan was refused.");
                for (var i = 0; i < planNames.Length; i++)
                {
                    var actor = i < 4 ? a : b;
                    TestRunner.True(!plan.Open(i < 4 ? b : a, planNames[i], command) && !plan.Open(new object(), planNames[i], command) &&
                        !plan.Open(actor, "other", command) && !plan.Open(actor, planNames[i], null), "Another member, command name or no command opened step " + i + ".");
                    TestRunner.True(plan.Open(actor, planNames[i], command) && ReferenceEquals(plan.OpenMember, actor) && ReferenceEquals(plan.OpenCommand, command), "Step " + i + " did not open.");
                    TestRunner.True(!plan.Open(actor, planNames[i], command) && !plan.Close(i < 4 ? b : a, planNames[i]) && !plan.Close(actor, "other"), "An overlap or a foreign settlement passed at step " + i + ".");
                    TestRunner.True(plan.Close(actor, planNames[i]) && plan.OpenMember == null && plan.Completed == i + 1, "Step " + i + " did not settle.");
                }
                TestRunner.True(!plan.Open(a, planNames[0], command) && !plan.Open(b, planNames[4], command), "A sixth command was admitted.");
            });
            runner.Run("declared command plan: an abandoned plan admits nothing more", () =>
            {
                object a = new object(), command = new object();
                var plan = DeclaredMemberCommandPlan.Create(new[] { a, a }, new[] { "one", "two" });
                TestRunner.True(plan.Open(a, "one", command), "The first step did not open.");
                plan.Abandon();
                TestRunner.True(plan.OpenMember == null && !plan.Close(a, "one") && !plan.Open(a, "one", command) && !plan.Open(a, "two", command), "An abandoned plan stayed usable.");
            });
            runner.Run("declared command plan: three members, five commands of one, repeated names and malformed plans are refused", () =>
            {
                object a = new object(), b = new object(), c = new object();
                TestRunner.True(DeclaredMemberCommandPlan.Create(new[] { a, b, c }, new[] { "1", "2", "3" }) == null, "Three members were admitted.");
                TestRunner.True(DeclaredMemberCommandPlan.Create(new[] { a, a, a, a, a }, planNames) == null, "Five commands of one member were admitted.");
                TestRunner.True(DeclaredMemberCommandPlan.Create(new[] { a, a }, new[] { "1", "1" }) == null, "A repeated name was admitted.");
                TestRunner.True(DeclaredMemberCommandPlan.Create(new[] { a, null }, new[] { "1", "2" }) == null && DeclaredMemberCommandPlan.Create(new[] { a }, new[] { " " }) == null &&
                    DeclaredMemberCommandPlan.Create(new[] { a }, new[] { "1", "2" }) == null && DeclaredMemberCommandPlan.Create(new object[0], new string[0]) == null &&
                    DeclaredMemberCommandPlan.Create(null, null) == null, "A malformed plan was admitted.");
            });
        }
    }
}
