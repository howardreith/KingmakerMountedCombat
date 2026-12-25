using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using Newtonsoft.Json.Linq;

// What the plan own-save needs of CavalierOrderWorld beside the other orders' plans: a Tactician who has earned his feat, the save step, and the
// loaded run after it. Real here: the product's records of a unit (OwnUnit), its choice of timed effects, the share with its delivery, and the
// native end of every effect in real time and turn by turn. Not real: the file, the load and the second process. The loaded run is the same
// world played on, which is why no offline run says anything about what a save keeps.
public static partial class CavalierChassisProbe
{
    // The share's own code reads engine names for its report; they are this library's.
    static void OwnStart(Action<MethodBase> calls)
    {
        orderCalls["Object.get_name"] = typeof(CavalierChassisProbe).GetMethod("EngineName", F);
        foreach (var method in K("KingmakerMountedCombat.Integration.CavalierClassService").Assembly.GetTypes().Where(t => t.FullName.StartsWith("KingmakerMountedCombat.Integration.CavalierTactician") && !t.ContainsGenericParameters)
            .SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly)).Where(m => m.GetMethodBody() != null && !m.IsGenericMethodDefinition && Reads(m, typeof(UnityEngine.Object).GetMethod("get_name")))) calls(method);
    }
    static bool Reads(MethodInfo method, MethodBase wanted)
    {
        byte[] body = method.GetMethodBody().GetILAsByteArray();
        for (int i = 0; i + 4 < body.Length; i++) if (body[i] == 0x28 || body[i] == 0x6F) { try { if (Equals(method.Module.ResolveMethod(BitConverter.ToInt32(body, i + 1)), wanted)) return true; } catch (Exception) { } }
        return false;
    }

    sealed partial class OrderPlay
    {
        static readonly Type host = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost");
        // "" plays the plan to its end; "real" and "turns" play the loaded run from the save step on.
        public string Loaded = "";
        JObject own;

        // The level 1 and level 9 Tactician features with their native selections, for a build that declares its feat.
        void Teach(string name, int from, int to)
        {
            var choice = plan["actors"][name]["choices"] == null ? null : plan["actors"][name]["choices"]["1"]; if (choice == null || choice["Tactician.Selection"] == null) return;
            var progression = units[name].Descriptor.Progression; string chosen = (string)choice["Tactician.Selection"], key = chosen == "d26eb8ab2aabd0e45a4d7eec0340bbce" ? "TandemTrip" : chosen == "6337b37f2a7c11b4ab0831d6780bce2a" ? "ShakeItOff" : null; if (key == null) throw new InvalidOperationException("The offline library shares Tandem Trip and Shake It Off only");
            var feat = (BlueprintFeature)Get(((Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility)Print("Tactician." + key + ".Swift")).ComponentsArray.Single(c => c.GetType().Name == "CavalierTacticianEarned"), "Feat");
            feat.AssetGuid = chosen;
            if (Get(progression, "m_Selections") == null) Field(progression, "m_Selections", Activator.CreateInstance(typeof(Kingmaker.UnitLogic.UnitProgressionData).GetField("m_Selections", F).FieldType));
            if (from <= 1) { progression.AddSelection((BlueprintFeatureSelection)Print("Tactician.Selection"), 1, feat); progression.Features.AddFeature(feat); progression.Features.AddFeature((BlueprintFeature)Print("Tactician.Feature")); }
            if (from <= 9 && to >= 9) progression.Features.AddFeature((BlueprintFeature)Print("GreaterTactician.Feature"));
            if (name == "rider" && from <= 15 && to >= 15 && plan["actors"][name]["choices"]["15"] != null && (string)plan["actors"][name]["choices"]["15"]["247a4068296e8be42890143f451b4b45"] == "1e1f627d26ad36f43bbd26cc2bf8ac7e")
            {
                var feats = New<BlueprintFeatureSelection>("BasicFeatSelection");
                feats.AssetGuid = "247a4068296e8be42890143f451b4b45";
                var source = New<BlueprintProgression>("BasicFeatsProgression");
                source.AssetGuid = "5b72dd2ca2cb73b49903806ee8986325";
                var focus = New<BlueprintParametrizedFeature>("WeaponFocus");
                focus.AssetGuid = "1e1f627d26ad36f43bbd26cc2bf8ac7e";
                focus.Ranks = 1;
                focus.ParameterType = FeatureParameterType.WeaponCategory;
                progression.AddSelection(feats, 15, focus);
                using (new Kingmaker.UnitLogic.Feature.ParamContextData(new FeatureParam(Kingmaker.Enums.WeaponCategory.Longsword)))
                    progression.Features.AddFeature(focus);
                var fact = progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, focus));
                CavalierChassisProbe.Put(fact, "Source", source);
            }
        }

        // The hires' and the foundation's bonds, and what the first native records show on them beside the plan's own effects: the Lion's second
        // Tactician choice of level 9 and the second hire's of level 1 (the builder's first one is Tandem Trip for everybody), none for the foundation's owner, who was made before the
        // class had it (cav03-tactician-share-04, cav03-party-cold-04), both banners on whoever is near, the second's running Mounted Combat and the
        // mark that another mod keeps on the main character, under an identity of its own (cav05-plan-*, cav06-plan-*).
        void Bond()
        {
            if (units["rider"].Descriptor.Pet != null) return;
            foreach (string name in new[] { "rider", "second", "owner" })
            {
                Field(units[name].Descriptor, "m_Pet", Ref(units[name + "Mount"], units[name + "Mount"].UniqueId)); Field(units[name + "Mount"].Descriptor, "Master", Ref(units[name], units[name].UniqueId));
                var progression = units[name].Descriptor.Progression; var selection = (BlueprintFeatureSelection)Print("Tactician.Selection"); if (Get(progression, "m_Selections") == null) Field(progression, "m_Selections", Activator.CreateInstance(typeof(Kingmaker.UnitLogic.UnitProgressionData).GetField("m_Selections", F).FieldType));
                if (name == "owner" && minimalOwner)
                {
                    var defense = New<BlueprintFeature>("CoordinatedDefense");
                    defense.AssetGuid = "992fd59da1783de49b135ad89142c6d7";
                    defense.Ranks = 1;
                    var grant = New<BlueprintProgression>("CavalierProgression");
                    grant.AssetGuid = "61b188a84459c0b2da215abe64d116bf";
                    progression.AddSelection(selection, 1, defense);
                    progression.Features.AddFeature(defense);
                    CavalierChassisProbe.Put(progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, defense)), "Source", grant);
                }
                if (name == "rider" && plan["actors"]["rider"]["level"].Value<int>() >= 9) { var outflank = (BlueprintFeature)Print("422dab7309e1ad343935f33a4d6e9f11"); progression.AddSelection(selection, 9, outflank); progression.Features.AddFeature(outflank); }
                if (name != "second") continue; progression.Features.AddFeature((BlueprintFeature)Print("Tactician.Feature")); var feat = units["rider"].Descriptor.Progression.GetSelections(selection, 1).Single(); progression.AddSelection(selection, 1, feat); progression.Features.AddFeature(feat);
            }
            foreach (string cavalier in new[] { "rider", "second" }) { Lasting(cavalier, cavalier, "CavalierBannerAuraBuff", "40c9c4727d931698bf3d8cc8ee17d4fa"); foreach (string near in new[] { "rider", "riderMount", "second", "secondMount", "main", "owner", "ownerMount" }) Lasting(near, cavalier, "CavalierBannerEffectBuff", "07304bf9dd716aab1da05007b40d4803"); }
            Lasting("second", "second", "MountedCombatToggleBuff", "e96b0d47c3a2485f8d21f07ea5c4193b"); Lasting("main", "main", "GlitterdustBlindnessBuff(Clone)", "52e4be2ba79c8c94d907bdbaf23ec15f#CraftMagicItems(timer)");
        }
        readonly Dictionary<string, Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff> lasting = new Dictionary<string, Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>();
        void Lasting(string on, string by, string name, string guid)
        {
            Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff print; if (!lasting.TryGetValue(guid, out print)) { print = New<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(name); print.AssetGuid = guid; print.Stacking = Kingmaker.UnitLogic.Buffs.Blueprints.StackingType.Stack; lasting[guid] = print; }
            units[on].Descriptor.Buffs.AddBuff(print, units[by], (TimeSpan?)null);
        }

        UnitEntityData[] Everyone() { return units.Where(u => !gone.Contains(u.Key)).Select(u => u.Value).ToArray(); }
        double Clock { get { return game.Player.GameTime.TotalSeconds; } }
        static JArray At(UnitEntityData unit) { return new JArray((double)unit.Position.x, (double)unit.Position.y, (double)unit.Position.z); }
        // The host's OwnState around its own record of every unit; the pair and the modes are this world's.
        JObject Own(bool whole)
        {
            foreach (var unit in Everyone().Where(u => Get(u.Descriptor.Progression, "m_Selections") == null)) Field(unit.Descriptor.Progression, "m_Selections", Activator.CreateInstance(typeof(Kingmaker.UnitLogic.UnitProgressionData).GetField("m_Selections", F).FieldType));
            return new JObject { { "frame", frame }, { "gameSeconds", Clock }, { "inCombat", OrderStubs.Fighting }, { "paused", false }, { "peaceful", !OrderStubs.Fighting }, { "turnBased", OrderStubs.TurnBased }, { "roster", OrderStubs.TurnBased ? new JArray(order.Select(u => (object)u.UniqueId).ToArray()) : null }, { "registered", whole ? new JArray((string[])K("KingmakerMountedCombat.Integration.MountedRemovalPreparation").GetProperty("RegisteredBlueprintGuids", F).GetValue(null, null)) : null }, { "turnStart", OrderStubs.TurnBased ? (double?)OrderStubs.TurnStart.TotalSeconds : null },
                { "units", new JArray(Everyone().Select(u => (object)host.GetMethod("OwnUnit", F).Invoke(null, new object[] { u, whole })).ToArray()) },
                { "weaponFocus", whole ? (JArray)host.GetMethod("OwnFocus", F).Invoke(null, new object[] { new[] { units["rider"] } }) : null },
                { "pairs", Pairs() } };
        }
        JArray Pairs()
        {
            var rider = units["rider"]; var mount = units["riderMount"];
            return new JArray(new JObject { { "id", "00000000000040008000000000000001" }, { "generation", 1 }, { "rider", rider.UniqueId }, { "mount", mount.UniqueId }, { "state", "Mounted" }, { "seated", true }, { "riderAt", At(rider) }, { "mountAt", At(mount) } });
        }
        Buff[] Timed(double until) { return (Buff[])host.GetMethod("OwnTimed", F).Invoke(null, new object[] { Everyone(), until }); }
        static string Picture(IEnumerable<Buff> all) { return string.Join(";", all.Select(b => b.Owner.Unit.UniqueId + b.Blueprint.AssetGuid + b.EndTime.Ticks).ToArray()); }

        void Save(JObject result)
        {
            result["atSave"] = Own(true); frame += 40; Pass(0.2);
            if (orderFault == "save-loses") units["main"].Descriptor.Buffs.RemoveFact((Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)Print("Order.Lion.Call.Buff"));
            if (orderFault == "save-spends") units["rider"].Descriptor.Resources.Spend((Kingmaker.Blueprints.BlueprintAbilityResource)Print("Challenge.Resource"), 1);
            result["committed"] = Own(true);
        }

        // The loaded run as the host records it, from the world as the save left it.
        void Load(double saved)
        {
            own = new JObject { { "peace", new JArray(0, 1, 1, 0) }, { "savedGameSeconds", saved } }; double until = Clock + 120; own["first"] = Own(true); own["pairSeen"] = new JObject { { "frame", frame }, { "pairs", Pairs() } };
            // Native may mount the loaded pair some frames after the first eligible one.
            if (orderFault == "pair-later") { own["first"]["pairs"] = new JArray(); own["pairSeen"]["frame"] = frame + 4; } Pass(0.9); own["settled"] = Own(true); Pass(3); own["later"] = Own(true);
            int token = 1;
            if (Loaded == "real")
            {
                // The product's own failed save of the ally who agreed; the dice are the trace's seeded ones or a plain 2.
                var before1 = Own(false); var saves = (JArray)host.GetMethod("OwnFail", F).Invoke(null, new object[] { units["main"] }); own["answer"] = new JObject { { "unit", units["main"].UniqueId }, { "before", before1 }, { "saves", saves }, { "after", Own(false) } };
                var rows = new JArray(); var calm = new JArray(); own["expiries"] = rows; own["expiryCalm"] = calm; string seen = Picture(Timed(until)); double before = game.Player.GameTime.TotalSeconds; int at = frame;
                while (seen != "")
                {
                    // One frame is one native tick here.
                    Pass(0.05); string now = Picture(Timed(until)); if (now != seen) { rows.Add(new JObject { { "frame", frame }, { "previousFrame", frame - 1 }, { "previousGameSeconds", before }, { "gameSeconds", game.Player.GameTime.TotalSeconds }, { "world", new JArray(Own(false)) } }); calm.Add(true); }
                    seen = now; before = game.Player.GameTime.TotalSeconds; if (frame - at > 100000) throw new InvalidOperationException("An effect never ended");
                }
            }
            else
            {
                own["mode"] = new JArray(false, true, true, true); var rows = new JArray(); own["rounds"] = rows; OrderStubs.TurnBased = true; Fight(true); Enlist();
                // Another order of initiative: the same one begun with somebody else, or the other way round.
                bool stopOnRider = orderFault.StartsWith("stop-order-", StringComparison.Ordinal);
                string initiative = stopOnRider ? orderFault.Substring(5) : orderFault;
                if (initiative.StartsWith("order-")) { string asked = initiative.Substring(6); if (asked.StartsWith("r")) { order.Reverse(); asked = asked.Substring(1); } int by = int.Parse(asked) % order.Count; var head = order.Take(by).ToArray(); order.RemoveRange(0, by); order.AddRange(head); }
                // Whoever is next in the order of initiative: everybody has one turn in a round, the mount inside its rider's.
                // After the last effect the host still waits for an observed turn outside the pair.
                while (Timed(until).Length != 0 || (ReferenceEquals(OrderStubs.Current, units["rider"]) != stopOnRider))
                {
                    if (token > 400) throw new InvalidOperationException("An effect never ended"); Next();
                    rows.Add(new JObject { { "turn", new JObject { { "turnBased", true }, { "round", game.TurnBasedCombatController.RoundNumber }, { "unit", OrderStubs.Current.UniqueId }, { "status", "Acting" }, { "token", ++token }, { "acting", false } } }, { "real", frame / 60.0 }, { "state", Own(false) } });
                }
            }
            if (Loaded != "real") own["endedPair"] = new JArray(units["rider"].UniqueId, units["riderMount"].UniqueId, 1, true, true);
            own["final"] = Own(true);
            if (Loaded != "real") own["final"]["turn"] = new JObject {
                { "turnBased", true }, { "round", game.TurnBasedCombatController.RoundNumber },
                { "unit", OrderStubs.Current.UniqueId }, { "token", token }, { "status", "Acting" }, { "acting", false } };
        }
    }
}
