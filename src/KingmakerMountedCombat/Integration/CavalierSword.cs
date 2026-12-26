using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 05A, Order of the Sword: the mounted Challenge bonus (1), By My Honor (2), Mounted Mastery and the bonus mounted
    // feat (8) and Knight's Challenge (15), an ordinary Challenge mark paid from its own daily pool.
    internal static class CavalierSwordBlueprints
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = Text();

        // Native donors of the icons: True Strike, Command (Aura of Justice), Bull's Strength, Challenge Evil and the three save feats.
        internal const string ChallengeIconGuid = "2c38da66e5a599347ac95b3294acbe00";
        internal const string HonorIconGuid = "9f13fdd044ccb8a439f27417481cb00e";
        internal const string MasteryIconGuid = "4c3d08935262b6544ae97599b3a9556d";
        internal const string KnightsIconGuid = "57aae1aa36b8022479e1cd39f3a85ef9";
        internal static readonly string[] SaveIconGuids = { "79042cb55f030614ea29956177977c52", "15e7da6645a7f3d41bdad7c8c4b9de1e", "175d1577bb6c9a04baf88eec99c66334" };

        private static Dictionary<string, string> Text()
        {
            var text = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "KMC.Cavalier.Sword.Challenge.Name", "Challenge: Order of the Sword" },
                { "KMC.Cavalier.Sword.Challenge.Description", "While riding his mount, the cavalier gains a +1 morale bonus on attack rolls against the target of his challenge. This bonus increases by 1 at 4th level and every four levels thereafter." },
                { "KMC.Cavalier.Sword.Honor.Name", "By My Honor" },
                { "KMC.Cavalier.Sword.Honor.Description", "At 2nd level, the cavalier selects one alignment and one saving throw. He gains a +2 morale bonus on that saving throw while his alignment is the selected one." },
                { "KMC.Cavalier.Sword.HonorAlignment.Name", "By My Honor: Alignment" },
                { "KMC.Cavalier.Sword.HonorAlignment.Description", "The cavalier selects an alignment to uphold. It can differ from his current alignment, but By My Honor grants its bonus only while the two are the same." },
                { "KMC.Cavalier.Sword.HonorSave.Name", "By My Honor: Saving Throw" },
                { "KMC.Cavalier.Sword.HonorSave.Description", "The cavalier selects the saving throw that gains the +2 morale bonus of By My Honor." },
                { "KMC.Cavalier.Sword.Mastery.Name", "Mounted Mastery" },
                { "KMC.Cavalier.Sword.Mastery.Description", "At 8th level, when the cavalier charges while mounted, he adds his mount's Strength modifier to the damage of his first melee attack against the target of the charge. This damage is multiplied on a critical hit. He also gains a bonus mounted feat." },
                { "KMC.Cavalier.Sword.Knights.Name", "Knight's Challenge" },
                { "KMC.Cavalier.Sword.Knights.Description", "At 15th level, once per day as a swift action, the cavalier can issue a challenge without expending a daily use of Challenge. In addition to the effects of Challenge, he adds his Charisma bonus, if any, on attack rolls and weapon damage rolls against the target and gains a +4 circumstance bonus on attack rolls to confirm critical hits against it. He can still have only one active challenge at a time." },
            };
            foreach (var name in CavalierSwordRules.HonorAlignments)
            {
                var shown = Spaced(name);
                text.Add("KMC.Cavalier.Sword.Honor." + name + ".Name", "By My Honor: " + shown);
                text.Add("KMC.Cavalier.Sword.Honor." + name + ".Description", "The cavalier gains the bonus of By My Honor while his alignment is " + shown + ".");
            }
            foreach (var name in CavalierSwordRules.HonorSaves)
            {
                text.Add("KMC.Cavalier.Sword.Honor." + name + ".Name", "By My Honor: " + name);
                text.Add("KMC.Cavalier.Sword.Honor." + name + ".Description", "By My Honor grants a +2 morale bonus on " + name + " saving throws.");
            }
            return text;
        }

        private static string Spaced(string name) => string.Concat(name.Select((letter, index) => index > 0 && char.IsUpper(letter) ? " " + letter : letter.ToString()));

        internal static Alignment HonorAlignment(string name) => (Alignment)Enum.Parse(typeof(Alignment), name);
        internal static StatType HonorSave(string name) => (StatType)Enum.Parse(typeof(StatType), "Save" + name);

        internal static CavalierOrderContent Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            BlueprintFeature Feature(string objectName, string key, string textKey, UnityEngine.Sprite icon, params BlueprintComponent[] components)
            {
                var feature = host.Create<BlueprintFeature>(objectName);
                CavalierClassBlueprints.InitializeFeature(feature, key, "KMC.Cavalier.Sword." + textKey, icon, host);
                feature.ComponentsArray = components;
                graph.Registered.Add(feature);
                return feature;
            }
            UnityEngine.Sprite Icon(string guid, string what) => CavalierClassBlueprints.BorrowedIcon(graph, byId, guid, what);

            var mounted = host.Create<CavalierSwordChallenge>("$KMC_Cavalier_Sword_Challenge");
            mounted.Mark = graph.ChallengeMark;
            mounted.CavalierClass = graph.Class;
            var challenge = Feature("CavalierSwordChallengeFeature", "Order.Sword.Challenge", "Challenge", Icon(ChallengeIconGuid, "the Order of the Sword challenge"), mounted);

            var honorIcon = Icon(HonorIconGuid, "By My Honor");
            var alignments = CavalierSwordRules.HonorAlignments.Select(name => Feature("CavalierHonor" + name, CavalierSwordRules.HonorKey(name), "Honor." + name, honorIcon)).ToArray();
            var saves = CavalierSwordRules.HonorSaves.Select((name, index) => Feature("CavalierHonor" + name, CavalierSwordRules.HonorKey(name), "Honor." + name, Icon(SaveIconGuids[index], "By My Honor: " + name))).ToArray();
            var honorBonus = host.Create<CavalierHonorBonus>("$KMC_Cavalier_Sword_Honor");
            honorBonus.Alignments = alignments;
            honorBonus.Saves = saves;
            var honor = Feature("CavalierByMyHonorFeature", "Order.Sword.Ability2", "Honor", honorIcon, honorBonus);
            BlueprintFeatureSelection Choice(string name, BlueprintFeature[] options)
            {
                var selection = host.Create<BlueprintFeatureSelection>("Cavalier" + name + "Selection");
                CavalierClassBlueprints.InitializeFeature(selection, "Order.Sword." + name + "Selection", "KMC.Cavalier.Sword." + name, honorIcon, host);
                selection.IgnorePrerequisites = false;
                selection.Obligatory = true;
                selection.Mode = SelectionMode.Default;
                selection.Group = FeatureGroup.None;
                selection.Group2 = FeatureGroup.None;
                selection.AllFeatures = options;
                selection.Features = options.ToArray();
                selection.ComponentsArray = new BlueprintComponent[0];
                graph.Registered.Add(selection);
                return selection;
            }
            var chooseAlignment = Choice("HonorAlignment", alignments);
            var chooseSave = Choice("HonorSave", saves);

            var mastery = Feature("CavalierMountedMasteryFeature", "Order.Sword.Ability8", "Mastery", Icon(MasteryIconGuid, "Mounted Mastery"),
                host.Create<CavalierMountedMastery>("$KMC_Cavalier_Sword_Mastery"));

            var knightsIcon = Icon(KnightsIconGuid, "Knight's Challenge");
            var resource = CavalierChallengeBlueprints.DailyResource(host, "CavalierKnightsChallengeResource", "Order.Sword.KnightsResource", CavalierSwordRules.KnightsDailyUses);
            var ability = CavalierChallengeBlueprints.MarkAbility(host, "CavalierKnightsChallengeAbility", "Order.Sword.KnightsAbility", "KMC.Cavalier.Sword.Knights", knightsIcon, graph.ChallengeMark, resource);
            CavalierChallengeBlueprints.Look(graph, byId, ability, graph.ChallengeMark, "Knight's Challenge", host);
            graph.Registered.Add(ability);
            graph.Registered.Add(resource);
            var facts = host.Create<AddFacts>("$KMC_Cavalier_Sword_Knights_Facts");
            facts.Facts = new BlueprintUnitFact[] { ability };
            var restore = host.Create<AddAbilityResources>("$KMC_Cavalier_Sword_Knights_Resource");
            restore.Resource = resource;
            restore.RestoreAmount = true;
            var knightsBonus = host.Create<CavalierKnightsChallenge>("$KMC_Cavalier_Sword_Knights_Bonus");
            knightsBonus.Mark = graph.ChallengeMark;
            knightsBonus.Ability = ability;
            var knights = Feature("CavalierKnightsChallengeFeature", "Order.Sword.Ability15", "Knights", knightsIcon, facts, restore, knightsBonus);

            return new CavalierOrderContent(challenge, new BlueprintFeatureBase[] { honor, chooseAlignment, chooseSave },
                new BlueprintFeatureBase[] { mastery, CavalierOrderBonusFeat.Ensure(graph, byId, host) }, new BlueprintFeatureBase[] { knights });
        }

        internal static bool Shape(CavalierClassGraph graph, CavalierOrderContent content)
        {
            T Only<T>(BlueprintFeatureBase feature) where T : BlueprintComponent => feature.ComponentsArray.Length == 1 ? feature.ComponentsArray[0] as T : null;
            var mounted = Only<CavalierSwordChallenge>(content.Challenge);
            var honor = Only<CavalierHonorBonus>(content.Level2[0]);
            var knights = content.Level15[0].ComponentsArray;
            var bonus = knights.OfType<CavalierKnightsChallenge>().SingleOrDefault();
            if (mounted == null || honor == null || bonus == null || knights.Length != 3 || content.Level2.Length != 3 || content.Level8.Length != 2 || content.Level15.Length != 1) return false;
            bool Choice(BlueprintFeatureBase feature, BlueprintFeature[] options, string[] names) => feature is BlueprintFeatureSelection selection && selection.Obligatory && !selection.IgnorePrerequisites &&
                selection.Mode == SelectionMode.Default && selection.AllFeatures.SequenceEqual(options) &&
                options.Select(option => option.AssetGuid).SequenceEqual(names.Select(name => CavalierBlueprintIds.Guid(CavalierSwordRules.HonorKey(name))));
            var ability = bonus.Ability;
            var resource = ability.ComponentsArray.OfType<AbilityResourceLogic>().Single().RequiredResource;
            return ReferenceEquals(mounted.Mark, graph.ChallengeMark) && ReferenceEquals(mounted.CavalierClass, graph.Class) &&
                Choice(content.Level2[1], honor.Alignments, CavalierSwordRules.HonorAlignments) && Choice(content.Level2[2], honor.Saves, CavalierSwordRules.HonorSaves) &&
                Only<CavalierMountedMastery>(content.Level8[0]) != null && ReferenceEquals(content.Level8[1], graph.BonusMountedFeat) && CavalierOrderBonusFeat.Shape(graph) &&
                ReferenceEquals(bonus.Mark, graph.ChallengeMark) && !ReferenceEquals(ability, graph.ChallengeAbility) && !ReferenceEquals(resource, graph.ChallengeResource) &&
                ReferenceEquals(knights.OfType<AddFacts>().Single().Facts.Single(), ability) && ReferenceEquals(knights.OfType<AddAbilityResources>().Single().Resource, resource) &&
                ReferenceEquals(ability.ComponentsArray.OfType<CavalierChallengeLogic>().Single().Mark, graph.ChallengeMark);
        }
    }

    // Level 1: +B morale on the cavalier's own attack rolls against its live mark while it rides. Scoped to the roll, so a maneuver or a
    // reaction inside the same attack never sees it.
    internal sealed class CavalierSwordChallenge : RuleInitiatorLogicComponent<RuleAttackRoll>
    {
        public BlueprintBuff Mark;
        public BlueprintCharacterClass CavalierClass;

        public override void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            var bonus = CavalierSwordRules.ChallengeAttackBonus(Owner.Progression.GetClassLevel(CavalierClass),
                ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), evt.Target), MountedPatchController.MountOf(Owner.Unit) != null);
            if (bonus > 0) evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(bonus, this, ModifierDescriptor.Morale));
        }

        public override void OnEventDidTrigger(RuleAttackRoll evt) { }
    }

    // Level 2: an ordinary morale modifier on the chosen save (the character sheet shows it), present only while the alignment is exactly
    // the chosen one. The choices arrive after this feature in the same level-up, hence the fact handlers.
    internal sealed class CavalierHonorBonus : OwnedGameLogicComponent<UnitDescriptor>, IAlignmentChangeHandler, IUnitGainFactHandler, IUnitLostFactHandler
    {
        // In the order of CavalierSwordRules.HonorAlignments and HonorSaves.
        public BlueprintFeature[] Alignments, Saves;
        [NonSerialized] private ModifiableValue.Modifier modifier;

        public override void OnTurnOn()
        {
            var alignment = Array.FindIndex(Alignments, Owner.Progression.Features.HasFact);
            var save = Array.FindIndex(Saves, Owner.Progression.Features.HasFact);
            if (alignment < 0 || save < 0 || CavalierSwordBlueprints.HonorAlignment(CavalierSwordRules.HonorAlignments[alignment]) != Owner.Alignment.Value) return;
            modifier = Owner.Stats.GetStat(CavalierSwordBlueprints.HonorSave(CavalierSwordRules.HonorSaves[save])).AddModifier(CavalierSwordRules.HonorBonus, this, ModifierDescriptor.Morale);
        }

        public override void OnTurnOff()
        {
            modifier?.Remove();
            modifier = null;
        }

        public void HandleAlignmentChange(UnitEntityData unit, Alignment newAlignment, Alignment prevAlignment)
        {
            if (ReferenceEquals(unit, Owner.Unit)) OnRecalculate();
        }

        public void HandleUnitGainFact(Fact fact) => Choose(fact);
        public void HandleUnitLostFact(Fact fact) => Choose(fact);

        private void Choose(Fact fact)
        {
            if (Alignments.Concat(Saves).Any(choice => ReferenceEquals(choice, fact?.Blueprint))) OnRecalculate();
        }
    }

    // Level 8: the current mount's Strength modifier joins the weapon damage of the one qualifying mounted charge strike. It is added while
    // the damage is prepared, so every multiplier applied when the damage is calculated includes it once.
    internal sealed class CavalierMountedMastery : RuleInitiatorLogicComponent<RulePrepareDamage>
    {
        public override void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            var deal = evt.ParentRule;
            var attack = deal.AttackRoll?.RuleAttackWithWeapon;
            var weapon = deal.DamageBundle.WeaponDamage;
            if (weapon == null || !CavalierChargeEffects.IsQualifying(attack, Owner.Unit) || !ReferenceEquals(attack.MeleeDamage, deal)) return;
            var mount = MountedPatchController.MountOf(Owner.Unit);
            if (mount != null) weapon.AddBonus(CavalierSwordRules.MasteryDamage(mount.Stats.Strength.Bonus, true));
        }

        public override void OnEventDidTrigger(RulePrepareDamage evt) { }
    }

    // Level 15: while the live mark came from Knight's Challenge, +C on attack rolls and weapon damage and +4 on confirmation rolls against
    // it. Both rules are read as they happen, not through an attack with a weapon: an ability can roll its attack and deal its weapon damage
    // without one (Hand of the Apprentice). The mark buff's own context names the ability that made it, so this ends with the mark and an ordinary Challenge never has it.
    internal sealed class CavalierKnightsChallenge : RuleInitiatorLogicComponent<RuleAttackRoll>, IInitiatorRulebookHandler<RulePrepareDamage>
    {
        public BlueprintBuff Mark;
        public BlueprintAbility Ability;

        private bool Applies(UnitEntityData target) =>
            target != null && ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), target) &&
            ReferenceEquals((CavalierChallengeService.Current.SourceOf(CavalierChallengeService.Id(Owner.Unit)) as Buff)?.Context.SourceAbility, Ability);

        private int Charisma => CavalierSwordRules.KnightsBonus(Owner.Stats.Charisma.Bonus);

        public override void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (!Applies(evt.Target)) return;
            evt.CriticalConfirmationBonus += CavalierSwordRules.KnightsConfirmationBonus;
            var bonus = Charisma;
            if (bonus > 0) evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(bonus, this, ModifierDescriptor.UntypedStackable));
        }

        public override void OnEventDidTrigger(RuleAttackRoll evt) { }

        // Every damage roll is prepared once. Only a weapon's damage has a weapon chunk; a critical hit multiplies the bonus with it.
        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            var weapon = evt.DamageBundle.WeaponDamage;
            if (weapon != null && Applies(evt.Target)) weapon.AddBonus(Charisma);
        }

        public void OnEventDidTrigger(RulePrepareDamage evt) { }
    }
}
