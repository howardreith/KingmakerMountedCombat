using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Localization;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Visual.CharacterSystem;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // The engine boundary of the Cavalier builder: object creation and Unity names. Production creates owned
    // ScriptableObjects (CavalierClassService); the detached gate (scripts/Test-CavalierChassis.ps1) supplies genuine
    // Kingmaker objects created without the engine, so the same builder runs offline on the real types.
    internal sealed class CavalierBlueprintHost
    {
        private readonly Func<Type, string, UnityEngine.ScriptableObject> create;
        private readonly Func<UnityEngine.Object, string> nameOf;
        private readonly Func<string, LocalizedString> text;
        // The mod's own picture of a resource name, or an exception that says why there is none. Without it (the detached gate) no picture is asked for.
        internal Func<string, UnityEngine.Sprite> OwnPicture;

        internal CavalierBlueprintHost(Func<Type, string, UnityEngine.ScriptableObject> create, Func<UnityEngine.Object, string> nameOf, Func<string, LocalizedString> text)
        {
            this.create = create ?? throw new ArgumentNullException(nameof(create));
            this.nameOf = nameOf ?? throw new ArgumentNullException(nameof(nameOf));
            this.text = text ?? throw new ArgumentNullException(nameof(text));
        }

        internal T Create<T>(string objectName) where T : UnityEngine.ScriptableObject
        {
            var value = create(typeof(T), objectName) as T;
            if (ReferenceEquals(value, null)) throw new InvalidOperationException("The blueprint host did not create a " + typeof(T).Name + ".");
            return value;
        }

        internal string NameOf(UnityEngine.Object value) => nameOf(value);

        // The same host with every created object also handed to a tracker (the service's ownership list).
        internal CavalierBlueprintHost Tracking(Action<UnityEngine.Object> tracker) =>
            new CavalierBlueprintHost((type, objectName) => { var value = create(type, objectName); if (!ReferenceEquals(value, null)) tracker(value); return value; }, nameOf, text) { OwnPicture = OwnPicture };
        internal LocalizedString Text(string key) => text(key);
    }

    internal sealed class CavalierClassGraph
    {
        internal BlueprintCharacterClass Class;
        internal BlueprintProgression Progression;
        internal BlueprintFeature Proficiencies;
        // The six native proficiency facts the proficiency feature grants, in order (simple, martial, light, medium, heavy, shields).
        internal BlueprintFeature[] ProficiencyDonors;
        // The native light armor proficiency, which the class has and its mount gets too.
        internal BlueprintFeature LightArmor;
        internal BlueprintFeatureSelection OrderSelection;
        internal readonly Dictionary<CavalierOrder, BlueprintProgression> Orders = new Dictionary<CavalierOrder, BlueprintProgression>();
        // Sprints 05 to 07: what each implemented order grants (CavalierOrderBlueprints).
        internal readonly Dictionary<CavalierOrder, CavalierOrderContent> OrderContents = new Dictionary<CavalierOrder, CavalierOrderContent>();
        internal BlueprintFeatureSelection CombatPick;
        // The class's own bonus combat feat choice, over the fighter's live list (CavalierCombatSelection).
        internal CavalierCombatSelection CombatSelection;
        // The level 8 bonus feat shared by the orders that grant one (CavalierOrderBonusFeat).
        internal CavalierMountedFeatSelection BonusMountedFeat;
        internal BlueprintRace HalflingRace;
        internal BlueprintCharacterClass AnimalClass;
        // Sprint 01 bond (CavalierBondBlueprints).
        internal CavalierBondInputs Bond;
        internal BlueprintProgression BondProgression;
        internal BlueprintFeature BondFeature, BondHorse, BondRidingDog, BondContinue, BondContinueDog;
        internal BlueprintFeatureSelection BondSelection, BondPawSelection;
        // The game's own nine companions as mounts, in the order offered, and the texts their sizes ask for.
        internal readonly List<CavalierStockGrant> BondStock = new List<CavalierStockGrant>();
        internal readonly Dictionary<string, string> BondTexts = new Dictionary<string, string>(StringComparer.Ordinal);
        internal Func<string, LocalizedString> BondText;
        // Every feature that grants a new mount, offered or not: the Horse, the Riding Dog and the nine.
        internal BlueprintFeature[] BondGrants() =>
            new[] { BondHorse, BondRidingDog }.Concat(BondStock.Select(grant => grant.Feature)).Where(item => !ReferenceEquals(item, null)).ToArray();
        // The entry in another mod's favored class lists and the fighter's entry it follows (CavalierFavoredClass). Without that mod
        // neither; beside one of an unknown shape only the first, which then stands in no list.
        internal BlueprintProgression FavoredClass, FavoredClassDonor;
        internal BlueprintFeature Challenge;
        internal BlueprintFeature DemandingChallenge;
        internal BlueprintFeature Charge;
        // Sprint 04A Mighty Charge (CavalierMightyBlueprints): the level 11 feature and its two preference toggles.
        internal BlueprintFeature MightyCharge;
        // Sprint 04B (CavalierCapstoneBlueprints): Supreme Charge and the two native conditions it applies.
        internal BlueprintFeature SupremeCharge;
        // Sprint 04C (CavalierGendarmeBlueprints): the archetype and its own capstone.
        internal BlueprintArchetype Gendarme;
        internal BlueprintFeature TransfixingCharge;
        internal BlueprintBuff Stunned, Staggered;
        internal Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility MightyTrip, MightyBullRush;
        internal BlueprintAbility ChallengeAbility;
        internal BlueprintAbilityResource ChallengeResource;
        internal BlueprintBuff ChallengeMark;
        // Sprint 03A Tactician (CavalierTacticianBlueprints).
        internal BlueprintFeature Tactician, GreaterTactician, MasterTactician;
        internal BlueprintFeatureSelection TacticianSelection;
        internal BlueprintAbilityResource TacticianResource;
        internal BlueprintAbility TacticianAbility, TacticianSwiftAbility;
        // What the native Vanguard list lacked when the Tactician selection was built (publication refuses while any holds).
        internal readonly List<string> TacticianProblems = new List<string>();
        internal BlueprintFeature[] TeamworkFeats;
        internal BlueprintBuff[] TacticianShares;
        // Sprint 03B Banner (CavalierBannerBlueprints).
        internal BlueprintFeature Banner, GreaterBanner;
        internal BlueprintBuff BannerAura, BannerEffect;
        internal Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect BannerArea;
        internal BlueprintAbility[] TacticianVariants;
        // Every blueprint this graph registered, in registration order.
        internal readonly List<BlueprintScriptableObject> Registered = new List<BlueprintScriptableObject>();
        // The native blueprints the graph borrows, as observed ("role=guid/name"), for the record.
        internal readonly List<string> NativeInputs = new List<string>();
        // Reported conditions that did not stop registration (a reserved identity held by another blueprint).
        internal readonly List<string> Warnings = new List<string>();
        // What the borrowed blueprints contain that the class cannot offer (logged; publication refuses while any holds).
        internal readonly List<string> DonorWarnings = new List<string>();
        internal BlueprintCharacterClass Fighter;
    }

    // Sprint 01 chassis (charter 01A): the level 1-20 class, its six mutually exclusive orders and the base combat picks,
    // registered as one transaction. Nothing here publishes the class: the native class list is CavalierClassService's
    // private, test-only lease, so an ordinary build offers no Cavalier.
    internal static class CavalierClassBlueprints
    {
        // Native blueprints borrowed by GUID (the same identities the Gunslinger mod's class has used in play since 2026;
        // armor and shield proficiency are additionally checked by what they grant).
        internal const string FighterClassGuid = "48ac8db94d5de7645906c7d0ad3bcfbd";
        internal const string AnimalClassGuid = "4cd1757a0eea7694ba5c933729a53920";
        internal const string FullBabGuid = "b3057560ffff3514299e8b93e7648a9d";
        internal const string GoodSaveGuid = "ff4662bde9e75f145853417313842751";
        internal const string PoorSaveGuid = "dc0c7c1aba755c54f96c089cdf7d14a3";
        internal const string SimpleWeaponsGuid = "e70ecf1ed95ca2f40b754f1adb22bbdd";
        internal const string MartialWeaponsGuid = "203992ef5b35c864390b4e4a1e200629";
        internal const string LightArmorGuid = "6d3728d4e9c9898458fe5e9532951132";
        internal const string MediumArmorGuid = "46f4fb320f35704488ba3d513397789d";
        internal const string HeavyArmorGuid = "1b0f68188dcc435429fb87a022239681";
        internal const string ShieldsGuid = "cb8686e7357a68c42bdd9d4e65334633";
        internal const string CombatPickGuid = "41c8486641f7d6d4283ca9dae4147a9f";
        internal const string HalflingRaceGuid = "b0c3ef2729c498f47970bb50fa1acd30";

        // Burst of Glory: the order choice shows its icon.
        internal const string OrderIconGuid = "1bc83efec9f8c4b42a46162d72cbf494";

        private const int DisplayNameFieldToken = 0x04006955;
        private const int DescriptionFieldToken = 0x04006956;
        private const int IconFieldToken = 0x04006957;
        private static readonly FieldInfo DisplayNameField = ResolveField(typeof(BlueprintUnitFact), "m_DisplayName", DisplayNameFieldToken, typeof(LocalizedString));
        private static readonly FieldInfo DescriptionField = ResolveField(typeof(BlueprintUnitFact), "m_Description", DescriptionFieldToken, typeof(LocalizedString));
        private static readonly FieldInfo IconField = ResolveField(typeof(BlueprintUnitFact), "m_Icon", IconFieldToken, typeof(UnityEngine.Sprite));

        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Name", "Cavalier" },
            { "KMC.Cavalier.Description", "Cavaliers are mounted warriors sworn to an order. At 1st level, a cavalier joins an order, gains a mount that advances with his cavalier level, and can challenge a foe once per day to deal extra damage to it. His order adds a bonus to his challenge and grants abilities at 2nd, 8th and 15th level. At higher levels, he gains stronger mounted charges and a banner that aids his allies." },
            { "KMC.Cavalier.Proficiencies.Name", "Cavalier Proficiencies" },
            { "KMC.Cavalier.Proficiencies.Description", "A cavalier is proficient with all simple and martial weapons, with all armor (light, medium and heavy) and with shields (except tower shields)." },
            { "KMC.Cavalier.Order.Name", "Order" },
            { "KMC.Cavalier.Order.Description", "At 1st level, a cavalier joins one order. The order adds a bonus to his challenge and grants abilities at 2nd, 8th and 15th level. Most orders also add class skills. He can change his order only by retraining." },
            { "KMC.Cavalier.CombatSelection.Name", "Bonus Combat Feat" },
            { "KMC.Cavalier.CombatSelection.Description", "The cavalier gains a bonus combat feat. He must meet its prerequisites." },
            { "KMC.Cavalier.NotPet", "Not an animal companion" },
            { "KMC.Cavalier.Order.Sword.Name", "Order of the Sword" },
            { "KMC.Cavalier.Order.Sword.Description", "<b>Class skills:</b> Knowledge (World) and Lore (Religion).\n<b>Challenge:</b> While riding his mount, the cavalier gains a +1 morale bonus on attack rolls against the target of his challenge. This bonus increases by 1 at 4th level and every four levels thereafter.\n<b>By My Honor (2nd level):</b> The cavalier selects one alignment and one saving throw. He gains a +2 morale bonus on that saving throw while his alignment is the selected one.\n<b>Mounted Mastery (8th level):</b> When he charges while mounted, he adds his mount's Strength modifier to the damage of his first melee attack against the target of the charge. He also gains a bonus mounted feat.\n<b>Knight's Challenge (15th level):</b> Once per day as a swift action, he can issue a challenge without expending a daily use. He also adds his Charisma bonus on attack and weapon damage rolls against the target and gains a +4 circumstance bonus on attack rolls to confirm critical hits against it." },
            { "KMC.Cavalier.Order.Lion.Name", "Order of the Lion" },
            { "KMC.Cavalier.Order.Lion.Description", "<b>Class skill:</b> Knowledge (World).\n<b>Challenge:</b> The cavalier gains a +1 dodge bonus to Armor Class against attacks made by the target of his challenge. This bonus increases by 1 at 4th level and every four levels thereafter.\n<b>Lion's Call (2nd level):</b> As a standard action, he grants himself and all allies within 60 feet a +1 competence bonus on attack rolls and a competence bonus equal to his Charisma modifier on saving throws against fear for 1 round per cavalier level. On saving throws against effects that would make them frightened or panicked, they roll twice and take the better result.\n<b>For the King (8th level):</b> Once per combat as a swift action, he grants himself and all allies within 30 feet a competence bonus equal to his Charisma modifier on attack and damage rolls for 1 round.\n<b>Shield of the Liege (15th level):</b> Allies adjacent to him or his mount gain a +2 shield bonus to Armor Class. As an immediate action, he can redirect to himself a weapon attack made by an enemy within his reach against another creature adjacent to him." },
            { "KMC.Cavalier.Order.Cockatrice.Name", "Order of the Cockatrice" },
            { "KMC.Cavalier.Order.Cockatrice.Description", "<b>Class skills:</b> None.\n<b>Challenge:</b> The cavalier gains a +1 morale bonus on melee damage rolls against the target of his challenge while he threatens it and no other creature except his mount threatens it. This bonus increases by 1 at 4th level and every four levels thereafter.\n<b>Braggart (2nd level):</b> The cavalier gains Dazzling Display as a bonus feat and can use it as a standard action without a weapon. He gains a +2 morale bonus on melee attack rolls against demoralized creatures.\n<b>Steal Glory (8th level):</b> When another creature confirms a critical hit against a foe he threatens, he can make an attack of opportunity against that foe.\n<b>Moment of Triumph (15th level):</b> Once per day as a free action, he gains a competence bonus equal to his Charisma modifier on ability checks, skill checks, attack rolls, damage rolls and saving throws and to Armor Class for 1 round. His critical threats are automatically confirmed during this round." },
            { "KMC.Cavalier.Order.Shroud.Name", "Order of the Shroud" },
            { "KMC.Cavalier.Order.Shroud.Description", "<b>Class skills:</b> Knowledge (World) and Lore (Religion).\n<b>Challenge:</b> When the cavalier challenges an undead creature, he gains a +1 morale bonus on attack rolls against it for up to 1 minute. This bonus increases by 1 at 4th level and every four levels thereafter.\n<b>Spiritual Shield (2nd level):</b> The cavalier adds his Charisma bonus as a deflection bonus to Armor Class against attacks made by an undead target of his challenge.\n<b>Destroyer of the Undead (8th level):</b> His weapon attacks count as having his alignment for overcoming the damage reduction of undead creatures, and ignore all damage reduction of an undead target of his challenge.\n<b>Stand Against Darkness (15th level):</b> When an undead target of his challenge hits him or an adjacent ally with a melee attack, he can make an attack of opportunity against it with a +2 morale bonus on the attack roll if he threatens it. He also adds his Charisma bonus as a deflection bonus to Armor Class against its rolls to confirm critical hits against him. This does not stack with Spiritual Shield." },
            { "KMC.Cavalier.Order.Paw.Name", "Order of the Paw" },
            { "KMC.Cavalier.Order.Paw.Description", "Only halflings can join this order.\n<b>Class skill:</b> Lore (Nature).\n<b>Challenge:</b> While the cavalier rides his mount and the mount threatens the target of his challenge, the mount gains a +1 dodge bonus to Armor Class. This bonus increases by 1 at 4th level and every four levels thereafter.\n<b>Danger Ward (2nd level):</b> As a standard action, the cavalier selects Fortitude, Reflex or Will. For 1 minute, he and all allies within 30 feet can reroll the first failed saving throw of that type with a +4 competence bonus as an immediate action. He can select each saving throw once per day. Characters you control use the reroll only while their Danger Ward Reaction, which is off at first, is on.\n<b>Canine Ferocity (8th level):</b> While he rides his mount, the mount gains a +4 bonus on the trip combat maneuver checks it makes. This ability gives no new trip attempt, so a mount that makes none, such as a horse, bear, boar, mammoth, elk or smilodon, gains nothing from the bonus. He also gains a bonus mounted feat.\n<b>Giant Slayer (15th level):</b> He adds half his cavalier level on melee damage rolls against the target of his challenge if it is at least two size categories larger than he is." },
            { "KMC.Cavalier.Order.Flame.Name", "Order of the Flame" },
            { "KMC.Cavalier.Order.Flame.Description", "<b>Class skills:</b> Knowledge (World) and Lore (Nature).\n<b>Challenge:</b> When the cavalier brings down the target of his challenge, he can challenge another foe within 15 feet as a swift action without expending a daily use. For each such challenge in a row, he gains a cumulative +2 morale bonus on melee damage rolls against the new target and takes a cumulative -2 penalty to Armor Class.\n<b>Foolhardy Rush (2nd level):</b> When the cavalier rolls a natural 11 or higher on an initiative check, he is not flat-footed before his first action. His speed, or his mount's speed while he is riding, increases by 10 feet for his first move.\n<b>Daunting Success (8th level):</b> Once per combat when he confirms a critical hit with a melee attack, he can attempt to demoralize each enemy within 15 feet that can see him as an immediate action. He does so while the Daunting Success toggle, which is off at first, is on.\n<b>Blaze of Glory (15th level):</b> Once per combat as a standard action, his speed, or his mount's speed while he is riding, increases by 10 feet, and his mount is not slowed by difficult terrain when it charges. Mounted or on foot, he gains a +4 bonus instead of +2 on the first melee attack roll of a charge, which does not stack with Cavalier's Charge. This lasts for a number of rounds equal to his Charisma modifier (minimum 1)." }
        };

        internal static StatType ToStat(CavalierSkill skill)
        {
            switch (skill)
            {
                case CavalierSkill.Athletics: return StatType.SkillAthletics;
                case CavalierSkill.Mobility: return StatType.SkillMobility;
                case CavalierSkill.Persuasion: return StatType.SkillPersuasion;
                case CavalierSkill.LoreReligion: return StatType.SkillLoreReligion;
                case CavalierSkill.KnowledgeWorld: return StatType.SkillKnowledgeWorld;
                case CavalierSkill.LoreNature: return StatType.SkillLoreNature;
                default: throw new ArgumentOutOfRangeException(nameof(skill), skill, "Unknown Cavalier skill.");
            }
        }

        // One transaction: every check precedes the first library write, and a failure during the writes removes exactly
        // what this call added. On success every active identity is registered once; on any failure none is.
        internal static CavalierClassGraph Register(IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all, CavalierBlueprintHost host,
            BlueprintCharacterClass rootAnimalCompanion, CavalierBondInputs bond)
        {
            if (byId == null || all == null || host == null) throw new InvalidOperationException("The Cavalier registration surface is unavailable.");
            var listIndex = ListIndex(all);
            // A later service in the same process (the mod reloaded) finds its own retained graph and adopts it unchanged.
            foreach (var retained in RetainedGraphs)
            {
                if (!ReferenceEquals(retained.AnimalClass, rootAnimalCompanion) ||
                    !retained.Registered.All(blueprint => byId.TryGetValue(blueprint.AssetGuid, out var held) && ReferenceEquals(held, blueprint)) ||
                    !ExpectedActive(retained).All(guid => retained.Registered.Any(blueprint => blueprint.AssetGuid == guid))) continue;
                CavalierBondBlueprints.ReadStock(retained, byId, all);
                Validate(retained, byId, all);
                var drift = LibraryDrift(retained, byId, all);
                if (drift != null) throw new InvalidOperationException("Cavalier was not adopted: " + drift + "; nothing was changed.");
                // The reports describe the library as it is now.
                retained.DonorWarnings.Clear();
                retained.DonorWarnings.AddRange(DonorProblems(retained, byId));
                retained.Warnings.Clear();
                foreach (var identity in CavalierBlueprintIds.Reserved)
                {
                    var holder = Holder(byId, listIndex, identity);
                    if (!ReferenceEquals(holder, null))
                        retained.Warnings.Add("the reserved Cavalier identity " + identity.Key + " (" + identity.Guid + ") is held by " + holder.GetType().Name + " '" + host.NameOf(holder) + "'");
                }
                return retained;
            }
            foreach (var identity in CavalierBlueprintIds.Active) RequireAbsent(byId, listIndex, identity, host);

            var graph = new CavalierClassGraph();
            // An identity reserved for a later sprint and held by another blueprint is reported, never fatal: the active graph
            // (and every save that names it) does not depend on it. The sprint that activates it refuses then.
            foreach (var identity in CavalierBlueprintIds.Reserved)
            {
                var holder = Holder(byId, listIndex, identity);
                if (!ReferenceEquals(holder, null))
                    graph.Warnings.Add("the reserved Cavalier identity " + identity.Key + " (" + identity.Guid + ") is held by " + holder.GetType().Name + " '" + host.NameOf(holder) + "'");
            }
            var fighter = Require<BlueprintCharacterClass>(byId, FighterClassGuid, "fighter class (starting kit and appearance)", host, graph);
            graph.AnimalClass = Require<BlueprintCharacterClass>(byId, AnimalClassGuid, "animal companion class (excluded)", host, graph);
            // The animal class is the one the native root names as the companion class, not merely a class at that GUID.
            if (ReferenceEquals(rootAnimalCompanion, null) || !ReferenceEquals(graph.AnimalClass, rootAnimalCompanion))
                throw new InvalidOperationException("Cavalier was not registered: the native class " + AnimalClassGuid + " is not the root's animal companion class; nothing was changed.");
            var bab = Require<BlueprintStatProgression>(byId, FullBabGuid, "full base attack bonus", host, graph);
            var good = Require<BlueprintStatProgression>(byId, GoodSaveGuid, "good save", host, graph);
            var poor = Require<BlueprintStatProgression>(byId, PoorSaveGuid, "poor save", host, graph);
            var proficiencies = new[]
            {
                RequireProficiency(byId, SimpleWeaponsGuid, "simple weapon proficiency", null, host, graph, SimpleWeaponWitnesses),
                RequireProficiency(byId, MartialWeaponsGuid, "martial weapon proficiency", null, host, graph, MartialWeaponWitnesses),
                RequireProficiency(byId, LightArmorGuid, "light armor proficiency", new[] { ArmorProficiencyGroup.Light }, host, graph),
                RequireProficiency(byId, MediumArmorGuid, "medium armor proficiency", new[] { ArmorProficiencyGroup.Medium }, host, graph),
                RequireProficiency(byId, HeavyArmorGuid, "heavy armor proficiency", new[] { ArmorProficiencyGroup.Heavy }, host, graph),
                RequireProficiency(byId, ShieldsGuid, "shield proficiency (no tower shield)", new[] { ArmorProficiencyGroup.Buckler, ArmorProficiencyGroup.LightShield, ArmorProficiencyGroup.HeavyShield }, host, graph)
            };
            graph.LightArmor = proficiencies[2];
            graph.CombatPick = Require<BlueprintFeatureSelection>(byId, CombatPickGuid, "fighter bonus combat feat selection", host, graph);
            graph.NativeInputs[graph.NativeInputs.Count - 1] += " offers " + (graph.CombatPick.AllFeatures?.Length ?? 0) + " feats, " +
                (graph.CombatPick.AllFeatures ?? new BlueprintFeature[0]).Count(feature => !ReferenceEquals(feature, null) && feature.Groups != null && feature.Groups.Contains(FeatureGroup.CombatFeat)) +
                " in the combat feat group";
            graph.HalflingRace = Require<BlueprintRace>(byId, HalflingRaceGuid, "halfling race (Order of the Paw)", host, graph);
            graph.Fighter = fighter;
            // The copied kit goes into the registration log, so the first game run records it.
            graph.NativeInputs.Add("starting kit=" + string.Join(",", (fighter.StartingItems ?? new BlueprintItem[0]).Select(item => ReferenceEquals(item, null) ? "<null>" : item.AssetGuid + "/" + host.NameOf(item))));

            Build(graph, fighter, bab, good, poor, proficiencies, bond?.HorseIcon, byId, host);
            CavalierBondBlueprints.Build(graph, bond, byId, all, host);
            CavalierOrderBlueprints.Build(graph, byId, host);
            CavalierFavoredClass.Build(graph, byId, host);
            PresentPools(graph);
            Validate(graph, byId: null, all: null);
            // What the borrowed blueprints contain decides whether the class may be offered, never whether it is registered:
            // a save that names the Cavalier must still load. The problems are logged and refuse publication.
            graph.DonorWarnings.AddRange(DonorProblems(graph, byId));

            var added = new List<BlueprintScriptableObject>();
            try
            {
                foreach (var blueprint in graph.Registered)
                {
                    if (byId.ContainsKey(blueprint.AssetGuid)) throw new InvalidOperationException("Cavalier blueprint GUID " + blueprint.AssetGuid + " was taken during registration.");
                    // Tracked before either write: Remove takes back exactly what each collection holds of it.
                    added.Add(blueprint);
                    byId.Add(blueprint.AssetGuid, blueprint);
                    all.Add(blueprint);
                }
                Validate(graph, byId, all);
                RetainedGraphs.Add(graph);
            }
            catch
            {
                Remove(byId, all, added);
                throw;
            }
            return graph;
        }

        // The graphs this process registered (one per library); each stays in its library (saves name it) and a later service
        // registering into the same library adopts it.
        internal static readonly List<CavalierClassGraph> RetainedGraphs = new List<CavalierClassGraph>();

        // What has changed in the library since this graph was registered: an active identity no longer held by the graph's own
        // object, or a reserved identity now held by another blueprint. Null when nothing has.
        internal static string LibraryDrift(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all)
        {
            if (graph == null || byId == null || all == null) return "the Cavalier library binding is unavailable";
            try
            {
                var counts = ListCounts(graph, all);
                foreach (var blueprint in graph.Registered)
                    if (!byId.TryGetValue(blueprint.AssetGuid, out var held) || !ReferenceEquals(held, blueprint) || counts[blueprint.AssetGuid].Value != 1)
                        return "the Cavalier identity " + blueprint.AssetGuid + " is no longer held only by the Cavalier blueprint";
                Validate(graph, byId, all);
            }
            catch (Exception exception) { return "the Cavalier graph no longer validates (" + exception.Message + ")"; }
            return null;
        }

        // A reserved identity now held by another blueprint: saved Cavaliers still load, but no new selection is offered.
        internal static string ReservedHolders(IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all)
        {
            if (byId == null || all == null) return "the Cavalier library binding is unavailable";
            var listIndex = ListIndex(all);
            foreach (var identity in CavalierBlueprintIds.Reserved)
                if (!ReferenceEquals(Holder(byId, listIndex, identity), null)) return "the reserved Cavalier identity " + identity.Key + " (" + identity.Guid + ") is held by another blueprint";
            return null;
        }

        // Removes exactly these objects: a GUID now held by another object is left with that object.
        internal static void Remove(IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all, IEnumerable<BlueprintScriptableObject> blueprints)
        {
            foreach (var blueprint in blueprints.Reverse().ToArray())
            {
                if (byId != null && byId.TryGetValue(blueprint.AssetGuid, out var current) && ReferenceEquals(current, blueprint)) byId.Remove(blueprint.AssetGuid);
                if (all == null) continue;
                for (var index = all.Count - 1; index >= 0; index--) if (ReferenceEquals(all[index], blueprint)) all.RemoveAt(index);
            }
        }

        private static void Build(CavalierClassGraph graph, BlueprintCharacterClass fighter, BlueprintStatProgression bab, BlueprintStatProgression good,
            BlueprintStatProgression poor, BlueprintFeature[] proficiencyFacts, UnityEngine.Sprite icon, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var characterClass = host.Create<BlueprintCharacterClass>("CavalierClass");
            var progression = host.Create<BlueprintProgression>("CavalierProgression");
            graph.Class = characterClass;
            graph.Progression = progression;
            CavalierChallengeBlueprints.Build(graph, byId, host);
            CavalierTacticianBlueprints.Build(graph, byId, host);
            CavalierBannerBlueprints.Build(graph, byId, host);
            CavalierMightyBlueprints.Build(graph, byId, host);
            CavalierCapstoneBlueprints.Build(graph, byId, host);

            graph.Proficiencies = host.Create<BlueprintFeature>("CavalierProficiencies");
            InitializeFeature(graph.Proficiencies, "Proficiencies", "KMC.Cavalier.Proficiencies", BorrowedIcon(graph, byId, MartialWeaponsGuid, "the proficiencies"), host);
            var facts = host.Create<AddFacts>("$KMC_Cavalier_Proficiencies_AddFacts");
            facts.Facts = proficiencyFacts.Cast<BlueprintUnitFact>().ToArray();
            facts.DoNotRestoreMissingFacts = false;
            graph.Proficiencies.ComponentsArray = new BlueprintComponent[] { facts };
            graph.ProficiencyDonors = proficiencyFacts.ToArray();

            foreach (var order in CavalierProgressionTable.Orders)
            {
                var orderProgression = host.Create<BlueprintProgression>("CavalierOrder" + order + "Progression");
                InitializeFeature(orderProgression, CavalierBlueprintIds.OrderKey(order), "KMC.Cavalier.Order." + order, null, host);
                orderProgression.Classes = new[] { characterClass };
                orderProgression.Archetypes = new BlueprintArchetype[0];
                orderProgression.LevelEntries = new LevelEntry[0];
                orderProgression.UIDeterminatorsGroup = new BlueprintFeatureBase[0];
                orderProgression.UIGroups = new UIGroup[0];
                orderProgression.ExclusiveProgression = null;
                graph.Orders.Add(order, orderProgression);
            }
            foreach (var order in CavalierProgressionTable.Orders)
            {
                var components = new List<BlueprintComponent>();
                foreach (var skill in CavalierProgressionTable.OrderClassSkills(order))
                {
                    var classSkill = host.Create<AddClassSkill>("$KMC_Cavalier_" + order + "_ClassSkill_" + skill);
                    classSkill.Skill = ToStat(skill);
                    components.Add(classSkill);
                }
                if (CavalierOrderPolicy.RequiresHalfling(order))
                {
                    var halfling = host.Create<PrerequisiteFeature>("$KMC_Cavalier_" + order + "_Halfling");
                    halfling.Feature = graph.HalflingRace;
                    halfling.Group = Prerequisite.GroupType.All;
                    halfling.HideInUI = false;
                    components.Add(halfling);
                }
                foreach (var other in CavalierProgressionTable.Orders.Where(value => value != order))
                {
                    var exclusive = host.Create<PrerequisiteNoFeature>("$KMC_Cavalier_" + order + "_Not" + other);
                    exclusive.Feature = graph.Orders[other];
                    exclusive.Group = Prerequisite.GroupType.All;
                    exclusive.HideInUI = true;
                    components.Add(exclusive);
                }
                graph.Orders[order].ComponentsArray = components.ToArray();
            }

            graph.OrderSelection = host.Create<BlueprintFeatureSelection>("CavalierOrderSelection");
            InitializeFeature(graph.OrderSelection, "OrderSelection", "KMC.Cavalier.Order", BorrowedIcon(graph, byId, OrderIconGuid, "the order choice"), host);
            graph.OrderSelection.IgnorePrerequisites = false;
            graph.OrderSelection.Obligatory = true;
            graph.OrderSelection.Mode = SelectionMode.Default;
            graph.OrderSelection.Group = FeatureGroup.None;
            graph.OrderSelection.Group2 = FeatureGroup.None;
            graph.OrderSelection.AllFeatures = CavalierProgressionTable.Orders.Select(order => (BlueprintFeature)graph.Orders[order]).ToArray();
            graph.OrderSelection.Features = graph.OrderSelection.AllFeatures.ToArray();
            graph.OrderSelection.ComponentsArray = new BlueprintComponent[0];

            graph.CombatSelection = CavalierCombatSelection.Build(graph, byId, host);

            // The class shows its mount as other classes show their companion. The choice itself stays with the order, which decides what can
            // be chosen; this feature only names it and gives nothing.
            graph.BondFeature = host.Create<BlueprintFeature>("CavalierMountFeature");
            InitializeFeature(graph.BondFeature, "Bond.Feature", "KMC.Cavalier.Bond", icon, host);
            graph.BondFeature.ComponentsArray = new BlueprintComponent[0];

            InitializeFeature(progression, "Progression", "KMC.Cavalier", icon, host);
            progression.Classes = new[] { characterClass };
            progression.Archetypes = new BlueprintArchetype[0];
            // As native classes: proficiencies, the order and the mount beside the class, each growing ability in one row.
            progression.UIDeterminatorsGroup = new BlueprintFeatureBase[] { graph.Proficiencies, graph.OrderSelection, graph.BondFeature };
            progression.UIGroups = new[] { Row(graph.Challenge, graph.DemandingChallenge), Row(graph.Tactician, graph.GreaterTactician, graph.MasterTactician), Row(graph.Banner, graph.GreaterBanner),
                Row(graph.Charge, graph.MightyCharge, graph.SupremeCharge, graph.TransfixingCharge) };
            progression.ExclusiveProgression = null;
            progression.ComponentsArray = new BlueprintComponent[0];
            progression.LevelEntries = Enumerable.Range(1, CavalierProgressionTable.MaximumLevel).Select(level =>
                new LevelEntry { Level = level, Features = Bound(graph, CavalierPath.Base, level).ToList() }).ToArray();

            characterClass.AssetGuid = CavalierBlueprintIds.Guid("Class");
            characterClass.LocalizedName = host.Text("KMC.Cavalier.Name");
            characterClass.LocalizedDescription = host.Text("KMC.Cavalier.Description");
            characterClass.m_Icon = icon;
            characterClass.SkillPoints = CavalierProgressionTable.SkillRanksPerLevel;
            characterClass.HitDie = DiceType.D10;
            characterClass.HideIfRestricted = false;
            characterClass.PrestigeClass = false;
            characterClass.DlcType = Kingmaker.Blueprints.Root.DlcType.None;
            characterClass.BaseAttackBonus = bab;
            characterClass.FortitudeSave = CavalierProgressionTable.Fortitude == CavalierSave.Good ? good : poor;
            characterClass.ReflexSave = CavalierProgressionTable.Reflex == CavalierSave.Good ? good : poor;
            characterClass.WillSave = CavalierProgressionTable.Will == CavalierSave.Good ? good : poor;
            characterClass.Progression = progression;
            characterClass.Spellbook = null;
            characterClass.ClassSkills = CavalierProgressionTable.BaseClassSkills.Select(ToStat).ToArray();
            characterClass.IsDivineCaster = false;
            characterClass.IsArcaneCaster = false;
            characterClass.StartingGold = fighter.StartingGold;
            characterClass.StartingItems = Clone(fighter.StartingItems);
            Clothe(graph, characterClass, fighter, byId);
            characterClass.RecommendedAttributes = new[] { StatType.Strength, StatType.Constitution, StatType.Charisma };
            characterClass.NotRecommendedAttributes = new StatType[0];
            characterClass.DefaultBuild = null;
            var noAnimalLevels = host.Create<PrerequisiteNoClassLevel>("$KMC_Cavalier_NoAnimalClassLevel");
            noAnimalLevels.CharacterClass = graph.AnimalClass;
            noAnimalLevels.Group = Prerequisite.GroupType.All;
            noAnimalLevels.HideInUI = false;
            var notPet = host.Create<CavalierNotPetPrerequisite>("$KMC_Cavalier_NotPet");
            notPet.Group = Prerequisite.GroupType.All;
            notPet.HideInUI = false;
            notPet.Text = host.Text("KMC.Cavalier.NotPet");
            characterClass.ComponentsArray = new BlueprintComponent[] { noAnimalLevels, notPet };

            CavalierGendarmeBlueprints.Build(graph, host);
            graph.Registered.Add(characterClass);
            graph.Registered.Add(progression);
            graph.Registered.Add(graph.Proficiencies);
            graph.Registered.Add(graph.OrderSelection);
            graph.Registered.Add(graph.BondFeature);
            foreach (var order in CavalierProgressionTable.Orders) graph.Registered.Add(graph.Orders[order]);
        }

        private static UIGroup Row(params BlueprintFeatureBase[] features) => new UIGroup { Features = features.ToList() };

        // A pool is named as the ability that spends it or, without one, as the feature that holds it.
        private static void PresentPools(CavalierClassGraph graph)
        {
            var icon = typeof(BlueprintAbilityResource).GetField("m_Icon", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var fact in graph.Registered.OfType<BlueprintAbility>().Concat<BlueprintUnitFact>(graph.Registered.OfType<BlueprintFeature>()))
                foreach (var pool in fact.ComponentsArray.Select(part => (part as AbilityResourceLogic)?.RequiredResource ?? (part as AddAbilityResources)?.Resource).Where(pool => !ReferenceEquals(pool, null) && pool.LocalizedName == null))
                {
                    pool.LocalizedName = (LocalizedString)DisplayNameField.GetValue(fact);
                    pool.LocalizedDescription = (LocalizedString)DescriptionField.GetValue(fact);
                    icon.SetValue(pool, fact.Icon);
                }
        }

        private static BlueprintFeatureBase Bind(CavalierClassGraph graph, CavalierGrant grant)
        {
            switch (grant)
            {
                case CavalierGrant.Proficiencies: return graph.Proficiencies;
                case CavalierGrant.OrderSelection: return graph.OrderSelection;
                case CavalierGrant.MountBond: return graph.BondFeature;
                case CavalierGrant.BaseCombatPick: return graph.CombatSelection;
                case CavalierGrant.Challenge: return graph.Challenge;
                case CavalierGrant.CavaliersCharge: return graph.Charge;
                case CavalierGrant.DemandingChallenge: return graph.DemandingChallenge;
                case CavalierGrant.TacticianSelection: return graph.Tactician;
                case CavalierGrant.GreaterTactician: return graph.GreaterTactician;
                case CavalierGrant.MasterTactician: return graph.MasterTactician;
                case CavalierGrant.Banner: return graph.Banner;
                case CavalierGrant.GreaterBanner: return graph.GreaterBanner;
                case CavalierGrant.MightyCharge: return graph.MightyCharge;
                case CavalierGrant.SupremeCharge: return graph.SupremeCharge;
                case CavalierGrant.TransfixingCharge: return graph.TransfixingCharge;
                // One class entry follows one path, so both share the one selection.
                case CavalierGrant.GendarmeCombatPick: return graph.CombatSelection;
                default: throw new InvalidOperationException("The Cavalier grant " + grant + " is not implemented in this build.");
            }
        }

        // What the class itself binds at one level of one path, in order.
        internal static IEnumerable<BlueprintFeatureBase> Bound(CavalierClassGraph graph, CavalierPath path, int level) =>
            CavalierProgressionTable.BoundGrants(path, level).SelectMany(grant => BindAll(graph, grant));

        // Each Tactician tier grants its own feature and one more pick from the shared Tactician selection (levels 1, 9 and 17).
        private static IEnumerable<BlueprintFeatureBase> BindAll(CavalierClassGraph graph, CavalierGrant grant)
        {
            yield return Bind(graph, grant);
            if (grant == CavalierGrant.TacticianSelection || grant == CavalierGrant.GreaterTactician || grant == CavalierGrant.MasterTactician)
                yield return graph.TacticianSelection;
        }

        internal static void InitializeFeature(BlueprintFeature feature, string key, string textKey, UnityEngine.Sprite icon, CavalierBlueprintHost host)
        {
            feature.AssetGuid = CavalierBlueprintIds.Guid(key);
            feature.Groups = new FeatureGroup[0];
            feature.Ranks = 1;
            feature.ReapplyOnLevelUp = false;
            feature.IsClassFeature = true;
            feature.HideInUI = false;
            feature.HideInCharacterSheetAndLevelUp = false;
            feature.HideNotAvailibleInUI = false;
            feature.DlcType = Kingmaker.Blueprints.Root.DlcType.None;
            DisplayNameField.SetValue(feature, host.Text(textKey + ".Name"));
            DescriptionField.SetValue(feature, host.Text(textKey + ".Description"));
            IconField.SetValue(feature, icon);
        }

        internal static void SetIcon(BlueprintUnitFact fact, UnityEngine.Sprite icon) => IconField.SetValue(fact, icon);

        internal static void Rename(BlueprintUnitFact fact, LocalizedString name) => DisplayNameField.SetValue(fact, name);

        internal static void Describe(BlueprintUnitFact fact, LocalizedString description) => DescriptionField.SetValue(fact, description);

        // Name, description and icon of a Cavalier fact that is not a feature (the Challenge ability and mark).
        internal static void Present(BlueprintUnitFact fact, string textKey, UnityEngine.Sprite icon, CavalierBlueprintHost host)
        {
            DisplayNameField.SetValue(fact, host.Text(textKey + ".Name"));
            DescriptionField.SetValue(fact, host.Text(textKey + ".Description"));
            IconField.SetValue(fact, icon);
        }

        // The icon of a native fact (no native class has one). A missing donor leaves the fact without an icon and is reported; never a
        // registration refusal.
        internal static UnityEngine.Sprite BorrowedIcon(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, string guid, string what)
        {
            byId.TryGetValue(guid, out var donor);
            var icon = (donor as BlueprintUnitFact)?.Icon;
            if (ReferenceEquals(icon, null)) graph.Warnings.Add("the native fact " + guid + " has no icon to borrow; " + what + " shows none");
            return icon;
        }

        // The effect a native buff shows on its bearer, or a native ability shows on its caster (or on each unit it reaches), in a link of our
        // own. A missing donor or effect leaves an empty link and is reported; never a registration refusal.
        internal static PrefabLink BorrowedFx(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, string guid, string what, bool onTargets = false)
        {
            byId.TryGetValue(guid, out var donor);
            var link = (donor as BlueprintBuff)?.FxOnStart ??
                (donor as BlueprintAbility)?.ComponentsArray?.OfType<AbilitySpawnFx>().FirstOrDefault(part => part.UsesSelectedTarget == onTargets)?.PrefabLink;
            if (string.IsNullOrEmpty(link?.AssetId)) graph.Warnings.Add("the native fact " + guid + " has no effect to borrow; " + what + " shows none");
            return new PrefabLink { AssetId = link?.AssetId };
        }

        // The effect stays on the buff's bearer for as long as its asset plays, at most until the buff ends.
        internal static void ShowOn(BlueprintBuff buff, PrefabLink fx)
        {
            buff.FxOnStart = fx;
            buff.ResourceAssetIds = FxIds(fx);
        }

        // Shown once, as the ability takes effect. The anchor is the caster or the chosen target: these abilities apply their effect
        // themselves, so the native spawn on each reached unit never runs for them.
        internal static void ShowOnUse(BlueprintAbility ability, string name, PrefabLink fx, AbilitySpawnFxAnchor anchor, CavalierBlueprintHost host)
        {
            var spawn = host.Create<AbilitySpawnFx>(name);
            spawn.PrefabLink = fx;
            spawn.Time = AbilitySpawnFxTime.OnStart;
            spawn.Anchor = anchor;
            spawn.PositionAnchor = AbilitySpawnFxAnchor.None;
            spawn.OrientationAnchor = AbilitySpawnFxAnchor.None;
            ability.ComponentsArray = ability.ComponentsArray.Concat(new BlueprintComponent[] { spawn }).ToArray();
        }

        // What the engine loads ahead of use.
        internal static string[] FxIds(params PrefabLink[] effects) => effects.Select(fx => fx.AssetId).Where(id => !string.IsNullOrEmpty(id)).ToArray();

        // Hides a buff the player already sees through its toggle or effect. False when the native flag is unavailable.
        internal static bool Hide(BlueprintBuff buff)
        {
            var flags = typeof(BlueprintBuff).GetField("m_Flags", BindingFlags.Instance | BindingFlags.NonPublic);
            if (flags != null && flags.FieldType.IsEnum) flags.SetValue(buff, Enum.Parse(flags.FieldType, "HiddenInUi"));
            return buff.IsHiddenInUI;
        }

        // A share buff or variant presented exactly as the native feat it carries (its own localized name, description and icon).
        internal static void PresentAs(BlueprintUnitFact fact, BlueprintUnitFact feat)
        {
            DisplayNameField.SetValue(fact, DisplayNameField.GetValue(feat));
            DescriptionField.SetValue(fact, DescriptionField.GetValue(feat));
            IconField.SetValue(fact, IconField.GetValue(feat));
        }

        // The graph's own contract, checked before the first write and again against the library after the last.
        internal static void Validate(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all)
        {
            var problems = new List<string>();
            void Need(bool ok, string text) { if (!ok) problems.Add(text); }
            var c = graph?.Class;
            Need(c != null && graph.Progression != null && graph.Proficiencies != null && graph.OrderSelection != null && graph.Orders.Count == 6, "graph incomplete");
            if (problems.Count == 0)
            {
                Need(c.HitDie == DiceType.D10 && c.SkillPoints == 4 && !c.PrestigeClass && c.Spellbook == null, "class numbers");
                Need(!graph.OrderSelection.IgnorePrerequisites && graph.OrderSelection.Mode == SelectionMode.Default, "order prerequisites honored");
                Need(ReferenceEquals(c.Progression, graph.Progression) && graph.Progression.Classes.Length == 1 && ReferenceEquals(graph.Progression.Classes[0], c), "class progression link");
                Need(c.ClassSkills.SequenceEqual(CavalierProgressionTable.BaseClassSkills.Select(ToStat)), "base class skills");
                Need(ReferenceEquals(c.FortitudeSave, c.ReflexSave) == false && ReferenceEquals(c.ReflexSave, c.WillSave), "save progressions");
                // The bond adds a third: the class-level union of the order rules (first level only).
                Need(c.ComponentsArray.Length == 3 && c.ComponentsArray[0] is PrerequisiteNoClassLevel noAnimal && ReferenceEquals(noAnimal.CharacterClass, graph.AnimalClass) &&
                    c.ComponentsArray[1] is CavalierNotPetPrerequisite && c.ComponentsArray[2] is CavalierExistingPetPrerequisite orderPath && orderPath.AllowNone && orderPath.AnyPet &&
                    ReferenceEquals(orderPath.RequiredRank, graph.Bond?.LevelRank) && ReferenceEquals(orderPath.PassesWithLevelsIn, c), "pet exclusion and an order path for every first-level candidate");
                Need(CavalierGendarmeBlueprints.Shape(graph), "the gendarme is the only archetype and turns the base path into its own");
                var grantedFacts = graph.Proficiencies.ComponentsArray.OfType<AddFacts>().ToArray();
                Need(graph.ProficiencyDonors != null && graph.ProficiencyDonors.Length == 6 && grantedFacts.Length == 1 && grantedFacts[0].Facts != null &&
                    grantedFacts[0].Facts.Length == 6 && grantedFacts[0].Facts.Zip(graph.ProficiencyDonors, ReferenceEquals).All(same => same), "proficiencies grant exactly the six donors");
                Need(graph.Progression.LevelEntries.Length == CavalierProgressionTable.MaximumLevel, "twenty level entries");
                Need(!ReferenceEquals(graph.Charge, null) && graph.Charge.AssetGuid == CavalierBlueprintIds.Guid("Charge.Feature") &&
                    graph.Charge.IsClassFeature && graph.Charge.Ranks == 1 && graph.Charge.ComponentsArray.Length == 0, "Cavalier's Charge");
                Need(ChallengeShape(graph), "the Challenge feature, ability, resource and mark");
                Need(CavalierTacticianBlueprints.Shape(graph), "the Tactician tiers, selection, pool, both forms, variants and share buffs");
                Need(CavalierBannerBlueprints.Shape(graph), "the Banner feature, aura, 60-foot area and member effect, and Greater Banner");
                Need(CavalierMightyBlueprints.Shape(graph), "Mighty Charge and its two exclusive preference toggles");
                Need(CavalierCombatSelection.Shape(graph), "the class's own combat feat choice asks the fighter's");
                Need(CavalierCapstoneBlueprints.Shape(graph), "Supreme Charge, its native conditions and Transfixing Charge");
                for (var level = 1; level <= CavalierProgressionTable.MaximumLevel && problems.Count == 0; level++)
                {
                    var entry = graph.Progression.LevelEntries[level - 1];
                    var expected = Bound(graph, CavalierPath.Base, level).ToArray();
                    Need(entry.Level == level && entry.Features.Count == expected.Length && entry.Features.Zip(expected, ReferenceEquals).All(same => same), "level " + level + " entry");
                }
                Need(graph.OrderSelection.Obligatory && graph.OrderSelection.AllFeatures.Length == 6 &&
                    CavalierProgressionTable.Orders.Select((order, index) => ReferenceEquals(graph.OrderSelection.AllFeatures[index], graph.Orders[order])).All(same => same) &&
                    graph.OrderSelection.Features.Length == 6 && graph.OrderSelection.Features.Zip(graph.OrderSelection.AllFeatures, ReferenceEquals).All(same => same), "order selection holds exactly the six orders");
                foreach (var order in CavalierProgressionTable.Orders)
                {
                    var feature = graph.Orders[order];
                    var skills = feature.ComponentsArray.OfType<AddClassSkill>().Select(value => value.Skill).ToArray();
                    var exclusions = feature.ComponentsArray.OfType<PrerequisiteNoFeature>().Select(value => value.Feature).ToArray();
                    var halfling = feature.ComponentsArray.OfType<PrerequisiteFeature>().ToArray();
                    Need(skills.SequenceEqual(CavalierProgressionTable.OrderClassSkills(order).Select(ToStat)), order + " class skills");
                    var others = CavalierProgressionTable.Orders.Where(value => value != order).Select(value => (BlueprintFeature)graph.Orders[value]).ToArray();
                    Need(exclusions.Length == 5 && others.All(other => exclusions.Count(target => ReferenceEquals(target, other)) == 1), order + " excludes exactly the other five orders");
                    Need(CavalierOrderPolicy.RequiresHalfling(order) ? halfling.Length == 1 && ReferenceEquals(halfling[0].Feature, graph.HalflingRace) : halfling.Length == 0, order + " race rule");
                    Need(feature.Classes.Length == 1 && ReferenceEquals(feature.Classes[0], c), order + " progression of this class");
                }
                if (problems.Count == 0) CavalierBondBlueprints.Validate(graph, problems);
                if (problems.Count == 0) CavalierOrderBlueprints.Validate(graph, problems);
            }
            if (byId != null)
            {
                var counts = ListCounts(graph, all);
                foreach (var blueprint in graph.Registered)
                    Need(byId.TryGetValue(blueprint.AssetGuid, out var held) && ReferenceEquals(held, blueprint) && counts[blueprint.AssetGuid].Key == 1 && counts[blueprint.AssetGuid].Value == 1,
                        "library holds " + blueprint.AssetGuid + " once, and nothing else carries that identity");
                Need(CavalierBlueprintIds.Reserved.All(identity => !byId.TryGetValue(identity.Guid, out var held) || !graph.Registered.Any(item => ReferenceEquals(item, held))), "reserved identities stay unregistered");
                // Every native blueprint the graph references still resolves to itself under its own identity (a save names it).
                var natives = new BlueprintScriptableObject[] { graph.Class?.BaseAttackBonus, graph.Class?.FortitudeSave, graph.Class?.ReflexSave, graph.Class?.WillSave,
                    graph.AnimalClass, graph.CombatPick, graph.HalflingRace, graph.Stunned, graph.Staggered }
                    .Concat(graph.ProficiencyDonors ?? new BlueprintFeature[0]).Concat((graph.TeamworkFeats ?? new BlueprintFeature[0]).Where(feat => !ReferenceEquals(feat, null))).ToArray();

                Need(natives.All(native => !ReferenceEquals(native, null) && byId.TryGetValue(native.AssetGuid ?? "", out var held) && ReferenceEquals(held, native)),
                    "every referenced native blueprint resolves to itself in the library");
                Need(graph.Registered.Count == ExpectedActive(graph).Count() &&
                    graph.Registered.Select(item => item.AssetGuid).OrderBy(item => item, StringComparer.Ordinal)
                        .SequenceEqual(ExpectedActive(graph).OrderBy(item => item, StringComparer.Ordinal)), "active identities registered");
            }
            if (problems.Count > 0) throw new InvalidOperationException("The Cavalier class graph failed self-validation: " + string.Join("; ", problems) + ".");
        }

        // The active identities this graph registers: all of them, except the bond's Riding Dog when the KMC Riding Dog is missing
        // (the class then registers without it and is not offered).
        // The Challenge contract: the level 1 feature grants the swift ability and restores the resource; the ability spends exactly
        // one use through the native resource logic; the mark is one buff per source; the resource is derived from the Cavalier level.
        internal static bool ChallengeShape(CavalierClassGraph graph)
        {
            var feature = graph.Challenge;
            var ability = graph.ChallengeAbility;
            var resource = graph.ChallengeResource;
            var mark = graph.ChallengeMark;
            var demanding = graph.DemandingChallenge;
            if (feature == null || ability == null || resource == null || mark == null || demanding == null) return false;
            var markHandlers = (mark.ComponentsArray ?? new BlueprintComponent[0]).OfType<CavalierChallengeMark>().ToArray();
            var components = feature.ComponentsArray ?? new BlueprintComponent[0];
            var facts = components.OfType<AddFacts>().ToArray();
            var restores = components.OfType<AddAbilityResources>().ToArray();
            var bonuses = components.OfType<CavalierChallengeBonus>().ToArray();
            var logic = (ability.ComponentsArray ?? new BlueprintComponent[0]).OfType<CavalierChallengeLogic>().ToArray();
            var spends = (ability.ComponentsArray ?? new BlueprintComponent[0]).OfType<AbilityResourceLogic>().ToArray();
            return components.Length == 3 && facts.Length == 1 && facts[0].Facts.Length == 1 && ReferenceEquals(facts[0].Facts[0], ability) &&
                restores.Length == 1 && ReferenceEquals(restores[0].Resource, resource) && restores[0].RestoreAmount &&
                bonuses.Length == 1 && ReferenceEquals(bonuses[0].Mark, mark) && ReferenceEquals(bonuses[0].CavalierClass, graph.Class) &&
                ability.ComponentsArray.Length == 3 && ability.ComponentsArray.OfType<AbilitySpawnFx>().Count() == 1 && logic.Length == 1 && ReferenceEquals(logic[0].Mark, mark) &&
                spends.Length == 1 && ReferenceEquals(spends[0].RequiredResource, resource) && spends[0].IsSpendResource && spends[0].Amount == 1 &&
                !spends[0].CostIsCustom && (spends[0].ResourceCostIncreasingFacts == null || spends[0].ResourceCostIncreasingFacts.Count == 0) &&
                ability.ActionType == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Swift && ability.CanTargetEnemies && !ability.CanTargetFriends &&
                !ability.CanTargetSelf && !ability.CanTargetPoint && mark.Stacking == StackingType.Stack &&
                markHandlers.Length == 1 && ReferenceEquals(markHandlers[0].DemandingFeature, demanding) &&
                ReferenceEquals(markHandlers[0].CavalierClass, graph.Class) && demanding.AssetGuid == CavalierBlueprintIds.Guid("DemandingChallenge.Feature") &&
                graph.Progression.LevelEntries.All(entry => entry.Features.Count(item => ReferenceEquals(item, demanding)) == (entry.Level == 12 ? 1 : 0)) &&
                Enumerable.Range(1, CavalierProgressionTable.MaximumLevel).Count(level =>
                    graph.Progression.LevelEntries[level - 1].Features.Any(item => ReferenceEquals(item, feature))) == 1 &&
                graph.Progression.LevelEntries[0].Features.Any(item => ReferenceEquals(item, feature));
        }

        internal static IEnumerable<string> ExpectedActive(CavalierClassGraph graph)
        {
            var dog = CavalierBlueprintIds.Guid("Bond.RidingDog");
            var horse = CavalierBlueprintIds.Guid("Bond.Horse");
            var bonded = graph != null && graph.Bond != null;
            var favored = new[] { CavalierBlueprintIds.Guid("FavoredClass.Progression"), CavalierBlueprintIds.Guid("FavoredClass.Selection") };
            return CavalierBlueprintIds.Active.Select(identity => identity.Guid).Where(guid =>
                (guid != dog || !bonded || !ReferenceEquals(graph.BondRidingDog, null)) && (guid != horse || !bonded || !ReferenceEquals(graph.BondHorse, null)) &&
                (Array.IndexOf(favored, guid) < 0 || graph == null || !ReferenceEquals(graph.FavoredClass, null)));
        }

        // One pass over the canonical list: for each registered identity, how many entries are that very object and how many carry
        // that identity at all.
        private static Dictionary<string, KeyValuePair<int, int>> ListCounts(CavalierClassGraph graph, IList<BlueprintScriptableObject> all)
        {
            var mine = graph.Registered.ToDictionary(blueprint => blueprint.AssetGuid, blueprint => blueprint, StringComparer.Ordinal);
            var same = mine.Keys.ToDictionary(guid => guid, guid => 0, StringComparer.Ordinal);
            var carrying = mine.Keys.ToDictionary(guid => guid, guid => 0, StringComparer.Ordinal);
            foreach (var item in all)
            {
                var guid = ReferenceEquals(item, null) ? null : item.AssetGuid;
                if (guid == null || !mine.TryGetValue(guid, out var expected)) continue;
                carrying[guid]++;
                if (ReferenceEquals(item, expected)) same[guid]++;
            }
            return mine.Keys.ToDictionary(guid => guid, guid => new KeyValuePair<int, int>(same[guid], carrying[guid]), StringComparer.Ordinal);
        }

        // One pass over the canonical list for every Cavalier identity (active and reserved), so the identity checks cost one
        // list scan however many identities there are.
        private static Dictionary<string, BlueprintScriptableObject> ListIndex(IList<BlueprintScriptableObject> all)
        {
            var wanted = new HashSet<string>(CavalierBlueprintIds.All.Select(identity => identity.Guid), StringComparer.Ordinal);
            var index = new Dictionary<string, BlueprintScriptableObject>(StringComparer.Ordinal);
            foreach (var item in all)
            {
                var guid = ReferenceEquals(item, null) ? null : item.AssetGuid;
                if (guid != null && wanted.Contains(guid) && !index.ContainsKey(guid)) index.Add(guid, item);
            }
            return index;
        }

        private static BlueprintScriptableObject Holder(IDictionary<string, BlueprintScriptableObject> byId, Dictionary<string, BlueprintScriptableObject> listIndex, CavalierBlueprintId identity)
        {
            byId.TryGetValue(identity.Guid, out var holder);
            if (!ReferenceEquals(holder, null)) return holder;
            listIndex.TryGetValue(identity.Guid, out holder);
            return holder;
        }

        private static void RequireAbsent(IDictionary<string, BlueprintScriptableObject> byId, Dictionary<string, BlueprintScriptableObject> listIndex, CavalierBlueprintId identity, CavalierBlueprintHost host)
        {
            var holder = Holder(byId, listIndex, identity);
            if (ReferenceEquals(holder, null)) return;
            throw new InvalidOperationException("Cavalier was not registered: its identity " + identity.Key + " (" + identity.Guid +
                ") is already held by " + holder.GetType().Name + " '" + host.NameOf(holder) + "'. Another mod or an earlier initialization in this process uses it; " +
                "nothing was changed. Remove the conflicting mod or restart the game.");
        }

        internal static T Require<T>(IDictionary<string, BlueprintScriptableObject> byId, string guid, string role, CavalierBlueprintHost host, CavalierClassGraph graph)
            where T : BlueprintScriptableObject
        {
            if (!byId.TryGetValue(guid, out var value) || ReferenceEquals(value, null))
                throw new InvalidOperationException("Cavalier was not registered: the required native " + role + " " + guid + " is missing; nothing was changed.");
            // The object must carry the identity it is found under: a save names the object's own GUID.
            if (!string.Equals(value.AssetGuid, guid, StringComparison.Ordinal))
                throw new InvalidOperationException("Cavalier was not registered: the native " + role + " found under " + guid + " carries the identity " + value.AssetGuid + "; nothing was changed.");
            if (!(value is T typed) || value.GetType() != typeof(T))
                throw new InvalidOperationException("Cavalier was not registered: the native " + role + " " + guid + " is a " + value.GetType().Name + ", not a " + typeof(T).Name + "; nothing was changed.");
            graph.NativeInputs.Add(role + "=" + guid + "/" + host.NameOf(value));
            return typed;
        }

        // Weapons each family must include (and the simple family must not include a martial witness), so a donor that grants only
        // part of a family is refused.
        internal static readonly Kingmaker.Enums.WeaponCategory[] SimpleWeaponWitnesses =
        {
            Kingmaker.Enums.WeaponCategory.Dagger, Kingmaker.Enums.WeaponCategory.Club, Kingmaker.Enums.WeaponCategory.Quarterstaff,
            Kingmaker.Enums.WeaponCategory.Spear, Kingmaker.Enums.WeaponCategory.LightCrossbow, Kingmaker.Enums.WeaponCategory.HeavyCrossbow
        };
        internal static readonly Kingmaker.Enums.WeaponCategory[] MartialWeaponWitnesses =
        {
            Kingmaker.Enums.WeaponCategory.Longsword, Kingmaker.Enums.WeaponCategory.Greatsword, Kingmaker.Enums.WeaponCategory.Scimitar,
            Kingmaker.Enums.WeaponCategory.Longbow, Kingmaker.Enums.WeaponCategory.Shortbow
        };

        private static BlueprintFeature RequireProficiency(IDictionary<string, BlueprintScriptableObject> byId, string guid, string role, ArmorProficiencyGroup[] armor,
            CavalierBlueprintHost host, CavalierClassGraph graph, Kingmaker.Enums.WeaponCategory[] weapons = null)
        {
            var feature = Require<BlueprintFeature>(byId, guid, role, host, graph);
            // Only for the registration log: a malformed donor is a DonorProblems entry (offer refused), never a registration fault.
            ArmorProficiencyGroup[] granted = new ArmorProficiencyGroup[0]; Kingmaker.Enums.WeaponCategory[] weaponGrants = new Kingmaker.Enums.WeaponCategory[0];
            try { ProficiencyFits(feature, armor, weapons, out granted, out weaponGrants); } catch (Exception) { }
            // The full grant goes into the registration log, so the first game run records what each donor actually grants.
            graph.NativeInputs[graph.NativeInputs.Count - 1] += " grants armor [" + string.Join(",", granted) + "] weapons [" + string.Join(",", weaponGrants) + "]";
            // Accepted foreign proficiency extensions are recorded with their contents (a later mod version that widens one shows here).
            var extensions = (feature.ComponentsArray ?? new BlueprintComponent[0]).Where(component => CavalierProficiencyExtensions.Admits(component, armor)).Select(CavalierProficiencyExtensions.Describe).ToArray();
            if (extensions.Length > 0) graph.NativeInputs[graph.NativeInputs.Count - 1] += " extensions [" + string.Join("; ", extensions) + "]";
            return feature;
        }

        // What each of the six donors must grant, in donor order (simple, martial, light, medium, heavy, shields).
        private static readonly ArmorProficiencyGroup[][] DonorArmor =
        {
            null, null, new[] { ArmorProficiencyGroup.Light }, new[] { ArmorProficiencyGroup.Medium }, new[] { ArmorProficiencyGroup.Heavy },
            new[] { ArmorProficiencyGroup.Buckler, ArmorProficiencyGroup.LightShield, ArmorProficiencyGroup.HeavyShield }
        };
        private static readonly Kingmaker.Enums.WeaponCategory[][] DonorWeapons = { SimpleWeaponWitnesses, MartialWeaponWitnesses, null, null, null, null };

        // Armor features grant exactly their groups; weapon features grant every witness (simple: no martial witness); none grants
        // tower shields.
        internal static bool ProficiencyFits(BlueprintFeature feature, ArmorProficiencyGroup[] armor, Kingmaker.Enums.WeaponCategory[] weapons,
            out ArmorProficiencyGroup[] granted, out Kingmaker.Enums.WeaponCategory[] weaponGrants)
        {
            var components = feature.ComponentsArray ?? new BlueprintComponent[0];
            var grants = components.OfType<AddProficiencies>().ToArray();
            // A donor that also grants other facts (an AddFacts or AddFeature component, for example a tower shield proficiency)
            // would hand those to the Cavalier too.
            // The Cavalier receives the whole donor, so the donor may carry only its proficiency grants, prerequisites (which grant
            // nothing), an AddFacts that grants nothing, and the verified proficiency extensions other mods add to the shared feature
            // (CavalierProficiencyExtensions). Anything else (a class skill, another fact, a feature) is refused.
            var grantsOther = components.Any(component => !ReferenceEquals(component, null) && !(component is AddProficiencies) && !(component is Prerequisite) &&
                !(component is AddFacts addFacts && (addFacts.Facts == null || addFacts.Facts.All(fact => ReferenceEquals(fact, null)))) &&
                !CavalierProficiencyExtensions.Admits(component, armor));
            granted = grants.SelectMany(value => value.ArmorProficiencies ?? new ArmorProficiencyGroup[0]).Distinct().OrderBy(value => value).ToArray();
            weaponGrants = grants.SelectMany(value => value.WeaponProficiencies ?? new Kingmaker.Enums.WeaponCategory[0]).Distinct().ToArray();
            var armorGranted = granted; var weaponsGranted = weaponGrants;
            return grants.Length > 0 && !grantsOther && !granted.Contains(ArmorProficiencyGroup.TowerShield) && (armor == null
                ? granted.Length == 0 && weapons != null && weapons.All(weaponsGranted.Contains) &&
                  (!ReferenceEquals(weapons, SimpleWeaponWitnesses) || !MartialWeaponWitnesses.Any(weaponsGranted.Contains))
                : armor.All(armorGranted.Contains) && armorGranted.All(armor.Contains) && weaponsGranted.Length == 0);
        }

        // What the borrowed blueprints hold that the class cannot offer, recomputed from the live library: the six proficiency
        // donors' grants (and any component that would grant more), the BAB and save tables, the combat pick, the halfling race
        // and the fighter's kit. Empty when the class may be offered.
        internal static List<string> DonorProblems(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId)
        {
            var problems = new List<string>();
            try
            {
                string[] roles = { "simple weapon", "martial weapon", "light armor", "medium armor", "heavy armor", "shield" };
                for (var index = 0; index < 6; index++)
                {
                    var donor = graph.ProficiencyDonors?[index];
                    if (ReferenceEquals(donor, null)) { problems.Add("the " + roles[index] + " proficiency donor is missing"); continue; }
                    if (!ProficiencyFits(donor, DonorArmor[index], DonorWeapons[index], out var armor, out var weapons))
                        problems.Add("the " + roles[index] + " proficiency " + donor.AssetGuid + " grants armor [" + string.Join(",", armor) + "] weapons [" + string.Join(",", weapons) +
                            "] with components [" + string.Join(",", (donor.ComponentsArray ?? new BlueprintComponent[0]).Select(component => ReferenceEquals(component, null) ? "null" : component.GetType().Name)) + "]");
                }
                var c = graph.Class;
                if (!Matches(c.BaseAttackBonus, CavalierProgressionTable.BaseAttackBonus) || !Matches(c.FortitudeSave, CavalierProgressionTable.GoodSave) ||
                    !Matches(c.ReflexSave, CavalierProgressionTable.PoorSave) || !Matches(c.WillSave, CavalierProgressionTable.PoorSave))
                    problems.Add("a BAB or save table differs from the charter at some level 1-20");
                var pick = graph.CombatPick;
                if (!CombatPickFits(pick) || pick.AllFeatures.Any(feature => !byId.TryGetValue(feature.AssetGuid ?? "", out var held) || !ReferenceEquals(held, feature)) ||
                    !pick.AllFeatures.Any(feature => feature.Groups != null && feature.Groups.Contains(FeatureGroup.CombatFeat) && feature.DlcType == Kingmaker.Blueprints.Root.DlcType.None))
                    problems.Add("the combat pick " + CombatPickGuid + " offers no resolvable base-game combat feat with prerequisites honored");
                if (graph.HalflingRace.RaceId != Kingmaker.Blueprints.Race.Halfling) problems.Add("the race " + HalflingRaceGuid + " is " + graph.HalflingRace.RaceId + ", not the halfling");
                var fighter = graph.Fighter;
                if (ReferenceEquals(fighter, null) || !ReferenceEquals(fighter.BaseAttackBonus, c.BaseAttackBonus) || !ReferenceEquals(fighter.FortitudeSave, c.FortitudeSave) ||
                    !ReferenceEquals(fighter.ReflexSave, c.ReflexSave) || !ReferenceEquals(fighter.WillSave, c.WillSave))
                    problems.Add("the class " + FighterClassGuid + " is not the fighter (its tables differ)");
                if (c.StartingItems == null || c.StartingItems.Length == 0 || c.StartingItems.Any(item => ReferenceEquals(item, null) || !byId.TryGetValue(item.AssetGuid ?? "", out var held) || !ReferenceEquals(held, item)))
                    problems.Add("the starting kit is empty or names an item the library does not hold");
            }
            catch (Exception exception) { problems.Add("the borrowed blueprints could not be checked (" + exception.Message + ")"); }
            problems.AddRange(CavalierBondBlueprints.Problems(graph));
            if (byId != null) problems.AddRange(CavalierTacticianBlueprints.Problems(graph, byId));
            return problems;
        }

        // The fighter's combat choice: non-empty, no null entry, at least one combat feat, and the selection itself in the combat
        // feat group (Group or Group2).
        internal static bool CombatPickFits(BlueprintFeatureSelection selection) =>
            selection?.AllFeatures != null && selection.AllFeatures.Length > 0 && selection.AllFeatures.All(feature => !ReferenceEquals(feature, null)) &&
            selection.AllFeatures.Any(feature => feature.Groups != null && feature.Groups.Contains(FeatureGroup.CombatFeat)) &&
            (selection.Group == FeatureGroup.CombatFeat || selection.Group2 == FeatureGroup.CombatFeat) && !selection.IgnorePrerequisites;

        private static bool Matches(BlueprintStatProgression table, Func<int, int> expected) =>
            table?.Bonuses != null && table.Bonuses.Length > CavalierProgressionTable.MaximumLevel &&
            Enumerable.Range(1, CavalierProgressionTable.MaximumLevel).All(level => table.Bonuses[level] == expected(level));

        // The outfit the owner chose, or the Fighter's clothes and colors, all of them, when the game does not know one of its parts. A part
        // is only looked up here, never loaded, and a link that a class already holds is used itself (CavalierOutfitPhoto.Link says why).
        private static void Clothe(CavalierClassGraph graph, BlueprintCharacterClass characterClass, BlueprintCharacterClass fighter, IDictionary<string, BlueprintScriptableObject> byId)
        {
            var outfit = CavalierOutfitPhoto.Chosen;
            var known = ResourcesLibrary.LibraryObject?.ResourceNamesByAssetId;
            var missing = outfit.Male.Concat(outfit.Female).FirstOrDefault(id => known == null || !known.ContainsKey(id));
            if (missing != null)
            {
                characterClass.PrimaryColor = fighter.PrimaryColor;
                characterClass.SecondaryColor = fighter.SecondaryColor;
                characterClass.EquipmentEntities = Clone(fighter.EquipmentEntities);
                characterClass.MaleEquipmentEntities = Clone(fighter.MaleEquipmentEntities);
                characterClass.FemaleEquipmentEntities = Clone(fighter.FemaleEquipmentEntities);
                graph.NativeInputs.Add("outfit=the Fighter's (the game has no equipment entity " + missing + ")");
                return;
            }
            var held = byId.Values.OfType<BlueprintCharacterClass>().SelectMany(item => Clone(item.MaleEquipmentEntities).Concat(Clone(item.FemaleEquipmentEntities))).Where(link => link != null).ToArray();
            Func<string, EquipmentEntityLink> part = id => held.FirstOrDefault(link => link.AssetId == id) ?? new EquipmentEntityLink { AssetId = id };
            characterClass.PrimaryColor = outfit.Primary;
            characterClass.SecondaryColor = outfit.Secondary;
            characterClass.EquipmentEntities = new KingmakerEquipmentEntity[0];
            characterClass.MaleEquipmentEntities = outfit.Male.Select(part).ToArray();
            characterClass.FemaleEquipmentEntities = outfit.Female.Select(part).ToArray();
            graph.NativeInputs.Add("outfit=" + outfit.Name);
        }

        private static T[] Clone<T>(T[] value) => value == null ? new T[0] : (T[])value.Clone();

        internal static FieldInfo ResolveField(Type declaringType, string name, int token, Type fieldType)
        {
            var field = declaringType.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null || field.MetadataToken != token || field.FieldType != fieldType)
                throw new MissingFieldException(declaringType.FullName, name + " exact token " + token.ToString("X8"));
            return field;
        }
    }

    // A pet never takes a Cavalier level (charter C01A-2). The native PrerequisiteNoClassLevel(animal) beside it is the
    // Gunslinger fix and the vanilla player-class rule; this one also covers a pet levelled without animal levels (Call of the
    // Wild's level-up screen for companions, or another mod's pet class).
    internal sealed class CavalierNotPetPrerequisite : Prerequisite
    {
        public LocalizedString Text;

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state) =>
            CavalierClassEligibility.MayTakeLevel(unit.IsPet);

        public override string GetUIText() => Text == null ? "Not an animal companion" : (string)Text;
    }
}
