using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Installed only inside the first-level isolated hire. Keep the first and latest sample for
    // each boundary and owner role so repeated previews cannot evict the live commit.
    internal sealed class CavalierCreationProbe : IDisposable
    {
        private const string HarmonyId = "KingmakerMountedCombat.Diagnostics.CavalierCreation";
        private static CavalierCreationProbe active;
        private readonly Func<UnitDescriptor> hire;
        private readonly CavalierClassGraph graph;
        private readonly Chunk7OwnerSeedObserverFaults faults = new Chunk7OwnerSeedObserverFaults();
        private readonly JObject samples = new JObject();
        private readonly JArray errors = new JArray();
        private readonly object sync = new object();
        private HarmonyInstance harmony;
        private int sequence, errorCount;

        internal CavalierCreationProbe(Func<UnitDescriptor> hire, CavalierClassGraph graph)
        {
            this.hire = hire;
            this.graph = graph;
        }

        internal void Install()
        {
            if (active != null || harmony != null) throw new InvalidOperationException("Cavalier creation observer already installed.");
            if (typeof(AddPet).Module.ModuleVersionId != new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7") ||
                typeof(UberDebug).Module.ModuleVersionId != new Guid("57f03756-55de-42f5-8bb3-e983306082b2"))
                throw new InvalidOperationException("Unexpected native modules for the Cavalier creation observer.");
            harmony = HarmonyInstance.Create(HarmonyId);
            active = this;
            Bind(typeof(HorseCompanionAddPet).GetMethod(nameof(HorseCompanionAddPet.OnFactActivate)), nameof(Before), nameof(After));
            Bind(typeof(HorseCompanionAddPet).GetMethod(nameof(HorseCompanionAddPet.OnTurnOn)), nameof(Before), nameof(After));
            Bind(Exact(typeof(AddPet), 0x06002510, "TryUpdatePet"), nameof(Before), nameof(After));
            Bind(Exact(typeof(AddFacts), 0x06002486, "OnFactActivate"), nameof(Before), nameof(After));
            Bind(Exact(typeof(AddAbilityResources), 0x06008636, "OnFactActivate"), nameof(Before), nameof(After));
            Bind(Exact(typeof(UberDebug), 0x06000664, "LogException", typeof(Exception), typeof(UnityEngine.Object)), nameof(Logged), null);
            Bind(Exact(typeof(UberDebug), 0x06000665, "LogExceptionChannel", typeof(string), typeof(Exception), typeof(UnityEngine.Object)), nameof(Logged), null);
        }

        private static MethodInfo Exact(Type type, int token, string name, params Type[] args) =>
            Chunk7OwnerSeedLoadProbe.Exact(type, token, name, typeof(void), args);

        private void Bind(MethodInfo method, string prefix, string postfix)
        {
            if (method == null) throw new MissingMethodException("Cavalier creation observer contract changed.");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            harmony.Patch(method, new HarmonyMethod(typeof(CavalierCreationProbe).GetMethod(prefix, flags)),
                postfix == null ? null : new HarmonyMethod(typeof(CavalierCreationProbe).GetMethod(postfix, flags)));
        }

        private static void Before(GameLogicComponent __instance, MethodBase __originalMethod) => Observe(__instance, __originalMethod, "enter");
        private static void After(GameLogicComponent __instance, MethodBase __originalMethod) => Observe(__instance, __originalMethod, "return");

        private static void Observe(GameLogicComponent component, MethodBase method, string phase)
        {
            var probe = active;
            if (probe == null) return;
            probe.faults.Run("creation component " + phase, () =>
            {
                var source = component as HorseCompanionAddPet;
                if (source == null && !ReferenceEquals(component.Fact?.Blueprint, probe.graph.Challenge)) return;
                var owner = ((OwnedGameLogicComponent<UnitDescriptor>)component).Owner;
                var builder = Game.Instance?.UI?.CharacterBuildController?.LevelUpController;
                var live = probe.hire();
                var role = owner == null ? "missing" : ReferenceEquals(owner, live) ? "hire" :
                    ReferenceEquals(owner, builder?.Unit) ? "builderUnit" : ReferenceEquals(owner, builder?.Preview) ? "preview" : "other";
                var key = method.DeclaringType.Name + "." + method.Name + "." + phase + "." + role;
                lock (probe.sync)
                {
                    var row = OwnerState(owner, source);
                    row["sequence"] = ++probe.sequence;
                    row["fact"] = component.Fact?.Blueprint?.AssetGuid;
                    row["active"] = component.Fact?.Active;
                    row["turnedOn"] = component.Fact?.IsTurnedOn;
                    row["builderUnit"] = ObjectId(builder?.Unit);
                    row["builderPreview"] = ObjectId(builder?.Preview);
                    row["hire"] = ObjectId(live);
                    row["buildMode"] = builder?.State?.Mode.ToString();
                    var bucket = probe.samples[key] as JObject;
                    if (bucket == null) probe.samples[key] = bucket = new JObject { ["first"] = row.DeepClone(), ["count"] = 0 };
                    bucket["last"] = row;
                    bucket["count"] = (int)bucket["count"] + 1;
                }
            });
        }

        private static void Logged(Exception ex)
        {
            var probe = active;
            if (probe == null) return;
            probe.faults.Run("creation UberDebug exception", () =>
            {
                lock (probe.sync)
                {
                    probe.errorCount++;
                    var ordinal = ++probe.sequence;
                    if (probe.errors.Count == 16) return;
                    var stack = ex?.ToString();
                    probe.errors.Add(new JObject { ["sequence"] = ordinal, ["type"] = ex?.GetType().FullName,
                        ["exception"] = stack == null || stack.Length <= 4096 ? stack : stack.Substring(0, 4096) });
                }
            });
        }

        private static int? ObjectId(object value) => value == null ? (int?)null : RuntimeHelpers.GetHashCode(value);

        private static JObject Pet(UnitEntityData pet) => pet == null ? null : new JObject
        {
            ["id"] = pet.UniqueId, ["object"] = ObjectId(pet), ["blueprint"] = pet.Blueprint?.AssetGuid,
            ["master"] = pet.Descriptor?.Master.Value?.UniqueId, ["destroyed"] = pet.Destroyed, ["shouldBeDestroyed"] = pet.ShouldBeDestroyed
        };

        private static JObject OwnerState(UnitDescriptor owner, HorseCompanionAddPet source) => new JObject
        {
            ["owner"] = owner?.Unit?.UniqueId, ["ownerObject"] = ObjectId(owner), ["holdingState"] = ObjectId(owner?.Unit?.HoldingState),
            ["defaultBuild"] = ElementsContext.GetData<DefaultBuildData>() != null, ["inGame"] = owner?.Unit?.IsInGame,
            ["ownerPetId"] = owner?.PetUniqueId, ["ownerPet"] = Pet(owner?.Pet), ["spawnedPet"] = Pet(source?.SpawnedPet),
            ["sourceObject"] = ObjectId(source), ["sourcePetBlueprint"] = source?.Pet?.AssetGuid
        };

        internal JObject Capture()
        {
            lock (sync)
            {
                var trace = new JObject { ["boundaries"] = samples.DeepClone(), ["uberExceptions"] = errors.DeepClone(),
                    ["exceptionCount"] = errorCount, ["observerFault"] = faults.QualificationFailure() };
                try
                {
                    var unit = hire();
                    var source = unit?.Progression.Features.SelectFactComponents<HorseCompanionAddPet>().FirstOrDefault();
                    trace["atFinish"] = OwnerState(unit, source);
                }
                catch (Exception error) { trace["finalSnapshotError"] = error.ToString(); }
                return trace;
            }
        }

        public void Dispose()
        {
            if (harmony == null) return;
            harmony.UnpatchAll(HarmonyId);
            harmony = null;
            active = null;
        }
    }
}
