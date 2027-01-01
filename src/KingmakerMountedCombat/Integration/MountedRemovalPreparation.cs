using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Items;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Parts;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    internal enum RemovalPreparationState { Idle, Refused, Saving, Ready, Unconfirmed, Failed }

    internal sealed class RemovalAssessment
    {
        internal bool Safe => Reasons.Count == 0;
        internal readonly List<string> Reasons = new List<string>();
        // Permanent references: native units and character facts that name a
        // KMC-registered blueprint. A save holding one cannot be opened without
        // the mod, so removal is refused rather than the campaign stripped.
        internal readonly List<string> PermanentReferences = new List<string>();
        internal RemovalWorldFacts World;
        internal bool Mounted;
        internal string Summary => Safe ? "Safe to prepare: the world is settled and no permanent KMC reference is loaded." :
            string.Join(" ", Reasons);
    }

    // The user-visible "prepare to disable / remove" flow. Transient pair state
    // is dismounted through the same cleanup the registered disable runs, and
    // a NEW native save is written through the engine's own serialization so
    // the campaign has a clean archive before KMC is switched off or deleted.
    // Nothing here edits an existing archive, strips a campaign, or claims
    // more than the archive it verified: readiness is reported only after the
    // archive this operation requested is bound to the persistence service's
    // own completed-write record for exactly this request,
    // its KMC member records no pair, combat supplement or control binding,
    // and every JSON member of the archive is free of KMC-registered blueprint
    // identities (that scan covers stashed areas the live world does not show).
    internal sealed class MountedRemovalPreparation
    {
        internal const string CleanupSaveName = "KMC_CLEANUP";
        private const double SaveTimeoutSeconds = 120;
        private const int ShownReferences = 8;
        private readonly GameMountedRelationshipService relationship;
        private readonly MountedPersistenceService persistence;
        private readonly MountedCombatController combat;
        private readonly HorseCompanionBlueprintService horseCompanion;
        private readonly Func<bool> cleanup;
        private readonly IModLogger logger;
        private GameMountedRelationshipService[] Relationships => relationship.World == null ? new[] { relationship } :
            relationship.World.Pairs.Select(p => p.Relationship).ToArray();
        private MountedCombatController[] CombatOwners => relationship.World == null ? new[] { combat } :
            relationship.World.Pairs.Select(p => p.Combat).ToArray();
        private SaveInfo pendingSave;
        private string pendingGameId;
        private int completedAtRequest;
        private bool saveCallback;
        private int failedSavesAtRequest;
        private DateTime saveRequestedAtUtc;

        private RemovalPreparationState state;
        // A failure is a verdict. A timed-out archive can still be writing.
        internal RemovalPreparationState State
        {
            get => state;
            private set
            {
                state = value;
                if (value != RemovalPreparationState.Saving && !CleanupPending) RestoreMemory();
            }
        }
        internal string Status { get; private set; } = "Not prepared. Prepare before disabling or removing KMC to write a clean save.";
        internal string CleanupSavePath { get; private set; }
        internal string CleanupSaveLeaf { get; private set; }
        internal string CleanupSaveSha256 { get; private set; }
        internal string CleanupCampaignId { get; private set; }
        internal int CleanupScannedMembers { get; private set; }
        internal long CleanupScannedBytes { get; private set; }
        internal IReadOnlyList<string> CleanupReferenceHits { get; private set; } = new string[0];
        internal string CleanupBinding { get; private set; }
        internal int AssessmentCount { get; private set; }
        internal int RefusalCount { get; private set; }
        internal int CleanupSaveCount { get; private set; }
        internal int UnconfirmedCount { get; private set; }
        internal RemovalAssessment LastAssessment { get; private set; }
        // What the poll is waiting on while Saving, for the scenario probe rows.
        internal string PendingDiagnostics { get; private set; }

        internal MountedRemovalPreparation(GameMountedRelationshipService relationship, MountedPersistenceService persistence,
            MountedCombatController combat, HorseCompanionBlueprintService horseCompanion, Func<bool> cleanup, IModLogger logger)
        {
            this.relationship = relationship ?? throw new ArgumentNullException(nameof(relationship));
            this.persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
            this.combat = combat ?? throw new ArgumentNullException(nameof(combat));
            this.horseCompanion = horseCompanion ?? throw new ArgumentNullException(nameof(horseCompanion));
            this.cleanup = cleanup ?? throw new ArgumentNullException(nameof(cleanup));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // The KMC-registered blueprint identities a save cannot carry without the
        // mod: the Horse companion trio and its portrait, the Riding Dog set, and the four native
        // mounted-control abilities, the Mounted Combat set, Mounted Archery and Mounted Shield. Native blueprints KMC only
        // references (Shield Focus included) are not in this list; they resolve without KMC.
        internal static string[] RegisteredBlueprintGuids => new[]
        {
            HorseCompanionBlueprintService.UnitGuid, HorseCompanionBlueprintService.FeatureGuid,
            HorseCompanionBlueprintService.UpgradeGuid, HorseCompanionBlueprintService.PortraitGuid,
            HorseCompanionBlueprintService.RidingDogUnitGuid, HorseCompanionBlueprintService.RidingDogFeatureGuid,
            HorseCompanionBlueprintService.RidingDogUpgradeGuid, HorseCompanionBlueprintService.RidingDogSizeGuid,
            HorseCompanionBlueprintService.MountedCombatFeatureGuid, HorseCompanionBlueprintService.MountedCombatToggleGuid,
            HorseCompanionBlueprintService.MountedCombatToggleBuffGuid, HorseCompanionBlueprintService.MountedCombatSpentBuffGuid,
            HorseCompanionBlueprintService.MountedCombatOwedBuffGuid, HorseCompanionBlueprintService.MountedCombatWindowBuffGuid,
            HorseCompanionBlueprintService.MountedArcheryFeatureGuid, HorseCompanionBlueprintService.MountedShieldFeatureGuid,
            NativeMountedControlService.MountAbilityGuid, NativeMountedControlService.DismountAbilityGuid,
            NativeMountedControlService.RiderPrimaryAbilityGuid, NativeMountedControlService.MountPrimaryAbilityGuid,
            NativeMountedControlService.MountedChargeAbilityGuid, NativeMountedControlService.MountStateAbilityGuid
        }.Concat(HorseCompanionBlueprintService.DivineMountOwnedGuids)
            // Cavalier Sprint 01: every active Cavalier identity, whether or not this process registered them: a save written by an
            // earlier run can name them, and removal errs toward refusal. Reserved ones are never registered, so no save names them.
            .Concat(CavalierBlueprintIds.Active.Select(identity => identity.Guid))
            .Concat(BardingBlueprintIds.All.Select(identity => identity.Guid)).ToArray();

        // F2: while the cleanup save is being written, KMC writes no control rows: the archive must name no binding.
        internal bool CleanupPending => pendingSave != null;
        internal bool CleanupSaveInFlight => CleanupPending &&
            ReferenceEquals(persistence.ActiveSaveRequested, pendingSave);

        // Inspection only: nothing is dismounted, saved or mutated here. The
        // live scan covers the loaded world and the cross-scene party; units
        // stashed in areas that are not loaded are covered by the archive scan
        // after the cleanup save, never claimed from here.
        internal RemovalAssessment Assess()
        {
            AssessmentCount++;
            var assessment = new RemovalAssessment { Mounted = Relationships.Any(r => r.State == RelationshipState.Mounted ||
                r.State == RelationshipState.Faulted || r.PairOwner != null) };
            var game = Game.Instance;
            var facts = new RemovalWorldFacts();
            try
            {
                facts.WorldLoaded = game?.Player != null && game.CurrentlyLoadedArea != null && game.SaveManager != null;
                if (facts.WorldLoaded)
                {
                    facts.PartyInCombat = game.Player.IsInCombat;
                    facts.AnyPartyMemberInCombat = game.Player.Party.Any(u => u != null && u.IsInCombat);
                    facts.ActiveMountedCommand = CombatOwners.Any(c => c.HasActiveCommand || c.HasChargeOwnership || c.ChargeMountStrike != null);
                    facts.StockAttackIntent = CombatOwners.Any(c => c.HasStockAttackIntent);
                    facts.PairedActivation = CombatOwners.Any(c => !string.IsNullOrEmpty(c.PairedActivationIdentity));
                    facts.CombatRestorationPending = persistence.CombatRestorationPending;
                    facts.LoadInFlight = persistence.LoadInFlight;
                    facts.LoadingWorld = persistence.LoadingWorld;
                    facts.LoadingProcess = LoadingProcess.Instance.IsLoadingInProcess;
                    facts.SaveSuspended = persistence.SaveSuspended || persistence.HasSaveAdmissionFence || CombatOwners.Any(c => c.ChargeAdmissionFenced);
                    facts.ActiveSaveScope = persistence.HasActiveSaveScope;
                    facts.SaveDraining = persistence.SaveDraining;
                    facts.WorldHoldReleasePending = persistence.WorldHoldReleasePending;
                    facts.ResetToMainMenuPending = persistence.ResetToMainMenuPending;
                    facts.DefaultMode = game.CurrentMode == Kingmaker.GameModes.GameModeType.Default;
                    facts.SaveAllowed = game.SaveManager.IsSaveAllowed();
                    facts.OnlyOneSave = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.OnlyOneSave.CurrentValue;
                }
            }
            catch (Exception exception)
            {
                facts.InspectionFailed = true;
                facts.InspectionFailure = exception.GetType().Name + ": " + exception.Message;
                logger.Exception("Removal assessment could not inspect the world state", exception);
            }
            if (facts.WorldLoaded && !facts.InspectionFailed)
            {
                try
                {
                    foreach (var reference in FindPermanentReferences(game))
                        assessment.PermanentReferences.Add(reference);
                }
                catch (Exception exception)
                {
                    // Fail closed: a scan that could not finish proves nothing.
                    facts.InspectionFailed = true;
                    facts.InspectionFailure = exception.GetType().Name + ": " + exception.Message;
                    logger.Exception("Removal assessment could not enumerate the loaded world", exception);
                }
            }
            assessment.World = facts;
            assessment.Reasons.AddRange(RemovalReadinessPolicy.WorldReasons(facts));
            if (assessment.PermanentReferences.Count != 0)
                assessment.Reasons.Add(Advice(game, assessment.PermanentReferences));
            LastAssessment = assessment;
            return assessment;
        }

        // One high-level cavalier alone has dozens of references: the box shows the first of each creature, the log all.
        internal static string ReferenceReason(List<string> references)
        {
            // What somebody is working on comes first and by itself: a respec, which the rest may ask for, would lose it and what was paid for it.
            Func<string, bool> works = reference => reference.Contains("] is still working on "), told = reference => reference.Contains("] still "), holds = reference => reference.Contains("] holds ") || reference.Contains(") holds "), remembers = reference => reference.Contains("] remembers ");
            // Of what a suit left with somebody each thing is shown that has a way out of its own; of the rest one thing for each creature.
            Func<string, string> who = reference => reference.Substring(0, reference.IndexOf(']') + 1), way = reference => who(reference) + reference.Substring(Math.Max(0, reference.LastIndexOf(" (", StringComparison.Ordinal)));
            var shown = references.Where(works).Concat(references.Where(reference => told(reference) && !works(reference)).GroupBy(way).Select(same => same.First()))
                .Concat(references.Where(reference => !works(reference) && !told(reference)).GroupBy(who).Select(creature => creature.First())).Take(ShownReferences).ToArray();
            var first = new List<string>();
            if (references.Any(works)) first.Add("finish or cancel the work with Craft Magic Items before anything else (a respec would lose it and what was paid for it, and a piece that was sold may have to be bought back to finish it)");
            if (references.Any(told)) first.Add("do what stands beside each effect, ability or spell that still has to do with a suit or with KMC");
            if (references.Any(holds)) first.Add("sell every suit of barding to a merchant like Oleg");
            if (references.Any(reference => !works(reference) && !told(reference) && !holds(reference) && !remembers(reference))) first.Add("remove or respec that companion or character and let its effects end");
            return "This campaign still uses KMC content (" + string.Join("; ", shown) + (references.Count > shown.Length ? "; and " + (references.Count - shown.Length) + " more, listed in the mod log" : "") +
                "). " + (references.All(remembers) ? "Whether a save with it can be opened without KMC is not known, so keep KMC installed for this campaign." :
                "A save with it cannot be opened without KMC. First " + string.Join("; then ", first) + ". Or keep KMC installed for this campaign.") +
                (references.Any(remembers) ? " An older version of KMC let a chest go on naming the suit of barding it once had. Go to that place once more and leave it again: then it does not any longer, unless a suit lies there, which that version or you left. Take that one and sell it to a merchant like Oleg. If you sold one to a merchant there who has goods of his own, like Bokken, buy it back and sell it to a merchant like Oleg." : "");
        }

        // A respec takes every effect away, and with it whatever another mod keeps there: the game makes the effect anew without it. Of Craft Magic Items that is all unfinished work, whatever it is on, and as a rule the better form of a bonded item, which is
        // nowhere else once it is taken off; while the work on it lasts the two forms are still one, and what it will have been done to shows only at its end (it can go over to another item, or its item become a bonded one): so whoever has work is asked to come back. None of it is a reason against removing KMC, but nobody may be sent into losing it unawares.
        internal static string Advice(Game game, List<string> references)
        {
            var reason = ReferenceReason(references); if (!reason.Contains("remove or respec")) return reason;
            var units = LoadedUnits(game).ToArray(); var busy = units.Where(unit => Projects(unit).Any()).Select(unit => unit.CharacterName).Distinct().ToArray(); var bonds = units.SelectMany(unit => Bonds(unit, units).Select(item => unit.CharacterName + " (" + item + ")")).Distinct().ToArray();
            return (busy.Length == 0 ? "" : "Do not respec or dismiss " + string.Join(", ", busy) + " yet: unfinished work with Craft Magic Items, on anything, would be lost with what was paid for it. Finish or cancel it first (to cancel it gives back the money). Then ask here again, before anybody is respecced or dismissed: finished work can have made a bonded item better, which a respec can lose. ") +
                (bonds.Length == 0 ? "" : "The better form of a bonded item, also of one whose work is finished only later, can be lost when its owner is respecced or dismissed: " + string.Join(", ", bonds) + ". It is safe while its owner stays as they are. Only if that owner is the one to respec, and the item is to be kept, keep KMC installed. ") +
                reason + " Keep a save from before any respec: the game takes away every effect of that character or makes it anew, and what another mod had stored in one can be gone.";
        }

        private List<string> FindPermanentReferences(Game game) => FindPermanentReferences(game, horseCompanion);

        internal static List<string> FindPermanentReferences(Game game, HorseCompanionBlueprintService horseCompanion)
        {
            var references = new List<string>();
            // No catch here: an enumeration failure surfaces to Assess, which
            // records it as a failed inspection rather than a clean world.
            var feature = horseCompanion.HorseFeature;
            var upgrade = horseCompanion.HorseUpgrade;
            foreach (var unit in LoadedUnits(game))
            {
                var guid = unit.Blueprint?.AssetGuid;
                if (string.Equals(guid, HorseCompanionBlueprintService.UnitGuid, StringComparison.Ordinal))
                    references.Add("unit " + unit.CharacterName + " [" + unit.UniqueId + "] is the KMC Horse");
                if (string.Equals(guid, HorseCompanionBlueprintService.RidingDogUnitGuid, StringComparison.Ordinal))
                    references.Add("unit " + unit.CharacterName + " [" + unit.UniqueId + "] is the KMC Riding Dog");
                var descriptor = unit.Descriptor;
                if (descriptor == null) continue;
                if (feature != null && descriptor.GetFact(feature) != null)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Horse companion feature");
                if (upgrade != null && descriptor.GetFact(upgrade) != null)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Horse advancement feature");
                if (horseCompanion.RidingDogFeature != null && descriptor.GetFact(horseCompanion.RidingDogFeature) != null)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Riding Dog companion feature");
                if (horseCompanion.RidingDogUpgrade != null && descriptor.GetFact(horseCompanion.RidingDogUpgrade) != null)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Riding Dog advancement feature");
                if (horseCompanion.DivineBondSelection != null && descriptor.Progression?.Features.HasFact(horseCompanion.DivineBondSelection) == true)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Divine Bond choice");
                if (horseCompanion.DivineMountSmiteBuff != null && descriptor.Buffs.GetFact(horseCompanion.DivineMountSmiteBuff) != null)
                    references.Add("unit " + unit.CharacterName + " [" + unit.UniqueId + "] carries a KMC Celestial Smite mark");
                if (horseCompanion.DivineMountSelection != null && descriptor.Progression?.Features.HasFact(horseCompanion.DivineMountSelection) == true)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Divine Mount bond");
                if (horseCompanion.DivineMountIntelligence != null && descriptor.Progression?.Features.HasFact(horseCompanion.DivineMountIntelligence) == true)
                    references.Add("unit " + unit.CharacterName + " [" + unit.UniqueId + "] carries KMC Divine Mount benefits");
                if (horseCompanion.MountedCombatFeature != null && descriptor.GetFact(horseCompanion.MountedCombatFeature) != null)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Mounted Combat feat");
                if (horseCompanion.MountedArcheryFeature != null && descriptor.GetFact(horseCompanion.MountedArcheryFeature) != null)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Mounted Archery feat");
                if (horseCompanion.MountedShieldFeature != null && descriptor.GetFact(horseCompanion.MountedShieldFeature) != null)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Mounted Shield feat");
                if (horseCompanion.BardingTrainingFeature != null && descriptor.GetFact(horseCompanion.BardingTrainingFeature) != null)
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] has the KMC Barding Training feat");
                // Cavalier Sprint 01: class levels and every active Cavalier fact, on any unit the scan reaches (the loaded party
                // and benched companions alike), so the live assessment refuses before any cleanup or save.
                foreach (var cavalierReference in CavalierReferences(descriptor).Concat(StaleSlots(descriptor)))
                    references.Add("character " + unit.CharacterName + " [" + unit.UniqueId + "] " + cavalierReference);
            }
            references.AddRange(BardingReferences(game));
            return references;
        }

        // Every suit within reach of the party: worn (an animal wears it out of its owner's inventory), carried, stored, on a merchant's table
        // about to change hands, with a loaded unit, or in a container (BardingSites). Everything else is left to the scan of the written save.
        internal static IEnumerable<string> BardingReferences(Game game)
        {
            var player = game.Player;
            var places = new List<KeyValuePair<string, ItemsCollection>>
            {
                new KeyValuePair<string, ItemsCollection>("party inventory [inventory]", player.Inventory), new KeyValuePair<string, ItemsCollection>("shared stash [stash]", player.SharedStash),
                new KeyValuePair<string, ItemsCollection>("trade in progress [trade]", player.UISettings?.ItemsForBuy), new KeyValuePair<string, ItemsCollection>("trade in progress [trade]", player.UISettings?.ItemsForSell)
            };
            places.AddRange(LoadedUnits(game).Concat(BardingSites.Things(game).OfType<UnitEntityData>()).Distinct().Select(unit => new KeyValuePair<string, ItemsCollection>("unit " + unit.CharacterName + " [" + unit.UniqueId + "]", unit.Descriptor?.Inventory)));
            // A merchant with goods of his own (Bokken) keeps them with himself, so what was sold to him is saved there. It has to come back out.
            places.AddRange(BardingSites.Things(game).OfType<UnitEntityData>().Select(unit => new KeyValuePair<string, ItemsCollection>("the goods of " + unit.CharacterName + " [" + unit.UniqueId + "] (buy it back, and sell it to a merchant like Oleg)", BardingSites.Wares(unit))));
            var seen = new HashSet<ItemsCollection>();
            foreach (var place in places)
            {
                if (place.Value == null || !seen.Add(place.Value)) continue;
                foreach (var item in place.Value.Items)
                    if (IsBarding(item?.Blueprint))
                        yield return place.Key + " holds " + item.Name + (item.Wielder?.Unit == null ? "" : ", worn by " + item.Wielder.Unit.CharacterName);
            }
            foreach (var unit in LoadedUnits(game).Concat(BardingSites.Things(game).OfType<UnitEntityData>()).Distinct()) foreach (var left in Unfinished(unit).Concat(Lingering(unit))) yield return left;
            // What a merchant still offers is left out of the cleanup save (BardingMerchantMemory); only a stock that cannot be read is in the way.
            if (!BardingMerchantMemory.Readable(player.SharedVendorTables)) yield return "merchant stock [merchants] could not be read";
            foreach (var place in BardingSites.References(game)) yield return place;
        }

        // Craft Magic Items keeps what somebody is working on in an effect on them, the piece it began with and the one it is to become, and saves both, also after the first was sold. Read, never touched, and known by its
        // shape: a list CraftingProjects, and in it things of the game.
        private static IEnumerable<string> Unfinished(UnitEntityData unit)
        {
            foreach (var project in Projects(unit))
            {
                var suit = project.GetType().GetFields(AnyField).Select(field => field.GetValue(project)).Select(value => value as BlueprintItem ?? (value as Kingmaker.Items.ItemEntity)?.Blueprint).FirstOrDefault(IsBarding);
                if (suit != null) yield return "character " + unit.CharacterName + " [" + unit.UniqueId + "] is still working on " + suit.Name + " with Craft Magic Items (finish or cancel that first)";
            }
        }

        private const BindingFlags AnyField = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static IEnumerable<GameLogicComponent> Parts(UnitEntityData unit) => (unit.Descriptor?.Buffs?.RawFacts ?? Enumerable.Empty<Kingmaker.Blueprints.Facts.Fact>()).Where(fact => fact?.Components != null).SelectMany(fact => fact.Components).Where(part => part != null);

        // The better form of a bonded item, which only its owner has: Craft Magic Items keeps it in an effect beside the one that everybody else sees.
        internal static IEnumerable<string> Bonds(UnitEntityData unit, UnitEntityData[] units)
        {
            foreach (var part in Parts(unit))
            {
                Func<string, Kingmaker.Items.ItemEntity> kept = name => part.GetType().GetField(name, AnyField)?.GetValue(part) as Kingmaker.Items.ItemEntity; var own = kept("ownerItem"); var others = kept("everyoneElseItem");
                if (own == null) continue;
                var better = others != null && !ReferenceEquals(own, others) || units.SelectMany(Projects).Any(work => ReferenceEquals(work.GetType().GetField("UpgradeItem", AnyField)?.GetValue(work), own)); if (better) yield return own.Blueprint?.Name ?? "a bonded item";
            }
        }

        // Everything somebody is working on, barding or not.
        internal static IEnumerable<object> Projects(UnitEntityData unit)
        {
            foreach (var part in Parts(unit))
            {
                if (!(part.GetType().GetField("CraftingProjects", AnyField)?.GetValue(part) is System.Collections.IEnumerable projects)) continue;
                foreach (var project in projects) if (project != null) yield return project;
            }
        }

        // What a suit leaves with a creature after it was taken off and sold, and the game saves with its name: an effect that was laid on it (Magical Vestment, which Call of the Wild keeps in a part of its own), and an ability another
        // mod put into it, on the action bar, set for automatic use, or held as a touch. A suit that is still worn is named by its own place.
        private static IEnumerable<string> Lingering(UnitEntityData unit)
        {
            var descriptor = unit.Descriptor; if (descriptor == null) yield break; var who = "character " + unit.CharacterName + " [" + unit.UniqueId + "] still ";
            foreach (var fact in new FactCollection[] { descriptor.Buffs, descriptor.Abilities, descriptor.ActivatableAbilities }.Where(facts => facts?.RawFacts != null).SelectMany(facts => facts.RawFacts).Where(fact => fact != null).ToArray())
            {
                var suit = Left(fact.SourceItem) ?? (fact.Components ?? Enumerable.Empty<GameLogicComponent>()).Where(part => part != null).SelectMany(Saved).Select(Left).FirstOrDefault(item => item != null);
                if (suit != null) yield return who + "has \"" + Called(fact.Blueprint) + "\" from " + suit.Name + " (let it end first)";
                var held = Left((fact as Ability)?.StickyTouch); if (held != null) yield return who + "holds the spell \"" + Called(fact.Blueprint) + "\" from " + held.Name + " (touch somebody with it first)";
            }
            var slots = descriptor.UISettings?.Slots ?? new MechanicActionBarSlot[0];
            for (var index = 0; index < slots.Length; index++)
            {
                var suit = Left((slots[index] as MechanicActionBarSlotAbility)?.Ability) ?? Left((slots[index] as MechanicActionBarSlotActivableAbility)?.ActivatableAbility?.SourceItem);
                if (suit != null) yield return who + "shows an ability of " + suit.Name + " on action bar slot " + (index + 1) + " (select the character once to clear it)";
            }
            var own = Left(unit.AutoUseAbility); if (own != null) yield return who + "has \"" + Called(unit.AutoUseAbility.Blueprint) + "\" of " + own.Name + " set for automatic use (right-click it beside the action bar to clear it)";
        }

        private static string Called(BlueprintFact blueprint) => blueprint is BlueprintUnitFact fact ? Title(fact) : blueprint?.name;

        // The fields of a part of an effect that the game writes into the save (Fact.PreSave).
        private static IEnumerable<object> Saved(GameLogicComponent part)
        {
            for (var type = part.GetType(); type != null && type != typeof(UnityEngine.ScriptableObject); type = type.BaseType)
                foreach (var field in type.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    if (field.IsDefined(typeof(Newtonsoft.Json.JsonPropertyAttribute), true)) yield return field.GetValue(part);
        }

        private static BlueprintItem Left(object kept)
        {
            // A cast made from another holds that one, and a held touch the spell it came from.
            for (var depth = 0; depth < 4 && kept is AbilityData ability; depth++) kept = (object)ability.Fact?.SourceItem ?? ability.ConvertedFrom ?? ability.StickyTouch;
            var item = kept as Kingmaker.Items.ItemEntity ?? (kept as Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment)?.Owner;
            return item != null ? item.Wielder == null && IsBarding(item.Blueprint) ? item.Blueprint : null : IsBarding(kept as BlueprintItem) ? (BlueprintItem)kept : null;
        }

        private static bool IsBarding(BlueprintItem item) => item != null && BardingBlueprintIds.Names(item.AssetGuid);

        // The loaded world and the cross-scene characters (benched ones too), each once.
        private static IEnumerable<UnitEntityData> LoadedUnits(Game game)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            return game.State.Units.Concat(game.Player.AllCharacters).Where(unit => unit != null && seen.Add(unit.UniqueId)).ToArray();
        }

        internal static readonly FieldInfo[] AutoPlaced = new[] { "m_AlreadyAutomaniclyAdded", "m_ActivatableAbilityAlreadyAutomaniclyAdded" }
            .Select(name => typeof(UnitUISettings).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)).Where(field => field != null).ToArray();

        private sealed class Memory { internal UnitUISettings Bar; internal FieldInfo Field; internal IList Own, Written; }
        private readonly List<Memory> memories = new List<Memory>();
        private readonly BardingMerchantMemory merchants = new BardingMerchantMemory();
        private Action places;

        // The native action bar saves the name of every ability it ever placed by itself, and keeps it through a respec or after a lent
        // toggle is gone. While the cleanup save is written each bar holds a copy without what its unit no longer has; its own list is not
        // touched and comes back with RestoreMemory.
        internal void WriteWithoutLostAbilities(UnitDescriptor descriptor)
        {
            if (descriptor?.UISettings == null) return;
            foreach (var field in AutoPlaced)
            {
                if (!(field.GetValue(descriptor.UISettings) is IList own) || !own.OfType<BlueprintUnitFact>().Any(ability => IsLost(descriptor, ability))) continue;
                var written = (IList)Activator.CreateInstance(own.GetType());
                foreach (var ability in own) if (!IsLost(descriptor, ability as BlueprintUnitFact)) written.Add(ability);
                memories.Add(new Memory { Bar = descriptor.UISettings, Field = field, Own = own, Written = written });
                field.SetValue(descriptor.UISettings, written);
            }
        }

        // What a bar placed while the save was written is kept too.
        internal void RestoreMemory()
        {
            merchants.Restore();
            var untouched = places; places = null; untouched?.Invoke();
            foreach (var memory in memories)
            {
                if (!ReferenceEquals(memory.Field.GetValue(memory.Bar), memory.Written)) continue;
                foreach (var ability in memory.Written) if (!memory.Own.Contains(ability)) memory.Own.Add(ability);
                memory.Field.SetValue(memory.Bar, memory.Own);
            }
            memories.Clear();
        }

        // Of this mod and gone from the unit. The Mount controls are not among them: their rows are kept out of the cleanup save already.
        private static bool IsLost(UnitDescriptor descriptor, BlueprintUnitFact ability) =>
            ability != null && Lendable.Value.Contains(ability.AssetGuid ?? "") && descriptor.GetFact(ability) == null;
        private static readonly Lazy<HashSet<string>> Registered = new Lazy<HashSet<string>>(() => new HashSet<string>(RegisteredBlueprintGuids, StringComparer.Ordinal));
        internal static bool IsRegistered(BlueprintScriptableObject blueprint) => !ReferenceEquals(blueprint, null) && (Registered.Value.Contains(blueprint.AssetGuid ?? "") || BardingBlueprintIds.Names(blueprint.AssetGuid));

        private static readonly Lazy<HashSet<string>> Lendable = new Lazy<HashSet<string>>(() => new HashSet<string>(RegisteredBlueprintGuids.Except(new[]
        {
            NativeMountedControlService.MountAbilityGuid, NativeMountedControlService.DismountAbilityGuid, NativeMountedControlService.RiderPrimaryAbilityGuid,
            NativeMountedControlService.MountPrimaryAbilityGuid, NativeMountedControlService.MountedChargeAbilityGuid, NativeMountedControlService.MountStateAbilityGuid
        }), StringComparer.Ordinal));

        // Of this mod, the mounted controls left out: those come and go with the pair by their own policy.
        internal static bool IsCharacterContent(BlueprintScriptableObject blueprint) => !ReferenceEquals(blueprint, null) && Lendable.Value.Contains(blueprint.AssetGuid ?? "");

        // A slot keeps an ability that is gone until its character is next selected, and the save would name it.
        private static IEnumerable<string> StaleSlots(UnitDescriptor descriptor)
        {
            var slots = descriptor?.UISettings?.Slots ?? new MechanicActionBarSlot[0];
            for (var index = 0; index < slots.Length; index++)
            {
                var ability = (slots[index] as MechanicActionBarSlotAbility)?.Ability?.Blueprint ?? (BlueprintUnitFact)(slots[index] as MechanicActionBarSlotActivableAbility)?.ActivatableAbility?.Blueprint;
                if (IsLost(descriptor, ability)) yield return "still shows \"" + Title(ability) + "\", which is gone, on action bar slot " + (index + 1) + " (select the character once to clear it)";
            }
        }

        internal static Func<BlueprintUnitFact, string> Title = ability => ability.Name;

        internal static IEnumerable<string> CavalierReferences(UnitDescriptor descriptor)
        {
            var progression = descriptor?.Progression;
            if (progression == null) yield break;
            var active = CavalierBlueprintIds.Active.ToDictionary(identity => identity.Guid, identity => identity.Key, StringComparer.Ordinal);
            var classGuid = CavalierBlueprintIds.Guid("Class");
            if (progression.Classes != null && progression.Classes.Any(data => string.Equals(data?.CharacterClass?.AssetGuid, classGuid, StringComparison.Ordinal)))
                yield return "has Cavalier class levels";
            foreach (var fact in progression.Features.Enumerable)
            {
                var guid = fact?.Blueprint?.AssetGuid;
                if (guid != null && active.TryGetValue(guid, out var key)) yield return "has the KMC Cavalier fact " + key;
                // A native fact (a companion rank, for example) whose recorded source is a Cavalier blueprint names it too.
                var source = fact?.Source?.AssetGuid;
                if (source != null && active.TryGetValue(source, out var sourceKey)) yield return "has a fact granted by the KMC Cavalier " + sourceKey;
            }
            // What a Cavalier leaves on anyone, himself included: a mark, share, ward or banner effect, a lent toggle, a native condition one of
            // his abilities caused, and his pools.
            foreach (var fact in new FactCollection[] { descriptor.Buffs, descriptor.Abilities, descriptor.ActivatableAbilities }.Where(facts => facts != null).SelectMany(facts => facts.Enumerable))
            {
                if (active.TryGetValue(fact?.Blueprint?.AssetGuid ?? "", out var key)) { yield return "carries the KMC Cavalier effect or ability " + key; continue; }
                for (var context = fact?.MaybeContext; context != null; context = context.ParentContext)
                    if (active.TryGetValue(context.AssociatedBlueprint?.AssetGuid ?? "", out var cause)) { yield return "carries an effect caused by the KMC Cavalier " + cause; break; }
            }
            if (descriptor.Resources == null) yield break;
            foreach (var pool in descriptor.Resources)
                if (active.TryGetValue(pool?.AssetGuid ?? "", out var key)) yield return "has the KMC Cavalier pool " + key;
        }

        // The user's button. Refuses with the assessment's reasons; otherwise
        // dismounts through the registered-disable cleanup and requests one NEW
        // native save. The result is reported only from the written archive.
        internal bool Begin()
        {
            if (CleanupPending || State == RemovalPreparationState.Saving)
            {
                if (State == RemovalPreparationState.Saving) Status = "A cleanup save is already being written.";
                return false;
            }
            var assessment = Assess();
            if (!assessment.Safe)
            {
                RefusalCount++;
                State = RemovalPreparationState.Refused;
                Status = "Not prepared: " + assessment.Summary;
                logger.Warning("Prepare-to-disable refused: " + assessment.Summary +
                    (assessment.PermanentReferences.Count > 1 ? " All references: " + string.Join("; ", assessment.PermanentReferences) : ""));
                return false;
            }
            if (assessment.Mounted && !cleanup())
            {
                State = RemovalPreparationState.Failed;
                Status = "Not prepared: mounted cleanup retained residue; nothing was saved.";
                logger.Error(Status);
                return false;
            }
            if (Relationships.Any(r => r.State == RelationshipState.Mounted || r.State == RelationshipState.Faulted || r.PairOwner != null))
            {
                State = RemovalPreparationState.Failed;
                Status = "Not prepared: the pair is still mounted after cleanup; nothing was saved.";
                logger.Error(Status);
                return false;
            }
            // Exploration repair: a removal save never carries retained mounted intent (its pairs are already dismounted).
            persistence.DropRetainedIntent("removal preparation started");
            var game = Game.Instance;
            SaveInfo descriptor;
            try
            {
                descriptor = game.SaveManager.CreateNewSave(CleanupSaveName);
                if (descriptor == null) throw new InvalidOperationException("The engine returned no save descriptor.");
            }
            catch (Exception exception)
            {
                State = RemovalPreparationState.Failed;
                Status = "Not prepared: the cleanup save could not be requested (" + exception.GetType().Name + ").";
                logger.Exception("Prepare-to-disable cleanup save request", exception);
                return false;
            }
            pendingSave = descriptor;
            pendingGameId = game.Player.GameId;
            completedAtRequest = persistence.CompletedSaveCount;
            saveCallback = false;
            failedSavesAtRequest = persistence.FailedSaveCount;
            saveRequestedAtUtc = DateTime.UtcNow;
            PendingDiagnostics = null;
            CleanupSavePath = null; CleanupSaveLeaf = null; CleanupSaveSha256 = null; CleanupCampaignId = null;
            CleanupScannedMembers = 0; CleanupScannedBytes = 0; CleanupReferenceHits = new string[0]; CleanupBinding = null;
            State = RemovalPreparationState.Saving;
            Status = "Writing the cleanup save " + CleanupSaveName + "...";
            try
            {
                foreach (var unit in LoadedUnits(game)) WriteWithoutLostAbilities(unit.Descriptor);
                merchants.Withhold(game.Player.SharedVendorTables);
                places = BardingSites.TakeOut(out _);
                game.SaveGame(descriptor, () => OnSaved(descriptor));
            }
            catch (Exception exception)
            {
                logger.Exception("Prepare-to-disable cleanup save", exception);
                Fail("the cleanup save could not be started (" + exception.GetType().Name + ").");
                return false;
            }
            // The game can turn a save down without an exception or a call back. What was left out for it goes back at once, before anything else is saved.
            if (!saveCallback && !SaveBusy)
            {
                Fail("the game did not begin the cleanup save; it may not allow one right now.");
                return false;
            }
            return true;
        }

        private void OnSaved(SaveInfo requested)
        {
            if (State == RemovalPreparationState.Saving && ReferenceEquals(requested, pendingSave)) saveCallback = true;
        }

        // A deferred request can still start. Once a scope exists, persistence
        // retains that scope until the worker and its release have settled.
        private bool SaveBusy => persistence.HasActiveSaveScope || persistence.SaveDraining ||
            persistence.HasSaveAdmissionFence || persistence.SaveSuspended ||
            NativeDeferredSave.Waiting(LoadingProcess.Instance) || LoadingProcess.Instance?.IsLoadingInProcess == true ||
            Game.Instance?.SaveManager?.CommitInProgress == true;

        private void FinishFailedSave()
        {
            if (!CleanupPending || SaveBusy) return;
            RestoreMemory();
            pendingSave = null;
        }

        // Polled every frame by the composition root. Only the archive on disk
        // decides readiness, and only the archive this operation requested.
        internal void Update()
        {
            if (!CleanupPending) return;
            if (State == RemovalPreparationState.Failed) { FinishFailedSave(); return; }
            if (State != RemovalPreparationState.Saving) return;
            if (persistence.FailedSaveCount != failedSavesAtRequest)
            {
                Fail("the cleanup save failed; " + persistence.Feedback);
                return;
            }
            if (!saveCallback)
            {
                if ((DateTime.UtcNow - saveRequestedAtUtc).TotalSeconds > SaveTimeoutSeconds)
                    Fail("the cleanup save did not complete within " + SaveTimeoutSeconds + " seconds.");
                return;
            }
            if (SaveBusy || !VerifyWrittenSave()) return;
            CleanupSaveCount++;
            pendingSave = null;
            State = RemovalPreparationState.Ready;
            Status = "Prepared: cleanup save " + CleanupSaveLeaf + " (campaign " + CleanupCampaignId + ") is the archive this operation wrote; " +
                "it records no mounted pair, no combat participation and no KMC control binding, and none of its " + CleanupScannedMembers +
                " members names a KMC blueprint. KMC can now be disabled or removed; load that save afterwards.";
            logger.Info(Status);
        }

        private bool VerifyWrittenSave()
        {
            var game = Game.Instance;
            RemovalWrittenArchiveFacts written;
            SaveInfo writtenSave;
            try
            {
                // Verified installed behaviour: SaveRoutine (0x0600BEF3 MoveNext)
                // keeps the requested descriptor only as originalSave (IL_01A0),
                // prepares and registers a COPY (IL_01DC..IL_022C), and the
                // worker (SerializeAndSaveThread 0x0600802A) writes that copy's
                // zip in place, reaching KMC's transpiled replacement site only
                // when an original archive is passed (IL_031C). A first-ever save
                // such as this one therefore records no replacement commit, and
                // the requested instance never learns its path. The archive this
                // operation wrote is the one the persistence service's own
                // completion record names for exactly this requested descriptor,
                // and that must be the only wrapped operation completed since the
                // request. Nothing here selects by name.
                var completedSince = persistence.CompletedSaveCount - completedAtRequest;
                var completion = persistence.LastCompletedSave;
                var forThisRequest = completedSince == 1 && completion != null && ReferenceEquals(completion.Requested, pendingSave);
                writtenSave = forThisRequest ? completion.Written : null;
                var registered = writtenSave != null && game?.SaveManager != null && game.SaveManager.Any(s => ReferenceEquals(s, writtenSave));
                var requestedRetired = game?.SaveManager != null && !game.SaveManager.Any(s => ReferenceEquals(s, pendingSave));
                PendingDiagnostics = "completedSince=" + completedSince + " forThisRequest=" + forThisRequest + " writtenRegistered=" + registered +
                    " requestedRetired=" + requestedRetired + " operation=" + (writtenSave == null ? "<none>" : writtenSave.OperationState.ToString()) +
                    " suspended=" + persistence.SaveSuspended + " scope=" + persistence.HasActiveSaveScope;
                if (completedSince == 0)
                {
                    // The native callback fired but no wrapped operation has
                    // completed yet: the worker may still be settling. Bounded.
                    if ((DateTime.UtcNow - saveRequestedAtUtc).TotalSeconds > SaveTimeoutSeconds)
                        Unconfirmed("the cleanup save reported completion but no KMC-wrapped save operation completed since the request (" + PendingDiagnostics + ")");
                    return false;
                }
                written = new RemovalWrittenArchiveFacts
                {
                    CompletedSinceRequest = completedSince, CompletedForThisRequest = forThisRequest,
                    WrittenDescriptorRegistered = registered, RequestedDescriptorRetired = requestedRetired,
                    HasFileOnDisk = writtenSave != null && writtenSave.HasFileOnDisk && System.IO.File.Exists(writtenSave.FolderName),
                    OperationState = writtenSave?.OperationState.ToString(), Path = writtenSave?.FolderName,
                    Name = writtenSave?.Name, Type = writtenSave?.Type.ToString(), GameId = writtenSave?.GameId
                };
            }
            catch (Exception exception)
            {
                logger.Exception("Prepare-to-disable could not read the written descriptor", exception);
                Unconfirmed("the written save descriptor could not be read (" + exception.GetType().Name + ")");
                return false;
            }
            // The operation has completed, so every binding fact is final: a
            // mismatch now is unconfirmed, never something to wait out.
            var binding = RemovalReadinessPolicy.BindingReason(written, CleanupSaveName, pendingGameId);
            if (binding != null) { Unconfirmed(binding); return false; }
            MountedSaveReadResult read = null;
            MountedArchiveReadResult archive = null;
            try
            {
                if (NativeMountedSaveFormat.ArchiveNativeSupportEnabled) archive = NativeMountedSaveStorage.ReadArchive(writtenSave.Saver);
                else read = NativeMountedSaveStorage.Read(writtenSave.Saver);
            }
            catch (Exception exception)
            {
                logger.Exception("Prepare-to-disable could not read the cleanup archive", exception);
                Unconfirmed("the cleanup archive could not be read back (" + exception.GetType().Name + ")");
                return false;
            }
            var member = archive != null ? new RemovalMemberFacts {
                Kind = archive.Kind.ToString(), Mounted = archive.Data?.Pairs?.Length > 0 || archive.Data?.Participations?.Length > 0,
                RiderPresent = archive.Data?.Pairs?.Any(p => p.Rider != null) == true,
                MountPresent = archive.Data?.Pairs?.Any(p => p.Mount != null) == true,
                CombatPresent = archive.Data?.Combat != null, SlotCount = archive.Data?.Slots?.Length ?? 0,
                CampaignId = archive.Data?.CampaignId
            } : new RemovalMemberFacts
            {
                Kind = read.Kind.ToString(), Mounted = read.Data?.Mounted == true,
                RiderPresent = read.Data?.Rider != null, MountPresent = read.Data?.Mount != null,
                CombatPresent = read.Data?.Combat != null, SlotCount = read.Data?.Slots?.Length ?? 0,
                CampaignId = read.Data?.CampaignId
            };
            var memberReasons = RemovalReadinessPolicy.MemberReasons(member, pendingGameId);
            if (memberReasons.Count != 0) { Fail(string.Join("; ", memberReasons) + "."); return false; }
            List<string> hits;
            int scanned; long bytes;
            try { hits = NativeMountedSaveStorage.FindReferences(writtenSave.Saver, RegisteredBlueprintGuids, out scanned, out bytes); }
            catch (Exception exception)
            {
                logger.Exception("Prepare-to-disable could not scan the cleanup archive", exception);
                Unconfirmed("the cleanup archive could not be scanned for KMC references (" + exception.GetType().Name + ")");
                return false;
            }
            CleanupScannedMembers = scanned; CleanupScannedBytes = bytes; CleanupReferenceHits = hits.ToArray();
            if (scanned == 0) { Unconfirmed("the cleanup archive exposed no member to scan"); return false; }
            if (hits.Count != 0)
            {
                Fail("the cleanup archive still carries KMC blueprint references (" + string.Join("; ", hits) +
                    "); a save with them cannot be opened without KMC, so this campaign must keep KMC installed." + (hits.Any(hit => BardingBlueprintIds.Names(hit.Substring(hit.LastIndexOf(':') + 1))) ?
                    " One of them is a suit of barding: an effect, an ability, unfinished work or a place may still hold one that was sold. Let effects end, use a spell that is held, clear an ability set for automatic use, finish or cancel such work, select each character once, and prepare again." : ""));
                return false;
            }
            string hash;
            try { hash = HashFile(written.Path); }
            catch (Exception exception)
            {
                logger.Exception("Prepare-to-disable could not hash the cleanup archive", exception);
                Unconfirmed("the cleanup archive could not be hashed (" + exception.GetType().Name + ")");
                return false;
            }
            CleanupSavePath = written.Path;
            CleanupSaveLeaf = writtenSave.FileName;
            CleanupSaveSha256 = hash;
            CleanupCampaignId = written.GameId;
            CleanupBinding = "bound";
            return true;
        }

        private void Fail(string reason)
        {
            State = RemovalPreparationState.Failed;
            Status = "Not prepared: " + reason;
            FinishFailedSave();
            logger.Error(Status);
        }

        // Written, perhaps, but not established: the user is told removal is
        // not confirmed rather than that it is safe.
        private void Unconfirmed(string reason)
        {
            pendingSave = null;
            UnconfirmedCount++;
            State = RemovalPreparationState.Unconfirmed;
            Status = "Preparation unconfirmed: " + reason + ". Do not remove KMC on this result; prepare again.";
            logger.Error(Status);
        }

        private static string HashFile(string path)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (var stream = System.IO.File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
    }
}
