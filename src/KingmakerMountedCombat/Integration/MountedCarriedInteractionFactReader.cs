using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker.Designers.EventConditionActionSystem.Events;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Mudleaf mission. Reads the facts MountedCarriedInteractionClassifier decides on from one native rider command. Only
    // reads: no interaction, roll, check or action is invoked. The action-tree scan of a skill check is cached per native
    // component instance (its action lists are authored scene data that do not change while the scene lives).
    internal static class MountedCarriedInteractionFactReader
    {
        private sealed class ScanResult
        {
            internal bool Scripted;
            internal string Found;
        }

        private static readonly ConditionalWeakTable<InteractionComponent, ScanResult> scans = new ConditionalWeakTable<InteractionComponent, ScanResult>();
        private static readonly Dictionary<Type, FieldInfo[]> nestedListFields = new Dictionary<Type, FieldInfo[]>();

        internal static MountedCarriedInteractionFacts Read(UnitCommand command, UnitInteractWithObject interaction)
        {
            var facts = new MountedCarriedInteractionFacts();
            if (command == null) return facts;
            var commandType = command.GetType();
            facts.ExactUnitLootUnit = commandType == typeof(UnitLootUnit);
            facts.HasTargetUnit = command.TargetUnit != null;
            facts.ExactInteractWithObject = commandType == typeof(UnitInteractWithObject);
            var component = interaction?.Interaction;
            if (component == null) return facts;
            facts.Component = KindOf(component);
            facts.ApproachType = component.Type == InteractionType.Approach;
            if (facts.Component != MountedInteractionComponentKind.ExactSkillCheck || !facts.ExactInteractWithObject) return facts;
            var check = (InteractionSkillCheck)component;
            // A reference the reader cannot resolve counts as present, so an unreadable check stays native.
            facts.ComponentTeleport = Present(() => check.TeleportOnSuccess != null) || Present(() => check.TeleportOnFail != null);
            facts.Dialog = Present(() => check.Dialog != null);
            facts.Trap = Present(() => check.Trap != null);
            facts.ScriptedAction = Scan(check).Scripted;
            return facts;
        }

        internal static string ScriptedActionFound(InteractionComponent component)
        {
            ScanResult result;
            return component != null && scans.TryGetValue(component, out result) ? result.Found : null;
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

        private static bool Present(Func<bool> read)
        {
            try { return read(); }
            catch (Exception) { return true; }
        }

        private static ScanResult Scan(InteractionSkillCheck check)
        {
            ScanResult cached;
            if (scans.TryGetValue(check, out cached)) return cached;
            var result = new ScanResult();
            try
            {
                var roots = new List<object>();
                AddList(roots, check.CheckPassedActions != null ? check.CheckPassedActions.Actions : null);
                AddList(roots, check.CheckFailedActions != null ? check.CheckFailedActions.Actions : null);
                // Native OnInteract also runs the map object's SkillCheckInteractionTrigger (the first one; all are scanned).
                var holder = check.MapObject != null ? check.MapObject.FactHolder : null;
                var blueprint = holder != null ? holder.Blueprint : null;
                var components = blueprint != null ? blueprint.ComponentsArray : null;
                if (components != null)
                {
                    foreach (var element in components)
                    {
                        var trigger = element as SkillCheckInteractionTrigger;
                        if (trigger == null) continue;
                        AddList(roots, trigger.OnSuccess);
                        AddList(roots, trigger.OnFailure);
                    }
                }
                string found;
                result.Scripted = MountedScriptedActionScan.ContainsScripted(roots, NestedActions, node => node.GetType().FullName, out found);
                result.Found = found;
            }
            catch (Exception exception)
            {
                result.Scripted = true;
                result.Found = "<scan failed: " + exception.GetType().Name + ">";
            }
            scans.Add(check, result);
            return result;
        }

        private static void AddList(List<object> into, ActionList list)
        {
            var actions = list?.Actions;
            if (actions == null) return;
            foreach (var action in actions)
            {
                if (action != null) into.Add(action);
            }
        }

        // The actions of every ActionList, ActionList[] and ActionsHolder field of one native action (Conditional's branches,
        // RunActionHolder's holder, the success/failure lists of the roll actions and so on).
        private static IEnumerable<object> NestedActions(object node)
        {
            var found = new List<object>();
            if (node == null) return found;
            foreach (var field in FieldsOf(node.GetType()))
            {
                var value = field.GetValue(node);
                var list = value as ActionList;
                if (list != null) { AddList(found, list); continue; }
                var lists = value as ActionList[];
                if (lists != null) { foreach (var each in lists) AddList(found, each); continue; }
                var holder = value as ActionsHolder;
                if (holder != null) AddList(found, holder.Actions);
            }
            return found;
        }

        private static FieldInfo[] FieldsOf(Type type)
        {
            FieldInfo[] fields;
            lock (nestedListFields)
            {
                if (nestedListFields.TryGetValue(type, out fields)) return fields;
            }
            var selected = new List<FieldInfo>();
            for (var current = type; current != null && current != typeof(object); current = current.BaseType)
            {
                foreach (var field in current.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (field.FieldType == typeof(ActionList) || field.FieldType == typeof(ActionList[]) || typeof(ActionsHolder).IsAssignableFrom(field.FieldType))
                        selected.Add(field);
                }
            }
            fields = selected.ToArray();
            lock (nestedListFields) { nestedListFields[type] = fields; }
            return fields;
        }
    }
}
