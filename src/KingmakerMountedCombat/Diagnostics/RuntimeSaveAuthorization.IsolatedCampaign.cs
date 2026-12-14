using System;

namespace KingmakerMountedCombat.Diagnostics
{
    // The isolated-campaign activation (Cavalier native milestone, 2026-12-13): a run with zero input saves has no fixture identity,
    // so it activates directly with its PersistenceSaveAuthorization.ForIsolatedCampaign authority bound in the same lock. Every
    // load and write decision is then that authority's (which admits no load, and writes only the one engine-minted campaign's
    // declared empty leaves in the run's own root). The fixture scope recorded beside it is a sentinel that names no real file or
    // campaign, and it is never consulted while the persistence scope is bound.
    internal sealed partial class RuntimeSaveAuthorization
    {
        private const string IsolatedCampaignSentinelLeaf = "kmc-isolated-campaign-has-no-fixture";

        internal IDisposable ActivateIsolatedCampaign(PersistenceSaveAuthorization scope)
        {
            if (scope == null || !(scope.IsIsolatedCampaign || scope.IsIsolatedCampaignCold || scope.IsCavalierSpentProducer))
                throw new ArgumentException("Only an isolated-campaign (create or cold) authority activates without a fixture.", nameof(scope));
            var normalizedRoot = NormalizeRoot(scope.Root);
            if (normalizedRoot != scope.Root)
                throw new ArgumentException("The isolated-campaign authority's root is not canonical.", nameof(scope));
            var sentinel = new AuthorizationScope(normalizedRoot, IsolatedCampaignSentinelLeaf, IsolatedCampaignSentinelLeaf,
                IsolatedCampaignSentinelLeaf, IsolatedCampaignSentinelLeaf, IsolatedCampaignSentinelLeaf, IsolatedCampaignSentinelLeaf, false);
            return Begin(sentinel, scope);
        }
    }
}
