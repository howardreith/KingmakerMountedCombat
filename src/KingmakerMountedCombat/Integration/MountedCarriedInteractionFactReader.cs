using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints.DirectSerialization;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.EventConditionActionSystem.Events;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using UnityEngine.Events;

namespace KingmakerMountedCombat.Integration
{
    // Mudleaf mission. Reads the facts MountedCarriedInteractionClassifier decides on from one native rider command. Only
    // reads: no interaction, roll, check, blueprint load or action is invoked. Authored references are tested by reference
    // (player builds deserialize a missing reference as a real null) and by their serialized guid, never through Unity's
    // object operators, so the same code runs on the engine's objects offline (Test-SkillCheckApproachContracts.ps1). The
    // action-tree scan of a skill check is cached per component while its two action holders are the same objects; a scan
    // that failed is not cached (Codex round 1 F4).
    internal static class MountedCarriedInteractionFactReader
    {
        private sealed class ScanResult
        {
            internal ActionsHolder Passed, Failed;
            internal bool NonOrdinary;
            internal string Found;
        }

        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo TeleportOnSuccessField = typeof(InteractionSkillCheck).GetField("m_TeleportOnSuccess", InstanceFields);
        private static readonly FieldInfo TeleportOnFailField = typeof(InteractionSkillCheck).GetField("m_TeleportOnFail", InstanceFields);
        private static readonly FieldInfo DialogField = typeof(InteractionComponent).GetField("m_Dialog", InstanceFields);
        private static readonly FieldInfo AfterInteractionField = typeof(InteractionComponent).GetField("m_AfterInteractionCallback", InstanceFields);
        private static readonly FieldInfo ReferenceGuidField = typeof(BlueprintReference).GetField("guid", InstanceFields);
        private static readonly ConditionalWeakTable<InteractionSkillCheck, ScanResult> scans = new ConditionalWeakTable<InteractionSkillCheck, ScanResult>();

        internal static MountedCarriedInteractionFacts Read(UnitCommand command, UnitInteractWithObject interaction) =>
            Read(command, interaction, LiveTriggerLists);

        // triggerLists: the action lists of the map object's SkillCheckInteractionTrigger components (native OnInteract runs the
        // first one; all are scanned). Offline contracts pass their own, since the live lookup needs the engine's GetComponent.
        internal static MountedCarriedInteractionFacts Read(UnitCommand command, UnitInteractWithObject interaction,
            Func<InteractionSkillCheck, List<ActionList>> triggerLists)
        {
            var facts = new MountedCarriedInteractionFacts();
            if (ReferenceEquals(command, null)) return facts;
            var commandType = command.GetType();
            facts.ExactUnitLootUnit = commandType == typeof(UnitLootUnit);
            // Read only for the corpse order, as the 0.2.21 classifier did.
            if (facts.ExactUnitLootUnit) facts.HasTargetUnit = command.TargetUnit != null;
            facts.ExactInteractWithObject = commandType == typeof(UnitInteractWithObject);
            var component = ReferenceEquals(interaction, null) ? null : interaction.Interaction;
            if (ReferenceEquals(component, null)) return facts;
            facts.Component = KindOf(component);
            facts.ApproachType = component.Type == InteractionType.Approach;
            if (facts.Component != MountedInteractionComponentKind.ExactSkillCheck || !facts.ExactInteractWithObject) return facts;
            var check = (InteractionSkillCheck)component;
            try
            {
                facts.ComponentTeleport = Authored(TeleportOnSuccessField.GetValue(check)) || Authored(TeleportOnFailField.GetValue(check));
                facts.Dialog = Authored(DialogField.GetValue(check));
                facts.Trap = !ReferenceEquals(check.Trap, null);
                var callback = AfterInteractionField.GetValue(check) as UnityEventBase;
                facts.AfterInteractionCallback = !ReferenceEquals(callback, null) && callback.GetPersistentEventCount() > 0;
            }
            catch (Exception)
            {
                facts.Unreadable = true;
            }
            facts.NonOrdinaryAction = Scan(check, triggerLists).NonOrdinary;
            return facts;
        }

        internal static string NonOrdinaryActionFound(InteractionComponent component)
        {
            var check = component as InteractionSkillCheck;
            ScanResult result;
            return !ReferenceEquals(check, null) && scans.TryGetValue(check, out result) ? result.Found : null;
        }

        private static MountedInteractionComponentKind KindOf(InteractionComponent component)
        {
            if (component is DisableTrapInteractionComponent) return MountedInteractionComponentKind.DisableTrap;
            if (component is StandardDoor) return MountedInteractionComponentKind.Door;
            var type = component.GetType();
            if (type == typeof(StandardChest)) return MountedInteractionComponentKind.ExactChest;
            if (type == typeof(LootComponent)) return MountedInteractionComponentKind.ExactLoot;
            if (type == typeof(InteractionSkillCheck)) return MountedInteractionComponentKind.ExactSkillCheck;
            return MountedInteractionComponentKind.Other;
        }

        // A BlueprintReference with a guid, or any other non-null reference.
        private static bool Authored(object reference)
        {
            if (ReferenceEquals(reference, null)) return false;
            var blueprint = reference as BlueprintReference;
            if (ReferenceEquals(blueprint, null)) return true;
            return !string.IsNullOrEmpty(ReferenceGuidField.GetValue(blueprint) as string);
        }

        private static ScanResult Scan(InteractionSkillCheck check, Func<InteractionSkillCheck, List<ActionList>> triggerLists)
        {
            var passed = check.CheckPassedActions;
            var failed = check.CheckFailedActions;
            ScanResult cached;
            if (scans.TryGetValue(check, out cached))
            {
                if (ReferenceEquals(cached.Passed, passed) && ReferenceEquals(cached.Failed, failed)) return cached;
                scans.Remove(check);
            }
            var result = new ScanResult { Passed = passed, Failed = failed };
            try
            {
                var roots = new List<object>();
                AddList(roots, HolderList(passed));
                AddList(roots, HolderList(failed));
                var triggers = triggerLists?.Invoke(check);
                if (triggers != null) foreach (var list in triggers) AddList(roots, list);
                string found;
                result.NonOrdinary = MountedSkillCheckActionScan.FindNonOrdinary(roots, WrapperBranches, node => node.GetType().FullName, out found);
                result.Found = found;
            }
            catch (Exception exception)
            {
                // Not cached: a later order reads it again.
                return new ScanResult { NonOrdinary = true, Found = "<scan failed: " + exception.GetType().Name + ">" };
            }
            scans.Add(check, result);
            return result;
        }

        private static List<ActionList> LiveTriggerLists(InteractionSkillCheck check)
        {
            var lists = new List<ActionList>();
            var mapObject = check.MapObject;
            var holder = mapObject != null ? mapObject.FactHolder : null;
            var blueprint = holder != null ? holder.Blueprint : null;
            var components = blueprint != null ? blueprint.ComponentsArray : null;
            if (components == null) return lists;
            foreach (var element in components)
            {
                var trigger = element as SkillCheckInteractionTrigger;
                if (ReferenceEquals(trigger, null)) continue;
                lists.Add(trigger.OnSuccess);
                lists.Add(trigger.OnFailure);
            }
            return lists;
        }

        private static ActionList HolderList(ActionsHolder holder) => ReferenceEquals(holder, null) ? null : holder.Actions;

        private static void AddList(List<object> into, ActionList list)
        {
            var actions = ReferenceEquals(list, null) ? null : list.Actions;
            if (actions == null) return;
            foreach (var action in actions)
            {
                if (!ReferenceEquals(action, null)) into.Add(action);
            }
        }

        // The branches of the verified wrappers (MountedSkillCheckActionScan.OrdinaryWrapperActionTypes); nothing else is walked,
        // because every other action type is either a verified leaf or non-ordinary.
        private static IEnumerable<object> WrapperBranches(object node)
        {
            var found = new List<object>();
            var conditional = node as Conditional;
            if (!ReferenceEquals(conditional, null))
            {
                AddList(found, conditional.IfTrue);
                AddList(found, conditional.IfFalse);
                return found;
            }
            var random = node as RandomAction;
            if (!ReferenceEquals(random, null))
            {
                if (random.Actions != null) foreach (var weighted in random.Actions) AddList(found, weighted.Action);
                return found;
            }
            var run = node as RunActionHolder;
            if (!ReferenceEquals(run, null)) AddList(found, HolderList(run.Holder));
            return found;
        }
    }
}
