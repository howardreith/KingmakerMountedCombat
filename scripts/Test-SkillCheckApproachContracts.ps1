[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release',[string]$ProductDll)
# Mudleaf mission: a mounted rider's click on a reachable Mudleaf never brought the pair to it.
#
# Four kinds of evidence, none of which launches anything. Each check's label names its kind:
#   ASSET             the installed Narlmarches scene (level342/sharedassets342.assets) and the Candlemere scene (level348/
#                     sharedassets348.assets), Unity 2018.4, serialized format 17, no type trees, are READ in place with a
#                     minimal reader (the Candlemere contract's): which component the Mudleaf is, what it checks, what its
#                     action lists hold; which components the bridge passages and "Wade through" are. Nothing is copied.
#   NATIVE-IL         the installed Assembly-CSharp is READ: how a map-object click chooses the actor and issues the order,
#                     the order's approach radius, and that the check rolls once inside the order's one native action.
#   PRODUCT-IL        the compiled product is READ for the live classifier's wiring to the native members the ASSET checks read.
#   PRODUCT-EXECUTED  the compiled product's classifier, action scan and carried-kind decisions are RUN on the facts the ASSET
#                     checks decoded, so a broken live decision fails here and not only in the component tests.
# -ProductDll reads another build (0.2.21 must FAIL the PRODUCT groups). Every check runs; the script exits 1 if any failed.
# This is not native gameplay evidence.
$ErrorActionPreference='Stop'
$kmcRepo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$kmcLab=[IO.Path]::GetFullPath((Join-Path $kmcRepo '../..'))
$kmcLayout=(Get-Content -Raw (Join-Path $kmcLab 'environment-intake.json')|ConvertFrom-Json).requestedLayout
$kmcManaged=Join-Path $kmcLayout.kingmakerInstallDir 'Kingmaker_Data/Managed'
$kmcDataDir=Join-Path $kmcLayout.kingmakerInstallDir 'Kingmaker_Data'
$kmcDll=if($ProductDll){[IO.Path]::GetFullPath($ProductDll)}else{Join-Path $kmcRepo "bin/$Configuration/KingmakerMountedCombat.dll"}
if(-not(Test-Path -LiteralPath $kmcDll -PathType Leaf)){Write-Output "The product build is missing: $kmcDll";exit 1}
Add-Type -TypeDefinition @'
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Text.RegularExpressions;

// A minimal, read-only reader of Unity 2018.4 serialized files (format 17, no type trees); the Candlemere contract's reader.
public sealed class KmcSkillUnityFile
{
    public readonly string Name; public readonly byte[] B; public readonly List<string> Externals=new List<string>();
    public readonly Dictionary<long,int[]> Objects=new Dictionary<long,int[]>(); private readonly List<int> types=new List<int>();
    public int O;
    private static readonly Dictionary<string,KmcSkillUnityFile> loaded=new Dictionary<string,KmcSkillUnityFile>(StringComparer.OrdinalIgnoreCase);
    public static string DataDir;
    public static KmcSkillUnityFile Load(string name)
    {
        KmcSkillUnityFile file;
        if(!loaded.TryGetValue(name,out file)) { file=new KmcSkillUnityFile(name); loaded[name]=file; }
        return file;
    }
    private KmcSkillUnityFile(string name)
    {
        Name=name; B=File.ReadAllBytes(Path.Combine(DataDir,name));
        var version=BigEndian(8); var dataOffset=BigEndian(12);
        if(version!=17) throw new InvalidDataException(name+" is serialized format "+version+", not 17");
        O=20; CString(); I32(); if(U8()!=0) throw new InvalidDataException(name+" has type trees");
        var typeCount=I32();
        for(var i=0;i<typeCount;i++){ var cid=I32(); U8(); O+=2; if(cid==114||cid<0) O+=16; O+=16; types.Add(cid); }
        var objectCount=I32();
        for(var i=0;i<objectCount;i++){ Align(); var pid=I64(); var start=(int)U32(); var size=(int)U32(); var t=I32(); Objects[pid]=new[]{start+dataOffset,size,types[t]}; }
        var scripts=I32(); for(var i=0;i<scripts;i++){ I32(); Align(); I64(); }
        var externals=I32(); for(var i=0;i<externals;i++){ CString(); O+=16; I32(); Externals.Add(CString()); }
    }
    private int BigEndian(int at){ return (B[at]<<24)|(B[at+1]<<16)|(B[at+2]<<8)|B[at+3]; }
    public void Align(){ O=(O+3)&~3; }
    public int U8(){ return B[O++]; }
    public int I32(){ var v=BitConverter.ToInt32(B,O); O+=4; return v; }
    public uint U32(){ var v=BitConverter.ToUInt32(B,O); O+=4; return v; }
    public long I64(){ var v=BitConverter.ToInt64(B,O); O+=8; return v; }
    public float F32(){ var v=BitConverter.ToSingle(B,O); O+=4; return v; }
    public bool Bool(){ var v=U8()!=0; Align(); return v; }
    public string CString(){ var e=Array.IndexOf(B,(byte)0,O); var s=Encoding.UTF8.GetString(B,O,e-O); O=e+1; return s; }
    public string AString(){ var n=I32(); var s=Encoding.UTF8.GetString(B,O,n); O+=n; Align(); return s; }
    public long[] PPtr(){ return new long[]{ I32(), I64() }; }
    public KmcSkillUnityFile Resolve(long fileId){ return fileId==0?this:Load(Path.GetFileName(Externals[(int)fileId-1])); }
    public int End(long pid){ return Objects[pid][0]+Objects[pid][1]; }
    public string Behaviour(long pid, out string name)
    {
        O=Objects[pid][0]; PPtr(); Bool(); var script=PPtr(); name=AString();
        var at=O; var file=Resolve(script[0]); var className=file.ScriptName(script[1]); O=at; return className;
    }
    private string ScriptName(long pid)
    {
        var at=O; O=Objects[pid][0]; AString(); I32(); O+=16; var cls=AString(); var ns=AString(); O=at;
        return ns.Length==0?cls:ns+"."+cls;
    }
    public long GameObject(long pid){ var at=O; O=Objects[pid][0]; var go=PPtr(); O=at; return go[1]; }
    public string GameObjectName(long goPid)
    {
        var at=O; O=Objects[goPid][0]; var n=I32(); for(var i=0;i<n;i++) PPtr(); U32(); var s=AString(); O=at; return s;
    }
}

// One authored interaction component, decoded to its exact end.
public sealed class KmcAuthoredInteraction
{
    public string GameObject, Class; public int Type; public float Radius; public string Dialog; public bool Trap;
    // InteractionSkillCheck only.
    public int Skill, Dc; public string DisplayName, DisplayKey; public string TeleportOnSuccess, TeleportOnFail;
    public KmcAuthoredAction Passed, Failed;
}

// An authored action (or the action list root): its class and the actions of its nested lists (Conditional's branches).
public sealed class KmcAuthoredAction
{
    public string Class; public readonly List<KmcAuthoredAction> Nested=new List<KmcAuthoredAction>();
    public string Flat(){ return Class.Substring(Class.LastIndexOf('.')+1)+(Nested.Count==0?"":"{"+string.Join(",",Nested.Select(n=>n.Flat()).ToArray())+"}"); }
}

public static class KmcSkillCheckProbe
{
    private static int passes, failures;
    private static MethodInfo read;
    private const string SkillCheck="Kingmaker.View.MapObjects.InteractionSkillCheck";

    private static void Check(string label, Func<bool> body)
    {
        string detail=null; var ok=false;
        try { ok=body(); }
        catch(Exception error) { var inner=error; while(inner is TargetInvocationException && inner.InnerException!=null) inner=inner.InnerException; detail=inner.GetType().Name+": "+inner.Message; }
        if(ok){ passes++; Console.WriteLine("PASS "+label); }
        else { failures++; Console.WriteLine("FAIL "+label+(detail!=null?" ["+detail+"]":"")); }
    }

    private sealed class Ins { public OpCode Op; public object Operand; public MethodBase Call; public FieldInfo Field; public Type TypeOperand; }
    private static List<Ins> Body(MethodBase method)
    {
        if(method==null) throw new InvalidOperationException("the method does not exist in this build");
        var found=new List<Ins>();
        foreach(var raw in (IEnumerable)read.Invoke(null,new object[]{method,null}))
        {
            var ins=new Ins(); ins.Op=(OpCode)raw.GetType().GetField("opcode").GetValue(raw); ins.Operand=raw.GetType().GetField("operand").GetValue(raw);
            ins.Call=ins.Operand as MethodBase; ins.Field=ins.Operand as FieldInfo; ins.TypeOperand=ins.Operand as Type; found.Add(ins);
        }
        return found;
    }
    private static List<int> Calls(List<Ins> body, string type, string name)
    {
        var found=new List<int>();
        for(var i=0;i<body.Count;i++) if(body[i].Call!=null && body[i].Call.Name==name && (type==null || body[i].Call.DeclaringType.Name==type)) found.Add(i);
        return found;
    }
    private static MethodBase Method(Type type, string name)
    {
        var all=type.GetMember(name,MemberTypes.Method|MemberTypes.Constructor,BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
        if(all.Length!=1) throw new InvalidOperationException(type.Name+"."+name+" has "+all.Length+" overloads, expected one");
        return (MethodBase)all[0];
    }

    // Every interaction component of one scene, by game-object name.
    private static List<KmcAuthoredInteraction> Interactions(string level, Assembly native)
    {
        var scene=KmcSkillUnityFile.Load(level);
        var baseType=native.GetType("Kingmaker.View.MapObjects.InteractionComponent",true);
        var found=new List<KmcAuthoredInteraction>();
        foreach(var pair in scene.Objects)
        {
            if(pair.Value[2]!=114) continue;
            string ignored, cls;
            try { cls=scene.Behaviour(pair.Key,out ignored); } catch(Exception) { continue; }
            var t=native.GetType(cls,false);
            if(t==null || !baseType.IsAssignableFrom(t)) continue;
            var a=new KmcAuthoredInteraction { Class=cls, GameObject=scene.GameObjectName(scene.GameObject(pair.Key)) };
            scene.Behaviour(pair.Key,out ignored);
            if(scene.I32()!=0) throw new InvalidDataException(a.GameObject+": after-interaction callbacks are not decoded");
            scene.I32(); scene.Bool(); scene.Bool(); a.Radius=scene.F32(); scene.Bool(); scene.Bool(); a.Type=scene.I32(); scene.F32(); scene.I32();
            a.Dialog=scene.AString(); scene.AString(); scene.AString(); scene.AString(); a.Trap=scene.PPtr()[1]!=0;
            if(cls==SkillCheck)
            {
                a.Skill=scene.I32(); a.Dc=scene.I32(); scene.Bool(); scene.I32();
                var display=scene.PPtr(); scene.PPtr(); scene.PPtr(); scene.PPtr();
                scene.Bool(); scene.Bool(); scene.Bool(); scene.Bool();
                scene.PPtr(); scene.PPtr(); scene.PPtr(); scene.PPtr();
                var passed=scene.PPtr(); a.TeleportOnSuccess=scene.AString(); a.TeleportOnFail=scene.AString(); scene.PPtr(); var failed=scene.PPtr(); scene.Bool();
                scene.I32(); scene.F32(); scene.Bool(); scene.I32();
                if(scene.O!=scene.End(pair.Key)) throw new InvalidDataException(a.GameObject+": the skill check did not decode to its exact end");
                if(display[1]!=0) { var f=scene.Resolve(display[0]); string n; f.Behaviour(display[1],out n); a.DisplayName=n; a.DisplayKey=f.AString(); }
                a.Passed=Holder(scene,passed); a.Failed=Holder(scene,failed);
            }
            found.Add(a);
        }
        return found;
    }

    private static KmcAuthoredAction Holder(KmcSkillUnityFile scene, long[] holder)
    {
        var root=new KmcAuthoredAction { Class="<list>" };
        if(holder[1]==0) return root;
        var file=scene.Resolve(holder[0]); string name; file.Behaviour(holder[1],out name); file.AString();
        foreach(var p in PPtrs(file)) root.Nested.Add(DecodeAction(file,p,0));
        return root;
    }

    private static List<long[]> PPtrs(KmcSkillUnityFile file){ var list=new List<long[]>(); for(var n=file.I32();n>0;n--) list.Add(file.PPtr()); return list; }

    // The action's class; a Conditional's IfTrue and IfFalse are decoded (the only nested lists in these trees).
    private static KmcAuthoredAction DecodeAction(KmcSkillUnityFile file, long[] pptr, int depth)
    {
        var owner=file.Resolve(pptr[0]); string ignored; var at=owner.O;
        var action=new KmcAuthoredAction { Class=owner.Behaviour(pptr[1],out ignored) };
        if(action.Class=="Kingmaker.Designers.EventConditionActionSystem.Actions.Conditional" && depth<8)
        {
            owner.AString(); owner.I32(); PPtrs(owner);
            var ifTrue=PPtrs(owner); var ifFalse=PPtrs(owner);
            foreach(var p in ifTrue.Concat(ifFalse)) action.Nested.Add(DecodeAction(owner,p,depth+1));
        }
        owner.O=at;
        return action;
    }

    public static int Run(string managed, string dataDir, string productPath)
    {
        AppDomain.CurrentDomain.AssemblyResolve+=(s,a)=>{
            var leaf=new AssemblyName(a.Name).Name+".dll";
            foreach(var folder in new[]{managed,Path.Combine(managed,"UnityModManager")}){ var p=Path.Combine(folder,leaf); if(File.Exists(p)) return Assembly.LoadFrom(p); }
            return null;
        };
        KmcSkillUnityFile.DataDir=dataDir;
        var native=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
        var product=Assembly.LoadFrom(productPath);
        Console.WriteLine("INFO product "+productPath+" MVID "+product.ManifestModule.ModuleVersionId);
        var modern=Assembly.LoadFrom(Path.Combine(managed,"UnityModManager/0Harmony.dll"));
        foreach(var method in modern.GetType("HarmonyLib.PatchProcessor",true).GetMethods(BindingFlags.Public|BindingFlags.Static))
            if(method.Name=="GetOriginalInstructions" && method.GetParameters().Length==2 && !method.GetParameters()[1].ParameterType.IsByRef) read=method;

        // ---- ASSET ----
        List<KmcAuthoredInteraction> narlmarches=null, candlemere=null;
        Check("ASSET the Narlmarches scene (level342) and the Candlemere scene (level348) decode: every InteractionSkillCheck to its exact end",
            ()=>{ narlmarches=Interactions("level342",native); candlemere=Interactions("level348",native); return narlmarches.Count>0 && candlemere.Count>0; });
        Func<KmcAuthoredInteraction,bool> isMudleaf=a=>a.Class==SkillCheck && a.GameObject.StartsWith("Herbs3_",StringComparison.Ordinal);
        Check("ASSET the Mudleaf is the six Herbs3_* map objects: each an exact InteractionSkillCheck of type Approach within 2 m, Lore (Nature) against DC 25, display name BigNarlmarches_Mageshroom (enGB key 0040bde5-bc3c-4a2f-8d79-57eec060758c, \"Mudleaf\"), no component teleport, dialog or trap",
            ()=>{
                var herbs=narlmarches.Where(isMudleaf).ToList();
                var json=File.ReadAllText(Path.Combine(dataDir,"StreamingAssets/Localization/enGB.json"));
                var localized=Regex.IsMatch(json,"\"Key\":\\s*\"0040bde5-bc3c-4a2f-8d79-57eec060758c\",\\s*\"Value\":\\s*\"Mudleaf\"");
                foreach(var h in herbs) Console.WriteLine("INFO "+h.GameObject+": type="+h.Type+" radius="+h.Radius+" skill="+h.Skill+" DC="+h.Dc+" display="+h.DisplayName+" key="+h.DisplayKey);
                return localized && herbs.Count==6 && herbs.All(h=>h.Type==1 && h.Radius==2f && h.Skill==35 && h.Dc==25 && h.DisplayName=="BigNarlmarches_Mageshroom" &&
                    h.DisplayKey=="0040bde5-bc3c-4a2f-8d79-57eec060758c" && h.TeleportOnSuccess.Length==0 && h.TeleportOnFail.Length==0 && h.Dialog.Length==0 && !h.Trap);
            });
        Check("ASSET each Mudleaf passes with {ItemGive, SpawnFx, HideMapObject} and fails with {SpawnFx, HideMapObject, DealDamage}: a reward or damage and the plant is spent, nothing moves the party",
            ()=>{
                var herbs=narlmarches.Where(isMudleaf).ToList();
                Console.WriteLine("INFO Mudleaf actions: passed="+herbs[0].Passed.Flat()+" failed="+herbs[0].Failed.Flat());
                return herbs.All(h=>h.Passed.Flat()=="<list>{ItemGive,SpawnFx,HideMapObject}" && h.Failed.Flat()=="<list>{SpawnFx,HideMapObject,DealDamage}");
            });
        Check("ASSET the Narlmarches bridge passages (Bush_Bridge*, NewBridge*) are approach InteractionSkillChecks with a component teleport, and Candlemere's FindWay (\"Wade through\") is an approach InteractionSkillCheck without one whose passed actions choose a TeleportParty",
            ()=>{
                var bridges=narlmarches.Where(a=>a.Class==SkillCheck && (a.GameObject.StartsWith("Bush_Bridge",StringComparison.Ordinal) || a.GameObject.StartsWith("NewBridge",StringComparison.Ordinal))).ToList();
                var wade=candlemere.Single(a=>a.Class==SkillCheck && a.GameObject=="FindWay");
                Console.WriteLine("INFO bridges="+bridges.Count+"; FindWay passed="+wade.Passed.Flat());
                return bridges.Count==6 && bridges.All(b=>b.Type==1 && b.TeleportOnSuccess.Length>0) && wade.Type==1 && wade.TeleportOnSuccess.Length==0 &&
                    wade.TeleportOnFail.Length==0 && wade.Passed.Flat().Contains("Conditional{TeleportParty,TeleportParty}");
            });

        // ---- NATIVE-IL ----
        var handler=native.GetType("Kingmaker.Controllers.Clicks.Handlers.ClickMapObjectHandler",true);
        var skillType=native.GetType(SkillCheck,true);
        var interactType=native.GetType("Kingmaker.UnitLogic.Commands.UnitInteractWithObject",true);
        Check("NATIVE-IL ClickMapObjectHandler.TryInteract asks the component's SelectUnit for one actor, then issues one player-created UnitInteractWithObject through that actor's UnitCommands.Run (an Approach component) or interacts at once (a Direct one)",
            ()=>{
                var body=Body(Method(handler,"TryInteract"));
                var select=Calls(body,"InteractionComponent","SelectUnit"); var run=Calls(body,"UnitCommands","Run"); var interact=Calls(body,"InteractionComponent","Interact");
                var created=-1; for(var i=0;i<body.Count;i++) if(body[i].Op==OpCodes.Newobj && body[i].Call!=null && body[i].Call.DeclaringType==interactType) created=i;
                var player=body.Count(i=>i.Op==OpCodes.Stfld && i.Field!=null && i.Field.Name=="CreatedByPlayer");
                Console.WriteLine("INFO TryInteract: SelectUnit="+string.Join("/",select.Select(x=>x.ToString()).ToArray())+" new UnitInteractWithObject="+created+" Run="+string.Join("/",run.Select(x=>x.ToString()).ToArray())+
                    " Interact="+interact.Count+" CreatedByPlayer stores="+player);
                return select.Count==1 && run.Count==1 && interact.Count==1 && created>select[0] && run[0]>created && player==1;
            });
        Check("NATIVE-IL InteractionSkillCheck.SelectUnit chooses by the check's skill among units that CanAct and CanMove, skipping pets when more than one is selected (another party member may be the actor)",
            ()=>{
                var body=Body(Method(skillType,"SelectUnit"));
                return Calls(body,null,"get_CanAct").Count==1 && Calls(body,null,"get_CanMove").Count==1 && Calls(body,null,"get_IsPet").Count==1 && Calls(body,null,"GetStat").Count==1;
            });
        Check("NATIVE-IL the UnitInteractWithObject constructor takes its approach radius from the component's ProximityRadius and needs line of sight; its OnAction interacts once and InteractionSkillCheck.OnInteract rolls once (GameHelper.CheckSkillResult) and teleports only through its component teleports",
            ()=>{
                var ctor=Body(interactType.GetConstructors().Single());
                var proximity=ctor.Any(i=>i.Field!=null && i.Field.Name=="ProximityRadius");
                var action=Body(Method(interactType,"OnAction"));
                var onInteract=Body(Method(skillType,"OnInteract"));
                return proximity && Calls(ctor,"UnitCommand","set_ApproachRadius").Count==2 && Calls(ctor,"UnitCommand","set_NeedLoS").Count==1 &&
                    Calls(action,"InteractionComponent","Interact").Count==1 && Calls(onInteract,"GameHelper","CheckSkillResult").Count==1 &&
                    Calls(onInteract,"Game","Teleport").Count==1 && Calls(onInteract,"InteractionSkillCheck","get_TeleportOnSuccess").Count>=1;
            });

        // ---- PRODUCT ----
        var factsType=product.GetType("KingmakerMountedCombat.Domain.MountedCarriedInteractionFacts",false);
        var kindType=product.GetType("KingmakerMountedCombat.Domain.MountedInteractionComponentKind",false);
        var classifier=product.GetType("KingmakerMountedCombat.Domain.MountedCarriedInteractionClassifier",false);
        var scan=product.GetType("KingmakerMountedCombat.Domain.MountedScriptedActionScan",false);
        var policy=product.GetType("KingmakerMountedCombat.Domain.MountedCarriedApproachPolicy",true);
        Func<KmcAuthoredAction,bool> scripted=root=>{
            if(scan==null) throw new InvalidOperationException("the product has no action scan");
            Func<object,IEnumerable<object>> kids=n=>((KmcAuthoredAction)n).Nested.Cast<object>();
            Func<object,string> name=n=>((KmcAuthoredAction)n).Class;
            var args=new object[]{ root.Nested.Cast<object>(), kids, name, null };
            return (bool)scan.GetMethod("ContainsScripted").Invoke(null,args);
        };
        Func<KmcAuthoredInteraction,string> classify=a=>{
            if(factsType==null || classifier==null || kindType==null) throw new InvalidOperationException("the product has no fact classifier");
            var facts=Activator.CreateInstance(factsType);
            Action<string,object> set=(f,v)=>factsType.GetField(f).SetValue(facts,v);
            var exact=a.Class=="Kingmaker.View.MapObjects.InteractionSkillCheck"?"ExactSkillCheck":a.Class=="Kingmaker.View.MapObjects.LootComponent"?"ExactLoot":
                a.Class=="Kingmaker.View.MapObjects.StandardChest"?"ExactChest":a.Class=="Kingmaker.View.MapObjects.StandardDoor"?"Door":"Other";
            set("ExactInteractWithObject",true); set("Component",Enum.Parse(kindType,exact)); set("ApproachType",a.Type==1);
            set("Dialog",a.Dialog.Length>0); set("Trap",a.Trap);
            if(exact=="ExactSkillCheck")
            {
                set("ComponentTeleport",a.TeleportOnSuccess.Length>0 || a.TeleportOnFail.Length>0);
                set("ScriptedAction",scripted(a.Passed) || scripted(a.Failed));
            }
            var cls=classifier.GetMethod("Classify").Invoke(null,new[]{facts});
            var kind=policy.GetMethod("Classify").Invoke(null,new object[]{false,cls});
            return cls+"/"+kind;
        };
        Check("PRODUCT-EXECUTED the compiled classifier carries each authored Mudleaf as an ordinary skill check (SkillCheck/SkillCheckInteraction) from the facts the scene holds",
            ()=>{ var r=narlmarches.Where(isMudleaf).Select(classify).ToList(); Console.WriteLine("INFO Mudleaf: "+string.Join(",",r.Distinct().ToArray())); return r.Count==6 && r.All(x=>x=="SkillCheck/SkillCheckInteraction"); });
        Check("PRODUCT-EXECUTED the compiled classifier leaves every authored passage native: the six bridges (component teleport) and Candlemere's FindWay (a nested TeleportParty) are Other/None",
            ()=>{
                var bridges=narlmarches.Where(a=>a.Class==SkillCheck && !isMudleaf(a)).Select(classify).ToList();
                var wade=classify(candlemere.Single(a=>a.Class==SkillCheck && a.GameObject=="FindWay"));
                Console.WriteLine("INFO bridges: "+string.Join(",",bridges.Distinct().ToArray())+"; FindWay: "+wade);
                return bridges.Count==6 && bridges.All(x=>x=="Other/None") && wade=="Other/None";
            });
        Check("PRODUCT-EXECUTED the scene's other interactions keep their 0.2.21 classes: approach loot components Container/ContainerInteraction, the gate Door/None, barks and dialogs Other/None",
            ()=>{
                var loot=narlmarches.Where(a=>a.Class=="Kingmaker.View.MapObjects.LootComponent" && a.Type==1).Select(classify).Distinct().ToList();
                var door=narlmarches.Where(a=>a.Class=="Kingmaker.View.MapObjects.StandardDoor").Select(classify).Distinct().ToList();
                var others=narlmarches.Where(a=>a.Class=="Kingmaker.View.MapObjects.ShowBark" || a.Class=="Kingmaker.View.MapObjects.ShowDialog").Select(classify).Distinct().ToList();
                Console.WriteLine("INFO loot="+string.Join(",",loot.ToArray())+" door="+string.Join(",",door.ToArray())+" others="+string.Join(",",others.ToArray()));
                return loot.SequenceEqual(new[]{"Container/ContainerInteraction"}) && door.SequenceEqual(new[]{"Door/None"}) && others.SequenceEqual(new[]{"Other/None"});
            });
        Check("PRODUCT-EXECUTED one eligibility decision lets a new real-time chest or ordinary skill-check order replace the pair's own earlier player travel, and nothing else",
            ()=>{
                var commandKind=product.GetType("KingmakerMountedCombat.Domain.MountedCarriedCommandKind",true);
                var replaces=policy.GetMethod("ReplacesOwnPlayerTravel"); var newOrder=policy.GetMethod("NewOrderReplacesOwnTravel");
                if(replaces==null) return false;
                var yes=new List<string>();
                foreach(var k in Enum.GetValues(commandKind)) if((bool)replaces.Invoke(null,new[]{k})) yes.Add(k.ToString());
                var skill=Enum.Parse(commandKind,"SkillCheckInteraction");
                return string.Join(",",yes.ToArray())=="ContainerInteraction,SkillCheckInteraction" &&
                    (bool)newOrder.Invoke(null,new object[]{skill,true,false,true,true,false,true}) && !(bool)newOrder.Invoke(null,new object[]{skill,false,false,true,true,false,true});
            });
        Check("PRODUCT-IL the live classifier is the compiled decision: ClassifyCarriedInteraction reads MountedCarriedInteractionFactReader.Read and returns MountedCarriedInteractionClassifier.Classify; the travel capture uses ReplacesOwnPlayerTravel; the reader reads the skill check's teleports, dialog, trap and both action lists",
            ()=>{
                var controller=product.GetType("KingmakerMountedCombat.Integration.MountedCombatController",true);
                var reader=product.GetType("KingmakerMountedCombat.Integration.MountedCarriedInteractionFactReader",false);
                if(reader==null) return false;
                var live=Body(Method(controller,"ClassifyCarriedInteraction"));
                var capture=Body(Method(controller,"ObserveContainerOrderRun"));
                var read=Body(Method(reader,"Read"));
                var scanBody=Body(Method(reader,"Scan"));
                return Calls(live,"MountedCarriedInteractionFactReader","Read").Count==1 && Calls(live,"MountedCarriedInteractionClassifier","Classify").Count==1 &&
                    Calls(capture,"MountedCarriedApproachPolicy","ReplacesOwnPlayerTravel").Count==1 &&
                    read.Any(i=>i.Op==OpCodes.Castclass && i.TypeOperand==skillType) &&
                    scanBody.Any(i=>i.Field!=null && i.Field.Name=="CheckPassedActions") && scanBody.Any(i=>i.Field!=null && i.Field.Name=="CheckFailedActions");
            });

        Console.WriteLine("SKILL CHECK APPROACH CONTRACT PASS="+passes+" FAIL="+failures+"; installed-asset, installed-assembly and compiled-product contracts, not native gameplay evidence");
        return failures==0?0:1;
    }
}
'@
try { $kmcCode=[KmcSkillCheckProbe]::Run($kmcManaged,$kmcDataDir,$kmcDll) }
catch { Write-Output $_.Exception.ToString(); exit 1 }
exit $kmcCode
