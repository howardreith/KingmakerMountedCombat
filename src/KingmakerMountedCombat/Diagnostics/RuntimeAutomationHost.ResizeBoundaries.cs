using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Lab-only, for the boundaries of changed sizes: two size effects changed in one frame and every drawn frame around it, what a refused Mount click
    // tells the player, and a save of two mounted pairs of which one loses its size gap while the save is being loaded.
    internal sealed partial class RuntimeAutomationHost
    {
        // ---- two sizes in one frame

        private static readonly System.Reflection.FieldInfo SaddleLook = typeof(MountSaddleService).GetField("nextCheck", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private const int TogetherBefore = 20, TogetherAfter = 45, TogetherMost = 900;

        // Step inject with "with": the change of the ridden unit and that of its partner, in this order, within one frame, before either model has moved.
        // From twenty frames before to forty-five after both models have their new size and the saddle has settled, every drawn frame is kept.
        private IEnumerator PlanTogether(JObject step, UnitEntityData unit, JObject result)
        {
            result["injected"] = true;
            var other = PlanUnit(step["with"]["unit"]);
            var rider = PlanMountedRider(); var mount = rider == null ? null : PlanMountOf(rider);
            if (mount == null || !new[] { rider, mount }.Contains(unit) || !new[] { rider, mount }.Contains(other) || ReferenceEquals(unit, other)) throw new InvalidOperationException("Two sizes change together only on the two of one mounted pair");
            var rows = new JArray(); result["frames"] = rows; string fault = null; var last = -1;
            // The camera draws after every LateUpdate, the seat's own included: what is read here is what is drawn.
            Camera.CameraCallback drawn = camera =>
            {
                if (Time.frameCount == last || fault != null || rows.Count >= TogetherMost) return;
                last = Time.frameCount;
                try { rows.Add(PlanTogetherRow(rider, mount)); } catch (Exception error) { fault = error.GetType().Name + ": " + error.Message; }
            };
            Camera.onPreCull += drawn;
            try
            {
                yield return PlanWait(() => rows.Count >= TogetherBefore || fault != null, 20, "the drawn frames before the change");
                result["changedAt"] = Time.frameCount;
                PlanTogetherChange((JObject)step, unit); PlanTogetherChange((JObject)step["with"], other);
                // The saddle service looks at its animals twice a second. By chance, in one change out of thirty, that look falls into the frame of the change; here it
                // is made to. The look itself is the product's own.
                SaddleLook.SetValue(MountSaddleService.Current, 0f); MountSaddleService.Current.Update(); result["looked"] = true;
                result["sizes"] = new JObject { ["rider"] = rider.Descriptor.State.Size.ToString(), ["mount"] = mount.Descriptor.State.Size.ToString(),
                    ["riderDrawn"] = Math.Round(PlanDrawnSize(rider), 4), ["mountDrawn"] = Math.Round(PlanDrawnSize(mount), 4) };
                var quiet = 0; var counted = rows.Count;
                yield return PlanWait(() =>
                {
                    if (fault != null || rows.Count >= TogetherMost) return true;
                    if (rows.Count == counted) return false;
                    counted = rows.Count;
                    quiet = PlanSizeLeft(rider) <= 0.01f && PlanSizeLeft(mount) <= 0.01f && MountSaddleService.IsSettled(mount) ? quiet + 1 : 0;
                    return quiet >= TogetherAfter;
                }, 25, "both bodies at their new size");
            }
            finally { Camera.onPreCull -= drawn; }
            result["fault"] = fault;
        }

        private void PlanTogetherChange(JObject change, UnitEntityData unit)
        {
            if (change["fact"] != null)
            {
                var buff = (Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)PlanBlueprint<BlueprintUnitFact>(change["fact"]);
                unit.Descriptor.AddBuff(buff, unit, null);
                if (!unit.Descriptor.HasFact(buff)) throw new InvalidOperationException("The unit did not keep " + buff.name);
                return;
            }
            var taken = PlanBlueprint<BlueprintUnitFact>(change["remove"]);
            if (!unit.Descriptor.HasFact(taken)) throw new InvalidOperationException("The unit does not have " + taken.name);
            unit.Descriptor.RemoveFact(taken);
        }

        private static float PlanDrawnSize(UnitEntityData unit) => unit.View.transform.localScale.y / unit.View.OriginalScale.y;

        // One drawn frame, in world metres along the animal's own heading: the middle of the hip joints, the top of the back under them, the rider's place for
        // the rules, all from the animal's place; how far knees and feet lie to the right of the back; both drawn sizes, the saddle and the pair.
        private JArray PlanTogetherRow(UnitEntityData rider, UnitEntityData mount)
        {
            var root = mount.View.transform; var avatar = rider.View.CharacterAvatar.transform; var turn = Quaternion.Inverse(Quaternion.Euler(0f, mount.Orientation, 0f));
            Func<string, Vector3> bone = name => Sprint5Fixture.Bone(avatar, name).position;
            Func<Vector3, Vector3> from = point => turn * (point - mount.Position);
            var back = PlanSeatedBack(rider, mount); var anchor = back == null ? null : Sprint5Fixture.Bone(root, back.AnchorBoneName);
            if (anchor == null) throw new InvalidOperationException("The seat has no measured back");
            var top = anchor.TransformPoint(new Vector3(back.SeatTopInAnchorBone.X, back.SeatTopInAnchorBone.Y, back.SeatTopInAnchorBone.Z));
            var up = anchor.TransformDirection(new Vector3(back.UpInAnchorBone.X, back.UpInAnchorBone.Y, back.UpInAnchorBone.Z));
            var ahead = anchor.TransformDirection(new Vector3(back.ForwardInAnchorBone.X, back.ForwardInAnchorBone.Y, back.ForwardInAnchorBone.Z));
            Func<Vector3, float[]> three = value => new[] { value.x, value.y, value.z };
            Func<string, double> beside = name => Math.Round(PlanSeatSampling.Beside(three(bone(name)), three(top), three(up), three(ahead)), 4);
            var hips = from(0.5f * (bone("L_Up_leg") + bone("R_Up_leg"))); var seat = from(top); var rules = from(rider.Position);
            var pair = relationship.World.Registry.FindActive(rider); var worn = MountSaddleService.On(mount.View);
            return new JArray(Time.frameCount, Math.Round(Time.unscaledDeltaTime, 4), rider.Descriptor.State.Size.ToString(), mount.Descriptor.State.Size.ToString(),
                Math.Round(PlanDrawnSize(rider), 4), Math.Round(PlanDrawnSize(mount), 4), worn != null && worn.gameObject.activeSelf,
                PlanMounted(rider) ? pair?.Id.ToString("D") : null, PlanMounted(rider) ? pair?.Generation ?? 0 : 0,
                new JArray(Math.Round(hips.x, 4), Math.Round(hips.y, 4), Math.Round(hips.z, 4)), new JArray(Math.Round(seat.x, 4), Math.Round(seat.y, 4), Math.Round(seat.z, 4)),
                new JArray(Math.Round(rules.x, 4), Math.Round(rules.y, 4), Math.Round(rules.z, 4)),
                new JArray(beside("L_leg"), beside("R_leg"), beside("L_foot"), beside("R_foot")));
        }

        // ---- a refused Mount click

        // What the game shows the player while a refused click is made. Listens only.
        private sealed class PlanWarnings : IWarningNotificationUIHandler, IDisposable
        {
            internal readonly List<string> Texts = new List<string>();
            internal PlanWarnings() { EventBus.Subscribe(this); }
            public void HandleWarning(Kingmaker.UI.WarningNotificationType warningType, bool addToLog) { Texts.Add(warningType.ToString()); }
            public void HandleWarning(string text, bool addToLog) { Texts.Add(text); }
            public void Dispose() { EventBus.Unsubscribe(this); }
        }

        // Who was clicked, whose it is and why it is no mount for this rider, beside the rider's own companion and control.
        private JObject PlanRefusedTarget(UnitEntityData rider, UnitEntityData target) => new JObject
        {
            ["offered"] = rider.Descriptor.Abilities.GetAbility(nativeControls.MountAbility) != null, ["id"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid, ["name"] = target.Blueprint.name, ["master"] = target.Descriptor.Master.Value?.UniqueId,
            ["riderOriginalSize"] = rider.Descriptor.OriginalSize.ToString(), ["ownPet"] = rider.Descriptor.Pet?.UniqueId, ["supported"] = SupportedMountedProfiles.Resolve(target)?.Id,
            ["polymorphed"] = rider.GetActivePolymorph() != null || target.GetActivePolymorph() != null,
            ["ownReady"] = nativeControls.Evaluate(NativeMountedControlKind.MountCompanion, rider).IsEnabled
        };

        // ---- two pairs in one save

        // Every mounted pair but the named rider's, as it stands now, with where its rider's bar holds the mod's controls.
        private JArray BearBoarOthers(Game game, UnitEntityData rider) => new JArray(relationship.World.Registry.Owners
            .Where(pair => pair.Rider != null && pair.Mount != null && !ReferenceEquals(pair.Rider, rider))
            .Select(pair => { var row = BearBoarPair(game, pair.Rider, pair.Mount); row["slots"] = BearBoarSlots(pair.Rider); return (object)row; }).ToArray());

        // The player drags Mount / Dismount onto the bar, into the last free place of the main bar. A rider whose companion was replaced has none there: with the companion the mod
        // also forgets the place (MountedToolbarLifecycle, companion loss), and it sets the control by itself only once.
        private IEnumerator PlanShortcut(UnitEntityData rider, JObject result)
        {
            result["injected"] = true;
            yield return PlanWait(() => rider.Descriptor.Abilities.GetAbility(nativeControls.MountStateAbility)?.Active == true, 10, "the public control");
            result["before"] = BearBoarSlots(rider);
            if (((JArray)result["before"]).Count != 0) throw new InvalidOperationException("The bar holds a mounted control already");
            var place = -1;
            for (var index = 0; index < MountedControlSlotPolicy.MainBarSlotCount; index++) if (rider.UISettings.GetSlot(index, rider) is MechanicActionBarSlotEmpty) place = index;
            if (place < 0) throw new InvalidOperationException("The main bar is full");
            rider.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = rider, Ability = rider.Descriptor.Abilities.GetAbility(nativeControls.MountStateAbility).Data }, place);
            result["place"] = place;
            yield return PlanFrames(5);
            result["after"] = BearBoarSlots(rider);
        }

        // Every place where the rider's bar holds the public Mount / Dismount control or one of the two abilities behind it, which belong on no bar. live: the slot casts
        // the very ability the rider has now, as the product asks of a binding (NativeMountedControlService.IsCallableLiveBinding).
        private static JArray BearBoarSlots(UnitEntityData unit)
        {
            var rows = new JArray(); var slots = unit.UISettings?.Slots ?? new MechanicActionBarSlot[0];
            for (var index = 0; index < slots.Length; index++)
            {
                var slot = slots[index] as MechanicActionBarSlotAbility; var ability = slot?.Ability; var id = ability?.Blueprint?.AssetGuid;
                if (id != NativeMountedControlService.MountStateAbilityGuid && id != NativeMountedControlService.MountAbilityGuid && id != NativeMountedControlService.DismountAbilityGuid) continue;
                var fact = unit.Descriptor.Abilities.GetAbility(ability.Blueprint);
                rows.Add(new JObject { ["index"] = index, ["id"] = id, ["live"] = fact != null && fact.Active && ReferenceEquals(fact.Data, ability) && ReferenceEquals(ability.Caster?.Unit, unit) && ReferenceEquals(slot.Unit, unit) });
            }
            return rows;
        }

        private bool BearBoarLapses => request.BearBoarCold?.Transfer == "lapse";

        // From before the load to the end: a native preparation of anybody announces itself, also where nothing was owed and the counters show nothing.
        private void BearBoarListen() { closingWitness = new ClosingWitness(); bearBoarCold["heardFrom"] = Time.frameCount; }

        // Of two saved pairs every rider and animal of the party is watched, from the frame on in which it is one.
        private void BearBoarWatchParty()
        {
            if (bearBoarWatched["party"] == null) bearBoarWatched["party"] = new JArray();
            foreach (var unit in BearBoarSavedUnits().Where(unit => !bearBoarSpent.ContainsKey(unit) && unit.Descriptor != null && (unit.Descriptor.Pet != null || unit.Descriptor.Master.Value != null)))
            {
                var row = BearBoarWatchRow(unit); row["from"] = Time.frameCount + (bearBoarSpentFrame == Time.frameCount ? 1 : 0);
                ((JArray)bearBoarWatched["party"]).Add(row); bearBoarSpent[unit] = row;
            }
        }

        // A forced case: play loses a size between a save and its load only when something outside the save gave it. Once the product has given all four units
        // of the two pairs their saved state back, and before it has shown any pair, the first animal's growth is taken from it. From then on the
        // product's own restoration decides about both pairs with the sizes it finds.
        private void BearBoarLapse(UnitEntityData rider, UnitEntityData mount)
        {
            if (bearBoarCold["lapse"] != null || persistence.SemanticRestoreCount < 4) return;
            var growth = mount.Descriptor.Buffs.Enumerable.SingleOrDefault(buff => buff.Blueprint.AssetGuid == BearBoarGrowth);
            var row = new JObject { ["forced"] = true, ["frame"] = Time.frameCount, ["phase"] = persistence.ArchiveRestorePhase, ["semanticRestores"] = persistence.SemanticRestoreCount,
                ["presentationRestores"] = persistence.PresentationRestoreCount, ["owners"] = relationship.World.Registry.Owners.Length, ["loading"] = IsLoadingProcessActive(),
                ["riderSize"] = rider.Descriptor.State.Size.ToString(), ["sizeBefore"] = mount.Descriptor.State.Size.ToString(), ["held"] = growth != null };
            bearBoarCold["lapse"] = row; BearBoarWatchParty();
            if (growth != null) mount.Descriptor.RemoveFact(growth.Blueprint);
            row["sizeAfter"] = mount.Descriptor.State.Size.ToString();
            row["controls"] = ChallengeControlCounters();
        }

        // The pair that still fits: looked at beside the one on foot, by its own names and pictures.
        private IEnumerator BearBoarOtherLook(Game game, string name)
        {
            var others = relationship.World.Registry.Owners.Where(pair => !ReferenceEquals(pair.Rider, planUnits["rider"])).ToArray();
            var into = new JObject { ["pairs"] = BearBoarOthers(game, planUnits["rider"]) };
            if (bearBoarCold["other"] == null) bearBoarCold["other"] = new JObject();
            bearBoarCold["other"][name] = into;
            if (others.Length != 1) throw new InvalidOperationException("The load left " + others.Length + " other pairs, not one");
            if (!planUnits.ContainsKey("second"))
            {
                planUnits["second"] = others[0].Rider; planNames[others[0].Rider] = "second";
                planUnits["secondMount"] = others[0].Mount; planNames[others[0].Mount] = "secondMount";
            }
            yield return PlanSeat("cold-other-" + name + "-quick", new[] { planUnits["second"] }, into);
            into["pairsAfterRenders"] = BearBoarOthers(game, planUnits["rider"]);
        }

        private IEnumerator BearBoarOtherOff(Game game)
        {
            var row = new JObject { ["controlsBefore"] = ChallengeControlCounters() }; bearBoarCold["other"]["off"] = row;
            yield return PlanDismount(planUnits["second"], row);
            row["state"] = BearBoarPair(game, planUnits["second"], planUnits["secondMount"]);
        }
    }
}
