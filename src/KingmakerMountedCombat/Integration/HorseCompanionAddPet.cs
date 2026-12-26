using System;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    /// <summary>
    /// Keeps the native AddPet spawn, ownership, area-load, rank, and upgrade
    /// contract while closing the one KMC-specific respec edge: stock AddPet
    /// clears the master link but intentionally leaves the spawned unit alive.
    /// One component type for each KMC companion (Horse, Riding Dog), bound to its own Pet.
    /// </summary>
    internal sealed class HorseCompanionAddPet : AddPet
    {
        // Only a guarded, synchronous plan step subscribes. Never retain a unit or
        // an observer in the one-frame work item after that scope has ended.
        [ThreadStatic] internal static Action<string, HorseCompanionAddPet, Kingmaker.EntitySystem.Entities.UnitEntityData> RespecObservation;

        private bool deferredProgressionPending;
        private bool deferredProgressionFailed;
        private bool deferredProgressionFailureReported;
        private int deferredNativeAttempts;
        private int defaultBuildContextWaitFrames;

        internal bool ActivationDefaultBuildContextPresent { get; private set; }

        internal int ActivationCharacterLevelAfterNativeTry { get; private set; } = -1;

        internal int ActivationExperienceAfterNativeTry { get; private set; } = -1;

        internal bool DeferredProgressionPending => deferredProgressionPending;

        internal bool DeferredProgressionFailed => deferredProgressionFailed;

        internal int DeferredNativeAttempts => deferredNativeAttempts;

        internal int DefaultBuildContextWaitFrames => defaultBuildContextWaitFrames;

        internal bool LastDeferredDefaultBuildContextPresent { get; private set; }

        internal int DeferredCharacterLevelBefore { get; private set; } = -1;

        internal int DeferredCharacterLevelAfter { get; private set; } = -1;

        internal int DeferredExperienceBefore { get; private set; } = -1;

        internal int DeferredExperienceAfter { get; private set; } = -1;

        internal int ExpectedCharacterLevel
        {
            get
            {
                var rank = LevelRank == null ? 0 : Owner.GetFact(LevelRank)?.GetRank() ?? 0;
                return HorseCompanionProgressionPolicy.ExpectedCharacterLevel(rank);
            }
        }

        internal int ExpectedExperience => GetExpectedExperience(ExpectedCharacterLevel);

        internal bool NativeClassProgressionSynchronized
        {
            get
            {
                var level = SpawnedPet?.Descriptor?.Progression?.CharacterLevel ?? -1;
                return HorseCompanionProgressionPolicy.IsClassLevelSynchronized(
                    LevelRank == null ? 0 : Owner.GetFact(LevelRank)?.GetRank() ?? 0,
                    level);
            }
        }

        internal bool NativeManualLevelingReady
        {
            get
            {
                var progression = SpawnedPet?.Descriptor?.Progression;
                return progression != null && HorseCompanionProgressionPolicy.IsNativeManualLevelingReady(
                    LevelRank == null ? 0 : Owner.GetFact(LevelRank)?.GetRank() ?? 0,
                    progression.CharacterLevel,
                    progression.Experience,
                    ExpectedExperience);
            }
        }

        internal bool NativeProgressionReady => NativeClassProgressionSynchronized || NativeManualLevelingReady;

        public override void OnFactActivate()
        {
            ActivationDefaultBuildContextPresent = HasDefaultBuildContext();
            RespecObservation?.Invoke("activating", this, null);
            base.OnFactActivate();
            RespecObservation?.Invoke("activated", this, null);
            ActivationCharacterLevelAfterNativeTry = SpawnedPet?.Descriptor?.Progression?.CharacterLevel ?? -1;
            ActivationExperienceAfterNativeTry = SpawnedPet?.Descriptor?.Progression?.Experience ?? -1;
            ArmDeferredProgressionSynchronization();
        }

        public override void OnTurnOn()
        {
            base.OnTurnOn();
            RespecObservation?.Invoke("turn-on", this, null);
            ArmDeferredProgressionSynchronization();
        }

        internal void TryDeferredProgressionSynchronization()
        {
            if (!deferredProgressionPending) { return; }

            var spawned = SpawnedPet;
            var exactHorse = IsExactHorse(spawned);
            var exactOwnership = spawned != null &&
                                 spawned.Descriptor?.Master.Value == Owner.Unit &&
                                 Owner.Pet == spawned;
            var rank = LevelRank == null ? 0 : Owner.GetFact(LevelRank)?.GetRank() ?? 0;
            var currentLevel = spawned?.Descriptor?.Progression?.CharacterLevel ?? -1;
            var currentExperience = spawned?.Descriptor?.Progression?.Experience ?? -1;
            var expectedExperience = GetExpectedExperience(HorseCompanionProgressionPolicy.ExpectedCharacterLevel(rank));
            var defaultBuildContextPresent = HasDefaultBuildContext();
            LastDeferredDefaultBuildContextPresent = defaultBuildContextPresent;

            if (defaultBuildContextPresent)
            {
                defaultBuildContextWaitFrames++;
                if (defaultBuildContextWaitFrames > HorseCompanionProgressionPolicy.MaximumDefaultBuildContextWaitFrames)
                {
                    deferredProgressionPending = false;
                    deferredProgressionFailed = true;
                }
                return;
            }

            if (!HorseCompanionProgressionPolicy.CanInvokeDeferredNativeUpdate(
                    exactHorse,
                    exactOwnership,
                    false,
                    rank,
                    currentLevel,
                    currentExperience,
                    expectedExperience,
                    deferredNativeAttempts))
            {
                deferredProgressionPending = false;
                deferredProgressionFailed = !exactHorse ||
                                            !exactOwnership ||
                                            HorseCompanionProgressionPolicy.RequiresSynchronization(
                                                rank,
                                                currentLevel,
                                                currentExperience,
                                                expectedExperience);
                return;
            }

            DeferredCharacterLevelBefore = currentLevel;
            DeferredExperienceBefore = currentExperience;
            deferredNativeAttempts++;
            try
            {
                // This is the exact native AddPet operation. KMC never mutates
                // class levels or experience: a compatible runtime may either
                // commit the class levels or hand the target to its native
                // manual-leveling surface as exact experience.
                TryUpdatePet();
                DeferredCharacterLevelAfter = spawned.Descriptor.Progression.CharacterLevel;
                DeferredExperienceAfter = spawned.Descriptor.Progression.Experience;
                deferredProgressionPending = HorseCompanionProgressionPolicy.RequiresSynchronization(
                    rank,
                    DeferredCharacterLevelAfter,
                    DeferredExperienceAfter,
                    expectedExperience);
                deferredProgressionFailed = deferredProgressionPending;
            }
            catch
            {
                deferredProgressionPending = false;
                deferredProgressionFailed = true;
                throw;
            }
        }

        internal bool TryMarkDeferredProgressionFailureReported()
        {
            if (!deferredProgressionFailed || deferredProgressionFailureReported) { return false; }
            deferredProgressionFailureReported = true;
            return true;
        }

        public override void OnFactDeactivate()
        {
            deferredProgressionPending = false;
            var spawned = SpawnedPet;
            var owner = Owner;
            RespecObservation?.Invoke("deactivating", this, spawned);
            base.OnFactDeactivate();
            RespecObservation?.Invoke("deactivated", this, spawned);

            if (!IsExactHorse(spawned))
            {
                return;
            }

            // LevelUpController.Commit turns the owner off and back on after
            // applying level-up facts. Stock AddPet preserves its pet across
            // that transient deactivation so OnTurnOn can reattach it. Defer
            // KMC's stricter orphan cleanup long enough for that native cycle;
            // true removal/respec leaves this exact horse masterless and no
            // longer referenced by its former owner.
            DelayedInvoker.InvokeInFrames(
                () =>
                {
                    RespecObservation?.Invoke("cleanup", this, spawned);
                    if (HorseCompanionProgressionPolicy.ShouldDestroyDeferredDeactivationOrphan(
                            IsExactHorse(spawned),
                            spawned.Destroyed,
                            spawned.Descriptor?.Master.Value == null,
                            owner?.Pet == spawned))
                    {
                        spawned.Destroy();
                    }
                    RespecObservation?.Invoke("cleaned", this, spawned);
                },
                1);
        }

        private void ArmDeferredProgressionSynchronization()
        {
            var spawned = SpawnedPet;
            if (!IsExactHorse(spawned))
            {
                deferredProgressionPending = false;
                return;
            }

            var rank = LevelRank == null ? 0 : Owner.GetFact(LevelRank)?.GetRank() ?? 0;
            var characterLevel = spawned.Descriptor.Progression.CharacterLevel;
            var experience = spawned.Descriptor.Progression.Experience;
            var expectedExperience = GetExpectedExperience(HorseCompanionProgressionPolicy.ExpectedCharacterLevel(rank));
            deferredProgressionPending = HorseCompanionProgressionPolicy.RequiresSynchronization(
                rank,
                characterLevel,
                experience,
                expectedExperience);
            deferredProgressionFailed = false;
            deferredProgressionFailureReported = false;
            deferredNativeAttempts = 0;
            defaultBuildContextWaitFrames = 0;
            LastDeferredDefaultBuildContextPresent = false;
            DeferredCharacterLevelBefore = characterLevel;
            DeferredCharacterLevelAfter = characterLevel;
            DeferredExperienceBefore = experience;
            DeferredExperienceAfter = experience;
        }

        private static bool HasDefaultBuildContext()
        {
            return ElementsContext.GetData<DefaultBuildData>() != null;
        }

        private static int GetExpectedExperience(int characterLevel)
        {
            var table = Game.Instance?.BlueprintRoot?.Progression?.XPTable;
            return table == null || characterLevel < 0 ? -1 : table.GetBonus(characterLevel);
        }

        private bool IsExactHorse(Kingmaker.EntitySystem.Entities.UnitEntityData unit)
        {
            return unit != null && Pet != null &&
                   string.Equals(unit.Blueprint?.AssetGuid, Pet.AssetGuid, StringComparison.Ordinal);
        }
    }
}
