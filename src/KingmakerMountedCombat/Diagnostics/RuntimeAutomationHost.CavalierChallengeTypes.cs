using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Controllers;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Designers;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private const string UndeadFact = "734a29b693e9ec346ba2951b27987e33";
        private const string ConstructFact = "fd389783027d63343b4a5634bd81645f";
        private const string FlaskSpell = "ccecb2d7053d7d149bb1f295f54d1f30";
        private readonly JObject challengeTypes = new JObject();
        private NativeCastingItemTrace areaTrace;
        private NativeCastingOriginalSlots areaSlots;
        private NativeCastingItemLease areaItem;

        private void PrepareCavalierAreaItem()
        {
            fixtureAdmission.AssertLive();
            var rider = fixtureAdmission.Rider;
            if (!fixtureAdmission.TypedSelection || areaTrace != null) throw new InvalidOperationException("Flask not admitted");
            fixtureEvidence["types"] = challengeTypes;
            areaTrace = new NativeCastingItemTrace(rider, fixtureAdmission.Horse);
            areaSlots = new NativeCastingOriginalSlots(rider, areaTrace);
            areaItem = NativeCastingItemLease.ForCavalierAreaControl(fixtureAdmission, areaTrace, areaSlots);
            challengeTypes["item"] = areaItem.Evidence;
            areaItem.Acquire(2);
            areaItem.RequireExactlyEquipped("Cavalier splash control", 2);
        }

        private void ReleaseCavalierAreaItem()
        {
            if (areaTrace == null) return;
            if (!areaTrace.ProcessesSettled) throw new InvalidOperationException("Flask process still active");
            areaItem?.ReleaseOwnedItem();
            areaSlots?.Restore();
            areaItem?.Dispose();
            challengeTypes["traceComplete"] = areaTrace.Complete;
            areaTrace.Dispose();
            areaTrace = null;
            areaItem = null;
            areaSlots = null;
        }

        private JObject ChallengeCreature(DiagnosticCombatTargetService service, bool construct)
        {
            var u = service.Target;
            var cls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(construct ? "fd66bdea5c33e5f458e929022322e6bf" : "19a2d9e58d916d04db4cd7ad2c7a3ee2");
            var fact = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(construct ? ConstructFact : UndeadFact);
            if (u == null || cls == null || fact == null || u.Blueprint.AssetGuid != fixtureAdmission.TargetBlueprint(construct) ||
                u.Descriptor.Progression.GetClassLevel(cls) < 1 || !u.Descriptor.HasFact(fact) || u.Descriptor.IsUndead == construct ||
                !u.IsEnemy(fixtureAdmission.Rider) || !fixtureAdmission.Rider.IsEnemy(u) ||
                !u.Descriptor.State.IsConscious || u.HPLeft <= 1 || !service.NoExperienceReward || !service.TargetHasNoLoot ||
                !service.TargetNativeSingleAttackWeaponIsNatural || !service.TargetNativeSingleAttackWeaponIsMelee)
                throw new InvalidOperationException("Unsafe or wrong typed foe");
            return new JObject { ["id"] = u.UniqueId, ["blueprint"] = u.Blueprint.AssetGuid, ["group"] = service.CreatedRuntimeGroupId,
                ["class"] = cls.AssetGuid, ["level"] = u.Descriptor.Progression.GetClassLevel(cls), ["fact"] = fact.AssetGuid,
                ["hasFact"] = u.Descriptor.HasFact(fact), ["undead"] = u.Descriptor.IsUndead, ["conscious"] = u.Descriptor.State.IsConscious,
                ["hostile"] = service.BidirectionalHostilityVerified, ["hp"] = u.HPLeft, ["weapon"] = service.TargetNativeSingleAttackWeaponBlueprintId,
                ["noLoot"] = service.TargetHasNoLoot, ["noXp"] = service.NoExperienceReward, ["durability"] = service.TargetDurabilityLeaseAmount };
        }

        private Vector3 ChallengeSplashPoint(UnitEntityData rider, UnitEntityData marked, float radius)
        {
            // The two ordinary medium targets must both fit before the native selector runs. No repositioning after spawn.
            // Aim beside the skeleton across the line of fire. Project the same EyeShift
            // used by AbilityTargetsAround. Re-evaluate with the actual unit before clicking.
            var across = Vector3.Cross(Vector3.up, marked.Position - rider.Position).normalized;
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(fixtureAdmission.TargetBlueprint(true));
            var view = blueprint?.Prefab?.Load();
            if (view == null) throw new InvalidOperationException("Missing exact construct view for placement.");
            // The prefab has native scale 1. The actual spawned view is checked again.
            var bodies = marked.View.Corpulence + view.Corpulence;
            challengeTypes["projectedBodies"] = bodies;
            if (bodies <= 0 || bodies >= radius) throw new InvalidOperationException("The stock bodies do not fit the area.");
            foreach (var factor in new[] { .50f, .75f, .25f, .90f })
            for (var i = 0; i < 24; i++)
            {
                var point = marked.Position + Quaternion.Euler(0f, 15f * i, 0f) * across * Mathf.Lerp(bodies, radius, factor);
                var nearest = global::AstarPath.active.GetNearest(point);
                var p = nearest.clampedPosition;
                var eye = p + (marked.EyePosition - marked.Position);
                if (nearest.node != null && nearest.node.Walkable && ChallengeHorizontalDistance(marked.Position, p) > bodies &&
                    GameHelper.CheckLOS(rider.EyePosition, eye) && GameHelper.CheckLOS(eye, p) &&
                    GameHelper.IsUnitInRange(marked, eye, radius, true) &&
                    GameHelper.GetTargetsAround(eye, radius, true, false).SequenceEqual(new[] { marked }) &&
                    Vector3.Distance(marked.Position, p) < radius && Vector3.Distance(rider.Position, p) > 5f &&
                    !Game.Instance.State.Units.Any(u => u != marked && u.IsInGame && u.View != null &&
                        Vector3.Distance(u.Position, p) <= radius + u.View.Corpulence + .5f)) return p;
            }
            throw new InvalidOperationException("No clear splash point");
        }

        private sealed class ChallengeSplashObservation : IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleDealDamage>, IUnitCommandEndHandler, IDisposable
        {
            private readonly UnitEntityData actor;
            private readonly UnitUseAbility command;
            private readonly CavalierClassGraph graph;
            private readonly NativeCastingItemTrace trace;
            private readonly IDisposable subscription;
            internal readonly JArray Damage = new JArray();
            internal readonly JArray Errors = new JArray();

            // These are the two stock ApplyEffect loops. Read the returned value on the
            // evaluation stack. Do not wrap the enumerable, advance it or query the selector.
            private const string HookId = "KingmakerMountedCombat.Diagnostics.Flask";
            private static ChallengeSplashObservation current;
            private static readonly HarmonyInstance hooks = HarmonyInstance.Create(HookId);
            internal readonly JObject delivery = new JObject();
            private readonly JArray recipients = new JArray();
            private RuleAttackRoll roll;
            private AbilityDeliveryTarget impact;
            private bool selected;
            internal bool complete;
            private static void Install()
            {
                var module = typeof(AbilityExecutionProcess).Module;
                if (module.ModuleVersionId != new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"))
                    throw new InvalidOperationException("Flask engine");
                var type = typeof(ChallengeSplashObservation);
                var tap = new HarmonyMethod(type.GetMethod(nameof(ObserveLoop)));
                hooks.Patch(module.ResolveMethod(0x06008FDC), new HarmonyMethod(type.GetMethod(nameof(Delivered))), null, tap);
                hooks.Patch(module.ResolveMethod(0x06008FDD), null, null, new HarmonyMethod(type.GetMethod(nameof(ObserveLoop))));
            }

            public static IEnumerable<CodeInstruction> ObserveLoop(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var type = typeof(ChallengeSplashObservation);
                void After(MethodInfo method, string observer, bool empty)
                {
                    var call = code.Single(i => i.opcode == OpCodes.Callvirt && Equals(i.operand, method));
                    code.InsertRange(code.IndexOf(call) + 1, new[] {
                        new CodeInstruction(empty ? OpCodes.Ldnull : OpCodes.Dup),
                        new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1),
                        new CodeInstruction(OpCodes.Call, type.GetMethod(observer)) });
                }
                After(typeof(AbilitySelectTarget).GetMethod("Select"), nameof(Sample), true);
                After(typeof(IEnumerator<TargetWrapper>).GetProperty("Current").GetGetMethod(), nameof(Sample), false);
                After(typeof(IEnumerator).GetMethod("MoveNext"), nameof(Step), false);
                return code;
            }

            public void OnEventAboutToTrigger(RuleAttackRoll evt) { }
            public void OnEventDidTrigger(RuleAttackRoll evt)
            {
                if (evt.Initiator != actor || evt.Target != command.Target?.Unit) return;
                if (roll != null) Errors.Add("Multiple flask rolls");
                roll = evt;
                delivery["rollFrame"] = Time.frameCount;
            }

            private static JArray Point(Vector3 p) => new JArray(p.x, p.y, p.z);

            public static void Delivered(AbilityExecutionContext context, AbilityDeliveryTarget deliveryTarget,
                AbilitySelectTarget selectTargets)
            {
                var o = current;
                if (o == null || !ReferenceEquals(context, o.command.ExecutionProcess?.Context)) return;
                try
                {
                    var p = deliveryTarget.Projectile;
                    var r = deliveryTarget.AttackRoll;
                    var target = o.command.Target.Unit;
                    if (o.impact != null || r == null || !ReferenceEquals(r, o.roll) || !ReferenceEquals(r, p.AttackRoll) ||
                        p.AttackResult != r.Result || !p.IsHit || p.IsHitWall || p.Cleared || p.Launcher != o.actor ||
                        !ReferenceEquals(p.Target, deliveryTarget.Target) || context.Caster != o.actor ||
                        context.MainTarget.Unit != target || context.ForceAlwaysHit || r.AutoHit || r.AutoMiss ||
                        !ReferenceEquals(context.Ability.SourceItem, o.command.Spell.SourceItem) ||
                        !ReferenceEquals(selectTargets, o.command.Spell.Blueprint.GetComponent<AbilityTargetsAround>()))
                        throw new InvalidOperationException("Foreign flask delivery");
                    o.impact = deliveryTarget;
                    var d = o.delivery;
                    d["frame"] = Time.frameCount;
                    d["actor"] = r.Initiator.UniqueId;
                    d["target"] = r.Target.UniqueId;
                    d["command"] = o.trace.Identity(o.command);
                    d["item"] = o.trace.Identity(context.Ability.SourceItem);
                    d["process"] = o.trace.Identity(o.command.ExecutionProcess);
                    d["context"] = o.trace.Identity(context);
                    d["projectile"] = o.trace.Identity(p);
                    d["roll"] = o.trace.Identity(r);
                    d["d20"] = r.Roll.Value;
                    d["result"] = r.Result.ToString();
                    d["hit"] = r.IsHit;
                    d["aim"] = Point(target.Position);
                    d["eye"] = Point(target.EyePosition);
                    d["missTarget"] = ReferenceEquals(p.Target, p.MissTarget);
                    d["impact"] = Point(p.Target.Point);
                    d["unit"] = p.Target.Unit?.UniqueId;
                    d["center"] = Point(p.Target.IsUnit ? p.Target.Unit.EyePosition : p.Target.Point);
                    d["recipients"] = o.recipients;
                }
                catch (Exception ex) { o.Errors.Add(ex.Message); }
            }

            public static void Sample(TargetWrapper victim, AbilityExecutionContext c, object input)
            {
                var o = current;
                if (o == null || !ReferenceEquals(c, o.command.ExecutionProcess?.Context)) return;
                try
                {
                    // Only the miss branch selects in the outer loop. Hits select in the inner loop.
                    var hit = input is TargetWrapper;
                    if (o.impact == null || o.complete || hit != o.roll.IsHit ||
                        !ReferenceEquals(input, hit ? (object)o.impact.Target : o.impact) || o.selected == ReferenceEquals(victim, null))
                        throw new InvalidOperationException("Flask selector order");
                    if (!o.selected)
                    {
                        o.selected = true;
                        o.delivery["branch"] = hit ? "hit" : "miss";
                        o.delivery["selectFrame"] = Time.frameCount;
                    }
                    else if (o.recipients.Count < 16)
                        o.recipients.Add(new JObject { ["target"] = victim.Unit.UniqueId, ["frame"] = Time.frameCount });
                    else o.Errors.Add("Flask selector overflow");
                }
                catch (Exception ex) { o.Errors.Add(ex.Message); }
            }

            public static void Step(bool more, AbilityExecutionContext c, object input)
            {
                var o = current;
                if (o == null || !ReferenceEquals(c, o.command.ExecutionProcess?.Context)) return;
                if (!o.selected || o.complete) o.Errors.Add("Unexpected selector step");
                if (!more)
                {
                    o.complete = true;
                    o.delivery["completedFrame"] = Time.frameCount;
                }
            }

            internal ChallengeSplashObservation(UnitEntityData actor, UnitUseAbility command, CavalierClassGraph graph, NativeCastingItemTrace trace)
            {
                this.actor = actor; this.command = command; this.graph = graph; this.trace = trace;
                if (current != null) throw new InvalidOperationException("Flask observer busy");
                current = this;
                try { Install(); subscription = EventBus.Subscribe(this); }
                catch { Dispose(); throw; }
            }
            internal readonly JArray EndEvents = new JArray();
            public void HandleUnitCommandDidEnd(Kingmaker.UnitLogic.Commands.Base.UnitCommand ended)
            {
                if (!ReferenceEquals(ended, command)) return;
                try
                {
                    if (EndEvents.Count != 0) throw new InvalidOperationException("Duplicate flask command end.");
                    var row = new JObject { ["frame"] = Time.frameCount, ["command"] = trace.Identity(ended),
                        ["actor"] = ended.Executor?.UniqueId, ["target"] = command.Target?.Unit?.UniqueId,
                        ["result"] = ended.Result.ToString(), ["acted"] = ended.IsActed,
                        ["process"] = trace.Identity(command.ExecutionProcess), ["time"] = command.TimeSinceStart };
                    EndEvents.Add(row);
                    if (ended.IsActed) return;
                    // Capture native call sites only, without file paths or unbounded stack text.
                    var sites = new JArray();
                    row["sites"] = sites;
                    foreach (var frame in new System.Diagnostics.StackTrace(false).GetFrames() ?? new System.Diagnostics.StackFrame[0])
                    {
                        var method = frame.GetMethod();
                        if (method == null || method.Module != typeof(UnitUseAbility).Module) continue;
                        sites.Add(new JObject { ["token"] = method.MetadataToken.ToString("x8"),
                            ["name"] = method.Name, ["offset"] = frame.GetILOffset() });
                        if (sites.Count == 12) break;
                    }
                }
                catch (Exception error) { if (Errors.Count < 8) Errors.Add(error.Message); }
            }
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (evt.Initiator != actor || !ReferenceEquals(evt.SourceAbility, command.Spell.Blueprint)) return;
                try
                {
                    var context = evt.Reason.Context?.SourceAbilityContext;
                    var actual = context?.Ability;
                    if (Damage.Count >= 16) throw new InvalidOperationException("Flask damage trace overflow");
                    Damage.Add(new JObject { ["actor"] = actor.UniqueId, ["victim"] = evt.Target.UniqueId, ["frame"] = Time.frameCount,
                        ["rule"] = trace.Identity(evt), ["context"] = trace.Identity(context), ["item"] = trace.Identity(actual?.SourceItem),
                        ["spell"] = evt.SourceAbility.AssetGuid, ["main"] = context?.MainTarget?.Unit?.UniqueId,
                        ["weaponAttack"] = evt.AttackRoll?.RuleAttackWithWeapon != null, ["fake"] = evt.IsFake,
                        ["damage"] = evt.Damage, ["beforeDifficulty"] = evt.DamageBeforeDifficulty,
                        ["marked"] = (CavalierChallengeService.Current.SourceOf(actor.UniqueId) as Buff)?.Owner.Unit.UniqueId,
                        ["challengeModifiers"] = new JArray(actor.Stats.AdditionalDamage.Modifiers.Where(m => ReferenceEquals(m.Source?.Blueprint, graph.Challenge))
                            .Select(m => new JObject { ["value"] = m.ModValue, ["source"] = m.Source.Blueprint.AssetGuid })) });
                }
                catch (Exception ex) { Errors.Add(ex.GetType().Name + ": " + ex.Message); }
            }
            public void Dispose()
            {
                if (!ReferenceEquals(current, this)) return;
                current = null;
                try { subscription?.Dispose(); }
                finally { hooks.UnpatchAll(HookId); }
            }
        }

        private IEnumerator ChallengeTargetTypes(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var skeleton = fixtureTargets.Target;
            var ledger = CavalierChallengeService.Current;
            challengeTypes["undead"] = ChallengeCreature(fixtureTargets, false);
            var ability = areaItem.Item.Ability?.Data;
            var selector = ability?.Blueprint.GetComponent<AbilityTargetsAround>();
            if (ability?.Blueprint.AssetGuid != FlaskSpell || !ReferenceEquals(ability.SourceItem, areaItem.Item) || selector == null ||
                !ReferenceEquals(ability.Caster, rider.Descriptor) || Math.Abs(selector.AoERadius.Meters - 1.524f) > .01f)
                throw new InvalidOperationException("Expected stock 5 ft flask");
            // Keep the cast and its animation clear of the item command. Only the native clock
            // can return the rider to readiness. Do not add the second combatant during the cast.
            while (!rider.Commands.Empty || rider.Commands.Queue.Count != 0 || rider.AreHandsBusyWithAnimation ||
                !rider.CombatState.CanActInCombat || rider.CombatState.Cooldown.SwiftAction > 0 ||
                rider.CombatState.Cooldown.StandardAction > 0)
            {
                if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                    throw new InvalidOperationException("Skeleton left combat");
                RecordChallengeWait("splash-ready", rider);
                yield return null;
            }
            fixtureEvidence.Remove("waiting");
            fixtureAdmission.AssertLive();
            var radius = selector.AoERadius.Meters;
            challengeBystander = new DiagnosticCombatTargetService(logger);
            var construct = challengeBystander.SpawnForCavalier(fixtureAdmission, ChallengeSplashPoint(rider, skeleton, radius), true);
            challengeTypes["construct"] = ChallengeCreature(challengeBystander, true);
            while (!challengeBystander.PrepareForPlayerClick(construct)) yield return null;
            if (!challengeBystander.QueueBidirectionalCombatMemory(rider, construct)) throw new InvalidOperationException("Typed target has no combat memory.");
            var closures = new JArray();
            challengeTypes["closures"] = closures;
            void Closed(string caster, string target, CavalierChallengeLedger.CloseReason reason) =>
                closures.Add(new JObject { ["caster"] = caster, ["target"] = target, ["reason"] = reason.ToString(), ["frame"] = Time.frameCount });
            ledger.Closed += Closed;
            try
            {
                // Visibility on the spawn tick alone is insufficient for a command that rechecks its target.
                int readyFrames = 0;
                var readiness = new JArray();
                challengeTypes["readiness"] = readiness;
                while (readyFrames < 2)
                {
                    if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease() || !challengeBystander.RefreshBidirectionalCombatMemoryLease())
                        throw new InvalidOperationException("Flask targets lost combat");
                    var ready = rider.Commands.Empty && rider.Commands.Queue.Count == 0 && !rider.AreHandsBusyWithAnimation &&
                        rider.CombatState.CanActInCombat && construct.IsInCombat && construct.IsVisibleForPlayer &&
                        rider.CombatState.Cooldown.StandardAction <= 0 && ability.IsAvailable && ability.CanTarget(new TargetWrapper(construct));
                    if (ready) readiness.Add(Time.frameCount); else readiness.Clear();
                    readyFrames = readiness.Count;
                    if (readyFrames < 2)
                    {
                        RecordChallengeWait("splash-targets", rider);
                        yield return null;
                    }
                }
                fixtureEvidence.Remove("waiting");
                fixtureAdmission.AssertLive();
                areaItem.RequireExactlyEquipped("Challenge area cast", 2);
                var aim = new TargetWrapper(construct);
                var distance = Vector3.Distance(skeleton.Position, construct.Position);
                var extras = Game.Instance.State.Units.Where(u => u != skeleton && u != construct && u.IsInGame && u.View != null &&
                    Vector3.Distance(u.Position, construct.Position) <= radius + u.View.Corpulence + .5f).ToArray();
                if (!ability.IsAvailable || !ability.CanTarget(aim) || extras.Length != 0 || distance > radius || distance <= 0f ||
                    !ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), skeleton))
                    throw new InvalidOperationException("Unsafe splash target");
                var selection = SelectionManager.Instance;
                var prior = selection.SelectedUnits.ToArray();
                var splash = new JObject { ["selectionBefore"] = new JArray(prior.Select(u => u.UniqueId)),
                    ["item"] = areaTrace.Identity(areaItem.Item),
                    ["actor"] = rider.UniqueId, ["main"] = construct.UniqueId, ["radius"] = radius, ["distance"] = distance,
                    ["nativeSelector"] = selector.GetType().FullName, ["otherUnitsInArea"] = extras.Length,
                    ["before"] = areaItem.Item.Count, ["hpBefore"] = skeleton.HPLeft, ["startFrame"] = Time.frameCount };
                challengeTypes["area"] = splash;
                // Historical exceptions belong only in the receipt reader. Every live item needs both samples.
                bool ObserveTargets(string key)
                {
                    var units = GameHelper.GetTargetsAround(construct.EyePosition, selector.AoERadius, true, false).ToArray();
                    var clearance = skeleton.View.Corpulence + construct.View.Corpulence;
                    splash[key] = new JObject { ["frame"] = Time.frameCount, ["bodyRadius"] = clearance,
                        ["horizontal"] = ChallengeHorizontalDistance(skeleton.Position, construct.Position),
                        ["targets"] = new JArray(units.Take(8).Select(u => u.UniqueId)), ["count"] = units.Length };
                    return units.Length == 2 && units.Any(u => ReferenceEquals(u, skeleton)) &&
                        units.Any(u => ReferenceEquals(u, construct)) &&
                        ChallengeHorizontalDistance(skeleton.Position, construct.Position) > clearance;
                }
                if (!ObserveTargets("beforeSelector"))
                    throw new InvalidOperationException("Native area query mismatch");
                areaTrace.BeginCase("marked-splash");
                var eventOffset = areaTrace.EventCount;
                try
                {
                    // Use the same item input and synchronous shell resolution as the stock casting controls.
                    selection.SelectUnit(rider.View, true, true, false);
                    if (!selection.SelectedUnits.SequenceEqual(new[] { rider }))
                        throw new InvalidOperationException("Select only flask owner");
                    var handler = Game.Instance.SelectedAbilityHandler;
                    handler.SetAbility(ability);
                    var resolved = handler.GetTarget(construct.View.gameObject, construct.Position, ability);
                    splash["resolved"] = resolved?.Unit?.UniqueId;
                    if (!ReferenceEquals(resolved?.Unit, construct) || !ability.CanTarget(resolved) ||
                        !handler.OnClick(construct.View.gameObject, construct.Position, 0, false, false))
                        throw new InvalidOperationException("Construct click refused");
                    var command = rider.Commands.Raw.Concat(rider.Commands.Queue).OfType<UnitUseAbility>().Distinct().Single(c =>
                        ReferenceEquals(c.Spell?.Blueprint, ability.Blueprint) && ReferenceEquals(c.Spell.SourceItem, areaItem.Item) &&
                        ReferenceEquals(c.Executor, rider) && ReferenceEquals(c.Target?.Unit, construct) && !c.IsActed);
                    splash["command"] = areaTrace.Identity(command);
                    var boundaries = new JArray();
                    splash["boundaries"] = boundaries;
                    void ObserveBoundary()
                    {
                        var target = command.Target?.Unit;
                        var sample = new JObject {
                            ["frame"] = Time.frameCount, ["started"] = command.IsStarted,
                            ["actor"] = command.Executor.UniqueId, ["command"] = areaTrace.Identity(command),
                            ["item"] = areaTrace.Identity(command.Spell?.SourceItem), ["time"] = command.TimeSinceStart,
                            ["result"] = command.Result.ToString(), ["shouldInterrupt"] = command.ShouldBeInterrupted,
                            ["process"] = areaTrace.Identity(command.ExecutionProcess),
                            ["processEnded"] = command.ExecutionProcess?.IsEnded,
                            ["animation"] = areaTrace.Identity(command.Animation),
                            ["animationActed"] = command.Animation?.IsActed, ["animationFinished"] = command.Animation?.IsFinished,
                            ["handsBusy"] = rider.AreHandsBusyWithAnimation, ["approachRadius"] = command.ApproachRadius,
                            ["canTarget"] = target != null && target.IsInState && !command.IsActed
                                ? (bool?)command.Spell.CanTarget(command.Target) : null,
                            ["acted"] = command.IsActed, ["finished"] = command.IsFinished,
                            ["target"] = target?.UniqueId, ["exact"] = ReferenceEquals(target, construct),
                            ["visible"] = construct.IsVisibleForPlayer, ["inCombat"] = construct.IsInCombat,
                            ["hostile"] = rider.IsEnemy(construct), ["inState"] = construct.IsInState,
                            ["abilityReady"] = ability.IsAvailable, ["itemCount"] = areaItem.Item.Count,
                            ["canAct"] = rider.CombatState.CanActInCombat,
                            ["standard"] = rider.CombatState.Cooldown.StandardAction,
                            ["swift"] = rider.CombatState.Cooldown.SwiftAction,
                            ["distance"] = Vector3.Distance(construct.Position, rider.Position),
                            ["splashDistance"] = Vector3.Distance(construct.Position, skeleton.Position)
                        };
                        if (boundaries.Count == 32) boundaries.RemoveAt(1);
                        boundaries.Add(sample);
                    }
                    using (var observation = new ChallengeSplashObservation(rider, command, graph, areaTrace))
                    {
                        splash["damage"] = observation.Damage; splash["errors"] = observation.Errors;
                        splash["endEvents"] = observation.EndEvents;
                        splash["delivery"] = observation.delivery;
                        while (!command.IsFinished || command.ExecutionProcess != null && !command.ExecutionProcess.IsEnded || !areaTrace.ProcessesSettled)
                        {
                            ObserveBoundary();
                            RecordChallengeWait("splash-cast", rider);
                            splash["shell"] = areaTrace.Shell(command);
                            yield return null;
                        }
                        ObserveBoundary();
                        fixtureEvidence.Remove("waiting");
                        splash["shell"] = areaTrace.Shell(command);
                        if (observation.EndEvents.Count != 1 || !command.IsActed || command.ExecutionProcess == null || !command.ExecutionProcess.IsEnded)
                            throw new InvalidOperationException("Flask ended without cast");
                        splash["endFrame"] = Time.frameCount; splash["acted"] = command.IsActed;
                        splash["context"] = areaTrace.Identity(command.ExecutionProcess.Context);
                        splash["process"] = areaTrace.Identity(command.ExecutionProcess);
                        splash["after"] = areaItem.Item.Count; splash["hpAfter"] = skeleton.HPLeft;
                        var hit = observation.Damage.Where(row => (string)row["victim"] == skeleton.UniqueId).ToArray();
                        var isolated = ObserveTargets("afterSelector");
                        if (!observation.complete || observation.Errors.Count != 0)
                            throw new InvalidOperationException("Flask trace incomplete");
                        // Only a fully settled, paid, isolated command missing secondary damage
                        // may proceed to independent controls. It still fails this selection.
                        if (isolated && hit.Length == 0 && observation.Errors.Count == 0 &&
                            observation.Damage.Count > 0 && observation.Damage.All(row =>
                                (string)row["victim"] == construct.UniqueId && (int)row["context"] == (int)splash["context"] &&
                                (int)row["item"] == (int)splash["item"] && !(bool)row["fake"]) &&
                            command.Result.ToString() == "Success" && areaItem.Item.Count == 1 &&
                            skeleton.HPLeft == (int)splash["hpBefore"] && construct.Descriptor.State.IsConscious &&
                            ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), skeleton))
                            challengeTypes["missingSplash"] = true;
                        else if (!isolated || !command.IsActed || areaItem.Item.Count != (int)splash["before"] - 1 || hit.Length != 1 || observation.Errors.Count != 0 ||
                            (int)hit[0]["damage"] != 1 || (int)hit[0]["beforeDifficulty"] != 1 || (int)splash["hpBefore"] - skeleton.HPLeft != 1 ||
                            (int)hit[0]["context"] != (int)splash["context"] || (int)hit[0]["item"] != (int)splash["item"] ||
                            (bool)hit[0]["weaponAttack"] || (bool)hit[0]["fake"] || (string)hit[0]["marked"] != skeleton.UniqueId ||
                            ((JArray)hit[0]["challengeModifiers"]).Count != 0 || observation.Damage.Any(row =>
                                (string)row["victim"] != skeleton.UniqueId && (string)row["victim"] != construct.UniqueId))
                            throw new InvalidOperationException("Marked splash mismatch");
                    }
                }
                finally
                {
                    splash["events"] = areaTrace.EventsSince(eventOffset);
                    ReturnWhenClear("Flask selection", () =>
                    {
                        selection.MultiSelect(prior.Select(u => u.View), false);
                        splash["selectionAfter"] = new JArray(selection.SelectedUnits.Select(u => u.UniqueId));
                        if (!selection.SelectedUnits.SequenceEqual(prior))
                            throw new InvalidOperationException("Flask selection not restored");
                    });
                }
                if (heldReturns.Count != 0) throw new InvalidOperationException("Flask selection kept: the run was stopped");
                ReleaseCavalierAreaItem();
                {
                    var item = challengeTypes["item"];
                    fixtureAdmission.AssertLive();
                    if (!(bool)challengeTypes["traceComplete"] || !(bool)item["disposed"] || !(bool)item["slotRestored"] ||
                        !(bool)item["noOwnedItemResident"] || !rider.Commands.Empty || rider.Commands.Queue.Count != 0 ||
                        !skeleton.Descriptor.State.IsConscious || !construct.Descriptor.State.IsConscious)
                        throw new InvalidOperationException("Flask controls unsettled");
                    challengeTypes["itemSettledFrame"] = Time.frameCount;
                }
                // Native fact removal tests invalidation. Then independently spend the second use on the construct.
                var mark = ledger.SourceOf(rider.UniqueId) as Buff;
                if (!ReferenceEquals(mark?.Owner.Unit, skeleton)) throw new InvalidOperationException("Lost mark before invalidation");
                mark.Remove();
                while (ledger.Count != 0 || skeleton.Descriptor.Buffs.Enumerable.Contains(mark)) yield return null;
                var cast = ChallengeSecondCast(rider, construct, graph, challengeTypes, 1, 0);
                try { while (cast.MoveNext()) yield return null; }
                finally { (cast as IDisposable)?.Dispose(); }
                if (!Game.Instance.Player.IsInCombat || !ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), construct))
                    throw new InvalidOperationException("Lost mark before disengagement");
                challengeTypes["withdrawFrame"] = Time.frameCount;
                var withdrawals = new JArray();
                challengeTypes["withdrawals"] = withdrawals;
                fixtureTargets.WithdrawTypedOpponent(fixtureAdmission, false, withdrawals);
                // Both changes can share a frame. Bind the second withdrawal to a still-live mark.
                challengeTypes["combatBetween"] = Game.Instance.Player.IsInCombat;
                var retained = CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark);
                challengeTypes["markedBetween"] = retained?.UniqueId;
                if (!(bool)challengeTypes["combatBetween"] || !ReferenceEquals(retained, construct))
                    throw new InvalidOperationException("Combat or mark lost after skeleton withdrawal");
                challengeBystander.WithdrawTypedOpponent(fixtureAdmission, true, withdrawals);
                // The existing stage timeout bounds native refresh, combat exit and deferred buff removal.
                bool settled;
                do
                {
                    yield return null;
                    fixtureAdmission.AssertLive();
                    settled = fixtureTargets.ObserveWithdrawal(fixtureAdmission, skeleton, withdrawals[0]);
                    settled &= challengeBystander.ObserveWithdrawal(fixtureAdmission, construct, withdrawals[1]);
                } while (!settled || Game.Instance.Player.IsInCombat || ledger.Count != 0 ||
                    construct.Descriptor.Buffs.Enumerable.Any(b => ReferenceEquals(b.Blueprint, graph.ChallengeMark)));
                challengeTypes["afterCombatEnd"] = ObserveChallenge(rider.Descriptor, graph);
                challengeTypes["livingConstruct"] = construct.IsInGame && construct.IsInState && construct.Descriptor.State.IsConscious &&
                    Game.Instance.State.Units.Any(u => ReferenceEquals(u, construct));
                challengeTypes["endFrame"] = Time.frameCount;
                if (!(bool)challengeTypes["livingConstruct"] || closures.Count != 2 || (string)closures[0]["reason"] != "Invalidated" ||
                    (string)closures[1]["reason"] != "CombatEnded" || (int)challengeTypes["afterCombatEnd"]["resourceLeft"] != 0)
                    throw new InvalidOperationException("Mark survived combat or wrong closure");
            }
            finally { ledger.Closed -= Closed; }
            while (!challengeBystander.DestroyAndVerify()) yield return null;
            challengeTypes["otherRemoved"] = true;
        }

        private IEnumerator ChallengeFinalLevels(Game game, CavalierClassGraph graph)
        {
            if (!fixtureSettled || !fixtureAdmission.TypedSelection || game.Player.IsInCombat)
                throw new InvalidOperationException("L19 needs settled combat");
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var levels = new JArray();
            challengeTypes["terminalLevels"] = levels;
            while (true)
            {
                if (!ChallengePetSettled(rider, horse, fixturePetLevels)) { yield return null; continue; }
                if (rider.Descriptor.Progression.CharacterLevel == 19) break;
                CommitChallengeFixtureLevel(game, graph, rider, fixtureBuilder, levels);
                fixtureStepStarted = elapsedSeconds;
                yield return null;
            }
            fixtureAdmission.AssertLive();
            challengeTypes["finalOwner"] = Sprint8Facts.Owner(horseCompanion, rider.Descriptor);
            challengeTypes["final"] = ObserveChallenge(rider.Descriptor, graph);
            if ((int)challengeTypes["final"]["resourceLeft"] != 0 || (int)challengeTypes["final"]["resourceMax"] != 7 || (int)challengeTypes["final"]["marks"] != 0)
                throw new InvalidOperationException("L19 uses or marks mismatch");
        }
    }
}
