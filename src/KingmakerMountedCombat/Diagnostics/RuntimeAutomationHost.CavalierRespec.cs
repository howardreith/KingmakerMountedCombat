using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Controls = KingmakerMountedCombat.Integration.NativeMountedControlService;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        // A builder copy can have the same unique ID as the live rider. Number
        // references within this one trace, and sample saved links without
        // resolving the game's UnitReferences inside its activation callbacks.
        private sealed class RespecTrace
        {
            private readonly RuntimeAutomationHost host;
            private readonly UnitEntityData actor, old;
            private readonly JArray trace = new JArray();
            private readonly List<object> refs = new List<object> { null };
            private readonly HashSet<string> spawned = new HashSet<string>(StringComparer.Ordinal);
            private bool failed;

            internal RespecTrace(RuntimeAutomationHost host, UnitEntityData actor, JObject into)
            {
                this.host = host;
                this.actor = actor;
                old = actor.Descriptor.Pet;
                into["bondTrace"] = trace;
            }

            private int Id(object x)
            {
                for (var i = 0; i < refs.Count; i++) if (ReferenceEquals(refs[i], x)) return i;
                refs.Add(x);
                return refs.Count - 1;
            }

            private static JArray ControlsOn(UnitDescriptor owner)
            {
                var list = new JArray();
                foreach (var a in owner.Abilities.Enumerable)
                {
                    var guid = a.Blueprint.AssetGuid;
                    if (guid == Controls.MountAbilityGuid || guid == Controls.MountStateAbilityGuid || guid == Controls.DismountAbilityGuid ||
                        guid == Controls.RiderPrimaryAbilityGuid || guid == Controls.MountPrimaryAbilityGuid || guid == Controls.MountedChargeAbilityGuid) list.Add(guid);
                }
                return list;
            }

            private JObject Owner(UnitDescriptor unit)
            {
                if (unit == null) return null;
                var sources = new JArray();
                var claims = new JArray();
                foreach (var fact in unit.Progression.Features.RawFacts)
                    foreach (var part in fact.Components)
                    {
                        if (part is AddPet source)
                        {
                            var id = CavalierExistingPetPrerequisite.SpawnedPetId(source);
                            if (unit.Unit?.UniqueId == actor.UniqueId && !string.IsNullOrEmpty(id)) spawned.Add(id);
                            sources.Add(new JArray(Id(part), fact.Blueprint.AssetGuid, source.Pet?.AssetGuid,
                                id));
                        }
                        if (part is CavalierPetBenefit benefit)
                            claims.Add(new JArray(benefit.Feature?.AssetGuid, benefit.ClaimSet));
                    }
                return new JObject { ["ref"] = Id(unit), ["unit"] = unit.Unit?.UniqueId, ["pet"] = unit.PetUniqueId,
                    ["sources"] = sources, ["claims"] = claims, ["controls"] = ControlsOn(unit) };
            }

            private JObject Animal(UnitEntityData animal) => new JObject {
                ["id"] = animal.UniqueId, ["ref"] = Id(animal), ["type"] = animal.Blueprint?.AssetGuid,
                ["master"] = animal.Descriptor?.Master.UniqueId, ["inState"] = animal.IsInState,
                ["destroyed"] = animal.Destroyed, ["pendingDestroy"] = animal.ShouldBeDestroyed,
                ["controls"] = animal.Descriptor == null ? null : ControlsOn(animal.Descriptor) };

            internal void Read(string phase) => Observe(phase, null, null);

            internal void Observe(string phase, HorseCompanionAddPet change, UnitEntityData target)
            {
                // Never throw through the native fact lifecycle or mask the original exception.
                // A missing, partial or overlong trace cannot qualify a success.
                try
                {
                    if (change != null && change.Owner?.Unit?.UniqueId != actor.UniqueId) return;
                    if (trace.Count >= 160 && phase != "exit") { failed = true; return; }
                    var row = new JObject { ["phase"] = phase, ["frame"] = Time.frameCount };
                    trace.Add(row);
                    if (target != null) row["target"] = Animal(target);
                    var game = Game.Instance;
                    var ui = game.UI.CharacterBuildController.LevelUpController;
                    var owner = actor.Descriptor;
                    row["live"] = Owner(owner);
                    row["leveling"] = Owner(ui?.Unit);
                    row["preview"] = Owner(ui?.Preview);
                    if (change != null)
                    {
                        var id = CavalierExistingPetPrerequisite.SpawnedPetId(change);
                        if (!string.IsNullOrEmpty(id)) spawned.Add(id);
                        row["changed"] = new JArray(Id(change), Id(change.Owner), id);
                    }
                    row["old"] = Animal(old);
                    var matches = new JArray();
                    row["animals"] = matches;
                    foreach (var u in game.State.Units)
                        if (u.Descriptor?.Master.UniqueId == actor.UniqueId || u.UniqueId == owner.PetUniqueId || u.UniqueId == old.UniqueId || spawned.Contains(u.UniqueId))
                            matches.Add(Animal(u));
                    row["party"] = new JArray(game.Player.PartyCharacters.Select(r => r.UniqueId));
                    row["mounted"] = host.PlanMounted(actor);
                    row["controlSettled"] = host.PlanControlsSettled();
                    if (change == null && (phase == "before" || phase == "settled" || phase == "exit"))
                    {
                        row["currentSource"] = Id(CavalierExistingPetPrerequisite.CurrentSource(owner, null, out var ambiguous));
                        row["ambiguous"] = ambiguous;
                        row["linked"] = Id(owner.Pet);
                        if (owner.Pet != null) row["resolvedPet"] = Animal(owner.Pet);
                        // Player.Party deliberately excludes pets. Record that list
                        // separately from the actual party members and their pets.
                        row["partyOnly"] = new JArray(game.Player.Party.Select(u => u.UniqueId));
                        row["partyWithPets"] = new JArray(PartyUnits(game, null).Select(u => u.UniqueId));
                    }
                }
                catch (Exception e)
                {
                    failed = true;
                    trace.Add(new JObject { ["fault"] = e.GetType().Name });
                }
            }

            internal bool HasControls() => host.PlanControlsSettled() &&
                actor.Descriptor.Abilities.Enumerable.Any(a => a.Blueprint.AssetGuid == Controls.MountAbilityGuid) &&
                actor.Descriptor.Abilities.Enumerable.Any(a => a.Blueprint.AssetGuid == Controls.MountStateAbilityGuid);

            internal void Verify()
            {
                var d = actor.Descriptor;
                var pet = d.Pet;
                var source = CavalierExistingPetPrerequisite.CurrentSource(d, null, out var ambiguous);
                if (failed || ambiguous || !(source is HorseCompanionAddPet) || pet == null || !pet.IsInState || pet.Destroyed || pet.ShouldBeDestroyed ||
                    !ReferenceEquals(source.SpawnedPet, pet) || !ReferenceEquals(pet.Descriptor.Master.Value, actor) ||
                    !Game.Instance.Player.Party.Contains(actor) || Game.Instance.Player.Party.Contains(pet) ||
                    PartyUnits(Game.Instance, null).Count(u => ReferenceEquals(u, pet)) != 1 ||
                    Game.Instance.State.Units.Count(u => (u.Descriptor?.Master.UniqueId == actor.UniqueId || spawned.Contains(u.UniqueId)) &&
                        !u.Destroyed && !u.ShouldBeDestroyed) != 1 ||
                    !ReferenceEquals(old, pet) && (old.Descriptor?.Master.UniqueId == actor.UniqueId || PartyUnits(Game.Instance, null).Contains(old)) ||
                    CavalierBenefitObservation.Observe(d).Any(r => (int)r["claimCount"] != ((bool)r["claimsPet"] ? 1 : 0)))
                    throw new InvalidOperationException("Respec companion ownership is not coherent");
            }
        }
    }
}
