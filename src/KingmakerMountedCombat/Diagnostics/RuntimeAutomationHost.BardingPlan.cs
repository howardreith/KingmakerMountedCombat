using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Loot;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Common;
using Kingmaker.UI.Group;
using Kingmaker.UnitLogic.Parts;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The step "barding" of a native plan: what a player does with a suit, in the game's own trade and inventory windows. Before every click the
    // game's own pointer test says what lies on top at that place, and only that is clicked: a control that something covers counts as out of
    // reach. "stock" is the plan's own arrangement and, but for a run that has the mod's own rows on the table (BardingOffer), the only way a suit gets to a merchant here: this run's world ends without a save, or with the plan's own.
    internal sealed partial class RuntimeAutomationHost
    {
        // Oleg as he stands in his trading post, and his table.
        private const string BardingTrader = "5db389e0409ef534d81358555e6ab99d", BardingTable = "f720440559fc00949900bfa1575196ac";
        // The plans from before the merchants had suits: each brings its own goods and reads the table bare, or opens the offer itself. Every other run, and every game of a player, has what the mod offers.
        private static readonly string[] BardingWithoutOffer = { "-barding-horse-", "-barding-fitting-", "-barding-beside-", "-barding-retrain-", "-barding-custody-", "-barding-fall-", "-barding-training-", "-barding-combat-", "-barding-turns-",
            "-barding-wards-", "-barding-capital-", "-barding-saddler-", "-barding-treasures-", "-barding-courier-", "-barding-tiers-", "-barding-sites-", "-barding-drawn-", "-savesuit-", "-savedead-", "-savesold-", "-savetrain-", "-savegifts-" };
        internal static bool BardingOffered(string runId) => !BardingWithoutOffer.Any(runId.Contains);

        // The merchant's table the plan trades at: Oleg's, or in the capital the smith's.
        private string planTable = BardingTable;

        // What is on a unit in the middle of a fight, read from the unit itself. No rule is asked and no merchant's table opened, for either would be part of what is being watched.
        private IEnumerator PlanCondition(UnitEntityData unit, JObject result)
        {
            var on = unit.Body.Armor.MaybeArmor; result["unit"] = unit.UniqueId; result["fighting"] = unit.IsInCombat;
            result["worn"] = on == null ? null : new JObject { ["item"] = CavalierPlanTrace.Of(on.Blueprint), ["id"] = CavalierPlanTrace.Id(on), ["marks"] = BardingMarks(on) };
            result["gifts"] = BardingGifts(unit); result["hindered"] = BardingHindered(unit);
            yield break;
        }

        private IEnumerator PlanBarding(Game game, JObject step, UnitEntityData unit, JObject result)
        {
            var act = (string)step["act"]; var refuse = (bool?)step["refuse"] == true;
            var suit = step["item"] == null ? null : PlanBlueprint<BlueprintItemArmor>(step["item"]);
            if (!PlanPeace(game)) throw new InvalidOperationException("A suit is handled out of combat");
            result["injected"] = true;
            result["act"] = act;
            result["before"] = BardingLook(game, unit, suit);
            if (act == "stock")
            {
                game.Player.SharedVendorTables.GetTable(PlanBlueprint<BlueprintSharedVendorTable>(BardingTable)).Add(suit, 1);
                var gold = suit.Cost > 2000 ? suit.Cost + 2000 : 2000;
                if (game.Player.Money < gold) game.Player.GainMoney(gold - game.Player.Money);
            }
            else if (act == "purse") { if (game.Player.Money < 2000) game.Player.GainMoney(2000 - game.Player.Money); }
            else if (act == "shelf") yield return PlanBardingTrade(game, true, null, (string)step["id"], result);
            else if (act == "buy" || act == "sell") yield return PlanBardingTrade(game, act == "buy", suit, (string)step["id"], result);
            else if (act == "wear" || act == "off") yield return PlanBardingInventory(game, unit, suit, act == "wear", refuse, (string)step["answer"], (string)step["id"], result, (bool?)step["marked"] == true, (string)step["by"]);
            // An armor of the game's own in the bags, for a page where the player can use the game's slot as well.
            else if (act == "ordinary") game.Player.Inventory.Add(suit);
            else if (act == "mark")
            {
                // One suit that can be told from its like: the game's own +1 on this one item.
                var item = game.Player.Inventory.Items.OfType<ItemEntityArmor>().First(own => ReferenceEquals(own.Blueprint, suit) && own.HoldingSlot == null && own.Enchantments.Count == 0);
                item.AddEnchantment(PlanBlueprint<Kingmaker.Blueprints.Items.Ecnchantments.BlueprintItemEnchantment>(BardingMark), new Kingmaker.UnitLogic.Mechanics.MechanicsContext(unit, unit.Descriptor, item.Blueprint));
                result["thing"] = CavalierPlanTrace.Id(item);
            }
            else if (act == "away" || act == "shape" || act == "grow" || act == "raise" || act == "cancel" || act == "woken" || act == "sleep") yield return PlanBardingLife(game, unit, suit, act, result);
            else if (act == "draw") yield return PlanBardingDrawn(game, unit, (string)step["by"], (bool?)step["marked"] == true, (string)step["id"], result);
            else if (act == "pages") yield return PlanBardingPages(game, unit, suit, (string)step["id"], result);
            else if (act == "stash" || act == "fetch")
            {
                // The capital's chest: the party's own second bag, which every save carries as well.
                var from = act == "stash" ? game.Player.Inventory : game.Player.SharedStash; var to = act == "stash" ? game.Player.SharedStash : game.Player.Inventory;
                var item = from.Items.OfType<ItemEntityArmor>().First(own => ReferenceEquals(own.Blueprint, suit) && own.HoldingSlot == null);
                result["thing"] = CavalierPlanTrace.Id(item);
                from.Transfer(item, to);
            }
            else if (act == "hide")
            {
                // As the stealth button does for a chosen companion; the game's own controller then rolls, and asks every enemy that can see it.
                unit.Stealth.WantEnterStealth = true;
                yield return PlanWait(() => unit.Descriptor.State.IsInStealth, 5, "the animal's hiding");
                planWatch?.Dispose(); planWatch = new BardingWatch(unit);
                result["hidden"] = new JObject { ["roll"] = unit.Stealth.CachedRoll, ["stealth"] = unit.Stats.SkillStealth.ModifiedValue };
            }
            else if (act == "show")
            {
                result["watched"] = planWatch.Rows; planWatch.Dispose(); planWatch = null;
                unit.Stealth.WantEnterStealth = false;
                yield return PlanWait(() => !unit.Descriptor.State.IsInStealth, 5, "the end of its hiding");
            }
            else if (act != "look") throw new InvalidOperationException("Unknown act " + act);
            yield return PlanFrames(5);
            result["after"] = BardingLook(game, unit, suit);
        }

        private BardingWatch planWatch;

        // How the game itself asks an enemy whether it notices a hidden animal: each different question once, with what went into it.
        private sealed class BardingWatch : IDisposable, Kingmaker.PubSubSystem.IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleCachedPerceptionCheck>, Kingmaker.PubSubSystem.IGlobalRulebookSubscriber
        {
            private readonly UnitEntityData hidden;
            private readonly IDisposable subscription;
            internal readonly JArray Rows = new JArray();

            internal BardingWatch(UnitEntityData hidden) { this.hidden = hidden; subscription = Kingmaker.PubSubSystem.EventBus.Subscribe(this); }
            public void Dispose() => subscription.Dispose();
            public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleCachedPerceptionCheck rule) { }
            public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleCachedPerceptionCheck rule)
            {
                if (Rows.Count >= 20 || !hidden.Descriptor.State.IsInStealth || Rows.Any(row => (string)row["by"] == rule.Initiator.UniqueId && (int)row["dc"] == rule.DC && (int)row["d20"] == (int)rule.D20)) return;
                Rows.Add(new JObject { ["by"] = rule.Initiator.UniqueId, ["dc"] = rule.DC, ["d20"] = (int)rule.D20, ["perception"] = rule.StatValue, ["passed"] = rule.IsPassed, ["roll"] = hidden.Stealth.CachedRoll,
                    ["stealth"] = hidden.Stats.SkillStealth.ModifiedValue, ["penalty"] = (int)hidden.Stealth.NearEnemyPenalty, ["increment"] = Kingmaker.Utility.GameConsts.StealthDCIncrement.Meters,
                    ["metres"] = hidden.DistanceTo(rule.Initiator.Position) - hidden.View.Corpulence - rule.Initiator.View.Corpulence });
            }
        }

        // What the wearer has of the four gifts: each competence bonus to Stealth, and whether it is the worn armor's, and how often the two features and the lasting effect.
        private static JArray BardingGifts(UnitEntityData unit) => new JArray(unit.Stats.SkillStealth.Modifiers.Where(m => m.ModDescriptor == Kingmaker.Enums.ModifierDescriptor.Competence).Select(m => (object)("Stealth " + m.ModValue + (BardingNumbers.Of(m, unit.Body.Armor.MaybeArmor) ? "" : " of something else")))
            .Concat(unit.Descriptor.Logic.RawFacts.Where(f => f.Active && (f.Blueprint.AssetGuid == "b278f7e92319eb74389cbb801480a45d" || f.Blueprint.AssetGuid == "71aaf33acc890ea4283d8868afbe56df")).Select(f => (object)f.Blueprint.name))
            .Concat(unit.Descriptor.Buffs.RawFacts.Where(f => f.Active && f.Blueprint.AssetGuid == "235533b62159790499ced35860636bb2").Select(f => (object)f.Blueprint.name)).ToArray());

        // What the game says keeps a unit from moving freely, as it counts after every immunity; and the two spells of the plan, whether they took hold at all.
        private static JArray BardingHindered(UnitEntityData unit) => new JArray(new[] { Kingmaker.UnitLogic.UnitCondition.Paralyzed, Kingmaker.UnitLogic.UnitCondition.Entangled, Kingmaker.UnitLogic.UnitCondition.Slowed, Kingmaker.UnitLogic.UnitCondition.Staggered, Kingmaker.UnitLogic.UnitCondition.CantMove, Kingmaker.UnitLogic.UnitCondition.DifficultTerrain }
            .Where(unit.Descriptor.State.HasCondition).Select(condition => (object)condition.ToString()).Concat(unit.Descriptor.Buffs.RawFacts.Where(f => f.Active && (f.Blueprint.AssetGuid == "2090955a573cec3438db7f47707610f9" || f.Blueprint.AssetGuid == "11cb2fe4fe9c44b448cfe1788ae1ab59")).Select(f => (object)f.Blueprint.name)).ToArray());

        private static JObject BardingDefense(UnitEntityData unit)
        {
            var against = Game.Instance.Player.MainCharacter.Value; var row = new JObject();
            foreach (var kind in new[] { "blow", "touch", "brilliant" })
            {
                var rule = new Kingmaker.RuleSystem.Rules.RuleCalculateAC(against, unit, kind == "touch" ? Kingmaker.RuleSystem.AttackType.Touch : Kingmaker.RuleSystem.AttackType.Melee);
                if (kind == "brilliant") rule.BrilliantEnergy = unit.Descriptor.Progression.Features.Enumerable.First();
                row[kind] = Kingmaker.RuleSystem.Rulebook.Trigger(rule).TargetAC;
            }
            return row;
        }

        // A companion brought down by a real hit: it leaves the plan's hold on the party's own minds first, as for every declared death.
        private IEnumerator PlanFell(Game game, UnitEntityData actor, UnitEntityData target, string wanted, JObject result)
        {
            if (!target.Descriptor.State.IsConscious) throw new InvalidOperationException("It is down already");
            if (fixturePair.Contains(target)) PlanLease(fixturePair.Where(member => member != target).ToArray());
            yield return PlanAttack(actor, target, false, false, null, false, false, result);
            yield return PlanWait(() => target.Descriptor.State.LifeState.ToString() == wanted, 10, "the companion's fall");
            result["felled"] = BardingLook(game, target, null);
        }

        // The save of a plan ...-savesuit, ...-savetrain, ...-savedead, ...-savesold, ...-saveshop, ...-saveplay, ...-saveworn or ...-savegifts, opened in a new process (RuntimeAutomationHost.BearBoarCold.cs): what each animal wears and what
        // the party owns, before anything is done; then, with the suit still on the Horse, off it, onto the Bear, off again and sold.
        private static readonly string[] BardingSaves = { "-savesuit-", "-savedead-", "-saveshop-", "-savetrain-", "-saveplay-", "-saveworn-", "-savegifts-", "-savesold-" };

        // What both animals wear and the party owns as soon as the load has settled, before a wait, a dismount or a mounting could put anything right.
        private void BardingFirst(Game game, UnitEntityData mount)
        {
            if (!BardingSaves.Any(request.CavalierCold.ProducerRunId.Contains)) return;
            bearBoarCold["bardingFirst"] = new JObject { ["horse"] = BardingLook(game, BardingOther(game), null), ["bear"] = BardingLook(game, mount, null) };
        }

        private UnitEntityData BardingOther(Game game) => game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).First(unit => unit?.UniqueId == request.CavalierCold.PetId);

        private IEnumerator BardingCold(Game game)
        {
            var producer = request.CavalierCold.ProducerRunId; var worn = producer.Contains("-savesuit-"); var dead = producer.Contains("-savedead-"); var shop = producer.Contains("-saveshop-"); var taught = producer.Contains("-savetrain-"); var play = producer.Contains("-saveplay-"); var any = producer.Contains("-saveworn-"); var named = producer.Contains("-savegifts-");
            if (!BardingSaves.Any(producer.Contains)) yield break;
            var horse = BardingOther(game);
            planUnits["ownerMount"] = horse; planNames[horse] = "ownerMount";
            var rows = new JObject(); bearBoarCold["barding"] = rows; var leather = KingmakerMountedCombat.Domain.BardingBlueprintIds.Guid(taught ? "Breastplate" : "Leather");
            var acts = new List<string[]> { new[] { "loaded-horse", "ownerMount", "look" }, new[] { "loaded-bear", "riderMount", "look" } };
            if (worn) acts.AddRange(new[] { new[] { "cold-off-horse", "ownerMount", "off" }, new[] { "cold-wear-bear", "riderMount", "wear" }, new[] { "cold-off-bear", "riderMount", "off" }, new[] { "cold-sell", "riderMount", "sell" } });
            // What the merchant has after the load, the last suit of a kind bought, and what he has then.
            if (shop) acts.AddRange(new[] { new[] { "loaded-shelf", "ownerMount", "shelf" }, new[] { "cold-buy", "ownerMount", "buy", "StuddedLeather" }, new[] { "cold-shelf", "ownerMount", "shelf" } });
            // The armor is drawn anew after a load: what is drawn in the suit and after it.
            if (any) acts.AddRange(new[] { new[] { "loaded-drawn", "riderMount", "draw" }, new[] { "cold-off-bear", "riderMount", "off" }, new[] { "cold-drawn", "riderMount", "draw" } });
            // The rest of one suit's life: off the Bear, on the Horse, sold and bought back.
            if (play) acts.AddRange(new[] { new[] { "cold-off-bear", "riderMount", "off" }, new[] { "cold-wear-horse", "ownerMount", "wear", "StuddedLeather" }, new[] { "cold-off-horse", "ownerMount", "off" },
                new[] { "cold-sell", "ownerMount", "sell", "StuddedLeather" }, new[] { "cold-buy", "ownerMount", "buy", "StuddedLeather" }, new[] { "cold-shelf", "ownerMount", "shelf" } });
            // The named suits: one to the other animal, one from the bags, and both off.
            if (named) acts.AddRange(new[] { new[] { "cold-off-bear", "riderMount", "off" }, new[] { "cold-wear-bear", "riderMount", "wear", "Stagrunner" }, new[] { "cold-wear-horse", "ownerMount", "wear", "Cartguard" }, new[] { "cold-wear-outrider", "ownerMount", "wear", "LastOutrider" }, new[] { "cold-off-horse", "ownerMount", "off" }, new[] { "cold-bare-bear", "riderMount", "off" } });
            // Dead when it was saved: the rest leaves this mod's Horse dead (it has no AddResurrectOnRest), the revival of the game's spells brings it back; the second suit lies in the capital's chest.
            if (dead) acts.AddRange(new[] { new[] { "cold-sleep", "ownerMount", "sleep" }, new[] { "cold-raise", "ownerMount", "raise" }, new[] { "cold-off-horse", "ownerMount", "off" }, new[] { "cold-fetch", "ownerMount", "fetch" } });
            // The training of the feat, and the medium suit it allows.
            if (taught) acts.AddRange(new[] { new[] { "cold-off-bear", "riderMount", "off" }, new[] { "cold-wear-bear", "riderMount", "wear" } });
            foreach (var act in acts)
            {
                var row = new JObject(); rows[act[0]] = row;
                yield return PlanBarding(game, new JObject { ["id"] = act[0], ["act"] = act[2], ["item"] = act.Length > 3 ? KingmakerMountedCombat.Domain.BardingBlueprintIds.Guid(act[3]) : leather }, planUnits[act[1]], row);
            }
        }

        private JObject BardingLook(Game game, UnitEntityData unit, BlueprintItemArmor suit)
        {
            var stats = unit.Stats; var slot = unit.Body.Armor; var worn = slot.MaybeArmor;
            var inventory = game.Player.Inventory.Items.OfType<ItemEntityArmor>().Where(item => BardingOwn(item.Blueprint)).ToArray();
            var look = new JObject
            {
                ["frame"] = Time.frameCount, ["money"] = game.Player.Money, ["mounted"] = PlanMounted(unit), ["pet"] = unit.Descriptor.IsPet, ["kind"] = CavalierPlanTrace.Of(unit.Blueprint), ["unit"] = unit.UniqueId, ["level"] = unit.Descriptor.Progression.CharacterLevel, ["size"] = unit.Descriptor.State.Size.ToString(),
                ["dead"] = unit.Descriptor.State.IsDead, ["life"] = unit.Descriptor.State.LifeState.ToString(), ["finally"] = unit.Descriptor.State.IsFinallyDead, ["door"] = unit.Descriptor.State.HasCondition(Kingmaker.UnitLogic.UnitCondition.DeathDoor), ["hp"] = unit.HPLeft, ["whole"] = unit.Damage == 0, ["owner"] = unit.Descriptor.Master.UniqueId, ["present"] = unit.IsInGame, ["returned"] = BardingCustody.Current?.Returned,
                ["ac"] = stats.AC.ModifiedValue, ["touch"] = stats.AC.Touch, ["flatFooted"] = stats.AC.FlatFooted, ["dexterity"] = stats.Dexterity.Bonus, ["load"] = unit.Descriptor.Encumbrance.ToString(),
                ["armor"] = new JArray(stats.AC.Modifiers.Where(m => m.ModDescriptor == Kingmaker.Enums.ModifierDescriptor.Armor).Select(m => (object)m.ModValue).ToArray()),
                // What suits give, modifier by modifier: of two that are the same the sums show nothing. A suit that is off gives nothing here.
                ["given"] = new JArray(new Kingmaker.EntitySystem.Stats.ModifiableValue[] { stats.AC, stats.Speed, stats.SkillMobility, stats.SkillAthletics, stats.SkillStealth, stats.AdditionalAttackBonus }
                    .SelectMany(stat => stat.Modifiers.Where(m => BardingOwn(m.ItemSource?.Blueprint as BlueprintItemArmor)).Select(m => (object)(stat.Type + " " + m.ModValue))).ToArray()),
                ["chargeRange"] = Math.Round(MountedChargeGeometry.MaximumRange(unit), 3),
                ["speed"] = stats.Speed.ModifiedValue, ["mobility"] = stats.SkillMobility.ModifiedValue, ["athletics"] = stats.SkillAthletics.ModifiedValue, ["stealth"] = stats.SkillStealth.ModifiedValue,
                ["attack"] = stats.BaseAttackBonus.ModifiedValue + stats.AdditionalAttackBonus.ModifiedValue, ["weapon"] = CavalierPlanTrace.Of(unit.GetFirstWeapon()?.Blueprint),
                // Every weapon in hand or grown, with the attack bonus the game's own rule gives it: the plain bonus above knows neither strength nor a weapon's own part.
                ["attacks"] = new JArray(new[] { unit.Body.PrimaryHand.MaybeWeapon, unit.Body.SecondaryHand.MaybeWeapon }.Concat(unit.Body.AdditionalLimbs.Select(limb => limb.MaybeWeapon)).Where(weapon => weapon != null)
                    .Select(weapon => (object)new JObject { ["weapon"] = CavalierPlanTrace.Of(weapon.Blueprint), ["bonus"] = Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonusWithoutTarget(unit, weapon, 0)).Result }).ToArray()),
                ["worn"] = worn == null ? null : new JObject { ["item"] = CavalierPlanTrace.Of(worn.Blueprint), ["id"] = CavalierPlanTrace.Id(worn), ["wielder"] = ReferenceEquals(worn.Wielder, unit.Descriptor), ["listed"] = ReferenceEquals(worn.Collection, game.Player.Inventory), ["marks"] = BardingMarks(worn) },
                ["slot"] = new JObject { ["locked"] = (bool)slot.Lock, ["active"] = slot.Active, ["polymorphed"] = unit.Body.IsPolymorphed, ["canRemove"] = slot.CanRemoveItem() },
                ["training"] = new JArray(unit.Descriptor.Proficiencies.ArmorProficiencies.Select(group => group.ToString()).Distinct().OrderBy(name => name).Select(name => (object)name).ToArray()),
                // The armor class the game's own rule holds against a blow, a touch and a brilliant weapon (which passes armor and shield).
                ["defense"] = BardingDefense(unit),
                ["gifts"] = BardingGifts(unit), ["hindered"] = BardingHindered(unit),
                // How often its owner has taken Barding Training.
                ["trainingRank"] = unit.Descriptor.Master.Value?.Descriptor.Progression.Features.GetRank(PlanBlueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>(Domain.BardingBlueprintIds.Guid("Training"))) ?? 0,
                ["wearer"] = BardingWearerRestriction.Refusal(unit),
                ["suits"] = new JArray(inventory.Select(item => (object)new JObject { ["item"] = CavalierPlanTrace.Of(item.Blueprint), ["id"] = CavalierPlanTrace.Id(item), ["worn"] = item.HoldingSlot != null, ["count"] = item.Count, ["marks"] = BardingMarks(item),
                    // On whom, and whether that one is still part of the world: a suit held by an animal that is gone is lost to the player.
                    ["on"] = item.HoldingSlot?.Owner?.Unit?.UniqueId, ["onLives"] = item.HoldingSlot?.Owner?.Unit?.IsInState }).ToArray()),
                ["stocked"] = new JArray(game.Player.SharedVendorTables.GetTable(PlanBlueprint<BlueprintSharedVendorTable>(planTable)).Items.Where(item => BardingOwn(item.Blueprint))
                    .Select(item => (object)new JObject { ["item"] = CavalierPlanTrace.Of(item.Blueprint), ["id"] = CavalierPlanTrace.Id(item), ["count"] = item.Count, ["marks"] = BardingMarks(item) }).ToArray()),
                ["stash"] = new JArray(game.Player.SharedStash.Items.Where(item => BardingOwn(item.Blueprint)).Select(item => (object)new JObject { ["item"] = CavalierPlanTrace.Of(item.Blueprint), ["id"] = CavalierPlanTrace.Id(item), ["count"] = item.Count, ["marks"] = BardingMarks(item) }).ToArray()),
                ["guarded"] = new JArray(MountedRemovalPreparation.BardingReferences(game).Select(text => (object)text).ToArray())
            };
            // The party's other armor, piece by piece as well: what an exchange gives back has to be the same one.
            look["armors"] = new JArray(game.Player.Inventory.Items.OfType<ItemEntityArmor>().Where(item => !BardingOwn(item.Blueprint)).Select(item => (object)new JObject { ["item"] = CavalierPlanTrace.Of(item.Blueprint),
                ["id"] = CavalierPlanTrace.Id(item), ["worn"] = item.HoldingSlot != null, ["count"] = item.Count, ["on"] = item.HoldingSlot?.Owner?.Unit?.UniqueId, ["onLives"] = item.HoldingSlot?.Owner?.Unit?.IsInState }).ToArray());
            var kept = suit == null ? null : inventory.FirstOrDefault(item => ReferenceEquals(item.Blueprint, suit) && item.HoldingSlot == null);
            // Why the game takes or refuses this very item now, each of its own questions apart.
            if (kept != null) look["asks"] = new JObject { ["slotOpen"] = slot.IsPossibleInsertItems(), ["slotTakesKind"] = slot.IsItemSupported(kept), ["trained"] = unit.Descriptor.Proficiencies.Contains(suit.ProficiencyGroup),
                ["wearerRule"] = suit.CanBeEquippedBy(unit.Descriptor), ["itemTakes"] = kept.CanBeEquippedBy(unit.Descriptor), ["all"] = slot.CanInsertItem(kept) };
            return look;
        }

        private const string BardingMark = "a9ea95c5e02f9b7468447bc1010fe152", BardingShape = "00d8fbe9cf61dc24298be8d95500c84b", BardingGrowth = "3fca5d38053677044a7ffd9a872d3a0a";
        private static JArray BardingMarks(ItemEntity item) => new JArray(item.Enchantments.Select(mark => (object)CavalierPlanTrace.Of(mark.Blueprint)).ToArray());

        // What happens to a companion that stays one, each by the game's own call: its owner goes to the reserve and is detached and comes back, it takes another
        // shape or grows for a moment, it is raised from the dead, or its owner's retraining is opened and given up. "during" is how the suit stands in between.
        private IEnumerator PlanBardingLife(Game game, UnitEntityData unit, BlueprintItemArmor suit, string act, JObject result)
        {
            var during = new JObject(); result["during"] = during; var player = game.Player;
            if (act == "shape" || act == "grow")
            {
                var buff = PlanBlueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(act == "shape" ? BardingShape : BardingGrowth);
                var held = unit.Buffs.AddBuff(buff, unit, TimeSpan.FromMinutes(5));
                if (held == null) throw new InvalidOperationException("The effect was not taken");
                try
                {
                    yield return PlanFrames(60);
                    during["on"] = BardingLook(game, unit, suit);
                    var asked = Time.unscaledTime; while (!BardingDrawnRightly(unit) && Time.unscaledTime - asked < 3f) yield return null;
                    during["drawn"] = BardingDrawn(unit);
                    // The same order a player could give now, by the rule every order goes through.
                    during["refusal"] = BardingEquipment.TakeOffRefusal(unit, unit.Body.Armor.MaybeArmor);
                }
                finally { if (PlayMayGoOn()) held.Remove(); else ReturnWhenClear("Barding effect", held.Remove); }
                yield return PlanFrames(60);
                yield break;
            }
            if (act == "woken")
            {
                // The game wakes whoever is down once the fight is over, unless the death is final; nothing is done here but waiting.
                yield return PlanWait(() => unit.Descriptor.State.IsConscious, 15, "the companion's own waking");
                PlanLease(fixturePair.Concat(new[] { unit }).Distinct().ToArray());
                yield return PlanFrames(60);
                yield break;
            }
            if (act == "sleep")
            {
                // The game's own rest, as its scenes order it: it raises whoever carries its rule for that, and heals the living.
                during["dead"] = BardingLook(game, unit, suit); var raises = (bool)unit.Descriptor.State.ResurrectOnRest; during["raises"] = raises;
                game.RestController.StartScripted(true);
                if (raises) yield return PlanWait(() => unit.Descriptor.State.IsConscious && unit.IsInGame, 20, "the companion raised by the rest"); else yield return PlanFrames(240);
                // The dead have no mind to hold still; it is taken again when the animal stands.
                if (raises && planDocument != null) PlanLease(fixturePair.Concat(new[] { unit }).Distinct().ToArray());
                yield return PlanFrames(60);
                yield break;
            }
            if (act == "raise")
            {
                if (!unit.Descriptor.State.IsDead) throw new InvalidOperationException("Nobody is dead");
                during["dead"] = BardingLook(game, unit, suit);
                // What the game's own revival spells do (ContextActionResurrect).
                unit.Descriptor.Resurrect(1f, true);
                yield return PlanWait(() => !unit.Descriptor.State.IsDead && unit.Descriptor.State.IsConscious && unit.IsInGame, 20, "the raised companion");
                if (planDocument != null) PlanLease(fixturePair.Concat(new[] { unit }).Distinct().ToArray());
                yield return PlanFrames(60);
                yield break;
            }
            var owner = unit.Descriptor.IsPet ? unit.Descriptor.Master.Value : unit;
            if (act == "cancel")
            {
                if (!player.Difficulty.RespecAllowed || PlanMounted(owner)) throw new InvalidOperationException("Retraining needs a dismounted owner");
                new Sprint8Build(logger).StartRespec(owner.Descriptor);
                var ui = game.UI.CharacterBuildController;
                HoldBuilder(ui, ui.LevelUpController, ui.Unit);
                during["opened"] = ui.LevelUpController.State.Mode.ToString();
                yield return PlanFrames(30);
                during["open"] = BardingLook(game, unit, suit);
                yield return PlanWait(ReleaseBuilder, 20, "the retraining given up");
                yield return PlanFrames(30);
                yield break;
            }
            var lease = fixturePair; PlanLease(lease.Where(other => other != owner && other != unit).ToArray());
            // A fault in between leaves the owner away in a run that has failed and whose world is never saved.
            player.RemoveCompanion(owner);
            yield return PlanFrames(10);
            during["reserve"] = BardingLook(game, unit, suit);
            during["reserved"] = player.RemoteCompanions.Any(other => other.UniqueId == owner.UniqueId) && !owner.IsInGame;
            player.AddCompanion(owner); owner.IsInGame = true;
            yield return PlanFrames(10);
            during["rejoined"] = BardingLook(game, unit, suit);
            player.DetachPartyMember(owner);
            yield return PlanFrames(10);
            during["detachment"] = BardingLook(game, unit, suit);
            during["detached"] = owner.IsDetached && unit.IsDetached;
            player.AttachPartyMember(owner);
            yield return PlanFrames(30);
            PlanLease(lease);
        }

        private static bool BardingOwn(BlueprintItem item) => item != null && KingmakerMountedCombat.Domain.BardingBlueprintIds.All.Any(identity => identity.Guid == item.AssetGuid);

        // ---- the trade window

        private IEnumerator PlanBardingTrade(Game game, bool buy, BlueprintItemArmor suit, string id, JObject result, UnitEntityData seller = null)
        {
            var trader = seller ?? game.EntityCreator.SpawnUnit(PlanBlueprint<BlueprintUnit>(BardingTrader), PlanOnSurface(planHome.HasValue ? PlanLanePoint(4f) : game.Player.MainCharacter.Value.Position + Vector3.right * 2f), Quaternion.identity, game.State.LoadedAreaState.MainState);
            var shots = new JArray(); result["shots"] = shots; Component window = null;
            var overlay = MovementScreenshotCaptureCoordinator.AcquireClosedUmmLease();
            try
            {
                yield return PlanFrames(5);
                result["trader"] = new JObject { ["name"] = trader.CharacterName, ["blueprint"] = CavalierPlanTrace.Of(trader.Blueprint), ["ownTable"] = ReferenceEquals(trader.VendorInventory, game.Player.SharedVendorTables.GetTable(PlanBlueprint<BlueprintSharedVendorTable>(planTable))) };
                if (seller == null) EventBus.RaiseEvent<IVendorUIHandler>(handler => handler.HandleTradeStarted(trader));
                else yield return PlanSquareTalk(game, seller, result);
                yield return PlanWait(() => game.Vendor.IsTrading && (window = BardingWindow("Kingmaker.UI.Vendor.VendorUI")) != null, 20, "the trade window");
                yield return PlanFrames(60);
                var group = BardingMember(window, buy ? "Store" : "PlayerStash");
                // The armor tab of the list, as its own button sets it.
                ((Kingmaker.UI.Vendor.FilterController)BardingMember(group, "Filter")).ChangeFilter(ItemsFilter.FilterType.Armor, true, true);
                yield return PlanFrames(30);
                if (suit == null) { yield return PlanBardingShelf(game, trader, group, result); yield return PlanWindowShot(overlay, shots, id, "barding"); yield break; }
                var goods = buy ? game.Vendor.ItemsForBuy : game.Vendor.ItemsForSell;
                Component widget = null;
                yield return BardingFind(group, item => ReferenceEquals(item.Blueprint, suit) && item.HoldingSlot == null, result, found => widget = found);
                result["listed"] = widget != null;
                if (widget == null) { yield return PlanWindowShot(overlay, shots, id, "barding"); throw new InvalidOperationException("The trade window does not show " + suit.name); }
                var thing = (ItemEntity)BardingMember(widget, "Item");
                result["thing"] = CavalierPlanTrace.Id(thing); result["name"] = thing.Name;
                result["price"] = buy ? game.Vendor.GetItemBuyPrice(thing) : game.Vendor.GetItemSellPrice(thing);
                result["pick"] = BardingClick(widget, 1);
                yield return PlanWait(() => goods.Items.Any(item => ReferenceEquals(item.Blueprint, suit)), 10, "the suit on the table");
                yield return PlanFrames(60);
                result["deal"] = game.Vendor.DealPrice; result["shownDeal"] = BardingWords(BardingMember(window, "Money") as Component); result["shownMoney"] = WindowText(BardingMember(window, "PlayerMoneyNow"));
                yield return PlanWindowShot(overlay, shots, id, "barding");
                var button = (Component)BardingMember(window, "DealButton");
                result["button"] = BardingTop(button);
                if ((bool?)result["button"]["reached"] != true) throw new InvalidOperationException("The deal button is covered");
                CavalierPublicSteps.PointerClick(button);
                yield return PlanWait(() => goods.Items.Count == 0, 10, "the deal");
                yield return PlanFrames(20);
                result["shownMoneyAfter"] = WindowText(BardingMember(window, "PlayerMoneyNow"));
            }
            finally
            {
                overlay.Dispose();
                if (window != null) ReturnWhenClear("Barding trade window", () => ((Kingmaker.UI.ServiceWindow.UIWindow)window).Show(false));
                if (seller == null) ReturnWhenClear("Barding trader", trader.Destroy);
            }
            yield return PlanWait(() => !game.Vendor.IsTrading && (seller != null || !trader.IsInState), 10, "the closed trade");
            if (seller != null) yield return PlanSquareLeave(game);
            result["left"] = true;
        }

        // The suits a merchant has, each with what the window has to show of it, and whether everything the game itself put on his table is there.
        private IEnumerator PlanBardingShelf(Game game, UnitEntityData trader, object group, JObject result)
        {
            var table = PlanBlueprint<BlueprintSharedVendorTable>(planTable); var seen = new HashSet<string>(StringComparer.Ordinal); var drawn = new Dictionary<string, JObject>(StringComparer.Ordinal); var scroll = BardingMember(group, "Scroll") as Component;
            Func<ItemEntity[]> suits = () => trader.VendorInventory.Items.Where(item => BardingOwn(item.Blueprint)).ToArray();
            for (var notches = 0; notches < 140 && !suits().All(item => seen.Contains(item.Blueprint.AssetGuid)); notches++)
            {
                foreach (var slot in ((IEnumerable)BardingMember(group, "Slots")).Cast<Component>().Where(slot => slot != null && slot.gameObject.activeInHierarchy && BardingMember(slot, "Item") is ItemEntity item && BardingOwn(item.Blueprint)))
                    if ((bool)BardingTop(slot)["reached"])
                    {
                        // What the window draws there, from the window: its picture, and its number if it shows one. The game shows none on armor, however many there are.
                        var shown = ((ItemEntity)BardingMember(slot, "Item")).Blueprint.AssetGuid; var label = BardingMember(slot, "CountLabel") as Component; var image = BardingMember(slot, "ItemImage"); seen.Add(shown);
                        drawn[shown] = new JObject { ["number"] = label != null && label.gameObject.activeInHierarchy ? WindowText(label) : null, ["icon"] = (image?.GetType().GetProperty("sprite")?.GetValue(image, null) as Sprite)?.name };
                    }
                if (scroll == null) break;
                var up = notches >= 60;
                WindowPointer(scroll, "OnScroll", data => data.GetType().GetProperty("scrollDelta").SetValue(data, new Vector2(0f, up ? 1f : -1f), null));
                yield return PlanFrames(5);
            }
            result["shelf"] = new JArray(suits().Select(item => (object)new JObject
            {
                ["item"] = CavalierPlanTrace.Of(item.Blueprint), ["count"] = item.Count, ["name"] = item.Name, ["text"] = item.Blueprint.Description, ["kind"] = item.Blueprint.SubtypeName, ["icon"] = item.Blueprint.Icon?.name, ["weight"] = item.Blueprint.Weight,
                ["price"] = game.Vendor.GetItemBuyPrice(item), ["back"] = game.Vendor.GetItemSellPrice(item), ["reached"] = seen.Contains(item.Blueprint.AssetGuid), ["drawn"] = drawn.TryGetValue(item.Blueprint.AssetGuid, out var picture) ? picture : null, ["enchantments"] = BardingMarks(item)
            }).ToArray());
            // What the game's own rows would give a new campaign, against what stands there. Nothing in this run buys or sells any of it.
            var given = new List<Kingmaker.Blueprints.Loot.LootEntry>();
            foreach (var row in table.ComponentsArray.OfType<Kingmaker.Blueprints.Loot.LootItemsPackFixed>().Where(row => !BardingOwn(row.Item.Item))) row.AddItemsTo(given);
            result["others"] = new JObject { ["kinds"] = given.Count, ["rows"] = new JArray(given.Select(entry => entry.Item.AssetGuid + "x" + entry.Count).OrderBy(row => row, StringComparer.Ordinal).Select(row => (object)row).ToArray()), ["missing"] = new JArray(given.Where(entry => trader.VendorInventory.Count(entry.Item) != entry.Count).Select(entry => (object)CavalierPlanTrace.Of(entry.Item)).ToArray()) };
        }

        // ---- the inventory window

        private IEnumerator PlanBardingInventory(Game game, UnitEntityData unit, BlueprintItemArmor suit, bool wear, bool refuse, string answer, string id, JObject result, bool marked = false, string by = null)
        {
            var shots = new JArray(); result["shots"] = shots; Component window = null; var tabs = game.UI.ServiceWindow.WindowTabs; var slot = unit.Body.Armor; var locked = false;
            if (tabs.IsShow) throw new InvalidOperationException("A window of the game is already open");
            var overlay = MovementScreenshotCaptureCoordinator.AcquireClosedUmmLease();
            try
            {
                // Behind a closing window the game goes back to whom the world has selected: this animal too, so that nothing but the window can refuse the answer.
                if (answer == "closing") { Kingmaker.UI.Selection.SelectionManager.Instance.SelectUnit(unit.View, true, true, false); yield return PlanFrames(5); }
                EventBus.RaiseEvent<IServiceWindowUIHandler>(handler => handler.HandleOpenInventory());
                yield return PlanWait(() => tabs.IsShow && GroupController.Instance.FullScreenEnabled && (window = BardingWindow("Kingmaker.UI.ServiceWindow.Inventory")) != null, 20, "the inventory window");
                yield return PlanFrames(60);
                // Whether the row of portraits has this unit's, whose click selects it.
                result["portrait"] = UIUtility.GetGroup(false, true).Contains(unit); result["animal"] = unit.CharacterName;
                GroupController.Instance.SelectUnit(unit);
                yield return PlanWait(() => ReferenceEquals(GroupController.Instance.GetCurrentCharacter(), unit), 10, "the unit's page");
                ((Kingmaker.UI.Vendor.FilterController)BardingMember(window, "Filter")).ChangeFilter(ItemsFilter.FilterType.Armor, true, true);
                yield return PlanFrames(60);
                var doll = BardingMember(window, "Doll"); var picture = (Component)BardingMember(window, "Placeholder");
                var place = ((IEnumerable)BardingMember(doll, "SlotList")).Cast<Component>().Single(item => BardingMember(item, "Type").ToString() == "Armor");
                result["picture"] = new JObject { ["shown"] = picture.gameObject.activeInHierarchy, ["corners"] = BardingCorners(picture), ["armorSlot"] = BardingCorners(place) };
                result["place"] = BardingTop(place);
                result["ownPlace"] = ReferenceEquals(BardingMember(place, "Slot"), slot);
                yield return PlanWindowShot(overlay, shots, id, "barding");
                var had = slot.MaybeItem;
                // Every slot's lock count: the list may change none, whoever holds it.
                Func<JArray> locks = () => new JArray(((IEnumerable)BardingMember(doll, "SlotList")).Cast<object>().Select(item => (object)(BardingMember(item, "Type") + "=" + ((Kingmaker.Items.Slots.ItemSlot)BardingMember(item, "Slot")).Lock.Count)).ToArray());
                Func<JToken> shows = () => BardingMember(place, "Item") is ItemEntity shown ? (JToken)CavalierPlanTrace.Id(shown) : null;
                result["locks"] = locks();
                Func<ItemEntity, bool> wanted = item => ReferenceEquals(item.Blueprint, suit) && item.HoldingSlot == null && (!marked || item.Enchantments.Count != 0);
                var panel = BardingInventoryPanel.Current; ItemEntity thing;
                if (by == "list")
                {
                    // Where the game's own page is not covered, the button on the name line lays the list over it.
                    if (panel.OpenButton == null) throw new InvalidOperationException("The page has no button for the list");
                    var opener = CompanionRenameSheetControl.ButtonOf(panel.OpenButton);
                    result["open"] = BardingTop(opener);
                    if ((bool)result["open"]["reached"]) WindowPointer(opener, "OnPointerClick", null);
                    yield return PlanFrames(20);
                    yield return PlanWindowShot(overlay, shots, id + "-list", "barding");
                }
                var listed = ReferenceEquals(panel?.Shown, unit);
                result["route"] = listed ? "panel" : "native";
                if (listed)
                {
                    // The mod's list on the drawing: its rows as they read, the stash row behind it, and one click on the button.
                    var behind = suit == null ? null : BardingWidget(BardingMember(window, "Stash"), wanted);
                    result["stash"] = behind == null ? null : BardingTop(behind);
                    result["rows"] = new JArray(panel.Rows.Select(line => (object)line.Text).ToArray());
                    var row = panel.Rows.FirstOrDefault(line => wear ? !line.TakeOff && line.Suit != null && wanted(line.Suit) : line.TakeOff);
                    if (row == null) throw new InvalidOperationException("The list does not show the suit: " + result["rows"]);
                    thing = row.Suit;
                    var button = CompanionRenameSheetControl.ButtonOf(row.Button);
                    result["click"] = BardingTop(button);
                    // The pointer's own press: a greyed button takes it like any other and has to do nothing.
                    result["gesture"] = "one click";
                    bardingQuestion = wear && had != null && row.Refusal == null ? "Put " + thing.Name + " on " + unit.CharacterName + " instead of " + had.Name + "?\n" + had.Name + " goes back to your inventory." : null;
                    if ((bool)result["click"]["reached"]) WindowPointer(button, "OnPointerClick", null);
                    if (wear && had != null && row.Refusal == null)
                    {
                        // One suit for another is asked about first; the answer is a click in the game's own box.
                        yield return PlanWait(() => NativeTextDialog.IsShown, 5, "the question before an exchange");
                        yield return PlanFrames(45);
                        result["asked"] = WindowWords(Kingmaker.UI.DialogMessageBox.Instance);
                        result["heldWhileAsked"] = ReferenceEquals(slot.MaybeItem, had);
                        yield return PlanWindowShot(overlay, shots, id + "-asked", "barding");
                        if (answer == "late")
                        {
                            // Over to the owner's portrait and back while the question stands: it belongs to a list that is gone.
                            GroupController.Instance.SelectUnit(unit.Descriptor.Master.Value); yield return PlanFrames(10);
                            GroupController.Instance.SelectUnit(unit); yield return PlanFrames(10);
                        }
                        // The answer comes in the very frame the window starts to close: the page behind it still counts as open for the game.
                        else if (answer == "closing") { tabs.ToggleShow(); result["closing"] = new JObject { ["window"] = tabs.IsShow, ["page"] = ((Kingmaker.UI.ServiceWindow.UIWindow)window).IsShow, ["current"] = GroupController.Instance.GetCurrentCharacter()?.UniqueId }; }
                        else if (answer == "locked") { slot.Lock.Retain(); locked = true; result["locks"] = locks(); }
                        // Only this very question gets an answer, whatever has happened since it was asked.
                        if (!BardingAsks()) throw new InvalidOperationException("Another question is shown: " + WindowWords(Kingmaker.UI.DialogMessageBox.Instance));
                        var reply = CompanionNameService.Current.Dialog.Button(answer != "no");
                        result["answer"] = BardingTop(reply);
                        if ((bool)result["answer"]["reached"]) WindowPointer(reply, "OnPointerClick", null);
                        yield return PlanWait(() => !NativeTextDialog.IsShown, 5, "the closed question");
                        bardingQuestion = null;
                    }
                }
                else
                {
                    var widget = place;
                    if (wear) yield return BardingFind(BardingMember(window, "Stash"), wanted, result, found => widget = found);
                    if (widget == null) throw new InvalidOperationException("The inventory does not show " + suit.name);
                    thing = (ItemEntity)BardingMember(widget, "Item");
                    result["gesture"] = by == "drag" ? "drag" : "double click";
                    result["click"] = by == "drag" ? BardingTop(widget) : BardingClick(widget, 2);
                    if (by == "drag" && (bool)result["click"]["reached"] && (bool)result["place"]["reached"])
                    {
                        // The row's picture is drawn from the stash and let go over the slot's.
                        Func<Component, Component> handle = item => item.GetComponentsInChildren<Component>(true).First(part => part.GetType().FullName == "Kingmaker.UI.DragNDrop.DragHandler");
                        WindowPointer(handle(widget), "OnBeginDrag", null); yield return PlanFrames(5);
                        // What the game itself holds at the pointer meanwhile.
                        result["drawn"] = typeof(Game).Assembly.GetType("Kingmaker.UI.DragNDrop.DragNDropManager", true).GetProperty("ItemBeingDragged").GetValue(null, null) is GameObject drawn && drawn != null && drawn.transform.IsChildOf(widget.transform);
                        WindowPointer(handle(place), "OnDrop", null); WindowPointer(handle(widget), "OnEndDrag", null);
                    }
                }
                result["thing"] = CavalierPlanTrace.Id(thing);
                Func<bool> done = () => wear ? ReferenceEquals(slot.MaybeItem, thing) : slot.MaybeItem == null;
                var from = elapsedSeconds;
                while (elapsedSeconds - from < 3 && !done()) yield return null;
                result["done"] = done();
                // From the moment the game's slot holds the other suit until the animal wears its armor, or none.
                if (done()) { var changed = Time.unscaledTime; while (!BardingDrawnRightly(unit) && Time.unscaledTime - changed < 3f) yield return null; result["drawnAfter"] = BardingDrawnRightly(unit) ? new JValue(Math.Round(Time.unscaledTime - changed, 3)) : JValue.CreateNull(); }
                if (!wear && done()) result["returned"] = had != null && had.HoldingSlot == null && ReferenceEquals(had.Collection, game.Player.Inventory);
                yield return PlanFrames(30);
                yield return PlanWindowShot(overlay, shots, id + "-then", "barding");
                result["outcome"] = listed ? panel.LastOutcome : null;
                // Both views at the same moment, before anything draws the page again.
                result["shownThen"] = new JObject { ["slot"] = shows(), ["list"] = panel.Shown == null ? null : new JArray(panel.Rows.Select(line => (object)line.Text).ToArray()), ["wornRow"] = panel.Rows.Where(line => line.TakeOff).Select(line => CavalierPlanTrace.Id(line.Suit)).FirstOrDefault() };
                if (by == "list" && panel.Shown == null) result["closed"] = true;
                else if (by == "list")
                {
                    // Back to the game's own page: its slot has to show what the list left there.
                    var back = CompanionRenameSheetControl.ButtonOf(panel.Rows[0].Button);
                    result["back"] = BardingTop(back);
                    if ((bool)result["back"]["reached"]) WindowPointer(back, "OnPointerClick", null);
                    yield return PlanFrames(20);
                    result["closed"] = panel.Shown == null;
                }
                result["locksAfter"] = locks();
                if (by != null) { result["slotShows"] = shows(); result["slotReached"] = BardingTop(place)["reached"]; }
                var numbers = BardingMember(BardingMember(window, "Sheet"), "MainDefense");
                result["sheet"] = new JObject { ["ac"] = WindowText(BardingMember(numbers, "ACValue")), ["touch"] = WindowText(BardingMember(numbers, "TouchACValue")), ["flatFooted"] = WindowText(BardingMember(numbers, "FlatFootedACValue")), ["speed"] = WindowText(BardingMember(numbers, "SpeedValue")) };
                if (done() == refuse) throw new InvalidOperationException((wear ? "Putting on " : "Taking off ") + (refuse ? "was not refused" : "did not happen: " + result["click"]));
            }
            finally
            {
                bardingQuestion = null;
                if (locked) slot.Lock.Release();
                overlay.Dispose();
                ReturnWhenClear("Barding inventory window", () => { if (tabs.IsShow) tabs.ToggleShow(); });
            }
            yield return PlanWait(() => !tabs.IsShow && !GroupController.Instance.FullScreenEnabled && !tabs.gameObject.activeSelf, 10, "the closed inventory");
        }

        // The one message box a plan expects: this step's own question before an exchange, word for word, and only while the step waits for it. Any
        // other dialog still ends the run (RuntimeAutomationHost.CavalierIsolatedCold.cs).
        private string bardingQuestion;
        // The numbers and the gifts in the question are left out here; the reader compares them with the sheet and with the suits.
        private bool BardingAsks() => bardingQuestion != null && !Game.Instance.IsModeActive(Kingmaker.GameModes.GameModeType.Dialog) && NativeTextDialog.IsShown &&
            BardingBareQuestion(WindowText(BardingMember(Kingmaker.UI.DialogMessageBox.Instance, "m_Messagelabel"))) == PlainWords(bardingQuestion);
        private static string BardingBareQuestion(string text) => System.Text.RegularExpressions.Regex.Replace(PlainWords(text), @"(?<=\?) (Armor Class \d+ to \d+, speed \d+ to \d+\.( Attack [+-]\d+\.)?( (Mobility|Athletics|Stealth)[^.?]*[+-]\d+\.| What it changes on armor checks shows once it is worn\.)?|What it changes on the sheet shows once it is worn\.)( (Gains|Loses) [^.?]+\.)?(?= )", "");
        // The box gives the first letter a tag of its own.
        private static string PlainWords(string text) => System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(text ?? "", "<[^>]*>", ""), "\\s+", " ").Trim();

        // What stands on the page as the player goes from portrait to portrait, closes the window and opens it again, turns the pages of a long list
        // and reads a suit's tooltip. The suits that make the list long are the plan's own and gone again before the step ends.
        private IEnumerator PlanBardingPages(Game game, UnitEntityData unit, BlueprintItemArmor suit, string id, JObject result)
        {
            var shots = new JArray(); result["shots"] = shots; var seen = new JArray(); result["seen"] = seen; Component window = null; var tabs = game.UI.ServiceWindow.WindowTabs;
            var rider = unit.Descriptor.Master.Value; var extra = new List<ItemEntity>(); object scaler = null; System.Reflection.PropertyInfo size = null; object usual = null;
            if (tabs.IsShow) throw new InvalidOperationException("A window of the game is already open");
            Action<string> see = what =>
            {
                var panel = BardingInventoryPanel.Current; var parts = window.GetComponentsInChildren<Transform>(false).Select(item => item.name).ToArray();
                seen.Add(new JObject { ["what"] = what, ["portrait"] = UIUtility.GetGroup(false, true).Contains(GroupController.Instance.GetCurrentCharacter()), ["on"] = GroupController.Instance.GetCurrentCharacter()?.UniqueId, ["shown"] = panel.Shown?.UniqueId, ["lists"] = parts.Count(name => name == "KMC_Barding"),
                    ["buttons"] = parts.Count(name => name.StartsWith("KMC_BardingRow", StringComparison.Ordinal)), ["pictures"] = parts.Count(name => name == "KMC_Icon"), ["openers"] = parts.Count(name => name == "KMC_BardingOpen"), ["rows"] = new JArray(panel.Rows.Select(row => (object)row.Text).ToArray()) });
            };
            var overlay = MovementScreenshotCaptureCoordinator.AcquireClosedUmmLease();
            try
            {
                for (var visit = 0; visit < 2; visit++)
                {
                    EventBus.RaiseEvent<IServiceWindowUIHandler>(handler => handler.HandleOpenInventory());
                    yield return PlanWait(() => tabs.IsShow && GroupController.Instance.FullScreenEnabled && (window = BardingWindow("Kingmaker.UI.ServiceWindow.Inventory")) != null, 20, "the inventory window");
                    yield return PlanFrames(45);
                    var turn = 0;
                    foreach (var who in new[] { rider, unit, rider, unit })
                    {
                        GroupController.Instance.SelectUnit(who);
                        yield return PlanWait(() => ReferenceEquals(GroupController.Instance.GetCurrentCharacter(), who), 10, "the unit's page");
                        yield return PlanFrames(10);
                        see((ReferenceEquals(who, rider) ? "rider" : "animal") + visit + (turn++ < 2 ? "" : "-again"));
                    }
                    if (visit > 0) break;
                    tabs.ToggleShow();
                    yield return PlanWait(() => !tabs.IsShow && !tabs.gameObject.activeSelf, 10, "the closed inventory");
                }
                var row = CompanionRenameSheetControl.ButtonOf(BardingInventoryPanel.Current.Rows.First(line => line.Suit != null).Button);
                WindowPointer(row.GetComponent("TooltipTrigger"), "OnPointerEnter", null);
                yield return PlanFrames(90);
                result["tooltip"] = BardingWords(game.UI.TooltipsController);
                yield return PlanWindowShot(overlay, shots, id + "-tooltip", "barding");
                WindowPointer(row.GetComponent("TooltipTrigger"), "OnPointerExit", null);
                for (var count = 0; count < 8; count++) extra.Add(game.Player.Inventory.Add(suit));
                GroupController.Instance.SelectUnit(rider); yield return PlanFrames(10); GroupController.Instance.SelectUnit(unit); yield return PlanFrames(10);
                see("long");
                yield return PlanWindowShot(overlay, shots, id + "-long", "barding");
                var next = CompanionRenameSheetControl.ButtonOf(BardingInventoryPanel.Current.NextPage);
                result["next"] = BardingTop(next);
                if ((bool)result["next"]["reached"]) WindowPointer(next, "OnPointerClick", null);
                yield return PlanFrames(10);
                see("turned");
                // The same page as a player with a smaller interface has it: the game's own scaler (its CanvasScalerWorkaround) with a larger page, put back afterwards.
                scaler = window.GetComponentsInParent<Component>(true).First(item => item.GetType().FullName == "Kingmaker.UI.CanvasScalerWorkaround");
                size = scaler.GetType().GetProperty("referenceResolution"); usual = size.GetValue(scaler, null);
                size.SetValue(scaler, (Vector2)usual * 1.3f, null);
                yield return PlanFrames(20);
                GroupController.Instance.SelectUnit(rider); yield return PlanFrames(10); GroupController.Instance.SelectUnit(unit); yield return PlanFrames(20);
                see("small");
                yield return PlanWindowShot(overlay, shots, id + "-small", "barding");
            }
            finally
            {
                if (usual != null) size.SetValue(scaler, usual, null);
                foreach (var item in extra) game.Player.Inventory.Remove(item);
                overlay.Dispose();
                ReturnWhenClear("Barding inventory window", () => { if (tabs.IsShow) tabs.ToggleShow(); });
            }
            yield return PlanWait(() => !tabs.IsShow && !GroupController.Instance.FullScreenEnabled && !tabs.gameObject.activeSelf, 10, "the closed inventory");
        }

        // ---- the game's widgets, whose types this mod does not reference

        private static Component BardingWindow(string type) =>
            UnityEngine.Object.FindObjectsOfType(typeof(Game).Assembly.GetType(type, true)).Cast<Component>().SingleOrDefault(item => item.gameObject.activeInHierarchy && ((Kingmaker.UI.ServiceWindow.UIWindow)item).IsShow);

        private static object BardingMember(object of, string name)
        {
            for (var type = of.GetType(); type != null; type = type.BaseType)
            {
                var property = type.GetProperty(name, WindowMembers | System.Reflection.BindingFlags.DeclaredOnly);
                if (property != null) return property.GetValue(of, null);
                var field = type.GetField(name, WindowMembers | System.Reflection.BindingFlags.DeclaredOnly);
                if (field != null) return field.GetValue(of);
            }
            throw new MissingMemberException(of.GetType().FullName, name);
        }

        private static Component BardingWidget(object group, Func<ItemEntity, bool> wanted) =>
            ((IEnumerable)BardingMember(group, "Slots")).Cast<Component>().FirstOrDefault(slot => slot != null && slot.gameObject.activeInHierarchy && BardingMember(slot, "Item") is ItemEntity item && wanted(item));

        // The lists draw only the rows that fit: the mouse wheel over the list, a notch at a time, until the row stands where the pointer meets it.
        private IEnumerator BardingFind(object group, Func<ItemEntity, bool> wanted, JObject result, Action<Component> found)
        {
            // The window remembers where its list stood, so what is wanted may be above: down to the end, then back up.
            var scroll = BardingMember(group, "Scroll") as Component;
            for (var notches = 0; ; notches++)
            {
                var widget = BardingWidget(group, wanted);
                result["notches"] = notches;
                if (widget != null && ((bool)BardingTop(widget)["reached"] || scroll == null) || scroll == null || notches == 140) { found(widget); yield break; }
                var up = notches >= 60;
                WindowPointer(scroll, "OnScroll", data => data.GetType().GetProperty("scrollDelta").SetValue(data, new Vector2(0f, up ? 1f : -1f), null));
                yield return PlanFrames(5);
            }
        }

        private static JArray BardingWords(Component of) => WindowWords(of);

        private static JArray BardingCorners(Component of)
        {
            var corners = new Vector3[4]; ((RectTransform)of.transform).GetWorldCorners(corners);
            return new JArray(new[] { corners[0], corners[2] }.Select(corner => BardingScreen(of, corner)).SelectMany(point => new object[] { Math.Round(point.x), Math.Round(point.y) }).ToArray());
        }

        private static Vector2 BardingScreen(Component of, Vector3 point)
        {
            var canvas = of.GetComponentsInParent<Component>(true).Last(item => item != null && item.GetType().Name == "Canvas");
            var camera = canvas.GetType().GetProperty("worldCamera").GetValue(canvas, null) as Camera;
            return canvas.GetType().GetProperty("renderMode").GetValue(canvas, null).ToString() == "ScreenSpaceOverlay" || camera == null ? (Vector2)point : (Vector2)camera.WorldToScreenPoint(point);
        }

        // What the game's pointer would meet at the middle of a widget, topmost first, and whether that is the widget itself.
        private static JObject BardingTop(Component widget) => BardingTop(widget, out _);
        private static JObject BardingTop(Component widget, out object pointer)
        {
            var corners = new Vector3[4]; ((RectTransform)widget.transform).GetWorldCorners(corners);
            var at = BardingScreen(widget, (corners[0] + corners[2]) / 2f);
            var assembly = System.Reflection.Assembly.Load("UnityEngine.UI"); var systems = assembly.GetType("UnityEngine.EventSystems.EventSystem", true);
            var system = systems.GetProperty("current").GetValue(null, null);
            if (system == null) throw new InvalidOperationException("No native event system");
            pointer = Activator.CreateInstance(assembly.GetType("UnityEngine.EventSystems.PointerEventData", true), system);
            pointer.GetType().GetProperty("position").SetValue(pointer, at, null);
            var hits = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(assembly.GetType("UnityEngine.EventSystems.RaycastResult", true)));
            systems.GetMethod("RaycastAll").Invoke(system, new[] { pointer, hits });
            var met = hits.Cast<object>().Select(hit => (GameObject)hit.GetType().GetProperty("gameObject").GetValue(hit, null)).ToArray();
            return new JObject { ["at"] = new JArray(Math.Round(at.x), Math.Round(at.y)), ["reached"] = met.Length != 0 && met[0].transform.IsChildOf(widget.transform),
                ["met"] = new JArray(met.Take(4).Select(item => (object)((item.transform.parent == null ? "" : item.transform.parent.name + "/") + item.name)).ToArray()) };
        }

        // One or two presses of the left button at the middle of a widget: nothing happens if something else lies on top.
        private static JObject BardingClick(Component widget, int times)
        {
            var row = BardingTop(widget, out var pointer);
            if ((bool)row["reached"])
                for (var press = 0; press < times; press++)
                    foreach (var handler in new[] { "OnPointerDown", "OnPointerUp" }) widget.GetType().GetMethod(handler, WindowMembers).Invoke(widget, new[] { pointer });
            return row;
        }
    }
}
