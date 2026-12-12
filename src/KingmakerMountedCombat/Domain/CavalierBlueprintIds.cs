using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace KingmakerMountedCombat.Domain
{
    internal sealed class CavalierBlueprintId
    {
        internal readonly string Key;
        internal readonly string Guid;
        // Active: registered by this build. Reserved: an identity held for a later Cavalier sprint; never registered, never
        // offered, but checked at registration so another mod's blueprint cannot occupy it unnoticed.
        internal readonly bool Active;

        internal CavalierBlueprintId(string key, string guid, bool active) { Key = key; Guid = guid; Active = active; }
    }

    // Stable, namespaced Cavalier identities (charter safety rule 3). Each GUID is MD5("KMC.Cavalier/" + key) in lowercase
    // hexadecimal, written out here so a save reference never depends on a computation at load; the component tests recompute
    // every entry. An identity is never reused for another meaning, and a retired one stays listed.
    internal static class CavalierBlueprintIds
    {
        internal const string Namespace = "KMC.Cavalier/";

        internal static readonly CavalierBlueprintId[] All =
        {
            new CavalierBlueprintId("Class", "a6e90935699aeabbd4a3f3b15fe9f5f0", true),
            new CavalierBlueprintId("Progression", "61b188a84459c0b2da215abe64d116bf", true),
            new CavalierBlueprintId("Proficiencies", "d5c8e0ca898382ba8f1015019d2bec25", true),
            new CavalierBlueprintId("OrderSelection", "e693019104b2ceeed95524e6c57757be", true),
            new CavalierBlueprintId("Order.Sword", "1584aaa4ad32ff2b3f86e5513b84759a", true),
            new CavalierBlueprintId("Order.Lion", "9f37dea49684ec447b506bb8cff9749b", true),
            new CavalierBlueprintId("Order.Cockatrice", "b602f53801ed3a90ffb2ddae663cc182", true),
            new CavalierBlueprintId("Order.Shroud", "d1f59166a242ab7c9145040bf5e32593", true),
            new CavalierBlueprintId("Order.Paw", "0d0cbac4f09f70ecf4c9a4d8ba2dec59", true),
            new CavalierBlueprintId("Order.Flame", "b121ac0331893ac7902ecac5c3be1855", true),
            new CavalierBlueprintId("Bond.PawSelection", "89cf56b0a158b32424dbc8fcf6f23a66", true),
            new CavalierBlueprintId("Bond.Continue", "f2aaea75daf1bcd68c69f976f08dd83c", true),
            new CavalierBlueprintId("Bond.ContinueDog", "de66ab8ed7f6dfeb170258c51682ffc6", true),
            new CavalierBlueprintId("Bond.Progression", "a1762daa510ac89e28120399e864437e", true),
            new CavalierBlueprintId("Bond.Selection", "ae01aac3ed65d90e7acc46b66356e0cd", true),
            new CavalierBlueprintId("Bond.Horse", "b9cfcda10883b8e6a33f85f7ba829127", true),
            new CavalierBlueprintId("Bond.RidingDog", "ddc68d9a8dd9645929f41037a8efdb9d", true),
            new CavalierBlueprintId("Bond.Rank", "329c4844342f1a1ed26d88f4fd182f83", false),
            new CavalierBlueprintId("Archetype.Gendarme", "25d03c8015ffc2c5485ec5a7251a176b", false),
            new CavalierBlueprintId("Challenge.Feature", "9fbfdc4497a6bfc289c20381bf90dd31", false),
            new CavalierBlueprintId("Challenge.Ability", "baafaf605cf7ae6d09d4f054690406c5", false),
            new CavalierBlueprintId("Challenge.Resource", "41793a4d36279bbceeca0b2d0a3eaa6f", false),
            new CavalierBlueprintId("Challenge.Buff", "70ed298ac35cf7ea1aab9a0f9a3d4816", false),
            new CavalierBlueprintId("DemandingChallenge.Feature", "e2d5ffdead5440a4c336329a919c7b4a", false),
            new CavalierBlueprintId("Charge.Feature", "41015fdb0353c510c32210b0f3c52db9", false),
            new CavalierBlueprintId("MightyCharge.Feature", "1a31d2964be543e72f1e1afc22b660d5", false),
            new CavalierBlueprintId("SupremeCharge.Feature", "b335539a1d8c907e2f693e48f661438f", false),
            new CavalierBlueprintId("TransfixingCharge.Feature", "0d0447d19513af2ca79f55ff10de47ad", false),
            new CavalierBlueprintId("Tactician.Feature", "7f5fd6c77bd7ac53d3446e43acb9f243", false),
            new CavalierBlueprintId("Tactician.Selection", "0067e86b72d5971a30deeedbd6229b4e", false),
            new CavalierBlueprintId("Tactician.Ability", "f7b00160924a01a3b4abe63e91a3b2d4", false),
            new CavalierBlueprintId("Tactician.Resource", "6fcc16a6de4db5a16f804dfad3dcc7d8", false),
            new CavalierBlueprintId("GreaterTactician.Feature", "48804e1161d162aad86bbb0b7376f18a", false),
            new CavalierBlueprintId("MasterTactician.Feature", "5eb1206de0e08ed810991adad2d1a643", false),
            new CavalierBlueprintId("Banner.Feature", "82ec3bf6e72da71abfa70102960897d2", false),
            new CavalierBlueprintId("GreaterBanner.Feature", "a4e08bb14a2b564bca84ed7c7a50633a", false),
            new CavalierBlueprintId("Gendarme.CombatSelection", "af40636dca86e435b03900a3c4d4b67c", false),
            new CavalierBlueprintId("Order.BonusMountedFeatSelection", "40763b49f5f96a76c8f9a632d0836614", false),
            new CavalierBlueprintId("Order.Sword.Ability2", "b0a50be9f9dc1b1a3e470aa59831ae6e", false),
            new CavalierBlueprintId("Order.Sword.Ability8", "736c725e71be0b2aa099faf413b5fc9c", false),
            new CavalierBlueprintId("Order.Sword.Ability15", "f1b8184729c12eeffdcb4ea8a8e7fc29", false),
            new CavalierBlueprintId("Order.Lion.Ability2", "acb20fd12777aa3bb3d4d17d8c072543", false),
            new CavalierBlueprintId("Order.Lion.Ability8", "78c65282b1e4d82524b74e774013cea4", false),
            new CavalierBlueprintId("Order.Lion.Ability15", "c864179ab306ae3b1de7e0bcfff53314", false),
            new CavalierBlueprintId("Order.Cockatrice.Ability2", "3294529209dfa09e984a607320b8e1aa", false),
            new CavalierBlueprintId("Order.Cockatrice.Ability8", "28a0777fed439787a1e183520527b989", false),
            new CavalierBlueprintId("Order.Cockatrice.Ability15", "4ed157d25bc7beaed76182b428a7c0a5", false),
            new CavalierBlueprintId("Order.Shroud.Ability2", "5dd8a05fd9f7c2c303e2edc788cdf4dd", false),
            new CavalierBlueprintId("Order.Shroud.Ability8", "30912a48ca1fa5a1ac3ef9082aefa9ef", false),
            new CavalierBlueprintId("Order.Shroud.Ability15", "5ace04589c7192253bc01d0e299d5fce", false),
            new CavalierBlueprintId("Order.Paw.Ability2", "c6d94fe98dff6025d151debee6554fab", false),
            new CavalierBlueprintId("Order.Paw.Ability8", "3f29fea15d5a527b63cbd87a42684640", false),
            new CavalierBlueprintId("Order.Paw.Ability15", "42901bb26c72807df861d58dfb9266dd", false),
            new CavalierBlueprintId("Order.Flame.Ability2", "dbbdfbbe0b416a61779dc668c1c4ea7e", false),
            new CavalierBlueprintId("Order.Flame.Ability8", "1a82331c88fbc9d6ebfaf5c8061e11b1", false),
            new CavalierBlueprintId("Order.Flame.Ability15", "30bd32ad82dfef5eaa265ff1d42c3644", false),
        };

        internal static string Guid(string key)
        {
            var entry = All.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));
            if (entry == null) throw new KeyNotFoundException("No Cavalier identity is allocated for " + key + ".");
            return entry.Guid;
        }

        internal static string OrderKey(CavalierOrder order) => "Order." + order;

        internal static string Derive(string key)
        {
            using (var md5 = MD5.Create())
            {
                var hash = md5.ComputeHash(Encoding.UTF8.GetBytes(Namespace + key));
                var text = new StringBuilder(32);
                foreach (var value in hash) text.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }

        internal static IEnumerable<CavalierBlueprintId> Active => All.Where(item => item.Active);
        internal static IEnumerable<CavalierBlueprintId> Reserved => All.Where(item => !item.Active);
    }
}
