using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using TurnBased.Controllers;

// One of the two leaves a fight that goes on, and comes back. The enemy, and anybody else, fights on all the time.
static class Rejoin
{
    static CombatController Fight => Restart.Fight;

    // Native turns as round:unit up to the start of this round. "act" does what it wants in a turn, which then ends.
    static List<string> Rounds(Table table, int until, Action<TurnController> act = null)
    {
        var turns = new List<string>();
        TurnController last = null;
        for (var frame = 0; frame < 6000 && Fight.RoundNumber < until; frame++)
        {
            var turn = Fight.CurrentTurn;
            if (turn != null && turn.Status != TurnController.TurnStatus.Ending && turn.Status != TurnController.TurnStatus.Ended)
            {
                if (!ReferenceEquals(turn, last))
                {
                    last = turn;
                    turns.Add(Fight.RoundNumber + ":" + turn.Unit.UniqueId);
                    act?.Invoke(turn);
                }
                if (ReferenceEquals(Fight.CurrentTurn, turn) && turn.Status != TurnController.TurnStatus.Ending) turn.ForceToEnd();
            }
            table.Frames(1);
        }
        table.Check(Fight.RoundNumber >= until, "round " + until + " is reached");
        return turns;
    }

    // As a scene does it. Without the game's mark its own controller takes a party member straight back into the fight.
    static void Leaves(Table table, UnitEntityData who) { who.Descriptor.State.IsIgnoredByCombat.Retain(); who.LeaveCombat(); table.Frames(3); }
    static void Returns(Table table, UnitEntityData who)
    {
        table.Check(!who.IsInCombat, who.UniqueId + " was away until now");
        who.Descriptor.State.IsIgnoredByCombat.Release(); who.JoinCombat(); table.Frames(2);
    }

    // The rider's one ordinary blow from the saddle, in the rider's own turn.
    static void Strike(Table table, UnitEntityData enemy, Restart.Rolls rolls, TurnController turn)
    {
        table.Frames(3);
        table.Check(Table.Standard(table.Rider) == 0 && Table.Standard(table.Mount) == 0 || !table.Riding, "both can act at the start of the shared turn");
        var before = rolls.Of(table.Rider, enemy);
        table.Attack(enemy);
        for (var frame = 0; frame < 300 && rolls.Of(table.Rider, enemy) == before && ReferenceEquals(Fight.CurrentTurn, turn); frame++) table.Frames(1);
        table.Check(rolls.Of(table.Rider, enemy) == before + 1, "round " + Fight.RoundNumber + ": the rider's own blow falls once");
        table.Check(Math.Abs(Table.Standard(table.Rider) - 6) < 0.01f, "and costs one standard action: " + Table.Standard(table.Rider));
    }

    static string All(IEnumerable<string> lines) => string.Join(",", lines.ToArray());
    static List<string> In(int round, IEnumerable<string> turns) => turns.Where(turn => turn.StartsWith(round + ":")).Select(turn => turn.Substring(turn.IndexOf(':') + 1)).ToList();

    // From this round on everything is as in any fight of a pair: one shared turn, each prepared once with nothing owed, one blow paid once.
    static void WholeRounds(Table table, UnitEntityData enemy, Restart.Rolls rolls, int from, int count)
    {
        var before = Restart.Prepared; Restart.early.Clear();
        table.Check(Fight.RoundNumber == from, "round " + from + " begins");
        var ended = Restart.ends.Count;
        var turns = Rounds(table, from + count, turn => { if (turn.Unit == table.Rider) Strike(table, enemy, rolls, turn); });
        Runner.Trace("turns " + All(turns) + "; prepares " + All(Restart.prepares) + "; early " + All(Restart.early));
        for (var round = from; round < from + count; round++)
        {
            table.Check(In(round, turns).OrderBy(name => name).SequenceEqual(new[] { "Enemy", "Rider" }), "round " + round + ": the pair has one turn, the enemy one: " + All(In(round, turns)));
            table.Check(In(round, Restart.prepares).OrderBy(name => name).SequenceEqual(new[] { "Enemy", "Mount", "Rider" }), "round " + round + ": everybody is prepared once: " + All(In(round, Restart.prepares)));
        }
        table.Check(Restart.early.Count == 0, "nobody is prepared before their costs have run out: " + All(Restart.early));
        table.Check(Restart.Prepared == before + count, "one shared turn a round");
        var by = Restart.ends.Skip(ended).GroupBy(turn => turn.Unit.UniqueId).ToDictionary(one => one.Key, one => one.Distinct().Count());
        table.Check(by["Rider"] == count && by["Mount"] == count, "and one end for each of the two: " + All(by.Select(one => one.Key + "=" + one.Value)));
        table.Check(Restart.Lines("refused").Count == 0, "no order was refused");
        table.Check(table.Riding, "the rider stays in the saddle");
    }

    static Table Begin(bool mountFirst, out UnitEntityData enemy, out Restart.Rolls rolls)
    {
        var table = Restart.Prepare();
        enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Restart.Meet(table, enemy, out rolls);
        if (mountFirst) table.Fight(table.Mount, table.Rider, enemy); else table.Fight(table.Rider, table.Mount, enemy);
        table.Check(Restart.Prepared == 1, "the fight begins with one shared turn");
        return table;
    }

    [Scenario("One of the two leaves a fight that goes on and comes back: from the next round on the pair shares its turn again and the rider strikes",
        "rider", "mount", "rider, mount acts first", "mount, mount acts first", "rider, after a blow", "mount, after a blow",
        "rider, two rounds later", "mount, two rounds later", "rider, in the enemy's turn", "mount, in the enemy's turn")]
    static void ComesBack(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var table = Begin(kind.Contains("acts first"), out enemy, out rolls);
        var who = kind.StartsWith("mount") ? table.Mount : table.Rider;
        if (kind.Contains("blow")) Strike(table, enemy, rolls, Fight.CurrentTurn);
        if (kind.Contains("enemy's turn")) table.TurnOf(enemy);
        Leaves(table, who);
        var away = new List<string>();
        if (kind.Contains("later")) away = Rounds(table, 3);
        table.Check(Restart.Prepared == 1 && !In(2, away).Contains(who.UniqueId), "nothing is shared while one is away: " + All(away));
        Returns(table, who);
        var back = Fight.RoundNumber;
        // What is left of this round is native's: it may give the one who came back a turn, as it does on foot. The pair gets nothing.
        var rest = Rounds(table, back + 1);
        Runner.Trace("away " + All(away) + "; rest of round " + back + ": " + All(rest) + "; prepares " + All(Restart.prepares));
        table.Check(Restart.Prepared == 1, "no shared turn in the round of the return");
        table.Check(rest.Count(turn => turn.EndsWith(":Mount")) <= 1 && rest.Count(turn => turn.EndsWith(":Rider")) <= 1, "nobody acts twice after the return");
        WholeRounds(table, enemy, rolls, back + 1, 3);
        // The fight ends, the next one is an ordinary one.
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.LeaveCombat();
        enemy.Descriptor.State.IsIgnoredByCombat.Retain();
        table.Frames(5);
        table.Check(!Kingmaker.Game.Instance.Player.IsInCombat && !Fight.Initialized, "the fight ends");
        var from = table.Mount.Position;
        table.Walk(-6, 0);
        table.Seconds(3);
        table.Check((table.Mount.Position - from).magnitude > 3 && table.Riding, "the pair rides away");
    }

    [Scenario("On foot the same return costs nobody a turn, and native gives the returned one a turn in the same round", "rider", "mount")]
    static void OnFoot(string kind)
    {
        var table = Restart.Prepare();
        table.GetOff(); table.Frames(2);
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Restart.Rolls rolls; Restart.Meet(table, enemy, out rolls);
        table.Fight(table.Rider, table.Mount, enemy);
        var who = kind == "mount" ? table.Mount : table.Rider;
        if (who == table.Mount) table.TurnOf(table.Mount);
        Leaves(table, who); Returns(table, who);
        Rounds(table, 2);
        table.Check(In(1, Restart.prepares).Count(name => name == who.UniqueId) == 2, "native prepares the returned one again in the same round: " + All(Restart.prepares));
        var turns = Rounds(table, 4, turn => { if (turn.Unit == table.Rider) Strike(table, enemy, rolls, turn); });
        foreach (var round in new[] { 2, 3 }) table.Check(In(round, turns).OrderBy(name => name).SequenceEqual(new[] { "Enemy", "Mount", "Rider" }), "each acts once: " + All(turns));
        table.Check(Restart.Prepared == 0, "nothing is shared on foot");
    }

    [Scenario("One of the two never comes back: the other acts alone and nothing is shared", "rider", "mount")]
    static void NeverComesBack(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var table = Begin(false, out enemy, out rolls);
        var who = kind == "mount" ? table.Mount : table.Rider;
        var other = kind == "mount" ? table.Rider : table.Mount;
        Leaves(table, who);
        Rounds(table, 2);
        var turns = Rounds(table, 6);
        for (var round = 2; round < 6; round++) table.Check(In(round, turns).OrderBy(name => name).SequenceEqual(new[] { "Enemy", other.UniqueId }.OrderBy(name => name)), "round " + round + ": " + All(In(round, turns)));
        table.Check(Restart.Prepared == 1, "no shared turn");
    }

    [Scenario("The rider gets off while one is away, or before the next round: each has their own turn", "while away", "after the return")]
    static void NoPairAnyMore(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var table = Begin(false, out enemy, out rolls);
        Leaves(table, table.Mount);
        if (kind == "while away") table.GetOff();
        Returns(table, table.Mount);
        if (kind != "while away") table.GetOff();
        table.Frames(2);
        Rounds(table, 2);
        var turns = Rounds(table, 5);
        for (var round = 2; round < 5; round++) table.Check(In(round, turns).OrderBy(name => name).SequenceEqual(new[] { "Enemy", "Mount", "Rider" }), "round " + round + ": " + All(In(round, turns)));
        table.Check(Restart.Prepared == 1, "no shared turn");
    }

    [Scenario("Leaving and coming back again and again, with the entry told twice: never more than one shared turn a round, and no turn before old costs run out", "rider", "mount", "both by turns")]
    static void AgainAndAgain(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var table = Begin(false, out enemy, out rolls);
        for (var time = 0; time < 4; time++)
        {
            var who = kind == "mount" || kind != "rider" && time % 2 == 1 ? table.Mount : table.Rider;
            who.LeaveCombat(); table.Frames(2);
            who.JoinCombat(); who.JoinCombat();
            Fight.HandleUnitJoinCombat(who);
            table.Frames(2);
            var shared = Restart.Prepared;
            Rounds(table, Fight.RoundNumber + 1);
            table.Check(Restart.Prepared == shared, "no shared turn in the round of the return");
            // Into the shared turn of the next round, which the next departure cuts short.
            table.TurnOf(table.Rider);
            table.Check(Restart.Prepared == shared + 1, "one shared turn in the next");
        }
        Rounds(table, Fight.RoundNumber + 1);
        table.Check(Fight.SortedUnits.Count() == 3, "nobody is in the order twice");
        // The last departure was followed by a whole shared round.
        WholeRounds(table, enemy, rolls, Fight.RoundNumber, 2);
    }

    [Scenario("Two pairs: one loses its shared turn and gets it back, the other keeps its one turn in every round")]
    static void SecondPairUntouched()
    {
        var table = Restart.Prepare();
        var second = table.Companion("Second", 0, 6);
        var horse = table.World.Animal("SecondMount", 1, 6, Table.Mounts["Mammoth"][0], Table.Mounts["Mammoth"].Skip(1).ToArray());
        table.World.Join(horse);
        table.World.Mount(second, horse);
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Restart.Rolls rolls; Restart.Meet(table, enemy, out rolls, second, horse);
        table.Fight(table.Rider, table.Mount, second, horse, enemy);
        Leaves(table, table.Rider); Returns(table, table.Rider);
        var turns = Rounds(table, 2);
        table.Check(turns.Count(turn => turn == "1:Second") == 1 && !turns.Contains("1:SecondMount"), "the other pair has its turn in this round: " + All(turns));
        Restart.early.Clear();
        turns = Rounds(table, 5, turn => { if (turn.Unit == table.Rider) Strike(table, enemy, rolls, turn); });
        for (var round = 2; round < 5; round++)
        {
            table.Check(In(round, turns).OrderBy(name => name).SequenceEqual(new[] { "Enemy", "Rider", "Second" }), "round " + round + ": one turn each: " + All(In(round, turns)));
            table.Check(In(round, Restart.prepares).OrderBy(name => name).SequenceEqual(new[] { "Enemy", "Mount", "Rider", "Second", "SecondMount" }), "round " + round + ": everybody is prepared once");
        }
        table.Check(Restart.early.Count == 0, "nobody is prepared before their costs have run out: " + All(Restart.early));
    }

    [Scenario("An old charge is still being cleaned up when the next round begins: nobody is bound in the middle of that round, the pair shares the one after it", "rider", "mount")]
    static void BusyAtTheRound(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var table = Begin(false, out enemy, out rolls);
        var who = kind == "mount" ? table.Mount : table.Rider;
        Leaves(table, who); Returns(table, who);
        var release = Restart.UnfinishedCharge(table, enemy);
        Rounds(table, 2);
        // It ends in the first turn of the round, before the other candidates are asked for.
        var turns = Rounds(table, 3, turn => { if (release != null) { release(); release = null; table.Frames(3); } });
        ErrorLog.Errors.RemoveAll(line => line.Contains("Mounted charge cleanup remains owned") || line.Contains("Mounted owner boundary did not settle"));
        Runner.Trace("turns " + All(turns) + "; prepares " + All(Restart.prepares));
        table.Check(In(2, turns).OrderBy(name => name).SequenceEqual(new[] { "Enemy", "Mount", "Rider" }), "round 2: each has one turn of their own: " + All(turns));
        table.Check(Restart.Prepared == 1, "no shared turn in round 2");
        WholeRounds(table, enemy, rolls, 3, 2);
    }

    [Scenario("The return falls into real time: once turns are on again the pair shares them after a whole round", "rider", "mount")]
    static void TurnsSwitched(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var table = Begin(false, out enemy, out rolls);
        var who = kind == "mount" ? table.Mount : table.Rider;
        var setting = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
        var camera = Kingmaker.Game.Instance.CameraController;
        foreach (var on in new[] { false, true })
        {
            if (!on) { who.LeaveCombat(); table.Frames(3); }
            setting.CurrentValue = on;
            EventBus.RaiseEvent<ITurnBasedModeEnabledHandler>(handler => handler.HandleTurnBasedModeStateChanged(on));
            Kingmaker.Game.Instance.IsPaused = false; Kingmaker.Game.Instance.Set("CameraController", camera);
            if (!on) { who.JoinCombat(); table.Seconds(1); }
        }
        table.Check(Fight.Initialized && table.Rider.IsInCombat && table.Mount.IsInCombat, "turns are on again and both are in the fight");
        var shared = Restart.Prepared;
        Rounds(table, 2);
        table.Check(Restart.Prepared == shared, "no shared turn in the first round");
        WholeRounds(table, enemy, rolls, 2, 2);
    }
}
