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
        // Active: registered by this build. Reserved: an identity held for a later Cavalier sprint, or retired and never reused;
        // never registered, never offered, but checked at registration so another mod's blueprint cannot occupy it unnoticed.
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
            // The entry in another mod's favored class lists, registered only beside that mod.
            new CavalierBlueprintId("FavoredClass.Progression", "4fc48e144cf79bfdec28bf48203bf084", true),
            new CavalierBlueprintId("FavoredClass.Selection", "873dc872d763c8791703b831d51ddd02", true),
            new CavalierBlueprintId("Bond.Feature", "e7ba6ce3eee7d3f2d65060db323101ed", true),
            new CavalierBlueprintId("Bond.PawSelection", "89cf56b0a158b32424dbc8fcf6f23a66", true),
            new CavalierBlueprintId("Bond.Continue", "f2aaea75daf1bcd68c69f976f08dd83c", true),
            new CavalierBlueprintId("Bond.ContinueDog", "de66ab8ed7f6dfeb170258c51682ffc6", true),
            new CavalierBlueprintId("Bond.Progression", "a1762daa510ac89e28120399e864437e", true),
            new CavalierBlueprintId("Bond.Selection", "ae01aac3ed65d90e7acc46b66356e0cd", true),
            new CavalierBlueprintId("Bond.Horse", "b9cfcda10883b8e6a33f85f7ba829127", true),
            new CavalierBlueprintId("Bond.RidingDog", "ddc68d9a8dd9645929f41037a8efdb9d", true),
            // The game's own companions as mounts (after 0.3.4).
            new CavalierBlueprintId("Bond.Bear", "9f772604f5d5fc5ac5bd052b28afaadb", true),
            new CavalierBlueprintId("Bond.Boar", "17e365de9078c473392d059f50a0baa2", true),
            new CavalierBlueprintId("Bond.Mammoth", "f9de2a269c46d5f29903dc6149ac7c2d", true),
            new CavalierBlueprintId("Bond.Dog", "b094085febe29674a35cfcbe383cda93", true),
            new CavalierBlueprintId("Bond.Wolf", "0c3c515e4886f2d570d2586595f5e702", true),
            new CavalierBlueprintId("Bond.Elk", "9e37cc7b3780d082d251f28f5aa6e6fe", true),
            new CavalierBlueprintId("Bond.Smilodon", "3fb4702cf3c22f2284c87c2a00cb171c", true),
            new CavalierBlueprintId("Bond.Leopard", "d79b344b21cc4ad545ec6ded6a3f290b", true),
            new CavalierBlueprintId("Bond.MonitorLizard", "ac3ac1ec160a7f74b9e647e541d2a345", true),
            new CavalierBlueprintId("Bond.Rank", "329c4844342f1a1ed26d88f4fd182f83", false),
            new CavalierBlueprintId("Archetype.Gendarme", "25d03c8015ffc2c5485ec5a7251a176b", true),
            new CavalierBlueprintId("Challenge.Feature", "9fbfdc4497a6bfc289c20381bf90dd31", true),
            new CavalierBlueprintId("Challenge.Ability", "baafaf605cf7ae6d09d4f054690406c5", true),
            new CavalierBlueprintId("Challenge.Resource", "41793a4d36279bbceeca0b2d0a3eaa6f", true),
            new CavalierBlueprintId("Challenge.Buff", "70ed298ac35cf7ea1aab9a0f9a3d4816", true),
            new CavalierBlueprintId("DemandingChallenge.Feature", "e2d5ffdead5440a4c336329a919c7b4a", true),
            new CavalierBlueprintId("Charge.Feature", "41015fdb0353c510c32210b0f3c52db9", true),
            new CavalierBlueprintId("MightyCharge.Feature", "1a31d2964be543e72f1e1afc22b660d5", true),
            // Sprint 04A: the two mutually exclusive preference toggles and their buffs.
            new CavalierBlueprintId("MightyCharge.TripToggle", "ec6d76d48e70963ed378f2716e4797ed", true),
            new CavalierBlueprintId("MightyCharge.TripBuff", "5e958d9b877c2c404584f4ebfeffc6e1", true),
            new CavalierBlueprintId("MightyCharge.BullRushToggle", "89ef64ef7634f5488f1e265b08ee635f", true),
            new CavalierBlueprintId("MightyCharge.BullRushBuff", "2cbff84f23be92d9f60b91738011efd8", true),
            new CavalierBlueprintId("SupremeCharge.Feature", "b335539a1d8c907e2f693e48f661438f", true),
            new CavalierBlueprintId("TransfixingCharge.Feature", "0d0447d19513af2ca79f55ff10de47ad", true),
            new CavalierBlueprintId("Tactician.Feature", "7f5fd6c77bd7ac53d3446e43acb9f243", true),
            new CavalierBlueprintId("Tactician.Selection", "0067e86b72d5971a30deeedbd6229b4e", true),
            new CavalierBlueprintId("Tactician.Ability", "f7b00160924a01a3b4abe63e91a3b2d4", true),
            new CavalierBlueprintId("Tactician.Resource", "6fcc16a6de4db5a16f804dfad3dcc7d8", true),
            new CavalierBlueprintId("GreaterTactician.Feature", "48804e1161d162aad86bbb0b7376f18a", true),
            new CavalierBlueprintId("MasterTactician.Feature", "5eb1206de0e08ed810991adad2d1a643", true),
            // Sprint 03A: the swift share form and, for each native teamwork feat, its standard and swift share variants and share buff.
            new CavalierBlueprintId("Tactician.SwiftAbility", "69cd01dcac2541e62de735eb8ae366b0", true),
            new CavalierBlueprintId("Tactician.Outflank.Standard", "6d371f856985ec3212b6381f86128f4d", true),
            new CavalierBlueprintId("Tactician.Outflank.Swift", "9232c700560df7468c9d6578676bb8c1", true),
            new CavalierBlueprintId("Tactician.Outflank.Buff", "d43627e1ca57cb5b9cd47bd854b277e2", true),
            new CavalierBlueprintId("Tactician.TandemTrip.Standard", "79c04afbdb3e34079666087082c4721d", true),
            new CavalierBlueprintId("Tactician.TandemTrip.Swift", "815aa2a7834186dbacc8a68c88482f61", true),
            new CavalierBlueprintId("Tactician.TandemTrip.Buff", "dcfb8dcde6d6a4e72e6216b4be920ebd", true),
            new CavalierBlueprintId("Tactician.CoordinatedDefense.Standard", "77bb483b8a035460eea2df1f55b65f3a", true),
            new CavalierBlueprintId("Tactician.CoordinatedDefense.Swift", "86f47a7d1ff686f2802c2fefb48e8812", true),
            new CavalierBlueprintId("Tactician.CoordinatedDefense.Buff", "49fa1aaa57e7c0b1364b8950c7e9d09e", true),
            new CavalierBlueprintId("Tactician.ShieldedCaster.Standard", "eef07597fc7900343dd8d386d71f1616", true),
            new CavalierBlueprintId("Tactician.ShieldedCaster.Swift", "c7379a0217346eedbf6d74c99119b622", true),
            new CavalierBlueprintId("Tactician.ShieldedCaster.Buff", "ecdbbee148c77d7e0e647f5d6078851a", true),
            new CavalierBlueprintId("Tactician.CoordinatedManeuvers.Standard", "ab64b00d8f53cd91d59f354fad1cfa66", true),
            new CavalierBlueprintId("Tactician.CoordinatedManeuvers.Swift", "b4a78944510f1774b2809af4b7df48bc", true),
            new CavalierBlueprintId("Tactician.CoordinatedManeuvers.Buff", "177454335270efb2af1bd5008aa9d0e7", true),
            // Retired before any publication (share-02, 2026-12-17): the native Volley Fire is not a teamwork feat (no feature group,
            // in no TeamworkFeat selection), so the Tactician never shares it. Kept reserved so these identities are never reused;
            // nothing registers a blueprint under them.
            new CavalierBlueprintId("Tactician.VolleyFire.Standard", "b76c29322f56d272d84e2e653aac81d0", false),
            new CavalierBlueprintId("Tactician.VolleyFire.Swift", "ee7e1e92aa80c701d952937e1b9ad753", false),
            new CavalierBlueprintId("Tactician.VolleyFire.Buff", "f23878cd0f3ddd3304409d0a9cf734a7", false),
            new CavalierBlueprintId("Tactician.ShakeItOff.Standard", "0cf3203cafa7ddf3508d3142c745e265", true),
            new CavalierBlueprintId("Tactician.ShakeItOff.Swift", "27c39c34084ff94c462cee0fa057445f", true),
            new CavalierBlueprintId("Tactician.ShakeItOff.Buff", "2b725dc651ddffaf8a57668d3cfdc435", true),
            new CavalierBlueprintId("Tactician.SiezeTheMoment.Standard", "44d23585326fb9fa2656ad294ff4f897", true),
            new CavalierBlueprintId("Tactician.SiezeTheMoment.Swift", "1348236d7e70e3e0d24a6d2e1a9917ad", true),
            new CavalierBlueprintId("Tactician.SiezeTheMoment.Buff", "4e905840356d6bd2dcebd1b860f9dd24", true),
            new CavalierBlueprintId("Tactician.PreciseStrike.Standard", "67d9ab4e3157180aebe4e3377a58cd78", true),
            new CavalierBlueprintId("Tactician.PreciseStrike.Swift", "e0772ac821d515b2af9c5f624e19ceac", true),
            new CavalierBlueprintId("Tactician.PreciseStrike.Buff", "6adb20e161903f14eae0075faf0d4715", true),
            new CavalierBlueprintId("Tactician.ShieldWall.Standard", "980645efe3eedc66dbb4bc97992e385e", true),
            new CavalierBlueprintId("Tactician.ShieldWall.Swift", "ad30da49e96fa55e990f6288ad073853", true),
            new CavalierBlueprintId("Tactician.ShieldWall.Buff", "5c59b6528e9bf130b956d3676b93d39c", true),
            new CavalierBlueprintId("Tactician.BackToBack.Standard", "e3c9f22bce7b63d63e1342d0e4b149cb", true),
            new CavalierBlueprintId("Tactician.BackToBack.Swift", "0d6f7f870111f1195637f7e372f30af9", true),
            new CavalierBlueprintId("Tactician.BackToBack.Buff", "716a064c8f0b02d4eead4cd6524eb107", true),
            new CavalierBlueprintId("Tactician.AlliedSpellcaster.Standard", "94e7584da78c520b5f7908bb3436bdc7", true),
            new CavalierBlueprintId("Tactician.AlliedSpellcaster.Swift", "cb567cefbd20bfdbef41419ce5e731f0", true),
            new CavalierBlueprintId("Tactician.AlliedSpellcaster.Buff", "b34c680e00fca056a4b8907c91784681", true),
            new CavalierBlueprintId("Banner.Feature", "82ec3bf6e72da71abfa70102960897d2", true),
            new CavalierBlueprintId("GreaterBanner.Feature", "a4e08bb14a2b564bca84ed7c7a50633a", true),
            // Sprint 03B: the source's aura buff, its 60-foot area and the members' effect buff.
            new CavalierBlueprintId("Banner.AuraBuff", "40c9c4727d931698bf3d8cc8ee17d4fa", true),
            new CavalierBlueprintId("Banner.Area", "ca135e087483d3fd527b0b74e4f88976", true),
            new CavalierBlueprintId("Banner.EffectBuff", "07304bf9dd716aab1da05007b40d4803", true),
            // Sprint 08A: the class's own bonus combat feat choice. One character follows one path, so the base path uses it too.
            new CavalierBlueprintId("Gendarme.CombatSelection", "af40636dca86e435b03900a3c4d4b67c", true),
            new CavalierBlueprintId("Order.BonusMountedFeatSelection", "40763b49f5f96a76c8f9a632d0836614", true),
            new CavalierBlueprintId("Order.Sword.Ability2", "b0a50be9f9dc1b1a3e470aa59831ae6e", true),
            new CavalierBlueprintId("Order.Sword.Ability8", "736c725e71be0b2aa099faf413b5fc9c", true),
            new CavalierBlueprintId("Order.Sword.Ability15", "f1b8184729c12eeffdcb4ea8a8e7fc29", true),
            // Sprint 05A: the level 1 modifier, the By My Honor choices and the Knight's Challenge ability and daily pool.
            new CavalierBlueprintId("Order.Sword.Challenge", "5105103b59d4c14a34fa43a983300c39", true),
            new CavalierBlueprintId("Order.Sword.HonorAlignmentSelection", "6532012e7da0e3868cdd31aa560a92c9", true),
            new CavalierBlueprintId("Order.Sword.HonorSaveSelection", "3530f3f3c8c483567aa9b8c1704b9362", true),
            new CavalierBlueprintId("Order.Sword.Honor.LawfulGood", "8f2dd3b21869b8876685eb79e96c6884", true),
            new CavalierBlueprintId("Order.Sword.Honor.NeutralGood", "87c062ec570a5549ce96481eabab7dae", true),
            new CavalierBlueprintId("Order.Sword.Honor.ChaoticGood", "d4228d8438054780d136796e94111ab4", true),
            new CavalierBlueprintId("Order.Sword.Honor.LawfulNeutral", "74b80a78b2173906e8f5a97fc5303197", true),
            new CavalierBlueprintId("Order.Sword.Honor.TrueNeutral", "fc7a9fa74f1df84a98ea1095aeece70f", true),
            new CavalierBlueprintId("Order.Sword.Honor.ChaoticNeutral", "e52a73e3ac24c8c554cd626e77e37baf", true),
            new CavalierBlueprintId("Order.Sword.Honor.LawfulEvil", "67e7715e7b53896c29ecb0bf79e65cc8", true),
            new CavalierBlueprintId("Order.Sword.Honor.NeutralEvil", "92f258fa6c636fcbdceb5edff26cda69", true),
            new CavalierBlueprintId("Order.Sword.Honor.ChaoticEvil", "ac364eb7592ec7e352c4a85dd1483b16", true),
            new CavalierBlueprintId("Order.Sword.Honor.Fortitude", "a4591ccb2c194181ed982a7f776d4f73", true),
            new CavalierBlueprintId("Order.Sword.Honor.Reflex", "2fd555bd47aa5717a77208f8482167d4", true),
            new CavalierBlueprintId("Order.Sword.Honor.Will", "697fb24ca65502ce3f53a70916019f13", true),
            new CavalierBlueprintId("Order.Sword.KnightsAbility", "de47da03a48dedc20a249c68c1b2f223", true),
            new CavalierBlueprintId("Order.Sword.KnightsResource", "f413e5ade75cde45fcd28828723906d4", true),
            new CavalierBlueprintId("Order.Lion.Challenge", "39a748dae71419d93c64db84eef3b8a6", true),
            new CavalierBlueprintId("Order.Lion.Ability2", "acb20fd12777aa3bb3d4d17d8c072543", true),
            new CavalierBlueprintId("Order.Lion.Call.Ability", "40be09ff0d1e8387c7697b8edfb2f4bc", true),
            new CavalierBlueprintId("Order.Lion.Call.Buff", "c4dbaf87690aadafe54ad2d5209fd4a8", true),
            new CavalierBlueprintId("Order.Lion.Ability8", "78c65282b1e4d82524b74e774013cea4", true),
            new CavalierBlueprintId("Order.Lion.King.Ability", "041266919e73c9be2e4469cd8ab04358", true),
            new CavalierBlueprintId("Order.Lion.King.Buff", "c82b35a26bcbb7c08163dc80636d2f22", true),
            new CavalierBlueprintId("Order.Lion.King.Resource", "78c86a4b6e5fdbce24fb90079c0c160e", true),
            new CavalierBlueprintId("Order.Lion.Ability15", "c864179ab306ae3b1de7e0bcfff53314", true),
            new CavalierBlueprintId("Order.Lion.Liege.Toggle", "8e28788fd724490fc9269e3022c7ce52", true),
            new CavalierBlueprintId("Order.Lion.Liege.ToggleBuff", "7eebf521c2654090ab2ca0e089093904", true),
            new CavalierBlueprintId("Order.Cockatrice.Ability2", "3294529209dfa09e984a607320b8e1aa", true),
            new CavalierBlueprintId("Order.Cockatrice.Ability8", "28a0777fed439787a1e183520527b989", true),
            new CavalierBlueprintId("Order.Cockatrice.Ability15", "4ed157d25bc7beaed76182b428a7c0a5", true),
            // Sprint 05C: the Challenge modifier, the display and its demoralization record, and the moment's ability, use and buff.
            new CavalierBlueprintId("Order.Cockatrice.Challenge", "8b20203e6b35985bde9cc27874381c9b", true),
            new CavalierBlueprintId("Order.Cockatrice.DisplayAbility", "0c04ddabe5d1b1ae3d50f6bc478723f6", true),
            new CavalierBlueprintId("Order.Cockatrice.DemoralizedBuff", "fe1c2e25c2c984bd2684e37c6933286b", true),
            new CavalierBlueprintId("Order.Cockatrice.TriumphAbility", "d5f677b924f87b55e18f91fdc3ce1694", true),
            new CavalierBlueprintId("Order.Cockatrice.TriumphResource", "1a4e5982b0f91939c0cc402a2be3a738", true),
            new CavalierBlueprintId("Order.Cockatrice.TriumphBuff", "e8966240e4e69b1ab1857c95c8638e5c", true),
            new CavalierBlueprintId("Order.Shroud.Challenge", "818687ce63764cf69720b4f2e88b2976", true),
            new CavalierBlueprintId("Order.Shroud.Ability2", "5dd8a05fd9f7c2c303e2edc788cdf4dd", true),
            new CavalierBlueprintId("Order.Shroud.Ability8", "30912a48ca1fa5a1ac3ef9082aefa9ef", true),
            new CavalierBlueprintId("Order.Shroud.Ability15", "5ace04589c7192253bc01d0e299d5fce", true),
            new CavalierBlueprintId("Order.Paw.Ability2", "c6d94fe98dff6025d151debee6554fab", true),
            new CavalierBlueprintId("Order.Paw.Ability8", "3f29fea15d5a527b63cbd87a42684640", true),
            new CavalierBlueprintId("Order.Paw.Ability15", "42901bb26c72807df861d58dfb9266dd", true),
            // Sprint 06B: the level 1 modifier and Danger Ward (its ability, one variant, pool and ward buff per save, the reaction toggle).
            new CavalierBlueprintId("Order.Paw.Challenge", "fc48ae0eca1db8dffa215a6ba501a0ef", true),
            new CavalierBlueprintId("Order.Paw.Ward.Ability", "69b3dc7581a7b1d9c24e3f5e97155a0d", true),
            new CavalierBlueprintId("Order.Paw.Ward.Fortitude.Ability", "857ef12cc11a0a3c9e09630bec9b1892", true),
            new CavalierBlueprintId("Order.Paw.Ward.Fortitude.Resource", "3a7d7dd08a79c2c5e9825287f9efda2b", true),
            new CavalierBlueprintId("Order.Paw.Ward.Fortitude.Buff", "a5eb4e4826472ba29d887fa82377a975", true),
            new CavalierBlueprintId("Order.Paw.Ward.Reflex.Ability", "e76e0cda4da676941c99133c797f5d23", true),
            new CavalierBlueprintId("Order.Paw.Ward.Reflex.Resource", "5140e4036be8d5accbc3a3409346a376", true),
            new CavalierBlueprintId("Order.Paw.Ward.Reflex.Buff", "91f919a8ccbdcfc27e9005ad2070d272", true),
            new CavalierBlueprintId("Order.Paw.Ward.Will.Ability", "9891e03ee2d31edd10a36cf70fca7396", true),
            new CavalierBlueprintId("Order.Paw.Ward.Will.Resource", "81b4ed99145b35d86b933c1410d50ea4", true),
            new CavalierBlueprintId("Order.Paw.Ward.Will.Buff", "32856f6bc8ed6614615c215071957a9d", true),
            new CavalierBlueprintId("Order.Paw.Ward.Toggle", "3153e7c406cf55eea13e28bfc307300b", true),
            new CavalierBlueprintId("Order.Paw.Ward.ToggleBuff", "8ed41dab8e42b64cb5709668cde42ed3", true),
            // Sprint 07A, Order of the Flame: the Glorious Challenge feature, its swift continuation, the pending offer and the active count.
            new CavalierBlueprintId("Order.Flame.Challenge", "3ca369a43199af5aacfb2d834d645cb2", true),
            new CavalierBlueprintId("Order.Flame.ContinueAbility", "e0998683401a71e1d34ec3394169dca0", true),
            new CavalierBlueprintId("Order.Flame.OfferBuff", "1d3f0f6a561acc7d4c016f72d0981f48", true),
            new CavalierBlueprintId("Order.Flame.GloriousBuff", "c4182b71d7998580042c30d4a888e738", true),
            // Sprint 07B: one native use per combat for each ability, the Rush, the automatic-reaction toggle and Blaze of Glory.
            new CavalierBlueprintId("Order.Flame.RushUse", "f6ca2e08bee6810b838af580e634abb4", true),
            new CavalierBlueprintId("Order.Flame.DauntingUse", "ae1f5ea2395b0b845bcbacb79f48e1a9", true),
            new CavalierBlueprintId("Order.Flame.BlazeUse", "16fbe196bf285758e04df85b507befe1", true),
            new CavalierBlueprintId("Order.Flame.RushBuff", "144d105d0f4d9e9723ddf67ccea1b030", true),
            new CavalierBlueprintId("Order.Flame.DauntingToggle", "f22a464c14c1365f13e1a9a35e028729", true),
            new CavalierBlueprintId("Order.Flame.DauntingBuff", "40b2cbd9512af7fec28a16dc5e962529", true),
            new CavalierBlueprintId("Order.Flame.BlazeAbility", "24fc7a9a455c743f1e362743586b3b73", true),
            new CavalierBlueprintId("Order.Flame.BlazeBuff", "157c6b15d4ed5f76abae54c547790e3c", true),
            new CavalierBlueprintId("Order.Flame.Ability2", "dbbdfbbe0b416a61779dc668c1c4ea7e", true),
            new CavalierBlueprintId("Order.Flame.Ability8", "1a82331c88fbc9d6ebfaf5c8061e11b1", true),
            new CavalierBlueprintId("Order.Flame.Ability15", "30bd32ad82dfef5eaa265ff1d42c3644", true),
            // Sprint 07B: the fight's used-up marker, the Rush, the automatic-reaction toggle and Blaze of Glory.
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
