using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Sprint 3 (TRAP-01, SPELL-01). The decisions behind one "carried approach": the mount supplies the
    // movement for the rider's OWN unstarted native command (a spell, item or touch delivery through
    // UnitUseAbility, or a discovered-trap interaction through UnitInteractWithObject). The native command
    // keeps every cost, charge, check, roll and effect; the only thing replaced is the native per-tick
    // rider approach (UnitCommand.TickApproaching -> UnitEntityView.MoveTo), which paths the carried
    // rider's disabled stock agent and therefore never closes the distance. Kept free of engine types
    // so the regressions run offline.
    public enum MountedCarriedCommandKind
    {
        None,
        Ability,
        TrapInteraction,
        // F4 (WORLD-03): the rider's ordinary chest or loot-container order (exact native StandardChest or
        // LootComponent through UnitInteractWithObject). Native SelectUnit already chose the rider as the one
        // interactor; without a carrier the order waited forever on the rider's disabled stock agent.
        ContainerInteraction,
        // The rider's skill-check order (an exact native InteractionSkillCheck of type Approach), whatever the check does when
        // it completes. The native command keeps its skill, roll, rewards, damage and consumption; only the approach is the mount's.
        SkillCheckInteraction,
        UnitInteraction,
        KingdomInteraction,
        // Every other map object the rider must reach: levers, buttons, devices, scripted objects and derived types.
        ObjectInteraction
    }

    // The native interaction command and, for map objects, its exact component type.
    public enum MountedCarriedInteractionClass
    {
        NotInteraction,
        TrapDisarm,
        // Exact StandardChest or LootComponent: the chest/open/loot orders the owner reported.
        Container,
        // Exact native UnitLootUnit: the ordinary corpse click (ClickUnitHandler issues it for a dead unit with
        // loot). A corpse is a unit, not a map object, so it never reaches the Container case above.
        UnitLoot,
        // Doors keep their own Sprint 2 routing (MountedDoorInteractionCommand).
        Door,
        // A map object that never makes its user approach (Direct and proximity interactions).
        Other,
        SkillCheck,
        UnitClick,
        KingdomEntry,
        // Any other approach interaction: buttons, devices, dialogs, barks and derived types.
        Object
    }

    // What the native interaction component of a UnitInteractWithObject is, by its exact runtime type (derived chest,
    // loot, door and skill-check types are Other; the trap rule keeps its existing "is" test).
    public enum MountedInteractionComponentKind
    {
        None,
        DisableTrap,
        Door,
        ExactChest,
        ExactLoot,
        ExactSkillCheck,
        Other
    }

    // The observed facts of one rider command the live classifier reads from the engine. Kept free of engine types so
    // the classification itself runs offline from facts read out of the installed scene data.
    public struct MountedCarriedInteractionFacts
    {
        // The command's exact runtime type is native UnitLootUnit (the corpse click).
        public bool ExactUnitLootUnit;
        public bool HasTargetUnit;
        // UnitCommand.AiAction is set: the brain's own order.
        public bool AiOrder;
        // UnitCommand.Cutscene: native sets it on every command constructed inside a cutscene.
        public bool CutsceneOrder;
        public bool ExactInteractWithUnit;
        public bool PlayerOrder;
        // Exact native table marker and verified entry actions. Never an ordinary skill check.
        public bool KingdomEntry;
        // The command's exact runtime type is native UnitInteractWithObject.
        public bool ExactInteractWithObject;
        public MountedInteractionComponentKind Component;
        // InteractionComponent.Type == InteractionType.Approach.
        public bool ApproachType;
        // The remaining facts describe what a skill check does when it completes. They never decide whether it is carried.
        // A field the reader needs could not be read.
        public bool Unreadable;
        // Skill checks only: InteractionSkillCheck.TeleportOnSuccess or TeleportOnFail is authored (native Game.Teleport).
        public bool ComponentTeleport;
        // InteractionComponent.Dialog is authored (a restriction failure starts it natively).
        public bool Dialog;
        // InteractionComponent.Trap is set (the native trap-click stop and trap Interact path).
        public bool Trap;
        // InteractionComponent's after-interaction UnityEvent has persistent listeners (authored scene callbacks).
        public bool AfterInteractionCallback;
        // A pass/fail action tree (the component's and its SkillCheckInteractionTrigger's) holds an action outside the
        // verified ordinary set (MountedSkillCheckActionScan), or the bounded scan could not finish.
        public bool NonOrdinaryAction;
    }

    // What becomes of one interaction ordered while mounted.
    public enum MountedInteractionDecision
    {
        Carried,
        // Another pair operation owns the mount; the order is decided again when that ends.
        Deferred,
        // The rider acts from where it is, or the order is the party AI's or a cutscene's own.
        Native,
        // Interrupted with a message to the player.
        Declined
    }

    public static class MountedInteractionDecisionPolicy
    {
        // An order no carrier owns. The invariant: a player's order that needs an approach is never left to the rider's own.
        public static MountedInteractionDecision Uncarried(bool notThePlayers, bool needsApproach) =>
            notThePlayers || !needsApproach ? MountedInteractionDecision.Native : MountedInteractionDecision.Declined;

        public static string DeclineReason(MountedCarriedInteractionFacts facts) =>
            facts.Component == MountedInteractionComponentKind.Door ? "a door order given before mounting"
                : facts.ExactInteractWithUnit || facts.ExactUnitLootUnit ? "the target unit is gone"
                : !facts.ExactInteractWithObject ? "an unknown interaction command" : "the object is gone or never approached";

        public static string DeclinedFeedback(string mountDisplayName) =>
            mountDisplayName + " cannot carry the rider to this. Dismount or move closer to use it.";

        public static string Text(MountedInteractionDecision decision) => decision.ToString().ToLowerInvariant();
    }

    public static class MountedCarriedInteractionClassifier
    {
        // The single live decision (MountedCombatController.ClassifyCarriedInteraction gathers the facts). The order of the
        // tests is the 0.2.21 classifier's: corpse loot, then the exact interaction command, trap, door, container.
        public static MountedCarriedInteractionClass Classify(MountedCarriedInteractionFacts facts)
        {
            // A corpse or object order is carried whoever issued it, as in 0.2.24: a cutscene's would otherwise wait forever.
            if (facts.ExactUnitLootUnit)
                return facts.HasTargetUnit ? MountedCarriedInteractionClass.UnitLoot : MountedCarriedInteractionClass.NotInteraction;
            if (facts.ExactInteractWithUnit)
                // The gamepad's own conversation order (InGameInputLayer.OnInteract) is not marked as the player's, so the
                // brain's and a cutscene's orders are excluded by their own marks. Every native site that issues an interaction
                // order is player input (Test-ChargeInteractionNativeBindings.ps1).
                return facts.HasTargetUnit && !facts.AiOrder && !facts.CutsceneOrder ? MountedCarriedInteractionClass.UnitClick : MountedCarriedInteractionClass.NotInteraction;
            if (!facts.ExactInteractWithObject || facts.Component == MountedInteractionComponentKind.None)
                return MountedCarriedInteractionClass.NotInteraction;
            switch (facts.Component)
            {
                case MountedInteractionComponentKind.DisableTrap:
                    return MountedCarriedInteractionClass.TrapDisarm;
                case MountedInteractionComponentKind.Door:
                    return MountedCarriedInteractionClass.Door;
                case MountedInteractionComponentKind.ExactChest:
                case MountedInteractionComponentKind.ExactLoot:
                    return facts.ApproachType ? MountedCarriedInteractionClass.Container : MountedCarriedInteractionClass.Other;
                case MountedInteractionComponentKind.ExactSkillCheck:
                    if (!facts.ApproachType) return MountedCarriedInteractionClass.Other;
                    return facts.KingdomEntry && facts.PlayerOrder && ComponentOutcome(facts) == null
                        ? MountedCarriedInteractionClass.KingdomEntry : MountedCarriedInteractionClass.SkillCheck;
                default:
                    return facts.ApproachType ? MountedCarriedInteractionClass.Object : MountedCarriedInteractionClass.Other;
            }
        }

        // What an interaction does when it completes, for the decision log. Until 0.2.24 any answer but "ordinary" left a skill
        // check to the native approach, which the carried rider's disabled agent never walks, so the order waited forever. The
        // outcome runs after the native command started in range, exactly as when the rider stands there: a dialog, a cutscene
        // and scene staging keep the pair through their own paths, and a party teleport moves it by the native crossing.
        public static string DescribeOutcome(MountedCarriedInteractionFacts facts)
        {
            return facts.Component != MountedInteractionComponentKind.ExactSkillCheck ? "native"
                : ComponentOutcome(facts) ?? (facts.NonOrdinaryAction ? "scripted action" : "ordinary");
        }

        private static string ComponentOutcome(MountedCarriedInteractionFacts facts)
        {
            if (facts.Unreadable) return "unreadable component";
            if (facts.ComponentTeleport) return "component teleport";
            if (facts.Dialog) return "dialog";
            if (facts.Trap) return "trap";
            if (facts.AfterInteractionCallback) return "after-interaction callback";
            return null;
        }
    }

    // Mudleaf mission (Codex round 1 F2: an allowlist, not a denylist): a skill check is ordinary only when every action of its
    // pass/fail trees is a verified ordinary leaf or a verified wrapper whose branches are themselves ordinary. The sets come
    // from the inventory of every InteractionSkillCheck authored in the installed 2.1.7b scenes (the handoff lists it): the
    // leaves act only on the interacting party (items, damage, experience, fatigue), on map objects (visibility,
    // interaction, spotting) or on presentation (effects, sound, barks); none issues a command, moves a unit, changes area,
    // mode, quest, flag or etude state, opens a dialog or plays a cutscene. Any other type, known or unknown, is non-ordinary.
    // The nodes are opaque (native GameAction instances in the game, plain objects offline); nestedActions yields a wrapper's
    // branch actions. Bounded: a tree deeper or larger than the bounds counts as non-ordinary.
    public static class MountedSkillCheckActionScan
    {
        public const int MaximumDepth = 16;
        public const int MaximumNodes = 1024;
        private const string Actions = "Kingmaker.Designers.EventConditionActionSystem.Actions.";

        public static readonly IList<string> OrdinaryLeafActionTypes = Array.AsReadOnly(new[]
        {
            // AttachBuff and DetachBuff are excluded (Codex round 2 note): a buff's own components can run action lists.
            Actions + "ItemGive", Actions + "ItemRemove", Actions + "DealDamage", Actions + "DamageParty", Actions + "GainExp",
            Actions + "AddFatigue",
            Actions + "HideMapObject", Actions + "DisableMapObjectInteraction", Actions + "EnableMapObjectInteraction",
            Actions + "DisableInteraction", Actions + "SpotMapObject",
            Actions + "SpawnFx", Actions + "Play2DSound", Actions + "ShowBark", Actions + "ShowBarkShared"
        });

        // Wrappers whose branches the reader walks: Conditional (IfTrue, IfFalse), RandomAction (each ActionAndWeight.Action),
        // RunActionHolder (Holder.Actions).
        public static readonly IList<string> OrdinaryWrapperActionTypes = Array.AsReadOnly(new[]
        {
            Actions + "Conditional", Actions + "RandomAction", Actions + "RunActionHolder"
        });

        public static bool FindNonOrdinary(IEnumerable<object> roots, Func<object, IEnumerable<object>> nestedActions,
            Func<object, string> fullTypeName, out string found)
        {
            return FindUnexpected(roots, nestedActions, fullTypeName, false, out _, out found);
        }

        // The table is deliberately outside the ordinary allowlist. Only its conditional branches and these
        // exact actions qualify, with at least one actual entry. Keep the same traversal and bounds for both.
        public static bool IsKingdomEntry(IEnumerable<object> roots, Func<object, IEnumerable<object>> nestedActions,
            Func<object, string> fullTypeName)
        {
            return !FindUnexpected(roots, nestedActions, fullTypeName, true, out var enters, out _) && enters;
        }

        private static bool FindUnexpected(IEnumerable<object> roots, Func<object, IEnumerable<object>> nestedActions,
            Func<object, string> fullTypeName, bool kingdom, out bool enters, out string found)
        {
            found = null;
            enters = false;
            if (roots == null) return false;
            var visited = new HashSet<object>(ReferenceComparer.Instance);
            var pending = new Stack<KeyValuePair<object, int>>();
            var enqueued = 0;
            foreach (var root in roots)
            {
                if (root == null) continue;
                // The bound is charged as references are enumerated, so a huge list never costs more than the bound.
                if (++enqueued > MaximumNodes) { found = "<scan bound>"; return true; }
                pending.Push(new KeyValuePair<object, int>(root, 0));
            }
            while (pending.Count > 0)
            {
                var entry = pending.Pop();
                if (!visited.Add(entry.Key)) continue;
                if (entry.Value > MaximumDepth) { found = "<scan bound>"; return true; }
                var name = fullTypeName?.Invoke(entry.Key);
                if (kingdom)
                {
                    if (name == Actions + "EnterKingdomArea") { enters = true; continue; }
                    if (name == "Kingmaker.Kingdom.Actions.KingdomActionFoundKingdom" || name == Actions + "ShowBarkShared") continue;
                }
                else if (name != null && OrdinaryLeafActionTypes.Contains(name)) continue;
                if (kingdom ? name != Actions + "Conditional" : name == null || !OrdinaryWrapperActionTypes.Contains(name))
                {
                    found = name ?? "<unnamed action>";
                    return true;
                }
                var children = nestedActions?.Invoke(entry.Key);
                if (children == null) continue;
                foreach (var child in children)
                {
                    if (child == null) continue;
                    if (++enqueued > MaximumNodes) { found = "<scan bound>"; return true; }
                    pending.Push(new KeyValuePair<object, int>(child, entry.Value + 1));
                }
            }
            return false;
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            internal static readonly ReferenceComparer Instance = new ReferenceComparer();
            public new bool Equals(object x, object y) => ReferenceEquals(x, y);
            public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }

    public enum MountedCarriedApproachDisposition
    {
        // The command is not one this pair carries: native approach runs untouched.
        NotCarried,
        // The rider's own unstarted ability or trap interaction: the mount approaches for it.
        Carry
    }

    // What the driver does when the mount's delegated move ended short of the command's range.
    public enum MountedCarriedMoveEndAction
    {
        // Real time: the native re-approach cooldown and the bounded progress rule (Sprint 2 lifecycle).
        LifecycleRetry,
        // Turn-based combat: the native "path ended, unit stopped" semantics end the command itself
        // (UnitActionController.TickCommandTurnBased force-finishes a should-approach command whose
        // NextApproachTime is set once the executor stops moving). The driver signals exactly that
        // and never re-attempts on its own; a held touch charge stays held natively.
        SignalNativeApproachEnd
    }

    public static class MountedCarriedApproachPolicy
    {
        // A live delegated move is replanned when the command's approach point drifted this far from the
        // point the move was planned for (a moving recipient). The replan is a normal approach end, so the
        // bounded no-progress rule still ends a chase that never closes.
        public const float ReplanEpsilonMetres = 0.75f;
        // Native UnitInteractWithObject safe-point rule (2.1.7b UpdateTarget): the interaction stops where the
        // next step of (corpulence + this margin) toward the trap would enter its trigger zone.
        public const float NativeTrapProbeMarginMetres = 0.25f;
        public const float NativeTrapStopOffsetMetres = 0.01f;

        public static MountedCarriedCommandKind Classify(bool abilityCommand, MountedCarriedInteractionClass interaction)
        {
            if (abilityCommand) return MountedCarriedCommandKind.Ability;
            switch (interaction)
            {
                case MountedCarriedInteractionClass.TrapDisarm:
                    return MountedCarriedCommandKind.TrapInteraction;
                case MountedCarriedInteractionClass.Container:
                case MountedCarriedInteractionClass.UnitLoot:
                    return MountedCarriedCommandKind.ContainerInteraction;
                case MountedCarriedInteractionClass.SkillCheck:
                    return MountedCarriedCommandKind.SkillCheckInteraction;
                case MountedCarriedInteractionClass.UnitClick:
                    return MountedCarriedCommandKind.UnitInteraction;
                case MountedCarriedInteractionClass.KingdomEntry:
                    return MountedCarriedCommandKind.KingdomInteraction;
                case MountedCarriedInteractionClass.Object:
                    return MountedCarriedCommandKind.ObjectInteraction;
                default:
                    return MountedCarriedCommandKind.None;
            }
        }

        // The one eligibility decision both travel sites use (the travel capture when the order runs and the replacement on
        // its first approach tick): these rider interactions (including unit and kingdom clicks) use a
        // native Standard command, which native Run makes an unmounted unit's own earlier move yield to. Spells keep the
        // existing deferral; traps get the native group stop instead.
        public static bool ReplacesOwnPlayerTravel(MountedCarriedCommandKind kind)
        {
            return kind == MountedCarriedCommandKind.ContainerInteraction || kind == MountedCarriedCommandKind.SkillCheckInteraction ||
                kind == MountedCarriedCommandKind.UnitInteraction || kind == MountedCarriedCommandKind.KingdomInteraction ||
                kind == MountedCarriedCommandKind.ObjectInteraction;
        }

        // Codex rounds 1 to 3: whether the rider's newer player order that the pair runs elsewhere (the ground order rewritten to the
        // mount, a rider-addressed attack dispatched on the mount, the stick taking the mount) ends one of the rider's pending orders
        // (in a slot or queued). It mirrors what native UnitCommands.Run would have done had the order run on the
        // rider it was given to: installing a Move interrupts and removes the paired Standard slot whatever the range
        // (InterruptAndRemoveCommand), and a fresh Run clears the queue. A routed click never reaches the rider, so without this
        // the rider's pending map-object order (a Standard command) survived the redirect and bound again when the new move
        // ended: a delayed check on an abandoned bush. Only the ordinary map-object orders the carrier owns (the travel
        // eligibility's kinds); spells and traps keep their existing handling; an interaction already acting stays native's.
        public static bool NewerOrderDisplacesRiderOrder(MountedCarriedCommandKind kind, bool started, bool finished, bool aiOriginated)
        {
            return ReplacesOwnPlayerTravel(kind) && !started && !finished && !aiOriginated;
        }

        // Owner review of PR #93 (P2): whether a fresh stick takeover captures one of the rider's pending orders, to retire it when
        // that exact stick command is admitted. Only an eligible order (NewerOrderDisplacesRiderOrder) that is still out of range:
        // an in-range chest clicked under a held stick (Codex round 4 F2) is never captured and resolves once.
        public static bool StickCapturesRiderOrder(MountedCarriedCommandKind kind, bool started, bool finished, bool aiOriginated, bool inRange)
        {
            return NewerOrderDisplacesRiderOrder(kind, started, finished, aiOriginated) && !inRange;
        }

        // F4 review MAJOR-1: whether a new real-time player object order replaces the pair's own travel (the mount's
        // player-created UnitMoveTo alone, no other slot or queued command) on its first approach tick.
        public static bool NewOrderReplacesOwnTravel(MountedCarriedCommandKind kind, bool firstApproachTick, bool turnBasedCombat,
            bool playerOrder, bool mountMoveIsOwnPlayerTravel, bool otherMountSlotOccupied, bool mountQueueEmpty)
        {
            return ReplacesOwnPlayerTravel(kind) && firstApproachTick && !turnBasedCombat && playerOrder &&
                mountMoveIsOwnPlayerTravel && !otherMountSlotOccupied && mountQueueEmpty;
        }

        public static MountedCarriedApproachDisposition Decide(
            bool pairMounted,
            bool executorIsRider,
            bool commandStarted,
            bool commandFinished,
            MountedCarriedCommandKind kind,
            bool relationshipControlShell,
            bool chargeShell,
            bool aiOriginated,
            bool cursorSimulation)
        {
            if (!pairMounted || !executorIsRider || commandStarted || commandFinished || cursorSimulation)
            {
                return MountedCarriedApproachDisposition.NotCarried;
            }
            if (kind == MountedCarriedCommandKind.None || relationshipControlShell || chargeShell || aiOriginated)
            {
                return MountedCarriedApproachDisposition.NotCarried;
            }
            return MountedCarriedApproachDisposition.Carry;
        }

        public static MountedCarriedMoveEndAction OnDelegatedMoveEnded(bool turnBasedCombat)
        {
            return turnBasedCombat
                ? MountedCarriedMoveEndAction.SignalNativeApproachEnd
                : MountedCarriedMoveEndAction.LifecycleRetry;
        }

        public static bool ShouldReplan(float plannedToCurrentApproachPointMetres, float epsilonMetres)
        {
            if (float.IsNaN(plannedToCurrentApproachPointMetres) || float.IsInfinity(plannedToCurrentApproachPointMetres) ||
                float.IsNaN(epsilonMetres) || float.IsInfinity(epsilonMetres) || epsilonMetres < 0f)
            {
                return false;
            }
            return plannedToCurrentApproachPointMetres > epsilonMetres;
        }

        // PR #8 review correction A. What a request that native UnitCommands.Run ACTUALLY executed does to the
        // carried approach. Decided after Run from what Run did, never before it from what it might do: native Run
        // replaces the same-slot command and interrupts other unstarted commands that are not in range, queues a
        // command behind a busy slot, and leaves unrelated slots alone. A request any KMC gate refused never reaches
        // this decision (MountedCarriedRequestFlow), so it cannot release anything.
        public static MountedCarriedRequestAction AfterAdmittedRequest(
            bool riderRequest,
            bool mountRequest,
            bool requestIsCarriedCommand,
            bool requestIsDelegatedMove,
            bool playerRequest,
            bool carriedCommandDisplaced,
            bool mountMovementDisplaced)
        {
            // The carried command's own (re)run and the carrier's own delegated move never release the carrier.
            if (requestIsCarriedCommand || requestIsDelegatedMove) return MountedCarriedRequestAction.Keep;
            if (riderRequest)
            {
                // Native Run displaced the carried command (replaced it, or interrupted it as an out-of-range
                // unstarted command): its approach ends with it. A request native Run queued or ran beside it
                // (another slot that does not displace it) leaves the carried command and its move alone.
                return carriedCommandDisplaced ? MountedCarriedRequestAction.Release : MountedCarriedRequestAction.Keep;
            }
            if (mountRequest && mountMovementDisplaced)
            {
                // The mount's movement now belongs to another command, so the carrier owns nothing to drive. Only an
                // ordinary player order redirects the pair and ends the rider's pending command; an AI or other
                // non-player request releases the movement but has no authority over the rider's command, which waits
                // natively until the mount is free.
                return playerRequest && !carriedCommandDisplaced
                    ? MountedCarriedRequestAction.ReleaseAndInterrupt
                    : MountedCarriedRequestAction.Release;
            }
            return MountedCarriedRequestAction.Keep;
        }

        public static string Feedback(MountedCarriedCommandKind kind, string mountDisplayName)
        {
            switch (kind)
            {
                case MountedCarriedCommandKind.TrapInteraction:
                    return "Mounted trap interaction accepted: " + mountDisplayName + " approach, rider attempt.";
                case MountedCarriedCommandKind.Ability:
                    return "Mounted ability approach accepted: " + mountDisplayName + " approach, rider cast or delivery.";
                case MountedCarriedCommandKind.ContainerInteraction:
                    return "Mounted interaction accepted: " + mountDisplayName + " approach, rider opens.";
                case MountedCarriedCommandKind.UnitInteraction:
                    return mountDisplayName + " is approaching for the rider to interact.";
                case MountedCarriedCommandKind.KingdomInteraction:
                    return mountDisplayName + " is approaching the kingdom table.";
                case MountedCarriedCommandKind.ObjectInteraction:
                    return "Mounted interaction accepted: " + mountDisplayName + " approach, rider acts.";
                case MountedCarriedCommandKind.SkillCheckInteraction:
                    return "Mounted skill check accepted: " + mountDisplayName + " approach, rider attempts.";
                default:
                    return "Mounted approach not carried.";
            }
        }

        // Why the route failed is in the terminal log line.
        public static string ExhaustedFeedback(MountedCarriedCommandKind kind, string mountDisplayName)
        {
            return (kind == MountedCarriedCommandKind.TrapInteraction ? "Mounted trap interaction"
                    : kind == MountedCarriedCommandKind.ContainerInteraction || kind == MountedCarriedCommandKind.UnitInteraction ||
                        kind == MountedCarriedCommandKind.ObjectInteraction ? "Mounted interaction"
                    : kind == MountedCarriedCommandKind.KingdomInteraction ? "Kingdom table approach"
                    : kind == MountedCarriedCommandKind.SkillCheckInteraction ? "Mounted skill check" : "Mounted ability approach") +
                " cancelled: " + mountDisplayName + " cannot reach the target.";
        }

        // A caught exception is recorded as "SomeException: text" and stays in the log; the player reads plain words.
        private static string PlayerReason(string reason, string otherwise)
        {
            var colon = reason?.IndexOf(": ", StringComparison.Ordinal) ?? -1;
            return string.IsNullOrEmpty(reason) || colon > 0 && reason.Substring(0, colon).EndsWith("Exception", StringComparison.Ordinal) ? otherwise : reason;
        }

        public static string DoorFailureFeedback(string mountDisplayName, bool standingInDoorway, string reason) =>
            "Mounted door interaction cancelled: " + (standingInDoorway ? "the pair is standing in the doorway. Move out of it first." : PlayerReason(reason, mountDisplayName + " could not bring the rider to the door."));

        // Turn-based, the mount's movement ended before the rider was in range and native ends the order. A held touch spell
        // stays held, so only interactions say so.
        public static string ShortEndFeedback(MountedCarriedCommandKind kind, string mountDisplayName) =>
            kind == MountedCarriedCommandKind.Ability || kind == MountedCarriedCommandKind.None ? null
                : mountDisplayName + " could not bring the rider within reach this turn.";

        // The terminal outcome records its kind as text; an unknown text maps to the ability wording, as before.
        public static MountedCarriedCommandKind ParseKind(string kind)
        {
            MountedCarriedCommandKind parsed;
            return Enum.TryParse(kind, false, out parsed) && parsed != MountedCarriedCommandKind.None ? parsed : MountedCarriedCommandKind.Ability;
        }
    }

    // Owner review of PR #93 (P2): the rider's pending orders a fresh stick takeover found (identities and pair generation), bound
    // to the stick command that takeover created. Retired only when that exact command is admitted for the same pair; a refused or
    // replaced stick command retires nothing, and each new takeover replaces the capture. Opaque identities: runs offline.
    public sealed class MountedStickOrderCapture
    {
        private readonly List<object> orders = new List<object>();
        private object stickCommand;
        private long generation;
        private bool open;

        public int Count => orders.Count;
        public bool IsBound => stickCommand != null;

        // At the takeover (before native creates the stick command): replaces any earlier capture.
        public void Begin(long pairGeneration, IEnumerable<object> capturedOrders)
        {
            Discard();
            generation = pairGeneration;
            if (capturedOrders != null) foreach (var order in capturedOrders) if (order != null) orders.Add(order);
            open = true;
        }

        // The stick command native created for this takeover; only the first binding after Begin counts.
        public void Bind(object command)
        {
            if (!open || command == null || stickCommand != null) return;
            stickCommand = command;
        }

        // At the confirmed admission of a stick command: the captured orders when it is the bound command of the same pair,
        // otherwise none. The capture is spent either way.
        public List<object> TakeForAdmission(object admittedCommand, long pairGeneration)
        {
            var taken = new List<object>();
            if (open && stickCommand != null && ReferenceEquals(stickCommand, admittedCommand) && generation == pairGeneration) taken.AddRange(orders);
            Discard();
            return taken;
        }

        // Codex round 6: after native Run observed this command without admitting it (refused, queued or settled away), the capture
        // bound to it is spent, so nothing keeps the command, its executor or the captured orders alive.
        public bool DiscardIfBoundTo(object command)
        {
            if (stickCommand == null || !ReferenceEquals(stickCommand, command)) return false;
            Discard();
            return true;
        }

        // Codex round 7: the capture lives only while the pair's stick drive is still bound to its command. After the drive settled
        // (retired as orphaned, replaced or ended) or forgot a command, a capture bound to anything else, or to nothing, is spent.
        public bool DiscardUnlessBoundTo(object currentDriveCommand)
        {
            if (stickCommand == null || ReferenceEquals(stickCommand, currentDriveCommand)) return false;
            Discard();
            return true;
        }

        public void Discard()
        {
            orders.Clear();
            stickCommand = null;
            open = false;
        }
    }

    public enum MountedCarriedRequestAction
    {
        Keep,
        Release,
        ReleaseAndInterrupt
    }

    // The engine-facing facts the request flow reads. Identities are opaque so the flow runs offline.
    public interface IMountedCarriedRequestHost
    {
        // The bound carried approach (live or just ended), or null.
        object LiveApproach { get; }
        bool IsRiderContainer(object container);
        bool IsMountContainer(object container);
        bool IsCarriedCommand(object approach, object command);
        bool IsDelegatedMove(object approach, object command);
        // An ordinary player order (CreatedByPlayer, not AI-originated).
        bool IsPlayerRequest(object command);
        // Read after native Run: the carried command finished or left every rider slot and the queue.
        bool CarriedCommandDisplaced(object approach);
        // Read at admission, before native Run: the carrier's own delegated move is unfinished and in its slot.
        bool OwnMoveHeld(object approach);
        // Read after native Run: another command now owns the mount's movement (MountedMovementDisplacementPolicy).
        bool MountMovementDisplaced(object approach, bool ownMoveHeldAtAdmission);
        void Release(object approach, string reason);
        void InterruptCarriedCommand(object approach);
    }

    // One admitted request's claim on the carried approach it saw at admission.
    public sealed class MountedCarriedRequestTicket
    {
        internal MountedCarriedRequestTicket(object approach, object container, object command)
        {
            Approach = approach;
            Container = container;
            Command = command;
        }

        internal object Approach { get; }
        internal object Container { get; }
        internal object Command { get; }
        internal bool OwnMoveHeldAtAdmission { get; set; }
        internal bool Consumed { get; set; }
    }

    // PR #8 review correction A: the UnitCommands.Run prefix evaluates every KMC gate first, without touching the
    // carried approach. Only a request every gate admitted gets a ticket; the Run postfix completes the ticket from what
    // native Run actually did. A refused request (a wrong-turn door click, a refused stock attack, a rejected stock
    // command) therefore leaves the carried command, its delegated move, a held charge and the approach progress
    // exactly as they were.
    public static class MountedCarriedRequestFlow
    {
        public static bool Admit(IMountedCarriedRequestHost host, object container, object command, Func<bool>[] gates,
            out MountedCarriedRequestTicket ticket)
        {
            ticket = null;
            if (gates != null)
            {
                for (var index = 0; index < gates.Length; index++)
                {
                    if (gates[index] != null && !gates[index]()) return false;
                }
            }
            var approach = host?.LiveApproach;
            if (approach != null && (host.IsRiderContainer(container) || host.IsMountContainer(container)))
            {
                ticket = new MountedCarriedRequestTicket(approach, container, command)
                {
                    OwnMoveHeldAtAdmission = host.OwnMoveHeld(approach)
                };
            }
            return true;
        }

        // finalCommand: the command native Run executed (a gate may route the request to another command).
        public static MountedCarriedRequestAction Complete(IMountedCarriedRequestHost host, MountedCarriedRequestTicket ticket, object finalCommand)
        {
            if (host == null || ticket == null || ticket.Consumed) return MountedCarriedRequestAction.Keep;
            ticket.Consumed = true;
            // A native boundary inside Run (the carried command's own end, a re-bind to the new command) already
            // settled the approach this ticket saw: there is nothing left for this request to release.
            if (!ReferenceEquals(host.LiveApproach, ticket.Approach)) return MountedCarriedRequestAction.Keep;
            var command = finalCommand ?? ticket.Command;
            var riderRequest = host.IsRiderContainer(ticket.Container);
            var action = MountedCarriedApproachPolicy.AfterAdmittedRequest(
                riderRequest,
                host.IsMountContainer(ticket.Container),
                host.IsCarriedCommand(ticket.Approach, command),
                host.IsDelegatedMove(ticket.Approach, command),
                host.IsPlayerRequest(command),
                host.CarriedCommandDisplaced(ticket.Approach),
                host.MountMovementDisplaced(ticket.Approach, ticket.OwnMoveHeldAtAdmission));
            if (action == MountedCarriedRequestAction.Keep) return action;
            host.Release(ticket.Approach, riderRequest ? "rider command admitted" : "mount command admitted");
            if (action == MountedCarriedRequestAction.ReleaseAndInterrupt) host.InterruptCarriedCommand(ticket.Approach);
            return action;
        }
    }

    // One occupied mount command slot as native UnitCommands.Raw holds it.
    public struct MountedSlotCommandFacts
    {
        // The slot holds the carrier's own delegated move.
        public bool IsCarrierMove;
        public bool Finished;
        public bool InMoveSlot;
        public bool Started;
        // Native IsUnitEnoughClose (read only for an unstarted command; a started one no longer approaches).
        public bool EnoughClose;
    }

    // Follow-up to review correction A: which mount state after native UnitCommands.Run means an admitted mount request
    // took the mount's movement from the carrier. Installed 2.1.7b semantics: a fresh Run clears the queue and then
    // either queues the request (while an uninterruptible command runs; the carrier's move is only marked to stop as soon
    // as possible and stays in its slot) or installs it, interrupting the same-type slot with its Move/Standard pair and
    // every unstarted command still out of range when the new command is itself out of range. Native
    // UnitActionController steers the agent from a running UnitMoveTo and from every unstarted command that is not close
    // enough (TickApproaching). So a queued command is never displacement (it owns nothing until a later sweep runs it),
    // and a command in another slot is displacement only when it steers the agent itself or when native Run ended the
    // carrier's held move while installing it. The queue is deliberately not an input. Cleanup (MountedOwnMovePolicy)
    // stays conservative and still counts the queue, because its own sweep can activate the queued successor.
    public static class MountedMovementDisplacementPolicy
    {
        public static bool OwnMoveHeld(IEnumerable<MountedSlotCommandFacts> slots)
        {
            if (slots == null) return false;
            foreach (var slot in slots)
            {
                if (slot.IsCarrierMove && !slot.Finished) return true;
            }
            return false;
        }

        public static bool Displaced(bool ownMoveHeldAtAdmission, IEnumerable<MountedSlotCommandFacts> slotsAfterRun)
        {
            if (slotsAfterRun == null) return false;
            var ownHeldAfterRun = OwnMoveHeld(slotsAfterRun);
            foreach (var other in slotsAfterRun)
            {
                if (other.IsCarrierMove || other.Finished) continue;
                // An unstarted command out of range ticks its own approach and steers the agent.
                if (!other.Started && !other.EnoughClose) return true;
                // Native Run ended the carrier's held move while installing this command (its slot or the pair), or,
                // with no carrier move held, a new command runs its own path from the Move slot.
                if (!ownHeldAfterRun && (ownMoveHeldAtAdmission || other.InMoveSlot)) return true;
            }
            return false;
        }
    }

    // The engine-facing view of the mount's command slots for releasing the carrier's own delegated move.
    public interface IMountedOwnMoveHost
    {
        object MoveSlot { get; }
        // The command sits in its slot (native UnitCommands.Contains).
        bool Holds(object command);
        // Any unfinished command other than own in a slot, or any queued command.
        bool HasOtherLiveCommand(object own);
        bool IsFinished(object command);
        // Native Interrupt without the end event.
        void Interrupt(object command);
        // Native RemoveFinishedAndUpdateQueue: may Run the queue head (a successor).
        void SweepFinished();
        // Native UnitEntityView.StopMoving: stops whatever path the mount's agent follows.
        void StopAgent();
    }

    public struct MountedOwnMoveRelease
    {
        public bool Interrupted;
        public bool Swept;
        public bool AgentStopped;
        // Another command owns the mount's movement after the release; it was left untouched.
        public bool SuccessorRetained;
        // The carrier's own move is finished and no slot holds it any more.
        public bool OwnReleased;
    }

    // PR #8 review correction B: release only movement the carrier still owns. The agent is stopped only when no other
    // command owns the mount's movement after the interrupt and the sweep (the sweep can activate a queued successor),
    // and restoration means "our move is released", not "the mount has no commands".
    public static class MountedOwnMovePolicy
    {
        public static MountedOwnMoveRelease Release(IMountedOwnMoveHost host, object own)
        {
            var result = new MountedOwnMoveRelease();
            if (host == null || own == null)
            {
                result.OwnReleased = true;
                return result;
            }
            if (!host.IsFinished(own))
            {
                // Ending our own command never touches the agent (native OnEnded does not stop movement).
                host.Interrupt(own);
                result.Interrupted = true;
            }
            if (host.Holds(own) && host.IsFinished(own))
            {
                host.SweepFinished();
                result.Swept = true;
            }
            // Re-read after the interrupt and the sweep: either may have handed the movement to a successor.
            var moveSlot = host.MoveSlot;
            result.SuccessorRetained = host.HasOtherLiveCommand(own) || (moveSlot != null && !ReferenceEquals(moveSlot, own));
            if (!result.SuccessorRetained)
            {
                host.StopAgent();
                result.AgentStopped = true;
            }
            result.OwnReleased = host.IsFinished(own) && !host.Holds(own);
            return result;
        }
    }
}
