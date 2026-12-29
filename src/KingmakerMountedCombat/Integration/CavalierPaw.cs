using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 06B, Order of the Paw: the ridden dog's dodge bonus (1), Danger Ward (2), Canine Ferocity and the bonus mounted feat
    // (8) and Giant Slayer (15). The rider's own facts carry both effects on the dog, which are read from the live pair at each rule, so
    // nothing is ever placed on the dog and nothing has to be cleaned up there.
    internal static class CavalierPawBlueprints
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = Text();

        // Native facts whose icons are borrowed: Dodge, Protection from Evil, the three save feats, Improved Trip and Enlarge Person.
        internal const string ChallengeIconGuid = "97e216dbb46ae3c4faef90cf6bbe6fd5";
        internal const string WardIconGuid = "eee384c813b6d74498d1b9cc720d61f4";
        internal static readonly string[] SaveIconGuids = { "79042cb55f030614ea29956177977c52", "15e7da6645a7f3d41bdad7c8c4b9de1e", "175d1577bb6c9a04baf88eec99c66334" };
        internal const string FerocityIconGuid = "0f15c6f70d8fb2b49aa6cc24239cc5fa";
        internal const string SlayerIconGuid = "c60969e7f264e6d4b84a1499fdcf9039";
        // Protection from Evil, Communal, on each warded ally.
        internal const string WardFxGuid = "93f391b0c5a99e04e83bbfbe3bb6db64";

        private static Dictionary<string, string> Text()
        {
            var text = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "KMC.Cavalier.Paw.Challenge.Name", "Challenge: Order of the Paw" },
                { "KMC.Cavalier.Paw.Challenge.Description", "While the cavalier rides his mount and the mount threatens the target of his challenge, the mount gains a +1 dodge bonus to Armor Class. This bonus increases by 1 at 4th level and every four levels thereafter." },
                { "KMC.Cavalier.Paw.Ward.Name", "Danger Ward" },
                { "KMC.Cavalier.Paw.Ward.Description", "At 2nd level, as a standard action, the cavalier can warn himself and all allies within 30 feet of danger. He selects Fortitude, Reflex or Will. He can select each saving throw once per day. For 1 minute, each of them can reroll the first failed saving throw of that type as an immediate action, with a +4 competence bonus. The result of the reroll counts, even if it is worse. A saving throw that was already rerolled cannot be rerolled again.\nCharacters you control use the reroll only while their Danger Ward Reaction, which is off at first, is on. Other allies always use it." },
                { "KMC.Cavalier.Paw.Ward.Duration", "1 minute" },
                { "KMC.Cavalier.Paw.Ward.SavingThrow", "None" },
                { "KMC.Cavalier.Paw.Ward.Passed", "{0} uses Danger Ward and rerolls the failed saving throw: {1} against DC {2}. The saving throw succeeds." },
                { "KMC.Cavalier.Paw.Ward.Failed", "{0} uses Danger Ward and rerolls the failed saving throw: {1} against DC {2}. The saving throw still fails." },
                { "KMC.Cavalier.Paw.Reaction.Name", "Danger Ward Reaction" },
                { "KMC.Cavalier.Paw.Reaction.Description", "While this is on, the character uses an immediate action to reroll the first failed saving throw protected by Danger Ward. It is off until you turn it on. The setting also applies to later wards from the same cavalier." },
                { "KMC.Cavalier.Paw.Ferocity.Name", "Canine Ferocity" },
                { "KMC.Cavalier.Paw.Ferocity.Description", "At 8th level, while the cavalier rides his mount, the mount gains a +4 bonus on the trip combat maneuver checks it makes, such as the free trip attempt some animals make when a bite hits. This ability gives no new trip attempt, so a mount that makes none, such as a horse, bear, boar, mammoth, elk or smilodon, gains nothing from the bonus. The cavalier also gains a bonus mounted feat." },
                { "KMC.Cavalier.Paw.Slayer.Name", "Giant Slayer" },
                { "KMC.Cavalier.Paw.Slayer.Description", "At 15th level, the cavalier adds half his cavalier level on melee damage rolls against the target of his challenge if it is at least two size categories larger than he is. This damage is multiplied on a critical hit." },
            };
            foreach (var save in CavalierPawRules.Wards)
            {
                text.Add("KMC.Cavalier.Paw.Ward." + save + ".Name", "Danger Ward: " + save);
                text.Add("KMC.Cavalier.Paw.Ward." + save + ".Description", "Once per day as a standard action, the cavalier wards himself and all allies within 30 feet for 1 minute. Each of them can reroll the first failed " + save + " saving throw as an immediate action, with a +4 competence bonus. The result of the reroll counts, even if it is worse.\nCharacters you control use the reroll only while their Danger Ward Reaction, which is off at first, is on.");
            }
            return text;
        }

        internal static CavalierOrderContent Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            UnityEngine.Sprite Icon(string guid, string what) => CavalierClassBlueprints.BorrowedIcon(graph, byId, guid, what);
            BlueprintFeature Feature(string name, string key, string iconGuid, params BlueprintComponent[] components)
            {
                var feature = host.Create<BlueprintFeature>("CavalierPaw" + name + "Feature");
                CavalierClassBlueprints.InitializeFeature(feature, key, "KMC.Cavalier.Paw." + name, Icon(iconGuid, EnglishText["KMC.Cavalier.Paw." + name + ".Name"]), host);
                feature.ComponentsArray = components;
                graph.Registered.Add(feature);
                return feature;
            }

            var dodge = host.Create<CavalierPawChallenge>("$KMC_Cavalier_Paw_Challenge");
            dodge.Mark = graph.ChallengeMark;
            dodge.CavalierClass = graph.Class;
            var challenge = Feature("Challenge", "Order.Paw.Challenge", ChallengeIconGuid, dodge);

            var ward = Feature("Ward", "Order.Paw.Ability2", WardIconGuid);
            var toggle = Reaction(graph, host, ward.Icon);
            var parent = Ability(graph, host, "Ward", "Order.Paw.Ward.Ability", ward.Icon);
            var shield = CavalierClassBlueprints.BorrowedFx(graph, byId, WardFxGuid, "Danger Ward", true);
            parent.ResourceAssetIds = CavalierClassBlueprints.FxIds(shield);
            var variants = new BlueprintAbility[CavalierPawRules.Wards.Length];
            var pools = new BlueprintComponent[variants.Length];
            for (var i = 0; i < variants.Length; i++)
            {
                var save = CavalierPawRules.Wards[i];
                var key = "Order.Paw.Ward." + save;
                var icon = Icon(SaveIconGuids[i], "Danger Ward: " + save);
                var resource = CavalierChallengeBlueprints.DailyResource(host, "CavalierPawWard" + save + "Resource", key + ".Resource", CavalierPawRules.WardDailyUses);
                graph.Registered.Add(resource);
                var buff = Buff(graph, host, "Ward." + save, key + ".Buff", icon, StackingType.Stack);
                CavalierClassBlueprints.ShowOn(buff, shield);
                var effect = host.Create<CavalierDangerWard>("$KMC_Cavalier_Paw_Ward");
                effect.Save = (SavingThrowType)Enum.Parse(typeof(SavingThrowType), save);
                effect.Toggle = toggle;
                effect.Passed = host.Text("KMC.Cavalier.Paw.Ward.Passed");
                effect.Failed = host.Text("KMC.Cavalier.Paw.Ward.Failed");
                buff.ComponentsArray = new BlueprintComponent[] { effect };
                var call = host.Create<CavalierDangerWardCall>("$KMC_Cavalier_Paw_Ward_Call");
                call.Ward = buff;
                var uses = host.Create<AbilityResourceLogic>("$KMC_Cavalier_Paw_Ward_Uses");
                uses.RequiredResource = resource;
                uses.IsSpendResource = true;
                uses.Amount = 1;
                uses.ResourceCostIncreasingFacts = new List<BlueprintUnitFact>();
                var variant = Ability(graph, host, "Ward." + save, key + ".Ability", icon);
                variant.Parent = parent;
                variant.ComponentsArray = new BlueprintComponent[] { call, uses };
                variants[i] = variant;
                var pool = host.Create<AddAbilityResources>("$KMC_Cavalier_Paw_Ward_" + save);
                pool.Resource = resource;
                pool.RestoreAmount = true;
                pools[i] = pool;
            }
            var choice = host.Create<AbilityVariants>("$KMC_Cavalier_Paw_Ward_Variants");
            choice.Variants = variants;
            parent.ComponentsArray = new BlueprintComponent[] { choice };
            var facts = host.Create<AddFacts>("$KMC_Cavalier_Paw_Ward_Facts");
            facts.Facts = new BlueprintUnitFact[] { parent };
            ward.ComponentsArray = new BlueprintComponent[] { facts, host.Create<CavalierDangerWardSource>("$KMC_Cavalier_Paw_Ward_Source") }.Concat(pools).ToArray();

            var ferocity = Feature("Ferocity", "Order.Paw.Ability8", FerocityIconGuid, host.Create<CavalierCanineFerocity>("$KMC_Cavalier_Paw_Ferocity"));
            var slay = host.Create<CavalierGiantSlayer>("$KMC_Cavalier_Paw_Slayer");
            slay.Mark = graph.ChallengeMark;
            slay.CavalierClass = graph.Class;
            var slayer = Feature("Slayer", "Order.Paw.Ability15", SlayerIconGuid, slay);

            return new CavalierOrderContent(challenge, new BlueprintFeatureBase[] { ward },
                new BlueprintFeatureBase[] { ferocity, CavalierOrderBonusFeat.Ensure(graph, byId, host) }, new BlueprintFeatureBase[] { slayer });
        }

        private static BlueprintBuff Buff(CavalierClassGraph graph, CavalierBlueprintHost host, string kind, string key, UnityEngine.Sprite icon, StackingType stacking)
        {
            var buff = host.Create<BlueprintBuff>("CavalierPaw" + kind.Replace(".", "") + "Buff");
            buff.AssetGuid = CavalierBlueprintIds.Guid(key);
            buff.Stacking = stacking;
            buff.IsClassFeature = true;
            buff.FxOnStart = new PrefabLink();
            buff.FxOnRemove = new PrefabLink();
            buff.ResourceAssetIds = new string[0];
            buff.ComponentsArray = new BlueprintComponent[0];
            CavalierClassBlueprints.Present(buff, "KMC.Cavalier.Paw." + kind, icon, host);
            graph.Registered.Add(buff);
            return buff;
        }

        private static BlueprintAbility Ability(CavalierClassGraph graph, CavalierBlueprintHost host, string kind, string key, UnityEngine.Sprite icon)
        {
            var ability = host.Create<BlueprintAbility>("CavalierPaw" + kind.Replace(".", "") + "Ability");
            ability.AssetGuid = CavalierBlueprintIds.Guid(key);
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.EffectOnAlly = AbilityEffectOnUnit.Helpful;
            ability.EffectOnEnemy = AbilityEffectOnUnit.None;
            ability.LocalizedDuration = host.Text("KMC.Cavalier.Paw.Ward.Duration");
            ability.LocalizedSavingThrow = host.Text("KMC.Cavalier.Paw.Ward.SavingThrow");
            ability.ActionType = UnitCommand.CommandType.Standard;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Omni;
            ability.HasFastAnimation = true;
            ability.ResourceAssetIds = new string[0];
            CavalierClassBlueprints.Present(ability, "KMC.Cavalier.Paw." + kind, icon, host);
            graph.Registered.Add(ability);
            return ability;
        }

        // Free, immediate and off until the player turns it on, as the Mighty Charge preferences; its hidden buff does nothing.
        private static BlueprintActivatableAbility Reaction(CavalierClassGraph graph, CavalierBlueprintHost host, UnityEngine.Sprite icon)
        {
            var toggle = host.Create<BlueprintActivatableAbility>("CavalierPawWardReactionToggle");
            toggle.AssetGuid = CavalierBlueprintIds.Guid("Order.Paw.Ward.Toggle");
            toggle.Buff = Buff(graph, host, "Reaction", "Order.Paw.Ward.ToggleBuff", icon, StackingType.Replace);
            if (!CavalierClassBlueprints.Hide(toggle.Buff)) graph.Warnings.Add("the Danger Ward reaction buff could not be hidden; it shows beside its toggle");
            toggle.Group = ActivatableAbilityGroup.None;
            toggle.IsOnByDefault = false;
            toggle.DeactivateImmediately = true;
            toggle.ActivationType = AbilityActivationType.Immediately;
            toggle.ResourceAssetIds = new string[0];
            toggle.ComponentsArray = new BlueprintComponent[0];
            CavalierClassBlueprints.Present(toggle, "KMC.Cavalier.Paw.Reaction", icon, host);
            graph.Registered.Add(toggle);
            return toggle;
        }

        internal static bool Shape(CavalierClassGraph graph, CavalierOrderContent content)
        {
            T Only<T>(BlueprintScriptableObject blueprint) where T : BlueprintComponent => blueprint.ComponentsArray.Length == 1 ? blueprint.ComponentsArray[0] as T : null;
            var dodge = Only<CavalierPawChallenge>(content.Challenge);
            var slayer = Only<CavalierGiantSlayer>(content.Level15[0]);
            if (!CavalierSaveReroll.Ready || dodge == null || slayer == null || Only<CavalierCanineFerocity>(content.Level8[0]) == null ||
                content.Level2.Length != 1 || content.Level8.Length != 2 || content.Level15.Length != 1 ||
                !ReferenceEquals(content.Level8[1], graph.BonusMountedFeat) || !CavalierOrderBonusFeat.Shape(graph) ||
                !ReferenceEquals(dodge.Mark, graph.ChallengeMark) || !ReferenceEquals(dodge.CavalierClass, graph.Class) ||
                !ReferenceEquals(slayer.Mark, graph.ChallengeMark) || !ReferenceEquals(slayer.CavalierClass, graph.Class)) return false;
            var ward = content.Level2[0].ComponentsArray;
            var pools = ward.OfType<AddAbilityResources>().ToArray();
            var variants = Only<AbilityVariants>(ward.OfType<AddFacts>().Single().Facts.Single())?.Variants;
            return ward.Length == 2 + pools.Length && ward.OfType<CavalierDangerWardSource>().Count() == 1 && variants != null && variants.Length == CavalierPawRules.Wards.Length &&
                pools.Select(pool => pool.Resource).Distinct().Count() == variants.Length && variants.Select((variant, i) =>
                {
                    var call = variant.ComponentsArray.OfType<CavalierDangerWardCall>().SingleOrDefault();
                    var uses = variant.ComponentsArray.OfType<AbilityResourceLogic>().SingleOrDefault();
                    var effect = call == null ? null : Only<CavalierDangerWard>(call.Ward);
                    return effect != null && uses != null && uses.IsSpendResource && uses.Amount == 1 && ReferenceEquals(uses.RequiredResource, pools[i].Resource) && pools[i].RestoreAmount &&
                        variant.ActionType == UnitCommand.CommandType.Standard && effect.Save.ToString() == CavalierPawRules.Wards[i] && call.Ward.Stacking == StackingType.Stack &&
                        !effect.Toggle.IsOnByDefault && effect.Toggle.Buff != null;
                }).All(ok => ok);
        }
    }

    // The animal this cavalier rides now: the pair that owns the rider names it, whatever its species, and it must be his own companion.
    internal static class CavalierPawMount
    {
        internal static UnitEntityData RiddenBy(UnitEntityData rider)
        {
            var mount = MountedPatchController.MountOf(rider);
            return mount != null && ReferenceEquals(mount.Descriptor?.Master.Value, rider) && ReferenceEquals(rider.Descriptor.Pet, mount) ? mount : null;
        }
    }

    // Level 1: +B dodge for the ridden mount against every attacker, for that one Armor Class calculation, while the mount itself threatens the
    // rider's live mark, as a foe.
    internal sealed class CavalierPawChallenge : OwnedGameLogicComponent<UnitDescriptor>, IGlobalRulebookHandler<RuleCalculateAC>
    {
        public BlueprintBuff Mark;
        public BlueprintCharacterClass CavalierClass;

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            var mount = CavalierPawMount.RiddenBy(Owner.Unit);
            if (mount == null || !ReferenceEquals(evt.Target, mount)) return;
            var mark = CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark);
            var bonus = CavalierPawRules.ChallengeDodge(Owner.Progression.GetClassLevel(CavalierClass),
                mark != null && !ReferenceEquals(mark.View, null) && CavalierCockatrice.Threatens(mount, mark));
            if (bonus > 0) evt.AddTemporaryModifier(mount.Stats.AC.AddModifier(bonus, this, ModifierDescriptor.Dodge));
        }

        public void OnEventDidTrigger(RuleCalculateAC evt) { }
    }

    // Level 8: the maneuver a ridden animal really has is the free trip of its own bite (native TrippingBite; the Boar and the Mammoth have the fact but no bite). Its Bull Rush needs a feat and a
    // dismount in turn-based combat, and it has no Overrun, so the charter's Trip rule applies. An animal without a trip gains nothing instead.
    // The rider's own maneuvers never match.
    internal sealed class CavalierCanineFerocity : OwnedGameLogicComponent<UnitDescriptor>, IGlobalRulebookHandler<RuleCalculateCMB>
    {
        public void OnEventAboutToTrigger(RuleCalculateCMB evt)
        {
            if (evt.Type == CombatManeuver.Trip && evt.Initiator != null && ReferenceEquals(evt.Initiator, CavalierPawMount.RiddenBy(Owner.Unit)))
                evt.AddBonus(CavalierPawRules.FerocityBonus, Fact);
        }

        public void OnEventDidTrigger(RuleCalculateCMB evt) { }
    }

    // Level 15: it joins the weapon statistics of the one attack and no other, and the weapon's own damage carries it into every later
    // multiplier once.
    internal sealed class CavalierGiantSlayer : RuleInitiatorLogicComponent<RuleCalculateWeaponStats>
    {
        public BlueprintBuff Mark;
        public BlueprintCharacterClass CavalierClass;

        public override void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            var target = evt.AttackWithWeapon?.Target;
            if (target == null) return;
            var bonus = CavalierPawRules.GiantSlayerDamage(Owner.Progression.GetClassLevel(CavalierClass), evt.Weapon.Blueprint.IsMelee,
                ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), target), target.Descriptor.State.Size - Owner.State.Size);
            if (bonus > 0) evt.AddBonusDamage(bonus);
        }

        public override void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    // On the cavalier's Danger Ward feature. Each grant of the feature has its own identity, which its wards carry: losing the feature ends
    // them, also when it is learned again. It also remembers which recipients the player opted in. Both are saved with the feature.
    internal sealed class CavalierDangerWardSource : OwnedGameLogicComponent<UnitDescriptor>
    {
        [JsonProperty]
        private string grant;
        [JsonProperty]
        private string optedIn;

        internal string Grant => grant;

        public override void OnFactActivate()
        {
            base.OnFactActivate();
            if (!IsReapplying) grant = Guid.NewGuid().ToString("N");
        }

        internal static CavalierDangerWardSource Of(UnitEntityData caster) =>
            caster?.Descriptor?.Progression?.Features.SelectFactComponents<CavalierDangerWardSource>().FirstOrDefault();

        internal bool OptedIn(UnitEntityData unit) => BondPetBenefits.ClaimHas(optedIn, unit.UniqueId);

        internal void Remember(UnitEntityData unit, bool on) =>
            optedIn = on ? BondPetBenefits.ClaimAdd(optedIn, unit.UniqueId) : BondPetBenefits.ClaimRemove(optedIn, unit.UniqueId);
    }

    // After the engine committed the cast and spent its action and use: the cavalier and his living allies within 30 feet at that moment.
    internal sealed class CavalierDangerWardCall : AbilityCustomLogic, IAbilityAoERadiusProvider
    {
        public BlueprintBuff Ward;

        public Feet AoERadius => CavalierPawRules.WardRangeFeet.Feet();
        public TargetType Targets => TargetType.Ally;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context?.MaybeCaster;
            var source = CavalierDangerWardSource.Of(caster);
            if (source == null) yield break;
            foreach (var unit in Game.Instance.State.Units.ToArray())
            {
                try { if (Receives(caster, unit)) unit.Descriptor.AddBuff(Ward, context, TimeSpan.FromMinutes(CavalierPawRules.WardMinutes))?.Get<CavalierDangerWard>().Bind(source); }
                catch (Exception error) { CavalierChallengeService.Report("Danger Ward on " + unit?.UniqueId + " failed: " + error); }
            }
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }

        // Footprint to center, inclusive, in line of sight, as native area abilities find their targets.
        private bool Receives(UnitEntityData caster, UnitEntityData unit)
        {
            if (unit?.Descriptor == null || unit.View == null || !unit.IsInGame || unit.Descriptor.State.IsDead || unit.Descriptor.State.IsUntargetable) return false;
            return ReferenceEquals(unit, caster) || caster.IsAlly(unit) && unit.IsUnitInRange(caster.Position, AoERadius.Meters, true);
        }
    }

    // One ward on one recipient.
    internal sealed class CavalierDangerWard : BuffLogic
    {
        public SavingThrowType Save;
        public BlueprintActivatableAbility Toggle;
        public LocalizedString Passed, Failed;

        // The grant of Danger Ward this ward was cast from.
        [JsonProperty]
        private string grant;

        internal void Bind(CavalierDangerWardSource source) => grant = source.Grant;

        // The cavalier is still in the world and still has that grant; a fallen one does, a dismissed or retrained one does not.
        private bool SourceStands
        {
            get
            {
                var source = CavalierDangerWardSource.Of(Buff.MaybeContext?.MaybeCaster);
                return source != null && grant != null && string.Equals(grant, source.Grant, StringComparison.Ordinal);
            }
        }

        private IEnumerable<CavalierDangerWard> Others =>
            Owner.Buffs.Enumerable.Where(other => !ReferenceEquals(other, Fact)).SelectMany(other => other.SelectComponents<CavalierDangerWard>());

        private ActivatableAbility Reaction => Owner.ActivatableAbilities.Enumerable.FirstOrDefault(ability => ReferenceEquals(ability.Blueprint, Toggle));

        // A character of the player's, whether or not he can command it at this moment (native IsDirectlyControllable also asks for panic,
        // a cutscene's hold and the capital).
        private static bool PlayersOwn(UnitEntityData unit) =>
            unit.Descriptor.Faction.IsDirectlyControllable && (unit.Get<UnitPartSummonedMonster>()?.IsDirectlyControllable ?? true);

        // The recipient holds one toggle while any ward protects it, and the wards of valid grants share its choice. A void ward gives and
        // keeps none: the next valid ward beside it starts with what its own cavalier remembers.
        public override void OnFactActivate()
        {
            base.OnFactActivate();
            if (IsReapplying || !PlayersOwn(Owner.Unit)) return;
            var reaction = Reaction;
            if (reaction != null && Others.Any(ward => ward.SourceStands)) return;
            reaction = reaction ?? Owner.AddFact(Toggle) as ActivatableAbility;
            if (reaction != null) reaction.IsOn = CavalierDangerWardSource.Of(Buff.MaybeContext?.MaybeCaster)?.OptedIn(Owner.Unit) == true;
        }

        public override void OnFactDeactivate()
        {
            base.OnFactDeactivate();
            var reaction = IsReapplying ? null : Reaction;
            if (reaction == null) return;
            if (SourceStands) CavalierDangerWardSource.Of(Buff.MaybeContext?.MaybeCaster).Remember(Owner.Unit, reaction.IsOn);
            if (!Others.Any()) Owner.RemoveFact(reaction);
        }

        // False spends nothing. Everything that could fail is read before the payment; should the engine still fail after it, the action and
        // the ward are spent together, the save keeps its first result and the fault is reported.
        private bool Answer(RuleSavingThrow save)
        {
            var unit = Owner.Unit;
            var reaction = Reaction;
            if (save.Type != Save || !SourceStands || !CavalierPawRules.Reacts(reaction != null, reaction != null && reaction.IsOn, PlayersOwn(unit))) return false;
            var statistic = CavalierSaveReroll.Statistic(save, CavalierPawRules.WardBonus, this);
            if (MountedCombatDefenseService.Current?.TrySpendImmediate(unit) != true) return false;
            try { CavalierSaveReroll.Reroll(save, statistic, Fact.Name); }
            finally { Buff.Remove(); }
            CavalierCombatLog.Post(save.IsPassed ? Passed : Failed, unit.CharacterName, save.RollResult, save.DifficultyClass);
            return true;
        }

        // At most one ward answers a save.
        internal static void Answer(RuleSavingThrow save, RuleRollD20 die)
        {
            if (save.IsPassed) return;
            var wards = save.Initiator.Descriptor.Buffs.RawFacts.Where(fact => fact.Active && fact.IsTurnedOn).Select(fact => fact.Get<CavalierDangerWard>()).Where(ward => !ReferenceEquals(ward, null)).ToArray();
            if (wards.Length == 0 || !CavalierSaveReroll.RolledOnce(save, die)) return;
            foreach (var ward in wards) if (ward.Answer(save)) return;
        }
    }

    // A second die for a saving throw that is still being resolved: after the native rule has rolled its die and read its statistic, with
    // every bonus of the save in place, and before anything is told of the result.
    internal static class CavalierSaveReroll
    {
        // The native rule offers no public way to replace a rolled die or its statistic, nor to see that a die was imposed.
        private static readonly MethodInfo D20 = Setter("D20", 0x06007307), StatValue = Setter("StatValue", 0x06007318);
        private static readonly FieldInfo Imposed = typeof(RuleRollDice).GetField("m_ResultOverride", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static bool Ready => D20 != null && StatValue != null && Imposed != null && Imposed.MetadataToken == 0x04004B68;

        private static MethodInfo Setter(string property, int token)
        {
            var setter = typeof(RuleSavingThrow).GetProperty(property)?.GetSetMethod(true);
            return setter != null && setter.MetadataToken == token ? setter : null;
        }

        // Keyed weakly by the save, so one that never settles (the engine contains an exception in between) leaves nothing to clear.
        private static readonly ConditionalWeakTable<RuleSavingThrow, RuleRollD20> dice = new ConditionalWeakTable<RuleSavingThrow, RuleRollD20>();

        // In place of the rule's one read of Dice.D20: the same read, and the die event it raised, which is the next one on the stack.
        internal static RulebookEvent.RollEntry Roll(RuleSavingThrow save)
        {
            var events = Rulebook.CurrentContext.AllEvents;
            var before = events.Count();
            var entry = RulebookEvent.Dice.D20;
            if (events.ElementAtOrDefault(before) is RuleRollD20 die) dice.Add(save, die);
            return entry;
        }

        // Right after the rule set its statistic.
        internal static void Settled(RuleSavingThrow save)
        {
            try { if (dice.TryGetValue(save, out var die)) CavalierDangerWard.Answer(save, die); }
            catch (Exception error) { CavalierChallengeService.Report("Danger Ward failed on " + save.Initiator?.UniqueId + ": " + error); }
        }

        // The save shows the one die the engine rolled for it: not rerolled (two values in its history), not imposed before or after the roll.
        internal static bool RolledOnce(RuleSavingThrow save, RuleRollD20 die)
        {
            var history = die.Result.RollHistory;
            return history != null && history.Count == 1 && Imposed.GetValue(die) == null && ReferenceEquals(save.D20.RollHistory, history);
        }

        // The isolated save probe targets one rule by reference. Observe the
        // live Will value before adding competence, while other bonuses still
        // apply. The sheet after the event has lost temporary modifiers.
        [ThreadStatic] internal static RuleSavingThrow Observed;
        [ThreadStatic] internal static int? BeforeWard;

        // The save's own statistic with the bonus, which stands on the recipient only while it is read.
        internal static int Statistic(RuleSavingThrow save, int competence, GameLogicComponent source)
        {
            var stat = save.Initiator.Stats.GetStat(save.StatType);
            if (ReferenceEquals(Observed, save)) BeforeWard = stat.ModifiedValueWithDisabledBonuses();
            var bonus = stat.AddModifier(competence, source, ModifierDescriptor.Competence);
            try { return stat.ModifiedValueWithDisabledBonuses(); }
            finally { bonus.Remove(); }
        }

        // The die raises no event, so nothing can reroll it.
        internal static void Reroll(RuleSavingThrow save, int statistic, string source)
        {
            var die = RulebookEvent.Dice.D(new DiceFormula(1, DiceType.D20));
            D20.Invoke(save, new object[] { new RulebookEvent.RollEntry { Value = die, RollHistory = new List<int> { save.D20, die }, RerollSource = source } });
            StatValue.Invoke(save, new object[] { statistic });
        }
    }
}
