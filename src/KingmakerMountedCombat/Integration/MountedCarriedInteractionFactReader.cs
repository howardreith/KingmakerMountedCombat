using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints.DirectSerialization;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.EventConditionActionSystem.Events;
using Kingmaker.ElementsSystem;
using Kingmaker.UI.MapObjectOvertip;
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
        // Unlike scenery clicks, the native interaction icon does not set CreatedByPlayer.
        // Keep its origin only for the lifetime of this command and its original object.
        private static readonly ConditionalWeakTable<UnitInteractWithObject, InteractionComponent> IconOrders =
            new ConditionalWeakTable<UnitInteractWithObject, InteractionComponent>();

        internal static void ObserveIconOrder(UnitInteractWithObject command)
        {
            var component = command?.Interaction;
            if (!ReferenceEquals(component, null)) IconOrders.GetValue(command, _ => component);
        }

        internal static bool IsPlayerOrder(UnitCommand command) =>
            ReferenceEquals(command.AiAction, null) && (command.CreatedByPlayer ||
                command is UnitInteractWithObject order && IconOrders.TryGetValue(order, out var check) &&
                ReferenceEquals(order.Interaction, check));

        private sealed class ScanResult
        {
            internal ActionsHolder Passed, Failed;
            internal List<ActionList> Triggers;
            internal bool NonOrdinary;
            internal bool KingdomEntryActions;
            // The scan or the trigger lookup threw: reported as an unreadable component, never cached.
            internal bool ReadFailed;
            internal string Found;
        }

        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo TeleportOnSuccessField = typeof(InteractionSkillCheck).GetField("m_TeleportOnSuccess", InstanceFields);
        private static readonly FieldInfo TeleportOnFailField = typeof(InteractionSkillCheck).GetField("m_TeleportOnFail", InstanceFields);
        private static readonly FieldInfo DialogField = typeof(InteractionComponent).GetField("m_Dialog", InstanceFields);
        private static readonly FieldInfo AfterInteractionField = typeof(InteractionComponent).GetField("m_AfterInteractionCallback", InstanceFields);
        private static readonly FieldInfo ReferenceGuidField = typeof(BlueprintReference).GetField("guid", InstanceFields);
        private static readonly ConditionalWeakTable<InteractionSkillCheck, ScanResult> scans = new ConditionalWeakTable<InteractionSkillCheck, ScanResult>();

        internal static MountedCarriedInteractionFacts Read(UnitCommand command, UnitInteractWithObject interaction)
        {
            string detail;
            return Read(command, interaction, out detail);
        }

        // The live entry. Codex round 2 note: a component the engine destroyed (a Unity object that compares equal to null
        // while its managed reference lives on) is no component, as the 0.2.21 classifier's Unity test treated it.
        // actionDetail: the non-ordinary action found, or why the read failed, for the diagnostic.
        internal static MountedCarriedInteractionFacts Read(UnitCommand command, UnitInteractWithObject interaction, out string actionDetail)
        {
            var component = ReferenceEquals(interaction, null) ? null : interaction.Interaction;
            if (!ReferenceEquals(component, null) && component == null) interaction = null;
            return Read(command, interaction, LiveTriggerLists, check => check.GetComponent<KingdomEnterFlag>() != null, out actionDetail);
        }

        // triggerLists: the action lists of the map object's SkillCheckInteractionTrigger components (native OnInteract runs the
        // first one; all are scanned). Offline contracts pass their own, since the live lookup needs the engine's GetComponent.
        internal static MountedCarriedInteractionFacts Read(UnitCommand command, UnitInteractWithObject interaction,
            Func<InteractionSkillCheck, List<ActionList>> triggerLists)
        {
            string detail;
            return Read(command, interaction, triggerLists, null, out detail);
        }

        private static MountedCarriedInteractionFacts Read(UnitCommand command, UnitInteractWithObject interaction,
            Func<InteractionSkillCheck, List<ActionList>> triggerLists, Func<InteractionSkillCheck, bool> kingdomMarker, out string actionDetail)
        {
            actionDetail = null;
            var facts = new MountedCarriedInteractionFacts();
            if (ReferenceEquals(command, null)) return facts;
            var commandType = command.GetType();
            facts.ExactUnitLootUnit = commandType == typeof(UnitLootUnit);
            // The peaceful branch of ClickUnitHandler.OnClick sets the target and CreatedByPlayer before
            // Run. Native Init selects the interaction and radius later. Never select or execute it here.
            facts.ExactInteractWithUnit = commandType == typeof(UnitInteractWithUnit);
            if (facts.ExactUnitLootUnit || facts.ExactInteractWithUnit) facts.HasTargetUnit = command.TargetUnit != null;
            facts.PlayerOrder = IsPlayerOrder(command);
            facts.AiOrder = !ReferenceEquals(command.AiAction, null);
            facts.CutsceneOrder = command.Cutscene;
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
            catch (Exception exception)
            {
                facts.Unreadable = true;
                actionDetail = "<fields unreadable: " + exception.GetType().Name + ">";
            }
            var scan = Scan(check, triggerLists);
            // Codex round 2 F5: a failed read is an unreadable component, not a non-ordinary action.
            if (scan.ReadFailed) facts.Unreadable = true;
            else facts.NonOrdinaryAction = scan.NonOrdinary;
            if (scan.KingdomEntryActions && facts.PlayerOrder && kingdomMarker != null)
            {
                try { facts.KingdomEntry = kingdomMarker(check); }
                catch (Exception error)
                {
                    facts.Unreadable = true;
                    actionDetail = "<kingdom marker unreadable: " + error.GetType().Name + ">";
                }
            }
            if (scan.Found != null && !facts.Unreadable) actionDetail = scan.Found;
            return facts;
        }

        private static MountedInteractionComponentKind KindOf(InteractionComponent component)
        {
            if (component is DisableTrapInteractionComponent) return MountedInteractionComponentKind.DisableTrap;
            var type = component.GetType();
            // Only the exact door has its own route (TryRouteMountedDoorInteraction); a derived door is carried as an object.
            if (type == typeof(StandardDoor)) return MountedInteractionComponentKind.Door;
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

        // Cached while the two holders and the trigger lists are the same objects (Codex round 2 note: the trigger lists are part
        // of the key). The authored lists themselves are scene data and are not watched for in-place edits.
        private static ScanResult Scan(InteractionSkillCheck check, Func<InteractionSkillCheck, List<ActionList>> triggerLists)
        {
            var passed = check.CheckPassedActions;
            var failed = check.CheckFailedActions;
            List<ActionList> triggers;
            try { triggers = triggerLists?.Invoke(check) ?? new List<ActionList>(); }
            catch (Exception exception) { return new ScanResult { ReadFailed = true, Found = "<trigger lookup failed: " + exception.GetType().Name + ">" }; }
            ScanResult cached;
            if (scans.TryGetValue(check, out cached))
            {
                if (ReferenceEquals(cached.Passed, passed) && ReferenceEquals(cached.Failed, failed) && SameLists(cached.Triggers, triggers)) return cached;
                scans.Remove(check);
            }
            var result = new ScanResult { Passed = passed, Failed = failed, Triggers = triggers };
            try
            {
                var roots = new List<object>();
                AddList(roots, HolderList(passed));
                AddList(roots, HolderList(failed));
                foreach (var list in triggers) AddList(roots, list);
                string found;
                result.NonOrdinary = MountedSkillCheckActionScan.FindNonOrdinary(roots, WrapperBranches, node => node.GetType().FullName, out found);
                result.Found = found;
                // No additional trigger trees are authored on the table. Never make an arbitrary scripted
                // skill check ordinary just because one of its actions also enters kingdom management.
                if (result.NonOrdinary && triggers.Count == 0)
                    result.KingdomEntryActions = MountedSkillCheckActionScan.IsKingdomEntry(roots, WrapperBranches, node => node.GetType().FullName);
            }
            catch (Exception exception)
            {
                // Not cached: a later order reads it again.
                return new ScanResult { ReadFailed = true, Found = "<scan failed: " + exception.GetType().Name + ">" };
            }
            scans.Add(check, result);
            return result;
        }

        private static bool SameLists(List<ActionList> a, List<ActionList> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            for (var index = 0; index < a.Count; index++) if (!ReferenceEquals(a[index], b[index])) return false;
            return true;
        }

        private static List<ActionList> LiveTriggerLists(InteractionSkillCheck check)
        {
            var mapObject = check.MapObject;
            var holder = mapObject != null ? mapObject.FactHolder : null;
            var blueprint = holder != null ? holder.Blueprint : null;
            return TriggerLists(blueprint != null ? blueprint.ComponentsArray : null);
        }

        private static List<ActionList> TriggerLists(Kingmaker.Blueprints.BlueprintComponent[] components)
        {
            var lists = new List<ActionList>();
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
                // Codex round 2 note: copying stops just past the scan bound, which then reports it.
                if (into.Count > MountedSkillCheckActionScan.MaximumNodes) return;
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
