using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Diagnostics;

namespace KingmakerMountedCombat.Tests
{
    // The Cavalier diagnostic control contract through its real comparison (CavalierControlContract.Compare).
    internal static class CavalierControlContractTests
    {
        private static readonly string[] Base = { CavalierControlContract.Identity("aa", 1, null, "FeatA"), CavalierControlContract.Identity("bb", 2, "src", "FeatB") };
        private static readonly string[] BaseNames = { "FeatA", "FeatB" };

        private static CavalierControlContract.Verdict Run(IList<string> afterIds, IList<string> afterNames, int afterCount, IList<string> beforeIds = null, IList<string> beforeNames = null, int beforeCount = 2) =>
            CavalierControlContract.Compare(beforeIds ?? Base, afterIds, beforeNames ?? BaseNames, afterNames, beforeCount, afterCount);

        private static List<string> With(params string[] extra) => Base.Concat(extra).ToList();
        private static List<string> Names(params string[] extra) => BaseNames.Concat(extra).OrderBy(n => n, System.StringComparer.Ordinal).ToList();

        internal static void Register(TestRunner runner)
        {
            const string name = CavalierControlContract.ExplainedFeatureName;
            runner.Run("control contract: an unchanged control is identical", () =>
                TestRunner.Equal(CavalierControlContract.Verdict.Identical, Run(Base, BaseNames, 2), "An unchanged control was not identical."));
            runner.Run("control contract: exactly the explained identity added once is admitted", () =>
                TestRunner.Equal(CavalierControlContract.Verdict.Explained, Run(With(CavalierControlContract.ExplainedIdentity), Names(name), 3), "The explained addition was refused."));
            runner.Run("control contract: the explained name with another guid, rank or source is refused", () =>
            {
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.Identity("ffffffffffffffffffffffffffffffff", 1, null, name)), Names(name), 3), "A wrong guid was admitted.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.Identity("3ade320ab096401b9da60c6279701458", 2, null, name)), Names(name), 3), "A wrong rank was admitted.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.Identity("3ade320ab096401b9da60c6279701458", 1, "some-source", name)), Names(name), 3), "A wrong source was admitted.");
            });
            runner.Run("control contract: a duplicate addition is refused (already present, one more added)", () =>
            {
                var before = With(CavalierControlContract.ExplainedIdentity);
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.ExplainedIdentity, CavalierControlContract.ExplainedIdentity), Names(name, name), 4, before, Names(name), 3), "A second copy was admitted.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.ExplainedIdentity, CavalierControlContract.ExplainedIdentity), Names(name, name), 4), "Two added copies were admitted.");
                TestRunner.Equal(CavalierControlContract.Verdict.Identical, Run(before, Names(name), 3, before, Names(name), 3), "An already-present, unchanged feature was refused.");
            });
            runner.Run("control contract: an extra copy beside a same-blueprint instance of another rank or guid is refused", () =>
            {
                var otherRank = CavalierControlContract.Identity("3ade320ab096401b9da60c6279701458", 2, null, name);
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(otherRank, CavalierControlContract.ExplainedIdentity), Names(name, name), 4, With(otherRank), Names(name), 3), "A copy beside another-rank instance was admitted.");
                var otherGuid = CavalierControlContract.Identity("ffffffffffffffffffffffffffffffff", 1, null, name);
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(otherGuid, CavalierControlContract.ExplainedIdentity), Names(name, name), 4, With(otherGuid), Names(name), 3), "A copy beside a same-name instance was admitted.");
            });
            runner.Run("control contract: identities, names and count must agree", () =>
            {
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(new List<string> { CavalierControlContract.ExplainedIdentity }, Names(name), 3, new List<string>(), BaseNames, 2), "Features without identities were admitted.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.ExplainedIdentity), Names(name), 3, Base, BaseNames, 3), "A before count disagreeing with its identities was admitted.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.ExplainedIdentity, null), Names(name), 3), "A null identity was admitted.");
            });
            runner.Run("control contract: missing identity data is never a verified match", () =>
            {
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(null, Names(name), 3), "Missing after identities were admitted.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, CavalierControlContract.Compare(null, With(CavalierControlContract.ExplainedIdentity), BaseNames, Names(name), 2, 3), "Missing before identities were admitted.");
            });
            runner.Run("control contract: the explained addition with any other identity change is refused", () =>
            {
                var rankChanged = new List<string> { CavalierControlContract.Identity("aa", 2, null, "FeatA"), Base[1], CavalierControlContract.ExplainedIdentity };
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(rankChanged, Names(name), 3), "Another feature's rank change was hidden by the admission.");
                var sourceChanged = new List<string> { Base[0], CavalierControlContract.Identity("bb", 2, "other", "FeatB"), CavalierControlContract.ExplainedIdentity };
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(sourceChanged, Names(name), 3), "Another feature's source change was hidden by the admission.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.ExplainedIdentity, CavalierControlContract.Identity("cc", 1, null, "FeatC")), Names(name, "FeatC"), 4), "A second added feature was admitted.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(new List<string> { Base[0], CavalierControlContract.ExplainedIdentity }, new List<string> { "FeatA", name }, 2), "A removal was hidden by the admission.");
                TestRunner.Equal(CavalierControlContract.Verdict.Refused, Run(With(CavalierControlContract.ExplainedIdentity), Names(name), 4), "A wrong count was admitted.");
            });
        }
    }
}
