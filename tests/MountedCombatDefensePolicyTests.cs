using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    internal static class MountedCombatDefensePolicyTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("mounted combat check must strictly exceed the attack result", StrictComparison);
            runner.Run("mounted combat refuses what is not an eligible attempt", Refusals);
            runner.Run("mounted combat own-turn use spends that turn's Swift", OwnTurn);
            runner.Run("mounted combat off-turn use borrows even after a spent Swift", OffTurnBorrows);
            runner.Run("mounted combat second use in the round is refused until renewal", OncePerRound);
            runner.Run("mounted combat debt is charged once at the next preparation and then renews", DebtAndRenewal);
            runner.Run("mounted combat real time spends one window", RealTime);
            runner.Run("mounted combat mode changes refund nothing", ModeChanges);
            runner.Run("the reaction state's whole transition table", TransitionTable);
            runner.Run("no order of events charges a reaction twice or lets an owed one go", DebtNeverEscapes);
            runner.Run("a class reaction shares the Swift budget and debt, not the feat's use", ClassReaction);
        }

        private static MountedCombatDefenseFacts Eligible(bool turnBased, bool riderTurn, bool swift) => new MountedCombatDefenseFacts
        {
            WouldHit = true, HasNumericAttackResult = true, OwnsFeat = true, PreferenceOn = true, RiderCanAct = true,
            TurnBased = turnBased, RiderTurn = riderTurn, SwiftAvailable = swift
        };

        private static void StrictComparison()
        {
            TestRunner.True(MountedCombatDefensePolicy.Negates(26, 25), "A greater check negates.");
            TestRunner.True(!MountedCombatDefensePolicy.Negates(25, 25), "Equality fails.");
            TestRunner.True(!MountedCombatDefensePolicy.Negates(24, 25), "A lower check fails.");
        }

        private static void Refusals()
        {
            Refused(f => f.WouldHit = false, MountedCombatDefenseRefusal.NotAHit, "A miss is unaffected.");
            Refused(f => f.HasNumericAttackResult = false, MountedCombatDefenseRefusal.NoNumericAttackResult, "An automatic hit has no result to exceed.");
            Refused(f => f.AttackForcedToHit = true, MountedCombatDefenseRefusal.ForcedHit, "A hit the engine will force afterward commits nothing.");
            Refused(f => f.OwnsFeat = false, MountedCombatDefenseRefusal.NoFeat, "A rider without the feat is unaffected.");
            Refused(f => f.PreferenceOn = false, MountedCombatDefenseRefusal.PreferenceOff, "The preference holds the reaction back.");
            Refused(f => f.RiderCanAct = false, MountedCombatDefenseRefusal.RiderCannotAct, "An incapacitated rider cannot react.");
            Refused(f => f.RiderFlatFooted = true, MountedCombatDefenseRefusal.RiderFlatFooted, "A flat-footed rider cannot react.");
        }

        private static void Refused(System.Action<Box> change, MountedCombatDefenseRefusal expected, string message)
        {
            var box = new Box { Value = Eligible(true, false, true) };
            change(box);
            MountedCombatDefenseCommitment commitment;
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(box.Value, out commitment) == expected && commitment == MountedCombatDefenseCommitment.None, message);
        }

        private sealed class Box
        {
            internal MountedCombatDefenseFacts Value;
            internal bool WouldHit { set { Value.WouldHit = value; } }
            internal bool HasNumericAttackResult { set { Value.HasNumericAttackResult = value; } }
            internal bool AttackForcedToHit { set { Value.AttackForcedToHit = value; } }
            internal bool OwnsFeat { set { Value.OwnsFeat = value; } }
            internal bool PreferenceOn { set { Value.PreferenceOn = value; } }
            internal bool RiderCanAct { set { Value.RiderCanAct = value; } }
            internal bool RiderFlatFooted { set { Value.RiderFlatFooted = value; } }
        }

        private static void OwnTurn()
        {
            MountedCombatDefenseCommitment commitment;
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(Eligible(true, true, true), out commitment) == MountedCombatDefenseRefusal.None && commitment == MountedCombatDefenseCommitment.SpendCurrentSwift, "The own-turn use is the current Swift.");
            var after = MountedCombatDefensePolicy.Commit(default(MountedCombatDefenseState), commitment);
            TestRunner.True(after.ChargeSwift && after.State.Spent && !after.State.Owed, "It charges now and leaves no debt.");
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(Eligible(true, true, false), out commitment) == MountedCombatDefenseRefusal.SwiftUnavailable, "A turn without its Swift cannot react.");
        }

        private static void OffTurnBorrows()
        {
            MountedCombatDefenseCommitment commitment;
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(Eligible(true, false, false), out commitment) == MountedCombatDefenseRefusal.None && commitment == MountedCombatDefenseCommitment.BorrowNextSwift, "A Swift spent last turn is not debt against the next.");
            var after = MountedCombatDefensePolicy.Commit(default(MountedCombatDefenseState), commitment);
            TestRunner.True(!after.ChargeSwift && after.State.Spent && after.State.Owed, "Borrowing records the debt and charges nothing yet.");
        }

        private static void OncePerRound()
        {
            MountedCombatDefenseCommitment commitment;
            var facts = Eligible(true, false, true);
            facts.State = MountedCombatDefensePolicy.Commit(default(MountedCombatDefenseState), MountedCombatDefenseCommitment.BorrowNextSwift).State;
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(facts, out commitment) == MountedCombatDefenseRefusal.UsageSpent, "A later attack in the round cannot reuse it.");
            facts.State = new MountedCombatDefenseState { Owed = true };
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(facts, out commitment) == MountedCombatDefenseRefusal.SwiftOwed, "An unpaid debt blocks a further immediate action.");
        }

        private static void DebtAndRenewal()
        {
            var borrowed = MountedCombatDefensePolicy.Commit(default(MountedCombatDefenseState), MountedCombatDefenseCommitment.BorrowNextSwift).State;
            var prepared = MountedCombatDefensePolicy.RiderTurnPrepared(borrowed);
            TestRunner.True(prepared.ChargeSwift && !prepared.State.Any, "The next preparation pays the debt and renews the use.");
            var again = MountedCombatDefensePolicy.RiderTurnPrepared(prepared.State);
            TestRunner.True(!again.ChargeSwift && !again.State.Any, "The debt is charged exactly once.");
            MountedCombatDefenseCommitment commitment;
            var onTurn = Eligible(true, true, false); onTurn.State = prepared.State;
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(onTurn, out commitment) == MountedCombatDefenseRefusal.SwiftUnavailable, "The paying turn has no Swift to react with.");
            var offTurn = Eligible(true, false, false); offTurn.State = prepared.State;
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(offTurn, out commitment) == MountedCombatDefenseRefusal.None && commitment == MountedCombatDefenseCommitment.BorrowNextSwift, "After the paying turn the rider may borrow again.");
            var own = MountedCombatDefensePolicy.Commit(default(MountedCombatDefenseState), MountedCombatDefenseCommitment.SpendCurrentSwift).State;
            TestRunner.True(!MountedCombatDefensePolicy.RiderTurnPrepared(own).ChargeSwift, "An own-turn use owes nothing at the next preparation.");
        }

        private static void RealTime()
        {
            MountedCombatDefenseCommitment commitment;
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(Eligible(false, false, true), out commitment) == MountedCombatDefenseRefusal.None && commitment == MountedCombatDefenseCommitment.RealTimeWindow, "Real time has no off-turn borrowing.");
            var after = MountedCombatDefensePolicy.Commit(default(MountedCombatDefenseState), commitment);
            TestRunner.True(after.ChargeSwift && after.State.Window && after.State.UsageSpent, "It charges the native cooldown and holds the use.");
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(Eligible(false, false, false), out commitment) == MountedCombatDefenseRefusal.SwiftUnavailable, "A running Swift cooldown refuses.");
        }

        // Every state (feat use Spent, debt Owed, running Window) and everything that can happen to it. "+" is one native Swift charge.
        // Outside combat and before a fight is prepared the engine keeps no cooldown, so nothing is charged there.
        //   away:     real time outside combat (a trap, leaving a fight, a loaded world at peace)
        //   joining:  in combat, the fight not prepared yet
        //   fight:    real time in a prepared fight (it was just prepared, the mode changed, a world was loaded into it)
        //   turn:     the native preparation of the unit's turn
        //   expire:   six seconds passed. The timed states end there, also while the engine still has their buffs attached (its cleanup
        //             comes after these events, in turn-based combat only on the owner's turn): the service reads them by their end.
        private static readonly string[,] Transitions =
        {
            // state   away   joining fight  turn   expire
            { "-",     "-",   "-",    "-",   "-",   "-" },
            { "S",     "W",   "W",    "W",   "-",   "S" },
            { "O",     "OW",  "OW",   "W+",  "-+",  "O" },
            { "SO",    "OW",  "OW",   "W+",  "-+",  "SO" },
            { "W",     "W",   "W",    "W",   "-+",  "-" },
            { "OW",    "OW",  "OW",   "W+",  "-+",  "-" }
        };
        private static readonly string[] Events = { "away", "joining", "fight", "turn", "expire" };

        private static string Name(MountedCombatDefenseState state)
        {
            var name = (state.Spent ? "S" : "") + (state.Owed ? "O" : "") + (state.Window ? "W" : "");
            return name.Length == 0 ? "-" : name;
        }

        private static MountedCombatDefenseState Parse(string name) =>
            new MountedCombatDefenseState { Spent = name.Contains("S"), Owed = name.Contains("O"), Window = name.Contains("W") };

        // What is attached to the unit: the untimed state, and the timed one with whether its end has passed.
        private struct Attached
        {
            internal MountedCombatDefenseState State;
            internal bool Elapsed;
            // As MountedCombatDefenseService.ReadState reads it. A debt beside a window is timed with it.
            internal MountedCombatDefenseState Read => State.Window && Elapsed ? new MountedCombatDefenseState { Spent = State.Spent } : State;
        }

        // One event as the service carries it out on what it reads; cleaning says whether the engine's cleanup has run as well.
        private static Attached Happen(Attached attached, string happening, bool cleaning, out bool charged)
        {
            charged = false;
            if (happening == "expire")
            {
                attached.Elapsed |= attached.State.Window;
                return cleaning ? new Attached { State = attached.Read } : attached;
            }
            var read = attached.Read; var next = Happen(read, happening); charged = next.ChargeSwift;
            return next.State.Equals(read) ? attached : new Attached { State = next.State };
        }

        private static MountedCombatDefenseTransition Happen(MountedCombatDefenseState state, string happening)
        {
            switch (happening)
            {
                case "turn": return MountedCombatDefensePolicy.Settle(MountedCombatDefensePolicy.RiderTurnPrepared(state), true);
                default: return MountedCombatDefensePolicy.Settle(MountedCombatDefensePolicy.RealTimeObserved(state, happening == "fight"), happening == "fight");
            }
        }

        private static void TransitionTable()
        {
            for (var row = 0; row < Transitions.GetLength(0); row++)
                for (var column = 0; column < Events.Length; column++)
                {
                    foreach (var cleaning in new[] { true, false })
                    {
                        bool charged;
                        var next = Happen(new Attached { State = Parse(Transitions[row, 0]) }, Events[column], cleaning, out charged);
                        TestRunner.Equal(Transitions[row, column + 1], Name(next.Read) + (charged ? "+" : ""), Transitions[row, 0] + " " + Events[column] + (cleaning ? "" : ", still attached"));
                    }
                }
        }

        // Each use, then every order of five events. A due action is charged at most once before a turn's preparation, which clears the
        // cooldown it was paid with and charges a running window anew; it is charged at the first moment the engine can keep it; and only a
        // window that ended first lets it go.
        private static void DebtNeverEscapes()
        {
            var uses = new[]
            {
                new { State = "S", Due = false }, new { State = "SO", Due = true }, new { State = "O", Due = true },
                new { State = "W", Due = false }, new { State = "OW", Due = true }
            };
            var orders = 0;
            foreach (var cleaning in new[] { true, false })
            foreach (var use in uses)
                for (var order = 0; order < 3125; order++, orders++)
                {
                    var attached = new Attached { State = Parse(use.State) }; var due = use.Due; var path = use.State + (cleaning ? "" : ", never cleaned up");
                    for (int step = 0, rest = order; step < 5; step++, rest /= 5)
                    {
                        var happening = Events[rest % 5]; var before = attached.Read; bool charged;
                        attached = Happen(attached, happening, cleaning, out charged); var state = attached.Read; path += " " + happening;
                        var payable = happening == "fight" || happening == "turn";
                        if (happening == "turn") TestRunner.True(charged == (due || before.Window) && !state.Any, path + ": a prepared turn settles everything");
                        else TestRunner.True(charged == (due && payable), path + ": charged exactly when it is due and can be kept");
                        if (charged || happening == "expire" && before.Window) due = false;
                        TestRunner.Equal(due, state.Owed, path + ": the debt is recorded while it is due");
                        if (due && happening != "expire") TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(true, true, false, true, state, out _) == MountedCombatDefenseRefusal.SwiftOwed, path + ": and blocks another reaction");
                    }
                }
            TestRunner.Equal(31250, orders, "every order was tried");
        }

        private static void ClassReaction()
        {
            MountedCombatDefenseCommitment commitment;
            var fresh = default(MountedCombatDefenseState);
            TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(false, true, false, true, fresh, out commitment) == MountedCombatDefenseRefusal.RiderCannotAct && commitment == MountedCombatDefenseCommitment.None, "A unit that cannot act spends nothing.");

            TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(true, true, false, false, fresh, out commitment) == MountedCombatDefenseRefusal.None && commitment == MountedCombatDefenseCommitment.BorrowNextSwift, "Off-turn it borrows the next Swift.");
            var off = MountedCombatDefensePolicy.CommitImmediate(fresh, commitment);
            TestRunner.True(off.State.Owed && !off.State.Spent && !off.State.Window && !off.ChargeSwift, "The debt is recorded, the feat's own use is not.");
            TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(true, true, false, true, off.State, out commitment) == MountedCombatDefenseRefusal.SwiftOwed, "A second class reaction waits for the debt.");
            var feat = Eligible(true, false, true); feat.State = off.State;
            TestRunner.True(MountedCombatDefensePolicy.Evaluate(feat, out commitment) == MountedCombatDefenseRefusal.SwiftOwed, "So does the Mounted Combat check.");
            var paid = MountedCombatDefensePolicy.RiderTurnPrepared(off.State);
            TestRunner.True(paid.ChargeSwift && !paid.State.Any, "The next preparation pays it once.");
            var borrowed = MountedCombatDefensePolicy.Commit(fresh, MountedCombatDefenseCommitment.BorrowNextSwift).State;
            TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(true, true, false, true, borrowed, out commitment) == MountedCombatDefenseRefusal.SwiftOwed, "The check's debt blocks a class reaction too.");

            TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(true, true, true, true, fresh, out commitment) == MountedCombatDefenseRefusal.None && commitment == MountedCombatDefenseCommitment.SpendCurrentSwift, "On its own turn it is that turn's Swift.");
            var own = MountedCombatDefensePolicy.CommitImmediate(fresh, commitment);
            TestRunner.True(own.ChargeSwift && !own.State.Any && MountedCombatDefensePolicy.EvaluateImmediate(true, true, true, false, own.State, out commitment) == MountedCombatDefenseRefusal.SwiftUnavailable, "It charges now and leaves no debt; a spent Swift refuses.");

            TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(true, false, false, true, fresh, out commitment) == MountedCombatDefenseRefusal.None && commitment == MountedCombatDefenseCommitment.RealTimeWindow, "In real time it is the six-second Swift.");
            var window = MountedCombatDefensePolicy.CommitImmediate(fresh, commitment);
            TestRunner.True(window.ChargeSwift && window.State.Window && !window.State.Owed, "It charges the cooldown and runs the same window.");
            TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(true, true, false, true, window.State, out commitment) == MountedCombatDefenseRefusal.SwiftOwed &&
                MountedCombatDefensePolicy.RiderTurnPrepared(window.State).ChargeSwift, "Turned turn-based inside the window: no second reaction, and the first turn pays.");
            TestRunner.True(MountedCombatDefensePolicy.EvaluateImmediate(true, false, false, false, fresh, out commitment) == MountedCombatDefenseRefusal.SwiftUnavailable, "A running cooldown refuses.");
        }

        private static void ModeChanges()
        {
            var borrowed = MountedCombatDefensePolicy.Commit(default(MountedCombatDefenseState), MountedCombatDefenseCommitment.BorrowNextSwift).State;
            var toRealTime = MountedCombatDefensePolicy.RealTimeObserved(borrowed, true);
            TestRunner.True(toRealTime.ChargeSwift && toRealTime.State.Window && !toRealTime.State.Owed && !toRealTime.State.Spent, "A borrowed Swift carried into real time is charged, and the use runs a window.");
            var own = MountedCombatDefensePolicy.Commit(default(MountedCombatDefenseState), MountedCombatDefenseCommitment.SpendCurrentSwift).State;
            var ownToRealTime = MountedCombatDefensePolicy.RealTimeObserved(own, true);
            TestRunner.True(!ownToRealTime.ChargeSwift && ownToRealTime.State.Window, "An own-turn use keeps its use across the change and owes nothing.");
            var window = new MountedCombatDefenseState { Window = true };
            TestRunner.True(!MountedCombatDefensePolicy.RealTimeObserved(window, true).ChargeSwift && MountedCombatDefensePolicy.RealTimeObserved(window, true).State.Window, "A running window is left to its native duration.");
            TestRunner.True(MountedCombatDefensePolicy.RiderTurnPrepared(window).ChargeSwift, "A window carried into turn-based combat spends the first turn's Swift.");
        }
    }
}
