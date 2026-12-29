using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Barding Training: the feat with which an owner teaches the companion to wear light, medium and heavy armor, one kind for each time it is
    // taken. In the game an animal chooses no feats, so its owner pays. Registered and published like Mounted Shield; a fault here removes only
    // this feat. Its benefit does not depend on the lists: who has it keeps it.
    internal sealed partial class HorseCompanionBlueprintService
    {
        internal static readonly string BardingTrainingGuid = BardingBlueprintIds.Guid("Training");
        // Stock proficiency features, by GUID and name together.
        private static readonly string[][] ArmorKinds =
        {
            new[] { "6d3728d4e9c9898458fe5e9532951132", "LightArmorProficiency" },
            new[] { "46f4fb320f35704488ba3d513397789d", "MediumArmorProficiency" },
            new[] { "1b0f68188dcc435429fb87a022239681", "HeavyArmorProficiency" }
        };

        private BlueprintFeature bardingTrainingFeature;
        private string bardingTrainingFailure;

        internal BlueprintFeature BardingTrainingFeature => bardingTrainingFeature;
        internal string BardingTrainingFailure => bardingTrainingFailure;

        private void RegisterBardingTrainingReported(LibraryScriptableObject library)
        {
            try { RegisterBardingTraining(library); }
            catch (Exception exception)
            {
                bardingTrainingFailure = exception.GetType().Name + ": " + exception.Message;
                logger.Exception("Barding Training feat blueprint registration", exception);
                RemoveBardingTraining(library);
            }
        }

        private void RegisterBardingTraining(LibraryScriptableObject library)
        {
            AssertReservedGuidAbsent(library, blueprintList, BardingTrainingGuid);
            if (mountedCombatSelectionTargets.Count == 0) throw new InvalidOperationException("Barding Training has no feat list to stand in.");
            var existing = KmcCombatFeatCollision.FindCompeting(mountedCombatSelectionTargets.Select(selection => selection.AllFeatures),
                feature => feature.name, feature => feature.Name, "BardingTraining", "Barding Training");
            if (existing != null) throw new InvalidOperationException("An installed feature already offers Barding Training: " + existing.name + "/" + existing.AssetGuid + ".");
            var kinds = ArmorKinds.Select(kind => RequireBlueprint<BlueprintFeature>(library, kind[0], kind[1])).ToArray();

            bardingTrainingFeature = CreateOwned<BlueprintFeature>("KMC_BardingTraining");
            bardingTrainingFeature.AssetGuid = BardingTrainingGuid;
            CopyFeatureContract(RequireUniqueNamedBlueprint<BlueprintFeature>(library, "PowerAttackFeature"), bardingTrainingFeature);
            bardingTrainingFeature.Ranks = BardingTrainingPolicy.Kinds;
            // The game's own picture of armor training.
            SetFeaturePresentation(bardingTrainingFeature, NewLocalizedString("KMC.Barding.Training.Name"), NewLocalizedString("KMC.Barding.Training.Description"), kinds[0].Icon);
            var companion = CreateOwned<BardingTrainingPrerequisite>("KMC_BardingTraining_Companion");
            companion.Training = bardingTrainingFeature;
            companion.Kinds = kinds;
            companion.Text = NewLocalizedString("KMC.Barding.Training.Companion");
            companion.Group = Prerequisite.GroupType.All;
            var benefit = CreateOwned<BardingTrainingBenefit>("KMC_BardingTraining_Benefit");
            benefit.Kinds = kinds;
            bardingTrainingFeature.ComponentsArray = new BlueprintComponent[] { companion, benefit };
            AddExactBlueprintRegistration(library, bardingTrainingFeature);
        }

        private void RemoveBardingTraining(LibraryScriptableObject library)
        {
            RemoveExact(library, blueprintList, BardingTrainingGuid, bardingTrainingFeature);
            bardingTrainingFeature = null;
        }
    }
}
