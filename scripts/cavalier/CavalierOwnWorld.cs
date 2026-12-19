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
            var progression = units[name].Descriptor.Progression; if ((string)choice["Tactician.Selection"] != "d26eb8ab2aabd0e45a4d7eec0340bbce") throw new InvalidOperationException("The offline library shares Tandem Trip only");
            var feat = (BlueprintFeature)Get(((Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility)Print("Tactician.TandemTrip.Swift")).ComponentsArray.Single(c => c.GetType().Name == "CavalierTacticianEarned"), "Feat");
            if (Get(progression, "m_Selections") == null) Field(progression, "m_Selections", Activator.CreateInstance(typeof(Kingmaker.UnitLogic.UnitProgressionData).GetField("m_Selections", F).FieldType));
            if (from <= 1) { progression.AddSelection((BlueprintFeatureSelection)Print("Tactician.Selection"), 1, feat); progression.Features.AddFeature(feat); progression.Features.AddFeature((BlueprintFeature)Print("Tactician.Feature")); }
            if (from <= 9 && to >= 9) progression.Features.AddFeature((BlueprintFeature)Print("GreaterTactician.Feature"));
        }

        UnitEntityData[] Everyone() { return units.Where(u => !gone.Contains(u.Key)).Select(u => u.Value).ToArray(); }
        double Clock { get { return Math.Round(game.Player.GameTime.TotalSeconds, 3); } }
        static JArray At(UnitEntityData unit) { return new JArray((double)unit.Position.x, (double)unit.Position.y, (double)unit.Position.z); }
        // The host's OwnState around its own record of every unit; the pair and the modes are this world's.
        JObject Own(bool whole)
        {
            var rider = units["rider"]; var mount = units["riderMount"];
            return new JObject { { "frame", frame }, { "gameSeconds", Clock }, { "inCombat", OrderStubs.Fighting }, { "paused", false }, { "peaceful", !OrderStubs.Fighting }, { "turnBased", OrderStubs.TurnBased },
                { "units", new JArray(Everyone().Select(u => (object)host.GetMethod("OwnUnit", F).Invoke(null, new object[] { u, whole })).ToArray()) },
                { "pairs", new JArray(new JObject { { "rider", rider.UniqueId }, { "mount", mount.UniqueId }, { "state", "Mounted" }, { "seated", true }, { "riderAt", At(rider) }, { "mountAt", At(mount) } }) } };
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
            own = new JObject { { "peace", new JArray(0, 1, 1, 0) }, { "savedGameSeconds", saved } }; double until = Clock + 120; own["first"] = Own(true); Pass(0.9); own["settled"] = Own(true); Pass(3); own["later"] = Own(true);
            if (Loaded == "real")
            {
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
                // Four turns of the eight: the world's clock has room for no more in a round, and the two casters are among them.
                own["mode"] = new JArray(false, true, true, true); var rows = new JArray(); own["rounds"] = rows; OrderStubs.TurnBased = true; Fight(true); int token = 1;
                for (int round = 1; Timed(until).Length != 0; round++) foreach (string name in new[] { "rider", "main", "second", units.Keys.First(n => n.StartsWith("t-") && !gone.Contains(n)) })
                {
                    if (round > 40) throw new InvalidOperationException("An effect never ended"); if (Timed(until).Length == 0) break;
                    TurnTo(name); rows.Add(new JObject { { "turn", new JObject { { "turnBased", true }, { "round", round }, { "unit", units[name].UniqueId }, { "status", "Acting" }, { "token", ++token }, { "acting", false } } }, { "real", frame / 60.0 }, { "state", Own(false) } });
                }
            }
            own["final"] = Own(true);
        }
    }
}
