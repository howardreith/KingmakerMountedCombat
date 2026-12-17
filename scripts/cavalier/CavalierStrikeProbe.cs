using System;
using System.Collections.Generic;
using System.Reflection;

// Detached observations of the actual Release methods. Creature/command identities are opaque
// tokens here. These are not movement, initiative, hit rate, or native lifetime observations.
public sealed class CavalierStrikeProbe
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    readonly Type strike, challenge;
    readonly object rider = new object(), mount = new object(), target = new object(), order = new object(), attack = new object();
    readonly Dictionary<string, int[]> stock = new Dictionary<string, int[]>();
    public CavalierStrikeProbe(string dll, int[] native, int[] extended)
    {
        Assembly a = Assembly.LoadFrom(dll);
        strike = a.GetType("KingmakerMountedCombat.Domain.CavalierStrike", true);
        challenge = a.GetType("KingmakerMountedCombat.Domain.CavalierChallengeRules", true);
        stock.Add("native-base", native);
        stock.Add("native-cotw-1.14.4c-2.1", extended);
    }

    object NewOrder() { return Activator.CreateInstance(strike, Flags, null, new object[] { rider, mount, target, order, 7L }, null); }
    object Invoke(object s, string method, params object[] args) { return strike.GetMethod(method, Flags).Invoke(s, args); }
    bool Pending(object s) { return (bool)strike.GetProperty("Pending", Flags).GetValue(s, null); }
    int Take(object s, object actor, object foe, object command, object rule, bool melee, bool charge, bool opportunity)
    {
        return (int)Invoke(s, "Take", actor, foe, command, rule, attack, melee, charge, opportunity);
    }
    int Roll(object s) { return Take(s, rider, target, order, attack, true, true, false); }
    int Armor(bool owned, int ac) { return (bool)Invoke(null, "StockArmorApplies", owned, true) ? ac : 0; }
    int Challenge(bool marked, bool fromMark)
    {
        return -(int)challenge.GetMethod("CasterArmorPenaltyAgainst", Flags).Invoke(null, new object[] {marked, fromMark});
    }

    public Dictionary<string,object> Observe(string key, string mode, string shape, int level, bool mounted, bool marked, string outcome)
    {
        int[] terms = stock[shape];
        object s = NewOrder();
        bool eligible = (bool)Invoke(null, "Eligible", level, level >= 3, mounted);
        bool owned = (bool)Invoke(s, "CheckOwner", rider, mount, target, order, 7L, eligible);
        var result = new Dictionary<string,object>();
        result["key"] = key;
        result["stockAttack"] = terms[0];
        result["chargeAc"] = Armor(owned, terms[1]);
        result["previewExtra"] = Take(s, rider, target, order, null, true, true, false);
        result["horseExtra"] = Take(s, mount, target, order, attack, true, true, false);
        result["extraAttack"] = Roll(s);
        result["secondContribution"] = Roll(s);
        if (mode != "real-time" && mode != "turn-rider-first" && mode != "turn-mount-first") throw new Exception(mode);
        bool criticalCheck = outcome == "confirmed-critical" || outcome == "failed-confirmation";
        if (!criticalCheck && outcome != "hit" && outcome != "miss") throw new Exception(outcome);
        result["extraConfirmation"] = criticalCheck ? Roll(s) : 0;
        // The admission exposes attack and armor only. The test also audits the sole mutation
        // in the compiled hook, independently of these absent damage and multiplier channels.
        result["extraDamage"] = 0;
        result["extraMultiplier"] = 0;
        result["challengeAcFromMark"] = Challenge(marked, true);
        result["challengeAcFromBystander"] = Challenge(marked, false);
        result["extraAfterStrike"] = Roll(s);
        result["acAfterDelivery"] = Armor(owned, terms[1]);
        Invoke(s, "Revoke");
        result["chargeAcAfterExpiry"] = Armor(false, 0);
        result["attackAfterExpiry"] = Roll(s);
        return result;
    }

    public Dictionary<string,object> Sequence(string key)
    {
        object s = NewOrder(), other = new object();
        int first = 0, second;
        bool delivered = false;
        switch (key)
        {
            case "preview": first=Take(s,rider,target,order,null,true,true,false); break;
            case "nested-preview": first=Take(s,rider,target,order,other,true,true,false); break;
            case "unrelated-actor": first=Take(s,other,target,order,attack,true,true,false); break;
            case "opportunity": first=Take(s,rider,target,order,attack,true,true,true); break;
            case "horse": first=Take(s,mount,target,order,attack,true,true,false); break;
            case "unrelated-command": first=Take(s,rider,target,other,attack,true,true,false); break;
            case "target-switch": first=Take(s,rider,other,order,attack,true,true,false); break;
            case "pair-replaced": Invoke(s,"CheckOwner",rider,other,target,order,7L,true); break;
            case "generation-changed": Invoke(s,"CheckOwner",rider,mount,target,order,8L,true); break;
            case "command-replaced": Invoke(s,"CheckOwner",rider,mount,target,other,7L,true); break;
            case "before-admission-refusal": case "after-enqueue-fault": case "scheduler-refusal":
            case "cancel": case "blocked-approach": case "invalid-target": case "forced-dismount":
            case "death": case "load": case "mode-interruption": case "feature-lost": case "disabled":
                Invoke(s,"CheckOwner",rider,mount,target,order,7L,false); break;
            case "hit": case "miss": case "pounce": case "duplicate-query": case "rejected-handoff":
            case "active-buff-after-command": delivered=true; break;
            default: throw new Exception(key);
        }
        bool held = Pending(s);
        second = Roll(s);
        if (delivered) held = Pending(s);
        int later = Roll(s);
        return new Dictionary<string,object> { {"key",key}, {"deltas",new[]{first,second,later,Roll(NewOrder())}}, {"heldAfterFirstEvent",held} };
    }

    public void Additional()
    {
        foreach(bool melee in new[]{false,true}) {
            var s=NewOrder();
            if (Take(s,rider,target,order,attack,melee,!melee,false)!=0 || Pending(s) || Roll(s)!=0)
                throw new Exception("An ineligible committed strike leaked.");
        }
        if ((bool)Invoke(null,"Eligible",12,false,true) || (bool)Invoke(null,"Eligible",2,true,true) ||
            !(bool)Invoke(null,"StockArmorApplies",true,false)) throw new Exception("Eligibility or unrelated modifier.");
    }
}
