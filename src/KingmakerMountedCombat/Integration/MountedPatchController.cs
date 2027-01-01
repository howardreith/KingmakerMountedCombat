using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Combat;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Persistence.SavesStorage;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Kingmaker.Visual.Animation;
using Kingmaker.Visual.Animation.Kingmaker;
using Kingmaker.Visual.CharacterSystem;
using Kingmaker.Visual.Particles;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Logging;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    // PR #70 R11-F8 (round 13): the routing of a command native actually accepted (the private Run overload's postfix). The actor's pair owner
    // classifies it as before; every other controller of the world that still owes an outstanding deferred operation on this exact actor (a
    // retired order's target clear after dismount or owner retirement) observes its manual-target assignment until that operation settles.
    internal static class MountedAcceptedWorkRouting
    {
        internal static void Route(MountedCombatController primary, IEnumerable<MountedCombatController> others, UnitCommands container, UnitCommand cmd, bool fromQueue)
        {
            var route = MountedAcceptedWorkRoutes.AfterRun(fromQueue, container.Contains(cmd), container.Queue.Contains(cmd));
            if (!route.HasValue) return;
            primary?.ObserveAcceptedWork(container, cmd, route.Value);
            if (others == null) return;
            foreach (var other in others)
                if (other != null && !ReferenceEquals(other, primary) && other.ObservesOutstandingActor(container))
                    other.ObserveOutstandingAssignment(container, cmd, route.Value);
        }
    }

    internal sealed class MountedPatchController : IDisposable
    {
        private const string HarmonyId = "KingmakerMountedCombat.Feasibility";
        // Kingmaker 2.1.7b UnitUISettings.CleanupBadSlots and GetSlot(int, UnitEntityData), pinned in Test-AssemblyContracts.ps1.
        internal const int NativeCleanupBadSlotsToken = 0x06003004;
        internal const int NativeGetSlotToken = 0x06002FFE;
        // CleanupBadSlots writes only through its own calls of the non-virtual UnitUISettings.SetSlot, three of them
        // (rebind, activatable rebind, empty), pinned in Test-AssemblyContracts.ps1.
        internal const int NativeCleanupSetSlotCalls = 3;
        // UnitUISettings.SetSlot(MechanicActionBarSlot, int), the write every action bar edit and every cleanup write uses.
        internal const int NativeSetSlotToken = 0x06002FFF;
        private static readonly Guid ExpectedKingmakerMvid = new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7");
        private readonly HarmonyInstance harmony;
        private bool disposed;

        public MountedPatchController(GameMountedRelationshipService service, MountedPlayerActionController playerAction, MountedCombatController combat, UnifiedMountedTurnCoordinator unifiedTurn, NativeMountedControlService nativeControls, MountedPersistenceService persistence, MountedAnimationAdapter animation, MountedDollRoomIkAdapter dollRoomIk, RuntimeSaveAuthorization saveAuthorization, NativeLifecycleDeliveryLedger lifecycleLedger, IModLogger logger, MountedCombatDefenseService defense, HorseCompanionBlueprintService horseCompanion, MountedPairPresentation presentation)
        {
            PatchBridge.Service = service ?? throw new ArgumentNullException(nameof(service));
            PatchBridge.PlayerAction = playerAction ?? throw new ArgumentNullException(nameof(playerAction));
            PatchBridge.Combat = combat ?? throw new ArgumentNullException(nameof(combat));
            PatchBridge.ChargeSafety = new MountedChargeSafetyService(service, nativeControls, combat.RejectPairedControl);
            PatchBridge.UnifiedTurn = unifiedTurn ?? throw new ArgumentNullException(nameof(unifiedTurn));
            PatchBridge.NativeControls = nativeControls ?? throw new ArgumentNullException(nameof(nativeControls));
            PatchBridge.Persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
            PatchBridge.Animation = animation ?? throw new ArgumentNullException(nameof(animation));
            PatchBridge.DollRoomIk = dollRoomIk ?? throw new ArgumentNullException(nameof(dollRoomIk));
            PatchBridge.SaveAuthorization = saveAuthorization ?? throw new ArgumentNullException(nameof(saveAuthorization));
            PatchBridge.LifecycleLedger = lifecycleLedger ?? throw new ArgumentNullException(nameof(lifecycleLedger));
            PatchBridge.Logger = logger ?? throw new ArgumentNullException(nameof(logger));
            PatchBridge.Defense = defense ?? throw new ArgumentNullException(nameof(defense));
            PatchBridge.HorseCompanion = horseCompanion ?? throw new ArgumentNullException(nameof(horseCompanion));
            PatchBridge.Presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            PatchBridge.RangedProvocation = new MountedRangedProvocationBridge(PatchBridge.ProvocationPairOf, () => MountedRangedProvocationSeam.Bound,
                PatchBridge.CollectMountedRiders, MountedRangedProvocationSeam.QueueHolds, () => UnityEngine.Time.frameCount, logger,
                () => BuildIdentity.RangedProvocationTrace);
            harmony = HarmonyInstance.Create(HarmonyId);
            CavalierPatchPolicy.Start(logger.Warning, DescribePatches);
            try
            {
                var observedMvid = typeof(UnitEntityData).Assembly.ManifestModule.ModuleVersionId;
                if (observedMvid != ExpectedKingmakerMvid)
                {
                    throw new InvalidOperationException("Exact Kingmaker Assembly-CSharp MVID mismatch: " + observedMvid + ".");
                }

                // Two game methods so short (15 and 10 bytes) that the runtime may copy them into a caller it compiles; a copy does not know our patch. A
                // patched caller is compiled when it is patched, and a patched method is not copied any more, so these two come before every caller below.
                // Beside another mod that patches Prepare too, a mount got no movement in any turn: Prepare never reached this prefix. Test-PatchOrder.ps1.
                PatchExact(typeof(UnitCombatState), "OnNewRound", 0x0600939D, Type.EmptyTypes, nameof(PatchMethods.NativeRoundStatePrefix));
                // Known issues Sprint 6 (review of 2ae4cc8b, finding 4): its one internal Run call is scoped exception-safely.
                PatchExact(typeof(UnitCommands), "Run", 0x060026B2, new[] { typeof(UnitCommand) }, nameof(PatchMethods.UnitCommandRunPrefix),
                    nameof(PatchMethods.UnitCommandRunPostfix), nameof(PatchMethods.NativeRunScopeTranspiler));

                PatchExact(typeof(Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer), "FillFeatureDataLight", 0x06009F79,
                    new[] { typeof(Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState), typeof(bool) },
                    nameof(PatchMethods.FeatSelectorRefreshPrefix), nameof(PatchMethods.FeatSelectorRefreshPostfix));
                PatchExact(typeof(Kingmaker.Assets.UI.LevelUp.CharBuildSelectorItem), "ReInit", 0x06009FA8,
                    new[] { typeof(Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState), typeof(Kingmaker.Blueprints.Classes.Selection.IFeatureSelectionItem),
                        typeof(Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer), typeof(UnityEngine.Events.UnityAction) },
                    nameof(PatchMethods.FeatRowPreviewRebindPrefix));
                // PET-01: the sheet's name line offers Rename Companion for the companion it is showing.
                PatchExact(typeof(Kingmaker.UI.ServiceWindow.CharacterScreen.CharacterScreenController), "SetupInfo", 0x060049BE,
                    new[] { typeof(bool) }, null, nameof(PatchMethods.CharacterSheetNamePostfix));
                // City companion inspection: the capital's full-screen Inventory/Character/Spellbook roster lists the
                // reserve owners' own animal companions (a UI projection only; see CityCompanionRosterProjection).
                PatchExact(typeof(Kingmaker.UI.Common.UIUtility), "GetGroup", CityCompanionRosterAdapter.NativeGetGroupToken,
                    new[] { typeof(bool), typeof(bool) }, null, nameof(PatchMethods.CityCompanionRosterPostfix));
                PatchCavalier(null, typeof(Kingmaker.UnitLogic.FactLogic.AddStatBonus), "OnTurnOn", 0x0600254E, Type.EmptyTypes, nameof(PatchMethods.ApplyChargeArmor));
                // Cavalier Sprint 04B: the level 20 charge multiplier stands only while the native damage calculation runs.
                PatchCavalier(CavalierPatchPolicy.ChargeDamage, typeof(Kingmaker.RuleSystem.Rules.Damage.RuleCalculateDamage), "OnTrigger", 0x060073D2, new[] { typeof(Kingmaker.RuleSystem.RulebookEventContext) },
                    null, null, nameof(PatchMethods.CavalierCalculationTranspiler));
                // Cavalier Sprint 06B: Danger Ward answers a failed save before anything is told of its result.
                PatchCavalier(null, typeof(Kingmaker.RuleSystem.Rules.RuleSavingThrow), "OnTrigger", 0x0600731C, new[] { typeof(Kingmaker.RuleSystem.RulebookEventContext) },
                    null, null, nameof(PatchMethods.CavalierSaveTranspiler));
                // Cavalier Sprint 05A: the second step of a level 8 bonus feat (the weapon of a Weapon Focus) keeps the slot's own rule.
                PatchCavalier(CavalierPatchPolicy.BonusFeat, typeof(Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectFeature), "Check", 0x060028E3,
                    new[] { typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState), typeof(Kingmaker.UnitLogic.UnitDescriptor) }, null, nameof(PatchMethods.CavalierBonusFeatCheck));
                PatchCavalier(CavalierPatchPolicy.BonusFeat, typeof(Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState), "CanSelectAnything", 0x06002828,
                    new[] { typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState), typeof(Kingmaker.UnitLogic.UnitDescriptor) }, null, nameof(PatchMethods.CavalierBonusFeatUnfinished));
                // Sprint 08A: the two native uses of the class list that are not a choice of class. A level already being built counts as that of a
                // listed class until it is applied, and the dungeon's random boon never names the Cavalier.
                PatchCavalier(null, typeof(Kingmaker.UnitLogic.Class.LevelUp.Actions.ApplyClassMechanics), "ApplyHitPoints", 0x060028AA,
                    new[] { typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState), typeof(Kingmaker.UnitLogic.ClassData), typeof(Kingmaker.UnitLogic.UnitDescriptor) },
                    null, null, nameof(PatchMethods.CavalierClassLevelTranspiler));
                PatchCavalier(null, typeof(Kingmaker.Dungeon.Blueprints.Boons.BoonLogicPartyBuff), "GetCharacterClass", 0x060084EE, new[] { typeof(int) },
                    null, null, nameof(PatchMethods.CavalierClassBoonTranspiler));
                // A row of the class that a screen kept from an earlier offer admits nobody; a choice already made stays.
                PatchCavalier(null, typeof(Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectClass), "Check", 0x060028DB,
                    new[] { typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState), typeof(Kingmaker.UnitLogic.UnitDescriptor) }, null, nameof(PatchMethods.CavalierClassAdmission));
                PatchCavalier(null, typeof(Kingmaker.UI.LevelUp.CharacterBuildController), "SetClass", 0x060039CA,
                    new[] { typeof(Kingmaker.Blueprints.Classes.BlueprintCharacterClass) }, nameof(PatchMethods.CavalierClassRowPrefix));
                PatchCavalier(null, typeof(Kingmaker.UI._ConsoleUI.CharGen.Phases.Class.CharGenClassPhaseVM), "OnSelectorClassChanged", 0x0600698B,
                    new[] { typeof(Kingmaker.Blueprints.Classes.BlueprintCharacterClass) }, nameof(PatchMethods.CavalierClassPadRowPrefix));
                // Order of the Lion: the two native places that roll a save for a list of actions name that list (CavalierFright.From).
                PatchCavalier(null, typeof(Kingmaker.UnitLogic.Mechanics.Actions.ContextActionSavingThrow), "RunAction", 0x060023AC, Type.EmptyTypes, null, null, nameof(PatchMethods.SaveActionsTranspiler));
                PatchCavalier(null, typeof(Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction), "Apply", 0x06002C11, new[] { typeof(Kingmaker.UnitLogic.Abilities.AbilityExecutionContext), typeof(Kingmaker.Utility.TargetWrapper) },
                    null, null, nameof(PatchMethods.SaveActionsTranspiler));
                // Shield of the Liege: the two places that make a unit's own weapon attack ask first whether a cavalier takes it.
                PatchCavalier(CavalierPatchPolicy.LiegeRedirect, typeof(UnitAttack), "TriggerAttackRule", 0x06002686, new[] { typeof(AttackHandInfo) }, null, null, nameof(PatchMethods.LiegeAttackTranspiler));
                PatchCavalier(CavalierPatchPolicy.LiegeRedirect, typeof(UnitAttackOfOpportunity), "OnAction", 0x06002699, Type.EmptyTypes, null, null, nameof(PatchMethods.LiegeAttackTranspiler));
                PatchCavalier(CavalierPatchPolicy.LiegeRedirect, typeof(UnitAttack), "IsRend", 0x0600267A, new[] { typeof(AttackHandInfo) }, null, nameof(PatchMethods.LiegeRendPostfix));
                PatchExact(typeof(Kingmaker.RuleSystem.Rules.RuleAttackRoll), "OnTrigger", 0x06007173, new[] { typeof(Kingmaker.RuleSystem.RulebookEventContext) }, null, null, nameof(PatchMethods.MountedCombatDefenseTranspiler));
                // Its own registration after the defense, so that a transpiler of another mod which the Cavalier's change upsets costs only that change.
                PatchCavalier(null, typeof(Kingmaker.RuleSystem.Rules.RuleAttackRoll), "OnTrigger", 0x06007173, new[] { typeof(Kingmaker.RuleSystem.RulebookEventContext) }, null, null, nameof(PatchMethods.CavalierRollTranspiler));
                // The private one: its public caller is a few bytes long and may be copied into AddPet.
                PatchExact(typeof(Kingmaker.Blueprints.Classes.AddClassLevels), "LevelUp", 0x06009B1C,
                    new[] { typeof(Kingmaker.UnitLogic.UnitDescriptor), typeof(int), typeof(bool) }, nameof(PatchMethods.ClassLevelsPrefix), nameof(PatchMethods.ClassLevelsPostfix));
                PatchExact(typeof(Kingmaker.UnitLogic.Class.LevelUp.Actions.LevelUpHelper), "AddFeatures", 0x060028C6,
                    new[] { typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState), typeof(Kingmaker.UnitLogic.UnitDescriptor), typeof(System.Collections.Generic.IList<Kingmaker.Blueprints.Classes.BlueprintFeatureBase>), typeof(Kingmaker.Blueprints.BlueprintScriptableObject), typeof(int) },
                    nameof(PatchMethods.DivineBondLevelEntryFeatures));
                // First, so that an order which waits for a charge reaches none of the pair's own admission below.
                PatchExact(typeof(ClickGroundHandler), "RunCommand", 0x060093DC, new[] { typeof(UnitEntityData), typeof(UnityEngine.Vector3), typeof(float?), typeof(float), typeof(float), typeof(bool) }, nameof(PatchMethods.GroundOrderWaitsPrefix));
                PatchExact(typeof(ClickGroundHandler), "RunCommand", 0x060093DC, new[] { typeof(UnitEntityData), typeof(UnityEngine.Vector3), typeof(float?), typeof(float), typeof(float), typeof(bool) }, nameof(PatchMethods.GroundCommandPrefix), nameof(PatchMethods.GroundCommandPostfix));
                PatchExact(typeof(Kingmaker.Player), "DismissCompanion", 0x06000DD7,
                    new[] { typeof(UnitEntityData) }, null, null,
                    nameof(PatchMethods.MountedDismissInventoryTranspiler));
                // The only gameplay caller of LoadingProcess.StopAll. Deferred while an
                // owned archive worker can still commit, so the save is never
                // abandoned mid-write on the way to the main menu.
                PatchExact(typeof(Kingmaker.Game), "ResetToMainMenu", 0x06000CDD,
                    new[] { typeof(string), typeof(Kingmaker.Blueprints.Area.BlueprintAreaPreset) },
                    nameof(PatchMethods.ResetToMainMenuPrefix));
                // Known issues Sprint 6, review of fa533e97 (R18): native's capability terminals are captured where native
                // takes them. Each transpiler keeps native's own calls and values; it only records which branch ended a
                // pair command.
                PatchExact(typeof(UnitActionController), "TickCommandTurnBased", NativeCommandTerminalBranches.TickCommandTurnBasedToken,
                    new[] { typeof(UnitCommand) }, null, null, nameof(PatchMethods.NativeTurnBasedTerminalTranspiler));
                PatchExact(typeof(UnitActionController), "TickCommand", NativeCommandTerminalBranches.TickCommandToken,
                    new[] { typeof(UnitCommand), typeof(bool) }, null, null, nameof(PatchMethods.NativeTickTerminalTranspiler));
                PatchExact(typeof(UnitAttack), "get_ShouldBeInterrupted", NativeCommandTerminalBranches.AttackShouldBeInterruptedToken,
                    Type.EmptyTypes, null, null, nameof(PatchMethods.NativeAttackBanTranspiler));
                // Known issues sprint 3 continuation (M05): this overload is the one native admission both the public
                // Run and queue promotion (RemoveFinishedAndUpdateQueue) reach; its postfix observes what was admitted.
                PatchExact(typeof(UnitCommands), "Run", 0x060026B3,
                    new[] { typeof(UnitCommand), typeof(bool), typeof(bool) }, nameof(PatchMethods.InternalRunPrefix),
                    nameof(PatchMethods.InternalRunPostfix), nameof(PatchMethods.NativeRunHoldTranspiler));
                // PR-1 review R1-F11: ClickUnitHandler.OnClick assigns the clicked unit as the manual target after its Run; the click is
                // bracketed so that assignment is attributed (observation only; native behavior unchanged).
                PatchExact(typeof(Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler), "OnClick", 0x060093ED,
                    new[] { typeof(UnityEngine.GameObject), typeof(UnityEngine.Vector3), typeof(int), typeof(bool), typeof(bool) },
                    nameof(PatchMethods.ClickUnitPrefix), nameof(PatchMethods.ClickUnitPostfix), nameof(PatchMethods.ClickAssignmentTranspiler));
                // PR #70 R1-F7 (round 4): the input dispatch that evaluates IgnoreClick and runs the click's handler (observation only).
                PatchExact(typeof(PointerController), "Tick", 0x060093BA, Type.EmptyTypes, null, null, nameof(PatchMethods.PointerTickTranspiler));
                PatchExact(typeof(UnitCommands), "AddToQueueInternal", 0x060026B8,
                    new[] { typeof(UnitCommand), typeof(bool) }, nameof(PatchMethods.ChargeEnqueuePrefix), nameof(PatchMethods.QueueAcceptedPostfix));
                // Review R1-F8: the one native Hold write of a completed move (player-faction executor, real-time combat).
                PatchExact(typeof(UnitMoveTo), "OnAction", 0x06002702, Type.EmptyTypes, nameof(PatchMethods.MoveActionHoldPrefix),
                    nameof(PatchMethods.MoveActionHoldPostfix));
                PatchExact(typeof(UnitCommands), "AddToQueueOrRun", 0x060026B9,
                    new[] { typeof(UnitCommand), typeof(bool) }, nameof(PatchMethods.ChargeEnqueueOrRunPrefix));
                PatchExact(typeof(UnitCommand), "Start", 0x060027A5, Type.EmptyTypes, nameof(PatchMethods.CommandStartPrefix));
                PatchExact(typeof(UnitCommand), "Tick", 0x060027A7, Type.EmptyTypes, nameof(PatchMethods.ChargeExecutionPrefix));
                // Horse speed repair: the native accelerated group move is offered to selected units only.
                PatchExact(typeof(UnitCommand), "AccelerateIfPathIsLong", 0x060027B4, null,
                    nameof(PatchMethods.NativeGroupAccelerationPrefix), nameof(PatchMethods.NativeGroupAccelerationPostfix));
                // Known issues sprint 3 (M04): the whole body of this method places the unit's destination pointer.
                PatchExact(typeof(UnitEntityView), "OnMovementStarted", 0x0600184E, new[] { typeof(UnityEngine.Vector3), typeof(bool) },
                    nameof(PatchMethods.CarriedRiderPointerPrefix));
                // Known issues M04 closeout (review of b1a88b4e, R3): a pointer placement is recorded where it happens.
                PatchExact(typeof(Kingmaker.UI.ClickPointerManager), "AddPointer", 0x06002D62, new[] { typeof(UnityEngine.Vector3), typeof(UnitEntityData) },
                    null, nameof(PatchMethods.PointerPlacedPostfix));
                // Known issues sprint 3 (M02): the gamepad's follower acceleration pass walks selected units only.
                // Continuation (M05): the same method's one driven-unit read is answered with the pair's physical mover.
                PatchExact(typeof(Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer.InGameInputLayer), "UpdateMovement", 0x06005D0C,
                    Type.EmptyTypes, null, null, nameof(PatchMethods.GamepadMovementTranspiler));
                PatchExact(typeof(ClickWithSelectedAbilityHandler), "OnClick", 0x060093F6,
                    new[] { typeof(UnityEngine.GameObject), typeof(UnityEngine.Vector3), typeof(int), typeof(bool), typeof(bool) },
                    nameof(PatchMethods.ChargeClickPrefix));
                PatchExact(typeof(Kingmaker.UnitLogic.Abilities.AbilityData), "get_IsAvailableForCast", 0x06002B49,
                    Type.EmptyTypes, nameof(PatchMethods.ChargeAvailabilityPrefix));
                PatchExact(typeof(Kingmaker.UnitLogic.Abilities.AbilityData), "CanTarget", 0x06002B63,
                    new[] { typeof(Kingmaker.Utility.TargetWrapper) }, null, nameof(PatchMethods.ChargeTargetPostfix));
                PatchExact(typeof(Kingmaker.UnitLogic.Abilities.AbilityData), "GetUnavailableReason", 0x06002B66,
                    Type.EmptyTypes, nameof(PatchMethods.ChargeReasonPrefix));
                PatchExact(typeof(UnitCommands), "InterruptAndRemoveCommand", 0x060026BF,
                    new[] { typeof(UnitCommand.CommandType), typeof(bool) }, nameof(PatchMethods.PairedCommandInterruptPrefix));
                // PR #70 R19-F5 (round 22): the transpiler carries the executing command across the single FollowPrecomputedPath call.
                PatchExact(typeof(UnitCommand), "TickApproaching", 0x060027A6, Type.EmptyTypes,
                    nameof(PatchMethods.MountedAttackApproachPrefix), null, nameof(PatchMethods.ForcedPathCallerTranspiler));
                PatchExact(typeof(UnitAttack), "UpdateTarget", 0x06002683, Type.EmptyTypes,
                    nameof(PatchMethods.MountedAttackTargetPrefix));
                PatchExact(typeof(CombatController), "HandleCombatEnd", 0x06000BE3, Type.EmptyTypes,
                    nameof(PatchMethods.NativeCombatEndPrefix), nameof(PatchMethods.NativeCombatEndPostfix));
                // Cavalier Sprint 03A: a temporary Tactician fact is never seen by a permanent level-up choice. It is removed from each
                // preview copy and suspended on the real unit while the controller applies (and re-checks) its actions.
                PatchCavalier(CavalierPatchPolicy.Tactician, typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpController), ".ctor", 0x06002832, null,
                    nameof(PatchMethods.TacticianLevelUpStartPrefix), nameof(PatchMethods.TacticianLevelUpStartPostfix));
                PatchCavalier(CavalierPatchPolicy.Tactician, typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpController), "RequestPreview", 0x0600283C, Type.EmptyTypes,
                    null, nameof(PatchMethods.TacticianPreviewPostfix));
                // The plan unit a recommended build is planned on is the same kind of copy (LevelUpPlanUnitHolder.RequestPlan).
                PatchCavalier(CavalierPatchPolicy.Tactician, typeof(Kingmaker.UnitLogic.Parts.LevelUpPlanUnitHolder), "RequestPlan", 0x06001FFD, Type.EmptyTypes,
                    null, nameof(PatchMethods.TacticianPlanPostfix));
                PatchCavalier(CavalierPatchPolicy.Tactician, typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpController), "ApplyLevelup", 0x0600283A, new[] { typeof(Kingmaker.UnitLogic.UnitDescriptor) },
                    nameof(PatchMethods.TacticianApplyPrefix), nameof(PatchMethods.TacticianApplyPostfix));
                PatchCavalier(CavalierPatchPolicy.Tactician, typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpController), "Commit", 0x0600285D, Type.EmptyTypes,
                    null, nameof(PatchMethods.TacticianCommitPostfix));
                // A companion respec copies every loose feature of the old unit into the new one; a temporary share is not one.
                PatchCavalier(CavalierPatchPolicy.Tactician, typeof(Kingmaker.Player), "RespecCompanion", 0x06000DE7, new[] { typeof(UnitEntityData), typeof(Action) },
                    nameof(PatchMethods.TacticianRespecPrefix), nameof(PatchMethods.TacticianRespecPostfix));
                // Another grant that receives a share's existing fact from the native collection owns it from then on.
                PatchCavalier(CavalierPatchPolicy.Tactician, typeof(Kingmaker.UnitLogic.FeatureCollection), "AddFact", 0x06001E3B,
                    new[] { typeof(Kingmaker.Blueprints.Facts.BlueprintFact), typeof(Kingmaker.UnitLogic.Mechanics.MechanicsContext) },
                    null, nameof(PatchMethods.TacticianAddFactPostfix));
                // The native companion sharing (Sacred Huntsmaster Tactics) never passes on a feat its owner has only from a share.
                PatchCavalier(CavalierPatchPolicy.Tactician, typeof(Kingmaker.Designers.Mechanics.Facts.ShareFeaturesWithCompanion), "OnTurnOn", 0x060088DF, Type.EmptyTypes,
                    nameof(PatchMethods.TacticianCompanionSharePrefix), nameof(PatchMethods.TacticianCompanionSharePostfix));
                // Cavalier Sprint 05C: which Shaken is a demoralization, and one answer per strike for a unit with Steal Glory.
                PatchCavalier(null, typeof(Kingmaker.UnitLogic.Mechanics.Actions.Demoralize), "RunAction", 0x060023DF, Type.EmptyTypes,
                    null, nameof(PatchMethods.CavalierDemoralizePostfix));
                PatchCavalier(CavalierPatchPolicy.StealGlory, typeof(UnitCombatEngagementController), "ForceAttackOfOpportunity", 0x06009354, new[] { typeof(UnitEntityData), typeof(UnitEntityData) },
                    nameof(PatchMethods.CavalierForcedOpportunityPrefix));
                // The native list it shows its pairs in.
                CavalierPatchPolicy.Apply(CavalierPatchPolicy.StealGlory, "UnitCombatEngagementController.m_ForceAttackOfOpportunity", () => CavalierOpportunity.Require(typeof(UnitCombatEngagementController)), () => { });
                PatchCavalier(null, typeof(UnitUseAbility), "get_ShouldBeInterrupted", 0x0600271C, Type.EmptyTypes, null,
                    nameof(PatchMethods.CavalierChallengeShouldInterruptPostfix));
                PatchExact(typeof(UnitUseAbility), "Init", 0x06002728, new[] { typeof(UnitEntityData) }, null, nameof(PatchMethods.NativeAbilityInitPostfix));
                PatchExact(typeof(UnitUseAbility), "OnAction", 0x06002737, Type.EmptyTypes, null,
                    nameof(PatchMethods.NativeAbilityActionPostfix), nameof(PatchMethods.NativeAbilityActionTranspiler));
                PatchExact(typeof(UnitEntityView), "OnMovementInterrupted", 0x0600184F, new[] { typeof(UnityEngine.Vector3) },
                    nameof(PatchMethods.NativeMountMovementInterruptedPrefix), nameof(PatchMethods.NativeMountMovementInterruptedPostfix));
                PatchExact(typeof(Kingmaker.UnitLogic.Abilities.AbilityData), "GetVisualDistance", 0x06002B56, Type.EmptyTypes, null, nameof(PatchMethods.ChargeVisualDistancePostfix));
                PatchExact(typeof(Kingmaker.UnitLogic.Abilities.AbilityData), "GetApproachDistance", 0x06002B55, new[] { typeof(UnitEntityData) }, null, nameof(PatchMethods.ChargeApproachDistancePostfix));
                PatchExact(typeof(Kingmaker.TurnBasedMode.PathVisualizer), "UpdateChargePath", 0x06007026, Type.EmptyTypes, null, null, nameof(PatchMethods.ChargeLineTranspiler));
                PatchExact(typeof(Kingmaker.UnitLogic.Abilities.AbilityData), "get_IsSuitableForAutoUse", 0x06002B30,
                    Type.EmptyTypes, null, nameof(PatchMethods.RelationshipControlAutoUsePostfix));
                PatchExact(typeof(Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility), "OnClick", 0x06002F5D,
                    Type.EmptyTypes, nameof(PatchMethods.PublicSlotClickPrefix), nameof(PatchMethods.PublicSlotClickPostfix));
                // The Charge slot's click runs native's own availability on the mounted shell; native's surprise-round
                // exemption names the stock charge component only.
                PatchExact(typeof(Kingmaker.UI.UnitSettings.MechanicActionBarSlot), "CanUseByActionType", 0x06002F3C,
                    new[] { typeof(bool), typeof(UnitCommand.CommandType) }, null, nameof(PatchMethods.SurpriseChargeSlotPostfix));
                // Toolbar persistence (observation only): native CleanupBadSlots replaces every slot whose ability fact is gone
                // or inactive (empty, or rebound to a live fact of the same blueprint); its bracket tells KMC which public
                // slots native emptied, so that emptying is never read as the player's removal.
                // Its SetSlot call sites are redirected to record each write as it completes, so a cleanup that throws is
                // settled from what it actually wrote (MountedToolbarLifecycle.RecordNativeSlotWrite).
                PatchExact(typeof(Kingmaker.UI.UnitSettings.UnitUISettings), "CleanupBadSlots", NativeCleanupBadSlotsToken,
                    Type.EmptyTypes, nameof(PatchMethods.BadSlotCleanupPrefix), nameof(PatchMethods.BadSlotCleanupPostfix),
                    nameof(PatchMethods.BadSlotCleanupWritesTranspiler));
                // Before any write reaches a bar (a player's edit, a cleanup write), a companion retirement made while that bar
                // was never read is pinned to what the bar held, so the write itself is never taken for an older binding.
                PatchExact(typeof(Kingmaker.UI.UnitSettings.UnitUISettings), "SetSlot", NativeSetSlotToken,
                    new[] { typeof(Kingmaker.UI.UnitSettings.MechanicActionBarSlot), typeof(int) }, nameof(PatchMethods.SlotWritePrefix));
                // GetSlot replaces a bad slot too (that one slot only).
                PatchExact(typeof(Kingmaker.UI.UnitSettings.UnitUISettings), "GetSlot", NativeGetSlotToken,
                    new[] { typeof(int), typeof(UnitEntityData) }, nameof(PatchMethods.SlotReadPrefix), nameof(PatchMethods.BadSlotCleanupPostfix));
                // Known issues Sprint 7 (U03): the class panel's rows for the shown character's bond.
                PatchExact(typeof(Kingmaker.UI.ServiceWindow.CharacterScreen.CharSComponentClassBlock), "GetUIProgressionLayout", 0x06004A32,
                    Type.EmptyTypes, null, null, nameof(PatchMethods.DivineBondClassRowsTranspiler));
                // KI02B: the same rows on the character screen of the controller interface, and in the tooltip of one class level.
                PatchDisplay(typeof(Kingmaker.UI._ConsoleUI.CharacterInfo.Sections.Progression.CharInfoProgressionClassVM), ".ctor", 0x06006D4D,
                    null, nameof(PatchMethods.DivineBondClassRowsTranspiler));
                PatchDisplay(typeof(Kingmaker.UI.Tooltip.DescriptionTemplatesLevelup), "LevelUpClassFeatures", 0x06003185,
                    new[] { typeof(Kingmaker.UI.Tooltip.DescriptionBricksBox), typeof(Kingmaker.UI.Tooltip.TooltipData) }, nameof(PatchMethods.DivineBondLevelTooltipTranspiler));
                // Known issues Sprint 7 (U02): the selected mark of the exact public slot whose delivery is targeting.
                PatchExact(typeof(Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility), "UpdateSlotInternal", 0x06002F68,
                    new[] { typeof(Kingmaker.UI.ActionBar.ActionBarSlot) }, null, nameof(PatchMethods.PublicSlotSelectionPostfix));
                PatchExact(typeof(SelectionManager), "SelectUnit", 0x060034F0, new[] { typeof(UnitEntityView), typeof(bool), typeof(bool), typeof(bool) }, nameof(PatchMethods.SelectUnitPrefix));
                // alpha.8 playtest (section 4): the turn-based unit cursor shows a routed horse follow-through as an attack.
                PatchExact(typeof(Kingmaker.UI.CursorController), "SetUnitCursor", 0x06002D80, new[] { typeof(bool), typeof(UnitEntityData) },
                    null, nameof(PatchMethods.PartnerAttackCursorPostfix));
                // alpha.8 playtest (section 2): the PC AI toggles read and write a lease-held mounted horse as its rider.
                PatchExact(typeof(Kingmaker.UI.ActionBar.AiSwitchButton), "OnClick", 0x06004546, Type.EmptyTypes, nameof(PatchMethods.AiSwitchClickPrefix));
                PatchExact(typeof(Kingmaker.UI.ActionBar.AiSwitchButton), "InState", 0x06004547, Type.EmptyTypes, nameof(PatchMethods.AiSwitchStatePrefix));
                PatchExact(typeof(Kingmaker.UI.ActionBar.QuickBarButton).GetNestedType("<>c__DisplayClass25_0", BindingFlags.NonPublic), "<InitAIToggle>b__0",
                    0x0600B22A, Type.EmptyTypes, nameof(PatchMethods.QuickBarAiClickPrefix));
                PatchExact(typeof(Kingmaker.UI.ActionBar.QuickBarButton).GetNestedType("<>c__DisplayClass25_0", BindingFlags.NonPublic), "<InitAIToggle>b__1",
                    0x0600B22B, Type.EmptyTypes, nameof(PatchMethods.QuickBarAiStatePrefix));
                PatchExact(typeof(SelectionManager), "MultiSelect", 0x060034F5, new[] { typeof(IEnumerable<UnitEntityView>), typeof(bool) }, nameof(PatchMethods.MultiSelectPrefix));
                PatchExact(typeof(Kingmaker.UI.MapObjectOvertip.InteractiveObjectOvertipController), "OnClick", 0x06003795,
                    Type.EmptyTypes, nameof(PatchMethods.InteractionIconPrefix), null, nameof(PatchMethods.PlayerInputTranspiler));
                PatchExact(typeof(Kingmaker.UI._ConsoleUI.Overtips.EntityOvertipVM), "Interact", 0x0600551A,
                    new[] { typeof(InteractionComponent) }, null, null, nameof(PatchMethods.PlayerInputTranspiler));
                PatchExact(typeof(Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer.InGameInputLayer), "OnInteract", 0x06005D11,
                    Type.EmptyTypes, null, null, nameof(PatchMethods.PlayerInputTranspiler));
                PatchExact(typeof(ClickMapObjectHandler), "TryInteract", 0x060093E5,
                    new[] { typeof(InteractionComponent), typeof(List<UnitEntityData>), typeof(bool) },
                    nameof(PatchMethods.TrapClickScopePrefix), nameof(PatchMethods.TrapClickScopePostfix));
                PatchExact(typeof(UnitCommands), "InterruptMove", 0x060026C2, Type.EmptyTypes, nameof(PatchMethods.InterruptMovePrefix), nameof(PatchMethods.InterruptMovePostfix));
                PatchExact(typeof(Kingmaker.Player), "ReInitPartyCharacters", 0x06000DED,
                    new[] { typeof(List<Kingmaker.EntitySystem.Entities.UnitReference>) },
                    nameof(PatchMethods.PartyReinitPrefix), nameof(PatchMethods.PartyReinitPostfix));
                PatchExact(typeof(SelectionManagerBase), "Stop", 0x060000B9, Type.EmptyTypes, nameof(PatchMethods.StopPrefix), nameof(PatchMethods.StopOrHoldPostfix));
                PatchExact(typeof(SelectionManagerBase), "Hold", 0x060000BA, Type.EmptyTypes, nameof(PatchMethods.HoldPrefix), nameof(PatchMethods.StopOrHoldPostfix));
                PatchExact(typeof(UnitMoveContiniously), "Init", 0x060026F0, new[] { typeof(UnitEntityData) },
                    nameof(PatchMethods.ContinuousMovePrefix), nameof(PatchMethods.ContinuousMovePostfix));
                // The native end of a continuous command clears the override of its executor's current view; a command
                // a pair bound clears only the agent it was bound with.
                PatchExact(typeof(UnitMoveContiniously), "OnEnded", 0x060026F2, new[] { typeof(bool) }, null, null,
                    nameof(PatchMethods.ContinuousMoveEndTranspiler));
                PatchExact(typeof(LoadingProcess), "StartLoadingProcessInternal", 0x06007FC5, null,
                    null, null, nameof(PatchMethods.DeferredSaveStartTranspiler));
                PatchExact(typeof(LoadingProcess), "TickLoading", 0x06007FC2, Type.EmptyTypes,
                    null, null, nameof(PatchMethods.DeferredSaveTickTranspiler));
                PatchExact(typeof(LoadingProcess), "get_IsLoadingInProcess", 0x06007FBC, Type.EmptyTypes,
                    null, nameof(PatchMethods.DeferredSaveLoadingPostfix));
                PatchExact(typeof(LoadingProcess), "StopAll", 0x06007FC3, Type.EmptyTypes,
                    nameof(PatchMethods.AbandonOwnedLoadingPrefix));
                PatchExact(typeof(SaveManager), "PrepareSave", 0x06008025, new[] { typeof(SaveInfo) }, null, nameof(PatchMethods.SavePreparedPostfix));
                PatchExact(typeof(SaveManager).Assembly.GetType("Kingmaker.EntitySystem.Persistence.ZipSaver", true),
                    "SaveJson", 0x06008063, new[] { typeof(string), typeof(string) }, nameof(PatchMethods.NativeSaveHeaderPrefix));
                PatchExact(typeof(UnitEntityData), "PostLoad", 0x0600835E, Type.EmptyTypes, null, nameof(PatchMethods.ActorPostLoadPostfix));
                PatchExact(typeof(UnitEntityData), "JoinCombat", 0x06008355, Type.EmptyTypes,
                    nameof(PatchMethods.RetainedNativeJoinPrefix));
                var join = typeof(UnitEntityData).GetMethod("JoinCombat", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                    null, Type.EmptyTypes, null);
                var joinPrefix = typeof(PatchMethods).GetMethod(nameof(PatchMethods.RetainedNativeJoinPrefix), BindingFlags.NonPublic | BindingFlags.Static);
                var joinPatches = harmony.GetPatchInfo(join);
                if (joinPrefix?.ReturnType != typeof(bool) || joinPatches == null ||
                    joinPatches.Prefixes.Count(p => p.owner == HarmonyId && p.patch == joinPrefix) != 1)
                    throw new InvalidOperationException("Exact retained native JoinCombat bool guard did not install once.");
                PatchExact(typeof(SaveManager), "IsSaveAllowed", 0x06008028, Type.EmptyTypes, null, null, nameof(PatchMethods.CombatSaveAdmissionTranspiler));
                PatchExact(typeof(SaveManager), "SerializeAndSaveThread", 0x0600802A,
                    new[] { typeof(SaveInfo), typeof(SaveCreateDTO), typeof(SaveInfo) },
                    nameof(PatchMethods.SaveWorkerPrefix), null, nameof(PatchMethods.NativeArchiveCommitTranspiler));
                PatchExact(typeof(SaveManager), "SaveRoutine", 0x06008029, new[] { typeof(SaveInfo), typeof(bool) }, nameof(PatchMethods.SavePrefix), nameof(PatchMethods.SavePostfix));
                // Save/load repair: observation only. Game.SaveGame refuses through IsSaveAllowed with a UI warning and no
                // log; this records each request and the refusing term before that native check.
                PatchExact(typeof(Kingmaker.Game), "SaveGame", 0x06000CE4, new[] { typeof(SaveInfo), typeof(Action) },
                    nameof(PatchMethods.SaveRequestObservationPrefix));
                PatchExact(typeof(Kingmaker.Game), "LoadArea", 0x06000CD5,
                    new[] { typeof(Kingmaker.Blueprints.Area.BlueprintArea), typeof(Kingmaker.Blueprints.Area.BlueprintAreaEnterPoint),
                        typeof(AutoSaveMode), typeof(bool), typeof(SaveInfo) }, nameof(PatchMethods.AreaTransitionPrefix));
                PatchExact(typeof(Kingmaker.Game), "OnAreaLoaded", 0x06000CD7, Type.EmptyTypes,
                    null, nameof(PatchMethods.AreaEntitiesReadyPostfix));
                // Travel-encounter repair: UnitCombatJoinController.Tick runs in Default only, after SleepingUnitsController
                // in the same GameMode.Tick, and its TickUnit is the only caller of UnitEntityData.JoinCombat. Its prefix is
                // the one point after a world-map arrival's wake and before any enrolment in the encounter.
                PatchExact(typeof(Kingmaker.Controllers.Combat.UnitCombatJoinController), "Tick", 0x06009360, Type.EmptyTypes,
                    nameof(PatchMethods.CombatJoinTickPrefix));
                // Ratnook door repair: Game.LoadArea(enterPoint, mode) 06000CC9 sends an enter point of the loaded area to
                // Game.Teleport, which never reaches the full LoadArea or OnAreaLoaded. Its dispatch binds the transfer's
                // route; ITeleportHandler.HandlePartyTeleport (MountedLifecycleSubscriber) is that route's placement.
                PatchExact(typeof(Kingmaker.Game), "Teleport", 0x06000CCB, new[] { typeof(Kingmaker.Blueprints.Area.BlueprintAreaEnterPoint) },
                    nameof(PatchMethods.LocalTeleportDispatchPrefix));
                // First World fog repair: the ReloadMechanic action reloads the loaded area's mechanics in place. It raises
                // OnAreaBeginUnloading inside this call and reaches none of the area routes above, so the call itself is the
                // evidence that the unload is a reload (MountedMechanicsReloadPolicy).
                PatchExact(typeof(Kingmaker.Game), "ReloadAreaMechanic", 0x06000CD4, new[] { typeof(bool) },
                    nameof(PatchMethods.MechanicsReloadPrefix), nameof(PatchMethods.MechanicsReloadPostfix));
                // Known issues C04: native ScriptZoneController.Tick (internal) rechecks only units with native motion this
                // tick; a seated rider's carried motion is checked after it.
                PatchExact(typeof(Kingmaker.Game).Assembly.GetType("Kingmaker.Controllers.MapObjects.ScriptZoneController", true), "Tick",
                    0x060092A0, Type.EmptyTypes, null, nameof(PatchMethods.ScriptZoneTickPostfix));
                // Known issues C02: the native scene placement operations, around which a seated rider's own placement is
                // attributed (they write Position directly).
                PatchExact(typeof(Kingmaker.Designers.EventConditionActionSystem.Actions.TranslocateUnit), "RunAction", 0x06008FA2, Type.EmptyTypes,
                    nameof(PatchMethods.TranslocateUnitCapturePrefix), nameof(PatchMethods.TranslocateUnitPostfix));
                PatchExact(typeof(Kingmaker.AreaLogic.Cutscenes.Commands.CommandMoveUnit), "IsFinished", 0x06009E4E,
                    new[] { typeof(Kingmaker.AreaLogic.Cutscenes.CutscenePlayerData) },
                    nameof(PatchMethods.CommandMoveUnitCapturePrefix), nameof(PatchMethods.CommandMoveUnitPostfix));
                PatchExact(typeof(Kingmaker.AreaLogic.Cutscenes.Commands.CommandTeleportParty), "OnRun", 0x06009E90,
                    new[] { typeof(Kingmaker.AreaLogic.Cutscenes.CutscenePlayerData) },
                    nameof(PatchMethods.CommandTeleportPartyCapturePrefix), nameof(PatchMethods.CommandTeleportPartyPostfix));
                PatchExact(typeof(Kingmaker.Game), "LoadGame", 0x06000CE0, new[] { typeof(SaveInfo) }, nameof(PatchMethods.GameLoadAdmissionPrefix));
                PatchExact(typeof(Kingmaker.Game), "LoadGameFromMainMenu", 0x06000CE2, new[] { typeof(SaveInfo) }, nameof(PatchMethods.GameMainMenuLoadAdmissionPrefix));
                PatchExact(typeof(Kingmaker.Game), "LoadGameForSmokeTest", 0x06000CE1, new[] { typeof(SaveInfo) }, nameof(PatchMethods.GameSmokeLoadAdmissionPrefix));
                PatchExact(typeof(SaveManager), "LoadRoutine", 0x0600802C, new[] { typeof(SaveInfo), typeof(bool) }, nameof(PatchMethods.LoadPrefix), nameof(PatchMethods.LoadPostfix));
                PatchExact(typeof(UnitEntityView), "ForcePlaceAboveGround", 0x06001848, Type.EmptyTypes, nameof(PatchMethods.ForcePlaceAboveGroundPrefix));
                // Exploration repair C1: the native camp interaction issues one UnitApproachCamp per party unit, each to
                // its own camp slot. A mounted rider's stock agent is disabled, so its approach never succeeds and the
                // RestGroupCommand waits forever. The party's mounted pairs are suspended with retained intent first.
                PatchExact(typeof(Kingmaker.View.MapObjects.RestInteraction), "OnInteract", 0x06001A7B, new[] { typeof(UnitEntityData) },
                    nameof(PatchMethods.CampInteractionPrefix));
                // Exploration repair P1/P2: an item familiar of a mounted rider follows the physical mover and never
                // adopts the pair's owned attachment anchor (exact installed Kingmaker.Visual.Critters.Familiar).
                PatchExact(typeof(Kingmaker.Visual.Critters.Familiar), "UpdateMovingToMaster", 0x060013BF, Type.EmptyTypes,
                    nameof(PatchMethods.FamiliarFollowPrefix));
                PatchExact(typeof(Kingmaker.Visual.Critters.Familiar), "TeleportToMaster", 0x060013C5, new[] { typeof(bool) },
                    null, nameof(PatchMethods.FamiliarTeleportPostfix));
                PatchUnitClick();
                PatchExact(typeof(UnitMovementAgent), "CanMoveInTurnBased", 0x060018A9, new[] { typeof(float).MakeByRefType() }, nameof(PatchMethods.MountMovementPrefix));
                PatchExact(typeof(UnitMovementAgent), "TickMovement", 0x060018AA, new[] { typeof(float) },
                    nameof(PatchMethods.RangedMovementPrefix), nameof(PatchMethods.RangedMovementPostfix));
                // PR #70 R17-F1/R18-F2 (round 19): the exact carrier's issuance (PathTo 060018A3, the request m_RequestedPath 0400118E) and delivery
                // (OnPathComplete 060018B9), observed for the issuance/delivery record (MountedCarrierPathObserver); observation only.
                if (!MountedCarrierPathObserver.RequestedPathContractHolds(0x0400118E))
                    throw new MissingFieldException(typeof(UnitMovementAgent).FullName, "m_RequestedPath exact token 0400118E (Pathfinding.Path)");
                PatchExact(typeof(UnitMovementAgent), "PathTo", 0x060018A3,
                    new[] { typeof(UnitCommand), typeof(UnityEngine.Vector3), typeof(float), typeof(float), typeof(UnitMovementAgentBase) },
                    nameof(PatchMethods.CarrierPathRequestPrefix), nameof(PatchMethods.CarrierPathRequestPostfix));
                PatchExact(typeof(UnitMovementAgent), "OnPathComplete", 0x060018B9, new[] { typeof(Pathfinding.Path) },
                    null, null, nameof(PatchMethods.CarrierPathCompletionTranspiler));
                PatchExact(typeof(UnitMoveController), "Tick", 0x06009183, Type.EmptyTypes, nameof(PatchMethods.NativeMovementUpdatePrefix));
                PatchExact(typeof(UnitMovementAgent), "CompleteMovement", 0x060018B0, Type.EmptyTypes, nameof(PatchMethods.CompleteMovementPrefix));
                PatchExact(typeof(UnitCommand), "get_IsUnitEnoughClose", 0x06002784, Type.EmptyTypes, null, nameof(PatchMethods.IsUnitEnoughClosePostfix));
                PatchExact(typeof(UnitAttack), "GetApproachRadius", 0x06002685, new[] { typeof(UnitEntityData) }, null, nameof(PatchMethods.AttackRangePostfix));
                PatchExact(typeof(UnitCombatState), "AttackOfOpportunity", 0x060093A1, new[] { typeof(UnitEntityData), typeof(bool) }, nameof(PatchMethods.AttackOfOpportunityPrefix));
                // Mounted ranged provocation (owner report 2026-12-09): native asks only the shooter's own EngagedBy set for the attacks of
                // opportunity a ranged roll provokes, and an enemy that closed on a mounted pair threatens the mount's body, not the rider's
                // saddle point. Three exact call sites are bound (MountedRangedProvocationSeam): the ranged roll handler's one
                // ProvokeAttackOfOpportunity call, the tick's one EngagedBy read and the tick's one Clear of that queue. Native keeps the
                // provocation decision, every eligibility check, the reaction spend and the attack. The other registrations only observe
                // native: the start and the return of its tick, the start and the return of its per-unit engagement refresh (TickUnit), its end of a unit's
                // engagements (UnitCombatState.Clear) and its answer to each request. Unless both methods bind, the helpers do nothing.
                PatchExact(typeof(UnitCombatEngagementController), "OnEventDidTrigger", MountedRangedProvocationSeam.RangedRollHandlerToken,
                    new[] { typeof(RuleAttackRoll) }, null, null, nameof(PatchMethods.RangedRollProvocationTranspiler));
                PatchExact(typeof(UnitCombatEngagementController), "Tick", MountedRangedProvocationSeam.EngagementTickToken, Type.EmptyTypes,
                    nameof(PatchMethods.EngagementTickPrefix), nameof(PatchMethods.EngagementTickPostfix), nameof(PatchMethods.ProvocationTickTranspiler));
                PatchExact(typeof(UnitCombatEngagementController), "TickUnit", MountedRangedProvocationSeam.EngagementRefreshToken,
                    new[] { typeof(UnitEntityData) }, nameof(PatchMethods.EngagementRefreshingPrefix), nameof(PatchMethods.EngagementRefreshedPostfix));
                PatchExact(typeof(UnitCombatState), "Clear", MountedRangedProvocationSeam.EngagementClearToken, Type.EmptyTypes,
                    null, nameof(PatchMethods.EngagementClearedPostfix));
                PatchExact(typeof(UnitCombatState), "AttackOfOpportunity", MountedRangedProvocationSeam.OpportunityAttackToken,
                    new[] { typeof(UnitEntityData), typeof(bool) }, null, nameof(PatchMethods.OpportunityRequestPostfix));
                // Leaving reach when a seated rider is one of the two (owner decision 2026-12-24): native's answer is only ever turned
                // from yes to no (MountedLeavingPolicy); Engage, Disengage and every other condition stay native's.
                PatchExact(typeof(UnitCombatState), "ShouldAttackOnDisengage", 0x060093A2, new[] { typeof(UnitEntityData), typeof(bool) },
                    null, nameof(PatchMethods.LeavingAnswerPostfix));
                if (!MountedRangedProvocationSeam.Bound)
                    logger.Warning("Mounted ranged provocation is not bound; mounted ranged attacks keep the game's unpatched provocation: roll handler " +
                        MountedRangedProvocationSeam.RollSiteStatus + "; engagement tick " + MountedRangedProvocationSeam.TickSitesStatus + ".");
                PatchExact(typeof(UnitCombatCooldownsController), "TickOnUnit", 0x0600934A, new[] { typeof(UnitEntityData) }, nameof(PatchMethods.CombatCooldownPrefix), nameof(PatchMethods.CombatCooldownPostfix));
                PatchExact(typeof(UnitCombatPrepareController), "Tick", 0x0600936F, Type.EmptyTypes, nameof(PatchMethods.CombatPreparePrefix));
                PatchExact(typeof(Kingmaker.Controllers.Projectiles.Projectile), "OnHit", 0x06009270,
                    Type.EmptyTypes, null, nameof(PatchMethods.ProjectileHitPostfix));
                PatchExact(typeof(UnitInteractWithObject), "OnAction", 0x060026DE, Type.EmptyTypes, nameof(PatchMethods.ObjectUsePrefix), nameof(PatchMethods.ObjectUsePostfix));
                PatchExact(typeof(UnitCommand), "Interrupt", 0x060027AC, new[] { typeof(bool) }, nameof(PatchMethods.CommandInterruptPrefix));
                PatchExact(typeof(UnitAnimationManager), "Tick", 0x06001605, Type.EmptyTypes, nameof(PatchMethods.AnimationTickPrefix));
                PatchExact(typeof(AttackHandInfo), "CreateAnimationHandleForAttack", 0x0600265A, new[] { typeof(IEnumerable<AttackHandInfo>) }, null, nameof(PatchMethods.AttackAnimationPostfix));
                if (MountedRiderProfileCatalog.Small.Count != 0 || MountedRiderProfileCatalog.PrivateCalibrationSmall.Count != 0)
                    PatchExact(typeof(Character), "LateUpdate", 0x0600140C, Type.EmptyTypes, null, nameof(PatchMethods.PresentationRigLateUpdatePostfix));
                PatchExact(typeof(IKController), "SetupIkSystem", 0x0600156C, new[] { typeof(Character) }, nameof(PatchMethods.DollRoomIkSetupPrefix));
                PatchExact(typeof(IKController), "SetupFbbik", 0x0600156D, Type.EmptyTypes, nameof(PatchMethods.DollRoomFbbikPrefix), nameof(PatchMethods.DollRoomFbbikPostfix));
                PatchExact(typeof(CombatController), "Tick", 0x06000BD1, Type.EmptyTypes, nameof(PatchMethods.CombatControllerTickPrefix), nameof(PatchMethods.CombatControllerTickPostfix));
                PatchExact(typeof(CombatController), "ChooseNextUnit", 0x06000BD2, Type.EmptyTypes, null, nameof(PatchMethods.ChooseNextUnitPostfix), nameof(PatchMethods.PairedSelectorTranspiler));
                PatchExact(typeof(CombatController), "HandleCombatStart", 0x06000BE2, new[] { typeof(bool) }, nameof(PatchMethods.PairedEncounterPrefix), nameof(PatchMethods.PairedEncounterPostfix));
                PatchExact(typeof(CombatController), "HandleTurnBasedModeStateChanged", 0x06000BF5, new[] { typeof(bool) }, nameof(PatchMethods.ChargeModeBoundaryPrefix), nameof(PatchMethods.ChargeModeBoundaryPostfix));
                PatchExact(typeof(CombatController), "HandlePartyCombatStateChanged", 0x06000BED, new[] { typeof(bool) }, nameof(PatchMethods.ChargeCombatBoundaryPrefix));
                PatchExact(typeof(CombatController), "Disable", 0x06000BEA, Type.EmptyTypes, nameof(PatchMethods.PairedModeExitPrefix));
                PatchExact(typeof(CombatController), "RemoveUnit", 0x06000BE6, new[] { typeof(UnitEntityData) }, nameof(PatchMethods.PairedActorRemovalPrefix));
                PatchExact(typeof(BuffCollection), "Tick", 0x06002A02, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedBuffTimerTranspiler));
                PatchExact(typeof(BuffCollection), "CreateFact", 0x060029F9, null,
                    null, nameof(PatchMethods.ChargeBuffCreatedPostfix));
                PatchExact(typeof(BuffCollection), "AddBuffInternal", 0x060029F7, null,
                    nameof(PatchMethods.ChargeChildAdmissionPrefix), null, nameof(PatchMethods.ChargeChildAcquisitionTranspiler));
                PatchExact(typeof(ItemEnchantmentCollection), "AddEnchantment", 0x060099B8, null,
                    null, null, nameof(PatchMethods.ChargeChildAcquisitionTranspiler));
                PatchExact(typeof(ItemEnchantmentCollection), "CreateFact", 0x060099B7, null,
                    null, nameof(PatchMethods.ChargeEnchantmentCreatedPostfix));
                PatchExact(typeof(FactCollection), "RemoveFact", 0x06009699, new[] { typeof(Fact) }, nameof(PatchMethods.ChargeFactRemovalPrefix));
                PatchExact(typeof(FactCollection), "RemoveFact", 0x06009698, new[] { typeof(BlueprintFact) }, nameof(PatchMethods.ChargeBlueprintRemovalPrefix));
                PatchExact(typeof(Fact), "Activate", 0x06009A50, Type.EmptyTypes, nameof(PatchMethods.ChargeFactLifecyclePrefix));
                PatchExact(typeof(Fact), "Deactivate", 0x06009A52, Type.EmptyTypes, nameof(PatchMethods.ChargeFactLifecyclePrefix));
                PatchExact(typeof(Fact), "Dispose", 0x06009A5A, Type.EmptyTypes, nameof(PatchMethods.ChargeFactLifecyclePrefix));
                PatchExact(typeof(ContextActionRemoveBuff), "RunAction", 0x06002394, Type.EmptyTypes, nameof(PatchMethods.ChargeChildRemovalPrefix));
                PatchExact(typeof(ItemEnchantment), "RespawnFx", 0x060099AB, Type.EmptyTypes,
                    null, null, nameof(PatchMethods.ChargeFxRespawnTranspiler));
                PatchExact(typeof(GameObjectsPool), "Claim", 0x060010BD, null, null, null, nameof(PatchMethods.ChargeFxAcquisitionTranspiler));
                PatchExact(typeof(PooledGameObject), "CreateInstance", 0x06001109, null, null, null, nameof(PatchMethods.ChargeFxAcquisitionTranspiler));
                PatchExact(typeof(SnapControllerBase), "Init", 0x0600111A, Type.EmptyTypes, null, null, nameof(PatchMethods.ChargeFxAcquisitionTranspiler));
                PatchExact(typeof(GameObjectsPool), "Release", 0x060010BE, null, null, nameof(PatchMethods.ChargeFxReleasePostfix), nameof(PatchMethods.ChargeFxRespawnTranspiler));
                PatchExact(typeof(Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment), "DestroyFx", 0x060099AF,
                    Type.EmptyTypes, null, null, nameof(PatchMethods.ChargeFxDestructionTranspiler));
                PatchExact(typeof(Kingmaker.UnitLogic.FactLogic.AddCondition), "OnTurnOn", 0x06002448, Type.EmptyTypes,
                    null, null, nameof(PatchMethods.ChargeConditionTranspiler));
                PatchExact(typeof(Kingmaker.UnitLogic.FactLogic.AddCondition), "OnTurnOff", 0x06002449, Type.EmptyTypes,
                    null, null, nameof(PatchMethods.ChargeConditionTranspiler));
                PatchExact(typeof(Kingmaker.UnitLogic.FactLogic.AddCondition), "OnEntityCreated", 0x0600244A, new[] { typeof(UnitEntityData) },
                    null, null, nameof(PatchMethods.ChargeConditionTranspiler));
                PatchExact(typeof(Kingmaker.UnitLogic.UnitState), "UpdateStatusEffect", 0x06001FBF,
                    new[] { typeof(Kingmaker.UnitLogic.UnitCondition), typeof(Buff) }, nameof(PatchMethods.ChargeConditionMutationPrefix));
                PatchExact(typeof(CombatController), "TickTime", 0x06000BD6, Type.EmptyTypes, nameof(PatchMethods.ChargeTransitionTickPrefix), null, nameof(PatchMethods.PairedReadinessTranspiler));
                PatchExact(typeof(CombatController).GetNestedType("<>c", BindingFlags.NonPublic), "<HandleCombatStart>b__79_2",
                    0x0600A2BE, null, null, null, nameof(PatchMethods.PairedReadinessTranspiler));
                PatchExact(typeof(TurnController), "Prepare", 0x06000C3C, Type.EmptyTypes, nameof(PatchMethods.TurnPreparePrefix), nameof(PatchMethods.TurnPreparePostfix), nameof(PatchMethods.PairedPreparationTranspiler));
                PatchExact(typeof(TurnController), "Tick", 0x06000C34, Type.EmptyTypes, nameof(PatchMethods.PairedTickPrefix), nameof(PatchMethods.PairedTickPostfix), nameof(PatchMethods.PairedActivityTranspiler));
                PatchExact(typeof(TurnController), "UpdateActionPredictions", 0x06000C6E, Type.EmptyTypes, nameof(PatchMethods.PairedInputPredictionPrefix));
                PatchExact(typeof(TurnController), "IgnoreClick", 0x06000C2F, Type.EmptyTypes, nameof(PatchMethods.PairedIgnoreClickPrefix),
                    null, nameof(PatchMethods.PairedIgnoreClickTranspiler));
                PatchExact(typeof(UnitCombatState), "get_IsFullAttackRestrictedBecauseOfMoveAction", 0x06009391,
                    Type.EmptyTypes, null, nameof(PatchMethods.RiderFullAttackRestrictionPostfix), nameof(PatchMethods.PairedFullAttackInputTranspiler));
                PatchExact(typeof(TurnController), "UpdateSmartCursorVariants", 0x06000C2E, new[] { typeof(float?), typeof(bool) },
                    nameof(PatchMethods.RiderCursorPathPrefix), nameof(PatchMethods.RiderCursorPathPostfix));
                PatchExact(typeof(CombatController), "ModifyMovementLimitOn", 0x06000BDF, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedControllerInputTranspiler));
                PatchExact(typeof(CombatController), "ModifyMovementLimitOff", 0x06000BE0, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedControllerInputTranspiler));
                PatchExact(typeof(CombatController), "ChangeCursorAction", 0x06000BE1, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedControllerInputTranspiler));
                PatchExact(typeof(Kingmaker.UI.TurnBasedMode.PredictionPanelPCView), "EnableFiveFoot", 0x06003086,
                    Type.EmptyTypes, null, null, nameof(PatchMethods.PairedControllerInputTranspiler));
                var predictionVm = typeof(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelVM);
                PatchExact(predictionVm, ".ctor", 0x06004F2F, null, null, null, nameof(PatchMethods.PairedVmConstructorTranspiler));
                PatchExact(predictionVm, "get_RemainingTime", 0x06004F29, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedVmReaderTranspiler));
                PatchExact(predictionVm, "get_IsOutOfRange", 0x06004F2A, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedVmReaderTranspiler));
                PatchExact(predictionVm, "get_CanSwitchAction", 0x06004F2B, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedVmReaderTranspiler));
                PatchExact(predictionVm, "get_MovementLimit", 0x06004F2C, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedVmReaderTranspiler));
                PatchExact(predictionVm, "get_IsOverTerrain", 0x06004F2D, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedVmReaderTranspiler));
                PatchExact(predictionVm, "PredictionChanged", 0x06004F31, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedVmReaderTranspiler));
                PatchExact(predictionVm, "<.ctor>b__26_0", 0x06004F33, null, null, null, nameof(PatchMethods.PairedVmReaderTranspiler));
                var pathPreview = typeof(Kingmaker.TurnBasedMode.PathVisualizer);
                PatchExact(pathPreview, "CalculatePathForCommand", 0x06007020, null, null, null, nameof(PatchMethods.PairedPathUnitTranspiler));
                PatchExact(pathPreview, "GetDefaultVisualPathSettings", 0x06007015, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedPathSettingsTranspiler));
                PatchExact(pathPreview, "CurrentPathForUnit", 0x0600700F, null, null, null, nameof(PatchMethods.PairedControllerInputTranspiler));
                PatchExact(pathPreview, "UpdateActionStatesFromPath", 0x06007021, null, null, nameof(PatchMethods.PairedPathStatesPostfix), nameof(PatchMethods.PairedPathStatesTranspiler));
                PatchExact(typeof(Kingmaker.TurnBasedMode.ActionsState), "UpdateMoveDistance", 0x06007009, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedActionsStateOwnerTranspiler));
                // Known issues Sprint 7 (U01): every write of a prediction action's remaining distance (native's
                // UpdateMoveDistance and the path's UpdateActionStatesFromPath) passes through this one native method.
                PatchExact(typeof(Kingmaker.TurnBasedMode.Controllers.CombatAction), "UpdateRemainingDistance", 0x0600704F,
                    new[] { typeof(float?), typeof(bool) }, nameof(PatchMethods.PairedMoveDistancePrefix));
                // Movement-facing prediction slots: the mount's actions during a rider-selected ground preview.
                PatchExact(typeof(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelMoveActionVM), "get_CombatAction", 0x06004E0B, Type.EmptyTypes, null, nameof(PatchMethods.PairedSlotActionPostfix));
                PatchExact(typeof(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelFiveFeetActionVM), "get_CombatAction", 0x06004DE4, Type.EmptyTypes, null, nameof(PatchMethods.PairedSlotActionPostfix));
                PatchExact(typeof(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelStandardActionVM), "get_CombatAction", 0x06004E0F, Type.EmptyTypes, null, nameof(PatchMethods.PairedSlotActionPostfix));
                var fullRoundSlot = typeof(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelFullRoundActionVM);
                PatchExact(fullRoundSlot, "get_CombatAction", 0x06004E00, Type.EmptyTypes, null, nameof(PatchMethods.PairedSlotActionPostfix));
                PatchExact(fullRoundSlot, "UpdateStates", 0x06004E04, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedFullRoundStatesTranspiler));
                PatchExact(fullRoundSlot, "UpdateDistance", 0x06004E08, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedFullRoundDistanceTranspiler));
                PatchExact(fullRoundSlot, "GetActivityText", 0x06004E07, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedFullRoundTextTranspiler));
                PatchExact(typeof(ClickGroundHandler), "OnClick", 0x060093D5, null, null, null, nameof(PatchMethods.PairedPathUnitTranspiler));
                // Known issues sprint 3 (M03): the same method also reads the group speed limit from the physical movers.
                // Continuation (M05): and its one stick-driven test of the current unit reads the pair's physical mover.
                PatchExact(typeof(ClickGroundHandler), "MoveSelectedUnitsToPoint", 0x060093DB, null, null, null, nameof(PatchMethods.GroundOrderTranspiler));
                PatchExact(typeof(Kingmaker.UI.ClickPointerManager), "Update", 0x06002D64, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedPrimaryMarkerTranspiler));
                PatchExact(typeof(TurnController), "ContinueWaiting", 0x06000C3E, Type.EmptyTypes, null, nameof(PatchMethods.PairedWaitingPostfix));
                PatchExact(typeof(TurnController), "CanDelay", 0x06000C49, Type.EmptyTypes, null, nameof(PatchMethods.PairedCanDelayPostfix));
                PatchExact(typeof(TurnController), "DelayInitiaive", 0x06000C61, new[] { typeof(UnitEntityData) }, nameof(PatchMethods.PairedDelayPrefix));
                PatchExact(typeof(TurnController), "ForceToEnd", 0x06000C47, new[] { typeof(bool) }, nameof(PatchMethods.PairedForfeitPrefix), null, nameof(PatchMethods.PairedForfeitDebtTranspiler));
                PatchExact(typeof(TurnController), "End", 0x06000C46, Type.EmptyTypes, null, nameof(PatchMethods.PairedEndPostfix), nameof(PatchMethods.PairedEndDebtTranspiler));
                PatchExact(typeof(UnitDoNothing), "OnTick", 0x060026C9, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedConditionActionTranspiler));
                PatchExact(typeof(UnitSelfHarm), "OnAction", 0x0600270C, Type.EmptyTypes, null, null, nameof(PatchMethods.PairedConditionActionTranspiler));
                PatchExact(typeof(UnitProneController), "Tick", 0x0600918C, new[] { typeof(UnitEntityData) }, null, null, nameof(PatchMethods.PairedProneTranspiler));
                PatchExact(typeof(TurnController), "TickMovement", 0x06000C37,
                    new[] { typeof(float).MakeByRefType(), typeof(bool) }, null, nameof(PatchMethods.NativeMovementTickPostfix));
                PatchExact(typeof(TurnController), "HandleUnitCommandDidEnd", 0x06000C5E,
                    new[] { typeof(UnitCommand) }, null, nameof(PatchMethods.NativeMovementCommandEndPostfix));
                PatchExact(typeof(UnitActionController), "UpdateCooldowns", 0x06009120,
                    new[] { typeof(UnitCommand) }, null, nameof(PatchMethods.NativeActionCostPostfix));
                PatchExact(typeof(TurnController), "ContinueActing", 0x06000C3D, Type.EmptyTypes, null, nameof(PatchMethods.ContinueActingPostfix));
                PatchExact(typeof(CombatController), "HandleUnitRollsInitiative", 0x06000BEE, new[] { typeof(RuleInitiativeRoll) }, nameof(PatchMethods.InitiativePrefix));
                PatchExact(typeof(CombatController), "get_SortedUnits", 0x06000BC7, Type.EmptyTypes, null, nameof(PatchMethods.SortedUnitsPostfix));
                var trackerType = typeof(UnitEntityData).Assembly.GetType(
                    "Kingmaker.UI._ConsoleUI.TurnBasedMode.InitiativeTrackerVM",
                    true);
                PatchExact(trackerType, "UpdateUnits", 0x06004F0E, Type.EmptyTypes, nameof(PatchMethods.TrackerUpdatePrefix), nameof(PatchMethods.TrackerUpdatePostfix));
                // Known issues Sprint 7 (U04): the folded mount's hover and the rider's mounted badge.
                // Review of 292cd23c (R1): the tracker's IUnitDirectHoverUIHandler, which the world hover of a unit view raises
                // (false to the old view, then true to the new); KMC's owned redirect is released before native's pass.
                PatchExact(trackerType, "HandleHoverChange", 0x06004F16, new[] { typeof(UnitEntityView), typeof(bool) },
                    nameof(PatchMethods.FoldedMountHoverPrefix), nameof(PatchMethods.FoldedMountHoverPostfix));
                // (R2): the portrait's per-frame refresh (CharacterBase.Update calls UpdateCrippled for every bound portrait
                // outside loading; HealthUpdate runs only on a hit-point change) and its bind or rebind to a unit.
                PatchExact(typeof(Kingmaker.UI.Group.GroupCharacterPortraitController), "UpdateCrippled", 0x06003F02, Type.EmptyTypes, null, nameof(PatchMethods.MountedBadgePostfix));
                PatchExact(typeof(Kingmaker.UI.Group.GroupCharacterPortraitController), "Initialize", 0x06003EF6, new[] { typeof(UnitEntityData) }, null, nameof(PatchMethods.MountedBadgePostfix));
                PatchExact(typeof(UnitActionController), "TickCommandTurnBased", 0x0600911D, new[] { typeof(UnitCommand) }, null, nameof(PatchMethods.TickCommandTurnBasedPostfix), nameof(PatchMethods.PairedEligibilityTranspiler));
                CavalierPatchPolicy.Settle();
                logger.Info("Installed exact-token Harmony12 active-pair guards, unified-turn adapters, and bounded probes.");
                StartOptionalIntegrations(logger);
            }
            catch
            {
                try
                {
                    StopOptionalIntegrations(false);
                    harmony.UnpatchAll(HarmonyId);
                }
                finally
                {
                    PatchBridge.Service = null;
                    PatchBridge.PlayerAction = null;
                    PatchBridge.Combat = null;
                    PatchBridge.ChargeSafety = null;
                    PatchBridge.UnifiedTurn = null;
                    PatchBridge.NativeControls = null;
                    PatchBridge.Persistence = null;
                    PatchBridge.Animation = null;
                    PatchBridge.DollRoomIk = null;
                    PatchBridge.SaveAuthorization = null;
                    PatchBridge.LifecycleLedger = null;
                    PatchBridge.Logger = null;
                    PatchBridge.Defense = null;
            PatchBridge.HorseCompanion = null;
            PatchBridge.Presentation = null;
            PatchBridge.RangedProvocation = null;
            DivineMountCallLogic.IsMountedPairMember = null;
            DivineMountSmiteLogic.IsMountedMount = null;
            DivineMountSmiteLogic.ReportLateRefusal = null;
                }
                throw;
            }
        }

        public void Dispose()
        {
            if (disposed) { return; }
            if (!PatchMethods.GuardNativeBoundary(NativeLifecycleBoundary.ModDisable, CleanupTrigger.ModDisabled, "patch-disposal"))
            {
                throw new InvalidOperationException("Harmony guards cannot be removed while mounted cleanup residue remains.");
            }
            // The optional integrations go first: a removal Harmony refuses throws here, before anything else is released, so the unload
            // is not reported done while their patches remain, and a later Dispose tries again.
            StopOptionalIntegrations(true);
            harmony.UnpatchAll(HarmonyId);
            MountedLeavingAdapter.Forget();
            PatchBridge.Service = null;
            PatchBridge.PlayerAction = null;
            PatchBridge.Combat = null;
            PatchBridge.ChargeSafety = null;
            PatchBridge.UnifiedTurn = null;
            PatchBridge.NativeControls = null;
                    PatchBridge.Persistence = null;
            PatchBridge.Animation = null;
            PatchBridge.DollRoomIk = null;
            PatchBridge.SaveAuthorization = null;
            PatchBridge.LifecycleLedger = null;
            PatchBridge.Logger = null;
            PatchBridge.Defense = null;
            PatchBridge.Presentation = null;
            PatchBridge.RangedProvocation?.Reset();
            PatchBridge.RangedProvocation = null;
            disposed = true;
        }

        // Optional integrations (owner report 2026-12-11, Wolf Lair; docs/PROPER-FLANKING-COVER-COMPATIBILITY.md): the diagnostic
        // build's reaction trace and the Proper Flanking 2 cover compatibility. Each has its own Harmony owner and is started only
        // after every core patch is in place; a failure is logged and leaves the core patches, and the game, as they are.
        internal const string ReactionTraceHarmonyId = MountedReactionTrace.ProductHarmonyId;
        internal const string CoverCompatibilityHarmonyId = ProperFlankingCoverCompatibility.ProductHarmonyId;
        private ProperFlankingCoverCompatibility coverCompatibility;

        internal ProperFlankingCoverCompatibility CoverCompatibility => coverCompatibility;

        // The build flag, read through a method so that a release (the flag false) does not make the trace's start unreachable code.
        private static bool TraceBuild() => BuildIdentity.RangedProvocationTrace;

        private void StartOptionalIntegrations(IModLogger logger)
        {
            if (TraceBuild())
            {
                MountedReactionTrace trace = null;
                try
                {
                    trace = new MountedReactionTrace(PatchBridge.PairRole, PatchBridge.PartnerOf, message => logger.Info(message),
                        () => UnityEngine.Time.frameCount, CombatController.IsInTurnBasedCombat, () => MountedRangedProvocationSeam.RollSiteStatus == "bound", ReactionTraceHarmonyId);
                    trace.Install();
                    PatchBridge.ReactionTrace = trace;
                }
                catch (Exception error)
                {
                    // A trace whose removal Harmony refused is kept, so the unload removes it (and refuses until it can).
                    try { trace?.Dispose(); PatchBridge.ReactionTrace = null; }
                    catch (Exception) { PatchBridge.ReactionTrace = trace; }
                    logger.Exception("Mounted reaction trace not installed (gameplay is unchanged)", error);
                }
            }
            try
            {
                coverCompatibility = new ProperFlankingCoverCompatibility(PatchBridge.SameActivePair, message => logger.Info(message),
                    message => logger.Warning(message), PatchBridge.ReactionTrace, CoverCompatibilityHarmonyId);
                coverCompatibility.Start();
            }
            catch (Exception error)
            {
                // An instance whose removal Harmony refused is kept, so the unload removes it (and refuses until it can).
                try { coverCompatibility?.Dispose(); coverCompatibility = null; }
                catch (Exception) { }
                logger.Exception("Proper Flanking 2 compatibility not started (Proper Flanking keeps its own cover rules; Mounted Combat is otherwise unaffected)", error);
            }
        }

        // Once a frame: binds Proper Flanking 2 when it loaded after this mod.
        internal void PollOptionalIntegrations()
        {
            if (disposed) return;
            try
            {
                coverCompatibility?.Poll();
            }
            catch (Exception error)
            {
                PatchBridge.Logger?.Exception("Proper Flanking 2 compatibility poll", error);
            }
        }

        // Each is let go only once its patches are removed; a failure is thrown when the caller must not go on (Dispose), and the
        // instance is kept for the next attempt.
        private void StopOptionalIntegrations(bool throwOnFailure)
        {
            Exception failure = null;
            try { coverCompatibility?.Dispose(); coverCompatibility = null; }
            catch (Exception error) { failure = error; }
            try { PatchBridge.ReactionTrace?.Dispose(); PatchBridge.ReactionTrace = null; }
            catch (Exception error) { failure = failure ?? error; }
            if (failure != null && throwOnFailure)
                throw new InvalidOperationException("The optional integrations' Harmony patches could not be removed; nothing else was released.", failure);
        }

        // PR #70 R4-F2 (round 5): the admission-aware direct input's scoped dispatch (the same bracket as native PointerController.Tick).
        // PR #70 R5-F2 (round 6): the scope is bound to the target its handler will receive and to the turn it was opened in, so an override
        // proven for the highlighted/predicted hostile can only reach a handler call on that same hostile in that same turn.
        internal static void BeginScopedInputDispatch(UnitEntityData target, object turn)
        {
            PatchMethods.PointerTickPrefix();
            PatchMethods.BindScopedDispatchTarget(target, turn);
        }
        internal static void EndScopedInputDispatch() => PatchMethods.PointerTickPostfix();

        // Known issues M04 closeout (review of b1a88b4e, R1): only the cannot-attack approach's own submission is guarded.
        // Its own method so the composition regression (Test-GunslingerClickComposition.ps1) runs this exact registration.
        private void PatchUnitClick() =>
            PatchExact(typeof(ClickUnitHandler), "OnClick", 0x060093ED, new[] { typeof(UnityEngine.GameObject), typeof(UnityEngine.Vector3), typeof(int), typeof(bool), typeof(bool) }, nameof(PatchMethods.UnitClickPrefix),
                null, nameof(PatchMethods.CannotAttackApproachTranspiler));

        // How production hands a prefix or a postfix to Harmony: TickUnit's two observers with the seam's priorities (the prefix
        // after other mods' prefixes, the postfix before their postfixes), every other patch method with Harmony's default. The
        // native contract script registers through this method too, so what it checks is what production registers.
        internal static HarmonyMethod Registration(MethodInfo method)
        {
            if (method == null)
            {
                return null;
            }
            var registration = new HarmonyMethod(method);
            if (method.DeclaringType == typeof(PatchMethods) && method.Name == nameof(PatchMethods.EngagementRefreshingPrefix))
            {
                registration.prioritiy = MountedRangedProvocationSeam.EngagementRefreshPrefixPriority;
            }
            else if (method.DeclaringType == typeof(PatchMethods) && method.Name == nameof(PatchMethods.EngagementRefreshedPostfix))
            {
                registration.prioritiy = MountedRangedProvocationSeam.EngagementRefreshPostfixPriority;
            }
            return registration;
        }

        // A patch only the Cavalier needs (CavalierPatchPolicy).
        private void PatchCavalier(string group, Type type, string name, int expectedToken, Type[] parameters, string prefixName, string postfixName = null, string transpilerName = null) =>
            CavalierPatchPolicy.Apply(group, type.Name + "." + name, () => PatchExact(type, name, expectedToken, parameters, prefixName, postfixName, transpilerName), () =>
            {
                foreach (var hook in new[] { prefixName, postfixName, transpilerName }.Where(given => given != null))
                    harmony.Unpatch(FindExact(type, name, expectedToken, parameters), typeof(PatchMethods).GetMethod(hook, BindingFlags.Static | BindingFlags.NonPublic));
            });

        private static MethodBase FindExact(Type type, string name, int expectedToken, Type[] parameters)
        {
            MethodBase original;
            if (name == ".ctor")
            {
                original = Array.Find(type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance),
                    constructor => constructor.MetadataToken == expectedToken);
            }
            else if (parameters == null)
            {
                var candidates = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
                original = Array.Find(candidates, method => string.Equals(method.Name, name, StringComparison.Ordinal) && method.MetadataToken == expectedToken);
            }
            else
            {
                original = type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static, null, parameters, null);
            }

            if (original == null || original.MetadataToken != expectedToken)
            {
                throw new MissingMethodException(type.FullName, name + " exact token " + expectedToken.ToString("X8"));
            }
            return original;
        }

        private void PatchExact(Type type, string name, int expectedToken, Type[] parameters, string prefixName, string postfixName = null, string transpilerName = null)
        {
            var original = FindExact(type, name, expectedToken, parameters);
            var prefix = prefixName == null ? null : typeof(PatchMethods).GetMethod(prefixName, BindingFlags.Static | BindingFlags.NonPublic);
            var postfix = postfixName == null ? null : typeof(PatchMethods).GetMethod(postfixName, BindingFlags.Static | BindingFlags.NonPublic);
            var transpiler = transpilerName == null ? null : typeof(PatchMethods).GetMethod(transpilerName, BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                harmony.Patch(
                    original,
                    Registration(prefix),
                    Registration(postfix),
                    transpiler == null ? null : new HarmonyMethod(transpiler));
            }
            catch (Exception error)
            {
                var cause = error;
                while (cause is TargetInvocationException && cause.InnerException != null) cause = cause.InnerException;
                throw new InvalidOperationException("Harmony could not patch " + type.FullName + "." + name + " (token " + expectedToken.ToString("X8") +
                    ", " + HarmonyId + " prefix " + (prefixName ?? "none") + ", postfix " + (postfixName ?? "none") + ", transpiler " + (transpilerName ?? "none") +
                    "): " + cause.Message + " Patches already on the method: " +
                    DescribePatches(original) + ".", error);
            }
        }

        // Only what is written on a screen: if native or another mod is not as expected there, that screen keeps native's text and nothing else is lost.
        private void PatchDisplay(Type type, string name, int expectedToken, Type[] parameters, string transpilerName)
        {
            try { PatchExact(type, name, expectedToken, parameters, null, null, transpilerName); }
            catch (Exception error) { PatchBridge.Logger?.Exception("Display kept as the game draws it: " + type.Name + "." + name, error); }
        }

        // Diagnostic only: the owners Harmony already records on the method (the failed patch is not recorded) and, for
        // transpilers, their order inputs, so a structural mismatch names the other mods that changed the method first.
        private string DescribePatches(MethodBase original)
        {
            try
            {
                var info = harmony.GetPatchInfo(original);
                if (info == null || info.Owners.Count == 0) return "none";
                return "owners " + string.Join(", ", info.Owners.ToArray()) + "; transpilers " + (info.Transpilers.Count == 0 ? "none" :
                    string.Join(", ", info.Transpilers.Select(patch => patch.owner + " " + patch.patch?.DeclaringType?.FullName + "." + patch.patch?.Name +
                        " (priority " + patch.priority + ", index " + patch.index + ")").ToArray()));
            }
            catch (Exception error) { return "unavailable (" + error.GetType().Name + ")"; }
        }

        internal static bool ObservesReactionVeto(MountedReactionTrace trace) =>
            trace != null && ReferenceEquals(PatchBridge.ReactionTrace, trace);

        internal static void ReportFailedSave(Exception exception, object operation) =>
            PatchBridge.Persistence?.ReportFailedSave(exception, operation);

        // Observation for the unload-refusal probe: the bridged services are
        // still installed. This only ever turns false once Dispose has run.
        internal static bool BridgeInstalled =>
            PatchBridge.Persistence != null && PatchBridge.NativeControls != null && PatchBridge.Service != null;

        // The mount this exact unit rides now, from the pair that owns it; null on foot, for a mount and while a pair is being made or ended.
        internal static UnitEntityData MountOf(UnitEntityData rider)
        {
            var pair = PatchBridge.Owner(rider);
            return pair != null && pair.State == RelationshipState.Mounted && ReferenceEquals(pair.Rider, rider) ? pair.Mount : null;
        }

        // The unit that rides this exact mount now, or null.
        internal static UnitEntityData RiderOf(UnitEntityData mount)
        {
            var pair = PatchBridge.Owner(mount);
            return pair != null && pair.State == RelationshipState.Mounted && ReferenceEquals(pair.Mount, mount) ? pair.Rider : null;
        }

        // The riders of the pairs that are mounted now, added to the caller's list.
        internal static void CollectMountedRiders(List<UnitEntityData> into) => PatchBridge.CollectMountedRiders(into);

        // Whether this mount is taking its pair's five-foot step, as the mounted guard on AttackOfOpportunity decides it for the mount.
        internal static bool StepsWithoutProvoking(UnitEntityData mount) => PatchBridge.UnifiedTurn?.StepsWithoutProvoking(mount) == true;

        // Whether a push is moving this unit that native lets nobody answer (UnitCombatState.AttackOfOpportunity 060093A1).
        internal static bool PushedWithoutProvoking(UnitEntityData unit)
        {
            var push = unit.Get<Kingmaker.UnitLogic.Parts.UnitPartForceMove>();
            return push != null && !push.ProvokeAttackOfOpportunity;
        }

        // Whether this mod's own gates on UnitCommands.Run would let a reaction of this unit through now (UnitCommandRunPrefix and
        // ChargeAdmissionPrefix); asked before native is, and without side effects.
        internal static bool AdmitsReaction(UnitEntityData actor) =>
            !PointerController.SimulatingClick && PatchBridge.Persistence?.CombatRestorationPending != true && PatchBridge.Persistence?.ActiveSaveWorkerRunning != true &&
            PatchBridge.CombatFor(actor.Commands)?.AdmitsReaction(actor.Commands) != false;

        // A native loading process that failed and is not an owned save being
        // retired. Observation only: the exception is rethrown unchanged.
        internal static void ReportFailedNativeLoading(Exception exception) =>
            PatchBridge.Persistence?.ObserveNativeLoadFailure(exception);

        private static class PatchBridge
        {
            internal static MountedChargeSafetyService ChargeSafety;
            internal static GameMountedRelationshipService Service;
            internal static MountedPlayerActionController PlayerAction;
            internal static MountedCombatController Combat;
            internal static UnifiedMountedTurnCoordinator UnifiedTurn;
            internal static NativeMountedControlService NativeControls;
            internal static MountedPersistenceService Persistence;
            internal static MountedAnimationAdapter Animation;
            internal static MountedDollRoomIkAdapter DollRoomIk;
            internal static RuntimeSaveAuthorization SaveAuthorization;
            internal static NativeLifecycleDeliveryLedger LifecycleLedger;
            internal static IModLogger Logger;
            internal static MountedWorldService World => Service?.World;
            internal static GameMountedRelationshipService Owner(UnitEntityData actor) =>
                World != null ? World.ForActor(actor)?.Relationship : Service?.ResolveActorOwner(actor);
            internal static GameMountedRelationshipService Owner(UnitCommands commands) =>
                World != null ? World.ForCommands(commands)?.Relationship : Service;
            internal static MountedCombatController CombatFor(UnitEntityData actor) => Owner(actor)?.CombatOwner;
            internal static MountedCombatController CombatFor(UnitCommands commands) => Owner(commands)?.CombatOwner;
            internal static MountedPairServices[] Pairs => World?.Pairs;
            internal static MountedCombatDefenseService Defense;
            internal static HorseCompanionBlueprintService HorseCompanion;
            internal static MountedPairPresentation Presentation;
            internal static MountedRangedProvocationBridge RangedProvocation;
            // The diagnostic build's reaction trace (null in a release).
            internal static MountedReactionTrace ReactionTrace;
            // Proper Flanking 2 compatibility: whether two distinct units are the rider and the mount of one current mounted pair (the
            // relationship that owns the first, mounted, holds both as its exact active pair units).
            internal static bool SameActivePair(UnitEntityData first, UnitEntityData second)
            {
                if (first == null || second == null || ReferenceEquals(first, second)) return false;
                var owner = Owner(first);
                return owner != null && owner.State == RelationshipState.Mounted && owner.IsExactActivePairUnit(first) && owner.IsExactActivePairUnit(second);
            }
            // The trace's reading of a unit: "rider" or "mount" of a current mounted pair, otherwise null; and the other member.
            internal static string PairRole(UnitEntityData unit)
            {
                var pair = ProvocationPairOf(unit);
                if (!pair.Mounted || unit == null) return null;
                return ReferenceEquals(pair.Rider, unit) ? "rider" : ReferenceEquals(pair.Mount, unit) ? "mount" : null;
            }
            internal static UnitEntityData PartnerOf(UnitEntityData unit)
            {
                var pair = ProvocationPairOf(unit);
                if (!pair.Mounted || unit == null) return null;
                return ReferenceEquals(pair.Rider, unit) ? pair.Mount : ReferenceEquals(pair.Mount, unit) ? pair.Rider : null;
            }
            // The pair facts of the relationship that owns this actor (none: default, which never applies).
            internal static MountedProvocationPair ProvocationPairOf(UnitEntityData unit)
            {
                var owner = Owner(unit);
                return owner == null ? default(MountedProvocationPair) : new MountedProvocationPair
                {
                    Mounted = owner.State == RelationshipState.Mounted, Rider = owner.Rider, Mount = owner.Mount, Owner = owner.PairOwner,
                    Generation = owner.MountedPairGeneration, RiderSeated = owner.Runtime?.MovementAgent != null && owner.Runtime.MovementAgent.RiderOnSaddle()
                };
            }
            // The riders of the pairs that are mounted now, added to the caller's list (read once at the start of each native
            // engagement tick). The roster is read in place.
            internal static void CollectMountedRiders(List<UnitEntityData> into)
            {
                var world = World;
                if (world == null)
                {
                    var single = Service;
                    if (single != null && single.State == RelationshipState.Mounted && single.Rider != null) into.Add(single.Rider);
                    return;
                }
                for (var index = 0; index < world.PairCount; index++)
                {
                    var relationship = world.PairAt(index)?.Relationship;
                    if (relationship != null && relationship.State == RelationshipState.Mounted && relationship.Rider != null) into.Add(relationship.Rider);
                }
            }
        }
        private static class PatchMethods
        {
            internal static bool FeatRowPreviewRebindPrefix(Kingmaker.Assets.UI.LevelUp.CharBuildSelectorItem __instance,
                Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState featureSelection,
                Kingmaker.Blueprints.Classes.Selection.IFeatureSelectionItem feature,
                Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer selector, UnityEngine.Events.UnityAction action)
            {
                return !MountedFeatSelectorRefreshService.RebindEqualPreviewRow(PatchBridge.HorseCompanion,
                    __instance, featureSelection, feature, selector, action);
            }
            internal static void FeatSelectorRefreshPrefix(Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer __instance,
                Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState selectionState, ref bool refreshSort, out bool __state)
            {
                __state = MountedFeatSelectorRefreshService.BeforeRefresh(PatchBridge.HorseCompanion, __instance, selectionState, ref refreshSort);
            }

            internal static void CharacterSheetNamePostfix(Kingmaker.UI.ServiceWindow.CharacterScreen.CharacterScreenController __instance)
            {
                CompanionNameService.Current?.Sheet.Refresh(__instance);
            }

            // Each prefix hands its own operation (or null) to its own postfix through Harmony's per-invocation __state, so a
            // postfix completes only its own invocation; a native method that throws runs no postfix, and the lifecycle settles
            // its operation at the next entry.
            internal static void BadSlotCleanupPrefix(Kingmaker.UI.UnitSettings.UnitUISettings __instance, out object __state) =>
                __state = PatchBridge.NativeControls?.BeginNativeBadSlotCleanup(__instance);

            // GetSlot(int index, UnitEntityData unit): only that slot belongs to the operation; native's own unit argument
            // identifies the bar's owner (parameter names pinned in Test-AssemblyContracts.ps1).
            internal static void SlotReadPrefix(Kingmaker.UI.UnitSettings.UnitUISettings __instance, int index, UnitEntityData unit, out object __state) =>
                __state = PatchBridge.NativeControls?.BeginNativeBadSlotCleanup(__instance, index, unit);

            internal static void BadSlotCleanupPostfix(object __state) =>
                PatchBridge.NativeControls?.EndNativeBadSlotCleanup(__state);

            // Observation only, before the native write; it never throws, so the write always happens.
            internal static void SlotWritePrefix(Kingmaker.UI.UnitSettings.UnitUISettings __instance)
            {
                try { PatchBridge.NativeControls?.BeforeNativeSlotWrite(__instance); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mount / Dismount toolbar: a native slot write was not observed", error); }
            }

            // CleanupBadSlots's own SetSlot(slot, index) calls become NativeCleanupSetSlot(this, slot, index): the same write
            // (a native exception propagates unchanged), then KMC records it. Exactly the pinned call sites, or patching fails.
            // After the one save the method makes: CavalierFright.From(save, this), which returns the save. Left out, its saves name no list and
            // earn no second die.
            internal static IEnumerable<CodeInstruction> SaveActionsTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original) => CavalierPatchPolicy.Change(instructions, original, SaveActions);
            private static IEnumerable<CodeInstruction> SaveActions(IEnumerable<CodeInstruction> instructions)
            {
                var made = typeof(Kingmaker.RuleSystem.Rules.RuleSavingThrow).GetConstructors().Single();
                var list = instructions.ToList();
                var at = list.FindIndex(instruction => instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, made));
                if (at < 0 || list.FindLastIndex(instruction => instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, made)) != at)
                    throw new InvalidOperationException("It no longer makes exactly one saving throw.");
                list.InsertRange(at + 1, new[] { new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Call, typeof(CavalierFright).GetMethod(nameof(CavalierFright.From), BindingFlags.Static | BindingFlags.NonPublic)) });
                return list;
            }

            // CavalierLiegeRedirect.Make(attacker, target, weapon, penalty, this) in place of the one attack rule the method makes; what the
            // method then does to its target, it does to the creature that attack was made against. Neither hook has "Trigger" in its name or
            // parameters: another mod finds the engine's own trigger in these methods by that word.
            internal static IEnumerable<CodeInstruction> LiegeAttackTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original) => CavalierPatchPolicy.Change(instructions, original, LiegeAttack);
            private static IEnumerable<CodeInstruction> LiegeAttack(IEnumerable<CodeInstruction> instructions)
            {
                var made = typeof(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon).GetConstructors().Single();
                var aimed = typeof(UnitAttack).GetProperty("Target", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).GetGetMethod();
                var list = instructions.ToList();
                var at = list.FindIndex(instruction => instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, made));
                if (at < 0 || list.FindLastIndex(instruction => instruction.opcode == OpCodes.Newobj && Equals(instruction.operand, made)) != at || list[at].labels.Count != 0)
                    throw new InvalidOperationException("It no longer makes exactly one weapon attack.");
                list[at].opcode = OpCodes.Call;
                list[at].operand = typeof(CavalierLiegeRedirect).GetMethod(nameof(CavalierLiegeRedirect.Make), BindingFlags.Static | BindingFlags.NonPublic);
                foreach (var later in list.Skip(at).Where(instruction => Equals(instruction.operand, aimed)))
                {
                    later.opcode = OpCodes.Call;
                    later.operand = typeof(CavalierLiegeRedirect).GetMethod(nameof(CavalierLiegeRedirect.Struck), BindingFlags.Static | BindingFlags.NonPublic);
                }
                list.Insert(at, new CodeInstruction(OpCodes.Ldarg_0));
                return list;
            }

            // Rending needs both claws on one creature: the first one, which hit, had struck the cavalier.
            internal static void LiegeRendPostfix(UnitAttack __instance, ref bool __result)
            {
                if (__result && CavalierLiegeRedirect.Redirected(__instance.LastAttackRule)) __result = false;
            }

            internal static IEnumerable<CodeInstruction> BadSlotCleanupWritesTranspiler(IEnumerable<CodeInstruction> instructions)
            {
                var native = typeof(Kingmaker.UI.UnitSettings.UnitUISettings).GetMethod("SetSlot",
                    new[] { typeof(Kingmaker.UI.UnitSettings.MechanicActionBarSlot), typeof(int) });
                var hook = typeof(PatchMethods).GetMethod(nameof(NativeCleanupSetSlot), BindingFlags.Static | BindingFlags.NonPublic);
                var list = instructions.ToList();
                var replaced = 0;
                foreach (var instruction in list)
                {
                    if (instruction.opcode != OpCodes.Call || !Equals(instruction.operand, native)) continue;
                    instruction.operand = hook;
                    replaced++;
                }
                if (native == null || hook == null || replaced != NativeCleanupSetSlotCalls)
                    throw new InvalidOperationException("UnitUISettings.CleanupBadSlots no longer writes through exactly " +
                        NativeCleanupSetSlotCalls + " SetSlot calls (found " + replaced + ").");
                return list;
            }

            private static void NativeCleanupSetSlot(Kingmaker.UI.UnitSettings.UnitUISettings settings,
                Kingmaker.UI.UnitSettings.MechanicActionBarSlot slot, int index)
            {
                settings.SetSlot(slot, index);
                try { PatchBridge.NativeControls?.RecordNativeCleanupWrite(settings, index); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mount / Dismount toolbar: a native cleanup write was not recorded", error); }
            }

            internal static void CityCompanionRosterPostfix(ref List<UnitEntityData> __result, bool withRemote, bool withPet)
            {
                __result = CityCompanionRosterAdapter.Project(__result, withRemote, withPet,
                    PatchBridge.NativeControls?.IsActive == true, PatchBridge.Logger);
            }

            internal static void FeatSelectorRefreshPostfix(Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer __instance, bool __state)
            {
                MountedFeatSelectorRefreshService.AfterRefresh(__instance, __state);
                MountedFeatSelectorRefreshService.ClearStaleRowSelection(PatchBridge.HorseCompanion, __instance);
            }

            // PAL-01: a class level entry reaches a mount-bonded paladin without the later weapon-bond upgrades.
            internal static void DivineBondLevelEntryFeatures(Kingmaker.UnitLogic.UnitDescriptor unit, ref System.Collections.Generic.IList<Kingmaker.Blueprints.Classes.BlueprintFeatureBase> features)
            {
                if (PatchBridge.HorseCompanion != null) features = PatchBridge.HorseCompanion.FilterLevelEntryFeatures(unit, features);
            }

            // KI02B: native's own levelling of a companion ends with a rest that no time has passed for.
            internal static void ClassLevelsPrefix(Kingmaker.UnitLogic.UnitDescriptor unit, ref int? __state) =>
                __state = PatchBridge.HorseCompanion?.SmiteUsesBeforeLevels(unit);
            internal static void ClassLevelsPostfix(Kingmaker.UnitLogic.UnitDescriptor unit, int? __state) =>
                PatchBridge.HorseCompanion?.KeepSmiteUsesAfterLevels(unit, __state);

            internal static bool MountedDismissAutoMerge(Kingmaker.Player player, UnitEntityData actor) =>
                NativeMountedDismissInventorySafety.AutoMerge(PatchBridge.Service, player, actor);
            internal static IEnumerable<CodeInstruction> MountedDismissInventoryTranspiler(
                IEnumerable<CodeInstruction> instructions, ILGenerator generator) =>
                NativeMountedDismissInventorySafety.Rewrite(instructions, generator,
                    typeof(PatchMethods).GetMethod(nameof(MountedDismissAutoMerge),
                        BindingFlags.Static | BindingFlags.NonPublic));
            internal static void ChargeBuffCreatedPostfix(BuffCollection __instance, Fact __result)
            {
                MountedChargeLease.ObserveChargeBuffCreated(__instance, __result as Buff);
                MountedChargeBuffChildren.Created(__instance, __result);
            }

            internal static void ChargeEnchantmentCreatedPostfix(ItemEnchantmentCollection __instance, Fact __result) =>
                MountedChargeBuffChildren.Created(__instance, __result);
            internal static void ChargeChildAdmissionPrefix(BuffCollection __instance, BlueprintBuff blueprint, MechanicsContext context) =>
                MountedChargeBuffChildren.BeforeAddBuff(__instance, blueprint, context);
            internal static void ChargeFactRemovalPrefix(FactCollection __instance, Fact fact) => MountedChargeBuffChildren.BeforeRemove(__instance, fact);
            internal static void ChargeBlueprintRemovalPrefix(FactCollection __instance, BlueprintFact blueprint) => MountedChargeBuffChildren.BeforeRemoveBlueprint(__instance, blueprint);
            internal static void ChargeFactLifecyclePrefix(Fact __instance) => MountedChargeBuffChildren.BeforeFactLifecycle(__instance);
            internal static bool ChargeChildRemovalPrefix(ContextActionRemoveBuff __instance) => MountedChargeBuffChildren.RemoveAction(__instance);
            internal static IEnumerable<CodeInstruction> ChargeChildAcquisitionTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
                MountedChargeBuffChildren.WrapAddFact(instructions, __originalMethod);
            internal static IEnumerable<CodeInstruction> ChargeFxAcquisitionTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator, MethodBase __originalMethod)
            {
                var output = MountedChargeEnchantmentFx.WrapAcquisition(instructions, __originalMethod);
                return __originalMethod.MetadataToken == 0x0600111A ?
                    MountedChargeEnchantmentFx.WrapRespawn(output, generator, __originalMethod) : output;
            }
            internal static IEnumerable<CodeInstruction> ChargeFxRespawnTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator, MethodBase __originalMethod) =>
                MountedChargeEnchantmentFx.WrapRespawn(instructions, generator, __originalMethod);
            internal static void ChargeFxReleasePostfix(UnityEngine.GameObject instance) => MountedChargeEnchantmentFx.ObserveRelease(instance);
            internal static IEnumerable<CodeInstruction> ChargeFxDestructionTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
                MountedChargeEnchantmentFx.WrapDestruction(instructions, __originalMethod);

            internal static IEnumerable<CodeInstruction> ChargeConditionTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
                MountedChargeConditionObserver.Wrap(instructions, __originalMethod);

            internal static void ChargeConditionMutationPrefix(Kingmaker.UnitLogic.UnitState __instance,
                Kingmaker.UnitLogic.UnitCondition condition, Buff sourceBuff) =>
                MountedChargeConditionObserver.ObserveMutation(__instance, condition, sourceBuff);

            internal static void ChargeTargetPostfix(Kingmaker.UnitLogic.Abilities.AbilityData __instance,
                Kingmaker.Utility.TargetWrapper target, ref bool __result)
            {
                // The installed native-target extension replaces this method in
                // a prefix. Decide only the affected Charge's final result: the
                // mounted rider's ordinary Charge targets what the mounted Charge can.
                var decision = PatchBridge.ChargeSafety?.PublicCanTarget(__instance, target?.Unit);
                if (decision.HasValue) __result = decision.Value;
            }

            internal static void SurpriseChargeSlotPostfix(Kingmaker.UI.UnitSettings.MechanicActionBarSlot __instance,
                bool requiredFullRound, ref bool __result)
            {
                if (!requiredFullRound) return;
                var ability = (__instance as Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility)?.Ability;
                var delivery = ability?.Blueprint?.AssetGuid == NativeMountedControlService.MountedChargeAbilityGuid;
                if (!delivery && !IsMountedChargeSlot(ability)) return;
                var native = __result;
                // Native's own branch reads this same Standard, CurrentTurn's, after CanUseIfTurnBased required that turn to be
                // the slot unit's.
                var turn = Kingmaker.Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                var standardUsable = turn != null && turn.Unit == __instance.Unit && turn.ActionsStates?.Standard?.CanUseAbility == true;
                if (!native) __result = MountedChargeSafetyService.AdmitsSurpriseCharge(ability, __instance.Unit, standardUsable);
                try { PatchBridge.CombatFor(__instance.Unit)?.ObserveChargeSlot(__instance.Unit, delivery, native, standardUsable, __result); }
                catch (Exception exception) { ReportPresentationFault("charge slot record", exception); }
            }

            // The stock Charge that stands for the mounted one.
            private static bool IsMountedChargeSlot(Kingmaker.UnitLogic.Abilities.AbilityData ability) =>
                ability != null && PatchBridge.ChargeSafety?.Route(ability) == MountedChargeRoute.Mounted;

            // Log only, while the slot still holds the ability its click ran: what native answered for that click.
            private static void ObserveChargeSlotClick(Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility slot, bool delivered)
            {
                try
                {
                    var ability = slot.Ability;
                    if (ability?.Blueprint?.AssetGuid != NativeMountedControlService.MountedChargeAbilityGuid && (delivered || !IsMountedChargeSlot(ability))) return;
                    PatchBridge.CombatFor(slot.Unit)?.ObserveChargeSlotClick(slot.Unit, delivered, ability.IsAvailable, slot.IsPossibleActive,
                        ReferenceEquals(Kingmaker.Game.Instance?.SelectedAbilityHandler?.Ability, ability));
                }
                catch (Exception exception) { ReportPresentationFault("charge slot click record", exception); }
            }

            internal static bool ChargeAvailabilityPrefix(Kingmaker.UnitLogic.Abilities.AbilityData __instance, ref bool __result)
            {
                var availability = PatchBridge.ChargeSafety?.PublicAvailability(__instance);
                if (availability == null) return true;
                __result = availability.IsEnabled;
                return false;
            }

            internal static bool ChargeReasonPrefix(Kingmaker.UnitLogic.Abilities.AbilityData __instance, ref string __result)
            {
                var availability = PatchBridge.ChargeSafety?.PublicAvailability(__instance);
                if (availability == null || availability.IsEnabled) return true;
                __result = availability.Reason;
                return false;
            }

            // F2: the public slot runs the delivery identity it stands for right now. The native body runs unchanged on
            // that AbilityData (availability, warning, prediction, target selection or self cast), then the slot gets its
            // public identity back. Harmony 1 has no finalizer; the control service repairs a slot an exception left behind.
            internal static void PublicSlotClickPrefix(Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility __instance,
                out Kingmaker.UnitLogic.Abilities.AbilityData __state)
            {
                __state = null;
                PatchBridge.NativeControls?.BeginPublicSlotClick();
                var delivery = PatchBridge.NativeControls?.ResolvePublicSlotDelivery(__instance,
                    PatchBridge.ChargeSafety?.Route(__instance.Ability) == MountedChargeRoute.Mounted);
                if (delivery == null) return;
                __state = __instance.Ability;
                __instance.Ability = delivery;
            }

            internal static void PublicSlotClickPostfix(Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility __instance,
                Kingmaker.UnitLogic.Abilities.AbilityData __state)
            {
                ObserveChargeSlotClick(__instance, __state != null);
                if (__state == null) return;
                var delivery = __instance.Ability;
                __instance.Ability = __state;
                // Known issues Sprint 7 (U02): the exact slot that handed native selection to its delivery is remembered
                // for drawing only. A presentation failure never reaches the click.
                try { PatchBridge.NativeControls?.RecordPublicSlotTargeting(__instance, __state, delivery); }
                catch (Exception exception) { ReportPresentationFault("public-slot targeting record", exception); }
            }

            // Known issues Sprint 7 (U02): after native draws the slot, the exact public slot whose delivery owns native
            // target selection gets native's own selected mark. Every other slot keeps native's drawing.
            internal static void PublicSlotSelectionPostfix(Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility __instance,
                Kingmaker.UI.ActionBar.ActionBarSlot slot)
            {
                var controls = PatchBridge.NativeControls;
                if (controls == null || slot == null) return;
                try { if (controls.PresentsTargetingSelection(__instance)) NativeMountedControlService.ShowTargetingSelection(__instance, slot); }
                catch (Exception exception) { ReportPresentationFault("public-slot selection mark", exception); }
            }

            // Known issues Sprint 7 (U01): the distance a mount's Move or Standard prediction action is about to show reads
            // zero once forced travel has closed the pair's activation locomotion. Before native stores and announces it.
            internal static void PairedMoveDistancePrefix(Kingmaker.TurnBasedMode.Controllers.CombatAction __instance, ref float? remainingDistance)
            {
                try { PatchBridge.UnifiedTurn?.ProjectUsableMoveDistance(__instance, ref remainingDistance); }
                catch (Exception exception) { ReportPresentationFault("paired move distance", exception); }
            }

            // Known issues Sprint 7 (U03): the class panel's one progression read, replaced by the projected copy.
            internal static Kingmaker.UnitLogic.ProgressionData[] DivineBondClassRows(Kingmaker.UnitLogic.UnitProgressionData progression,
                Kingmaker.Blueprints.Classes.BlueprintCharacterClass characterClass)
            {
                var service = PatchBridge.HorseCompanion;
                return service != null ? service.ProjectClassProgressions(progression, characterClass) : progression.GetClassProgressions(characterClass);
            }

            // Last: another mod's change of the same read comes first, so it finds what it looks for, and ours sees the result.
            [HarmonyPriority(Priority.Last)]
            internal static IEnumerable<CodeInstruction> DivineBondClassRowsTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
            {
                var native = typeof(Kingmaker.UnitLogic.UnitProgressionData).GetMethod("GetClassProgressions",
                    new[] { typeof(Kingmaker.Blueprints.Classes.BlueprintCharacterClass) });
                var list = instructions.ToList();
                var at = OneDisplayRead(list, OpCodes.Callvirt, native, original);
                if (at < 0) return list;
                list[at].opcode = OpCodes.Call;
                list[at].operand = typeof(PatchMethods).GetMethod(nameof(DivineBondClassRows), BindingFlags.Static | BindingFlags.NonPublic);
                return list;
            }

            // Harmony builds a method again whenever another mod patches it later, and runs our change again with it. Where the one read that we
            // replace is then not there exactly once, the code stays as we got it: that mod gets its patch, the screen shows the game's own rows,
            // and the log says so once. If a later build of the method has the read again, it is replaced again.
            private static readonly HashSet<string> DisplaysLeft = new HashSet<string>();

            private static int OneDisplayRead(List<CodeInstruction> code, OpCode opcode, object member, MethodBase original)
            {
                var found = member == null ? 0 : code.Count(instruction => instruction.opcode == opcode && Equals(instruction.operand, member));
                var name = original.DeclaringType.Name + "." + original.Name;
                if (found == 1)
                {
                    DisplaysLeft.Remove(name);
                    return code.FindIndex(instruction => instruction.opcode == opcode && Equals(instruction.operand, member));
                }
                if (DisplaysLeft.Add(name))
                    PatchBridge.Logger?.Warning("Display kept as the game draws it: " + name + " reads the class rows " + found +
                        " times where one is expected, so another mod or game version changed it. It may list Weapon Bond upgrades for a Divine Mount character; nothing else is affected.");
                return -1;
            }

            // KI02B: the tooltip of one class level reads the class's own table; for a shown character it gets what that character's bond receives.
            internal static Kingmaker.Blueprints.Classes.LevelEntry[] DivineBondLevelRows(Kingmaker.UnitLogic.ProgressionData progression, Kingmaker.UI.Tooltip.TooltipData data)
            {
                var service = PatchBridge.HorseCompanion;
                return service != null ? service.ProjectLevelEntries(progression, data?.Unit?.Descriptor) : progression.LevelEntries;
            }

            [HarmonyPriority(Priority.Last)]
            internal static IEnumerable<CodeInstruction> DivineBondLevelTooltipTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
            {
                var list = instructions.ToList();
                var at = OneDisplayRead(list, OpCodes.Ldfld, typeof(Kingmaker.UnitLogic.ProgressionData).GetField("LevelEntries"), original);
                if (at < 0) return list;
                // The progression is on the stack; the second argument of the method is the tooltip's data.
                var data = new CodeInstruction(OpCodes.Ldarg_2);
                data.labels.AddRange(list[at].labels);
                list[at].labels.Clear();
                list[at].opcode = OpCodes.Call;
                list[at].operand = typeof(PatchMethods).GetMethod(nameof(DivineBondLevelRows), BindingFlags.Static | BindingFlags.NonPublic);
                list.Insert(at, data);
                return list;
            }

            // Review of 292cd23c (R1): before native's hover pass, KMC's owned redirect is released exactly.
            internal static void FoldedMountHoverPrefix(object __instance, UnitEntityView unitEntityView, bool isHover)
            {
                try { PatchBridge.Presentation?.BeforeTrackerHover(__instance, unitEntityView, isHover); }
                catch (Exception exception) { ReportPresentationFault("folded mount hover release", exception); }
            }

            // Known issues Sprint 7 (U04): after native's hover pass, a folded mount's hover highlights its rider's entry.
            internal static void FoldedMountHoverPostfix(object __instance, UnitEntityView unitEntityView, bool isHover)
            {
                try { PatchBridge.Presentation?.RedirectFoldedMountHover(__instance, unitEntityView, isHover); }
                catch (Exception exception) { ReportPresentationFault("folded mount hover", exception); }
            }

            // Known issues Sprint 7 (U04): every native portrait refresh and bind shows or hides the rider's mounted badge.
            internal static void MountedBadgePostfix(Kingmaker.UI.Group.GroupCharacterPortraitController __instance)
            {
                try { PatchBridge.Presentation?.RefreshPortrait(__instance); }
                catch (Exception exception) { ReportPresentationFault("mounted badge", exception); }
            }

            // Presentation is never allowed to fail a native UI call. Each seam (a fixed set of names) reports its first
            // failure only, since some run every frame; logging itself is contained.
            private static readonly HashSet<string> ReportedPresentationSeams = new HashSet<string>(StringComparer.Ordinal);
            private static void ReportPresentationFault(string seam, Exception exception)
            {
                try
                {
                    if (ReportedPresentationSeams.Add(seam))
                        PatchBridge.Logger?.Error("Mounted presentation " + seam + " failed and was skipped (reported once): " +
                            exception.GetType().Name + ": " + exception.Message);
                }
                catch { }
            }

            internal static bool ChargeClickPrefix(ClickWithSelectedAbilityHandler __instance, UnityEngine.GameObject gameObject, int button,
                bool simulate, bool muteEvents, ref bool __result)
            {
                if (button == 0 && !simulate && !muteEvents) ObserveMountedSmiteClick(__instance.Ability, gameObject);
                if (button != 0 || PatchBridge.ChargeSafety == null ||
                    PatchBridge.ChargeSafety.AllowClick(__instance.Ability, simulate, muteEvents)) return true;
                __result = false;
                return false;
            }

            private static void ObserveMountedSmiteClick(Kingmaker.UnitLogic.Abilities.AbilityData ability, UnityEngine.GameObject target)
            {
                var logic = ability?.Blueprint.GetComponent<DivineMountSmiteLogic>();
                var victim = target == null ? null : target.GetComponentInParent<Kingmaker.View.UnitEntityView>()?.EntityData;
                if (logic == null || victim == null || !logic.IsLegalTarget(ability.Caster.Unit, victim) || !logic.NeedsApproach(ability.Caster.Unit, victim)) return;
                PatchBridge.World?.ForActor(ability.Caster.Unit)?.Combat.ReportMountedSmiteRefusal(null, true);
            }

            internal static bool ChargeEnqueueOrRunPrefix(UnitCommands __instance, UnitCommand cmd, bool first) =>
                PatchBridge.NativeControls?.AdmitPublicControlCommand(cmd) != false &&
                (PointerController.SimulatingClick || PatchBridge.CombatFor(__instance)?.AdmitChargeEnqueueOrRun(__instance, cmd, first) != false);

            internal static bool ChargeEnqueuePrefix(UnitCommands __instance, UnitCommand cmd) =>
                ChargeAdmissionPrefix(__instance, cmd, MountedChargeRequestRoute.Enqueue);

            private static bool ChargeAdmissionPrefix(UnitCommands __instance, UnitCommand cmd, MountedChargeRequestRoute route) =>
                PatchBridge.NativeControls?.AdmitPublicControlCommand(cmd) != false &&
                PatchBridge.Persistence?.CombatRestorationPending != true &&
                PatchBridge.Persistence?.ActiveSaveWorkerRunning != true &&
                (PointerController.SimulatingClick || PatchBridge.CombatFor(__instance)?.AdmitChargeCommand(__instance, cmd, route) != false) &&
                (PatchBridge.ChargeSafety == null || PatchBridge.ChargeSafety.AllowAdmission(cmd));

            // Queue advancement reaches only this overload, so a queued automatic pair command is re-admitted here.
            internal static bool InternalRunPrefix(UnitCommands __instance, UnitCommand cmd, bool fromQueue)
            {
                if (!ChargeAdmissionPrefix(__instance, cmd, fromQueue ? MountedChargeRequestRoute.QueuePromotion : MountedChargeRequestRoute.Run)) return false;
                var automatic = fromQueue ? cmd as MountedPairSingleAttack : null;
                if (automatic == null) return true;
                if (!automatic.IsAutomaticOrigin) return AdmitExplicitPromotion(automatic, PatchBridge.CombatFor(__instance));
                var combat = PatchBridge.CombatFor(__instance);
                if (combat != null) return combat.AdmitQueuedAutomaticRun(automatic);
                (automatic as MountedPairAttackCommand)?.RecordEndCause(MountedAttackEndCause.Cancelled, "queued automatic command without its pair");
                automatic.Interrupt();
                return false;
            }

            // PR-1 reviews R1-F2, R3-F1: a retired explicit pair wrapper never promotes, also when its pair can no longer be resolved
            // (a late callback after detachment); otherwise the pair's controller decides.
            internal static bool AdmitExplicitPromotion(MountedPairSingleAttack command, MountedCombatController owner)
            {
                if (command.OrderRetired)
                {
                    if (!command.IsFinished) command.Interrupt();
                    return false;
                }
                return owner == null || owner.AdmitQueuedExplicitRun(command);
            }

            // Known issues sprint 3 continuation (M05). After the native overload that admits commands, reached by the
            // public Run and by queue promotion alike: an order that is now in a slot of the rider's own container ends
            // the pair's stick movement, as native Run ends a unit's own. An enqueued or refused command is in no slot.
            internal static void InternalRunPostfix(UnitCommands __instance, UnitCommand cmd, bool fromQueue)
            {
                if (PointerController.SimulatingClick || cmd == null) return;
                // Reviews R1-F5/R3-F3/R2-F5: what native actually accepted (a slot, or the queue via Run's queue-instead path)
                // is classified against a retained ordinary order. A refused or merged command is in neither place.
                try
                {
                    // Review R5-F5: native's own fromQueue marks promotion of an already accepted (queued) command.
                    // PR-1 review R1-F11: a promotion counts only if it actually installed the command (a refused promotion did not).
                    // PR #70 R11-F8 (round 13): the actor's pair owner observes it, and so does a former owner that still owes an outstanding
                    // deferred operation on this exact actor (the world's own pair services; no global subscription).
                    var pairs = PatchBridge.Pairs;
                    MountedAcceptedWorkRouting.Route(PatchBridge.CombatFor(__instance), pairs == null ? null : pairs.Select(pair => pair?.Combat), __instance, cmd, fromQueue);
                }
                catch (Exception error) { PatchBridge.Logger?.Exception("Accepted pair work was not observed", error); }
                if (cmd is UnitMoveContiniously) return;
                try { PatchBridge.Owner(__instance)?.ObserveOrderDuringContinuousDrive(__instance, cmd); }
                catch (Exception error) { ReportGroupPaceFault("Mounted stick movement: an admitted order was not observed", error); }
            }

            // PR #70 R1-F7 (rounds 4-5): the pointer dispatch bracket. Every pair's controller is told. The transpiler makes the native body
            // `PointerTickPrefix(); try { <body, each ret -> leave> } finally { PointerTickPostfix(); }` (the WrapRespawn pattern), so the
            // dispatch ends on a normal return AND when the body throws (Harmony 1.2 has no finalizers; an ordinary postfix would be skipped).
            internal static void PointerTickPrefix()
            {
                try { foreach (var combat in ClickControllers()) combat.BeginPointerDispatch(); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Pointer dispatch was not observed", error); }
            }

            // PR #70 R5-F2 (round 6): the direct input's dispatch target and turn (native PointerController.Tick binds none).
            internal static void BindScopedDispatchTarget(UnitEntityData target, object turn)
            {
                try { foreach (var combat in ClickControllers()) combat.BindDispatchTarget(target, turn); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Scoped input dispatch target was not bound", error); }
            }

            internal static int PointerDispatchClosures;
            internal static void PointerTickPostfix()
            {
                PointerDispatchClosures++;
                try { foreach (var combat in ClickControllers()) combat.EndPointerDispatch(); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Pointer dispatch end was not observed", error); }
            }

            // Tick calls the stored mouse-down handler, which can differ from
            // the simulation's handler. Check the actual arguments before any Run.
            internal static bool DispatchStoredClick(IClickEventHandler handler, UnityEngine.GameObject hit,
                UnityEngine.Vector3 point, int button, bool simulate, bool muteEvents)
            {
                foreach (var combat in ClickControllers())
                    if (combat.HasPointerOverride && (!(handler is ClickUnitHandler) || hit == null ||
                        !combat.AllowsPointerTarget(hit.GetComponent<Kingmaker.View.UnitEntityView>()?.EntityData))) return false;
                return handler.OnClick(hit, point, button, simulate, muteEvents);
            }

            internal static IEnumerable<CodeInstruction> PointerTickTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
            {
                var code = instructions.ToList();
                var click = typeof(IClickEventHandler).GetMethod("OnClick");
                var sites = code.Where(i => i.opcode == OpCodes.Callvirt && Equals(i.operand, click)).ToArray();
                // A foreign replacement of the physical call must not open an override scope.
                if (sites.Length != 1 && code.Any(i => i.operand is MethodInfo m && m.Name == "IgnoreClick")) return code;
                if (sites.Length == 1)
                {
                    sites[0].opcode = OpCodes.Call;
                    sites[0].operand = typeof(PatchMethods).GetMethod(nameof(DispatchStoredClick), BindingFlags.Static | BindingFlags.NonPublic);
                }
                var done = generator.DefineLabel();
                var output = new List<CodeInstruction> { new CodeInstruction(OpCodes.Call, typeof(PatchMethods).GetMethod(nameof(PointerTickPrefix), BindingFlags.Static | BindingFlags.NonPublic)) };
                var begin = new CodeInstruction(OpCodes.Nop);
                begin.blocks.Add(new Harmony12.ILCopying.ExceptionBlock(Harmony12.ILCopying.ExceptionBlockType.BeginExceptionBlock, null));
                output.Add(begin);
                foreach (var instruction in code)
                {
                    if (instruction.opcode != OpCodes.Ret) { output.Add(instruction); continue; }
                    var leave = new CodeInstruction(OpCodes.Leave, done);
                    leave.labels.AddRange(instruction.labels); leave.blocks.AddRange(instruction.blocks);
                    output.Add(leave);
                }
                var finish = new CodeInstruction(OpCodes.Call, typeof(PatchMethods).GetMethod(nameof(PointerTickPostfix), BindingFlags.Static | BindingFlags.NonPublic));
                finish.blocks.Add(new Harmony12.ILCopying.ExceptionBlock(Harmony12.ILCopying.ExceptionBlockType.BeginFinallyBlock, null));
                output.Add(finish);
                var end = new CodeInstruction(OpCodes.Nop);
                end.blocks.Add(new Harmony12.ILCopying.ExceptionBlock(Harmony12.ILCopying.ExceptionBlockType.EndExceptionBlock, null));
                output.Add(end);
                var ret = new CodeInstruction(OpCodes.Ret); ret.labels.Add(done); output.Add(ret);
                return output;
            }

            // PR-1 review R1-F11: the click bracket. Every pair's controller is told; each attributes only its own actors' selection.
            internal static void ClickUnitPrefix(bool simulate)
            {
                try
                {
                    var selected = SelectionManager.Instance?.SelectedUnits;
                    var simulated = simulate || PointerController.SimulatingClick;
                    foreach (var combat in ClickControllers()) combat.BeginClickObservation(selected, simulated);
                }
                catch (Exception error) { PatchBridge.Logger?.Exception("Manual-target click was not observed", error); }
            }

            internal static void ClickUnitPostfix(UnityEngine.GameObject gameObject, bool __result)
            {
                try
                {
                    var clicked = gameObject == null ? null : gameObject.GetComponent<Kingmaker.View.UnitEntityView>()?.EntityData;
                    foreach (var combat in ClickControllers()) combat.EndClickObservation(clicked, __result);
                }
                catch (Exception error) { PatchBridge.Logger?.Exception("Manual-target click was not observed", error); }
            }

            // PR-1 review R1-F11 (round 8): installed ClickUnitHandler.OnClick has exactly one call to UnitCombatState.set_ManualTarget (IL_0363,
            // after each non-skipped unit's Run). It is replaced by ClickManualTargetAssignment (same stack: the unit's combat state, the clicked
            // unit), which performs the identical native assignment and reports it. Any other count leaves OnClick unchanged (no assignment is
            // then observed, so no ownership transfers) and is reported.
            internal static IEnumerable<CodeInstruction> ClickAssignmentTranspiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var setter = typeof(UnitCombatState).GetProperty(nameof(UnitCombatState.ManualTarget))?.GetSetMethod(true);
                var hook = AccessTools.Method(typeof(PatchMethods), nameof(ClickManualTargetAssignment));
                var sites = code.Where(instruction => (instruction.opcode == OpCodes.Callvirt || instruction.opcode == OpCodes.Call) &&
                    Equals(instruction.operand, setter)).ToList();
                if (sites.Count != 1 || hook == null)
                {
                    PatchBridge.Logger?.Error("Manual-target click assignment site not found exactly once (" + sites.Count + "); click ownership is not transferred.");
                    return code;
                }
                sites[0].opcode = OpCodes.Call;
                sites[0].operand = hook;
                return code;
            }

            // PR #70 R6-F1 (round 7): the assignment for a pending provisional order of this exact click (the rider, its clicked target) is deferred
            // to that order's acceptance, which applies it once (MountedCombatController.DefersClickTargetAssignment); every other assignment is
            // native's, unchanged.
            internal static void ClickManualTargetAssignment(UnitCombatState combatState, UnitEntityData target)
            {
                var deferred = false;
                try { foreach (var combat in ClickControllers()) deferred |= combat.DefersClickTargetAssignment(combatState, target); }
                catch (Exception error) { deferred = false; PatchBridge.Logger?.Exception("Provisional manual-target deferral failed; the native assignment stands", error); }
                if (deferred) return;
                combatState.ManualTarget = target;   // the native assignment, unchanged
                try { foreach (var combat in ClickControllers()) combat.ObserveClickTargetAssignment(combatState, target); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Manual-target click assignment was not observed", error); }
            }

            private static IEnumerable<MountedCombatController> ClickControllers()
            {
                var pairs = PatchBridge.Pairs;
                if (pairs != null) { foreach (var pair in pairs) if (pair?.Combat != null) yield return pair.Combat; yield break; }
                if (PatchBridge.Combat != null) yield return PatchBridge.Combat;
            }

            // Every native queue insertion (AddToQueue/AddToQueueFirst, Run's queue-instead path, custom handlers). The prefix
            // may have refused it, so only a command now in the queue is observed.
            internal static void QueueAcceptedPostfix(UnitCommands __instance, UnitCommand cmd)
            {
                if (PointerController.SimulatingClick || cmd == null || __instance == null) return;
                try
                {
                    if (__instance.Queue.Contains(cmd))
                        PatchBridge.CombatFor(__instance)?.ObserveAcceptedWork(__instance, cmd, MountedAcceptedWorkRoute.Queue);
                }
                catch (Exception error) { PatchBridge.Logger?.Exception("Queued pair work was not observed", error); }
            }

            internal static void MoveActionHoldPrefix(UnitMoveTo __instance, out bool __state)
            {
                __state = __instance?.Executor != null && __instance.Executor.HoldState;
            }

            internal static void MoveActionHoldPostfix(UnitMoveTo __instance, bool __state)
            {
                if (PointerController.SimulatingClick || __instance?.Executor == null) return;
                try { PatchBridge.CombatFor(__instance.Executor)?.RestoreHoldAfterMoveAction(__instance, __state); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Own carrier Hold write was not restored", error); }
            }

            internal static IEnumerable<CodeInstruction> NativeRunHoldTranspiler(IEnumerable<CodeInstruction> instructions) =>
                NativeRunHoldBoundary.Rewrite(instructions,
                    typeof(PatchMethods).GetMethod(nameof(NativeRunHoldWrite), BindingFlags.Static | BindingFlags.NonPublic));

            private static void NativeRunHoldWrite(UnitEntityData owner, UnitCommand cmd, bool fromQueue, bool doNotClearQueue)
            {
                if (!CavalierOpportunity.Delivers(cmd) && PatchBridge.CombatFor(owner)?.NativeRunKeepsHold(owner, cmd, fromQueue, doNotClearQueue) != true)
                    owner.HoldState = false;
            }

            // Game.ResetToMainMenu, the only gameplay caller of StopAll. Deferred
            // while an owned archive worker can still commit; the service replays
            // it with the same arguments once the save has finished.
            internal static bool ResetToMainMenuPrefix(string message, Kingmaker.Blueprints.Area.BlueprintAreaPreset preset) =>
                PatchBridge.Persistence == null || !PatchBridge.Persistence.DeferResetToMainMenu(message, preset);

            internal static bool CommandStartPrefix(UnitCommand __instance) =>
                SaveCommandStartPrefix(__instance) && CavalierOpportunity.MayStart(__instance);

            // While a deferred save waits, new actions are held; the registered Mount/Dismount shell the save itself waits for
            // (SaveEffectsReady: OwnsUnsettledRelationshipShell) must still start, or the hold and the readiness term deadlock
            // until the bounded wait refuses the save (preview.208 combat-mount-unsettled-save).
            internal static bool SaveCommandStartPrefix(UnitCommand __instance) =>
                PatchBridge.Persistence?.CombatRestorationPending != true &&
                (PatchBridge.Persistence?.Enabled != true || NativeSaveEffectBoundary.MayStartDuringWait(__instance) ||
                 PatchBridge.NativeControls?.OwnsUnsettledRelationshipShell(__instance) == true ||
                 PatchBridge.UnifiedTurn?.MayStartNativePreparationDuringSave(__instance) == true ||
                 !NativeDeferredSave.HoldsCommands(LoadingProcess.Instance) || PatchBridge.Persistence.YieldToOpeningAttack(__instance)) &&
                ChargeExecutionPrefix(__instance);

            internal static void DeferredSaveLoadingPostfix(LoadingProcess __instance, ref bool __result)
            {
                if (__result && NativeDeferredSave.Waiting(__instance)) __result = false;
            }

            internal static IEnumerable<CodeInstruction> DeferredSaveStartTranspiler(IEnumerable<CodeInstruction> instructions) =>
                NativeDeferredSave.TransformStart(instructions);

            internal static IEnumerable<CodeInstruction> DeferredSaveTickTranspiler(IEnumerable<CodeInstruction> instructions) =>
                NativeDeferredSave.TransformTick(instructions);

            internal static void AbandonOwnedLoadingPrefix(LoadingProcess __instance) =>
                NativeDeferredSave.AbandonOwned(__instance, error => PatchBridge.Persistence?.ReportAbandonedSave(error));

            internal static bool ChargeExecutionPrefix(UnitCommand __instance) =>
                (PatchBridge.CombatFor(__instance?.Executor)?.AllowChargeExecution(__instance) != false) &&
                (PatchBridge.ChargeSafety == null || PatchBridge.ChargeSafety.AllowExecution(__instance));

            // Known issues C04: a seated rider whose carried position moved without native motion is checked against the
            // active script zones with the native ScriptZone.CheckUnit. A fault leaves native membership as it was.
            internal static void ScriptZoneTickPostfix()
            {
                try
                {
                    List<Kingmaker.View.MapObjects.SriptZones.ScriptZone> zones = null;
                    if (PatchBridge.World == null) MountedScriptZoneAdapter.Recheck(PatchBridge.Service, ref zones, PatchBridge.Logger);
                    else
                    {
                        var errors = PatchBridge.World.Visit(pair => MountedScriptZoneAdapter.Recheck(pair.Relationship, ref zones, PatchBridge.Logger));
                        if (errors.Length != 0) throw new AggregateException(errors);
                    }
                }
                catch (Exception error) { ReportScriptZoneFault("Mounted script zones: a seated rider's membership was left native", error); }
            }

            // Known issues C02: around each native scene placement operation, every mounted pair's positions are captured and
            // a rider the operation alone wrote is attributed to the scene. A fault leaves the placement unattributed.
            // Review R8 of e1c0c7ad: each operation's prefix names it exactly; CommandTeleportParty's also reads its proven
            // target set as native will (single-unit operations carry none). Review R10 of 813d00a1: the commands' prefixes
            // take the original CutscenePlayerData argument, and who owns the operation is captured here, at entry.
            internal static void TranslocateUnitCapturePrefix(out object __state) =>
                __state = CaptureScenePlacement(MountedScenePlacementSource.TranslocateUnit, null, null);

            internal static void CommandMoveUnitCapturePrefix(Kingmaker.AreaLogic.Cutscenes.Commands.CommandMoveUnit __instance,
                Kingmaker.AreaLogic.Cutscenes.CutscenePlayerData player, out object __state) =>
                __state = CaptureScenePlacement(MountedScenePlacementSource.CommandMoveUnitTimedOut, __instance, player);

            internal static void CommandTeleportPartyCapturePrefix(Kingmaker.AreaLogic.Cutscenes.Commands.CommandTeleportParty __instance,
                Kingmaker.AreaLogic.Cutscenes.CutscenePlayerData player, out object __state) =>
                __state = CaptureScenePlacement(MountedScenePlacementSource.CommandTeleportParty, __instance, player);

            internal static object CaptureScenePlacement(MountedScenePlacementSource source, Kingmaker.AreaLogic.Cutscenes.CommandBase command,
                Kingmaker.AreaLogic.Cutscenes.CutscenePlayerData player)
            {
                // Travel-encounter repair (review R2 F5, R3 F3): a scripted placement can move dismounted, retained actors too;
                // the rows it actually moves lose their travel evidence (positions captured here, compared in the postfix).
                try { PatchBridge.Persistence?.CaptureFreshTravelPlacement(); }
                catch { }
                try
                {
                    var owners = PatchBridge.World == null ? new[] { PatchBridge.Service } : PatchBridge.World.Pairs.Select(pair => pair.Relationship);
                    var targets = source == MountedScenePlacementSource.CommandTeleportParty
                        ? MountedScenePlacementAttribution.TeleportPartyTargets(command as Kingmaker.AreaLogic.Cutscenes.Commands.CommandTeleportParty) : null;
                    return MountedScenePlacementAttribution.Take(source, () =>
                    {
                        var game = Kingmaker.Game.Instance;
                        var foreground = game != null && MountedSceneContinuityPolicy.SceneActive(game.CutsceneLock,
                            game.IsModeActive(Kingmaker.GameModes.GameModeType.Dialog), game.IsModeActive(Kingmaker.GameModes.GameModeType.Cutscene));
                        return NativeSceneOperationOwnership.Decide(source, foreground, command, player);
                    }, owners, targets);
                }
                catch (Exception error) { ReportScenePlacementFault("Mounted scene placement: the positions were not captured", error); return null; }
            }

            internal static void TranslocateUnitPostfix(object __state) => AttributeScenePlacement(__state);

            internal static void CommandMoveUnitPostfix(object __state) => AttributeScenePlacement(__state);

            internal static void CommandTeleportPartyPostfix(object __state) => AttributeScenePlacement(__state);

            private static void AttributeScenePlacement(object state)
            {
                try { PatchBridge.Persistence?.CompleteFreshTravelPlacement(); }
                catch { }
                try { MountedScenePlacementAttribution.Attribute(state as MountedScenePlacementAttribution.Capture, PatchBridge.Logger); }
                catch (Exception error) { ReportScenePlacementFault("Mounted scene placement: the placement was left unattributed", error); }
            }

            // Review R6 of 263ac3ea: C04's script-zone hook and C02's scene-placement hooks each have their own bounded
            // report, so a fault in one never silences the other's first diagnostic.
            private static readonly MountedBoundedFaultReport scriptZoneFault = new MountedBoundedFaultReport();
            private static void ReportScriptZoneFault(string message, Exception error) =>
                scriptZoneFault.Report((text, fault) => PatchBridge.Logger?.Exception(text, fault), message, error);

            private static readonly MountedBoundedFaultReport scenePlacementFault = new MountedBoundedFaultReport();
            private static void ReportScenePlacementFault(string message, Exception error) =>
                scenePlacementFault.Report((text, fault) => PatchBridge.Logger?.Exception(text, fault), message, error);

            internal static void NativeMovementUpdatePrefix()
            {
                if (PatchBridge.Persistence?.CombatRestorationPending != true)
                    MountedRangedMovementService.Current?.BeginMovementFrame(PatchBridge.Persistence);
                if (PatchBridge.World == null) PatchBridge.Service?.BeginNativeMovementUpdate();
                else PatchBridge.World.Visit(pair => pair.Relationship.BeginNativeMovementUpdate());
            }

            internal static void NativeGroupAccelerationPrefix(UnitCommand __instance, out bool __state)
            {
                __state = __instance != null && __instance.IsAccelerated;
            }

            // After native AccelerateIfPathIsLong offered Accelerate() to every selected unit's commands, offer it to
            // each pair's mount that executes its selected rider's routed ground order (MountedGroupPacePolicy).
            internal static void NativeGroupAccelerationPostfix(UnitCommand __instance, bool __state)
            {
                if (__instance == null || !MountedGroupPacePolicy.NativeGroupOfferRan(__state, __instance.IsAccelerated)) return;
                try
                {
                    if (PatchBridge.World == null) PatchBridge.Combat?.CarryNativeGroupAcceleration();
                    else foreach (var error in PatchBridge.World.Visit(pair => pair.Combat?.CarryNativeGroupAcceleration()))
                        PatchBridge.Logger?.Exception("Mounted group pace was not carried to a mount", error);
                }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mounted group pace was not carried to a mount", error); }
            }

            // Known issues sprint 3 (M03). Same shape as the Enumerable.Select it replaces in the native group speed
            // limit: each selected unit is answered by its physical mover, each mover once, and the native selector
            // still reads the speed. A fault leaves the native inputs exactly as they were.
            internal static IEnumerable<float> GroupPaceSpeedInputs(IEnumerable<UnitEntityData> selected, Func<UnitEntityData, float> nativeSpeed)
            {
                var actors = selected;
                try { actors = MountedPaceActors.Project(selected, unit => PatchBridge.Owner(unit)?.GroupPaceSpeedMover(unit)); }
                catch (Exception error) { ReportGroupPaceFault("Mounted group pace: the speed inputs were left native", error); actors = selected; }
                return actors.Select(nativeSpeed);
            }

            // Known issues sprint 3 (M02). The list the native gamepad follower pass walks: a selected rider whose
            // routed ground order runs on its unselected mount is answered by that mount. A fault leaves the selection.
            internal static List<UnitEntityData> GamepadFollowerOfferUnits(List<UnitEntityData> selected)
            {
                try { return MountedPaceActors.Project(selected, unit => PatchBridge.CombatFor(unit)?.GamepadFollowerOfferMover(unit, selected)); }
                catch (Exception error) { ReportGroupPaceFault("Mounted group pace: the gamepad follower pass was left native", error); return selected; }
            }

            // Known issues sprint 3 (M04). A carried rider's own plan for its entrance member command places no second
            // marker beside the mount's. A fault leaves the native placement.
            internal static bool CarriedRiderPointerPrefix(UnitEntityView __instance)
            {
                try
                {
                    var unit = __instance != null ? __instance.EntityData : null;
                    return PatchBridge.CombatFor(unit)?.SkipCarriedRiderPointer(unit) != true;
                }
                catch (Exception error) { ReportGroupPaceFault("Mounted entrance approach: the rider's pointer placement was left native", error); return true; }
            }

            // Known issues M04 closeout (review of b1a88b4e, R3): native AddPointer ran for this unit; the placement is
            // recorded for the command it was made for (diagnostics). A fault leaves the native placement unrecorded.
            internal static void PointerPlacedPostfix(UnitEntityData unit)
            {
                try { MountedDestinationMarkers.RecordPlacement(unit, UnityEngine.Time.frameCount); }
                catch (Exception error) { ReportMarkerFault("Mounted marker observation: a pointer placement was not recorded", error); }
            }

            // These hooks run many times a second; one fault is reported once. A logger that itself fails is contained
            // (MountedBoundedFaultReport), so the caller's fallback to native behaviour always completes.
            private static readonly MountedBoundedFaultReport groupPaceFault = new MountedBoundedFaultReport();
            private static void ReportGroupPaceFault(string message, Exception error) =>
                groupPaceFault.Report((text, fault) => PatchBridge.Logger?.Exception(text, fault), message, error);

            // Known issues sprint 3 continuation (M05). The unit native stick movement drives for the selected unit: a
            // mounted pair's rider is answered by its mount. A fault leaves the selected unit.
            internal static UnitEntityData GamepadDrivenUnit(UnitEntityData selected)
            {
                try { return PatchBridge.Owner(selected)?.ContinuousDriveMover(selected) ?? selected; }
                catch (Exception error) { ReportGroupPaceFault("Mounted stick movement: the driven unit was left native", error); return selected; }
            }

            // The unit the native companion formation is anchored on: the selected rider of a stick-driven mount.
            internal static UnitEntityData GamepadFormationUnit(UnitEntityData unit)
            {
                try
                {
                    var owner = PatchBridge.Owner(unit);
                    if (owner == null) return unit;
                    return owner.ContinuousDriveFormationUnit(unit, Kingmaker.UI._ConsoleUI.Models.UnitSelectionManager.Instance?.CurrentSelectUnitValue) ?? unit;
                }
                catch (Exception error) { ReportGroupPaceFault("Mounted stick movement: the formation anchor was left native", error); return unit; }
            }

            // The override native reads to learn whether the current unit is being stick-driven: for a mounted pair's
            // rider, its mount's. A fault leaves the native read.
            internal static UnitMovementAgentBase GamepadDrivenOverride(UnitEntityView view)
            {
                if (ReferenceEquals(view, null)) return null;
                try
                {
                    var unit = view.EntityData;
                    var mover = PatchBridge.Owner(unit)?.ContinuousDriveMover(unit);
                    var moverView = mover != null ? mover.View : null;
                    return (!ReferenceEquals(moverView, null) ? moverView : view).AgentOverride;
                }
                catch (Exception error) { ReportGroupPaceFault("Mounted stick movement: the stick-driven test was left native", error); return view.AgentOverride; }
            }

            // The one write native OnEnded makes to the override of the ending command's executor view. A fault leaves
            // the native write.
            internal static void EndedContinuousCommandOverride(UnitEntityView view, UnitMovementAgentBase value, UnitMoveContiniously command)
            {
                var mayClear = true;
                try { mayClear = GameMountedRelationshipService.ContinuousDriveEndMayClearOverride(command, view); }
                catch (Exception error) { ReportGroupPaceFault("Mounted stick movement: the command's native end was left native", error); }
                if (mayClear) view.AgentOverride = value;
            }

            internal static IEnumerable<CodeInstruction> ContinuousMoveEndTranspiler(IEnumerable<CodeInstruction> instructions) =>
                ContinuousDriveTranspilers.EndedCommandOverrideClear(instructions, Hook(nameof(EndedContinuousCommandOverride)));

            internal static IEnumerable<CodeInstruction> GamepadMovementTranspiler(IEnumerable<CodeInstruction> instructions) =>
                GamepadFollowerOfferTranspiler(ContinuousDriveTranspilers.DrivenUnit(instructions,
                    Hook(nameof(GamepadDrivenUnit)), Hook(nameof(GamepadFormationUnit))));
            internal static IEnumerable<CodeInstruction> GroundOrderTranspiler(IEnumerable<CodeInstruction> instructions) =>
                ContinuousDriveTranspilers.DrivenOverrideRead(GroundGroupMoveTranspiler(instructions), Hook(nameof(GamepadDrivenOverride)));

            internal static IEnumerable<CodeInstruction> GroundGroupMoveTranspiler(IEnumerable<CodeInstruction> instructions) =>
                GroupPaceTranspilers.SpeedInputs(PairedControllerInputTranspiler(instructions), Hook(nameof(GroupPaceSpeedInputs)));
            internal static IEnumerable<CodeInstruction> GamepadFollowerOfferTranspiler(IEnumerable<CodeInstruction> instructions) =>
                GroupPaceTranspilers.GamepadFollowerOffer(instructions, Hook(nameof(GamepadFollowerOfferUnits)));

            internal static void ChargeVisualDistancePostfix(Kingmaker.UnitLogic.Abilities.AbilityData __instance, ref float __result) =>
                __result = MountedChargeAim.VisualDistance(__instance, __result);
            internal static void ChargeApproachDistancePostfix(Kingmaker.UnitLogic.Abilities.AbilityData __instance, ref float __result) =>
                __result = MountedChargeAim.ApproachDistance(__instance, __result);
            internal static IEnumerable<CodeInstruction> ChargeLineTranspiler(IEnumerable<CodeInstruction> instructions) => MountedChargeAim.DrawLineFromMount(instructions);

            private static readonly MethodInfo GroundOrder = AccessTools.Method(typeof(ClickGroundHandler), "RunCommand");

            // A ground order given while the pair's charge runs waits behind it, as it does on foot, and is then given again whole.
            internal static bool GroundOrderWaitsPrefix(UnitEntityData unit, UnityEngine.Vector3 p, float? speedLimit, float orientation, float delay, bool showTargetMarker) =>
                PointerController.SimulatingClick || PatchBridge.CombatFor(unit)?.HoldGroundOrder(unit,
                    () => GroundOrder.Invoke(null, new object[] { unit, p, speedLimit, orientation, delay, showTargetMarker })) != true;

            // The same for the walk native orders on a click on somebody who cannot be attacked.
            private static bool ClickApproachWaits(UnitCommands commands, UnitCommand cmd) =>
                !PointerController.SimulatingClick && cmd != null && cmd.GetType() == typeof(UnitMoveTo) && cmd.AiAction == null &&
                PatchBridge.CombatFor(commands)?.HoldClickApproach(commands, () => { if (!ClickApproachRouted(commands, cmd)) commands.Run(cmd); }) == true;

            internal static bool GroundCommandPrefix(ref UnitEntityData unit)
            {
                if (PointerController.SimulatingClick) { return true; }
                var combat = PatchBridge.CombatFor(unit);
                if (combat != null && !combat.TryAdmitGroundCommand(unit))
                {
                    return false;
                }
                var owner = PatchBridge.Owner(unit);
                var requested = unit;
                var runsNatively = owner == null || owner.RouteGroundCommand(ref unit,
                    PatchBridge.UnifiedTurn?.MaySelectPairedPartner(unit) ?? false);
                // Mudleaf (Codex round 2 F3): the controller learns whether this order was the rider's, rewritten to the mount.
                if (runsNatively) combat?.OpenGroundOrder(requested, unit);
                return runsNatively;
            }

            internal static void GroundCommandPostfix(UnitEntityData unit)
            {
                if (PointerController.SimulatingClick) { return; }
                PatchBridge.CombatFor(unit)?.CompleteGroundCommandAdmission(unit);
            }

            internal static bool UnitCommandRunPrefix(UnitCommands __instance, ref UnitCommand cmd, out MountedCarriedRequestTicket __state)
            {
                // PR #8 review correction A: no ticket on any refusal or native-only path, so nothing a refused,
                // simulated or preparation request carries can release the pair's carried approach.
                __state = null;
                // Bind a same-frame native hostile click to the exact command its own Run carries,
                // before any refusal below, so no later command can borrow or erase that click.
                PatchBridge.CombatFor(__instance)?.BindObservedStockRequest(__instance, cmd);
                if (PatchBridge.Persistence?.CombatRestorationPending == true) return false;
                // While an owned archive worker can still commit, no unit -- owned pair
                // or not -- may run or queue a command: the worker is serializing the
                // live graphs those queues live in. Refused, not deferred: the world is
                // held until the worker settles.
                if (PatchBridge.Persistence?.ActiveSaveWorkerRunning == true) return false;
                // Native TB cursor prediction replaces Unit.Commands temporarily. Its fake orders
                // must stay entirely native; routing one can cancel a real pair order or move its mount.
                if (PointerController.SimulatingClick) { return true; }
                // Cutscene continuity repair: a scripted scene operation on a mounted rider hands that one pair to native
                // staging before any pair routing, so native Run executes the scene's command on the free rider. A
                // fault here never blocks the scene's command: the pair then keeps its attachment.
                var sceneOperation = false;
                try { sceneOperation = PatchBridge.Persistence?.ObserveSceneCommand(__instance, cmd, PointerController.SimulatingClick) == true; }
                catch (Exception error) { PatchBridge.Logger?.Exception("Scene staging handoff was not evaluated", error); }
                if (PatchBridge.CombatFor(__instance)?.AdmitChargeCommand(__instance, cmd) == false) return false;
                if (PatchBridge.UnifiedTurn?.AdmitNativePreparationCommand(__instance, cmd) == true) return true;
                // A scripted scene operation runs as the scene authored it: the door, stock-attack and carried-approach
                // gates below exist for the player's own orders and would refuse or reroute it, stalling the scene.
                if (sceneOperation) return true;
                var combat = PatchBridge.CombatFor(__instance);
                if (combat == null) return true;
                // The door, stock-attack and stock-command gates in their existing order. The carried approach is
                // released only after native Run executed an admitted request, from what Run displaced (postfix).
                return combat.AdmitPairCommandRun(__instance, cmd, out __state);
            }

            internal static void UnitCommandRunPostfix(UnitCommands __instance, UnitCommand cmd, MountedCarriedRequestTicket __state)
            {
                PatchBridge.CombatFor(__instance)?.ObserveGroundOrderRun(__instance, cmd);
                if (__state != null) PatchBridge.CombatFor(__instance)?.Interactions.Complete(__state, cmd);
                // Entrance repair: after native Run executed the rider's own UnitAreaTransition (and its own request ticket
                // settled), its horse, a native member of the same group that selection projected onto the rider,
                // receives its member command.
                try { PatchBridge.CombatFor(__instance)?.CarryRiderEntranceTransition(__instance, cmd); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mounted entrance approach was not carried", error); }
                // Known issues sprint 3 continuation (M05): native Run was called with a pair's bound stick movement; a
                // command it did not admit to the mount's Move slot leaves no override behind.
                // This postfix also runs when the prefix above refused the command, which is an admission failure too.
                try { if (cmd is UnitMoveContiniously) PatchBridge.Owner(cmd.Executor)?.ObserveContinuousDriveRun(cmd); }
                catch (Exception error) { ReportGroupPaceFault("Mounted stick movement: a command run was not settled", error); }
            }

            internal static void CavalierDemoralizePostfix(Kingmaker.UnitLogic.Mechanics.Actions.Demoralize __instance)
            {
                try { CavalierBraggartBonus.DemoralizeRan(__instance); }
                catch (Exception error) { CavalierChallengeService.Report("The demoralization record failed: " + error); }
            }

            internal static bool CavalierForcedOpportunityPrefix(UnitEntityData attacker, UnitEntityData target)
            {
                try { return CavalierStealGlory.Admits(attacker, target); }
                catch (Exception error) { CavalierChallengeService.Report("The Steal Glory strike check failed: " + error); return true; }
            }

            // Cavalier Sprint 03A level-up isolation (CavalierTacticianService). An automatic level-up applies its plan to the real unit
            // inside the constructor; a manual one applies it to the real unit in Commit through ApplyLevelup.
            internal static void TacticianLevelUpStartPrefix(Kingmaker.UnitLogic.UnitDescriptor unit, bool autoCommit, out bool __state)
            {
                Guard(() => CavalierTacticianService.Repair(unit));
                __state = autoCommit && unit != null;
                if (__state) Guard(() => CavalierTacticianService.Suspend(unit));
            }

            internal static void TacticianLevelUpStartPostfix(Kingmaker.UnitLogic.UnitDescriptor unit, bool __state)
            {
                if (!__state) return;
                Guard(() => CavalierTacticianService.Resume(unit));
                Guard(CavalierTacticianService.RevokeUnearned);
            }

            internal static void TacticianPreviewPostfix(Kingmaker.UnitLogic.Class.LevelUp.LevelUpController __instance, Kingmaker.UnitLogic.UnitDescriptor __result) =>
                Guard(() => CavalierTacticianService.StripPreview(__instance?.Unit, __result));

            internal static void TacticianPlanPostfix(Kingmaker.UnitLogic.Parts.LevelUpPlanUnitHolder __instance, Kingmaker.UnitLogic.UnitDescriptor __result) =>
                Guard(() => CavalierTacticianService.StripPreview(__instance?.Owner, __result));

            internal static void TacticianApplyPrefix(Kingmaker.UnitLogic.Class.LevelUp.LevelUpController __instance, Kingmaker.UnitLogic.UnitDescriptor unitDescriptor, out bool __state)
            {
                __state = unitDescriptor != null && ReferenceEquals(unitDescriptor, __instance?.Unit) && !__instance.AutoCommit;
                if (__state) Guard(() => CavalierTacticianService.Suspend(unitDescriptor));
            }

            internal static void TacticianApplyPostfix(Kingmaker.UnitLogic.UnitDescriptor unitDescriptor, bool __state)
            {
                if (__state) Guard(() => CavalierTacticianService.Resume(unitDescriptor));
            }

            internal static void TacticianCommitPostfix() => Guard(CavalierTacticianService.RevokeUnearned);

            internal static void TacticianRespecPrefix(UnitEntityData unit, ref Action successCallback)
            {
                Guard(() => CavalierTacticianService.Suspend(unit?.Descriptor));
                try { successCallback = CavalierHorseRetraining.Wrap(unit, successCallback); }
                catch (Exception error) { CavalierTacticianService.Report("Horse retraining capture failed: " + error); }
            }

            internal static void TacticianRespecPostfix(UnitEntityData unit) => Guard(() => CavalierTacticianService.Resume(unit?.Descriptor));

            internal static void TacticianCompanionSharePrefix(Kingmaker.Designers.Mechanics.Facts.ShareFeaturesWithCompanion __instance, out List<Kingmaker.Blueprints.Classes.BlueprintFeature> __state)
            {
                List<Kingmaker.Blueprints.Classes.BlueprintFeature> withheld = null;
                Guard(() => withheld = CavalierTacticianService.WithheldFromCompanion(__instance));
                __state = withheld;
            }

            internal static void TacticianCompanionSharePostfix(Kingmaker.Designers.Mechanics.Facts.ShareFeaturesWithCompanion __instance, List<Kingmaker.Blueprints.Classes.BlueprintFeature> __state)
            {
                if (__state != null) Guard(() => CavalierTacticianService.WithdrawFromCompanion(__instance, __state));
            }

            internal static void TacticianAddFactPostfix(Kingmaker.UnitLogic.FeatureCollection __instance, Kingmaker.Blueprints.Facts.Fact __result)
            {
                Guard(() => CavalierTacticianService.Adopted(__instance, __result));
                RuntimeAutomationHost.ObserveOwnGrant(__instance, __result);
            }

            private static void Guard(Action action)
            {
                try { action(); }
                catch (Exception error) { CavalierTacticianService.Report("level-up isolation failed: " + error); }
            }

            internal static void CavalierChallengeShouldInterruptPostfix(UnitUseAbility __instance, ref bool __result)
            {
                if (!__result) __result = CavalierChallengeService.ShouldInterrupt(__instance);
            }

            internal static void NativeAbilityInitPostfix(UnitUseAbility __instance)
            {
                PatchBridge.NativeControls?.PrepareNativeMountApproach(__instance);
                PatchBridge.NativeControls?.PrepareNativePrimaryIntentShell(__instance);
                CavalierGesture.Choose(__instance);
            }

            // The OnAction boundary is where UnitUseAbility sets its ExecutionProcess.
            // Binding the relationship shell to that exact execution context here is
            // what lets Deliver prove ownership on a later frame, after the command has
            // completed and left the Move slot.
            internal static void NativeAbilityActionPostfix(UnitUseAbility __instance)
            {
                PatchBridge.NativeControls?.BindNativeRelationshipProcess(__instance);
                CavalierCostlessAction.Acted(__instance);
            }

            internal static Action<bool> BeginNativeChargeAction(UnitUseAbility __instance) =>
                PatchBridge.CombatFor(__instance?.Executor)?.BeginChargeNativeAction(__instance);

            internal static IEnumerable<CodeInstruction> NativeAbilityActionTranspiler(IEnumerable<CodeInstruction> instructions,
                ILGenerator generator, MethodBase original) => NativeChargeActionBoundary.Wrap(instructions, generator, original,
                    typeof(PatchMethods).GetMethod(nameof(BeginNativeChargeAction), BindingFlags.Static | BindingFlags.NonPublic),
                    typeof(PatchMethods).GetMethod(nameof(TriggerNativeChargeRule), BindingFlags.Static | BindingFlags.NonPublic));

            internal static Kingmaker.RuleSystem.Rules.Abilities.RuleCastSpell TriggerNativeChargeRule(
                Kingmaker.RuleSystem.Rules.Abilities.RuleCastSpell rule, UnitUseAbility shell)
            {
                var combat = PatchBridge.CombatFor(shell?.Executor);
                var owned = combat?.OwnsChargeNativeAction(shell) == true;
                if (owned) combat.CaptureChargeNativeRule(shell, rule, Kingmaker.Game.Instance?.AbilityExecutor);
                if (owned) MountedChargeAdmissionFault.FireNativeAction("before-rule");
                var result = Kingmaker.RuleSystem.Rulebook.Trigger(rule);
                if (owned) MountedChargeAdmissionFault.FireNativeAction("after-rule");
                return result;
            }

            internal static void NativeMountMovementInterruptedPrefix(UnitEntityView __instance, out UnitUseAbility __state)
            {
                __state = PatchBridge.NativeControls?.CaptureNativeMountApproachInterruption(__instance);
            }

            internal static void NativeMountMovementInterruptedPostfix(UnitEntityView __instance, UnitUseAbility __state)
            {
                PatchBridge.NativeControls?.CompleteNativeMountApproachInterruption(__instance, __state);
            }

            internal static void RelationshipControlAutoUsePostfix(Kingmaker.UnitLogic.Abilities.AbilityData __instance, ref bool __result)
            {
                if (PatchBridge.NativeControls != null && PatchBridge.NativeControls.IsPlayerOnlyRelationshipControl(__instance))
                    __result = false;
            }

            internal static void CommandInterruptPrefix(UnitCommand __instance)
            {
                PatchBridge.CombatFor(__instance?.Executor)?.ObserveCommandInterrupt(__instance);
            }

            internal static bool PairedCommandInterruptPrefix(UnitCommands __instance, UnitCommand.CommandType type, bool interruptPaired)
            {
                return PatchBridge.CombatFor(__instance)?.PreservesApproachParent(__instance, type, interruptPaired) != true;
            }

            internal static bool MountedAttackApproachPrefix(UnitCommand __instance)
            {
                if (!ChargeExecutionPrefix(__instance)) return false;
                // The pair command owns its mount Move slot and drives it through
                // the existing native/off-executor movement paths. Running the
                // base approach too would stop that move or start rider navigation.
                var pairAttack = __instance as MountedPairAttackCommand;
                if (pairAttack != null)
                {
                    // MMR-05 (review R3-F1): native ticks an unstarted command's approach while its start waits; the pair
                    // command's approach is its own delegated mount move.
                    // The horse striker's own native approach runs only when the command asks for it.
                    return !pairAttack.IsStarted && pairAttack.TickPreStartApproach();
                }
                // Sprint 3 (TRAP-01, SPELL-01): the rider's own unstarted native ability or interaction is
                // approached by the mount. The driver runs the engine's own OnTickApproaching first and skips only the
                // native rider approach; in range it returns false and the native code starts the command as usual.
                var carrier = PatchBridge.CombatFor(__instance?.Executor);
                if (carrier != null && carrier.Interactions.Tick(__instance, IsRelationshipControlShell(__instance))) return false;
                return true;
            }

            // The rider uses an object: the mount is needed no longer, and what a door does to the ground is the pair's to settle.
            internal static bool ObjectUsePrefix(UnitInteractWithObject __instance, ref UnitCommand.ResultType __result)
            {
                if (PatchBridge.CombatFor(__instance.Executor)?.Interactions.BeginUse(__instance) != false) return true;
                __result = UnitCommand.ResultType.Fail;
                return false;
            }

            internal static void ObjectUsePostfix(UnitInteractWithObject __instance, UnitCommand.ResultType __result) =>
                PatchBridge.CombatFor(__instance.Executor)?.Interactions.EndUse(__instance, __result == UnitCommand.ResultType.Success);

            private static bool IsRelationshipControlShell(UnitCommand command)
            {
                var controls = PatchBridge.NativeControls;
                return controls != null &&
                    (controls.OwnsUnsettledRelationshipShell(command) ||
                     controls.IsPlayerOnlyRelationshipControl((command as UnitUseAbility)?.Spell));
            }

            internal static bool MountedAttackTargetPrefix(UnitAttack __instance, ref bool __result)
            {
                var mounted = __instance as MountedPairAttackCommand;
                if (mounted == null) return true;
                __result = mounted.ValidateNativeSequenceTarget();
                return false;
            }

            internal static void NativeMovementTickPostfix(TurnController __instance)
            {
                if (!PointerController.SimulatingClick) PatchBridge.UnifiedTurn?.ObserveNativeMovement(__instance);
            }

            internal static void NativeActionCostPostfix(UnitCommand command)
            {
                if (!PointerController.SimulatingClick) PatchBridge.UnifiedTurn?.ObserveNativeActionCost(command);
            }

            internal static void NativeMovementCommandEndPostfix(TurnController __instance, UnitCommand command)
            {
                if (!PointerController.SimulatingClick && command?.Executor == __instance.Unit)
                    PatchBridge.UnifiedTurn?.ObserveNativeMovement(__instance);
            }

            internal static void AnimationTickPrefix(UnitAnimationManager __instance)
            {
                MountedAnimationAdapter.ApplyNaturalHorseGait(__instance, PatchBridge.HorseCompanion?.HorseUnit);
                (PatchBridge.World?.ForActor(__instance?.View?.EntityData)?.Animation ??
                    (PatchBridge.World == null ? PatchBridge.Animation : null))?.RestoreExactDelegatedMountLocomotion(__instance);
            }

            internal static void AttackAnimationPostfix(AttackHandInfo __instance)
            {
                if (PatchBridge.World == null) PatchBridge.Animation?.SupplyExactHorsePrimaryAnimation(__instance);
                else PatchBridge.World.Visit(pair => pair.Animation.SupplyExactHorsePrimaryAnimation(__instance));
            }

            internal static void DollRoomIkSetupPrefix(IKController __instance)
            {
                if (PatchBridge.World == null) PatchBridge.DollRoomIk?.BindExactMountedRiderIfRequired(__instance);
                else PatchBridge.World.Visit(pair => pair.DollRoomIk.BindExactMountedRiderIfRequired(__instance));
            }

            internal static void DollRoomFbbikPrefix(IKController __instance, out MountedDollRoomIkAdapter __state)
            {
                __state = null;
                var candidates = PatchBridge.Pairs?.Select(pair => pair.DollRoomIk) ?? new[] { PatchBridge.DollRoomIk };
                foreach (var adapter in candidates)
                    if (adapter?.BeginExactFbbikObservation(__instance) == true) { __state = adapter; break; }
            }

            internal static void DollRoomFbbikPostfix(MountedDollRoomIkAdapter __state)
            {
                __state?.CompleteExactFbbikObservation(true);
            }

            internal static void ChooseNextUnitPostfix(CombatController __instance)
            {
                PatchBridge.UnifiedTurn?.HandleChooseNextUnit(__instance);
            }

            internal static void CombatControllerTickPostfix(CombatController __instance)
            {
                PatchBridge.UnifiedTurn?.HandleCombatControllerTickCompleted(__instance);
            }

            internal static bool TurnPreparePrefix(TurnController __instance, out bool __state)
            {
                __state = PatchBridge.Persistence?.CombatRestorationPending != true &&
                    (PatchBridge.UnifiedTurn == null || PatchBridge.UnifiedTurn.HandleTurnPreparing(__instance));
                return __state;
            }

            internal static bool PairedEncounterPrefix(CombatController __instance, bool isPartyCombatStateChanged)
            {
                if (PatchBridge.Persistence?.BeforeCombatStart() == false) return false;
                if (PatchBridge.Persistence?.CombatRestorationPending != true)
                    PatchBridge.UnifiedTurn?.BeginNativeEncounter(__instance, isPartyCombatStateChanged);
                return true;
            }
            internal static void PairedEncounterPostfix() => PatchBridge.Persistence?.TryRestoreCombat();
            internal static bool ChargeModeBoundaryPrefix(CombatController __instance, bool enabled, out bool __state)
            {
                __state = false;
                if (!MountedCombatController.NativeModeChanges(__instance, enabled)) return true;
                __state = PatchBridge.Combat?.AdmitChargeNativeBoundary(__instance, MountedChargeBoundaryKind.Mode, enabled) ?? true;
                return __state;
            }
            internal static void ChargeModeBoundaryPostfix(bool enabled, bool __state)
            {
                if (__state) PatchBridge.Combat?.CompleteChargeNativeMode(enabled);
                if (!enabled) PatchBridge.Defense?.ObserveMode();
            }
            internal static bool ChargeCombatBoundaryPrefix(CombatController __instance, bool inCombat)
            {
                var admitted = PatchBridge.Combat?.AdmitChargeNativeBoundary(__instance, MountedChargeBoundaryKind.PartyCombat, inCombat) ?? true;
                if (OrdinaryEncounterBoundary(__instance))
                {
                    if (admitted) PatchBridge.UnifiedTurn?.SettleOldTurn();
                    else if (!inCombat) PatchBridge.UnifiedTurn?.CompleteNativeEncounterEnd();
                }
                return admitted;
            }
            // The guards of the mod's own update, for native's controller of this world.
            private static bool OrdinaryEncounterBoundary(CombatController controller)
            {
                var persistence = PatchBridge.Persistence;
                return ReferenceEquals(controller, Kingmaker.Game.Instance?.TurnBasedCombatController) && persistence?.LoadingWorld != true &&
                    persistence?.SaveSuspended != true && persistence?.AreaTransitionPending != true && persistence?.CombatRestorationPending != true;
            }
            internal static bool ChargeTransitionTickPrefix() => PatchBridge.Combat?.ChargeNativeBoundaryPending != true;
            internal static bool CombatControllerTickPrefix() => ChargeTransitionTickPrefix() && (PatchBridge.Persistence?.BeforeCombatTick() ?? true);
            internal static void PairedWaitingPostfix(TurnController __instance, ref bool __result) =>
                PatchBridge.UnifiedTurn?.ExtendPairedWaiting(__instance, ref __result);
            internal static void PairedForfeitPrefix(TurnController __instance, bool setCooldowns) => PatchBridge.UnifiedTurn?.ForfeitPairedActivation(__instance, setCooldowns);
            internal static void PairedModeExitPrefix(CombatController __instance)
            {
                if (PatchBridge.Persistence?.LoadingWorld != true) PatchBridge.UnifiedTurn?.BeforeNativeModeExit(__instance);
            }
            internal static bool PairedActorRemovalPrefix(CombatController __instance, UnitEntityData unit)
            {
                if (PatchBridge.Combat?.AdmitChargeActorRemoval(__instance, unit) == false) return false;
                PatchBridge.UnifiedTurn?.BeforePairedActorRemoval(unit);
                return true;
            }
            internal static void PairedTickPrefix(TurnController __instance) => PatchBridge.UnifiedTurn?.TickPairedNativeState(__instance);
            internal static void PairedTickPostfix(TurnController __instance) => PatchBridge.UnifiedTurn?.MarkSeatAfterStep(__instance);
            internal static bool PairedInputPredictionPrefix(TurnController __instance) =>
                PatchBridge.UnifiedTurn?.PrepareNativeInputPrediction(__instance) ?? true;
            internal static bool PairedIgnoreClickPrefix(TurnController __instance, ref bool __result) =>
                PatchBridge.UnifiedTurn == null || PatchBridge.UnifiedTurn.ShouldRunNativeIgnoreClick(__instance, ref __result);
            // Only native's final path test can drop an otherwise current
            // prediction. Carry its selected Standard in a method local, never
            // on the pair or across calls. Early returns have no such proof.
            internal static IEnumerable<CodeInstruction> PairedIgnoreClickTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
            {
                var code = instructions.ToList();
                bool Native(CodeInstruction i, int token) => i.operand is MethodInfo m &&
                    m.Module == typeof(TurnController).Module && m.MetadataToken == token;
                var point = code.FindIndex(i => Native(i, 0x06002781));
                var path = code.FindIndex(i => Native(i, 0x06007018));
                // A foreign veto combined with IsCurrentPathForPoint is not a
                // path rejection. Leave that entire body to its owner.
                if (point < 1 || path <= point || path + 8 != code.Count ||
                    code.FindLastIndex(i => Native(i, 0x06002781)) != point || code.FindLastIndex(i => Native(i, 0x06007018)) != path ||
                    code[point].opcode != OpCodes.Callvirt || code[path].opcode != OpCodes.Callvirt ||
                    code[point].labels.Count != 0 || code[point].blocks.Count != 0 ||
                    code[point - 1].opcode != OpCodes.Ldloc_3 || code[path + 1].opcode != OpCodes.Dup ||
                    (code[path + 2].opcode != OpCodes.Brtrue_S && code[path + 2].opcode != OpCodes.Brtrue) ||
                    !(code[path + 2].operand is Label label) || !code[path + 5].labels.Contains(label) ||
                    code[path + 3].opcode != OpCodes.Ldstr || code[path + 4].opcode != OpCodes.Call || !Native(code[path + 4], 0x0600702A) ||
                    code[path + 5].opcode != OpCodes.Ldc_I4_0 || code[path + 6].opcode != OpCodes.Ceq || code.Last().opcode != OpCodes.Ret)
                    return code;
                // The predicate must dominate the rejection. A foreign branch
                // (including a switch) must not supply the value at the return.
                for (var i = path + 1; i < code.Count; i++)
                    if (code[i].blocks.Count != 0 || code[i].labels.Count != (i == path + 5 ? 1 : 0)) return code;
                foreach (var edge in code)
                    if (edge != code[path + 2] && (label.Equals(edge.operand) ||
                        edge.operand is Label[] labels && labels.Contains(label))) return code;

                var local = generator.DeclareLocal(typeof(UnitAttack));
                var flags = BindingFlags.NonPublic | BindingFlags.Static;
                var capture = typeof(MountedPairTurnParticipant).GetMethod(nameof(MountedPairTurnParticipant.CaptureClickAttack), flags);
                var decide = typeof(PatchMethods).GetMethod(nameof(PairedIgnoreClickPostfix), flags);
                var output = new List<CodeInstruction> { new CodeInstruction(OpCodes.Ldnull), new CodeInstruction(OpCodes.Stloc, local) };
                for (var index = 0; index < code.Count; index++)
                {
                    var instruction = code[index];
                    if (index == point)
                    {
                        output.Add(new CodeInstruction(OpCodes.Dup));
                        output.Add(new CodeInstruction(OpCodes.Ldarg_0));
                        output.Add(new CodeInstruction(OpCodes.Call, capture));
                        output.Add(new CodeInstruction(OpCodes.Stloc, local));
                    }
                    if (instruction.opcode == OpCodes.Ret)
                    {
                        var turn = new CodeInstruction(OpCodes.Ldarg_0);
                        turn.labels.AddRange(instruction.labels);
                        turn.blocks.AddRange(instruction.blocks);
                        output.Add(turn);
                        output.Add(index == code.Count - 1 ? new CodeInstruction(OpCodes.Ldloc, local) : new CodeInstruction(OpCodes.Ldnull));
                        output.Add(new CodeInstruction(OpCodes.Call, decide));
                        output.Add(new CodeInstruction(OpCodes.Ret));
                    }
                    else output.Add(instruction);
                }
                return output;
            }

            internal static bool PairedIgnoreClickPostfix(bool ignored, TurnController context, UnitAttack selected)
            {
                PatchBridge.UnifiedTurn?.AdmitPairedAttackClick(context, ref ignored, selected);
                return ignored;
            }
            internal static bool PairedPreserveSelection(TurnController turn) => PatchBridge.UnifiedTurn?.PreservePartnerSelection(turn) ?? false;
            internal static TurnController PairedInputContext(TurnController turn) => PatchBridge.UnifiedTurn?.SelectedNativeInputContext(turn) ?? turn;
            internal static UnitEntityData PairedPathInputUnit() =>
                PairedInputContext(Kingmaker.Game.Instance.TurnBasedCombatController.CurrentTurn)?.Unit ?? CombatController.CurrentUnit;
            internal static TurnController PairedVmContext(object viewModel) => PairedInputContext(Kingmaker.Game.Instance.TurnBasedCombatController.CurrentTurn);
            internal static TurnController PairedMovementContext(TurnController turn) => PatchBridge.UnifiedTurn?.PairedMovementContext(turn) ?? turn;
            internal static UnitEntityData PairedPathMovementUnit() =>
                PairedMovementContext(Kingmaker.Game.Instance.TurnBasedCombatController.CurrentTurn)?.Unit ?? CombatController.CurrentUnit;
            internal static Kingmaker.TurnBasedMode.Controllers.CombatAction.ActionState PairedPathPredictionState(
                Kingmaker.TurnBasedMode.Controllers.CombatAction action) =>
                PatchBridge.UnifiedTurn?.PairedMovementPredictionState(action, action.PredictionState) ?? action.PredictionState;
            // The pair's travel runs on the mount while the rider is selected; its destination is the selected command's.
            internal static bool PairedPrimaryMarker(List<UnitEntityData> selected, UnitEntityData key)
            {
                if (selected.Contains(key)) return true;
                var owner = PatchBridge.Owner(key);
                return owner != null && owner.State == RelationshipState.Mounted && owner.PairOwner?.Mount == key &&
                    selected.Contains(owner.PairOwner.Rider);
            }
            internal static bool PairedActionContextActor(UnitEntityData actor) => PatchBridge.UnifiedTurn?.IsNativeActionContextActor(actor) ?? actor.IsCurrentUnit();
            internal static TurnController PairedActorActionContext(CombatController controller, UnitEntityData actor) =>
                PatchBridge.UnifiedTurn?.NativeActorActionContext(controller.CurrentTurn, actor) ?? controller.CurrentTurn;
            internal static void PairedCanDelayPostfix(TurnController __instance, ref bool __result)
            {
                if (__result && PatchBridge.UnifiedTurn != null) __result = PatchBridge.UnifiedTurn.CanDelayPaired(__instance);
            }
            internal static bool PairedDelayPrefix(TurnController __instance, UnitEntityData delayTarget) =>
                PatchBridge.UnifiedTurn == null || PatchBridge.UnifiedTurn.BeginPairedDelay(__instance, delayTarget);
            internal static bool IsPairedResume(TurnController turn) => PatchBridge.UnifiedTurn != null && PatchBridge.UnifiedTurn.IsPairedResume(turn);
            internal static void PairedEndPostfix(TurnController __instance) => PatchBridge.UnifiedTurn?.FinishPairedActivation(__instance);
            internal static void PairedPhaseChanged(TurnController turn) => PatchBridge.UnifiedTurn?.SynchronizePartnerPhase(turn);
            internal static bool SkipPairedCandidate(CombatController.TBUnitInfo candidate) =>
                PatchBridge.UnifiedTurn != null && PatchBridge.UnifiedTurn.SuppressPairedCandidate(candidate);
            internal static bool IsPartnerContext(TurnController turn) => PatchBridge.UnifiedTurn != null && PatchBridge.UnifiedTurn.IsPartnerContext(turn);
            internal static bool PairedActorEligible(UnitEntityData actor, UnitCommand command) =>
                PatchBridge.UnifiedTurn == null ? actor.IsCurrentUnit() : PatchBridge.UnifiedTurn.NativeActorEligibleForCommand(actor, command);
            internal static bool PairedActivity(TurnController turn) =>
                PatchBridge.UnifiedTurn == null ? turn.IsActed() : PatchBridge.UnifiedTurn.HasPairedActivity(turn);
            internal static bool PairedProneActor(UnitEntityData actor) =>
                PatchBridge.UnifiedTurn == null ? actor.IsCurrentUnit() : PatchBridge.UnifiedTurn.IsPairedProneActor(actor);
            internal static float PairedReadiness(UnitEntityData actor) =>
                PatchBridge.UnifiedTurn == null ? actor.GetTimeToNextTurn() : PatchBridge.UnifiedTurn.PairedNativeReadiness(actor);
            internal static void PairedStandardEndWrite(UnitCombatState.Cooldowns cooldown, float value) =>
                cooldown.StandardAction = PatchBridge.UnifiedTurn?.NativeCompletionValue(cooldown, cooldown.StandardAction, value) ?? value;
            internal static void PairedStandardFinalWrite(UnitCombatState.Cooldowns cooldown, float value) =>
                cooldown.StandardAction = PatchBridge.UnifiedTurn?.NativeFinalStandardValue(cooldown, cooldown.StandardAction, value) ?? value;
            internal static void PairedMoveEndWrite(UnitCombatState.Cooldowns cooldown, float value) =>
                cooldown.MoveAction = PatchBridge.UnifiedTurn?.NativeCompletionValue(cooldown, cooldown.MoveAction, value) ?? value;
            internal static void PairedSwiftEndWrite(UnitCombatState.Cooldowns cooldown, float value) =>
                cooldown.SwiftAction = PatchBridge.UnifiedTurn?.NativeCompletionValue(cooldown, cooldown.SwiftAction, value) ?? value;
            internal static void PairedPreparationConfusion(UnitConfusionController controller, TurnController turn)
            {
                if (PatchBridge.UnifiedTurn == null) controller.Tick();
                else PatchBridge.UnifiedTurn.TickPreparationConfusion(controller, turn);
            }
            internal static bool PairedBuffTimerActor(UnitEntityData current, UnitEntityData actor) =>
                ReferenceEquals(current, actor) ||
                (PatchBridge.Persistence?.CombatRestorationPending != true &&
                    PatchBridge.UnifiedTurn?.OwnsPartnerRoundEffects(current, actor) == true);
            internal static IEnumerable<CodeInstruction> PairedBuffTimerTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.BuffTimerEligibility(instructions, Hook(nameof(PairedBuffTimerActor)));
            private static MethodInfo Hook(string name) => typeof(PatchMethods).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
            internal static void MountedCombatDefense(Kingmaker.RuleSystem.Rules.RuleAttackRoll roll) => PatchBridge.Defense?.ResolveAttack(roll);
            internal static IEnumerable<CodeInstruction> MountedCombatDefenseTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.AttackRollResolved(instructions, Hook(nameof(MountedCombatDefense)));
            internal static IEnumerable<CodeInstruction> CavalierRollTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
                CavalierPatchPolicy.Change(instructions, original, code => PairedActivationTranspilers.CavalierRoll(code, Hook(nameof(CavalierRoll))));

            internal static IEnumerable<CodeInstruction> CavalierClassLevelTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
                CavalierPatchPolicy.Change(instructions, original, code => ClassReads(code, true));
            internal static IEnumerable<CodeInstruction> CavalierClassBoonTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
                CavalierPatchPolicy.Change(instructions, original, code => ClassReads(code, false));

            private static IEnumerable<CodeInstruction> ClassReads(IEnumerable<CodeInstruction> instructions, bool level)
            {
                var field = typeof(Kingmaker.Blueprints.Root.ProgressionRoot).GetField("CharacterClasses");
                var view = typeof(CavalierClassList).GetMethod(level ? nameof(CavalierClassList.With) : nameof(CavalierClassList.Without),
                    BindingFlags.NonPublic | BindingFlags.Static);
                int reads = 0;
                foreach (var instruction in instructions)
                {
                    yield return instruction;
                    if (instruction.opcode != OpCodes.Ldfld || field == null || field.MetadataToken != 0x04006218 ||
                        !field.Equals(instruction.operand)) continue;
                    // ApplyHitPoints is static. Argument zero is the native LevelUpState.
                    if (level) yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, view);
                    reads++;
                }
                if (reads != (level ? 2 : 1)) throw new InvalidOperationException("Unexpected number of native class-list reads: " + reads);
            }
            internal static void CavalierClassAdmission(Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectClass __instance, ref bool __result)
            {
                var prior = __result;
                if (__result) __result = CavalierLevelSessions.Admits(__instance);
                CavalierLevelSessions.CheckObserved?.Invoke(__instance, prior, __result);
            }
            internal static bool CavalierClassRowPrefix(Kingmaker.UI.LevelUp.CharacterBuildController __instance, Kingmaker.Blueprints.Classes.BlueprintCharacterClass characterClass)
            {
                try { return CavalierLevelSessions.Takes(__instance, characterClass); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Cavalier class rows", error); return false; }
            }
            internal static bool CavalierClassPadRowPrefix(Kingmaker.UI._ConsoleUI.CharGen.Phases.Class.CharGenClassPhaseVM __instance, Kingmaker.Blueprints.Classes.BlueprintCharacterClass charClass)
            {
                try { return CavalierLevelSessions.Takes(__instance, charClass); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Cavalier class rows", error); return false; }
            }

            internal static void CavalierBonusFeatUnfinished(Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState __instance, ref bool __result)
            {
                if (!__result) __result = CavalierCombatSelection.Unfinished(__instance);
            }

            internal static void CavalierBonusFeatCheck(Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectFeature __instance, Kingmaker.UnitLogic.Class.LevelUp.LevelUpState state,
                Kingmaker.UnitLogic.UnitDescriptor unit, ref bool __result)
            {
                if (__result) __result = CavalierMountedFeatSelection.Permits(__instance, state, unit);
            }

            // Only the one native call that computes the damage values is wrapped, so no other patch of the method, whatever its kind,
            // priority or order, runs while the charge's temporary multiplier stands.
            internal static IEnumerable<CodeInstruction> CavalierCalculationTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original) => CavalierPatchPolicy.Change(instructions, original, Calculation);
            private static IEnumerable<CodeInstruction> Calculation(IEnumerable<CodeInstruction> instructions)
            {
                var native = typeof(List<Kingmaker.RuleSystem.Rules.Damage.DamageValue>).GetMethod("InsertRange");
                var body = instructions.ToList();
                var calls = body.Where(instruction => Equals(instruction.operand, native)).ToList();
                if (calls.Count != 1) throw new InvalidOperationException("RuleCalculateDamage.OnTrigger no longer computes its values in one InsertRange call (found " + calls.Count + ").");
                var at = body.IndexOf(calls[0]);
                var rule = new CodeInstruction(OpCodes.Ldarg_0) { labels = calls[0].labels };
                calls[0].labels = new List<Label>();
                calls[0].opcode = OpCodes.Call;
                calls[0].operand = Hook(nameof(CavalierCalculate));
                body.Insert(at, rule);
                return body;
            }

            internal static void CavalierCalculate(List<Kingmaker.RuleSystem.Rules.Damage.DamageValue> values, int index,
                IEnumerable<Kingmaker.RuleSystem.Rules.Damage.DamageValue> computed, Kingmaker.RuleSystem.Rules.Damage.RuleCalculateDamage rule)
            {
                CavalierQualifyingStrike strike = null;
                var done = false;
                try { strike = CavalierCapstoneCharge.Calculating(rule); }
                catch (Exception error) { CavalierChallengeService.Report("The charge multiplier failed: " + error); }
                try
                {
                    values.InsertRange(index, computed);
                    done = true;
                }
                finally
                {
                    try { if (strike != null) CavalierCapstoneCharge.Calculated(rule, strike, done); }
                    catch (Exception error) { CavalierChallengeService.Report("The charge multiplier was not cleared: " + error); }
                }
            }

            // Two exact places of the native rule: its one die, and the statistic it sets after it. Both or neither.
            internal static IEnumerable<CodeInstruction> CavalierSaveTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase original) => CavalierPatchPolicy.Change(instructions, original, Save);
            private static IEnumerable<CodeInstruction> Save(IEnumerable<CodeInstruction> instructions)
            {
                var body = instructions.ToList();
                int At(MethodInfo native)
                {
                    var at = body.FindIndex(instruction => Equals(instruction.operand, native));
                    return body.FindLastIndex(instruction => Equals(instruction.operand, native)) == at ? at : -1;
                }
                var settled = At(typeof(Kingmaker.RuleSystem.Rules.RuleSavingThrow).GetProperty("StatValue").GetSetMethod(true));
                var die = At(typeof(Kingmaker.RuleSystem.RulebookEvent.Dice).GetProperty("D20").GetGetMethod());
                if (die < 0 || settled < die)
                    throw new InvalidOperationException("The native saving throw is not in its known form; Danger Ward rerolls no save.");
                body.InsertRange(settled + 1, new[] { new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Call, typeof(CavalierSaveReroll).GetMethod("Settled", BindingFlags.Static | BindingFlags.NonPublic)) });
                body.Insert(die, new CodeInstruction(OpCodes.Ldarg_0) { labels = body[die].labels });
                body[die + 1].labels = new List<Label>();
                body[die + 1].operand = typeof(CavalierSaveReroll).GetMethod("Roll", BindingFlags.Static | BindingFlags.NonPublic);
                return body;
            }

            internal static bool ApplyChargeArmor(Kingmaker.UnitLogic.FactLogic.AddStatBonus __instance) =>
                CavalierChargeEffects.ApplyStockArmor(__instance);

            internal static void CavalierRoll(Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonus bonus, RuleAttackRoll roll) =>
                CavalierChargeEffects.Delivering?.Contribute(bonus, roll);
            internal static IEnumerable<CodeInstruction> PairedSelectorTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.Selector(instructions, Hook(nameof(SkipPairedCandidate)));
            internal static IEnumerable<CodeInstruction> PairedEligibilityTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.ActorEligibility(instructions, Hook(nameof(PairedActorEligible)), true);
            internal static IEnumerable<CodeInstruction> PairedProneTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.ActorEligibility(instructions, Hook(nameof(PairedProneActor)), false);
            internal static IEnumerable<CodeInstruction> PairedReadinessTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.Readiness(instructions, Hook(nameof(PairedReadiness)));
            internal static bool PairedConditionActor(UnitEntityData actor, UnitCommand command) =>
                PatchBridge.UnifiedTurn?.IsNativeConditionCommandActor(actor, command) ?? actor.IsCurrentUnit();
            internal static void PairedConditionForfeit(TurnController context, bool setCooldowns, UnitCommand command)
            {
                if (PatchBridge.UnifiedTurn == null) context.ForceToEnd(setCooldowns);
                else PatchBridge.UnifiedTurn.ForfeitNativeConditionActor(context, setCooldowns, command);
            }
            internal static void PairedForfeitPhase(TurnController context)
            {
                if (PatchBridge.UnifiedTurn?.CompleteNativeConditionForfeit(context) != true)
                    UnifiedMountedTurnCoordinator.CompleteNativeForfeitPhase(context);
            }
            internal static IEnumerable<CodeInstruction> PairedConditionActionTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.ActorConditionAction(instructions, Hook(nameof(PairedConditionActor)), Hook(nameof(PairedConditionForfeit)));
            internal static IEnumerable<CodeInstruction> PairedForfeitDebtTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.ActorForfeitPhase(
                    PairedActivationTranspilers.CompletionDebt(instructions, Hook(nameof(PairedStandardEndWrite)), Hook(nameof(PairedMoveEndWrite)), Hook(nameof(PairedSwiftEndWrite)), true),
                    Hook(nameof(PairedForfeitPhase)));
            internal static IEnumerable<CodeInstruction> PairedEndDebtTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationTranspilers.CompletionDebt(instructions, Hook(nameof(PairedStandardFinalWrite)), Hook(nameof(PairedMoveEndWrite)), Hook(nameof(PairedSwiftEndWrite)), false);
            internal static IEnumerable<CodeInstruction> PairedPreparationTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator) =>
                PairedActivationTranspilers.Preparation(instructions, generator, Hook(nameof(IsPartnerContext)), Hook(nameof(PairedPreparationConfusion)), Hook(nameof(IsPairedResume)));
            internal static IEnumerable<CodeInstruction> PairedActivityTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator) =>
                PairedActivationControlTranspilers.TickInput(
                    PairedActivationTranspilers.PreparingActivity(instructions, Hook(nameof(PairedActivity)), Hook(nameof(PairedPhaseChanged))),
                    generator, Hook(nameof(PairedPreserveSelection)), Hook(nameof(PairedInputContext)));
            internal static IEnumerable<CodeInstruction> PairedControllerInputTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.ControllerInput(instructions, Hook(nameof(PairedInputContext)));
            internal static IEnumerable<CodeInstruction> PairedVmConstructorTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.ViewModelContext(instructions, Hook(nameof(PairedVmContext)), 6);
            internal static IEnumerable<CodeInstruction> PairedVmReaderTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.ViewModelContext(instructions, Hook(nameof(PairedVmContext)), 1);
            internal static IEnumerable<CodeInstruction> PairedFullAttackInputTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.FullAttackRestriction(instructions, Hook(nameof(PairedActionContextActor)), Hook(nameof(PairedActorActionContext)));
            internal static IEnumerable<CodeInstruction> PairedPathUnitTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.PathUnitReads(instructions, Hook(nameof(PairedPathInputUnit)), 1);
            internal static IEnumerable<CodeInstruction> PairedPathSettingsTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.PredictionStateReads(PairedActivationControlTranspilers.PathUnitReads(
                    PairedActivationControlTranspilers.ControllerInput(instructions, Hook(nameof(PairedMovementContext))),
                    Hook(nameof(PairedPathMovementUnit)), 2), Hook(nameof(PairedPathPredictionState)), 2);
            internal static IEnumerable<CodeInstruction> PairedPrimaryMarkerTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.SelectedMarker(instructions, Hook(nameof(PairedPrimaryMarker)));
            // The mount's private ActionsState reads the mount's own movement range; every other state keeps its reader.
            internal static TurnController PairedActionsStateOwner(TurnController current, Kingmaker.TurnBasedMode.ActionsState states) =>
                PatchBridge.UnifiedTurn?.ActionsStateContext(states) ?? current;
            internal static TurnController PairedPathStatesOwner(TurnController current, Kingmaker.TurnBasedMode.ActionsState states) =>
                PatchBridge.UnifiedTurn?.ActionsStateContext(states) ?? PairedInputContext(current);
            internal static IEnumerable<CodeInstruction> PairedActionsStateOwnerTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.ActionsStateOwnerReads(instructions, Hook(nameof(PairedActionsStateOwner)), 0, 5);
            internal static IEnumerable<CodeInstruction> PairedPathStatesTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.PathUseReads(
                    PairedActivationControlTranspilers.ActionsStateOwnerReads(instructions, Hook(nameof(PairedPathStatesOwner)), 1, 1), Hook(nameof(RiderPathUse)));
            internal static float RiderPathUse(float metres, Kingmaker.TurnBasedMode.ActionsState states)
            {
                try { return PatchBridge.UnifiedTurn?.RiderPathUse(states, metres) ?? metres; }
                catch (Exception exception) { ReportPresentationFault("rider path cost", exception); return metres; }
            }
            // Native asks this once before it plans a full attack; its own refusals stand.
            internal static void RiderFullAttackRestrictionPostfix(UnitCombatState __instance, ref bool __result)
            {
                if (__result) return;
                try { __result = CombatController.IsInTurnBasedCombat() && PatchBridge.UnifiedTurn != null && PatchBridge.UnifiedTurn.RestrictsRiderFullAttack(__instance.Unit); }
                catch (Exception exception) { ReportPresentationFault("rider full-attack restriction", exception); }
            }
            internal static void RiderCursorPathPrefix(TurnController __instance, ref float? pathLength)
            {
                try { PatchBridge.UnifiedTurn?.AdjustRiderCursorPath(__instance, ref pathLength); }
                catch (Exception exception) { ReportPresentationFault("rider attack cursor", exception); }
            }
            internal static void RiderCursorPathPostfix(TurnController __instance, float? pathLength)
            {
                try { PatchBridge.UnifiedTurn?.ResolveRiderManualMode(__instance, pathLength); }
                catch (Exception exception) { ReportPresentationFault("rider attack mode", exception); }
                try { PatchBridge.UnifiedTurn?.ResolveRiderStep(__instance); }
                catch (Exception exception) { ReportPresentationFault("mount attack step", exception); }
            }
            internal static void PairedPathStatesPostfix(Kingmaker.TurnBasedMode.PathVisualizer __instance, Kingmaker.TurnBasedMode.ActionsState actionsState) =>
                PatchBridge.UnifiedTurn?.FillPairedMountStates(__instance, actionsState);
            internal static void PairedSlotActionPostfix(ref Kingmaker.TurnBasedMode.Controllers.CombatAction __result)
            {
                if (PatchBridge.UnifiedTurn != null) __result = PatchBridge.UnifiedTurn.PairedSlotAction(__result);
            }
            private static readonly FieldInfo SlotController = ExactSlotController();
            private static FieldInfo ExactSlotController()
            {
                var field = typeof(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelActionVM).GetField("Controller", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null || field.MetadataToken != 0x04003463) throw new MissingFieldException("PredictionPanelActionVM", "Controller exact token 04003463");
                return field;
            }
            private static Kingmaker.TurnBasedMode.ActionsState SlotStates(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelFullRoundActionVM slot) =>
                ((TurnController)SlotController.GetValue(slot)).ActionsStates;
            internal static Kingmaker.TurnBasedMode.Controllers.CombatAction PairedFullRoundMove(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelFullRoundActionVM slot)
            {
                var native = SlotStates(slot).Move;
                return PatchBridge.UnifiedTurn?.PairedSlotAction(native) ?? native;
            }
            internal static Kingmaker.TurnBasedMode.Controllers.CombatAction PairedFullRoundStandard(Kingmaker.UI._ConsoleUI.TurnBasedMode.PredictionPanelFullRoundActionVM slot)
            {
                var native = SlotStates(slot).Standard;
                return PatchBridge.UnifiedTurn?.PairedSlotAction(native) ?? native;
            }
            internal static IEnumerable<CodeInstruction> PairedFullRoundStatesTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.FullRoundSlotReads(instructions, Hook(nameof(PairedFullRoundMove)), Hook(nameof(PairedFullRoundStandard)), 9, 9);
            internal static IEnumerable<CodeInstruction> PairedFullRoundDistanceTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.FullRoundSlotReads(instructions, Hook(nameof(PairedFullRoundMove)), Hook(nameof(PairedFullRoundStandard)), 3, 3);
            internal static IEnumerable<CodeInstruction> PairedFullRoundTextTranspiler(IEnumerable<CodeInstruction> instructions) =>
                PairedActivationControlTranspilers.FullRoundSlotReads(instructions, Hook(nameof(PairedFullRoundMove)), Hook(nameof(PairedFullRoundStandard)), 4, 5);

            internal static void NativeRoundStatePrefix(UnitCombatState __instance)
            {
                PatchBridge.UnifiedTurn?.HandleNativeRoundState(__instance);
            }

            internal static void TurnPreparePostfix(TurnController __instance, bool __state)
            {
                if (__state) PatchBridge.UnifiedTurn?.HandleTurnPrepared(__instance);
            }

            internal static void ContinueActingPostfix(TurnController __instance, ref bool __result)
            {
                PatchBridge.UnifiedTurn?.ExtendTurnIfMountActionable(__instance, ref __result);
            }

            internal static void InitiativePrefix(RuleInitiativeRoll rule)
            {
                PatchBridge.UnifiedTurn?.MirrorInitiativeEvent(rule);
                PatchBridge.Defense?.ObserveFight(rule?.Initiator);
            }

            internal static void SortedUnitsPostfix(ref IEnumerable<UnitEntityData> __result)
            {
                PatchBridge.UnifiedTurn?.FilterTrackerSortedUnits(ref __result);
            }

            internal static void TrackerUpdatePrefix(out bool __state)
            {
                __state = PatchBridge.UnifiedTurn != null &&
                    PatchBridge.UnifiedTurn.BeginTrackerProjection();
            }

            internal static void TrackerUpdatePostfix(bool __state)
            {
                PatchBridge.UnifiedTurn?.EndTrackerProjection(__state);
                // Review of 292cd23c (R1): a rebuilt tracker keeps KMC's redirect only while its exact entry and pair hold.
                try { PatchBridge.Presentation?.ValidateHoverLease("tracker-rebuilt"); }
                catch (Exception exception) { ReportPresentationFault("folded mount hover validation", exception); }
            }

            internal static void TickCommandTurnBasedPostfix(UnitCommand command, ref bool __result)
            {
                RuntimeAutomationHost.ObserveNativeTurnBasedCommandEligibility(command, __result);
                PatchBridge.UnifiedTurn?.AdmitExactMountCommand(command, ref __result);
            }

            // alpha.8 playtest (section 2): MountedAiSelectionPolicy over the exact native selection each toggle reads.
            private static readonly FieldInfo QuickBarAiSelection = ExactInstanceField(
                typeof(Kingmaker.UI.ActionBar.QuickBarButton).GetNestedType("<>c__DisplayClass25_0", BindingFlags.NonPublic), "selectedUnits", 0x0400813A);
            internal static long AiToggleProjectionCount;

            private static FieldInfo ExactInstanceField(Type type, string name, int token)
            {
                var field = type?.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return field != null && field.MetadataToken == token ? field : null;
            }

            private static UnitEntityData AiToggleRider(UnitEntityData unit) => PatchBridge.Owner(unit)?.AiToggleRider(unit);

            private static List<UnitEntityData> ProjectAiSelection(IEnumerable<UnitEntityData> selected)
            {
                try { return MountedAiSelectionPolicy.Project(selected, AiToggleRider); }
                catch (Exception) { return null; }
            }

            private static bool ToggleProjectedAi(IEnumerable<UnitEntityData> selected, string surface)
            {
                var projected = ProjectAiSelection(selected);
                if (projected == null) return true;
                var enable = !MountedAiSelectionPolicy.AllOn(projected, unit => unit.IsAIEnabled);
                foreach (var unit in projected) unit.IsAIEnabled = enable;
                AiToggleProjectionCount++;
                try
                {
                    PatchBridge.Logger?.Info("Party AI toggle read the mounted horse as its rider: surface=" + surface + "; enabled=" + enable + "; units=" +
                        string.Join(",", projected.Select(unit => unit.UniqueId).ToArray()) + ".");
                }
                catch (Exception) { }
                return false;
            }

            private static bool ProjectedAiState(IEnumerable<UnitEntityData> selected, ref bool result)
            {
                var projected = ProjectAiSelection(selected);
                if (projected == null) return true;
                result = MountedAiSelectionPolicy.AllOn(projected, unit => unit.IsAIEnabled);
                return false;
            }

            internal static bool AiSwitchClickPrefix() =>
                ToggleProjectedAi(Kingmaker.Game.Instance?.UI?.SelectionManager?.SelectedUnits, "action-bar");

            internal static bool AiSwitchStatePrefix(ref bool __result) =>
                ProjectedAiState(Kingmaker.Game.Instance?.UI?.SelectionManager?.SelectedUnits, ref __result);

            internal static bool QuickBarAiClickPrefix(object __instance) =>
                QuickBarAiSelection == null || ToggleProjectedAi(QuickBarAiSelection.GetValue(__instance) as List<UnitEntityData>, "quick-bar");

            internal static bool QuickBarAiStatePrefix(object __instance, ref bool __result) =>
                QuickBarAiSelection == null || ProjectedAiState(QuickBarAiSelection.GetValue(__instance) as List<UnitEntityData>, ref __result);

            // alpha.8 playtest (section 4): after native chose a non-attack cursor for a highlighted hostile in turn-based combat, the exact
            // selected rider's pair may show native's own attack cursor (MountedCombatController.PartnerAttackCursorAvailable).
            private static readonly MethodInfo NativeSetCursor = ExactInstanceMethod(typeof(Kingmaker.UI.CursorController), "SetCursor", 0x06002D7F);

            private static MethodInfo ExactInstanceMethod(Type type, string name, int token)
            {
                var method = type?.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == name &&
                    m.MetadataToken == token);
                return method;
            }

            internal static void PartnerAttackCursorPostfix(Kingmaker.UI.CursorController __instance, bool isUnitHighlighted, UnitEntityData unit)
            {
                try
                {
                    if (!isUnitHighlighted || unit == null || NativeSetCursor == null || !TurnBased.Controllers.CombatController.IsInTurnBasedCombat()) return;
                    var turn = Kingmaker.Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                    if (turn == null || turn.ActionsStates == null || turn.ActionsStates.IsAttack()) return;
                    var rider = Kingmaker.UI.Selection.SelectionManager.Instance?.SingleSelectedUnit;
                    var combat = PatchBridge.CombatFor(rider);
                    if (combat == null || !combat.PartnerAttackCursorAvailable(unit)) return;
                    var cursor = Kingmaker.Game.Instance.BlueprintRoot.Cursors.AttackCursor;
                    NativeSetCursor.Invoke(__instance, new object[] { cursor, null, false, false, null });
                    combat.ObservePartnerAttackCursor();
                }
                catch (Exception) { }
            }

            internal static bool SelectUnitPrefix(ref UnitEntityView unit, bool single)
            {
                var owner = PatchBridge.Owner(unit?.EntityData);
                return owner == null || owner.NormalizeSingleSelection(ref unit, single,
                    PatchBridge.UnifiedTurn?.MaySelectPairedPartner(unit?.EntityData) ?? false);
            }

            internal static void MultiSelectPrefix(ref IEnumerable<UnitEntityView> views)
            {
                if (PatchBridge.World == null)
                    PatchBridge.Service?.NormalizeMultiSelection(ref views,
                        PatchBridge.UnifiedTurn?.MaySelectPairedPartner(PatchBridge.Service?.Mount) ?? false);
                else foreach (var pair in PatchBridge.World.Pairs)
                    pair.Relationship.NormalizeMultiSelection(ref views,
                        PatchBridge.UnifiedTurn.MaySelectPairedPartner(pair.Relationship.Mount));
            }

            // Native Hold: the Stop/Hold cancellation, then the mount's Hold recorded as the player's when it is selected.
            internal static void HoldPrefix()
            {
                StopOrHoldPrefix(true);
                if (PointerController.SimulatingClick) return;
                if (PatchBridge.World == null) PatchBridge.Combat?.ObserveHoldInput();
                else PatchBridge.World.Visit(pair => pair.Combat.ObserveHoldInput());
            }

            private static void StopOrHoldPrefix(bool hold)
            {
                if (PointerController.SimulatingClick) { return; }
                if (PatchBridge.World == null)
                {
                    if (PatchBridge.Combat?.StopLeavesCharge() == true) return;
                    PatchBridge.Combat?.StopSelectedInput(hold); PatchBridge.Service?.ForwardStopOrHold();
                }
                else PatchBridge.World.Visit(pair =>
                {
                    if (pair.Combat.StopLeavesCharge()) return;
                    pair.Combat.StopSelectedInput(hold); pair.Relationship.ForwardStopOrHold();
                });
            }

            internal static void StopOrHoldPostfix()
            {
                if (PatchBridge.World == null) PatchBridge.Combat?.RestoreChargeAfterStop();
                else PatchBridge.World.Visit(pair => pair.Combat.RestoreChargeAfterStop());
            }

            // F4 (WORLD-02): the scope of one real (non-simulated) trap click. Native TryInteract runs the selected units'
            // InterruptMove loop synchronously inside it, after SelectUnit accepted an interactor.
            private static InteractionComponent trapClickInteraction;
            private static int trapClickFrame = -1;

            // Log only: a Direct interaction runs without a command, from the scenery click or from the object's icon.
            private static void ObserveDirectClick(InteractionComponent interaction, List<UnitEntityData> users)
            {
                try
                {
                    if (interaction == null || interaction.Type != InteractionType.Direct || users == null || PointerController.SimulatingClick ||
                        !interaction.CanInteract()) return;
                    // The unit native selects is not known here; the line is about the click, not its user.
                    foreach (var user in users)
                    {
                        if (PatchBridge.CombatFor(user)?.Interactions.Journal.ObserveDirect(user, interaction) == true) break;
                    }
                }
                catch (Exception error) { PatchBridge.Logger?.Exception("Direct interaction was not observed", error); }
            }

            // The icon and the gamepad: what they order is the player's, though the game does not mark it.
            internal static IEnumerable<CodeInstruction> PlayerInputTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
                InteractionOrderOrigin.MarkOrders(instructions, __originalMethod, message => PatchBridge.Logger?.Warning(message));

            internal static void InteractionIconPrefix(InteractionComponent ___m_InteractionComponent)
            {
                ObserveDirectClick(___m_InteractionComponent, Kingmaker.Game.Instance?.UI?.SelectionManager?.SelectedUnits);
            }

            internal static void TrapClickScopePrefix(InteractionComponent interaction, List<UnitEntityData> users, bool muteEvents)
            {
                if (!muteEvents) ObserveDirectClick(interaction, users);
                trapClickInteraction = interaction != null && MountedTrapGroupStopPolicy.OpensTrapClickScope(
                    interaction is DisableTrapInteractionComponent, interaction.HasVisibleTrap(), PointerController.SimulatingClick) ? interaction : null;
                trapClickFrame = UnityEngine.Time.frameCount;
            }

            internal static void TrapClickScopePostfix()
            {
                trapClickInteraction = null;
                trapClickFrame = -1;
            }

            // The trap click's own order then waits for the charge like any other.
            internal static void InterruptMovePrefix(UnitCommands __instance, out MountedCombatController __state)
            {
                __state = null;
                if (trapClickInteraction == null || PointerController.SimulatingClick) return;
                var combat = PatchBridge.CombatFor(__instance);
                if (combat?.StandChargeAside() == true) __state = combat;
            }

            internal static void InterruptMovePostfix(UnitCommands __instance, MountedCombatController __state)
            {
                __state?.RestoreChargeAfterStop();
                if (trapClickInteraction == null) return;
                var inside = MountedTrapGroupStopPolicy.IsAcceptedTrapClickScope(trapClickFrame >= 0, trapClickFrame, UnityEngine.Time.frameCount, true);
                var owner = PatchBridge.Owner(__instance);
                var rider = owner?.Rider;
                if (rider != null && ReferenceEquals(rider.Commands, __instance))
                    owner.ForwardTrapGroupStop(rider, inside, PointerController.SimulatingClick);
            }

            // F4 (WORLD-01): native GroupManager.Go re-initialises the party (every member removed, then re-added).
            internal static void PartyReinitPrefix() => NativePartyReinitScope.Enter();

            internal static void PartyReinitPostfix() => NativePartyReinitScope.Exit();

            // Stop additionally holds back the selected pair's automatic proposals (native Stop arms nothing itself).
            internal static void StopPrefix()
            {
                StopOrHoldPrefix(false);
                if (PointerController.SimulatingClick) { return; }
                if (PatchBridge.World == null) PatchBridge.Combat?.ObserveStopInput();
                else PatchBridge.World.Visit(pair => pair.Combat.ObserveStopInput());
            }

            internal static bool ContinuousMovePrefix(ref UnitEntityData executor)
            {
                if (PointerController.SimulatingClick) { return true; }
                var owner = PatchBridge.Owner(executor);
                // The stick leaves a charge that runs alone; held over, it drives the pair as soon as the charge is over.
                if (owner?.IsExactActivePairUnit(executor) == true && owner.CombatOwner?.ChargeUnderWay == true) return false;
                if (owner?.IsExactActivePairUnit(executor) == true)
                {
                    try { owner.EndRiderOrdersForContinuousDrive(); }
                    catch (Exception error) { ReportGroupPaceFault("Mounted stick movement: the rider's orders were not ended", error); }
                    owner.CombatOwner.CancelForStick("continuous movement replaced the active mounted combat intent");
                }
                return owner == null || owner.RouteContinuousMove(ref executor);
            }

            // Known issues sprint 3 continuation (M05): native Init installed its continuous agent on the executor's
            // view. For a pair's mount that agent is bound to this exact command and pair generation.
            internal static void ContinuousMovePostfix(UnitMoveContiniously __instance)
            {
                if (PointerController.SimulatingClick || __instance == null) { return; }
                try { PatchBridge.Owner(__instance.Executor)?.BindContinuousDrive(__instance); }
                catch (Exception error) { ReportGroupPaceFault("Mounted stick movement: the continuous agent was not bound", error); }
            }

            internal static void NativeCombatEndPrefix(out Dictionary<GameMountedRelationshipService, UnitEntityData> __state)
            {
                __state = new Dictionary<GameMountedRelationshipService, UnitEntityData>();
                var owners = PatchBridge.Pairs?.Select(pair => pair.Relationship) ?? new[] { PatchBridge.Service };
                foreach (var owner in owners)
                    if (owner != null) __state.Add(owner, owner.CaptureNativeCombatEndMount());
            }

            internal static void NativeCombatEndPostfix(CombatController __instance, Dictionary<GameMountedRelationshipService, UnitEntityData> __state)
            {
                var errors = new List<Exception>();
                foreach (var pair in __state)
                    try { pair.Key.CompleteNativeCombatEndMountLease(__instance, pair.Value); }
                    catch (Exception error) { errors.Add(error); }
                // Turn ownership does not depend on the AI lease above, nor on its success.
                try { if (!__instance.Initialized && OrdinaryEncounterBoundary(__instance)) PatchBridge.UnifiedTurn?.CompleteNativeEncounterEnd(); }
                catch (Exception error) { errors.Add(error); }
                if (errors.Count != 0) throw new AggregateException("Native combat-end restoration failed.", errors);
            }

            internal static bool ForcePlaceAboveGroundPrefix(UnitEntityView __instance)
            {
                return PatchBridge.Owner(__instance?.EntityData)?.TrySuppressRiderGroundPlacement(__instance) != true;
            }

            internal static bool UnitClickPrefix(
                UnityEngine.GameObject gameObject,
                int button,
                bool simulate,
                ref bool __result)
            {
                var selected = PatchBridge.World?.Selected;
                var input = PatchBridge.World == null ? PatchBridge.PlayerAction : selected?.PlayerActions;
                var combat = PatchBridge.World == null ? PatchBridge.Combat : selected?.Combat;
                var result = input?.TryHandleMountTargetClick(gameObject, button, simulate) ??
                    MountedCombatClickResult.NotHandled;
                if (result == MountedCombatClickResult.NotHandled)
                {
                    result = combat?.TryHandleUnitClick(gameObject, button, simulate) ??
                        MountedCombatClickResult.NotHandled;
                }
                if (result == MountedCombatClickResult.NotHandled)
                {
                    return true;
                }
                __result = result == MountedCombatClickResult.HandledAccepted;
                return false;
            }

            private static MethodInfo TerminalHook(string name) =>
                typeof(NativeCommandTerminalBranches).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);

            internal static IEnumerable<CodeInstruction> NativeTurnBasedTerminalTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator) =>
                NativeCommandTerminalBranches.TurnBased(instructions, generator, TerminalHook(nameof(NativeCommandTerminalBranches.CaptureCanAct)),
                    TerminalHook(nameof(NativeCommandTerminalBranches.TurnBasedForceFinish)));

            internal static IEnumerable<CodeInstruction> NativeTickTerminalTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator) =>
                NativeCommandTerminalBranches.Tick(instructions, generator, TerminalHook(nameof(NativeCommandTerminalBranches.ObserveShouldBeInterrupted)),
                    TerminalHook(nameof(NativeCommandTerminalBranches.InterruptAtStateSite)),
                    TerminalHook(nameof(NativeCommandTerminalBranches.InterruptAsSoonAsPossible)),
                    TerminalHook(nameof(NativeCommandTerminalBranches.CaptureCanAct)),
                    TerminalHook(nameof(NativeCommandTerminalBranches.InterruptAtRunningSite)));

            internal static IEnumerable<CodeInstruction> NativeAttackBanTranspiler(IEnumerable<CodeInstruction> instructions) =>
                NativeCommandTerminalBranches.AttackBan(instructions, TerminalHook(nameof(NativeCommandTerminalBranches.AttackBanTerm)));

            internal static IEnumerable<CodeInstruction> NativeRunScopeTranspiler(IEnumerable<CodeInstruction> instructions) =>
                MountedNativeRunScope.Transpile(instructions, typeof(MountedNativeRunScope).GetMethod(nameof(MountedNativeRunScope.ScopedRun),
                    BindingFlags.Static | BindingFlags.NonPublic));

            internal static IEnumerable<CodeInstruction> CannotAttackApproachTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator) =>
                MountedClickApproachTranspiler.CannotAttackApproachRun(instructions, generator, Hook(nameof(ClickApproachRouted)));

            // Known issues M04 closeout, review of b1a88b4e (R1, R2); Tabletop Rules Expansion startup repair. Guards the one
            // submission of the click command's local in native ClickUnitHandler.OnClick (MountedClickApproachTranspiler).
            // The cannot-attack approach a mounted rider was given is run, as the original command object, by the mount
            // through the ground-order lifecycle, and true is returned so the method's own submission is skipped. False
            // leaves that submission to run unchanged on the same container and command: native Run, or the Tabletop Rules
            // Expansion's firearm-order Submit with its input invocation when that mod has rewritten it. A fault leaves the
            // submission, unless it came after the command was already given to another unit (initialised once).
            // Routed commands are only an exact UnitMoveTo outside simulation; for one of those that mod's Submit carries no
            // firearm order and runs native Run on the container it is given, so the router's own native Run on the rider or
            // mount is the same submission that mod would have made there.
            internal static bool ClickApproachRouted(UnitCommands commands, UnitCommand cmd)
            {
                bool handled;
                try { handled = ClickApproachWaits(commands, cmd) || RouteRiderClickApproach(commands, cmd); }
                catch (Exception error) { ReportMarkerFault("Mounted click approach: the rider's order was left native", error); handled = false; }
                return handled || !(cmd == null || cmd.Executor == null || ReferenceEquals(cmd.Executor.Commands, commands));
            }

            // True: handled here (routed, or refused by the ground-order admission); the rider's Run of it never happens.
            private static bool RouteRiderClickApproach(UnitCommands commands, UnitCommand cmd)
            {
                var owner = PatchBridge.Owner(commands);
                var rider = owner?.Rider;
                var game = Kingmaker.Game.Instance;
                var sceneMayOwnRider = rider != null && (NativeSceneControl.IsUnderLiveSceneControl(rider) || game != null &&
                    MountedSceneContinuityPolicy.SceneActive(game.CutsceneLock, game.IsModeActive(Kingmaker.GameModes.GameModeType.Dialog),
                        game.IsModeActive(Kingmaker.GameModes.GameModeType.Cutscene)));
                if (!MountedDestinationMarkerPolicy.RoutesRiderClickApproach(owner != null && owner.State == RelationshipState.Mounted,
                        rider != null && ReferenceEquals(commands, rider.Commands), cmd != null && cmd.GetType() == typeof(UnitMoveTo),
                        cmd?.AiAction != null, true, PointerController.SimulatingClick, sceneMayOwnRider)) return false;
                var generation = owner.MountedPairGeneration;
                var mount = owner.Mount;
                // The hostile-click observation binds to the command the clicked unit's own Run carries (native order:
                // the click's request, then that Run). The rider's Run is not reached, so it is bound here, to this command.
                PatchBridge.CombatFor(commands)?.BindObservedStockRequest(commands, cmd);
                var unit = rider;
                var admitted = GroundCommandPrefix(ref unit);
                try
                {
                    if (!admitted) { }
                    else if (ReferenceEquals(unit, rider)) commands.Run(cmd);
                    else if (unit != null && ReferenceEquals(unit, mount) && owner.State == RelationshipState.Mounted &&
                        owner.MountedPairGeneration == generation)
                    {
                        // The original command: the open ground order recognises it by identity (native leaves its
                        // CreatedByPlayer false), so the watched move and the turn-based admission are this command.
                        PatchBridge.CombatFor(unit)?.BindGroundOrderClickApproach(cmd);
                        unit.Commands.Run(cmd);
                    }
                }
                finally { GroundCommandPostfix(unit); }
                RiderClickApproachRoutedCount++;
                try
                {
                    PatchBridge.Logger?.Info("Mounted cannot-attack click approach given to the pair: rider=" + rider.UniqueId + "; executor=" +
                        (cmd.Executor?.UniqueId ?? "none") + "; admitted=" + admitted + "; live=" + (cmd.Executor != null && !cmd.IsFinished) + ".");
                }
                catch (Exception) { }
                return true;
            }

            internal static long RiderClickApproachRoutedCount;

            // A fault in the closeout's marker hooks leaves native behaviour; reported once.
            private static readonly MountedBoundedFaultReport markerFault = new MountedBoundedFaultReport();
            private static void ReportMarkerFault(string message, Exception error) =>
                markerFault.Report((text, fault) => PatchBridge.Logger?.Exception(text, fault), message, error);

            internal static void RangedMovementPrefix(UnitMovementAgent __instance, out MountedRangedMovementService.MovementTick __state)
            {
                __state = MountedRangedMovementService.Current?.BeforeMovement(__instance) ?? default;
            }

            internal static void RangedMovementPostfix(UnitMovementAgent __instance, MountedRangedMovementService.MovementTick __state) =>
                MountedRangedMovementService.Current?.AfterMovement(__instance, __state);

            internal static bool MountMovementPrefix(
                UnitMovementAgent __instance,
                ref float deltaTime,
                ref bool __result)
            {
                bool result;
                if (PatchBridge.UnifiedTurn != null &&
                    PatchBridge.UnifiedTurn.TryMoveNativePreparationActor(__instance, ref deltaTime, out result))
                { __result = result; return false; }
                var combat = PatchBridge.CombatFor(__instance?.Unit?.EntityData);
                if (combat != null &&
                    combat.TryOverrideMountTurnMovement(__instance, ref deltaTime, out result))
                {
                    __result = result;
                    return false;
                }
                return true;
            }

            // PR #70 R17-F1/R18-F2 (round 19): an exact carrier's request and its delivery, recorded where native issues and delivers them
            // (MountedCarrierPathObserver, MountedCarrierApproachLedger). PathTo passes its pre-request path through Harmony state.
            internal static void CarrierPathRequestPrefix(UnitMovementAgent __instance, out Pathfinding.Path __state)
            {
                __state = MountedCarrierPathObserver.BeforeRequest(__instance);
            }

            internal static void CarrierPathRequestPostfix(UnitMovementAgent __instance, UnitCommand command, Pathfinding.Path __state)
            {
                MountedCarrierPathObserver.AfterRequest(__instance, command, __state);
            }

            internal static object CaptureCarrierPathCompletion(UnitMovementAgent agent, Pathfinding.Path path) =>
                MountedCarrierPathObserver.BeforeCompletion(agent, path);

            internal static void FinishCarrierPathCompletion(UnitMovementAgent agent, object capture) =>
                MountedCarrierPathObserver.AfterCompletion(agent, capture);

            internal static void ObserveCarrierPathInstallation(UnitMovementAgent agent, object capture) =>
                MountedCarrierPathObserver.AfterPathInstalled(agent, capture);

            internal static bool CompleteMovementPrefix(UnitMovementAgent __instance)
            {
                return PatchBridge.CombatFor(__instance?.Unit?.EntityData)?.TryCompleteNativeMountTurnMoveAtReachedPathEnd(__instance) != true;
            }

            // Keep the exact request in an invocation-local slot. Observe the native assignment immediately
            // after its setter and settle non-deliveries at normal returns. A throwing invocation retains no capture.
            internal static IEnumerable<CodeInstruction> CarrierPathCompletionTranspiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
            {
                // The callvirt operand is the base accessor. The existing virtual dispatch installs the path on this agent.
                var setPath = typeof(UnitMovementAgentBase).GetMethod("set_Path", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                    null, new[] { typeof(Pathfinding.Path) }, null);
                if (setPath == null || setPath.MetadataToken != 0x060018E8)
                    throw new MissingMethodException(typeof(UnitMovementAgentBase).FullName, "set_Path exact token 060018E8");
                var code = instructions.ToList();
                var sites = code.Select((instruction, index) => new { Instruction = instruction, Index = index })
                    .Where(site => site.Instruction.operand is MethodInfo method && method.Module == setPath.Module &&
                        method.MetadataToken == setPath.MetadataToken).ToList();
                if (sites.Count != 1 || sites[0].Index < 2)
                    throw new InvalidOperationException("OnPathComplete must call the exact set_Path once.");
                var setter = sites[0].Index;
                if (code[setter].opcode != OpCodes.Callvirt || code[setter - 2].opcode != OpCodes.Ldarg_0 ||
                    code[setter - 1].opcode != OpCodes.Ldarg_1 || code[setter].blocks.Count != 0 ||
                    !code.Any(instruction => instruction.opcode == OpCodes.Ret) ||
                    code.Any(instruction => instruction.opcode == OpCodes.Ret && instruction.blocks.Count != 0))
                    throw new InvalidOperationException("OnPathComplete's Path assignment or return shape differs.");

                var capture = generator.DeclareLocal(typeof(object));
                const BindingFlags helpers = BindingFlags.Static | BindingFlags.NonPublic;
                var before = typeof(PatchMethods).GetMethod(nameof(CaptureCarrierPathCompletion), helpers);
                var installed = typeof(PatchMethods).GetMethod(nameof(ObserveCarrierPathInstallation), helpers);
                var finish = typeof(PatchMethods).GetMethod(nameof(FinishCarrierPathCompletion), helpers);
                var result = new List<CodeInstruction>
                {
                    new CodeInstruction(OpCodes.Ldarg_0),
                    new CodeInstruction(OpCodes.Ldarg_1),
                    new CodeInstruction(OpCodes.Call, before),
                    new CodeInstruction(OpCodes.Stloc, capture)
                };
                for (var i = 0; i < code.Count; i++)
                {
                    var instruction = code[i];
                    if (instruction.opcode == OpCodes.Ret)
                    {
                        var loadAgent = new CodeInstruction(OpCodes.Ldarg_0);
                        loadAgent.labels.AddRange(instruction.labels);
                        instruction.labels.Clear();
                        result.Add(loadAgent);
                        result.Add(new CodeInstruction(OpCodes.Ldloc, capture));
                        result.Add(new CodeInstruction(OpCodes.Call, finish));
                    }
                    result.Add(instruction);
                    if (i == setter)
                    {
                        result.Add(new CodeInstruction(OpCodes.Ldarg_0));
                        result.Add(new CodeInstruction(OpCodes.Ldloc, capture));
                        result.Add(new CodeInstruction(OpCodes.Call, installed));
                    }
                }
                return result;
            }

            // PR #70 R19-F5 (round 22): installed UnitCommand.TickApproaching (060027A6) makes exactly one FollowPrecomputedPath (060018B6) call, with
            // the stack (agent, new ForcedPath(copy), ApproachRadius): `newobj ForcedPath::.ctor; ldarg.0; call get_ApproachRadius; callvirt
            // FollowPrecomputedPath`. That one instruction becomes `ldarg.0; call MountedCarrierPathObserver.FollowPrecomputedPathFrom(agent, p,
            // radius, this)`, which makes the same native call once. Any other occurrence count, argument shape, label on the call or helper
            // signature refuses the installation (fail closed).
            internal static IEnumerable<CodeInstruction> ForcedPathCallerTranspiler(IEnumerable<CodeInstruction> instructions)
            {
                var follow = typeof(UnitMovementAgent).GetMethod("FollowPrecomputedPath", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(Pathfinding.Path), typeof(float) }, null);
                if (follow == null || follow.MetadataToken != 0x060018B6) throw new MissingMethodException(typeof(UnitMovementAgent).FullName, "FollowPrecomputedPath exact token 060018B6");
                var radius = typeof(UnitCommand).GetProperty("ApproachRadius", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(true);
                var forcedCtor = typeof(Pathfinding.ForcedPath).GetConstructor(new[] { typeof(List<UnityEngine.Vector3>) });
                var helper = typeof(MountedCarrierPathObserver).GetMethod(nameof(MountedCarrierPathObserver.FollowPrecomputedPathFrom), BindingFlags.Static | BindingFlags.NonPublic);
                var helperParameters = helper?.GetParameters();
                if (radius == null || forcedCtor == null || helperParameters == null || helperParameters.Length != 4 || helperParameters[0].ParameterType != typeof(UnitMovementAgent) ||
                    helperParameters[1].ParameterType != typeof(Pathfinding.Path) || helperParameters[2].ParameterType != typeof(float) || helperParameters[3].ParameterType != typeof(UnitCommand))
                    throw new InvalidOperationException("TickApproaching forced-path binding: the helper or the native argument members differ.");
                var code = instructions.ToList();
                var sites = new List<int>();
                for (var i = 0; i < code.Count; i++)
                    if ((code[i].opcode == OpCodes.Callvirt || code[i].opcode == OpCodes.Call) && Equals(code[i].operand, follow)) sites.Add(i);
                if (sites.Count != 1)
                    throw new InvalidOperationException("TickApproaching forced-path binding: expected exactly one FollowPrecomputedPath call, found " + sites.Count + ".");
                var site = sites[0];
                if (site < 3 || code[site].opcode != OpCodes.Callvirt || code[site].labels.Count != 0 ||
                    !(code[site - 1].opcode == OpCodes.Call || code[site - 1].opcode == OpCodes.Callvirt) || !Equals(code[site - 1].operand, radius) ||
                    code[site - 2].opcode != OpCodes.Ldarg_0 || code[site - 3].opcode != OpCodes.Newobj || !Equals(code[site - 3].operand, forcedCtor))
                    throw new InvalidOperationException("TickApproaching forced-path binding: the call site's argument shape differs (expected newobj ForcedPath, ldarg.0, call get_ApproachRadius, callvirt FollowPrecomputedPath).");
                code[site].opcode = OpCodes.Call;
                code[site].operand = helper;
                code.Insert(site, new CodeInstruction(OpCodes.Ldarg_0));
                return code;
            }

            internal static void IsUnitEnoughClosePostfix(UnitCommand __instance, ref bool __result)
            {
                if (!__result && PatchBridge.CombatFor(__instance?.Executor)?.ShouldTreatNativeMountTurnMoveAsEnoughClose(__instance) == true)
                {
                    __result = true;
                }
            }

            internal static void AttackRangePostfix(
                UnitAttack __instance,
                UnitEntityData unit,
                ref float __result)
            {
                var attack = __instance as MountedPairSingleAttack;
                float radius;
                if (attack != null && attack.TryCalculateNativeApproachRadius(unit, out radius))
                {
                    __result = radius;
                }
            }

            internal static bool AttackOfOpportunityPrefix(
                UnitCombatState __instance,
                UnitEntityData target,
                ref bool __result)
            {
                var suppressStep = PatchBridge.UnifiedTurn != null &&
                    PatchBridge.UnifiedTurn.ShouldSuppressStepOpportunity(target);
                if (!suppressStep && PatchBridge.CombatFor(__instance?.Unit)?.ShouldSuppressStockOpportunityAttack(__instance?.Unit, target) != true)
                {
                    return true;
                }

                PatchBridge.ReactionTrace?.RequestRefusedByMountedCombat(__instance, target);
                __result = false;
                return false;
            }

            // Mounted ranged provocation: the helpers the three bound call sites call, and the observation postfix.
            // The transpiled ranged roll handler calls this where it called ProvokeAttackOfOpportunity: native's own call first, unchanged
            // (an exception from it propagates as before), then the observation that native queued this unit for this roll.
            internal static void NativeRangedRollProvocation(UnitCombatEngagementController controller, UnitEntityData unit, RuleAttackRoll rule)
            {
                controller.ProvokeAttackOfOpportunity(unit);
                PatchBridge.RangedProvocation?.ObserveNativeRangedRollProvocation(controller, unit, rule);
                PatchBridge.ReactionTrace?.RollQueued(unit, rule);
            }

            // The transpiled tick calls this where it read the queued unit's EngagedBy: native's own read first, then the units the mount's
            // body adds for a recorded mounted rider. Everything else gets native's collection itself.
            internal static IEnumerable<UnitEntityData> NativeProvocationCandidates(UnitCombatState state, UnitCombatEngagementController controller)
            {
                var native = state.EngagedBy;
                var bridge = PatchBridge.RangedProvocation;
                var trace = PatchBridge.ReactionTrace;
                if (trace == null) return bridge == null ? native : bridge.Candidates(controller, state.Unit, native) ?? native;
                // Diagnostic build: the same decision, then a line about it (the trace reads native's collection; it never walks
                // what is handed to native's loop).
                var before = bridge?.ContributedCandidateCount ?? 0;
                var asked = bridge == null ? native : bridge.Candidates(controller, state.Unit, native) ?? native;
                trace.WalkStarting(state.Unit, native, (bridge?.ContributedCandidateCount ?? 0) - before);
                return asked;
            }

            // The transpiled tick calls this where it cleared its provocation queue: native's own clear first, then the end of the
            // records that shadowed that queue.
            internal static void NativeProvocationQueueCleared(HashSet<UnitEntityData> queue, UnitCombatEngagementController controller)
            {
                queue.Clear();
                PatchBridge.RangedProvocation?.NativeQueueCleared(controller);
            }

            internal static void OpportunityRequestPostfix(UnitCombatState __instance, UnitEntityData target, bool simulate, bool __result)
            {
                if (simulate) return;
                PatchBridge.RangedProvocation?.ObserveNativeRequest(__instance?.Unit, target, __result);
                try { CavalierOpportunity.Requested(__instance?.Unit, target, __result); }
                catch (Exception error) { CavalierChallengeService.Report("The origin of an attack of opportunity was not kept: " + error); }
            }

            // Observation only, on native's own methods: the tick starts and returns, native refreshed one unit's engagement
            // (TickUnit), native ended a unit's engagements (UnitCombatState.Clear). None has a result, a ref parameter or a skip.
            internal static void EngagementTickPrefix(UnitCombatEngagementController __instance)
            {
                PatchBridge.RangedProvocation?.NativeTickStarting(__instance);
                CavalierOpportunity.TickStarting();
                MountedLeavingAdapter.TickStarting();
            }

            internal static void EngagementTickPostfix(UnitCombatEngagementController __instance)
            {
                PatchBridge.RangedProvocation?.NativeTickCompleted(__instance);
                try { CavalierOpportunity.TickCompleted(); }
                catch (Exception error) { CavalierChallengeService.Report("An order's attack of opportunity failed: " + error); }
                try { MountedLeavingAdapter.TickCompleted(); }
                catch (Exception error)
                {
                    MountedLeavingAdapter.Forget();
                    ReportLeavingFault("Mounted leaving: where the units stand was not kept", error);
                }
            }

            // A fault leaves native's answer.
            internal static void LeavingAnswerPostfix(UnitCombatState __instance, UnitEntityData target, bool simulate, ref bool __result)
            {
                if (!__result || simulate) return;
                try { if (MountedLeavingAdapter.Refuses(__instance?.Unit, target, PatchBridge.Logger)) __result = false; }
                catch (Exception error) { ReportLeavingFault("Mounted leaving: the attack of opportunity was left native", error); }
            }

            private static readonly MountedBoundedFaultReport leavingFault = new MountedBoundedFaultReport();
            private static void ReportLeavingFault(string message, Exception error) =>
                leavingFault.Report((text, fault) => PatchBridge.Logger?.Exception(text, fault), message, error);

            internal static void EngagementRefreshingPrefix(UnitCombatEngagementController __instance, UnitEntityData unit)
            {
                CavalierOpportunity.Refreshing(true);
                PatchBridge.RangedProvocation?.NativeEngagementRefreshing(__instance, unit);
            }

            internal static void EngagementRefreshedPostfix(UnitCombatEngagementController __instance, UnitEntityData unit)
            {
                CavalierOpportunity.Refreshing(false);
                PatchBridge.RangedProvocation?.NativeEngagementRefreshed(__instance, unit);
            }

            internal static void EngagementClearedPostfix(UnitCombatState __instance)
            {
                PatchBridge.RangedProvocation?.NativeEngagementCleared(__instance?.Unit);
            }
            // (end of the mounted ranged provocation helpers)

            internal static IEnumerable<CodeInstruction> RangedRollProvocationTranspiler(IEnumerable<CodeInstruction> instructions) =>
                MountedRangedProvocationSeam.BindRollSite(instructions,
                    typeof(PatchMethods).GetMethod(nameof(NativeRangedRollProvocation), BindingFlags.Static | BindingFlags.NonPublic));

            internal static IEnumerable<CodeInstruction> ProvocationTickTranspiler(IEnumerable<CodeInstruction> instructions) =>
                MountedRangedProvocationSeam.BindTickSites(instructions,
                    typeof(PatchMethods).GetMethod(nameof(NativeProvocationCandidates), BindingFlags.Static | BindingFlags.NonPublic),
                    typeof(PatchMethods).GetMethod(nameof(NativeProvocationQueueCleared), BindingFlags.Static | BindingFlags.NonPublic));

            internal static void ProjectileHitPostfix(Kingmaker.Controllers.Projectiles.Projectile __instance)
            {
                if (PatchBridge.Persistence?.Enabled == true) NativeSaveEffectBoundary.HitCompleted(__instance);
            }

            internal static void PresentationRigLateUpdatePostfix(Character __instance) =>
                PatchBridge.Persistence?.ObserveNativePresentationLateUpdate(__instance);

            internal static bool CombatPreparePrefix() => PatchBridge.Persistence?.CombatRestorationPending != true;

            internal static bool RetainedNativeJoinPrefix(UnitEntityData __instance) =>
                PatchBridge.Persistence?.AllowNativeJoinCombat(__instance) != false;

            internal readonly struct CombatCooldownObservation
            {
                internal readonly RuntimeCombatScenarioEngine Consumer;
                internal readonly UnitEntityData Unit;
                internal readonly float Initiative;

                internal CombatCooldownObservation(RuntimeCombatScenarioEngine consumer, UnitEntityData unit, float initiative)
                {
                    Consumer = consumer;
                    Unit = unit;
                    Initiative = initiative;
                }
            }

            internal static bool CombatCooldownPrefix(UnitEntityData unit, out CombatCooldownObservation __state)
            {
                var consumer = RuntimeAutomationHost.GetCombatCooldownConsumer(unit);
                var initiative = consumer == null || unit?.CombatState == null
                    ? float.NaN
                    : unit.CombatState.Cooldown.Initiative;
                __state = new CombatCooldownObservation(consumer, consumer == null ? null : unit, initiative);
                return PatchBridge.Persistence?.CombatRestorationPending != true;
            }

            internal static void CombatCooldownPostfix(UnitEntityData unit, CombatCooldownObservation __state)
            {
                // A native callback may outlive its consumer. Never assign its prefix
                // sample to a newly created scenario, a different actor, or a disposed row.
                if (!ReferenceEquals(unit, __state.Unit) ||
                    !RuntimeAutomationHost.IsCurrentCombatCooldownConsumer(__state.Consumer, unit)) return;
                var combatState = unit?.CombatState;
                var game = Kingmaker.Game.Instance;
                RuntimeAutomationHost.ObserveCombatCooldownTick(
                    __state.Consumer,
                    unit,
                    __state.Initiative,
                    combatState == null ? float.NaN : combatState.Cooldown.Initiative,
                    game?.TimeController == null ? 0f : game.TimeController.GameDeltaTime,
                    combatState != null && combatState.Prepared,
                    unit != null && unit.IsInCombat,
                    unit != null && game?.State?.AwakeUnits != null && game.State.AwakeUnits.Contains(unit));
            }

            internal static IEnumerable<CodeInstruction> NativeArchiveCommitTranspiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod) =>
                NativeSaveWorkerBoundary.Transform(NativeMountedArchiveCommit.Transform(instructions), __originalMethod);

            internal static IEnumerable<CodeInstruction> CombatSaveAdmissionTranspiler(IEnumerable<CodeInstruction> instructions)
            {
                var getter = typeof(Kingmaker.Player).GetProperty("IsInCombat").GetGetMethod();
                if (getter.MetadataToken != 0x06000DBF) throw new MissingMethodException("Native combat save predicate differs.");
                var replacement = typeof(PatchMethods).GetMethod(nameof(CombatBlocksSave), BindingFlags.Static | BindingFlags.NonPublic);
                var count = 0;
                var result = new List<CodeInstruction>();
                foreach (var instruction in instructions)
                {
                    if (Equals(instruction.operand, getter))
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = replacement;
                        count++;
                    }
                    result.Add(instruction);
                }
                if (count != 1) throw new InvalidOperationException("Expected exactly one native combat save gate.");
                return result;
            }

            internal static bool CombatBlocksSave(Kingmaker.Player player) =>
                PatchBridge.Persistence?.NativeCombatBlocksSave(player) ?? player.IsInCombat;

            internal static bool SavePrefix(SaveManager __instance, SaveInfo saveInfo, bool forceAuto,
                ref IEnumerator<object> __result, out bool __state)
            {
                __state = false;
                RuntimeAutomationHost.ObserveSaveRequest();
                bool suppressed;
                var authorized = AuthorizeSaveBoundary(RuntimeSaveOperation.Write, __instance, saveInfo, ref __result, out suppressed);
                if (!authorized && !suppressed) return false;
                if (authorized && PatchBridge.Persistence != null) { __state = true; return true; }
                // Retain the explicitly armed historical suppression probe. An
                // unauthorized request must not dismount or change live controls.
                if (!GuardNativeBoundary(NativeLifecycleBoundary.SaveRequest, CleanupTrigger.SaveRequested, "SaveManager.SaveRoutine Harmony12 prefix"))
                {
                    PatchBridge.SaveAuthorization?.ReportBoundaryFailure(RuntimeSaveOperation.Write, "relationship service reported residue");
                    __result = EmptyRoutine();
                    return false;
                }
                __state = authorized;
                return authorized;
            }

            internal static void SaveRequestObservationPrefix(SaveInfo saveInfo)
            {
                try { PatchBridge.Persistence?.ObserveSaveRequest(saveInfo); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mounted save request was not observed", error); }
            }

            internal static void SavePostfix(SaveInfo saveInfo, ref IEnumerator<object> __result, bool __state)
            {
                if (__state && __result != null)
                    __result = PatchBridge.Persistence != null ? PatchBridge.Persistence.WrapSaveRoutine(__result, saveInfo) :
                        PatchBridge.NativeControls == null ? __result : PatchBridge.NativeControls.WrapSaveRoutine(__result);
            }

            internal static bool AreaTransitionPrefix(Kingmaker.Blueprints.Area.BlueprintArea area,
                Kingmaker.Blueprints.Area.BlueprintAreaEnterPoint enterPoint, SaveInfo saveInfo)
            {
                // Save/load repair: Game.LoadGame (06000CE0) reaches this full LoadArea with the selected SaveInfo. That is a
                // saved-world replacement, admitted by its own load policy and released through load housekeeping; only
                // area travel (saveInfo == null) is subject to the exploration travel guard.
                if (MountedWorldBoundaryAdmissionPolicy.Classify(saveInfo != null) == MountedWorldBoundaryKind.SavedWorldReplacement)
                    return PatchBridge.Persistence?.AdmitSavedWorldReplacement(area, saveInfo) != false;
                if (PatchBridge.Persistence?.AdmitChargeAreaTransition() == false) return false;
                // Travel-encounter repair (review R2 F4): the loaded enter point travels with the transfer.
                PatchBridge.Persistence?.BeginAreaTransition(area, saveInfo, true, enterPoint);
                return true;
            }
            internal static void LocalTeleportDispatchPrefix(Kingmaker.Blueprints.Area.BlueprintAreaEnterPoint areaEnterPoint)
            {
                // Observation only: the native teleport always runs. A fault here must never stop the party's move.
                try { PatchBridge.Persistence?.ObserveLocalTeleportDispatch(areaEnterPoint); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mounted local teleport dispatch was not observed", error); }
            }
            // Observation only: the native reload always runs, and a fault never stops it.
            internal static void MechanicsReloadPrefix()
            {
                try { PatchBridge.Persistence?.BeginMechanicsReload(); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mounted area mechanics reload was not observed", error); }
            }
            internal static void MechanicsReloadPostfix()
            {
                try { PatchBridge.Persistence?.EndMechanicsReload(); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mounted area mechanics reload end was not observed", error); }
            }
            // Observation and restoration only: the native combat join always runs, and a fault never stops it.
            internal static void CombatJoinTickPrefix()
            {
                try { PatchBridge.Persistence?.RestoreFreshTravelBeforeCombatJoin(); }
                catch (Exception error)
                {
                    try { PatchBridge.Logger?.Exception("Mounted travel arrival restore before the native combat join failed", error); }
                    catch { }
                }
            }
            internal static void AreaEntitiesReadyPostfix()
            {
                PatchBridge.Persistence?.CompleteFullAreaPlacement();
                // Review finding 2: the exact loaded world adopts its saved retained mounted intent at native arrival.
                PatchBridge.Persistence?.AdoptLoadedRetainedIntent();
            }

            internal static void CampInteractionPrefix(Kingmaker.View.MapObjects.RestInteraction __instance)
            {
                // Native refusals (combat, no camp view) run unchanged afterwards; nothing is suspended for them.
                if (__instance == null || Kingmaker.Game.Instance?.Player?.IsInCombat != false ||
                    __instance.GetComponent<Kingmaker.View.MapObjects.CampPlaceView>() == null) return;
                try { PatchBridge.Persistence?.TrySuspendForEvent(MountedRetainedIntentKind.Camp, "RestInteraction.OnInteract"); }
                catch (Exception error) { PatchBridge.Logger?.Exception("Mounted camp suspension left the native camp interaction unchanged", error); }
            }

            internal static bool FamiliarFollowPrefix(Kingmaker.Visual.Critters.Familiar __instance)
            {
                var mount = MountedFamiliarFollowAdapter.RiddenMount(__instance?.Master, PatchBridge.Owner);
                return mount == null || !MountedFamiliarFollowAdapter.TryUpdateMovingToMaster(__instance, mount, PatchBridge.Logger);
            }

            internal static void FamiliarTeleportPostfix(Kingmaker.Visual.Critters.Familiar __instance)
            {
                var mount = MountedFamiliarFollowAdapter.RiddenMount(__instance?.Master, PatchBridge.Owner);
                if (mount != null) MountedFamiliarFollowAdapter.AfterTeleportToMaster(__instance, mount, PatchBridge.Logger);
            }

            internal static bool GameLoadAdmissionPrefix(SaveInfo saveInfo)
                => GameLoadAdmissionCore(saveInfo, "Game.LoadGame");

            private static bool GameLoadAdmissionCore(SaveInfo saveInfo, string nativeEntry)
            {
                var authorization = PatchBridge.SaveAuthorization;
                if (authorization != null && authorization.IsActive)
                {
                    try
                    {
                        var reason = authorization.ValidateLoadBeforeWorldReplacement(
                            saveInfo == null ? null : NativePersistenceIsolation.Project(saveInfo),
                            Kingmaker.Game.Instance.SaveManager.SavePath, nativeEntry);
                        if (reason != null)
                        {
                            authorization.ReportFatalViolation(RuntimeSaveOperation.Load, reason);
                            return false;
                        }
                    }
                    catch (Exception exception)
                    {
                        authorization.ReportFatalViolation(RuntimeSaveOperation.Load,
                            "Early native load identity inspection failed (" + exception.GetType().Name + ").");
                        return false;
                    }
                }
                var accepted = PatchBridge.Persistence?.CanLoadBeforeWorldReplacement(saveInfo) != false;
                if (authorization?.HasArmedOwnerSeedLoadRefusal == true)
                    accepted = authorization.FenceOwnerSeedLoadRefusalDecision(accepted,
                        saveInfo == null ? null : NativePersistenceIsolation.Project(saveInfo),
                        Kingmaker.Game.Instance.SaveManager.SavePath, nativeEntry);
                // The full LoadArea this entry calls synchronously recognises the exact admitted descriptor.
                if (accepted) PatchBridge.Persistence?.BindAdmittedLoad(saveInfo);
                return accepted;
            }

            internal static bool GameMainMenuLoadAdmissionPrefix(SaveInfo saveInfo) =>
                GameLoadAdmissionCore(saveInfo, "Game.LoadGameFromMainMenu") && PatchBridge.Persistence?.PrepareForNativeWorldDisposal() != false;

            internal static bool GameSmokeLoadAdmissionPrefix(SaveInfo save) => GameLoadAdmissionCore(save, "Game.LoadGameForSmokeTest");

            internal static bool LoadPrefix(SaveManager __instance, SaveInfo saveInfo, bool isSmokeTest, ref IEnumerator<object> __result, out bool __state)
            {
                __state = false;
                RuntimeAutomationHost.ObserveLoadRequest();
                if (!AuthorizeSaveBoundary(RuntimeSaveOperation.Load, __instance, saveInfo, ref __result)) return false;
                if (PatchBridge.Persistence == null && !GuardNativeBoundary(NativeLifecycleBoundary.LoadStart, CleanupTrigger.LoadRequested, "SaveManager.LoadRoutine Harmony12 prefix"))
                {
                    PatchBridge.SaveAuthorization?.ReportBoundaryFailure(RuntimeSaveOperation.Load, "relationship service reported residue");
                    __result = EmptyRoutine();
                    return false;
                }

                __state = true;
                return true;
            }

            internal static void SaveWorkerPrefix(SaveInfo saveInfo) => NativeSaveWorkerBoundary.ObserveWorkerEntry(saveInfo);

            // The isolation's write leases are observed and released through the
            // isolation's own seams on PrepareSave and the worker, so they survive
            // the integration-absent detach of this controller (final103-p07-absent).
            internal static void SavePreparedPostfix(SaveInfo save) => PatchBridge.Persistence?.ObservePreparedSave(save);

            internal static void NativeSaveHeaderPrefix(ISaver __instance, string name) =>
                PatchBridge.Persistence?.BeforeNativeHeader(__instance, name);

            internal static void ActorPostLoadPostfix(UnitEntityData __instance) =>
                PatchBridge.Persistence?.RestoreActorAfterPostLoad(__instance);

            internal static void LoadPostfix(SaveInfo saveInfo, ref IEnumerator<object> __result, bool __state)
            {
                if (__state)
                {
                    if (PatchBridge.Persistence != null)
                        __result = PatchBridge.Persistence.WrapLoadRoutine(__result, saveInfo);
                    __result = NativePersistenceIsolation.WrapReadOnlyLoad(__result, saveInfo.FolderName);
                }
            }

            internal static bool GuardNativeBoundary(NativeLifecycleBoundary boundary, CleanupTrigger trigger, string source)
            {
                var owners = PatchBridge.Pairs?.Select(pair => pair.Relationship) ?? new[] { PatchBridge.Service };
                var allSucceeded = true;
                foreach (var service in owners)
                {
                    if (service == null) continue;
                    var before = service.State;
                    var succeeded = false;
                    try { succeeded = service.GuardBoundary(trigger); }
                    catch (Exception error) { PatchBridge.Logger?.Exception("Native world boundary retained pair cleanup", error); }
                    finally
                    {
                        PatchBridge.LifecycleLedger?.Record(boundary, source, before, service.State,
                            trigger, true, succeeded && service.State == RelationshipState.Unmounted);
                    }
                    if (!succeeded) allSucceeded = false;
                }
                return allSucceeded;
            }

            private static bool AuthorizeSaveBoundary(RuntimeSaveOperation operation, SaveManager saveManager, SaveInfo saveInfo, ref IEnumerator<object> result)
            {
                bool suppressed;
                return AuthorizeSaveBoundary(operation, saveManager, saveInfo, ref result, out suppressed);
            }

            private static bool AuthorizeSaveBoundary(RuntimeSaveOperation operation, SaveManager saveManager, SaveInfo saveInfo, ref IEnumerator<object> result, out bool suppressed)
            {
                suppressed = false;
                var authorization = PatchBridge.SaveAuthorization;
                if (authorization == null || !authorization.IsActive)
                {
                    return true;
                }

                RuntimeSaveAuthorizationDecision decision;
                try
                {
                    var target = saveInfo == null
                        ? null
                        : new RuntimeSaveTarget
                        {
                            InternalName = saveInfo.Name,
                            FileName = saveInfo.FileName,
                            FullPath = saveInfo.FolderName,
                            SaveType = saveInfo.Type.ToString(),
                            GameId = saveInfo.GameId,
                            GameName = saveInfo.GameName,
                            Area = saveInfo.Area == null ? null : saveInfo.Area.AssetGuidThreadSafe
                        };
                    if (authorization.IsPersistenceMode && operation == RuntimeSaveOperation.Write && saveInfo != null && !saveInfo.IsActuallySaved)
                        target = NativePersistenceIsolation.ProjectNewRequest(saveManager, saveInfo);
                    var saveRoot = saveManager == null ? null : saveManager.SavePath;
                    decision = authorization.Authorize(operation, target, saveRoot);
                }
                catch (Exception exception)
                {
                    authorization.ReportFatalViolation(operation, "SaveInfo projection failed (" + exception.GetType().Name + ").");
                    PatchBridge.Logger?.Exception("FATAL runtime save authorization projection", exception);
                    result = EmptyRoutine();
                    return false;
                }

                if (decision.Allowed)
                {
                    return true;
                }

                if (decision.FatalViolation)
                {
                    PatchBridge.Logger?.Error("FATAL runtime save authorization violation: " + decision.Reason);
                }
                else
                {
                    suppressed = true;
                    PatchBridge.Logger?.Warning("Expected runtime save serialization suppression: " + decision.Reason);
                }
                result = EmptyRoutine();
                return false;
            }

            private static IEnumerator<object> EmptyRoutine()
            {
                yield break;
            }
        }
    }
}
