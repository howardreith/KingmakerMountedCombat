using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UI.SettingsUI;
using KingmakerMountedCombat.Domain;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject strike = new JObject();
        private NativeModeTransitionProbe strikeMode;
        private Phase3dHorseScenarioTranche.NativeAutomaticEndProbe strikeEnd;
        private int? riderInit, horseInit;
        private TurnController endedStrikeTurn;

        private bool PrepareStrike(Game game)
        {
            if (!ReferenceEquals(fixtureEvidence["strike"], strike)) throw new InvalidOperationException("Strike evidence detached");
            if (!fixtureAdmission.StrikeTurns) return true;
            if (game.Player.IsInCombat) throw new InvalidOperationException("Strike preparation in combat");
            if (strikeMode == null) strikeMode = new NativeModeTransitionProbe(true);
            if (!strikeMode.TemporaryValueIsCurrent) { strikeMode.DispatchTemporaryValueIfRequired(); return false; }
            strikeEnd = new Phase3dHorseScenarioTranche.NativeAutomaticEndProbe(false);
            var rider = fixtureAdmission.Rider.Stats.Initiative;
            var horse = fixtureAdmission.Horse.Stats.Initiative;
            riderInit = rider.BaseValue;
            horseInit = horse.BaseValue;
            // Same pre-combat native initiative fixture as Sprint 7. No turn, action
            // or preparation is granted to either member.
            rider.BaseValue = request.Scenario == "cavalier-strike-rider" ? 40 : -40;
            horse.BaseValue = -rider.BaseValue;
            return true;
        }

        private void ReleaseStrikeMode()
        {
            if (strikeMode == null) return;
            try
            {
                try { if (riderInit.HasValue) fixtureAdmission.Rider.Stats.Initiative.BaseValue = riderInit.Value; }
                finally { if (horseInit.HasValue) fixtureAdmission.Horse.Stats.Initiative.BaseValue = horseInit.Value; }
            }
            finally
            {
                try { strikeEnd?.Dispose(); }
                finally { strikeMode.Dispose(); }
            }
            var prior = strikeMode.OriginalRawCacheHadValue ? (bool?)strikeMode.OriginalValue : null;
            strike["modeChanged"] = strikeMode.TemporaryDeliveryAttempted;
            strike["callbackRestored"] = strikeMode.RestoreDeliveryCompleted;
            strike["preferencesSame"] = strikeMode.TemporaryDeliveryAttempted ? strikeMode.PersistedValueUnchanged :
                strikeMode.PersistedMatchesOriginal;
            strike["modeCacheRestored"] = prior == strikeMode.CurrentRawCacheValue;
            strike["endCacheRestored"] = strikeEnd?.Restored == true && strikeEnd.MatchesOriginal;
            strike["restored"] = (bool)strike["endCacheRestored"] && (bool)strike["modeCacheRestored"] &&
                (bool)strike["preferencesSame"] && strikeMode.TemporaryDeliveryAttempted == strikeMode.RestoreDeliveryCompleted &&
                fixtureAdmission.Rider.Stats.Initiative.BaseValue == riderInit && fixtureAdmission.Horse.Stats.Initiative.BaseValue == horseInit;
            strikeMode = null;
            if (!(bool)strike["restored"]) throw new InvalidOperationException("Strike mode restoration");
        }

        private bool StrikeRiderTurn()
        {
            var controller = Game.Instance.TurnBasedCombatController;
            var turn = controller.CurrentTurn;
            var unit = turn?.Unit;
            if (unit == null || !CombatController.IsInTurnBasedCombat()) return false;
            if (unit == fixtureAdmission.Rider) return Chunk7NativeFixture.ReadyForTurnInput(turn);
            if (turn != endedStrikeTurn && unit.IsDirectlyControllable && unit.Commands.Empty && !unit.AreHandsBusyWithAnimation &&
                turn.CanEndTurnAndNoActing() && !controller.WaitingForUI && Phase3dHorseScenarioTranche.GetPendingNextUnit(controller) == null)
            {
                var lease = fixtureTargets.NonPairPartyAiLease;
                if (unit != fixtureAdmission.Horse && !(lease.OwnsExactMember(unit) && lease.ValidateActive()))
                    throw new InvalidOperationException("Foreign turn");
                Game.Instance.PauseBind();
                endedStrikeTurn = turn;
            }
            return false;
        }

        // Select a point before provisioning. Never move an actor to manufacture a lane.
        private Vector3 StrikePoint()
        {
            var mover = fixtureAdmission.OnFoot ? ChargeRider : ChargeHorse;
            var start = mover.Position;
            foreach (float radius in new[] { 9f, 8f, 7.5f })
                for (int angle = 0; angle < 360; angle += 15)
                {
                    var wanted = start + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                    var near = ObstacleAnalyzer.GetNearestNode(wanted);
                    var point = near.clampedPosition;
                    if (fixtureAdmission.Ranger && (Vector3.Distance(point,fixtureAdmission.Rider.Position) < 7f ||
                        Vector3.Distance(point,fixtureAdmission.Rider.Position) > 10f)) continue;
                    if (near.node == null || !near.node.Walkable || (point - wanted).sqrMagnitude > .09f ||
                        ObstacleAnalyzer.TraceAlongNavmesh(start, point) != point) continue;
                    var travel = point - start;
                    travel.y = 0f;
                    if (travel.sqrMagnitude < 49f) continue;
                    if (Game.Instance.State.Units.Any(u =>
                    {
                        if (!u.IsInGame || u == ChargeRider || (!fixtureAdmission.OnFoot && u == ChargeHorse) || u.View == null) return false;
                        float t = Vector3.Dot(u.Position - start, travel) / travel.sqrMagnitude;
                        float limit = u.View.Corpulence + mover.View.Corpulence;
                        // Retain actual clearance at the settled origin. Check the extra margin
                        // one step away only for bodies the pair is already moving away from.
                        var nearest = start + travel * Mathf.Clamp01(t);
                        if (t <= 0f && ChallengeHorizontalDistance(u.Position, start) > limit)
                            nearest = start + travel.normalized * .5f;
                        return ChallengeHorizontalDistance(u.Position, nearest) <= limit + .1f;
                    })) continue;
                    return point;
                }
            throw new InvalidOperationException("No charge corridor");
        }

        private static Buff StrikeBuff(UnitEntityData actor) => actor.Buffs.Enumerable.SingleOrDefault(
            b => ReferenceEquals(b.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff));

        private static int StrikeId(object value) => value == null ? 0 : RuntimeHelpers.GetHashCode(value);
        private static int StrikeArmor(UnitEntityData actor) => actor.Stats.AC.Modifiers.Where(m =>
            ReferenceEquals(m.Source?.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff)).Sum(m => m.ModValue);

        private sealed class StrikeRolls : IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleDealDamage>, IDisposable
        {
            private readonly RuntimeAutomationHost host;
            private readonly MountedCombatController combat;
            private readonly CavalierClassGraph graph;
            private readonly IDisposable subscription;
            internal readonly JArray Rows = new JArray();

            internal StrikeRolls(RuntimeAutomationHost host, MountedCombatController combat, CavalierClassGraph graph)
            {
                this.host = host;
                this.combat = combat;
                this.graph = graph;
                subscription = EventBus.Subscribe(this);
            }

            public void Dispose() => subscription.Dispose();
            private RuleAttackRoll observed;
            internal UnitAttack FootOrder { get; private set; }
            internal bool FootSettled() => FootOrder != null && FootOrder.IsActed && FootOrder.IsFinished &&
                FootOrder.Result == UnitCommand.ResultType.Success && FootOrder.IsCharge &&
                ReferenceEquals(FootOrder.Executor, host.ChargeRider) && ReferenceEquals(FootOrder.Target, host.fixtureTargets.Target) &&
                observed != null && ReferenceEquals(FootOrder.LastAttackRule, observed.RuleAttackWithWeapon);
            public void OnEventAboutToTrigger(RuleDealDamage damage) { }
            public void OnEventDidTrigger(RuleDealDamage damage)
            {
                if (!(host.fixtureAdmission.Ranger || host.fixtureAdmission.OnFoot) || damage.Initiator != host.ChargeRider) return;
                try
                {
                    if (observed == null || !observed.IsHit || !ReferenceEquals(observed, damage.AttackRoll) ||
                        !ReferenceEquals(observed.Target, damage.Target) || Rows.Count != 1 || Rows[0]["packet"] != null || damage.IsFake)
                        throw new InvalidOperationException("Unattributed charge damage");
                    Rows[0]["packet"] = new JObject { ["actor"] = damage.Initiator.UniqueId, ["target"] = damage.Target.UniqueId,
                        ["frame"] = Time.frameCount, ["roll"] = StrikeId(observed), ["attack"] = StrikeId(observed.RuleAttackWithWeapon),
                        ["rule"] = StrikeId(damage), ["beforeDifficulty"] = damage.DamageBeforeDifficulty, ["damage"] = damage.Damage };
                }
                catch (Exception e) { host.challengeRollErrors.Add(e.ToString()); }
            }

            public void OnEventAboutToTrigger(RuleAttackRoll roll) { }
            public void OnEventDidTrigger(RuleAttackRoll roll)
            {
                var rider = host.ChargeRider;
                var horse = host.ChargeHorse;
                if (roll.Initiator != rider && roll.Initiator != horse) return;
                try
                {
                    if (host.fixtureAdmission.OnFoot && host.relationship.World.Registry.FindOwner(rider) != null)
                        throw new InvalidOperationException("Unexpected pair");
                    if (Rows.Count >= 16) throw new InvalidOperationException("Strike roll bound");
                    UnitAttack command = host.fixtureAdmission.OnFoot ?
                        rider.Commands.Raw.OfType<UnitAttack>().Single(c => c.IsCharge && c.Target == host.fixtureTargets.Target &&
                            ReferenceEquals(c.Executor, rider) && ReferenceEquals(c.LastAttackRule, roll.RuleAttackWithWeapon)) :
                        combat.OwnedChargeCommand;
                    var buff = StrikeBuff(rider);
                    var weapon = roll.RuleAttackWithWeapon;
                    // Stock AttackOfOpportunityAttackBonus adds a temporary stat modifier
                    // at the outer roll. Only the extra +2 belongs to the inner rule list.
                    var stock = rider.Stats.AdditionalAttackBonus.Modifiers.Where(m =>
                        ReferenceEquals(m.Source?.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff)).ToArray();
                    var bonuses = roll.AttackBonusRule.BonusSources;
                    var source = rider.Descriptor.GetFact(graph.Charge);
                    var row = new JObject {
                        ["frame"] = Time.frameCount, ["actor"] = roll.Initiator.UniqueId, ["target"] = roll.Target.UniqueId,
                        ["pair"] = host.fixtureAdmission.OnFoot ? null : host.CaptureChallengePair(), ["order"] = StrikeId(command),
                        ["attack"] = StrikeId(weapon), ["last"] = StrikeId(command?.LastAttackRule),
                        ["roll"] = StrikeId(roll), ["d20"] = (int)roll.Roll, ["hit"] = roll.IsHit,
                        ["weapon"] = roll.Weapon.Blueprint.AssetGuid, ["melee"] = roll.Weapon.Blueprint.IsMelee,
                        ["opportunity"] = weapon.IsAttackOfOpportunity, ["charge"] = weapon.IsCharge,
                        ["buff"] = StrikeId(buff), ["feature"] = StrikeId(source), ["ac"] = StrikeArmor(rider),
                        ["confirmed"] = roll.IsCriticalConfirmed, ["attackBonus"] = roll.AttackBonus,
                        ["stock"] = new JArray(stock.Select(m => new JObject {
                            ["id"] = StrikeId(m.Source), ["blueprint"] = m.Source.Blueprint.AssetGuid, ["value"] = m.ModValue })),
                        ["sources"] = new JArray(bonuses.Select(b => new JObject {
                            ["id"] = StrikeId(b.Source), ["blueprint"] = b.Source?.Blueprint.AssetGuid, ["value"] = b.Bonus })),
                        ["damage"] = new JArray(rider.Stats.AdditionalDamage.Modifiers
                            .Where(m => ReferenceEquals(m.Source?.Blueprint, graph.Challenge) || ReferenceEquals(m.Source?.Blueprint, graph.Charge))
                            .Select(m => new JObject { ["value"] = m.ModValue, ["source"] = m.Source.Blueprint.AssetGuid,
                                ["descriptor"] = m.ModDescriptor.ToString() })),
                        ["calculation"] = NativeAttackBonusEvidence.Capture(roll)
                    };
                    if (host.request.Scenario == "cavalier-strike-pounce")
                    {
                        row["marks"] = CavalierChallengeService.Current.Count;
                        row["targetMarks"] = roll.Target.Descriptor.Buffs.Enumerable.Count(v => ReferenceEquals(v.Blueprint, graph.ChallengeMark));
                    }
                    Rows.Add(row);
                    observed = roll;
                    if (host.fixtureAdmission.OnFoot) FootOrder = command;
                    var plus = bonuses.Where(b => ReferenceEquals(b.Source?.Blueprint, graph.Charge)).ToArray();
                    int eligible = !host.fixtureAdmission.OnFoot && !host.fixtureAdmission.Ranger && host.fixtureAdmission.LevelGoal >= 3 ? 1 : 0;
                    int expected = Rows.Count == 1 ? eligible : 0;
                    if ((Rows.Count > 1 && host.request.Scenario != "cavalier-strike-pounce") || command == null || !ReferenceEquals(weapon, command.LastAttackRule) ||
                        rider != roll.Initiator || roll.Target != host.fixtureTargets.Target || (Rows.Count == 1 && !weapon.IsCharge) ||
                        !roll.Weapon.Blueprint.IsMelee || weapon.IsAttackOfOpportunity || buff == null || !buff.Active ||
                        stock.Length != 1 || !ReferenceEquals(stock[0].Source, buff) || stock[0].ModValue != 2 ||
                        bonuses.Any(b => ReferenceEquals(b.Source, buff)) || plus.Length != expected ||
                        plus.Any(b => !ReferenceEquals(source, b.Source) || b.Bonus != 2) || StrikeArmor(rider) != (eligible == 0 ? -2 : 0))
                        throw new InvalidOperationException("Charge roll contribution");
                }
                catch (Exception e) { host.challengeRollErrors.Add(e.ToString()); }
            }
        }

        private Vector3 StrikeSide(UnitEntityData rider, UnitEntityData mark, UnitEntityData horse)
        {
            foreach (float radius in new[] { 3.5f, 4.5f, 5.5f })
                for (int step = 0; step < 16; step++)
                {
                    var point = horse.Position + Quaternion.Euler(0f, step * 22.5f, 0f) * Vector3.forward * radius;
                    var near = ObstacleAnalyzer.GetNearestNode(point);
                    var p = near.clampedPosition;
                    if (near.node != null && near.node.Walkable && (p-point).magnitude < .3f &&
                        ObstacleAnalyzer.TraceAlongNavmesh(horse.Position, p) == p &&
                        (p-mark.Position).magnitude > mark.View.Corpulence + 2f &&
                        Game.Instance.State.Units.All(u => !u.IsInGame || u.View == null ||
                            (p-u.Position).magnitude > u.View.Corpulence + mark.View.Corpulence + .1f)) return p;
                }
            throw new InvalidOperationException("No clear adjacent bystander placement");
        }

        private UnitEntityData ChargeRider => fixtureAdmission.Ranger ? fixtureAdmission.SecondRider : fixtureAdmission.Rider;
        private UnitEntityData ChargeHorse => fixtureAdmission.Ranger ? fixtureAdmission.SecondHorse : fixtureAdmission.Horse;
        private bool rangerPrepared;
        private int rangerHands = -1;
        private object rangerWeapon;

        private bool RestoreRangerHands()
        {
            if (rangerHands < 0) return true;
            fixtureAdmission.AssertRanger();
            var rider = ChargeRider;
            if (Game.Instance.Player.IsInCombat || !rider.Commands.Empty || GameHandsPending(rider)) return false;
            if (rider.Body.CurrentHandEquipmentSetIndex != rangerHands)
            {
                rider.Body.CurrentHandEquipmentSetIndex = rangerHands;
                return false;
            }
            if (!ReferenceEquals(rangerWeapon, rider.GetFirstWeapon())) throw new InvalidOperationException("Ranger hands changed");
            strike["ranger"]["handsRestored"] = true;
            rangerHands = -1;
            return true;
        }

        private IEnumerator PrepareStrikeRanger(Game game)
        {
            fixtureAdmission.AssertLive();
            var roster = game.Player.PartyCharacters.Select(c => c.Value).ToArray();
            var build = new Sprint8Build(logger)
            {
                Race = ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid),
                ClassFor = level => ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Chunk7OrdinaryBuildDriver.RangerClassGuid),
                Name = "KMC Ranger", AvoidOption = CreateFaultingForeignOption
            };
            build.Choices[HorseCompanionBlueprintService.HuntersBondGuid] = HorseCompanionBlueprintService.RangerSelectionGuid;
            build.Choices[HorseCompanionBlueprintService.RangerSelectionGuid] = HorseCompanionBlueprintService.FeatureGuid;
            var ui = game.UI.CharacterBuildController;
            if (game.Player.IsInCombat || ui == null || ui.LevelUpController != null || CavalierDialogShown() ||
                CavalierClass.PrivatelyPublished) throw new InvalidOperationException("Hire not ready");
            var auto = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            var baseline = FixtureRewards(game, fixtureAdmission.Rider);
            try
            {
                SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
                build.StartHire();
                var controller = ui.LevelUpController;
                void RequireHire()
                {
                    fixtureAdmission.AssertLive();
                    if (controller == null || !ReferenceEquals(ui, game.UI.CharacterBuildController) ||
                        !ReferenceEquals(controller, ui.LevelUpController) || !ReferenceEquals(ui.Unit, build.Hired) ||
                        !ReferenceEquals(controller.Unit, build.Hired)) throw new InvalidOperationException("Ranger builder replaced");
                }
                try
                {
                    yield return null;
                    RequireHire();
                    if (build.CommitBuilderLevel(RequireHire) || build.Hired.Progression.CharacterLevel != 1)
                        throw new InvalidOperationException("Ranger initial commit");
                }
                finally
                {
                    if (ReferenceEquals(ui, game.UI.CharacterBuildController) && controller != null &&
                        ReferenceEquals(controller, ui.LevelUpController) && ReferenceEquals(ui.Unit, build.Hired) &&
                        ReferenceEquals(controller.Unit, build.Hired)) controller.Cancel();
                }
            }
            finally { SettingsRoot.Instance.AutoLevelup.CurrentValue = auto; }
            if (SettingsRoot.Instance.AutoLevelup.CurrentValue != auto || build.Hired == null || roster.Contains(build.Hired.Unit))
                throw new InvalidOperationException("Ranger commit");
            var actor = build.Hired.Unit;
            Sprint8Build.BringToField(actor, game.Player.MainCharacter.Value.Position);
            var prog = actor.Descriptor.Progression;
            for (int next = 2; next <= 4; next++)
            {
                fixtureAdmission.AssertLive();
                int xp = BlueprintRoot.Instance.Progression.XPTable.GetBonus(next);
                if (prog.CharacterLevel != next - 1 || prog.Experience >= xp || game.Player.ExperienceRatePercent != 100 ||
                    !actor.IsInGame || !actor.IsInState || actor.ShouldBeDestroyed || !ReferenceEquals(actor.Descriptor, build.Hired) ||
                    !game.Player.PartyCharacters.Any(c => ReferenceEquals(c.Value,actor)))
                    throw new InvalidOperationException("Ranger advancement");
                prog.GainExperience(xp - prog.Experience, false);
                build.CommitOwnLevel(actor.Descriptor);
                yield return null;
                if (prog.Experience != xp || prog.GetClassLevel(build.ClassFor(next)) != next) throw new InvalidOperationException("Ranger class");
            }
            while (actor.Descriptor.Pet == null || !actor.Descriptor.Pet.IsInState || !actor.Descriptor.Pet.IsInGame) yield return null;
            fixtureAdmission.BindRanger(build,roster);
            var pet = new JArray();
            while (!ChallengePetSettled(actor, ChargeHorse, pet)) yield return null;
            if (build.Levels.Count != 4 || !JToken.DeepEquals(baseline,FixtureRewards(game,fixtureAdmission.Rider)) ||
                CavalierClass.PrivatelyPublished || SettingsRoot.Instance.AutoLevelup.CurrentValue != auto)
                throw new InvalidOperationException("Ranger collateral");
            strike["ranger"] = new JObject { ["rider"] = actor.UniqueId, ["horse"] = ChargeHorse.UniqueId,
                ["horseBlueprint"] = ChargeHorse.Blueprint.AssetGuid, ["master"] = ChargeHorse.Descriptor.Master.Value.UniqueId,
                ["class"] = build.ClassFor(4).AssetGuid, ["level"] = prog.CharacterLevel, ["levels"] = build.Levels,
                ["ordinary"] = CavalierChargeEffects.Source(actor) == null, ["private"] = !CavalierClass.PrivatelyPublished,
                ["autoRestored"] = true, ["unchangedRewards"] = true };
            while (GameHandsPending(actor)) yield return null;
            rangerHands = actor.Body.CurrentHandEquipmentSetIndex;
            rangerWeapon = actor.GetFirstWeapon();
            if (actor.GetFirstWeapon()?.Blueprint.IsMelee != true)
            {
                // Only the fresh hire's existing hand sets. No changes to items.
                var sets = actor.Body.HandsEquipmentSets;
                int nextSet = Enumerable.Range(0, sets.Count)
                    .Where(n => sets[n].PrimaryHand.MaybeWeapon?.Blueprint.IsMelee == true || sets[n].IsEmpty())
                    .OrderBy(n => sets[n].IsEmpty()).First();
                actor.Body.CurrentHandEquipmentSetIndex = nextSet;
                yield return null;
                while (GameHandsPending(actor)) yield return null;
            }
            if (actor.GetFirstWeapon()?.Blueprint.IsMelee != true) throw new InvalidOperationException("Ranger melee unavailable");
            strike["ranger"]["weapon"] = actor.GetFirstWeapon().Blueprint.AssetGuid;
            rangerPrepared = true;
        }

        // The native stock ability creates its own separate UnitAttack. Require the
        // native roll's weapon-rule backlink, instead of treating the shell as that attack.
        private IEnumerator FootCharge(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var target = fixtureTargets.Target;
            var ability = rider.Descriptor.Abilities.Enumerable.Single(x =>
                x.Blueprint.AssetGuid == MountedChargeSafetyPolicy.ChargeBlueprintId).Data;
            var start = rider.Position;
            var command = new UnitUseAbility(ability, new Kingmaker.Utility.TargetWrapper(target));
            while (!rider.Commands.Empty || rider.AreHandsBusyWithAnimation || rider.CombatState.Cooldown.StandardAction > 0f ||
                rider.CombatState.Cooldown.MoveAction > 0f) yield return null;
            if (!ability.CanTarget(target) || StrikeBuff(rider) != null || CavalierChargeEffects.Source(rider) == null ||
                !ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), target))
                throw new InvalidOperationException("Foot charge unavailable");
            strike["ability"] = ability.Blueprint.AssetGuid;
            strike["shell"] = StrikeId(command);
            strike["click"] = Time.frameCount;
            strike["feature"] = StrikeId(CavalierChargeEffects.Source(rider));
            using (var act = new ChallengeActObservation(command))
            using (var rolls = new StrikeRolls(this, null, graph))
            {
                strike["acts"] = act.Acts;
                strike["rolls"] = rolls.Rows;
                rider.Commands.Run(command);
                do
                {
                    if (relationship.World.Registry.FindOwner(rider) != null || !fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                        throw new InvalidOperationException("Foot charge lost custody");
                    yield return null;
                }
                while (!command.IsFinished || !rider.Commands.Empty);
                strike["terminal"] = Time.frameCount;
                strike["travel"] = Vector3.Distance(start, rider.Position);
                strike["order"] = StrikeId(rolls.FootOrder);
                strike["orderSettled"] = rolls.FootSettled() && !ReferenceEquals(command, rolls.FootOrder);
                if (!(bool)strike["orderSettled"]) throw new InvalidOperationException("Foot attack ownership");
                strike["success"] = command.IsActed && command.Result == UnitCommand.ResultType.Success;
                if (!(bool)strike["success"] || rolls.Rows.Count != 1 || act.Acts.Count != 1)
                    throw new InvalidOperationException("Foot charge incomplete");
            }
            while (StrikeBuff(rider) != null)
            {
                if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease()) throw new InvalidOperationException("Foot expiry");
                yield return null;
            }
            strike["expiry"] = Time.frameCount;
            strike["expiredAC"] = StrikeArmor(rider);
            strike["unpaired"] = relationship.World.Registry.FindOwner(rider) == null;
            strike["controls"] = ChallengeControlCounters();
        }

        private IEnumerator StrikeOrder(CavalierClassGraph graph)
        {
            var rider = ChargeRider;
            var horse = ChargeHorse;
            var target = fixtureTargets.Target;
            var combat = relationship.World.ForActor(rider)?.Combat;
            var turns = fixtureAdmission.StrikeTurns;
            bool cancel = request.Scenario == "cavalier-strike-stop";
            var game = Game.Instance;
            if (fixtureAdmission.Ranger) fixtureAdmission.AssertRanger();
            mountedChallenge["atDelivery"] = CaptureChallengePair();
            if (combat == null || !ReferenceEquals(combat, relationship.World.ForActor(horse)?.Combat) || nativeControls.RetiredPrimaryHelpersSelected ||
                !ReferenceEquals(CavalierChallengeService.LiveMarkOf(fixtureAdmission.Rider, graph.ChallengeMark), target)) throw new InvalidOperationException("Strike admission");
            if (request.Scenario == "cavalier-strike-pounce")
            {
                var paid = CavalierChallengeService.Current.SourceOf(rider.UniqueId) as Buff;
                if (paid == null || !ReferenceEquals(paid.Owner.Unit, target) || !ReferenceEquals(paid.MaybeContext?.MaybeCaster, rider))
                    throw new InvalidOperationException("Pounce mark identity");
                strike["paid"] = StrikeId(paid);
                strike["removed"] = Time.frameCount;
                paid.Remove();
                while (target.Descriptor.Buffs.Enumerable.Contains(paid)) yield return null;
                strike["unmarked"] = ObserveChallenge(rider.Descriptor, graph);
                if (CavalierChallengeService.Current.Count != 0 || (int)strike["unmarked"]["marks"] != 0)
                    throw new InvalidOperationException("Pounce mark retained");
            }
            while (!rider.Commands.Empty || !horse.Commands.Empty || rider.AreHandsBusyWithAnimation ||
                rider.CombatState.Cooldown.StandardAction > 0f || rider.CombatState.Cooldown.MoveAction > 0f) yield return null;
            if (fixtureAdmission.Ranger)
            {
                // The original caster acting does not establish the hire's initiative.
                do
                {
                    fixtureAdmission.AssertRanger();
                    if (!ExactChallengePairActive() || !fixtureTargets.RefreshBidirectionalCombatMemoryLease() ||
                        !ReferenceEquals(CavalierChallengeService.LiveMarkOf(fixtureAdmission.Rider, graph.ChallengeMark), target))
                        throw new InvalidOperationException("Lost Ranger or mark");
                    if (rider.IsInCombat && rider.CombatState.CanActInCombat && rider.IsAbleToAct() &&
                        rider.Commands.Empty && horse.Commands.Empty && !rider.AreHandsBusyWithAnimation &&
                        rider.CombatState.Cooldown.StandardAction <= 0f && rider.CombatState.Cooldown.MoveAction <= 0f) break;
                    yield return null;
                } while (true); // Bounded by the overall fixture step.
                strike["ranger"]["ready"] = Time.frameCount;
            }
            fixtureAdmission.AssertLive();
            var turn = game.TurnBasedCombatController.CurrentTurn;
            var start = horse.Position;
            var charge = nativeControls.MountedChargeAbility;
            var ready = combat.ObserveMountedChargeTarget(rider, target);
            var admitted = combat.MountedChargeAdmittedCount;
            strike["ability"] = charge.AssetGuid;
            strike["turns"] = CombatController.IsInTurnBasedCombat();
            strike["turn"] = turn?.Unit?.UniqueId;
            strike["riderInit"] = rider.CombatState.Initiative;
            strike["horseInit"] = horse.CombatState.Initiative;
            strike["beforeAC"] = StrikeArmor(rider);
            strike["feature"] = StrikeId(rider.Descriptor.GetFact(graph.Charge));
            strike["policy"] = ready.Reason;
            strike["click"] = Time.frameCount;
            if (!ready.IsAllowed || StrikeBuff(rider) != null || turns != CombatController.IsInTurnBasedCombat() ||
                (turns && (!ReferenceEquals(turn?.Unit, rider) || !Chunk7NativeFixture.ReadyForTurnInput(turn))) ||
                (!fixtureAdmission.Ranger && fixtureAdmission.LevelGoal >= 3) != ((int)strike["feature"] != 0))
                throw new InvalidOperationException("Charge readiness");
            bool multi = request.Scenario == "cavalier-strike-pounce";
            var pounce = rider.Descriptor.State.Features.Pounce;
            if (multi)
            {
                strike["pounceBefore"] = pounce.Count;
                if (pounce.Count != 0 || horse.Descriptor.State.Features.Pounce)
                    throw new InvalidOperationException("Unexpected Pounce");
                pounce.Retain();
            }
            try
            {
                using (var allocation = new NativeActorAllocationTrace(rider, horse, combat))
                using (var rolls = new StrikeRolls(this, combat, graph))
                {
                    allocation.BeginEncounter(request.RunId);
                    strike["rolls"] = rolls.Rows;
                    strike["riderBefore"] = allocation.Snapshot(rider);
                    strike["horseBefore"] = allocation.Snapshot(horse);
                    var ability = rider.Descriptor.Abilities.GetAbility(charge)?.Data;
                    if (ability == null) throw new InvalidOperationException("No charge data");
                    strike["self"] = ability.CanTarget(rider);
                    strike["ally"] = ability.CanTarget(horse);
                    strike["foe"] = ability.CanTarget(target);
                    if ((bool)strike["self"] || (bool)strike["ally"] || !(bool)strike["foe"] ||
                        combat.HasChargeOwnership || combat.MountedChargeAdmittedCount != admitted)
                        throw new InvalidOperationException("Charge targeting");
                    try { strike["clicked"] = Sprint5Fixture.Click(nativeControls, rider, charge, target); }
                    finally { game.SelectedAbilityHandler?.DropAbility(); }
                    var shell = combat.OwnedChargeShell;
                    if (!(bool)strike["clicked"] || shell == null || !ReferenceEquals(shell.Executor, rider) ||
                        !ReferenceEquals(shell.Spell.Blueprint, charge) || !ReferenceEquals(shell.Target.Unit, target))
                        throw new InvalidOperationException("Charge click");
                    strike["shell"] = StrikeId(shell);
                    strike["fullRound"] = charge.IsFullRoundAction && shell.Spell.RequireFullRoundAction;
                    strike["shellType"] = shell.Type.ToString();
                    var samples = new JArray();
                    strike["travel"] = samples;
                    MountedPairAttackCommand order = null;
                    float peak = 0;
                    bool walk = false;
                    using (var act = new ChallengeActObservation(shell))
                    {
                        strike["acts"] = act.Acts;
                        do
                        {
                            var current = combat.OwnedChargeCommand;
                            if (current != null)
                            {
                                if (order != null && !ReferenceEquals(current, order)) throw new InvalidOperationException("Two orders");
                                order = current;
                                strike["order"] = StrikeId(current);
                            }
                            if (!ExactChallengePairActive() || !fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                                throw new InvalidOperationException("Charge custody");
                            peak = Math.Max(peak, rider.CombatState.Cooldown.StandardAction);
                            walk |= rider.Commands.Raw.Any(c => c is UnitMoveTo);
                            if (samples.Count < 96 && (samples.Count == 0 || (float)samples.Last[1] + .1f < Vector3.Distance(start, horse.Position)))
                                samples.Add(new JArray(Time.frameCount, Vector3.Distance(start, horse.Position), horse.View.AgentASP.IsCharging));
                            if (cancel && strike["stop"] == null && order != null && horse.View.AgentASP.IsCharging &&
                                horse.View.AgentASP.IsReallyMoving && (float)samples.Last[1] >= 1f)
                            {
                                var effect = StrikeBuff(rider);
                                if (!shell.IsActed || order.LastAttackRule != null || rolls.Rows.Count != 0 ||
                                    order.Strike == null || effect == null || !effect.Active || StrikeArmor(rider) != 0 ||
                                    rider.CombatState.Cooldown.StandardAction <= 0f) throw new InvalidOperationException("Stop timing");
                                strike["stop"] = new JObject { ["frame"] = Time.frameCount, ["order"] = StrikeId(order),
                                    ["armed"] = true, ["buff"] = StrikeId(effect), ["ac"] = StrikeArmor(rider),
                                    ["moving"] = horse.View.AgentASP.IsReallyMoving, ["charging"] = horse.View.AgentASP.IsCharging,
                                    ["standard"] = rider.CombatState.Cooldown.StandardAction, ["pair"] = CaptureChallengePair() };
                                var selection = Kingmaker.UI.Selection.SelectionManager.Instance;
                                selection.SelectUnit(rider.View, true, true, false);
                                selection.Stop();
                            }
                            yield return null;
                        }
                        while (!shell.IsFinished || combat.HasChargeOwnership || order != null && !order.IsFinished);
                    }
                    if (cancel)
                    {
                        var denied = combat.ObserveMountedChargeTarget(rider, target);
                        if (denied.IsAllowed || denied.RejectionCode != KingmakerMountedCombat.Domain.MountedCombatRejectionCode.WrongActionState ||
                            denied.Reason != "Mounted Charge requires the rider's standard action." || game.SelectedAbilityHandler == null || target.View?.gameObject == null ||
                            !ReferenceEquals(ability, rider.Descriptor.Abilities.GetAbility(charge)?.Data) ||
                            nativeControls.NativeRefusalCount != 0 || rider.CombatState.Cooldown.StandardAction <= 0f)
                            throw new InvalidOperationException("Refusal readiness");
                        var refusal = new JObject { ["frame"] = Time.frameCount, ["actor"] = rider.UniqueId, ["target"] = target.UniqueId,
                            ["ability"] = charge.AssetGuid, ["allowed"] = denied.IsAllowed, ["reason"] = denied.Reason,
                            ["code"] = denied.RejectionCode?.ToString(), ["rider"] = allocation.Snapshot(rider), ["horse"] = allocation.Snapshot(horse) };
                        strike["refused"] = refusal;
                        long casts = nativeControls.NativeCastRequestCount;
                        try { refusal["clicked"] = Sprint5Fixture.Click(nativeControls, rider, charge, target); }
                        finally { game.SelectedAbilityHandler?.DropAbility(); }
                        refusal["casts"] = nativeControls.NativeCastRequestCount - casts;
                        refusal["events"] = nativeControls.NativeRefusalCount;
                        refusal["shell"] = combat.HasChargeOwnership;
                        var evt = nativeControls.SnapshotAbilityActivations().SingleOrDefault(v => v.Phase == NativeMountedAbilityActivationPhase.CastRefused);
                        if (evt != null) refusal["evidence"] = new JObject { ["frame"] = evt.Frame,
                            ["ability"] = evt.AbilityGuid, ["actor"] = evt.CasterId, ["target"] = evt.TargetId };
                        if ((bool)refusal["clicked"] || combat.HasChargeOwnership || (long)refusal["casts"] != 0 ||
                            nativeControls.NativeRefusalCount != 1 || evt == null || evt.AbilityGuid != charge.AssetGuid ||
                            evt.CasterId != rider.UniqueId || evt.TargetId != target.UniqueId || evt.Frame != Time.frameCount)
                            throw new InvalidOperationException("Spent charge accepted");
                    }
                    strike["riderAfter"] = allocation.Snapshot(rider);
                    strike["horseAfter"] = allocation.Snapshot(horse);
                    strike["allocationComplete"] = allocation.Complete;
                    strike["riderPrepares"] = allocation.GrantCount(rider);
                    strike["horsePrepares"] = allocation.GrantCount(horse);
                    strike["peakStandard"] = peak;
                    strike["riderMoveCommand"] = walk;
                    strike["admissions"] = combat.MountedChargeAdmittedCount - admitted;
                    strike["result"] = order?.Result.ToString();
                    strike["terminal"] = Time.frameCount;
                    strike["sequence"] = order?.ChargeSequence;
                    strike["lease"] = order?.CaptureChargeLeaseEvidence();
                    strike["sameTurn"] = ReferenceEquals(turn, game.TurnBasedCombatController.CurrentTurn);
                    strike["ownership"] = combat.LastDrainedChargeOwnership?.DeepClone();
                    var buff = StrikeBuff(rider);
                    strike["handed"] = StrikeId(buff);
                    strike["seconds"] = buff?.TimeLeft.TotalSeconds;
                    strike["afterAC"] = StrikeArmor(rider);
                    if (multi)
                    {
                        strike["pounceAtEnd"] = pounce.Count;
                        strike["fullAttack"] = order.IsFullAttack;
                        strike["planned"] = order.AllAttacks.Count;
                        strike["horsePounce"] = (bool)horse.Descriptor.State.Features.Pounce;
                        if (!order.IsFullAttack || pounce.Count != 1 || horse.Descriptor.State.Features.Pounce ||
                            rolls.Rows.Count != order.AllAttacks.Count) throw new InvalidOperationException("Pounce sequence");
                    }
                    if (cancel)
                    {
                        strike["revoked"] = order != null && order.Strike == null;
                        strike["withoutAttack"] = order != null && order.LastAttackRule == null;
                    }
                    if (!(bool)strike["fullRound"] || shell.Type != UnitCommand.CommandType.Standard ||
                        rider.CombatState.Cooldown.StandardAction <= 0f || horse.CombatState.Cooldown.StandardAction > (float)strike["horseBefore"]["standard"] ||
                        turns && (rider.CombatState.Cooldown.StandardAction < 5.9f || rider.CombatState.Cooldown.MoveAction < 2.9f) ||
                        !allocation.Complete || allocation.GrantCount(rider) != 0 || allocation.GrantCount(horse) != 0 ||
                        order == null || !shell.IsActed || order.Strike != null ||
                        !order.ChargeMode || !order.ChargeSequenceLawful || !order.ChargeCleanupComplete || order.ChargeRevalidationFailed ||
                        !ReferenceEquals(order.Rider, rider) || !ReferenceEquals(order.Mount, horse) || !ReferenceEquals(order.TargetUnit, target) ||
                        peak <= 0 || walk || combat.MountedChargeAdmittedCount != admitted + 1 ||
                        (cancel ? strike["stop"] == null || buff != null || order.LastAttackRule != null || rolls.Rows.Count != 0 ||
                             order.Result != UnitCommand.ResultType.Interrupt || StrikeArmor(rider) != 0 :
                             !order.IsActed || order.Result != UnitCommand.ResultType.Success || (multi ? rolls.Rows.Count < 2 : rolls.Rows.Count != 1) ||
                             buff == null || !buff.Active || (int)rolls.Rows[0]["buff"] != StrikeId(buff)) ||
                        strike["acts"].Count() != 1 || (turns && !(bool)strike["sameTurn"]))
                        throw new InvalidOperationException("Charge terminal");
                }
            }
            finally
            {
                if (multi)
                {
                    pounce.Release();
                    strike["pounceAfter"] = pounce.Count;
                }
            }
            fixtureStepStarted = elapsedSeconds;
            if (fixtureAdmission.LevelGoal == 12)
            {
                mountedChallenge["attacks"] = challengeAttacks;
                challengeBystander = new DiagnosticCombatTargetService(logger);
                var other = challengeBystander.SpawnForCavalier(fixtureAdmission, StrikeSide(rider, target, horse), true);
                strike["other"] = other.UniqueId;
                while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
                if (!challengeBystander.QueueBidirectionalCombatMemory(rider, other)) throw new InvalidOperationException("Strike bystander");
                foreach (var action in new[] { ChallengeWeaponCase("mark-rider",target,rider,graph,0,0),
                    ChallengeWeaponCase("other-rider",other,rider,graph,0,-2) })
                {
                    try { while (action.MoveNext()) yield return null; }
                    finally { (action as IDisposable)?.Dispose(); }
                }
                while (!challengeBystander.DestroyAndVerify()) yield return null;
                strike["otherRemoved"] = true;
            }
            if (!turns)
            {
                while (StrikeBuff(rider) != null)
                {
                    if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease()) throw new InvalidOperationException("Strike expiry");
                    yield return null;
                }
                strike["expiry"] = Time.frameCount;
                strike["expiredAC"] = StrikeArmor(rider);
            }
            if (fixtureAdmission.Ranger)
            {
                fixtureAdmission.AssertRanger();
                if (CavalierChallengeService.LiveMarkOf(fixtureAdmission.Rider, graph.ChallengeMark) != target)
                    throw new InvalidOperationException("Ranger changed mark");
                strike["markOwner"] = fixtureAdmission.Rider.UniqueId;
            }
            strike["pair"] = CaptureChallengePair();
            strike["closed"] = !combat.HasChargeOwnership && !combat.HasActiveCommand;
            if (!(bool)strike["closed"]) throw new InvalidOperationException("Unsettled charge");
        }
    }
}
