using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // What one implemented order adds to its own progression: the level 1 Challenge modifier and everything granted at 2, 8 and 15.
    internal sealed class CavalierOrderContent
    {
        internal readonly BlueprintFeature Challenge;
        internal readonly BlueprintFeatureBase[] Level2, Level8, Level15;

        internal CavalierOrderContent(BlueprintFeature challenge, BlueprintFeatureBase[] level2, BlueprintFeatureBase[] level8, BlueprintFeatureBase[] level15)
        {
            Challenge = challenge; Level2 = level2; Level8 = level8; Level15 = level15;
        }

        internal IReadOnlyList<BlueprintFeatureBase> At(int level)
        {
            switch (level)
            {
                case CavalierProgressionTable.OrderSelectionLevel: return new BlueprintFeatureBase[] { Challenge };
                case 2: return Level2;
                case 8: return Level8;
                case 15: return Level15;
                default: return new BlueprintFeatureBase[0];
            }
        }
    }

    // One implemented order: its text, its builder (which registers what it creates in graph.Registered) and its own contract.
    internal sealed class CavalierOrderModule
    {
        internal readonly CavalierOrder Order;
        internal readonly IReadOnlyDictionary<string, string> EnglishText;
        internal readonly Func<CavalierClassGraph, IDictionary<string, BlueprintScriptableObject>, CavalierBlueprintHost, CavalierOrderContent> Build;
        internal readonly Func<CavalierClassGraph, CavalierOrderContent, bool> Shape;

        internal CavalierOrderModule(CavalierOrder order, IReadOnlyDictionary<string, string> englishText,
            Func<CavalierClassGraph, IDictionary<string, BlueprintScriptableObject>, CavalierBlueprintHost, CavalierOrderContent> build, Func<CavalierClassGraph, CavalierOrderContent, bool> shape)
        {
            Order = order; EnglishText = englishText; Build = build; Shape = shape;
        }
    }

    // Cavalier Sprints 05 to 07: each order in its own file, bound into its own progression on both class paths. An order without a
    // module keeps only its level 1 mount choice.
    internal static class CavalierOrderBlueprints
    {
        internal static readonly CavalierOrderModule[] Modules =
        {
            new CavalierOrderModule(CavalierOrder.Sword, CavalierSwordBlueprints.EnglishText, CavalierSwordBlueprints.Build, CavalierSwordBlueprints.Shape),
            new CavalierOrderModule(CavalierOrder.Lion, CavalierLionBlueprints.EnglishText, CavalierLionBlueprints.Build, CavalierLionBlueprints.Shape),
            new CavalierOrderModule(CavalierOrder.Cockatrice, CavalierCockatriceBlueprints.EnglishText, CavalierCockatriceBlueprints.Build, CavalierCockatriceBlueprints.Shape),
            new CavalierOrderModule(CavalierOrder.Shroud, CavalierShroudBlueprints.EnglishText, CavalierShroudBlueprints.Build, CavalierShroudBlueprints.Shape),
            new CavalierOrderModule(CavalierOrder.Paw, CavalierPawBlueprints.EnglishText, CavalierPawBlueprints.Build, CavalierPawBlueprints.Shape),
            new CavalierOrderModule(CavalierOrder.Flame, CavalierFlameBlueprints.EnglishText, CavalierFlameBlueprints.Build, CavalierFlameBlueprints.Shape),
        };

        internal static IEnumerable<KeyValuePair<string, string>> EnglishText => Modules.SelectMany(module => module.EnglishText).Concat(CavalierOrderBonusFeat.EnglishText);

        // After the bond: the order's first entry already holds its mount choice, which stays first.
        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            foreach (var module in Modules)
            {
                var content = module.Build(graph, byId, host);
                graph.OrderContents.Add(module.Order, content);
                var progression = graph.Orders[module.Order];
                CavalierClassBlueprints.SetIcon(progression, OwnIcon(graph, host, module.Order) ?? content.Challenge.Icon);
                progression.LevelEntries[0].Features.AddRange(content.At(CavalierProgressionTable.OrderSelectionLevel));
                progression.LevelEntries = progression.LevelEntries.Concat(CavalierProgressionTable.OrderAbilityLevels.Select(level =>
                    new LevelEntry { Level = level, Features = content.At(level).ToList() })).ToArray();
            }
        }

        internal static string IconResource(CavalierOrder order) => "KingmakerMountedCombat.Assets.CavalierOrder" + order + ".png";

        // The order's own picture, or null: a picture that is missing or cannot be read is reported, and the order then shows the icon its
        // Challenge borrows. It never stops the class.
        private static UnityEngine.Sprite OwnIcon(CavalierClassGraph graph, CavalierBlueprintHost host, CavalierOrder order)
        {
            if (host.OwnPicture == null) return null;
            string problem;
            try
            {
                var icon = host.OwnPicture(IconResource(order));
                if (!ReferenceEquals(icon, null)) return icon;
                problem = "nothing was read";
            }
            catch (Exception exception) { problem = exception.GetType().Name + ": " + exception.Message; }
            graph.Warnings.Add("the Order of the " + order + " shows the icon of its Challenge, not its own picture (" + problem + ")");
            return null;
        }

        // The orders without a module, or null: the class is never offered in ordinary play with one of them.
        internal static string Unfinished()
        {
            var missing = CavalierProgressionTable.Orders.Except(Modules.Select(module => module.Order)).ToArray();
            return missing.Length == 0 ? null : "no abilities yet for Order of the " + string.Join(", ", missing);
        }

        internal static void Validate(CavalierClassGraph graph, List<string> problems)
        {
            foreach (var order in CavalierProgressionTable.Orders)
            {
                var entries = graph.Orders[order].LevelEntries;
                var module = Modules.SingleOrDefault(item => item.Order == order);
                if (module == null)
                {
                    if (entries.Length != 1 || entries[0].Features.Count != 1 || graph.OrderContents.ContainsKey(order)) problems.Add(order + " grants nothing beyond its mount choice");
                    continue;
                }
                if (!graph.OrderContents.TryGetValue(order, out var content) || ReferenceEquals(content.Challenge, null)) { problems.Add(order + " content"); continue; }
                var levels = new[] { CavalierProgressionTable.OrderSelectionLevel }.Concat(CavalierProgressionTable.OrderAbilityLevels).ToArray();
                if (!entries.Select(entry => entry.Level).SequenceEqual(levels) ||
                    entries.Any(entry => !entry.Features.Skip(entry.Level == CavalierProgressionTable.OrderSelectionLevel ? 1 : 0).SequenceEqual(content.At(entry.Level))) ||
                    levels.Any(level => content.At(level).Count == 0 || content.At(level).Any(feature => ReferenceEquals(feature, null))))
                    problems.Add(order + " grants its Challenge modifier at 1 and its abilities at 2, 8 and 15");
                if (!module.Shape(graph, content)) problems.Add(order + " abilities");
            }
        }
    }
}
