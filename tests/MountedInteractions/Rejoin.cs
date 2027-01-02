using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using TurnBased.Controllers;

// What native did with everybody's turns since the fight began, in its order: every call, none left out or joined with another.
static class Chronicle
{
    internal sealed class Entry
    {
        public int Round; public string What, Unit; public object Turn;
        // What the unit owed when it happened.
        public float Owed;
        public override string ToString() => Round + ":" + Unit + " " + What;
    }
    internal static readonly List<Entry> Record = new List<Entry>();

    internal static void Add(string what, UnitEntityData unit, object turn)
    {
        var owed = unit.CombatState.Cooldown;
        Record.Add(new Entry { Round = Restart.Fight.RoundNumber, What = what, Unit = unit.UniqueId, Turn = turn, Owed = Math.Max(owed.StandardAction, Math.Max(owed.MoveAction, owed.SwiftAction)) });
    }

    internal static string Tell(IEnumerable<Entry> record) => string.Join(", ", record.Select(entry => entry.ToString()).ToArray());

    // The first thing wrong with a whole fight, or null. Who left and came back may have a second turn in that round ("2:Rider"): native gives it on foot too.
    internal static string Wrong(IList<Entry> record, params string[] again)
    {
        foreach (var one in record.Where(entry => entry.What == "prepared" && entry.Owed > 0.01f)) return one + " while it owed " + one.Owed;
        foreach (var turn in record.Where(entry => entry.What == "prepared" || entry.What == "ends").GroupBy(entry => entry.Turn))
        {
            if (turn.First().What != "prepared") return turn.First() + " before it was prepared";
            foreach (var what in new[] { "prepared", "ends" })
                if (turn.Count(entry => entry.What == what) > 1) return turn.First() + ": one turn " + what + " " + turn.Count(entry => entry.What == what) + " times";
        }
        foreach (var unit in record.GroupBy(entry => entry.Round + ":" + entry.Unit))
            foreach (var what in new[] { "begins", "prepared", "strikes", "pays" })
                if (unit.Count(entry => entry.What == what) > (again.Contains(unit.Key) ? 2 : 1)) return unit.Key + " " + what + " " + unit.Count(entry => entry.What == what) + " times";
        // Whoever is prepared again has ended, or left the fight, before.
        foreach (var unit in record.GroupBy(entry => entry.Unit))
        {
            object open = null;
            foreach (var entry in unit)
            {
                if (entry.What == "prepared" && open != null) return entry + " while its last turn has not ended";
                if (entry.What == "strikes" && open == null) return entry + " outside its turn";
                if (entry.What == "prepared") open = entry.Turn;
                if (entry.What == "leaves" || entry.What == "ends" && ReferenceEquals(entry.Turn, open)) open = null;
            }
        }
        return null;
    }

    // What everybody did in this round: once each, whatever the order.
    internal static string In(int round, string what) => string.Join(" ", Record.Where(entry => entry.Round == round && entry.What == what).Select(entry => entry.Unit).OrderBy(unit => unit).ToArray());

    internal static void Check(Table table, params string[] again)
    {
        var wrong = Wrong(Record, again);
        table.Check(wrong == null, "nobody acts, is prepared, ends or pays too often: " + wrong + " in " + Tell(Record));
        Runner.Show(Tell(Record));
    }
}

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
    static void Leaves(Table table, UnitEntityData who) { who.Descriptor.State.IsIgnoredByCombat.Retain(); Chronicle.Add("leaves", who, null); who.LeaveCombat(); table.Frames(3); }
    static void Returns(Table table, UnitEntityData who)
    {
        table.Check(!who.IsInCombat, who.UniqueId + " was away until now");
        Chronicle.Add("returns", who, null); who.Descriptor.State.IsIgnoredByCombat.Release(); who.JoinCombat(); table.Frames(2);
    }

    // The rider's one ordinary blow, in the rider's own turn, watched until nobody of the pair does anything any more. A mount with a weapon of its own follows on the same order.
    static void Strike(Table table, UnitEntityData enemy, Restart.Rolls rolls, TurnController turn, Action afterTheClick = null)
    {
        table.Frames(3);
        table.Check(Table.Standard(table.Rider) == 0 && Table.Standard(table.Mount) == 0 || !table.Riding, "both can act at the start of the shared turn");
        table.Check(!Table.Orders(table.Rider).Any() && !Table.Orders(table.Mount).Any(), "no order is there that nobody gave in this turn: " + table.State());
        var pair = new[] { table.Rider, table.Mount };
        var struck = pair.Select(unit => rolls.Of(unit, enemy)).ToArray(); var owed = pair.Select(Table.Standard).ToArray(); var first = struck[0];
        var before = struck.ToArray(); var debits = Restart.debits.Count; Restart.misbilled.Clear();
        var swift = pair.Select(unit => unit.CombatState.Cooldown.SwiftAction).ToArray(); var move = pair.Select(unit => unit.CombatState.Cooldown.MoveAction).ToArray();
        // The fight's clock stands still in a player's turn, and the game charges a walk by the length of its steps.
        var walked = pair.Select(unit => 0.0).ToArray(); var stood = pair.Select(unit => unit.Position).ToArray(); var watch = table.Watch;
        table.Watch = () =>
        {
            watch?.Invoke();
            for (var index = 0; index < pair.Length; index++) { if ((pair[index].Position - stood[index]).magnitude > 0.001f) walked[index] += GameWorld.FrameSeconds; stood[index] = pair[index].Position; }
        };
        table.Attack(enemy);
        if (afterTheClick != null)
        {
            table.Until(() => Table.Orders(table.Rider).Any(), 2, "the new order is accepted");
            table.Check(rolls.Of(table.Rider, enemy) == first, "and not carried out yet");
            // Everybody in the fight, the old target too.
            var everybody = Fight.SortedUnits.ToArray();
            Func<string> owes = () => string.Join(" ", everybody.Select(unit => unit.CombatState.Cooldown).SelectMany(cost => new[] { cost.StandardAction, cost.MoveAction, cost.SwiftAction }).Select(cost => cost.ToString("R")).ToArray());
            var costs = owes(); var charged = Restart.debits.Count; afterTheClick();
            table.Check(owes() == costs && Restart.debits.Count == charged, "what comes late costs nobody anything: " + costs + ", then " + owes() + "; commands charged for " + (Restart.debits.Count - charged));
        }
        var idle = 0;
        for (var frame = 0; frame < 900 && idle < 60 && ReferenceEquals(Fight.CurrentTurn, turn); frame++)
        {
            table.Frames(1);
            for (var index = 0; index < pair.Length; index++)
            {
                for (var now = rolls.Of(pair[index], enemy); struck[index] < now; struck[index]++) Chronicle.Add("strikes", pair[index], turn);
                var owes = Table.Standard(pair[index]);
                if (owes > owed[index] + 0.01f)
                {
                    Chronicle.Add("pays", pair[index], turn);
                    table.Check(Math.Abs(owes - 6) < 0.01f, pair[index].UniqueId + " pays one standard action: " + owes);
                }
                owed[index] = owes;
            }
            idle = struck[0] > first && pair.All(unit => unit.Commands.Empty) ? idle + 1 : 0;
        }
        table.Watch = watch;
        table.Check(ReferenceEquals(Fight.CurrentTurn, turn), "the turn waits for its player");
        table.Check(idle >= 60 && turn.CanEndTurnAndNoActing(), "both have carried out their orders, and the player may end the turn: " + table.State());
        // The whole price of this turn, before its end covers it: one Standard order for each blow, steps towards the enemy, and nothing else.
        var paid = Restart.debits.Skip(debits).Where(order => order.Type != Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Move).ToArray();
        var said = string.Join(", ", Restart.debits.Skip(debits).Select(order => order.Executor.UniqueId + " " + order.GetType().Name + " " + order.Type).ToArray());
        table.Check(Restart.misbilled.Count == 0, "nobody pays for the order of another: " + string.Join(", ", Restart.misbilled.ToArray()));
        for (var index = 0; index < pair.Length; index++)
        {
            var cost = pair[index].CombatState.Cooldown;
            table.Check(paid.Count(order => order.Executor == pair[index] && order.Type == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard) == struck[index] - before[index],
                pair[index].UniqueId + " is charged for each blow once: " + said);
            // The game charges a walk by its time, a whole Move if an attack ends it, and one Move more for a full attack. From the saddle only the animal walks.
            // On foot the partner may still owe for its own earlier turn: what it owed before does not count.
            var walk = cost.MoveAction - move[index] - 3 * Restart.debits.Skip(debits).Count(order => order.Executor == pair[index] && Restart.whole.Contains(order));
            var walks = index == 0 && table.Riding ? 0 : walked[index];
            table.Check(walks < 0.001 ? Math.Abs(walk) < 0.01 : Math.Abs(walk - walks) < 0.11 || walks < 3 && Math.Abs(walk - 3) < 0.01, pair[index].UniqueId + " pays Move for its own steps only: " + walk + " for " + walked[index] + " s of walking, riding " + table.Riding + "; " + said);
            table.Check(cost.SwiftAction <= swift[index] && cost.MoveAction <= move[index] + 3.01f, pair[index].UniqueId + " pays no Swift and at most one Move: " +
                move[index] + "/" + swift[index] + ", then " + cost.MoveAction + "/" + cost.SwiftAction);
        }
        table.Check(paid.Length == struck.Sum() - before.Sum(), "and nobody is charged for anything else: " + said);
        // And nothing of it is given back while the turn still waits for its player.
        for (var index = 0; index < pair.Length; index++)
            table.Check(struck[index] == before[index] || Math.Abs(Table.Standard(pair[index]) - 6) < 0.01f, pair[index].UniqueId + " still owes for the blow when the turn is ended: " + Table.Standard(pair[index]));
        table.Check(struck[0] == first + 1, "round " + Fight.RoundNumber + ": the rider's own blow falls once: " + (struck[0] - first));
        table.Check(Math.Abs(Table.Standard(table.Rider) - 6) < 0.01f, "and costs one standard action: " + Table.Standard(table.Rider));
    }

    static string All(IEnumerable<string> lines) => string.Join(",", lines.ToArray());
    static List<string> In(int round, IEnumerable<string> turns) => turns.Where(turn => turn.StartsWith(round + ":")).Select(turn => turn.Substring(turn.IndexOf(':') + 1)).ToList();

    // From this round on everything is as in any fight of a pair: one shared turn, each prepared and ended once with nothing owed, one blow paid once.
    // others: more enemies, who only pass. late: what happens right after the first round's click.
    internal static void WholeRounds(Table table, UnitEntityData enemy, Restart.Rolls rolls, int from, int count, string[] others = null, Action late = null)
    {
        var before = Restart.Prepared; Func<string[], string> all = names => string.Join(" ", names.Concat(new[] { "Enemy" }).Concat(others ?? new string[0]).OrderBy(name => name).ToArray());
        table.Check(Fight.RoundNumber == from, "round " + from + " begins");
        Rounds(table, from + count, turn => { if (turn.Unit == table.Rider) Strike(table, enemy, rolls, turn, Fight.RoundNumber == from ? late : null); });
        Runner.Trace(Chronicle.Tell(Chronicle.Record));
        for (var round = from; round < from + count; round++)
        {
            table.Check(Chronicle.In(round, "begins") == all(new[] { "Rider" }), "round " + round + ": the pair has one turn, the enemy one: " + Chronicle.In(round, "begins"));
            foreach (var what in new[] { "prepared", "ends" })
                table.Check(Chronicle.In(round, what) == all(new[] { "Mount", "Rider" }), "round " + round + ": everybody " + what + " once: " + Chronicle.In(round, what));
            table.Check(Chronicle.In(round, "strikes").EndsWith("Rider") && Chronicle.In(round, "strikes") == Chronicle.In(round, "pays"), "round " + round + ": whoever strikes pays once: " + Chronicle.In(round, "strikes") + "/" + Chronicle.In(round, "pays"));
        }
        table.Check(Restart.Prepared == before + count, "one shared turn a round");
        // A scene's own notice says that input stays refused while it runs; that is no refused order.
        var refusals = Restart.Lines("refused").Where(line => !line.Contains("Mounted attachment preserved through native Cutscene")).ToArray();
        table.Check(refusals.Length == 0, "no order was refused: " + string.Join(" | ", refusals));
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

    static Table EnemyFirst(bool mountFirst, out UnitEntityData enemy, out Restart.Rolls rolls)
    {
        var table = Restart.Prepare();
        enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Restart.Meet(table, enemy, out rolls);
        if (mountFirst) table.World.Fight(enemy, table.Mount, table.Rider); else table.World.Fight(enemy, table.Rider, table.Mount);
        table.TurnOf(enemy);
        table.Check(Restart.Prepared == 0 && Fight.RoundNumber == 1, "the enemy acts first, the pair has not had its turn");
        return table;
    }

    [Scenario("One of the two leaves and comes back before either has had a turn in this round: the pair shares its turn in this very round",
        "rider", "mount", "rider, mount acts first", "mount, mount acts first", "rider, two rounds later", "mount, two rounds later", "never left")]
    static void BeforeTheirTurn(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var table = EnemyFirst(kind.Contains("acts first"), out enemy, out rolls);
        if (kind != "never left")
        {
            var who = kind.StartsWith("mount") ? table.Mount : table.Rider;
            Leaves(table, who);
            if (kind.Contains("later")) { Rounds(table, 3); table.TurnOf(enemy); }
            Returns(table, who);
        }
        table.Frames(2);
        table.Check(Restart.Mistracked("Mount") == null, "the tracker shows everybody but the animal: " + Restart.Mistracked("Mount"));
        WholeRounds(table, enemy, rolls, kind.Contains("later") ? 3 : 1, 3);
        Chronicle.Check(table);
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
        // The one who stayed has had no second turn, in no round. Only who left and came back in one round has, as on foot.
        Chronicle.Check(table, back + ":" + who.UniqueId);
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
        table.Check(Chronicle.In(1, "prepared") == (who == table.Mount ? "Enemy Mount Mount Rider" : "Enemy Mount Rider Rider"), "native prepares the returned one again in the same round, and nobody else: " + Chronicle.In(1, "prepared"));
        var turns = Rounds(table, 4, turn => { if (turn.Unit == table.Rider) Strike(table, enemy, rolls, turn); });
        foreach (var round in new[] { 2, 3 }) table.Check(In(round, turns).OrderBy(name => name).SequenceEqual(new[] { "Enemy", "Mount", "Rider" }), "each acts once: " + All(turns));
        table.Check(Restart.Prepared == 0, "nothing is shared on foot");
        Chronicle.Check(table, "1:" + who.UniqueId);
    }

    [Scenario("One of the two never comes back: the other acts alone and nothing is shared", "rider", "mount", "rider, before their turn", "mount, before their turn")]
    static void NeverComesBack(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var early = kind.EndsWith("before their turn");
        var table = early ? EnemyFirst(false, out enemy, out rolls) : Begin(false, out enemy, out rolls);
        var who = kind.StartsWith("mount") ? table.Mount : table.Rider;
        var other = who == table.Mount ? table.Rider : table.Mount;
        Leaves(table, who);
        Rounds(table, 2);
        // Who stayed keeps a turn that is still to come, and gets no second one after the shared turn.
        table.Check(Chronicle.In(1, "prepared") == (early ? string.Join(" ", new[] { "Enemy", other.UniqueId }.OrderBy(name => name).ToArray()) : "Enemy Mount Rider"), "round 1: " + Chronicle.In(1, "prepared"));
        var turns = Rounds(table, 6);
        for (var round = 2; round < 6; round++) table.Check(In(round, turns).OrderBy(name => name).SequenceEqual(new[] { "Enemy", other.UniqueId }.OrderBy(name => name)), "round " + round + ": " + All(In(round, turns)));
        table.Check(Restart.Prepared == (early ? 0 : 1), "no shared turn");
        Chronicle.Check(table);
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

    // The report of an extra turn (0.2.16-alpha.8) came from rounds in which one order went from the rider to the mount.
    [Scenario("One order goes from the rider's blow to the mount's: each strikes and pays once in the one shared turn, and the next turn is the enemy's", "never left", "rider", "mount")]
    static void OrderPassesToTheMount(string kind)
    {
        UnitEntityData enemy; Restart.Rolls rolls;
        var table = Begin(false, out enemy, out rolls);
        // A hoof: the rider's club, but natural.
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        var hoof = table.World.Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType>("a hoof's type", type => type.Set("m_AttackType", Kingmaker.RuleSystem.AttackType.Melee).Set("m_AttackRange", new Kingmaker.Utility.Feet(5)).Set("m_IsNatural", true)
            .Set("m_VisualParameters", club.Type.VisualParameters).Set("m_DamageType", club.Type.Get("m_DamageType")).Set("m_BaseDamage", club.Type.Get("m_BaseDamage")).Set("m_CriticalRollEdge", 20));
        table.Mount.Body.PrimaryHand.InsertItem(new Kingmaker.Items.ItemEntityWeapon(table.World.Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>("a hoof", made => made.Set("m_Type", hoof).Set("m_DamageType", club.Get("m_DamageType")).Set("m_VisualParameters", club.Get("m_VisualParameters")))));
        if (kind != "never left") { var who = kind == "mount" ? table.Mount : table.Rider; Leaves(table, who); Returns(table, who); }
        Rounds(table, 2);
        WholeRounds(table, enemy, rolls, 2, 3);
        for (var round = 2; round < 5; round++) table.Check(Chronicle.In(round, "strikes") == "Mount Rider", "round " + round + ": both strike: " + Chronicle.In(round, "strikes"));
        Chronicle.Check(table, "1:" + (kind == "mount" ? "Mount" : "Rider"));
    }

    [Scenario("Two pairs: one loses its shared turn and gets it back, the other keeps its one turn in every round", "rider", "mount")]
    static void SecondPairUntouched(string kind)
    {
        var table = Restart.Prepare();
        var second = table.Companion("Second", 0, 6);
        var horse = table.World.Animal("SecondMount", 1, 6, Table.Mounts["Mammoth"][0], Table.Mounts["Mammoth"].Skip(1).ToArray());
        table.World.Join(horse);
        table.World.Mount(second, horse);
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Restart.Rolls rolls; Restart.Meet(table, enemy, out rolls, second, horse);
        table.Fight(table.Rider, table.Mount, second, horse, enemy);
        var who = kind == "mount" ? table.Mount : table.Rider;
        Leaves(table, who); Returns(table, who);
        Rounds(table, 5, turn => { if (turn.Unit == table.Rider && Fight.RoundNumber > 1) Strike(table, enemy, rolls, turn); });
        for (var round = 1; round < 5; round++)
        {
            if (round > 1) table.Check(Chronicle.In(round, "begins") == "Enemy Rider Second", "round " + round + ": one turn each: " + Chronicle.In(round, "begins"));
            foreach (var what in new[] { "begins", "prepared", "ends" })
            {
                var all = Chronicle.In(round, what).Split(' ');
                if (round > 1 && what != "begins") table.Check(all.SequenceEqual(new[] { "Enemy", "Mount", "Rider", "Second", "SecondMount" }), "round " + round + ": everybody " + what + " once: " + All(all));
                table.Check(all.Count(name => name == "Second") == 1 && all.Count(name => name == "SecondMount") == (what == "begins" ? 0 : 1), "round " + round + ": the other pair " + what + " once: " + All(all));
            }
        }
        Chronicle.Check(table, "1:" + who.UniqueId);
    }

    // Not repaired here, only recorded: the known wait of one round after the size gap closes on the last tick before a fight.
    [Scenario("The size gap closes on the last tick before the fight: the rider gets off at once, the animal waits one round at most, then each has their own turn", "the rider acts first", "the mount acts first", "the enemy acts first")]
    static void SizeLostOnTheLastTick(string kind)
    {
        var table = Restart.Prepare();
        var enemy = table.World.Enemy("Enemy", 2.6f, 0);
        Restart.Rolls rolls; Restart.Meet(table, enemy, out rolls);
        table.Mount.Descriptor.State.Size = table.Rider.Descriptor.State.Size;
        if (kind == "the enemy acts first") table.World.Fight(enemy, table.Rider, table.Mount);
        else if (kind == "the mount acts first") table.World.Fight(table.Mount, table.Rider, enemy); else table.World.Fight(table.Rider, table.Mount, enemy);
        table.Frames(5);
        table.Check(!table.Riding, "the rider is off");
        Rounds(table, 4);
        for (var round = 2; round < 4; round++) table.Check(Chronicle.In(round, "prepared") == "Enemy Mount Rider", "round " + round + ": each has their own turn: " + Chronicle.In(round, "prepared"));
        table.Check(Chronicle.In(1, "prepared").Contains("Rider") && Chronicle.In(1, "prepared").Contains("Enemy"), "round 1: " + Chronicle.In(1, "prepared"));
        Chronicle.Check(table);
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
            if (!on) Leaves(table, who);
            setting.CurrentValue = on;
            EventBus.RaiseEvent<ITurnBasedModeEnabledHandler>(handler => handler.HandleTurnBasedModeStateChanged(on));
            Kingmaker.Game.Instance.IsPaused = false; Kingmaker.Game.Instance.Set("CameraController", camera);
            if (on) continue;
            table.Seconds(1);
            table.Check(!Fight.Initialized, "the fight runs in real time");
            Returns(table, who); // Which first makes sure that it was away until now.
            table.Seconds(1);
        }
        table.Check(Fight.Initialized && table.Rider.IsInCombat && table.Mount.IsInCombat, "turns are on again and both are in the fight");
        var shared = Restart.Prepared;
        Rounds(table, 2);
        table.Check(Restart.Prepared == shared, "no shared turn in the first round");
        WholeRounds(table, enemy, rolls, 2, 2);
    }

    // The checks above are only worth something if they notice a wrong fight.
    [Scenario("The checks of the turns notice every wrong one", "a second end", "a second turn of the one who stayed", "costs given back early", "a second payment", "a second blow", "a turn that never ended", "an end without a turn", "a blow outside the turn")]
    static void TheChecksNotice(string kind)
    {
        var table = Restart.Prepare();
        Func<int, string, string, object, Chronicle.Entry> one = (round, unit, what, turn) => new Chronicle.Entry { Round = round, Unit = unit, What = what, Turn = turn };
        object a = "a", b = "b", c = "c", d = "d", e = "e";
        var record = new List<Chronicle.Entry>
        {
            one(1, "Rider", "begins", null), one(1, "Rider", "prepared", a), one(1, "Mount", "prepared", b), one(1, "Rider", "strikes", a), one(1, "Rider", "pays", a), one(1, "Rider", "leaves", null),
            one(1, "Rider", "ends", a), one(1, "Mount", "ends", b), one(1, "Rider", "returns", null), one(1, "Rider", "begins", null), one(1, "Rider", "prepared", c), one(1, "Rider", "ends", c),
            one(2, "Rider", "begins", null), one(2, "Rider", "prepared", d), one(2, "Mount", "prepared", e), one(2, "Rider", "strikes", d), one(2, "Rider", "pays", d), one(2, "Rider", "ends", d), one(2, "Mount", "ends", e)
        };
        table.Check(Chronicle.Wrong(record, "1:Rider") == null, "a right fight is right: " + Chronicle.Wrong(record, "1:Rider"));
        table.Check(Chronicle.Wrong(record) != null, "the second turn of the one who came back is allowed only by name");
        switch (kind)
        {
            case "a second end": record.Add(one(2, "Mount", "ends", e)); break;
            case "a second turn of the one who stayed": record.InsertRange(12, new[] { one(1, "Mount", "begins", null), one(1, "Mount", "prepared", "x"), one(1, "Mount", "ends", "x") }); break;
            case "costs given back early": record[13].Owed = 3; break;
            case "a second payment": record.Insert(17, one(2, "Rider", "pays", d)); break;
            case "a second blow": record.Insert(17, one(2, "Rider", "strikes", d)); break;
            case "a turn that never ended": record.RemoveAt(7); break;
            case "an end without a turn": record.Add(one(2, "Mount", "ends", "x")); break;
            case "a blow outside the turn": record.Add(one(3, "Rider", "strikes", d)); break;
        }
        var wrong = Chronicle.Wrong(record, "1:Rider");
        table.Check(wrong != null, "it is noticed");
        Runner.Show(wrong);
    }
}
