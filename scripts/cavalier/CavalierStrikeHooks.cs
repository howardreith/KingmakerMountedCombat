using System;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;

public static class CavalierStrikeHooks
{
    const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static Fact feature;
    static Type effects, hooks;
    static int passed;
    static void Check(bool result, string label) { if (!result) throw new InvalidOperationException(label); passed++; }
    static object Blank(Type t) { return FormatterServices.GetUninitializedObject(t); }
    static T Blank<T>() { return (T)Blank(typeof(T)); }
    static void Set(object obj, string name, object value)
    {
        for (var type=obj.GetType(); type!=null; type=type.BaseType)
        {
            var field = type.GetField(name,F) ?? type.GetField("<"+name+">k__BackingField",F);
            if (field!=null) {field.SetValue(obj,value);return;}
        }
        throw new MissingFieldException(obj.GetType().Name,name);
    }
    static UnitEntityData Unit()
    {
        var actor=Blank<UnitEntityData>();
        var descriptor=Blank<UnitDescriptor>();
        Set(actor,"Descriptor",descriptor);
        Set(descriptor,"State",Blank<UnitState>());
        return actor;
    }
    // The unloaded world cannot supply these three reads. No charge effect, fact
    // custody, command, rule modifier, or active/terminal check is intercepted.
    public static bool Learned(ref Fact __result) {__result=feature;return false;}
    public static bool Yes(ref bool __result) {__result=true;return false;}
    static void Trial(Type pair, string operation)
    {
        var rider=Unit(); var mount=Unit(); var target=Unit();
        var cmd=(UnitAttack)Blank(pair);
        var wrapper=Blank<Kingmaker.Utility.TargetWrapper>();
        Set(wrapper,"Unit",target);
        Set(cmd,"Target",wrapper);
        Set(cmd,"Executor",rider);
        bool live=true;
        feature=Blank<Kingmaker.UnitLogic.Feature>();
        var scope=Activator.CreateInstance(effects,F,null,new object[]{cmd,rider,mount,target,7L,feature,(Func<bool>)(()=>live),(Func<Action,bool>)(push=>false)},null);
        var root=Blank<Buff>();
        Set(root,"Owner",rider.Descriptor);
        Set(root,"Active",true);
        effects.GetMethod("Capture",F).Invoke(scope,new object[]{root});
        var ac=Blank<AddStatBonus>();
        Set(ac,"Stat",Kingmaker.EntitySystem.Stats.StatType.AC);
        Set(ac,"Value",-2);
        Func<bool> apply=()=> (bool)hooks.GetMethod("ApplyChargeArmor",F).Invoke(null,new object[]{ac});
        ac.Fact=Blank<Buff>();
        Check(apply(),"foreign fact");
        ac.Fact=root;
        Check(!apply(),"exact AC component");
        Set(ac,"Value",-1);
        Check(apply(),"unrelated modifier");
        Set(ac,"Value",-2);
        var weapon=Blank<ItemEntityWeapon>();
        Set(weapon,"m_Blueprint",Blank<BlueprintItemWeapon>());
        var attack=Blank<RuleAttackWithWeapon>();
        var roll=Blank<RuleAttackRoll>();
        var stats=Blank<RuleCalculateWeaponStats>();
        Set(roll,"WeaponStats",stats);
        Set(stats,"Weapon",weapon);
        Set(attack,"Weapon",weapon);
        Set(attack,"IsCharge",true);
        Set(cmd,"LastAttackRule",attack);
        Set(roll,"RuleAttackWithWeapon",attack);
        var bonus=Blank<RuleCalculateAttackBonus>();
        var inner=Blank<RuleCalculateAttackBonusWithoutTarget>();
        Set(inner,"Weapon",weapon);
        Set(inner,"BonusSources",new System.Collections.Generic.List<BonusSource>());
        Set(bonus,"m_InnerRule",inner);
        foreach(object evt in new object[]{attack,roll,bonus}) {Set(evt,"Initiator",rider); Set(evt,"Target",target);}
        var delivery=effects.GetField("Delivering",F);
        Action run=()=>hooks.GetMethod("CavalierRoll",F).Invoke(null,new object[]{bonus,roll});
        run();
        Check(inner.BonusSources.Count==0,"outside command");
        delivery.SetValue(null,scope);
        try
        {
            switch(operation)
            {
                case "expired": Set(root,"Active",false); break;
                case "foreign": Set(cmd,"LastAttackRule",Blank<RuleAttackWithWeapon>()); break;
                case "other": Set(bonus,"Target",mount); break;
                case "opportunity": Set(attack,"IsAttackOfOpportunity",true); break;
                case "replaced": live=false; break;
                case "ended": Set(cmd,"IsFinished",true); break;
                case "revoked": effects.GetMethod("Revoke",F).Invoke(scope,null); break;
                case "owner": Set(cmd,"Executor",mount); break;
                case "changed-target": Set(wrapper,"Unit",mount); break;
                case "lost": feature=null; break;
                case "ordinary": Set(attack,"IsCharge",false); break;
                case "eligible": break;
                default: throw new Exception(operation);
            }
            run(); run();
            if (operation=="eligible") {
                var result=inner.BonusSources.Single();
                Check(result.Bonus==2 && ReferenceEquals(result.Source,feature),"exact source and one +2");
                Check(!apply(),"handoff leaves exact armor exemption");
            } else Check(inner.BonusSources.Count==0,operation);
        }
        finally {delivery.SetValue(null,null);}
    }
    // New objects reproduce a cold fact without a Capture call. Only the native
    // context links and blueprint identities survive. No association is copied.
    static MechanicsContext Context(UnitEntityData owner, Kingmaker.Blueprints.BlueprintScriptableObject bp,
        MechanicsContext parent, UnitEntityData caster)
    {
        var context = Blank<MechanicsContext>();
        Set(context,"AssociatedBlueprint",bp);
        Set(context,"m_OwnerDescriptor",owner.Descriptor);
        Set(context,"ParentContext",parent);
        object reference = default(UnitReference);
        Set(reference,"m_Unit",caster);
        Set(context,"m_CasterReference",reference);
        return context;
    }

    static Func<T> ReadGraph<T>(object graph) { return () => (T)graph; }
    static void ColdArmor(string change, object graph)
    {
        var rider=Unit();
        var other=Unit();
        Set(rider.Descriptor,"Unit",rider);
        Set(other.Descriptor,"Unit",other);
        feature=Blank<Kingmaker.UnitLogic.Feature>();
        var issuer=Blank<Kingmaker.Blueprints.Classes.BlueprintFeature>();
        Set(feature,"Blueprint",issuer);
        Set(graph,"Charge",change=="unregistered" ? null : issuer);
        var progression=Blank(typeof(UnitDescriptor).GetField("Progression",F).FieldType);
        Set(rider.Descriptor,"Progression",progression);
        var stock=Blank<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>();
        Set(stock,"m_AssetGuid",change=="other buff" ? "other" : "f36da144a379d534cad8e21667079066");
        var origin=Context(change=="foreign parent" ? other : rider,issuer,null,change=="foreign issuer" ? other : rider);
        switch(change) {
            case "live":
                var outstanding=(System.Runtime.CompilerServices.ConditionalWeakTable<MechanicsContext,object>)
                    effects.GetField("issued",F).GetValue(null);
                outstanding.Add(origin,new object());
                break;
            case "legacy": Set(origin,"AssociatedBlueprint",stock); break;
            case "other feature": Set(origin,"AssociatedBlueprint",Blank<Kingmaker.Blueprints.Classes.BlueprintFeature>()); break;
            case "absent": feature=null; break;
            case "nested": Set(origin,"ParentContext",Blank<MechanicsContext>()); break;
            case "on foot": origin=null; break;
        }
        var child=Context(change=="other owner" ? other : rider,stock,origin,change=="other caster" ? other : rider);
        if(change=="wrong context") Set(child,"AssociatedBlueprint",issuer);
        var fresh=Blank<Buff>();
        Set(fresh,"Blueprint",stock);
        Set(fresh,"Owner",change=="wrong descriptor" ? other.Descriptor : rider.Descriptor);
        Set(fresh,"m_Context",child);
        var component=Blank<AddStatBonus>();
        component.Fact=fresh;
        Set(component,"Stat",Kingmaker.EntitySystem.Stats.StatType.AC);
        Set(component,"Value",-2);
        Func<bool> apply=()=> (bool)hooks.GetMethod("ApplyChargeArmor",F).Invoke(null,new object[]{component});
        if(change!="restored") { Check(apply(),"cold guard "+change); return; }
        // Fail closed until the exact descriptor and feature are available. These
        // calls exercise the prefix only. They do not schedule another OnTurnOn.
        var observer=effects.GetField("Inspecting",F);
        var sample=Activator.CreateInstance(observer.FieldType,true);
        observer.SetValue(null,sample);
        Set(rider.Descriptor,"Unit",null);
        Check(apply(),"unattached owner");
        Set(rider.Descriptor,"Unit",rider);
        Set(rider.Descriptor,"Progression",null);
        Check(apply(),"progression unavailable");
        Set(rider.Descriptor,"Progression",progression);
        var learned=feature;
        feature=null;
        Check(apply(),"feature unavailable on first activation");
        feature=learned;
        Set(component,"Descriptor",Enum.ToObject(typeof(AddStatBonus).GetField("Descriptor",F).FieldType,25));
        Check(apply(),"contextual AC survives");
        Set(component,"Descriptor",Enum.ToObject(typeof(AddStatBonus).GetField("Descriptor",F).FieldType,0));
        Check(!apply(),"rehydrated stock armor suppressed");
        Check(!apply(),"same buff reactivates");
        Check((string)sample.GetType().GetField("Guard",F).GetValue(sample)=="rider" &&
            (bool)sample.GetType().GetField("Applies",F).GetValue(sample) &&
            ReferenceEquals(sample.GetType().GetField("Root",F).GetValue(sample),fresh),"later success cannot replace first stock activation");
        observer.SetValue(null,null);
        var duplicate=Blank<Buff>();
        Set(duplicate,"Owner",rider.Descriptor);
        Set(duplicate,"Blueprint",stock);
        Set(duplicate,"m_Context",Context(rider,stock,origin,rider));
        component.Fact=duplicate;
        Check(apply(),"cannot borrow a used parent");
        component.Fact=fresh;
        Set(fresh,"Owner",other.Descriptor);
        Check(apply(),"binding remains owner-specific");
        Check(effects.GetField("Delivering",F).GetValue(null)==null,"no restored attack");
    }
    public static void Run(string dll)
    {
        var kmc=Assembly.LoadFrom(dll);
        var traceType=kmc.GetType("KingmakerMountedCombat.Diagnostics.NativeActorAllocationTrace",true);
        var trace=Activator.CreateInstance(traceType,F,null,new object[]{null,null,null,true},null);
        var snapshot=traceType.GetMethod("CaptureRetained",F);
        var recordType=kmc.GetType("KingmakerMountedCombat.Integration.MountedMovementStateAdapter+Allocation",true);
        var allocation=Activator.CreateInstance(recordType,true);
        Check(snapshot.Invoke(trace,new object[]{null})==null,"absent allocation stays absent");
        foreach(var vector in new[]{new UnityEngine.Vector3(),new UnityEngine.Vector3(1.25f,-2.5f,3.75f)}) {
            Set(allocation,"StepTickStart",vector);
            Set(allocation,"StepTickPending",true);
            Set(allocation,"StepTickReserved",1.75f);
            Set(allocation,"Controller",new object());
            var observed=(Newtonsoft.Json.Linq.JObject)snapshot.Invoke(trace,new[]{allocation});
            var origin=(Newtonsoft.Json.Linq.JArray)observed["StepTickStart"];
            Check(origin.Count==3 && (float)origin[0]==vector.x && (float)origin[1]==vector.y && (float)origin[2]==vector.z,"retained position xyz");
            Check((bool)observed["StepTickPending"] && (float)observed["StepTickReserved"]==1.75f &&
                observed["Controller"].Type==Newtonsoft.Json.Linq.JTokenType.Integer &&
                observed["Movement"].Type==Newtonsoft.Json.Linq.JTokenType.Object &&
                observed.Count==recordType.GetFields(F).Length,"preserve all retained allocation fields");
        }
        effects=kmc.GetType("KingmakerMountedCombat.Integration.CavalierChargeEffects",true);
        hooks=kmc.GetType("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods",true);
        var pair=kmc.GetType("KingmakerMountedCombat.Integration.MountedPairAttackCommand",true);
        var harmony=Harmony12.HarmonyInstance.Create("kmc.test.cavalier.strike");
        Func<string,Harmony12.HarmonyMethod> stub=n=>new Harmony12.HarmonyMethod(typeof(CavalierStrikeHooks).GetMethod(n,F));
        try {
            foreach(string hook in new[]{"MountedCombatDefenseTranspiler","CavalierRollTranspiler"})harmony.Patch(typeof(RuleAttackRoll).Module.ResolveMethod(0x06007173),null,null,new Harmony12.HarmonyMethod(hooks.GetMethod(hook,F)));
            harmony.Patch(typeof(AddStatBonus).Module.ResolveMethod(0x0600254E),new Harmony12.HarmonyMethod(hooks.GetMethod("ApplyChargeArmor",F)),null,null);
            harmony.Patch(effects.GetMethod("Source",F),stub("Learned"),null,null);
            harmony.Patch(typeof(UnitState).GetMethod("get_IsConscious",F),stub("Yes"),null,null);
            harmony.Patch(typeof(BlueprintItemWeapon).GetMethod("get_IsMelee",F),stub("Yes"),null,null);
            var graph=Blank(kmc.GetType("KingmakerMountedCombat.Integration.CavalierClassGraph",true));
            var service=kmc.GetType("KingmakerMountedCombat.Integration.CavalierChallengeService",true);
            var reader=service.GetField("readGraph",F);
            var enabled=service.GetProperty("Enabled",F);
            var prior=reader.GetValue(null);
            var priorEnabled=enabled.GetValue(null,null);
            try {
                reader.SetValue(null,typeof(CavalierStrikeHooks).GetMethod("ReadGraph",F).MakeGenericMethod(graph.GetType()).Invoke(null,new[]{graph}));
                enabled.SetValue(null,true,null);
                foreach(string change in new[]{"legacy","on foot","absent","unregistered","other feature","other buff","nested",
                    "foreign parent","foreign issuer","wrong context","other owner","other caster","wrong descriptor","restored","live"}) ColdArmor(change,graph);
            } finally {
                enabled.SetValue(null,priorEnabled,null);
                reader.SetValue(null,prior);
            }
            foreach(string key in new[]{"eligible","expired","foreign","other","opportunity","replaced","ended","revoked","owner","changed-target","lost","ordinary"}) Trial(pair,key);
        } finally {harmony.UnpatchAll("kmc.test.cavalier.strike");}
        Console.WriteLine("PASS "+passed+" detached charge effect and identity checks, including real patch construction.");
    }
}
