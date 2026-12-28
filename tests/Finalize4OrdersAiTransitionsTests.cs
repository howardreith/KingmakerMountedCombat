using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // F4 (WORLD-01/02/03, AI-01/02, GAIT-01): the offline decisions behind each correction. The engine seams (the
    // native click, party re-initialisation, routine and chase, and the animation tick) are exercised natively.
    internal static class Finalize4OrdersAiTransitionsTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("F4 WORLD-03 a rider's exact chest or loot order is carried, a door as a door and other approach objects as objects", ContainerOrdersCarried);
            runner.Run("F4 WORLD-03 the terminal kind text keeps its own exhausted wording", TerminalKindWording);
            runner.Run("F4 WORLD-02 the native trap-click stop reaches the mount only inside an accepted real click", TrapGroupStopScope);
            runner.Run("F4 WORLD-03 a new real-time chest order replaces only the pair's own player travel, on its first tick", ContainerOrderReplacesOwnTravel);
            runner.Run("F4 WORLD-01 a removal inside native party re-initialisation waits and keeps a member back in the party", PartyReinitialisationRetention);
            runner.Run("F4 AI-02 a chase the pair is closing does not exhaust the bounded repath allowance; no progress and Charge still do", ProgressingChase);
            runner.Run("F4 AI-02 the elapsed bound grows only by the travel time to the initial gap, capped, and never for Charge", ApproachAllowance);
            runner.Run("F4 AI-01 a started routine continues on another target only after its target is down", RoutineContinuation);
            runner.Run("F4 GAIT-01 only the unimpaired party-paced Horse shows its run cycle; every other regime keeps the native gait", HorseGait);
            runner.Run("exploration L1 a mounted corpse loot order is carried like a container order and replaces only the pair's own travel", CorpseLootOrdersCarried);
            runner.Run("Mudleaf: the observed Narlmarches Mudleaf (exact approach InteractionSkillCheck, no teleport, dialog, trap, callback or non-ordinary action) is carried", MudleafSkillCheckCarried);
            runner.Run("Mudleaf: what a check does when it completes never decides whether its approach is carried; Direct checks act at once", OutcomeNeverDecidesTheApproach);
            runner.Run("an interaction no carrier owns acts in range, stays the AI's, or is declined with a message; none is left pending", UncarriedInteractionsAreSettled);
            runner.Run("Mudleaf: the action scan admits only verified ordinary leaves and walked wrappers at any nesting; any other action or an unfinished scan is non-ordinary", OrdinaryActionScan);
            runner.Run("Mudleaf: an admitted pair ground order ends the rider's own pending map-object order as native Run would; nothing else", GroundOrderDisplacement);
            runner.Run("Mudleaf (owner review P2): a stick takeover retires the captured out-of-range plant order only at its own command's admission for the same pair", StickTakeoverCapture);
            runner.Run("Mudleaf: a new real-time skill-check order replaces only the pair's own player travel, by the chest's one eligibility decision", SkillCheckReplacesOwnTravel);
            runner.Run("Mudleaf: a skill attempt keeps its own accepted and unreachable wording and terminal kind text", SkillCheckWording);
        }

        // Facts as the read-only scene probe observed them in the installed level342 (BigNarlmarches, 2.1.7b): the six Herbs3_*
        // map objects show the "Mudleaf" name (BigNarlmarches_Mageshroom, enGB key 0040bde5...), an exact InteractionSkillCheck,
        // Approach, radius 2, Lore (Nature) DC 25, pass {ItemGive, SpawnFx, HideMapObject}, fail {SpawnFx, HideMapObject, DealDamage},
        // no component teleport, dialog or trap.
        private static MountedCarriedInteractionFacts ObservedMudleaf() => new MountedCarriedInteractionFacts
        {
            ExactInteractWithObject = true,
            Component = MountedInteractionComponentKind.ExactSkillCheck,
            ApproachType = true
        };

        private sealed class FakeAction
        {
            internal readonly string Name;
            internal readonly List<FakeAction> Nested = new List<FakeAction>();
            internal FakeAction(string name, params FakeAction[] nested) { Name = name; Nested.AddRange(nested); }
        }

        private const string Ns = "Kingmaker.Designers.EventConditionActionSystem.Actions.";

        private static bool Scan(IEnumerable<FakeAction> roots, out string found) =>
            MountedSkillCheckActionScan.FindNonOrdinary(roots.Cast<object>(), node => ((FakeAction)node).Nested.Cast<object>(), node => ((FakeAction)node).Name, out found);

        private static void MudleafSkillCheckCarried()
        {
            var mudleaf = ObservedMudleaf();
            string found;
            var scripted = Scan(new[]
            {
                new FakeAction(Ns + "ItemGive"), new FakeAction(Ns + "SpawnFx"), new FakeAction(Ns + "HideMapObject"),
                new FakeAction(Ns + "SpawnFx"), new FakeAction(Ns + "HideMapObject"), new FakeAction(Ns + "DealDamage")
            }, out found);
            TestRunner.True(!scripted && found == null, "The observed Mudleaf pass and fail lists hold only verified ordinary actions.");
            mudleaf.NonOrdinaryAction = scripted;
            TestRunner.Equal("ordinary", MountedCarriedInteractionClassifier.DescribeOutcome(mudleaf), "The observed Mudleaf only rewards or hurts.");
            var cls = MountedCarriedInteractionClassifier.Classify(mudleaf);
            TestRunner.Equal(MountedCarriedInteractionClass.SkillCheck, cls, "The observed Mudleaf was not classified as an ordinary skill check.");
            var kind = MountedCarriedApproachPolicy.Classify(false, cls);
            TestRunner.Equal(MountedCarriedCommandKind.SkillCheckInteraction, kind, "The ordinary skill check was not a carried kind.");
            TestRunner.Equal(MountedCarriedApproachDisposition.Carry, MountedCarriedApproachPolicy.Decide(true, true, false, false, kind, false, false, false, false),
                "The rider's own out-of-range Mudleaf order was not carried by the mount.");
            TestRunner.Equal(MountedCarriedApproachDisposition.NotCarried, MountedCarriedApproachPolicy.Decide(false, true, false, false, kind, false, false, false, false),
                "A dismounted control must keep the native approach.");
            // Before this change (0.2.21) every skill check was Other, so the order waited on the rider's disabled agent.
            TestRunner.Equal(MountedCarriedCommandKind.None, MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.Other),
                "A map object that needs no approach must stay uncarried.");
        }

        private static void OutcomeNeverDecidesTheApproach()
        {
            MountedCarriedInteractionFacts With(Action<MountedCarriedInteractionFacts[]> change)
            {
                var box = new[] { ObservedMudleaf() };
                change(box);
                return box[0];
            }
            // level342 Bush_Bridge*/NewBridge*: InteractionSkillCheck, Approach, radius 2, a component TeleportOnSuccess.
            var bridge = With(f => f[0].ComponentTeleport = true);
            TestRunner.Equal("component teleport", MountedCarriedInteractionClassifier.DescribeOutcome(bridge), "The log names what the check does.");
            // level348 FindWay ("Wade through"): Approach, radius 4, no component teleport, a Conditional choosing TeleportParty.
            var wade = With(f => f[0].NonOrdinaryAction = true);
            TestRunner.Equal("scripted action", MountedCarriedInteractionClassifier.DescribeOutcome(wade), "The log names what the check does.");
            var direct = With(f => f[0].ApproachType = false);
            // Codex round 1 F3: an authored after-interaction scene callback (native Interact invokes it) keeps the check native.
            var callback = With(f => f[0].AfterInteractionCallback = true);
            TestRunner.Equal("after-interaction callback", MountedCarriedInteractionClassifier.DescribeOutcome(callback), "The log names what the check does.");
            var unreadable = With(f => f[0].Unreadable = true);
            TestRunner.Equal("unreadable component", MountedCarriedInteractionClassifier.DescribeOutcome(unreadable), "The log names what the check does.");
            var dialog = With(f => f[0].Dialog = true);
            TestRunner.Equal("dialog", MountedCarriedInteractionClassifier.DescribeOutcome(dialog), "The log names what the check does.");
            var trapped = With(f => f[0].Trap = true);
            TestRunner.Equal("trap", MountedCarriedInteractionClassifier.DescribeOutcome(trapped), "The log names what the check does.");
            var derived = With(f => f[0].Component = MountedInteractionComponentKind.Other);
            var notExactCommand = With(f => f[0].ExactInteractWithObject = false);
            foreach (var facts in new[] { bridge, wade, callback, unreadable, dialog, trapped })
                TestRunner.Equal(MountedCarriedCommandKind.SkillCheckInteraction, MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClassifier.Classify(facts)),
                    "A check was left to an approach the carried rider cannot make.");
            TestRunner.Equal(MountedCarriedInteractionClass.Object, MountedCarriedInteractionClassifier.Classify(derived), "A derived check is carried as an object.");
            TestRunner.Equal(MountedCarriedInteractionClass.Other, MountedCarriedInteractionClassifier.Classify(direct), "A Direct check acts natively at once and never approaches.");
            TestRunner.Equal(MountedCarriedInteractionClass.NotInteraction, MountedCarriedInteractionClassifier.Classify(notExactCommand), "A derived command type is not carried.");

            // The 0.2.21 classes from their own facts.
            var chest = new MountedCarriedInteractionFacts { ExactInteractWithObject = true, Component = MountedInteractionComponentKind.ExactChest, ApproachType = true };
            var loot = new MountedCarriedInteractionFacts { ExactInteractWithObject = true, Component = MountedInteractionComponentKind.ExactLoot, ApproachType = true };
            var directLoot = new MountedCarriedInteractionFacts { ExactInteractWithObject = true, Component = MountedInteractionComponentKind.ExactLoot };
            var door = new MountedCarriedInteractionFacts { ExactInteractWithObject = true, Component = MountedInteractionComponentKind.Door, ApproachType = true };
            var trap = new MountedCarriedInteractionFacts { ExactInteractWithObject = true, Component = MountedInteractionComponentKind.DisableTrap, ApproachType = true };
            var device = new MountedCarriedInteractionFacts { ExactInteractWithObject = true, Component = MountedInteractionComponentKind.Other, ApproachType = true };
            var corpse = new MountedCarriedInteractionFacts { ExactUnitLootUnit = true, HasTargetUnit = true };
            var corpseless = new MountedCarriedInteractionFacts { ExactUnitLootUnit = true };
            var noComponent = new MountedCarriedInteractionFacts { ExactInteractWithObject = true };
            TestRunner.Equal(MountedCarriedInteractionClass.Container, MountedCarriedInteractionClassifier.Classify(chest), "The exact chest class changed.");
            TestRunner.Equal(MountedCarriedInteractionClass.Container, MountedCarriedInteractionClassifier.Classify(loot), "The exact loot class changed.");
            TestRunner.Equal(MountedCarriedInteractionClass.Other, MountedCarriedInteractionClassifier.Classify(directLoot), "A non-approach loot component must stay Other.");
            TestRunner.Equal(MountedCarriedInteractionClass.Door, MountedCarriedInteractionClassifier.Classify(door), "The door class changed.");
            TestRunner.Equal(MountedCarriedInteractionClass.TrapDisarm, MountedCarriedInteractionClassifier.Classify(trap), "The trap class changed.");
            TestRunner.Equal(MountedCarriedInteractionClass.Object, MountedCarriedInteractionClassifier.Classify(device), "Devices, buttons, barks and dialogs the rider must reach are carried.");
            var directDevice = device;
            directDevice.ApproachType = false;
            TestRunner.Equal(MountedCarriedInteractionClass.Other, MountedCarriedInteractionClassifier.Classify(directDevice), "A Direct device acts at once and never approaches.");
            TestRunner.Equal(MountedCarriedCommandKind.ObjectInteraction, MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.Object), "An object order was left waiting.");
            TestRunner.Equal(MountedCarriedInteractionClass.UnitLoot, MountedCarriedInteractionClassifier.Classify(corpse), "The corpse class changed.");
            TestRunner.Equal(MountedCarriedInteractionClass.NotInteraction, MountedCarriedInteractionClassifier.Classify(corpseless), "A corpse order without a target is not an interaction.");
            TestRunner.Equal(MountedCarriedInteractionClass.NotInteraction, MountedCarriedInteractionClassifier.Classify(noComponent), "An interaction without a component is not carried.");
            TestRunner.Equal(MountedCarriedInteractionClass.NotInteraction, MountedCarriedInteractionClassifier.Classify(new MountedCarriedInteractionFacts()), "A non-interaction command is not carried.");
            TestRunner.Equal(MountedCarriedCommandKind.DoorInteraction, MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClassifier.Classify(door)), "A door order was not carried as a door.");
        }

        private static void UncarriedInteractionsAreSettled()
        {
            TestRunner.Equal(MountedInteractionDecision.Declined, MountedInteractionDecisionPolicy.Uncarried(false, true), "An order was left to an approach the rider cannot make.");
            TestRunner.Equal(MountedInteractionDecision.Native, MountedInteractionDecisionPolicy.Uncarried(false, false), "An order in range must act.");
            TestRunner.Equal(MountedInteractionDecision.Native, MountedInteractionDecisionPolicy.Uncarried(true, true), "Native ends the AI's own orders.");
            TestRunner.True(MountedInteractionDecisionPolicy.DeclinedFeedback("Horse").Contains("Horse"), "The player is told who cannot reach it.");
            foreach (MountedCarriedCommandKind kind in Enum.GetValues(typeof(MountedCarriedCommandKind)))
                TestRunner.Equal(kind == MountedCarriedCommandKind.None || kind == MountedCarriedCommandKind.Ability,
                    MountedCarriedApproachPolicy.ShortEndFeedback(kind, "Horse") == null, "Turn-based short end feedback of " + kind + ".");
        }

        private static void OrdinaryActionScan()
        {
            string found;
            // level348 FindWay passed actions: UnlockFlag, Conditional (IfTrue TeleportParty, IfFalse TeleportParty), UnlockFlag,
            // DisableMapObjectInteraction. The flag (world state other scripts react to) is already outside the verified set.
            var wade = new[]
            {
                new FakeAction(Ns + "DisableMapObjectInteraction"),
                new FakeAction(Ns + "Conditional", new FakeAction(Ns + "TeleportParty"), new FakeAction(Ns + "TeleportParty")),
            };
            TestRunner.True(Scan(wade, out found) && found == Ns + "TeleportParty", "The nested crossing teleport was not found.");
            TestRunner.True(Scan(new[] { new FakeAction(Ns + "UnlockFlag") }, out found) && found == Ns + "UnlockFlag", "A flag change is not a verified ordinary action.");
            // Codex round 1 F2: RunCommand orders a unit to act; it and any unknown type are non-ordinary, also inside wrappers.
            TestRunner.True(Scan(new[] { new FakeAction(Ns + "RandomAction", new FakeAction(Ns + "SpawnFx"), new FakeAction(Ns + "RunCommand")) }, out found) &&
                found == Ns + "RunCommand", "A RunCommand inside a random branch was admitted.");
            TestRunner.True(Scan(new[] { new FakeAction("SomeMod.Actions.Whatever") }, out found) && found == "SomeMod.Actions.Whatever", "An unknown action type was admitted.");
            var holder = new[] { new FakeAction(Ns + "RunActionHolder", new FakeAction(Ns + "Conditional", new FakeAction(Ns + "StartDialog"))) };
            TestRunner.True(Scan(holder, out found) && found == Ns + "StartDialog", "A dialog two levels down was not found.");
            foreach (var name in new[] { "TeleportParty", "PlayCutscene", "StartDialog", "Spawn", "PartyUnits", "StartCombat", "TimeSkip", "OpenDoor", "GiveObjective", "MakeAutoSave", "AttachBuff", "DetachBuff" })
                TestRunner.True(Scan(new[] { new FakeAction(Ns + name) }, out found) && found == Ns + name, "An action outside the verified set was admitted: " + name + ".");
            foreach (var name in MountedSkillCheckActionScan.OrdinaryLeafActionTypes)
                TestRunner.True(!Scan(new[] { new FakeAction(name) }, out found) && found == null, "A verified ordinary leaf was refused: " + name + ".");
            var wrapped = new[]
            {
                new FakeAction(Ns + "Conditional", new FakeAction(Ns + "ItemGive"), new FakeAction(Ns + "RandomAction", new FakeAction(Ns + "DealDamage"),
                    new FakeAction(Ns + "RunActionHolder", new FakeAction(Ns + "ShowBarkShared"))))
            };
            TestRunner.True(!Scan(wrapped, out found), "Ordinary leaves inside the three verified wrappers must be admitted.");
            TestRunner.True(!Scan(new FakeAction[0], out found) && found == null, "An empty action list is ordinary.");
            TestRunner.True(!MountedSkillCheckActionScan.FindNonOrdinary(null, null, null, out found), "No lists is ordinary.");

            var loop = new FakeAction(Ns + "Conditional");
            loop.Nested.Add(loop);
            TestRunner.True(!Scan(new[] { loop }, out found), "A self-referencing tree must terminate without a false verdict.");

            var deep = new FakeAction(Ns + "SpawnFx");
            for (var i = 0; i <= MountedSkillCheckActionScan.MaximumDepth; i++) deep = new FakeAction(Ns + "Conditional", deep);
            TestRunner.True(Scan(new[] { deep }, out found) && found == "<scan bound>", "A tree deeper than the bound must count as non-ordinary.");
            var wide = Enumerable.Range(0, MountedSkillCheckActionScan.MaximumNodes + 1).Select(i => new FakeAction(Ns + "SpawnFx")).ToArray();
            TestRunner.True(Scan(wide, out found) && found == "<scan bound>", "A tree larger than the bound must count as non-ordinary.");
            // Codex round 1 note: the bound is charged per enumerated reference, so one action repeated past the bound also stops it.
            var one = new FakeAction(Ns + "SpawnFx");
            TestRunner.True(Scan(Enumerable.Repeat(one, MountedSkillCheckActionScan.MaximumNodes + 1).ToArray(), out found) && found == "<scan bound>",
                "A list repeating one action past the bound must stop at the bound.");
            var withinBounds = Enumerable.Range(0, MountedSkillCheckActionScan.MaximumNodes).Select(i => new FakeAction(Ns + "SpawnFx")).ToArray();
            TestRunner.True(!Scan(withinBounds, out found), "A tree at the bound is scanned completely.");
        }

        private static void GroundOrderDisplacement()
        {
            bool Displaces(MountedCarriedCommandKind kind = MountedCarriedCommandKind.SkillCheckInteraction, bool started = false, bool finished = false,
                bool ai = false) => MountedCarriedApproachPolicy.NewerOrderDisplacesRiderOrder(kind, started, finished, ai);
            TestRunner.True(Displaces(), "A redirect must end the rider's pending plant order (no delayed check on the abandoned bush).");
            TestRunner.True(Displaces(MountedCarriedCommandKind.ContainerInteraction), "A redirect must end the rider's pending chest order as well.");
            TestRunner.True(!Displaces(started: true), "A started interaction is native's to finish.");
            TestRunner.True(!Displaces(finished: true), "A finished order needs nothing.");
            TestRunner.True(!Displaces(ai: true), "An AI order is not the player's to replace.");
            // Codex round 2 F4: no range exception. Native InterruptAndRemoveCommand(Move) removes the paired Standard slot whatever the range,
            // so even a short redirect ends the pending plant order (the decision has no range input).
            TestRunner.True(!Displaces(MountedCarriedCommandKind.Ability) && !Displaces(MountedCarriedCommandKind.None),
                "Spells and uncarried commands keep their existing handling.");
            TestRunner.True(Displaces(MountedCarriedCommandKind.TrapInteraction), "On foot a walk ends a trap order; mounted it must too (X107).");
        }

        private static void StickTakeoverCapture()
        {
            bool Captures(MountedCarriedCommandKind kind = MountedCarriedCommandKind.SkillCheckInteraction, bool started = false, bool finished = false,
                bool ai = false, bool inRange = false) => MountedCarriedApproachPolicy.StickCapturesRiderOrder(kind, started, finished, ai, inRange);
            TestRunner.True(Captures(), "An unticked out-of-range plant order present at a stick takeover must be captured.");
            TestRunner.True(Captures(MountedCarriedCommandKind.ContainerInteraction), "An out-of-range chest order is captured as well.");
            TestRunner.True(!Captures(inRange: true), "An in-range chest clicked under a held stick is never captured (Codex round 4 F2).");
            TestRunner.True(!Captures(started: true) && !Captures(finished: true) && !Captures(ai: true), "Started, finished and AI orders are never captured.");
            TestRunner.True(!Captures(MountedCarriedCommandKind.Ability) && Captures(MountedCarriedCommandKind.TrapInteraction), "Spells keep their handling; a trap order is one like any other.");

            object plant = new object(), stick = new object(), otherStick = new object();
            var capture = new MountedStickOrderCapture();
            capture.Begin(7, new[] { plant });
            capture.Bind(stick);
            var taken = capture.TakeForAdmission(stick, 7);
            TestRunner.True(taken.Count == 1 && ReferenceEquals(taken[0], plant), "The admitted takeover command must retire the captured plant order.");
            TestRunner.True(capture.TakeForAdmission(stick, 7).Count == 0, "A capture is spent once.");

            capture.Begin(7, new[] { plant });
            capture.Bind(stick);
            TestRunner.True(capture.TakeForAdmission(otherStick, 7).Count == 0, "A refused takeover (another command admitted later) retires nothing.");
            TestRunner.True(capture.TakeForAdmission(stick, 7).Count == 0, "The capture is discarded after a non-matching admission.");

            capture.Begin(7, new[] { plant });
            capture.Bind(stick);
            TestRunner.True(capture.TakeForAdmission(stick, 8).Count == 0, "Another pair generation retires nothing.");

            capture.Begin(7, new[] { plant });
            capture.Bind(stick);
            capture.Begin(7, new object[0]);
            capture.Bind(otherStick);
            TestRunner.True(capture.TakeForAdmission(stick, 7).Count == 0 && capture.TakeForAdmission(otherStick, 7).Count == 0,
                "A newer takeover replaces the capture; the replaced command retires nothing.");

            capture.Begin(7, new[] { plant });
            capture.Bind(stick);
            capture.Bind(otherStick);
            TestRunner.True(capture.TakeForAdmission(stick, 7).Count == 1, "Only the first command bound after the takeover counts.");
            TestRunner.True(capture.TakeForAdmission(stick, 7).Count == 0 && !capture.IsBound, "Nothing is bound without a takeover.");

            // Codex round 6: a refused stick command spends its capture at once (nothing kept alive), and dismount discards any capture.
            capture.Begin(7, new[] { plant });
            capture.Bind(stick);
            TestRunner.True(!capture.DiscardIfBoundTo(otherStick) && capture.IsBound && capture.Count == 1, "Another command's refusal leaves this capture.");
            TestRunner.True(capture.DiscardIfBoundTo(stick) && !capture.IsBound && capture.Count == 0, "The refused command's capture is discarded with its orders.");
            TestRunner.True(capture.TakeForAdmission(stick, 7).Count == 0, "A refused command can never retire later.");
            capture.Begin(7, new[] { plant });
            capture.Bind(stick);
            capture.Discard();
            TestRunner.True(!capture.IsBound && capture.Count == 0 && capture.TakeForAdmission(stick, 7).Count == 0, "Dismount discards a pending capture.");

            // Codex round 7: Init bound the stick, native Run threw before installing it, and the next frame's settlement retired it as an
            // orphan: the capture goes with it (the rider's slot and queued orders were never touched by the capture).
            capture.Begin(7, new[] { plant });
            TestRunner.True(!capture.DiscardUnlessBoundTo(null) && capture.Count == 1, "Between the takeover and Init's binding nothing is discarded.");
            capture.Bind(stick);
            TestRunner.True(!capture.DiscardUnlessBoundTo(stick) && capture.IsBound, "A capture whose command the drive still holds stays.");
            TestRunner.True(capture.DiscardUnlessBoundTo(null) && !capture.IsBound && capture.Count == 0, "The orphaned command's capture is spent when the drive retires it.");
            TestRunner.True(capture.TakeForAdmission(stick, 7).Count == 0, "An orphaned command can never retire the plant later.");
        }

        private static void SkillCheckReplacesOwnTravel()
        {
            var skill = MountedCarriedCommandKind.SkillCheckInteraction;
            foreach (MountedCarriedCommandKind kind in Enum.GetValues(typeof(MountedCarriedCommandKind)))
                TestRunner.Equal(kind != MountedCarriedCommandKind.None && kind != MountedCarriedCommandKind.Ability,
                    MountedCarriedApproachPolicy.ReplacesOwnPlayerTravel(kind),
                    "The shared travel eligibility changed for " + kind + ".");
            bool Replace(bool first = true, bool tb = false, bool player = true, bool ownTravel = true, bool otherSlot = false, bool queueEmpty = true) =>
                MountedCarriedApproachPolicy.NewOrderReplacesOwnTravel(skill, first, tb, player, ownTravel, otherSlot, queueEmpty);
            TestRunner.True(Replace(), "A new real-time Mudleaf click must replace the pair's own earlier player travel.");
            TestRunner.True(!Replace(first: false), "A waiting skill check must never cancel a later player move (the newer order wins).");
            TestRunner.True(!Replace(tb: true), "Turn-based movement is never replaced by an object order.");
            TestRunner.True(!Replace(player: false), "A non-player skill check never replaces player travel.");
            TestRunner.True(!Replace(ownTravel: false), "Only the exact player travel held when the order ran yields; a delegated or later move does not.");
            TestRunner.True(!Replace(otherSlot: true), "Another mount action keeps the mount.");
            TestRunner.True(!Replace(queueEmpty: false), "Queued mount work keeps its movement.");
        }

        private static void SkillCheckWording()
        {
            var kind = MountedCarriedCommandKind.SkillCheckInteraction;
            TestRunner.Equal("Mounted skill check accepted: Horse approach, rider attempts.", MountedCarriedApproachPolicy.Feedback(kind, "Horse"),
                "A skill attempt must not be reported as opening a container.");
            TestRunner.True(MountedCarriedApproachPolicy.ExhaustedFeedback(kind, "Horse").StartsWith("Mounted skill check cancelled: Horse cannot reach"),
                "An unreachable skill check must refuse with its own wording.");
            TestRunner.Equal(kind, MountedCarriedApproachPolicy.ParseKind("SkillCheckInteraction"), "The terminal kind text must round-trip.");
        }

        private static void CorpseLootOrdersCarried()
        {
            TestRunner.Equal(MountedCarriedCommandKind.ContainerInteraction, MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.UnitLoot),
                "The native corpse loot order (UnitLootUnit) was not carried by the mount.");
            TestRunner.Equal(MountedCarriedApproachDisposition.Carry, MountedCarriedApproachPolicy.Decide(true, true, false, false,
                MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.UnitLoot), false, false, false, false),
                "The rider's own out-of-range corpse order was not carried.");
            TestRunner.Equal(MountedCarriedApproachDisposition.NotCarried, MountedCarriedApproachPolicy.Decide(true, true, true, false,
                MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.UnitLoot), false, false, false, false),
                "An already-started (in-range) corpse order must stay with the native rider command.");
            TestRunner.Equal(MountedCarriedApproachDisposition.NotCarried, MountedCarriedApproachPolicy.Decide(true, true, false, false,
                MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.UnitLoot), false, false, true, false),
                "An AI loot order must stay native.");
            TestRunner.Equal(MountedCarriedApproachDisposition.NotCarried, MountedCarriedApproachPolicy.Decide(false, true, false, false,
                MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.UnitLoot), false, false, false, false),
                "An unmounted looter must keep the native approach.");
            TestRunner.True(MountedCarriedApproachPolicy.NewOrderReplacesOwnTravel(
                MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.UnitLoot), true, false, true, true, false, true),
                "A real-time corpse click must replace the pair's own earlier travel, as native Run does for the rider.");
            TestRunner.True(!MountedCarriedApproachPolicy.NewOrderReplacesOwnTravel(
                MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.UnitLoot), false, false, true, true, false, true),
                "A waiting corpse order must never cancel a later player move.");
        }

        private static void ContainerOrdersCarried()
        {
            TestRunner.Equal(MountedCarriedCommandKind.ContainerInteraction, MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.Container), "A chest or loot order was not classified.");
            TestRunner.Equal(MountedCarriedCommandKind.TrapInteraction, MountedCarriedApproachPolicy.Classify(false, MountedCarriedInteractionClass.TrapDisarm), "The trap classification changed.");
            TestRunner.Equal(MountedCarriedCommandKind.Ability, MountedCarriedApproachPolicy.Classify(true, MountedCarriedInteractionClass.NotInteraction), "The ability classification changed.");
            foreach (var other in new[] { MountedCarriedInteractionClass.Other, MountedCarriedInteractionClass.NotInteraction })
                TestRunner.Equal(MountedCarriedCommandKind.None, MountedCarriedApproachPolicy.Classify(false, other), "A non-container interaction was carried: " + other + ".");
            TestRunner.Equal(MountedCarriedApproachDisposition.Carry, MountedCarriedApproachPolicy.Decide(true, true, false, false,
                MountedCarriedCommandKind.ContainerInteraction, false, false, false, false), "The rider's own container order was not carried.");
            TestRunner.Equal(MountedCarriedApproachDisposition.NotCarried, MountedCarriedApproachPolicy.Decide(true, true, false, false,
                MountedCarriedCommandKind.ContainerInteraction, false, false, false, true), "A simulated (hover) container order was carried.");
            TestRunner.Equal(MountedCarriedApproachDisposition.NotCarried, MountedCarriedApproachPolicy.Decide(true, false, false, false,
                MountedCarriedCommandKind.ContainerInteraction, false, false, false, false), "Another unit's container order was carried.");
            TestRunner.Equal(MountedCarriedApproachDisposition.NotCarried, MountedCarriedApproachPolicy.Decide(true, true, true, false,
                MountedCarriedCommandKind.ContainerInteraction, false, false, false, false), "A started (in-range) container order was carried.");
            TestRunner.True(MountedCarriedApproachPolicy.Feedback(MountedCarriedCommandKind.ContainerInteraction, "Horse").Contains("Horse"), "The accepted feedback must name the mount.");
        }

        private static void TerminalKindWording()
        {
            TestRunner.Equal(MountedCarriedCommandKind.ContainerInteraction, MountedCarriedApproachPolicy.ParseKind("ContainerInteraction"), "Container kind text did not parse.");
            TestRunner.Equal(MountedCarriedCommandKind.TrapInteraction, MountedCarriedApproachPolicy.ParseKind("TrapInteraction"), "Trap kind text did not parse.");
            TestRunner.Equal(MountedCarriedCommandKind.Ability, MountedCarriedApproachPolicy.ParseKind("unexpected"), "An unknown kind must keep the ability wording.");
            TestRunner.True(MountedCarriedApproachPolicy.ExhaustedFeedback(MountedCarriedCommandKind.ContainerInteraction, "Horse").StartsWith("Mounted interaction cancelled"),
                "An unreachable container must refuse with its own wording.");
        }

        private static void TrapGroupStopScope()
        {
            TestRunner.True(MountedTrapGroupStopPolicy.ShouldForward(true, false, true, true), "The accepted trap click must stop the selected rider's mount.");
            TestRunner.True(!MountedTrapGroupStopPolicy.ShouldForward(false, false, true, true), "An InterruptMove outside an accepted trap click must not reach the mount.");
            TestRunner.True(!MountedTrapGroupStopPolicy.ShouldForward(true, true, true, true), "A hover or prediction simulation must not stop the mount.");
            TestRunner.True(!MountedTrapGroupStopPolicy.ShouldForward(true, false, false, true), "An unmounted pair has no mount travel to stop.");
            TestRunner.True(!MountedTrapGroupStopPolicy.ShouldForward(true, false, true, false), "Another unit's stop must not reach this pair's mount.");
            TestRunner.True(MountedTrapGroupStopPolicy.IsAcceptedTrapClickScope(true, 10, 10, true), "The open same-frame trap scope was not recognised.");
            TestRunner.True(!MountedTrapGroupStopPolicy.IsAcceptedTrapClickScope(true, 9, 10, true), "A scope left open from an earlier frame must not count.");
            TestRunner.True(!MountedTrapGroupStopPolicy.IsAcceptedTrapClickScope(true, 10, 10, false), "A chest or other object click is not a trap stop.");
            TestRunner.True(!MountedTrapGroupStopPolicy.IsAcceptedTrapClickScope(false, 10, 10, true), "A closed scope must not count.");
            TestRunner.True(MountedTrapGroupStopPolicy.OpensTrapClickScope(true, false, false), "A real disarm click opens the stop scope.");
            TestRunner.True(MountedTrapGroupStopPolicy.OpensTrapClickScope(false, true, false), "A real click on an object with a visible trap opens the stop scope.");
            TestRunner.True(!MountedTrapGroupStopPolicy.OpensTrapClickScope(true, true, true), "A hover or turn-based prediction simulation never opens it.");
            TestRunner.True(!MountedTrapGroupStopPolicy.OpensTrapClickScope(false, false, false), "An ordinary chest or object click never opens it.");
        }

        private static void ContainerOrderReplacesOwnTravel()
        {
            bool Replace(MountedCarriedCommandKind kind = MountedCarriedCommandKind.ContainerInteraction, bool first = true, bool tb = false,
                bool player = true, bool ownTravel = true, bool otherSlot = false, bool queueEmpty = true) =>
                MountedCarriedApproachPolicy.NewOrderReplacesOwnTravel(kind, first, tb, player, ownTravel, otherSlot, queueEmpty);
            TestRunner.True(Replace(), "A new real-time chest order must replace the pair's own player travel.");
            TestRunner.True(!Replace(first: false), "A waiting order never cancels a later player move.");
            TestRunner.True(!Replace(tb: true), "Turn-based movement is never replaced by an object order.");
            TestRunner.True(!Replace(player: false), "A non-player order never replaces player travel.");
            TestRunner.True(!Replace(ownTravel: false), "Only the pair's own player-created UnitMoveTo yields.");
            TestRunner.True(!Replace(otherSlot: true), "A mount with another live slot keeps it.");
            TestRunner.True(!Replace(queueEmpty: false), "A queued mount order keeps its movement.");
            TestRunner.True(!Replace(kind: MountedCarriedCommandKind.Ability), "Spells keep the existing deferral.");
            // The native group stop reaches a trap ordered with the mouse only; by icon or gamepad this is what ends the walk.
            TestRunner.True(Replace(kind: MountedCarriedCommandKind.TrapInteraction) && Replace(kind: MountedCarriedCommandKind.DoorInteraction),
                "A new trap or door order must replace the pair's own player travel.");
        }

        private static void PartyReinitialisationRetention()
        {
            TestRunner.Equal(PartyRemovalDisposition.DeferUntilReinitialisationEnds, PartyReinitialisationRetentionPolicy.OnRemoved(true, true),
                "A member that stays in game during party selection must wait for the re-add.");
            TestRunner.Equal(PartyRemovalDisposition.CleanupNow, PartyReinitialisationRetentionPolicy.OnRemoved(true, false),
                "A member left out of the new group must be cleaned up at once.");
            TestRunner.Equal(PartyRemovalDisposition.CleanupNow, PartyReinitialisationRetentionPolicy.OnRemoved(false, true),
                "An ordinary removal outside party selection must be cleaned up at once.");
            TestRunner.True(PartyReinitialisationRetentionPolicy.RetainAtEnd(true, true), "A member back in the party must keep its pair.");
            TestRunner.True(!PartyReinitialisationRetentionPolicy.RetainAtEnd(false, true), "A member not re-added must be cleaned up.");
            TestRunner.True(!PartyReinitialisationRetentionPolicy.RetainAtEnd(true, false), "A member out of game must be cleaned up.");
        }

        private static void ProgressingChase()
        {
            TestRunner.True(MountedChaseProgressPolicy.IsProgressingChase(false, true, 12f, 10f), "A closing chase must count as progress.");
            TestRunner.True(!MountedChaseProgressPolicy.IsProgressingChase(false, true, 12f, 11.9f), "Less than the epsilon is not progress.");
            TestRunner.True(!MountedChaseProgressPolicy.IsProgressingChase(true, true, 12f, 10f), "A Charge repath always counts.");
            TestRunner.True(!MountedChaseProgressPolicy.IsProgressingChase(false, false, 12f, 10f), "An unadmitted-after-move repath always counts.");
            TestRunner.True(!MountedChaseProgressPolicy.IsProgressingChase(false, true, float.NaN, 10f), "No baseline distance is not progress.");

            // Before F4 a target walking toward the pair faulted the approach on its fifth drift repath.
            var before = Approaching();
            var faulted = false;
            for (var i = 0; i < MountedCombatTransaction.MaximumRepaths + 1; i++) faulted |= !before.TryRepath("t");
            TestRunner.True(faulted, "The counted allowance must still be bounded.");

            var chase = Approaching();
            for (var i = 0; i < 12; i++) TestRunner.True(chase.TryRepath("t", true), "A closing chase repath was refused at " + i + ".");
            TestRunner.Equal(0, chase.RepathCount, "Progressing repaths must not consume the counted allowance.");
            TestRunner.Equal(12, chase.ProgressingRepathCount, "Progressing repaths must be recorded.");
            for (var i = 0; i < MountedCombatTransaction.MaximumRepaths; i++) TestRunner.True(chase.TryRepath("t", false), "A counted repath was refused early.");
            TestRunner.True(!chase.TryRepath("t", false), "A no-progress chase must still exhaust the allowance.");

            var bounded = Approaching();
            for (var i = 0; i < MountedCombatTransaction.MaximumProgressingRepaths; i++) bounded.TryRepath("t", true);
            TestRunner.True(bounded.TryRepath("t", true) && bounded.RepathCount == 1, "Beyond the progressing bound a chase repath counts again.");
            TestRunner.True(!Approaching().TryRepath("other", true), "A repath for another target must be refused.");
        }

        private static void ApproachAllowance()
        {
            TestRunner.Equal(2f, MountedChaseProgressPolicy.ApproachAllowanceSeconds(false, true, 10f, 5f), "The allowance is the travel time to the gap.");
            TestRunner.Equal(MountedChaseProgressPolicy.MaximumApproachAllowanceSeconds, MountedChaseProgressPolicy.ApproachAllowanceSeconds(false, true, 200f, 5f), "The allowance is capped.");
            TestRunner.Equal(0f, MountedChaseProgressPolicy.ApproachAllowanceSeconds(true, true, 10f, 5f), "Charge keeps its bound.");
            TestRunner.Equal(0f, MountedChaseProgressPolicy.ApproachAllowanceSeconds(false, false, 10f, 5f), "No approach, no allowance.");
            TestRunner.Equal(0f, MountedChaseProgressPolicy.ApproachAllowanceSeconds(false, true, -1f, 5f), "No gap, no allowance.");
        }

        private static void RoutineContinuation()
        {
            TestRunner.True(MountedRoutineContinuationPolicy.MayContinue(false, true, true, true, true), "A started routine whose target died must continue natively.");
            TestRunner.True(!MountedRoutineContinuationPolicy.MayContinue(false, true, true, true, false), "A standing target out of reach keeps the existing termination.");
            TestRunner.True(!MountedRoutineContinuationPolicy.MayContinue(false, true, true, false, true), "No remaining planned attack: nothing to continue.");
            TestRunner.True(!MountedRoutineContinuationPolicy.MayContinue(false, true, false, true, true), "A routine that delivered nothing does not continue.");
            TestRunner.True(!MountedRoutineContinuationPolicy.MayContinue(true, true, true, true, true), "Charge never continues on another target.");
            TestRunner.True(!MountedRoutineContinuationPolicy.MayContinue(false, false, true, true, true), "Only an attacking transaction continues.");
            TestRunner.True(MountedRoutineContinuationPolicy.WithinNativeContinuationRange(31f, 0.5f, 0.5f, 30.48f), "The native five-foot margin plus bow range admits the next goblin.");
            TestRunner.True(!MountedRoutineContinuationPolicy.WithinNativeContinuationRange(3.6f, 0.5f, 0.5f, 1.0f), "A melee continuation is limited to reach plus five feet.");

            var transaction = new MountedCombatTransaction();
            transaction.Arm(MountedCombatActionKind.RiderRanged);
            transaction.AcceptTarget("a", false);
            TestRunner.True(!transaction.TryContinueOnTarget("a", "b"), "A continuation before the routine started must be refused.");
            transaction.TryStartSingleAttack("a");
            TestRunner.True(!transaction.TryContinueOnTarget("x", "b"), "A continuation from a foreign target must be refused.");
            TestRunner.True(!transaction.TryContinueOnTarget("a", "a"), "A continuation onto the same target must be refused.");
            TestRunner.True(transaction.TryContinueOnTarget("a", "b") && transaction.TargetId == "b" && transaction.ContinuationTargetCount == 1, "The continuation did not move the transaction.");
            TestRunner.True(transaction.Complete("b"), "The continued routine must complete against its current target.");
        }

        private static void HorseGait()
        {
            const float Horse = 5.08f;
            bool Trot(bool horse = true, NativeGait gait = NativeGait.Slow, NativeGait type = NativeGait.Normal, bool overrideSpeed = false,
                bool combat = false, bool tb = false, float? limit = 3.048f, float own = Horse) =>
                MountedHorseGaitPolicy.ShouldShowTrot(horse, gait, type, overrideSpeed, combat, tb, limit, own, Horse);
            TestRunner.True(Trot(), "A party-paced unimpaired Horse must show its run cycle.");
            TestRunner.True(!Trot(gait: NativeGait.Normal), "A Horse already at Normal is left alone.");
            TestRunner.True(!Trot(type: NativeGait.Slow), "An explicit slow move keeps walking.");
            TestRunner.True(!Trot(gait: NativeGait.Stealth, type: NativeGait.Normal), "Stealth keeps its gait.");
            TestRunner.True(!Trot(gait: NativeGait.Charge, type: NativeGait.Charge), "Charge keeps its gait.");
            TestRunner.True(!Trot(own: 0.5f * Horse), "An impaired Horse (encumbrance, terrain, conditions) keeps walking.");
            TestRunner.True(!Trot(limit: null), "A solo Horse below its speed for another reason keeps walking.");
            TestRunner.True(!Trot(limit: 1.5f), "A pace below the trot floor keeps walking.");
            TestRunner.True(!Trot(combat: true), "Combat movement keeps the native gait.");
            TestRunner.True(!Trot(tb: true), "Turn-based movement keeps the native gait.");
            TestRunner.True(!Trot(overrideSpeed: true), "An overridden command speed keeps the native gait.");
            TestRunner.True(!Trot(horse: false), "Only the exact KMC Horse is presented differently.");
        }

        private static MountedCombatTransaction Approaching()
        {
            var transaction = new MountedCombatTransaction();
            transaction.Arm(MountedCombatActionKind.RiderMelee);
            transaction.AcceptTarget("t", true);
            return transaction;
        }
    }
}
