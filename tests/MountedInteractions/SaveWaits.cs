using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands.Base;

// What a waiting save sees of the mounted pair, in the game's own rules.
static class SaveWaits
{
    static bool fails;
    static void Fails(string str) { if (fails && str.Contains("Mounted combat command accepted")) { fails = false; throw new System.IO.IOException("the log fails"); } }

    // As the production readiness asks it: is anything of these units still unsettled?
    static bool Holds(params UnitEntityData[] units)
    {
        var asks = System.AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType("KingmakerMountedCombat.Integration.NativeSaveEffectBoundary")).First(one => one != null).GetMethod("CommandNeedsSettlement", BindingFlags.Static | BindingFlags.NonPublic);
        return units.SelectMany(unit => unit.Commands.Raw.Concat(unit.Commands.Queue)).Any(command => (bool)asks.Invoke(null, new object[] { command }));
    }

    [Scenario("An attack order fails right after the game has taken it: it is refused, so nobody strikes and no save waits for it",
        "in real time", "in turns")]
    static void RefusedOrder(string kind)
    {
        var table = Restart.Ready(kind == "in turns", out var enemy, out var rolls);
        HarmonyInstance.Create("kmc.tests.refusedorder").Patch(typeof(UnityModManagerNet.UnityModManager.ModEntry.ModLogger).GetMethod("Log", new[] { typeof(string) }),
            new HarmonyMethod(typeof(SaveWaits).GetMethod(nameof(Fails), BindingFlags.Static | BindingFlags.NonPublic)));
        fails = true;
        table.Attack(enemy);
        table.Frames(3);
        table.Check(!fails, "the order was taken by the game before it failed");
        ErrorLog.Errors.RemoveAll(line => line.Contains("the log fails"));
        table.Seconds(4);
        table.Check(rolls.Of(table.Rider, enemy) == 0 && Table.Standard(table.Rider) == 0, "nobody strikes and nothing is paid");
        table.Check(!Table.Orders(table.Rider).Any() && !Holds(table.Rider, table.Mount), "nothing is left to do, and no save waits");
        table.Attack(enemy);
        table.Until(() => rolls.Of(table.Rider, enemy) > 0, 6, "the next order strikes");
        table.Check(Table.Standard(table.Rider) > 0, "and is paid");
    }
}
