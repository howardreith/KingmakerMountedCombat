using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Enums;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private const string MarkFoe = "e7aa96d15a45238438ae4cfb476f6bb9";
        private bool ReloadPaidMarks => OwnReload && RuntimeRequest.LoadsMark(request.RunId);
        private bool ReloadQuietMarks => OwnReload && RuntimeRequest.QuietMark(RuntimeRequest.OwnProducer(request.RunId));

        // The stock, durable target has a real hostile faction, one group member and
        // serialized HP. Never checkpoint a transient plan enemy or a second spawn.
        private static bool PaidEncounter(Game game, UnitEntityData target, string producer, bool fight) =>
            target != null && target.UniqueId != null && target.Blueprint.AssetGuid == MarkFoe &&
            target.GroupId == "KMC.RuntimeHostile." + producer && target.Group.Count == 1 &&
            ReferenceEquals(target.Group[0], target) && target.Faction.AlwaysEnemy &&
            ReferenceEquals(ResourcesLibrary.TryGetBlueprint<BlueprintFaction>(target.Faction.AssetGuid), target.Faction) &&
            target.Stats.HitPoints.BaseValue == 256 && target.Descriptor.State.IsConscious && target.IsInGame &&
            !target.IsDirectlyControllable && !target.GiveExperienceOnDeath && target.Descriptor.Master.Value == null &&
            target.IsInCombat == fight && game.Player.IsInCombat == fight && game.Player.MainCharacter.Value.IsEnemy(target) &&
            game.State.Units.Count(u => u != null && u.IsInGame && u.IsInCombat && game.Player.MainCharacter.Value.IsEnemy(u)) == (fight ? 1 : 0);

        private IEnumerator SavePaidMarks(Game game, CavalierClassGraph graph, JObject result)
        {
            yield return PlanWait(() => PlanIdle() && PlanControlsSettled() && persistence.SaveEffectsReady(), 20, "the combat save barrier");
            PlanLive();
            var target = planKept;
            var quiet = RuntimeRequest.QuietMark(request.RunId);
            if (!fixtureAdmission.OwnSave || fixtureTargets?.OwnsPersistentTarget(target) != true ||
                challengeBystander != null || !PaidEncounter(game, target, request.RunId, !quiet) || quiet && !PlanPeace(game) ||
                !PlanMounted(planUnits["rider"]) || partyPeaceHeld != quiet || Kingmaker.Controllers.Units.UnitMemoryController.Peaceful.Value != quiet ||
                !PlanIdle() || !PlanControlsSettled() || planTrace.Unused != 0 || planMode?.TemporaryValue != false ||
                game.IsPaused || CavalierDialogShown() || game.CutsceneLock || game.CurrentMode != Kingmaker.GameModes.GameModeType.Default ||
                CavalierChallengeService.Current.Count != 2 || LoadingProcess.Instance.IsLoadingInProcess ||
                NativePersistenceIsolation.HasPendingWrites || checkpointDescriptor != null ||
                !persistence.SaveEffectsReady() || SavesOutstanding(out _) != null)
                throw new InvalidOperationException("No stable persistent encounter under the declared admission");
            fixtureEvidence["foe"] = new JObject { ["id"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid };
            var casters = new[] { planUnits["rider"], planUnits["second"] };
            result["atSave"] = PaidSnapshot(game, graph, target, casters, false);
            result["permission"] = game.SaveManager.IsSaveAllowed();
            if (!(bool)result["permission"]) throw new InvalidOperationException("SaveManager.IsSaveAllowed returned false at the stable paid mark");
            if (casters.Any(c => !ReferenceEquals(CavalierChallengeService.LiveMarkOf(c, graph.ChallengeMark), target)))
                throw new InvalidOperationException("Both paid sources must be present");
            PlanLive();
            planSaving = true;
            WriteCavalierCheckpoint(game, ObserveChallenge(fixtureAdmission.Rider.Descriptor, graph));
            yield return PlanWait(() => SavesOutstanding(out _) == null && PollChallengeCheckpoint(game, graph), 60, "the paid mark checkpoint");
            planSaving = false;
            PlanLive();
            result["committed"] = PaidSnapshot(game, graph, target, casters, false);
        }

        // Use the engine's stat queries with a weapon context. Never execute the
        // attack, spend an action or issue a second cast from the cold observer.
        private static JObject PaidEffects(UnitEntityData caster, UnitEntityData foe, UnitEntityData control, CavalierClassGraph graph)
        {
            var weapon = caster.GetFirstWeapon();
            if (weapon == null || !weapon.Blueprint.IsMelee) throw new InvalidOperationException("A melee control is required");
            var wouldAttack = new RuleAttackWithWeapon(caster, foe, weapon, 0);
            var errors = new JArray();
            using (new ChallengeRollObservation(caster, foe, graph, errors))
                Rulebook.Trigger(new RuleCalculateWeaponStats(caster, weapon, wouldAttack));
            var terms = CavalierDamageTerms.Of(wouldAttack).Where(m => ReferenceEquals(m.Source?.Blueprint, graph.Challenge));
            var marked = Rulebook.Trigger(new RuleCalculateAC(foe, caster, AttackType.Melee));
            var unmarked = Rulebook.Trigger(new RuleCalculateAC(control, caster, AttackType.Melee));
            return new JObject {
                ["weapon"] = weapon.Blueprint.AssetGuid, ["control"] = control.UniqueId, ["errors"] = errors,
                ["damage"] = new JArray(terms.Select(x => x.ModValue).ToArray()),
                ["marked"] = new JArray(marked.BonusSources.Where(b => ReferenceEquals(b.Source?.Blueprint, graph.Challenge)).Select(b => b.Bonus).ToArray()),
                ["unmarked"] = new JArray(unmarked.BonusSources.Where(b => ReferenceEquals(b.Source?.Blueprint, graph.Challenge)).Select(b => b.Bonus).ToArray())
            };
        }

        private JObject PaidSnapshot(Game game, CavalierClassGraph graph, UnitEntityData target, UnitEntityData[] casters, bool effects)
        {
            if (effects) PaidColdLive(game);
            var state = new JObject {
                ["frame"] = Time.frameCount, ["gameSeconds"] = game.Player.GameTime.TotalSeconds,
                ["campaign"] = game.Player.GameId, ["area"] = game.CurrentlyLoadedArea.AssetGuidThreadSafe,
                ["inCombat"] = game.Player.IsInCombat, ["hostile"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid,
                ["faction"] = target.Faction.AssetGuid, ["group"] = target.GroupId, ["alive"] = target.Descriptor.State.IsConscious,
                ["inFight"] = target.IsInCombat, ["pairs"] = OwnPairs(),
                ["peaceful"] = Kingmaker.Controllers.Units.UnitMemoryController.Peaceful.Value,
                ["units"] = OwnRows(PartyUnits(game, target.UniqueId), unit => new JObject {
                    ["id"] = unit.UniqueId, ["pet"] = unit.Descriptor.Pet?.UniqueId, ["master"] = unit.Descriptor.Master.Value?.UniqueId
                })
            };
            var world = game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>())
                .Concat(new[] { target }).Distinct().ToArray();
            var raw = world.Where(u => u?.Descriptor?.Buffs != null)
                .SelectMany(u => u.Descriptor.Buffs.RawFacts.OfType<Buff>())
                .Where(b => b.Blueprint == graph.ChallengeMark).ToArray();
            state["rawMarks"] = raw.Length;
            var marks = raw.Where(b => ReferenceEquals(b.Owner.Unit, target) && b.Active && b.IsTurnedOn && !b.IsSuppressed).ToArray();
            state["markCount"] = marks.Length;
            var rows = new JArray();
            state["holders"] = rows;
            foreach (var caster in casters)
            {
                var source = marks.SingleOrDefault(b => ReferenceEquals(b.MaybeContext?.MaybeCaster, caster));
                var part = source?.Get<CavalierChallengeMark>();
                var flame = CavalierChallengeService.FlameChainOf(caster);
                var depth = flame == null ? 0 : caster.Descriptor.Buffs.GetBuff(flame.Spree)?.Get<CavalierGloriousSpree>()?.CountFor(source) ?? 0;
                var pet = caster.Descriptor.Pet;
                var owner = Sprint8Facts.Owner(horseCompanion, caster.Descriptor);
                rows.Add(new JObject {
                    ["rank"] = owner["rank"], ["ownedPets"] = owner["ownedPets"], ["petBlueprint"] = pet?.Blueprint.AssetGuid,
                    ["id"] = caster.UniqueId, ["combat"] = caster.IsInCombat, ["level"] = caster.Descriptor.Progression.GetClassLevel(graph.Class),
                    ["pet"] = pet?.UniqueId, ["petLevel"] = pet?.Descriptor.Progression.CharacterLevel, ["master"] = pet?.Descriptor.Master.Value?.UniqueId,
                    ["pool"] = ObserveChallenge(caster.Descriptor, graph), ["source"] = source?.Blueprint.AssetGuid,
                    ["ability"] = source?.Context?.SourceAbility?.AssetGuid, ["cast"] = part?.CastId,
                    ["continuation"] = part == null ? null : (int?)depth, ["restored"] = part?.RestoredStart.HasValue,
                    ["bound"] = source != null && ReferenceEquals(source, CavalierChallengeService.Current.SourceOf(caster.UniqueId)) &&
                        ReferenceEquals(CavalierChallengeService.LiveMarkOf(caster, graph.ChallengeMark), target),
                    ["refusal"] = CavalierChallengeService.MayChallenge(caster, target, graph.ChallengeMark).ToString(),
                    ["canReplace"] = caster.Descriptor.Abilities.GetAbility(graph.ChallengeAbility).Data.CanTarget(new TargetWrapper(target)),
                    ["effects"] = effects ? PaidEffects(caster, target, game.Player.MainCharacter.Value, graph) : null
                });
            }
            return state;
        }

        // Combat must be allowed through the initial read, then end naturally
        // after the expiry stimulus. The Lion ride keeps its separate calm guard.
        private static void RequireMarkCustody(string scenario, string run, string producer, bool held, string outstanding, Action custody)
        {
            if (scenario != RuntimeRequest.OwnCold || !RuntimeRequest.LoadsMark(run) || RuntimeRequest.OwnProducer(run) != producer ||
                !held || outstanding != null) throw new InvalidOperationException("Paid checkpoint lost its phase, writer or read-only scope");
            custody();
        }

        private void PaidColdLive(Game game) =>
            RequireMarkCustody(request.Scenario, request.RunId, request.CavalierCold.ProducerRunId, PlanHeld(),
                SavesOutstanding(out _), () => PartyCustody(game));

        private void PaidLoadBoundary(Game game, bool loaded)
        {
            RequireMarkCustody(request.Scenario, request.RunId, request.CavalierCold.ProducerRunId, PlanHeld(),
                SavesOutstanding(out _), () =>
                {
                    var authority = coldIsolation.Authority;
                    var manual = request.CavalierCold.Manual;
                    if (!coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(authority) ||
                        !NativePersistenceIsolation.IsExactAuthority(authority) || game.SaveManager.SavePath != authority.Root ||
                        !(loaded ? game.Player.GameId == manual.GameId &&
                                authority.MatchesLoadedIsolatedCampaignColdPlan(manual.FileName, manual.Sha256, manual.GameId)
                            : authority.MatchesIsolatedCampaignColdPlan(manual.FileName, manual.Sha256, manual.GameId)))
                        throw new InvalidOperationException("Lost the exact paid encounter Manual or isolated root");
                });
        }

        private static void ResumeLoadedFight(Game game) { if (game.IsPaused && game.Player.IsInCombat) game.IsPaused = false; }

        private IEnumerator ReadPaidMarks(Game game, CavalierClassGraph graph)
        {
            PaidColdLive(game);
            var producer = RuntimeRequest.OwnProducer(request.RunId);
            var target = game.State.Units.Single(u => u.UniqueId == request.CavalierCold.ChargeTargetId);
            var casters = game.Player.PartyCharacters.Select(c => c.Value).Where(c => c != null &&
                c.Descriptor.Progression.GetClassLevel(graph.Class) > 1).OrderByDescending(c => c.Descriptor.Progression.GetClassLevel(graph.Class)).ToArray();
            if (casters.Length != 2 || !RuntimeRequest.MarkWriter(producer) || request.CavalierCold.ProducerRunId != producer)
                throw new InvalidOperationException("Paid encounter party or producer changed");
            var closed = new JArray();
            party["closed"] = closed;
            var ledger = CavalierChallengeService.Current;
            Action<string, string, CavalierChallengeLedger.CloseReason> observe = (caster, foe, reason) =>
                closed.Add(new JObject { ["id"] = caster, ["target"] = foe, ["reason"] = reason.ToString(), ["frame"] = Time.frameCount });
            ledger.Closed += observe;
            try
            {
                var start = elapsedSeconds;
                while (persistence.CombatRestorationPending || CavalierChallengeService.PendingLoad || !PlanControlsSettled() || !PlanMounted(casters[0]))
                {
                    PaidColdLive(game);
                    if (elapsedSeconds - start > 20) throw new InvalidOperationException("The fighting pair did not settle");
                    yield return null;
                }
                party["settled"] = PaidSnapshot(game, graph, target, casters, true);
                var quiet = ReloadQuietMarks;
                if (!PaidEncounter(game, target, producer, !quiet)) throw new InvalidOperationException("The saved encounter was not restored");
                var since = game.Player.GameTime;
                while ((game.Player.GameTime - since).TotalSeconds < 3)
                {
                    PaidColdLive(game);
                    if (elapsedSeconds - start > 40) throw new InvalidOperationException("The encounter clock stopped");
                    yield return null;
                }
                party["later"] = PaidSnapshot(game, graph, target, casters, true);
                if (quiet)
                {
                    // Only the native memory tick was held. Released, the game itself sees the hostile and starts the fight the paid
                    // Challenges were meant for; nobody is ordered to do anything.
                    party["released"] = Time.frameCount;
                    PartyPeace(false);
                    var joining = elapsedSeconds;
                    while (!PaidEncounter(game, target, producer, true) || casters.Any(c => !c.IsInCombat) || !PlanControlsSettled())
                    {
                        // The player's own option may pause the game when a fight starts.
                        ResumeLoadedFight(game);
                        PaidColdLive(game);
                        if (elapsedSeconds - joining > 30) throw new InvalidOperationException("The loaded encounter did not become a fight");
                        yield return null;
                    }
                    ResumeLoadedFight(game);
                    party["joined"] = PaidSnapshot(game, graph, target, casters, true);
                }
                // Test stimulus confined to the proven disposable enemy. No mark,
                // combat bit, actor action, resource, buff or ledger is cleared here.
                PaidColdLive(game);
                if (!PaidEncounter(game, target, producer, true) || !PlanControlsSettled() || ledger.Count != 2 || closed.Count != 0 ||
                    !ReferenceEquals(ledger, CavalierChallengeService.Current) ||
                    casters.Any(c => !ReferenceEquals(CavalierChallengeService.LiveMarkOf(c, graph.ChallengeMark), target)))
                    throw new InvalidOperationException("Refusing the expiry stimulus outside the paid fixture");
                party["deathFrame"] = Time.frameCount;
                target.Descriptor.State.ForceKill = true;
                var limit = elapsedSeconds + 30;
                while (!target.Descriptor.State.IsDead || game.Player.IsInCombat || !PlanControlsSettled() || ledger.Count != 0)
                {
                    ResumeLoadedFight(game);
                    PaidColdLive(game);
                    if (elapsedSeconds > limit) throw new InvalidOperationException("The paid effects did not end");
                    yield return null;
                }
                var until = Time.frameCount + 10;
                while (Time.frameCount < until) { PaidColdLive(game); yield return null; }
                PaidColdLive(game);
                party["dead"] = target.Descriptor.State.IsDead;
                party["final"] = PaidSnapshot(game, graph, target, casters, true);
            }
            finally { ledger.Closed -= observe; }
        }
    }
}
