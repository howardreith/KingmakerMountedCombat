[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release',[string]$ProductDll)
# Mudleaf mission: a mounted rider's click on a reachable Mudleaf never brought the pair to it.
#
# Four kinds of evidence, none of which launches anything. Each check's label names its kind:
#   ASSET             the installed Narlmarches scene (level342/sharedassets342.assets) and the Candlemere scene (level348/
#                     sharedassets348.assets), Unity 2018.4, serialized format 17, no type trees, are READ in place with a
#                     minimal reader (the Candlemere contract's), also level251 (kingdom table) and sharedassets1.assets
#                     (two merchant blueprints and the management scenes): which component the Mudleaf is, what it checks, what its
#                     action lists hold; which components the bridge passages and "Wade through" are. Nothing is copied.
#   NATIVE-IL         the installed Assembly-CSharp is READ: how a map-object click chooses the actor and issues the order,
#                     the order's approach radius, and that the check rolls once inside the order's one native action.
#   PRODUCT-IL        the compiled product is READ for the live classifier's wiring to the native members the ASSET checks read.
#   PRODUCT-EXECUTED  the compiled product's own fact reader, classifier and carried-kind decisions are RUN on the engine's own
#                     objects (uninitialized native components, blueprint references, action holders, lists and actions) built
#                     from what the ASSET checks decoded; only the reader's trigger lookup (engine GetComponent) is passed in
#                     empty. A broken reader (component kind, wrapper walk, references) or classifier fails here.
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
    public bool KingdomMarker;
    public readonly List<string> Siblings=new List<string>();
    public string GameObject, Class; public int Type; public float Radius; public string Dialog; public bool Trap;
    // InteractionSkillCheck only.
    public int Skill, Dc; public string DisplayName, DisplayKey; public string TeleportOnSuccess, TeleportOnFail;
    public KmcAuthoredAction Passed, Failed;
}

// An authored action (or the action list root): its class and the actions of its nested lists (Conditional's branches).
public sealed class KmcAuthoredAction
{
    // Nested: the action list (or a Conditional's IfTrue, a RandomAction's branches, a RunActionHolder's holder); NestedFalse: a
    // Conditional's IfFalse, kept apart (owner review of PR #93, P3).
    public string Class; public readonly List<KmcAuthoredAction> Nested=new List<KmcAuthoredAction>(); public readonly List<KmcAuthoredAction> NestedFalse=new List<KmcAuthoredAction>();
    public string Flat(){ var t=string.Join(",",Nested.Select(n=>n.Flat()).ToArray()); var f=string.Join(",",NestedFalse.Select(n=>n.Flat()).ToArray());
        return Class.Substring(Class.LastIndexOf('.')+1)+(Nested.Count==0 && NestedFalse.Count==0?"":"{"+t+(NestedFalse.Count==0?"":"|"+f)+"}"); }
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
            if(level=="level251" && cls==SkillCheck && a.GameObject=="KingdomEnter")
            {
                var go=scene.GameObject(pair.Key);
                scene.O=scene.Objects[go][0];
                foreach(var p in PPtrs(scene))
                {
                    if(p[0]!=0) throw new InvalidDataException("Nonlocal table component");
                    if(scene.Objects[p[1]][2]!=114) continue;
                    var sibling=scene.Behaviour(p[1],out ignored);
                    if(scene.GameObject(p[1])!=go) throw new InvalidDataException("Foreign table component");
                    a.Siblings.Add(sibling);
                    if(sibling=="Kingmaker.UI.MapObjectOvertip.KingdomEnterFlag") a.KingdomMarker=true;
                }
            }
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
            foreach(var p in ifTrue) action.Nested.Add(DecodeAction(owner,p,depth+1));
            foreach(var p in ifFalse) action.NestedFalse.Add(DecodeAction(owner,p,depth+1));
        }
        owner.O=at;
        return action;
    }

    // Look for the serialized HasCustomUI, SceneReference (asset pointer, scene name) field sequence
    // inside each named BlueprintArea. The PC build ships the console spelling for the management UI.
    private static bool ManagementScenes(KmcSkillUnityFile file)
    {
        var found=new HashSet<string>();
        foreach(var e in file.Objects)
        {
            if(e.Value[2]!=114) continue;
            string name,cls;
            try { cls=file.Behaviour(e.Key,out name); } catch { continue; }
            if(cls!="Kingmaker.Blueprints.Area.BlueprintArea" || (name!="KingdomArea" && name!="Capital" && name!="GlobalMapArea")) continue;
            var scene=name=="KingdomArea"?"UI_Kingdom_Scene_Console":name=="Capital"?"CityBuilderUI":"UI_Globalmap_Scene";
            var start=file.O; var end=file.End(e.Key);
            for(int i=start;i+20+scene.Length<=end;i+=4)
            {
                file.O=i;
                if(file.I32()!=1) continue;
                file.PPtr();
                if(file.I32()==scene.Length && Encoding.ASCII.GetString(file.B,file.O,scene.Length)==scene)
                {
                    Console.WriteLine("INFO "+name+" custom UI "+scene);
                    if(!found.Add(name)) return false;
                }
            }
        }
        return found.SetEquals(new[]{"KingdomArea","Capital","GlobalMapArea"});
    }

    // The shipped vendors at Oleg's Trading Post carry both a store and a click dialogue. Read only the
    // unit's component list and the interaction fields. The rest of the unit stays in the asset.
    private static bool MerchantClicks(KmcSkillUnityFile file)
    {
        var merchants=new HashSet<string>();
        foreach(var e in file.Objects)
        {
            if(e.Value[2]!=114) continue;
            string name,cls;
            try { cls=file.Behaviour(e.Key,out name); } catch { continue; }
            if(cls!="Kingmaker.Blueprints.BlueprintUnit" || (name!="OTP_Oleg" && name!="OTP_Bokken")) continue;
            file.PPtr(); // prototype
            var components=PPtrs(file);
            if(file.AString().Length!=32) return false;
            bool vendor=false,dialogue=false;
            foreach(var ptr in components)
            {
                var owner=file.Resolve(ptr[0]); string ignored;
                var component=owner.Behaviour(ptr[1],out ignored);
                if(component=="Kingmaker.UnitLogic.FactLogic.AddVendorItems") vendor=true;
                if(component!="Kingmaker.UnitLogic.Interaction.DialogOnClick") continue;
                owner.PPtr(); var distance=owner.F32(); owner.I32(); var conditions=PPtrs(owner);
                var auto=owner.Bool(); owner.Bool(); owner.F32(); var dialog=owner.PPtr(); var fallback=PPtrs(owner);
                if(owner.O!=owner.End(ptr[1]) || distance!=0f || conditions.Count!=0 || auto || dialog[1]==0 || fallback.Count!=0) return false;
                dialogue=owner.Resolve(dialog[0]).Behaviour(dialog[1],out ignored)=="Kingmaker.DialogSystem.Blueprints.BlueprintDialog";
            }
            if(!vendor || !dialogue || !merchants.Add(name)) return false;
            Console.WriteLine("INFO "+name+" has AddVendorItems and DialogOnClick with default distance and TriggerOnApproach off");
        }
        return merchants.SetEquals(new[]{"OTP_Oleg","OTP_Bokken"});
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
                    wade.TeleportOnFail.Length==0 && wade.Passed.Flat().Contains("Conditional{TeleportParty|TeleportParty}");
            });

        // ---- NATIVE-IL ----
        KmcAuthoredInteraction table=null;
        Check("ASSET the throne room KingdomEnter is a flagged four-metre Approach check with kingdom entry on both outcomes",
            ()=>{
                table=Interactions("level251",native).Single(a=>a.GameObject=="KingdomEnter" && a.Class==SkillCheck);
                Console.WriteLine("INFO KingdomEnter: marker="+table.KingdomMarker+" actions="+table.Passed.Flat());
                return table.KingdomMarker && table.Type==1 && table.Radius==4f && table.Skill==0 && table.Dc==0 &&
                    table.Passed.Flat().Contains("EnterKingdomArea") && table.Passed.Flat()==table.Failed.Flat() &&
                    table.TeleportOnSuccess.Length==0 && table.TeleportOnFail.Length==0 && table.Dialog.Length==0 && !table.Trap;
            });
        Check("ASSET and NATIVE the table resolves one MapObjectView and no FactHolder or derived holder, so no blueprint can supply triggers",
            ()=>{
                var owner=native.GetType("Kingmaker.View.MapObjects.MapObjectComponent",true);
                var view=native.GetType("Kingmaker.View.MapObjects.MapObjectView",true);
                var fact=native.GetType("Kingmaker.Blueprints.Area.FactHolder",true);
                Func<Type,string,string,Type,bool> siblingLookup=(type,getter,field,result)=>{
                    var cache=type.GetField(field,BindingFlags.Instance|BindingFlags.NonPublic);
                    var body=Body(Method(type,getter));
                    var get=Calls(body,"Component","GetComponent").Single();
                    return cache.IsPrivate && cache.FieldType==result &&
                        !cache.GetCustomAttributesData().Any(attr=>attr.AttributeType.Name=="SerializeField") &&
                        body[get].Call.GetGenericArguments().Single()==result &&
                        body.Take(get).Any(i=>i.Op==OpCodes.Ldfld && i.Field==cache) &&
                        body.Skip(get).Any(i=>i.Op==OpCodes.Stfld && i.Field==cache);
                };
                Console.WriteLine("INFO KingdomEnter components="+string.Join(",",table.Siblings.ToArray()));
                var firstPass=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp-firstpass.dll"));
                var siblings=table.Siblings.Select(name=>native.GetType(name,false)??firstPass.GetType(name,true)).ToArray();
                return siblingLookup(owner,"get_MapObject","m_MapObject",view) && siblingLookup(view,"get_FactHolder","m_FactHolder",fact) &&
                    siblings.Count(view.IsAssignableFrom)==1 && !siblings.Any(fact.IsAssignableFrom);
            });
        Check("ASSET the actual kingdom, capital settlement and global map have three distinct custom UI scenes",
            ()=>ManagementScenes(KmcSkillUnityFile.Load("sharedassets1.assets")));
        Check("ASSET Oleg and Bokken have vendor inventory and a click dialogue using the default interaction distance",
            ()=>MerchantClicks(KmcSkillUnityFile.Load("sharedassets1.assets")));
        Check("NATIVE-IL blueprint interactions supply click selection, the default distance is two metres and dialogue is started by the native action",
            ()=>{
                var part=native.GetType("Kingmaker.UnitLogic.Parts.UnitPartInteractions",true);
                var interaction=native.GetType("Kingmaker.Blueprints.UnitInteractionComponent",true);
                var dialogue=native.GetType("Kingmaker.UnitLogic.Interaction.DialogOnClick",true);
                var distance=Body(Method(interaction,"get_Distance"));
                var select=Body(Method(part,"SelectClickInteraction"));
                return Calls(Body(Method(part,"SetupBlueprintInteractions")),null,"GetComponents").Count==1 &&
                    Calls(select,"IUnitInteraction","get_IsApproach").Single()<Calls(select,"IUnitInteraction","IsAvailable").Single() &&
                    distance.Any(i=>i.Field!=null && i.Field.Name=="m_OverrideDistance") &&
                    distance[distance.Count-2].Op==OpCodes.Ldc_R4 && (float)distance[distance.Count-2].Operand==2f &&
                    Calls(Body(Method(dialogue,"Interact")),"DialogController","StartDialogWithUnit").Count==1;
            });
        var unitClick=native.GetType("Kingmaker.UnitLogic.Commands.UnitInteractWithUnit",true);
        Check("NATIVE-IL peaceful clicks submit a player UnitInteractWithUnit whose Init uses the chosen interaction distance and whose action interacts once",
            ()=>{
                var click=Body(Method(native.GetType("Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler",true),"OnClick"));
                var create=Calls(click,"UnitInteractWithUnit",".ctor").Single();
                var init=Body(Method(unitClick,"Init"));
                return Calls(click,"UnitEntityData","SelectClickInteraction").Single()<create &&
                    click[create+2].Op==OpCodes.Ldc_I4_1 && click[create+3].Op==OpCodes.Stfld && click[create+3].Field.Name=="CreatedByPlayer" &&
                    Calls(click,"UnitCommands","Run").Contains(create+4) &&
                    Calls(init,"UnitEntityData","SelectClickInteraction").Single()<Calls(init,"IUnitInteraction","get_Distance").Single() &&
                    Calls(init,"IUnitInteraction","get_Distance").Single()<Calls(init,"UnitCommand","set_ApproachRadius").Single() &&
                    Calls(Body(Method(unitClick,"OnAction")),"IUnitInteraction","Interact").Count==1;
            });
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

        Check("NATIVE-IL what native UnitCommands.Run would have done to the rider a routed ground order was given to: the private Run(cmd, fromQueue, doNotClearQueue) clears the queue and calls InterruptAndRemoveCommand for the new command's slot, whose two-argument form interrupts the slot's command and, for a Move, the paired Standard command whatever the range (it calls itself once for each pairing)",
            ()=>{
                var commandsType=native.GetType("Kingmaker.UnitLogic.Commands.UnitCommands",true);
                var run=commandsType.GetMethods(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly).Single(m=>m.Name=="Run" && m.GetParameters().Length==3);
                var removeTwo=commandsType.GetMethods(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly).Single(m=>m.Name=="InterruptAndRemoveCommand" && m.GetParameters().Length==2);
                var body=Body(run); var remove=Body(removeTwo);
                var clears=Calls(body,"LinkedList`1","Clear"); var removes=Calls(body,"UnitCommands","InterruptAndRemoveCommand");
                var recursive=remove.Count(i=>i.Call!=null && i.Call==removeTwo); var interrupt=Calls(remove,"UnitCommand","Interrupt");
                Console.WriteLine("INFO UnitCommands.Run: queue clears="+clears.Count+" InterruptAndRemoveCommand="+removes.Count+"; InterruptAndRemoveCommand(type, paired): self calls="+recursive+" Interrupt="+interrupt.Count);
                return clears.Count>=1 && removes.Count>=1 && recursive==2 && interrupt.Count==1;
            });
        var leafNames=new List<string>(); var wrapperNames=new List<string>();
        Check("NATIVE-IL every verified ordinary leaf action (MountedSkillCheckActionScan.OrdinaryLeafActionTypes) is a native GameAction with no nested ActionList or ActionsHolder, whose RunAction constructs no UnitCommand and calls no UnitCommands.Run, Game.Teleport, Game.LoadArea, dialog or cutscene member; the three wrappers carry actions only in the fields the reader walks",
            ()=>{
                var scanType=product.GetType("KingmakerMountedCombat.Domain.MountedSkillCheckActionScan",false);
                if(scanType==null) throw new InvalidOperationException("the product has no ordinary-action scan");
                leafNames=((IEnumerable<string>)scanType.GetField("OrdinaryLeafActionTypes").GetValue(null)).ToList();
                wrapperNames=((IEnumerable<string>)scanType.GetField("OrdinaryWrapperActionTypes").GetValue(null)).ToList();
                var gameAction=native.GetType("Kingmaker.ElementsSystem.GameAction",true); var unitCommand=native.GetType("Kingmaker.UnitLogic.Commands.Base.UnitCommand",true);
                var list=native.GetType("Kingmaker.ElementsSystem.ActionList",true); var holder=native.GetType("Kingmaker.ElementsSystem.ActionsHolder",true);
                Func<Type,List<string>> nested=t=>{ var r=new List<string>(); for(var x=t;x!=null && x!=typeof(object);x=x.BaseType) foreach(var f in x.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)) {
                    var ft=f.FieldType.IsArray?f.FieldType.GetElementType():f.FieldType;
                    if(ft==list || holder.IsAssignableFrom(ft)) r.Add(f.Name);
                    else if(ft.IsValueType && !ft.IsPrimitive && !ft.IsEnum) foreach(var g in ft.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)) if(g.FieldType==list || holder.IsAssignableFrom(g.FieldType)) r.Add(f.Name+"."+g.Name); }
                    return r; };
                var bad=new List<string>();
                foreach(var name in leafNames)
                {
                    var t=native.GetType(name,false);
                    if(t==null || !gameAction.IsAssignableFrom(t)) { bad.Add(name+" missing"); continue; }
                    if(nested(t).Count>0) bad.Add(name+" nests actions");
                    var body=Body(t.GetMethod("RunAction",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly));
                    foreach(var i in body)
                    {
                        if(i.Op==OpCodes.Newobj && i.Call!=null && unitCommand.IsAssignableFrom(i.Call.DeclaringType)) bad.Add(name+" constructs "+i.Call.DeclaringType.Name);
                        if(i.Call==null) continue;
                        var owner=i.Call.DeclaringType.Name;
                        if((owner=="UnitCommands" && i.Call.Name=="Run") || (owner=="Game" && (i.Call.Name=="Teleport" || i.Call.Name=="LoadArea")) || owner.Contains("Dialog") || owner.Contains("Cutscene")) bad.Add(name+" calls "+owner+"."+i.Call.Name);
                    }
                }
                var expected=new Dictionary<string,string>{
                    {"Kingmaker.Designers.EventConditionActionSystem.Actions.Conditional","IfFalse,IfTrue"},
                    {"Kingmaker.Designers.EventConditionActionSystem.Actions.RandomAction","Actions.Action"},
                    {"Kingmaker.Designers.EventConditionActionSystem.Actions.RunActionHolder","Holder"}};
                foreach(var name in wrapperNames)
                {
                    var t=native.GetType(name,false); string want;
                    var got=t==null?"missing":string.Join(",",nested(t).OrderBy(x=>x,StringComparer.Ordinal).ToArray());
                    if(!expected.TryGetValue(name,out want) || got!=want) bad.Add(name+" carries actions in "+got);
                }
                Console.WriteLine("INFO leaves="+leafNames.Count+" wrappers="+wrapperNames.Count+"; findings="+string.Join("; ",bad.ToArray()));
                return leafNames.Count==15 && wrapperNames.Count==3 && bad.Count==0 && !leafNames.Any(n=>n.EndsWith(".AttachBuff") || n.EndsWith(".DetachBuff"));
            });

        // ---- PRODUCT ----
        // The product's own reader runs on the engine's own objects: uninitialized native components, references, holders, lists
        // and actions, with the fields the scene decoded. The table uses the verified sibling lookup above.
        var reader=product.GetType("KingmakerMountedCombat.Integration.MountedCarriedInteractionFactReader",false);
        var classifier=product.GetType("KingmakerMountedCombat.Domain.MountedCarriedInteractionClassifier",false);
        var policy=product.GetType("KingmakerMountedCombat.Domain.MountedCarriedApproachPolicy",true);
        var controller=product.GetType("KingmakerMountedCombat.Integration.MountedCombatController",true);
        var All=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        Func<Type,object> blank=t=>System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
        Action<object,string,object> setField=(o,n,v)=>{ for(var t=o.GetType();t!=null;t=t.BaseType){ var f=t.GetField(n,All|BindingFlags.DeclaredOnly); if(f!=null){ f.SetValue(o,v); return; } } throw new MissingFieldException(o.GetType().Name,n); };
        var referenceType=native.GetType("Kingmaker.Blueprints.DirectSerialization.BlueprintReference",true);
        Func<string,object> reference=g=>{ var r=blank(referenceType); setField(r,"guid",g); return r; };
        var listType=native.GetType("Kingmaker.ElementsSystem.ActionList",true); var actionType=native.GetType("Kingmaker.ElementsSystem.GameAction",true);
        Func<IEnumerable<object>,object> actionList=null;
        Func<KmcAuthoredAction,object> buildAction=null;
        buildAction=a=>{
            var t=native.GetType(a.Class,true); var o=blank(t);
            if(a.Class=="Kingmaker.Designers.EventConditionActionSystem.Actions.Conditional")
            {
                setField(o,"IfTrue",actionList(a.Nested.Select(buildAction)));
                setField(o,"IfFalse",actionList(a.NestedFalse.Select(buildAction)));
            }
            if(a.Class=="Kingmaker.Designers.EventConditionActionSystem.Actions.RunActionHolder")
            {
                var held=blank(native.GetType("Kingmaker.ElementsSystem.ActionsHolder",true)); setField(held,"m_Actions",actionList(a.Nested.Select(buildAction))); setField(o,"Holder",held);
            }
            if(a.Class=="Kingmaker.Designers.EventConditionActionSystem.Actions.RandomAction")
            {
                var weightType=native.GetType("Kingmaker.Designers.EventConditionActionSystem.Actions.ActionAndWeight",true);
                var weights=Array.CreateInstance(weightType,a.Nested.Count);
                for(var i=0;i<a.Nested.Count;i++){ var w=Activator.CreateInstance(weightType); setField(w,"Action",actionList(new[]{buildAction(a.Nested[i])})); weights.SetValue(w,i); }
                setField(o,"Actions",weights);
            }
            return o; };
        actionList=items=>{ var l=Activator.CreateInstance(listType); var arr=items.ToArray(); var typed=Array.CreateInstance(actionType,arr.Length); for(var i=0;i<arr.Length;i++) typed.SetValue(arr[i],i); setField(l,"Actions",typed); return l; };
        var holderType=native.GetType("Kingmaker.ElementsSystem.ActionsHolder",true);
        Func<KmcAuthoredAction,object> holderOf=root=>{ if(root==null) return null; var h=blank(holderType); setField(h,"m_Actions",actionList(root.Nested.Select(buildAction))); return h; };
        Func<KmcAuthoredInteraction,bool,object[]> build=(a,callback)=>{
            var component=blank(native.GetType(a.Class,true));
            var typeField=native.GetType("Kingmaker.View.MapObjects.InteractionComponent",true).GetField("Type");
            typeField.SetValue(component,Enum.ToObject(typeField.FieldType,a.Type));
            setField(component,"ProximityRadius",a.Radius);
            setField(component,"m_Dialog",reference(a.Dialog));
            if(a.Trap) setField(component,"m_Trap",blank(native.GetType("Kingmaker.View.MapObjects.TrapObjectView",true)));
            if(callback)
            {
                var eventType=native.GetType("Kingmaker.View.MapObjects.InteractionComponent+InteractionEvent",true);
                var e=Activator.CreateInstance(eventType);
                var group=typeof(object); object persistent=null;
                for(var t=eventType;t!=null;t=t.BaseType){ var f=t.GetField("m_PersistentCalls",All|BindingFlags.DeclaredOnly); if(f!=null){ persistent=f.GetValue(e); break; } }
                var calls=(IList)persistent.GetType().GetField("m_Calls",All).GetValue(persistent);
                calls.Add(Activator.CreateInstance(calls.GetType().GetGenericArguments()[0],true));
                setField(component,"m_AfterInteractionCallback",e);
            }
            if(a.Class==SkillCheck)
            {
                setField(component,"m_TeleportOnSuccess",reference(a.TeleportOnSuccess)); setField(component,"m_TeleportOnFail",reference(a.TeleportOnFail));
                setField(component,"CheckPassedActions",holderOf(a.Passed)); setField(component,"CheckFailedActions",holderOf(a.Failed));
            }
            var command=blank(interactType); setField(command,"Interaction",component);
            return new[]{command,command};
        };
        Func<KmcAuthoredInteraction,bool,string> classify=(a,callback)=>{
            if(reader==null || classifier==null) throw new InvalidOperationException("the product has no fact reader");
            var read=reader.GetMethods(BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Single(m=>m.Name=="Read" && m.GetParameters().Length==3 && !m.GetParameters()[2].ParameterType.IsByRef);
            var args=build(a,callback);
            var facts=read.Invoke(null,new object[]{args[0],args[1],null});
            var cls=classifier.GetMethod("Classify").Invoke(null,new[]{facts});
            var kind=policy.GetMethod("Classify").Invoke(null,new object[]{false,cls});
            // The outcome is logged only; the class and the kind decide.
            var outcome=(string)classifier.GetMethod("DescribeOutcome").Invoke(null,new[]{facts});
            return cls+"/"+kind+(outcome!="ordinary" && a.Class==SkillCheck?" ("+outcome+")":"");
        };
        Func<bool,bool,object> npc=(player,hasTarget)=>{
            var cmd=blank(unitClick);
            setField(cmd,"CreatedByPlayer",player);
            if(hasTarget){
                var target=blank(native.GetType("Kingmaker.Utility.TargetWrapper",true));
                setField(target,"Unit",blank(native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true)));
                setField(cmd,"<Target>k__BackingField",target);
            }
            return cmd;
        };
        Check("PRODUCT-EXECUTED earlier travel lasts through slot or queue until consumption, refusal, dequeue or completion, late callbacks spare a successor",
            ()=>{
                var owner=blank(controller);
                var capture=Method(controller,"CaptureContainerTravel");
                var consume=Method(controller,"TakeContainerTravel");
                var reject=Method(controller,"CheckContainerOrder");
                var forget=Method(controller,"ForgetContainerOrder");
                var order=controller.GetField("containerOrderCommand",All);
                var travel=controller.GetField("containerOrderTravel",All);
                Func<bool> empty=()=>order.GetValue(owner)==null && travel.GetValue(owner)==null;
                var first=blank(unitClick);
                var second=blank(interactType);
                var moveType=native.GetType("Kingmaker.UnitLogic.Commands.UnitMoveTo",true);
                var move=blank(moveType);
                capture.Invoke(owner,new[]{first,null});
                if(!empty()) return false;
                var commandsType=reject.GetParameters()[1].ParameterType;
                var commands=blank(commandsType);
                var commandBase=native.GetType("Kingmaker.UnitLogic.Commands.Base.UnitCommand",true);
                var queue=Activator.CreateInstance(commandsType.GetProperty("Queue").PropertyType);
                var slot=Convert.ToInt32(commandBase.GetProperty("Type").GetValue(first,null));
                var slots=Array.CreateInstance(commandBase,slot+1);
                setField(commands,"m_Queue",queue);
                setField(commands,"m_Commands",slots);
                Action sweep=()=>reject.Invoke(owner,new[]{first,commands});
                capture.Invoke(owner,new[]{first,move});
                sweep();
                if(!empty()) return false;
                queue.GetType().GetMethod("AddLast",new[]{commandBase}).Invoke(queue,new[]{first});
                capture.Invoke(owner,new[]{first,move});
                sweep();
                if(order.GetValue(owner)!=first || travel.GetValue(owner)!=move) return false;
                queue.GetType().GetMethod("Clear").Invoke(queue,null);
                sweep();
                if(!empty()) return false;
                slots.SetValue(first,slot);
                capture.Invoke(owner,new[]{first,move});
                sweep();
                if(order.GetValue(owner)!=first || travel.GetValue(owner)!=move) return false;
                setField(first,"<IsFinished>k__BackingField",true);
                sweep();
                if(!empty()) return false;
                setField(first,"<IsFinished>k__BackingField",false);
                capture.Invoke(owner,new[]{first,move});
                var successor=blank(moveType);
                capture.Invoke(owner,new[]{second,successor});
                forget.Invoke(owner,new[]{first});
                reject.Invoke(owner,new[]{first,null});
                if(consume.Invoke(owner,new[]{first})!=null || consume.Invoke(owner,new[]{second})!=successor ||
                    !empty() || consume.Invoke(owner,new[]{second})!=null) return false;
                return Calls(Body(Method(controller,"ObserveContainerOrderRun")),null,"CaptureContainerTravel").Count==1 &&
                    Calls(Body(Method(controller,"TryTickCarriedApproach")),null,"TakeContainerTravel").Count==1 &&
                    new[]{"ObserveCommandInterrupt","CancelCore","TryTickCarriedApproach"}.All(n=>Calls(Body(Method(controller,n)),null,"ForgetContainerOrder").Count==1) &&
                    new[]{"ObserveGroundOrderRun","Update"}.All(n=>Calls(Body(Method(controller,n)),null,"CheckContainerOrder").Count==1);
            });
        Check("PRODUCT-EXECUTED the live NPC classifier and redirect decision take the marked click and the unmarked gamepad order, and require a target and no AI action",
            ()=>{
                var live=controller.GetMethod("ClassifyCarriedInteraction",BindingFlags.Static|BindingFlags.NonPublic);
                var displace=controller.GetMethod("DisplacedByNewerOrder",BindingFlags.Static|BindingFlags.NonPublic);
                Func<object,string> result=cmd=>live.Invoke(null,new object[]{cmd,null})+"/"+displace.Invoke(null,new[]{cmd});
                var player=npc(true,true); var scripted=npc(false,true); var missing=npc(true,false); var ai=npc(true,true);
                var aiField=unitClick.BaseType.GetField("<AiAction>k__BackingField",All);
                aiField.SetValue(ai,blank(native.GetType("Kingmaker.Controllers.Brain.Blueprints.BlueprintAiFollow",true)));
                Console.WriteLine("INFO unit click/redirect: "+result(player)+" scripted="+result(scripted)+" missing="+result(missing));
                return result(player)=="UnitClick/True" && result(scripted)=="UnitClick/True" &&
                    result(missing)=="NotInteraction/False" && result(ai)=="NotInteraction/False";
            });
        Check("PRODUCT-EXECUTED carry only the exact player or interaction-icon table order, rejecting AI, substituted commands or targets, extra triggers, direct use, callbacks and missing marker",
            ()=>{
                var core=reader.GetMethods(BindingFlags.NonPublic|BindingFlags.Static).SingleOrDefault(m=>m.Name=="Read" && m.GetParameters().Length==5);
                if(core==null) {
                    Console.WriteLine("INFO legacy KingdomEnter: "+classify(table,false));
                    return false;
                }
                var live=Body(Method(reader,"LiveTriggerLists"));
                var path=new[]{"get_MapObject","get_FactHolder","get_Blueprint","get_ComponentsArray","TriggerLists"};
                var order=path.Select(name=>Calls(live,null,name).Single()).ToArray();
                if(!order.SequenceEqual(order.OrderBy(i=>i))) return false;
                var triggerReader=(MethodInfo)Method(reader,"TriggerLists");
                var componentType=triggerReader.GetParameters()[0].ParameterType;
                var triggerType=native.GetType("Kingmaker.Designers.EventConditionActionSystem.Events.SkillCheckInteractionTrigger",true);
                var extra=Array.CreateInstance(componentType.GetElementType(),1);
                extra.SetValue(blank(triggerType),0); // Both branches are empty. They still disqualify the table.
                var playerArgs=build(table,false);
                Array components=null; // The verified absence of a holder supplies no blueprint components.
                Func<KmcAuthoredInteraction,bool,bool,bool,string> readTable=(a,player,marker,callback)=>{
                    var args=a==table && !callback ? playerArgs : build(a,callback);
                    setField(args[0],"CreatedByPlayer",player);
                    var p=System.Linq.Expressions.Expression.Parameter(skillType,"check");
                    var flag=System.Linq.Expressions.Expression.Lambda(typeof(Func<,>).MakeGenericType(skillType,typeof(bool)),
                        System.Linq.Expressions.Expression.Constant(marker),p).Compile();
                    var lookup=System.Linq.Expressions.Expression.Lambda(core.GetParameters()[2].ParameterType,
                        System.Linq.Expressions.Expression.Call(triggerReader,System.Linq.Expressions.Expression.Constant(components,componentType)),p).Compile();
                    var facts=core.Invoke(null,new object[]{args[0],args[1],lookup,flag,null});
                    var cls=classifier.GetMethod("Classify").Invoke(null,new[]{facts});
                    return cls+"/"+policy.GetMethod("Classify").Invoke(null,new object[]{false,cls});
                };
                var carried=readTable(table,true,table.KingdomMarker,false);
                Console.WriteLine("INFO KingdomEnter: "+carried);
                // Without the exact marker, player origin or authored trees it is an ordinary check, still carried.
                const string rejected="SkillCheck/SkillCheckInteraction";
                if(carried!="KingdomEntry/KingdomInteraction" || readTable(table,false,true,false)!=rejected ||
                    readTable(table,true,false,false)!=rejected || readTable(table,true,true,true)!=rejected) return false;
                components=extra;
                if(((IList)triggerReader.Invoke(null,new object[]{components})).Count!=2 ||
                    readTable(table,true,table.KingdomMarker,false)!=rejected) return false;
                components=null;
                if(readTable(table,true,table.KingdomMarker,false)!=carried) return false;
                // In the mouse UI this table is an overtip. Its native OnClick does not set CreatedByPlayer.
                var icon=native.GetType("Kingmaker.UI.MapObjectOvertip.InteractiveObjectOvertipController",true);
                var click=Method(icon,"OnClick");
                var methods=product.GetType("KingmakerMountedCombat.Integration.MountedPatchController",true).GetNestedType("PatchMethods",BindingFlags.NonPublic);
                var patch=Method(methods,"InteractionIconTranspiler");
                // The detached disassembler emits HarmonyLib instructions. Replay their exact
                // opcodes and operands with the installed Harmony12 type the product consumes.
                var instruction=patch.GetParameters()[0].ParameterType.GetGenericArguments()[0];
                var original=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(instruction));
                foreach(var ins in Body(click))
                    original.Add(Activator.CreateInstance(instruction,new object[]{ins.Op,ins.Operand}));
                var patched=((IEnumerable)patch.Invoke(null,new object[]{original})).Cast<object>().ToList();
                var observe=Method(reader,"ObserveIconOrder");
                Func<object,object> operand=i=>i.GetType().GetField("operand").GetValue(i);
                var at=patched.FindIndex(i=>Equals(operand(i),observe));
                if(click.MetadataToken!=0x06003795 || at<2 || at+1>=patched.Count ||
                    (OpCode)patched[at-1].GetType().GetField("opcode").GetValue(patched[at-1])!=OpCodes.Dup ||
                    ((ConstructorInfo)operand(patched[at-2])).DeclaringType!=interactType ||
                    ((MethodInfo)operand(patched[at+1])).Name!="Run") return false;
                if(readTable(table,false,true,false)!=rejected) return false;
                observe.Invoke(null,new[]{playerArgs[0]});
                if((bool)interactType.GetField("CreatedByPlayer",All).GetValue(playerArgs[0]) ||
                    readTable(table,false,true,false)!=carried || readTable(table,false,false,false)!=rejected) return false;
                var interaction=interactType.GetField("Interaction",All);
                var clicked=interaction.GetValue(playerArgs[0]);
                interaction.SetValue(playerArgs[0],interaction.GetValue(build(table,false)[0]));
                if(readTable(table,false,true,false)!=rejected) return false;
                interaction.SetValue(playerArgs[0],clicked);
                if(readTable(table,false,true,false)!=carried) return false;
                var marked=playerArgs;
                playerArgs=build(table,false);
                if(readTable(table,false,true,false)!=rejected) return false;
                playerArgs=marked;
                var aiField=interactType.BaseType.GetField("<AiAction>k__BackingField",All);
                aiField.SetValue(playerArgs[0],blank(native.GetType("Kingmaker.Controllers.Brain.Blueprints.BlueprintAiFollow",true)));
                if(readTable(table,false,true,false)!=rejected) return false;
                playerArgs=build(table,false);
                var changed=Interactions("level251",native).Single(a=>a.GameObject=="KingdomEnter" && a.Class==SkillCheck);
                changed.Type=0;
                if(readTable(changed,true,true,false)!="Other/None") return false;
                changed.Type=1;
                changed.Failed.Nested.Add(new KmcAuthoredAction{Class="Kingmaker.Designers.EventConditionActionSystem.Actions.RunCommand"});
                return readTable(changed,true,true,false)==rejected;
            });
        Check("PRODUCT-EXECUTED the product's reader and classifier, run on the engine's own objects built from each authored Mudleaf, carry it as an ordinary skill check (SkillCheck/SkillCheckInteraction)",
            ()=>{ var r=narlmarches.Where(isMudleaf).Select(a=>classify(a,false)).ToList(); Console.WriteLine("INFO Mudleaf: "+string.Join(",",r.Distinct().ToArray())); return r.Count==6 && r.All(x=>x=="SkillCheck/SkillCheckInteraction"); });
        Check("PRODUCT-EXECUTED the same reader carries every authored passage: the six bridges (component teleport) and Candlemere's FindWay (a TeleportParty inside a Conditional, and its flags) are SkillCheck/SkillCheckInteraction, their outcome named",
            ()=>{
                var bridges=narlmarches.Where(a=>a.Class==SkillCheck && !isMudleaf(a)).Select(a=>classify(a,false)).ToList();
                var wade=classify(candlemere.Single(a=>a.Class==SkillCheck && a.GameObject=="FindWay"),false);
                Console.WriteLine("INFO bridges: "+string.Join(",",bridges.Distinct().ToArray())+"; FindWay: "+wade);
                return bridges.Count==6 && bridges.All(x=>x=="SkillCheck/SkillCheckInteraction (component teleport)") && wade=="SkillCheck/SkillCheckInteraction (scripted action)";
            });
        Check("PRODUCT-EXECUTED a Mudleaf variant on the engine's objects is still carried, its outcome named, when it gains a RunCommand inside a RandomAction, an authored after-interaction callback, a trap or a buff; only Direct type is not; the unchanged Mudleaf with its pass list wrapped in Conditional, RandomAction and RunActionHolder-free branches is still carried",
            ()=>{
                var baseHerb=narlmarches.First(isMudleaf);
                Func<Action<KmcAuthoredInteraction>,KmcAuthoredInteraction> variant=change=>{
                    var v=new KmcAuthoredInteraction{ GameObject=baseHerb.GameObject, Class=baseHerb.Class, Type=baseHerb.Type, Radius=baseHerb.Radius, Dialog=baseHerb.Dialog, Trap=baseHerb.Trap,
                        TeleportOnSuccess=baseHerb.TeleportOnSuccess, TeleportOnFail=baseHerb.TeleportOnFail, Passed=new KmcAuthoredAction{Class="<list>"}, Failed=baseHerb.Failed };
                    v.Passed.Nested.AddRange(baseHerb.Passed.Nested); change(v); return v; };
                const string A="Kingmaker.Designers.EventConditionActionSystem.Actions.";
                var run=variant(v=>{ var r=new KmcAuthoredAction{Class=A+"RandomAction"}; r.Nested.Add(new KmcAuthoredAction{Class=A+"SpawnFx"}); r.Nested.Add(new KmcAuthoredAction{Class=A+"RunCommand"}); v.Passed.Nested.Add(r); });
                var wrapped=variant(v=>{ var c=new KmcAuthoredAction{Class=A+"Conditional"}; var r=new KmcAuthoredAction{Class=A+"RandomAction"}; r.Nested.Add(new KmcAuthoredAction{Class=A+"DealDamage"}); c.Nested.Add(r); c.Nested.AddRange(v.Passed.Nested); v.Passed.Nested.Clear(); v.Passed.Nested.Add(c); });
                var trapped=variant(v=>v.Trap=true); var direct=variant(v=>v.Type=0);
                var buff=variant(v=>v.Passed.Nested.Add(new KmcAuthoredAction{Class=A+"AttachBuff"}));
                var results=new[]{ classify(run,false), classify(baseHerb,true), classify(trapped,false), classify(direct,false), classify(wrapped,false), classify(buff,false) };
                Console.WriteLine("INFO variants: runCommand="+results[0]+"; callback="+results[1]+"; trap="+results[2]+"; direct="+results[3]+"; wrapped="+results[4]+"; buff="+results[5]);
                return results[0]=="SkillCheck/SkillCheckInteraction (scripted action)" && results[1]=="SkillCheck/SkillCheckInteraction (after-interaction callback)" && results[2]=="SkillCheck/SkillCheckInteraction (trap)" &&
                    results[3]=="Other/None" && results[4]=="SkillCheck/SkillCheckInteraction" && results[5]=="SkillCheck/SkillCheckInteraction (scripted action)";
            });
        Check("PRODUCT-EXECUTED the reader's cache follows the trigger lists: the same Mudleaf objects read with no SkillCheckInteractionTrigger lists are ordinary, read again with a trigger list holding RunCommand are scripted, and with the empty lists again are ordinary",
            ()=>{
                var read=reader.GetMethods(BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Single(m=>m.Name=="Read" && m.GetParameters().Length==3 && !m.GetParameters()[2].ParameterType.IsByRef);
                var args=build(narlmarches.First(isMudleaf),false);
                var triggerListType=typeof(List<>).MakeGenericType(listType);
                Func<object,object> lookup=lists=>{
                    var p=System.Linq.Expressions.Expression.Parameter(skillType,"check");
                    var del=typeof(Func<,>).MakeGenericType(skillType,triggerListType);
                    return System.Linq.Expressions.Expression.Lambda(del,System.Linq.Expressions.Expression.Constant(lists,triggerListType),p).Compile(); };
                var empty=Activator.CreateInstance(triggerListType);
                var scripted=Activator.CreateInstance(triggerListType);
                ((IList)scripted).Add(actionList(new[]{ blank(native.GetType("Kingmaker.Designers.EventConditionActionSystem.Actions.RunCommand",true)) }));
                Func<object,string> kind=lists=>(string)classifier.GetMethod("DescribeOutcome").Invoke(null,new[]{read.Invoke(null,new[]{args[0],args[1],lookup(lists)})});
                var first=kind(empty); var second=kind(scripted); var third=kind(empty);
                Console.WriteLine("INFO cache: empty="+first+" runCommandTrigger="+second+" emptyAgain="+third);
                return first=="ordinary" && second=="scripted action" && third=="ordinary";
            });
        Check("PRODUCT-EXECUTED (owner review of PR #93, P3) the product's reader finds a sole scripted action (RunCommand) wherever the production reader looks: in a Conditional's IfFalse, in the failed-check list, and behind a RunActionHolder's holder; each such Mudleaf is named scripted, and the otherwise identical Mudleaf with SpawnFx in that place is ordinary",
            ()=>{
                const string A="Kingmaker.Designers.EventConditionActionSystem.Actions.";
                var herb=narlmarches.First(isMudleaf);
                Func<Func<string,KmcAuthoredAction>,Func<string,KmcAuthoredAction>,string,string> place=(passed,failed,leaf)=>{
                    var v=new KmcAuthoredInteraction{ GameObject=herb.GameObject, Class=herb.Class, Type=herb.Type, Radius=herb.Radius, Dialog=herb.Dialog, Trap=herb.Trap,
                        TeleportOnSuccess=herb.TeleportOnSuccess, TeleportOnFail=herb.TeleportOnFail, Passed=passed(leaf), Failed=failed(leaf) };
                    return classify(v,false); };
                Func<KmcAuthoredAction,KmcAuthoredAction> copy=root=>{ var c=new KmcAuthoredAction{Class=root.Class}; c.Nested.AddRange(root.Nested); return c; };
                Func<string,KmcAuthoredAction> herbPassed=leaf=>copy(herb.Passed);
                Func<string,KmcAuthoredAction> herbFailed=leaf=>copy(herb.Failed);
                Func<string,KmcAuthoredAction> ifFalse=leaf=>{ var r=copy(herb.Passed); var c=new KmcAuthoredAction{Class=A+"Conditional"}; c.Nested.Add(new KmcAuthoredAction{Class=A+"SpawnFx"}); c.NestedFalse.Add(new KmcAuthoredAction{Class=A+leaf}); r.Nested.Add(c); return r; };
                Func<string,KmcAuthoredAction> inFailed=leaf=>{ var r=copy(herb.Failed); r.Nested.Add(new KmcAuthoredAction{Class=A+leaf}); return r; };
                Func<string,KmcAuthoredAction> behindHolder=leaf=>{ var r=copy(herb.Passed); var h=new KmcAuthoredAction{Class=A+"RunActionHolder"}; h.Nested.Add(new KmcAuthoredAction{Class=A+leaf}); r.Nested.Add(h); return r; };
                var rows=new[]{
                    new[]{ place(ifFalse,herbFailed,"RunCommand"), place(ifFalse,herbFailed,"SpawnFx") },
                    new[]{ place(herbPassed,inFailed,"RunCommand"), place(herbPassed,inFailed,"SpawnFx") },
                    new[]{ place(behindHolder,herbFailed,"RunCommand"), place(behindHolder,herbFailed,"SpawnFx") } };
                Console.WriteLine("INFO P3: ifFalse="+rows[0][0]+" / control "+rows[0][1]+"; failed list="+rows[1][0]+" / control "+rows[1][1]+"; holder="+rows[2][0]+" / control "+rows[2][1]);
                return rows.All(r=>r[0]=="SkillCheck/SkillCheckInteraction (scripted action)" && r[1]=="SkillCheck/SkillCheckInteraction");
            });
        Check("PRODUCT-EXECUTED (owner review of PR #93, P2) on a genuine rider UnitCommands container built without the game, the product's RetireRiderOrders, stick capture and decisions: (1) a stick takeover before the first approach tick ends the older distant plant in the rider's slot and nothing else; (2) a stick admission that fails leaves the slot and the queued interaction; (3) an in-range chest under a held stick is not captured and survives; (4) a ground redirect or accepted attack ends the eligible slot and queued object orders and leaves unrelated slot and queued work, (5) redirects also retire a player NPC click in the slot and queue while a scripted one stays",
            ()=>{
                var unitType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true); var descriptorType=native.GetType("Kingmaker.UnitLogic.UnitDescriptor",true);
                var stateType=native.GetType("Kingmaker.UnitLogic.UnitState",true); var commandsType=native.GetType("Kingmaker.UnitLogic.Commands.UnitCommands",true);
                var commandBase=native.GetType("Kingmaker.UnitLogic.Commands.Base.UnitCommand",true);
                Func<object> newContainer=()=>{
                    var u=blank(unitType); var d=blank(descriptorType); var s=blank(stateType);
                    foreach(var f in descriptorType.GetFields(All)) if(f.FieldType==stateType) f.SetValue(d,s);
                    foreach(var f in unitType.GetFields(All)) if(f.FieldType==descriptorType) f.SetValue(u,d);
                    return Activator.CreateInstance(commandsType,new object[]{u}); };
                var rawField=commandsType.GetField("m_Commands",All); var queueProp=commandsType.GetProperty("Queue");
                Action<object,int,object> putSlot=(c,i,cmd)=>((Array)rawField.GetValue(c)).SetValue(cmd,i);
                Action<object,object> enqueue=(c,cmd)=>queueProp.GetValue(c,null).GetType().GetMethod("AddLast",new[]{commandBase}).Invoke(queueProp.GetValue(c,null),new[]{cmd});
                Func<object,List<object>> queued=c=>((IEnumerable)queueProp.GetValue(c,null)).Cast<object>().ToList();
                var read=reader.GetMethods(BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Single(m=>m.Name=="Read" && m.GetParameters().Length==3 && !m.GetParameters()[2].ParameterType.IsByRef);
                var commandKind=product.GetType("KingmakerMountedCombat.Domain.MountedCarriedCommandKind",true);
                Func<object,object> kindOf=cmd=>policy.GetMethod("Classify").Invoke(null,new object[]{false,classifier.GetMethod("Classify").Invoke(null,new[]{read.Invoke(null,new[]{cmd,interactType.IsInstanceOfType(cmd)?cmd:null,null})})});
                Func<object,bool> started=cmd=>(bool)commandBase.GetProperty("IsStarted").GetValue(cmd,null);
                Func<object,bool> finished=cmd=>(bool)commandBase.GetProperty("IsFinished").GetValue(cmd,null);
                Func<object,bool> eligible=cmd=>(bool)policy.GetMethod("NewerOrderDisplacesRiderOrder").Invoke(null,new object[]{kindOf(cmd),started(cmd),finished(cmd),false});
                Func<object,bool,bool> captures=(cmd,inRange)=>(bool)policy.GetMethod("StickCapturesRiderOrder").Invoke(null,new object[]{kindOf(cmd),started(cmd),finished(cmd),false,inRange});
                // Typed delegates for RetireRiderOrders(UnitCommands, Func<UnitCommand,bool>, Func<UnitCommand,bool>, Action<UnitCommand>).
                Func<Func<object,bool>,Delegate> predicate=f=>{ if(f==null) return null; var p=System.Linq.Expressions.Expression.Parameter(commandBase,"c");
                    return System.Linq.Expressions.Expression.Lambda(typeof(Func<,>).MakeGenericType(commandBase,typeof(bool)),System.Linq.Expressions.Expression.Invoke(System.Linq.Expressions.Expression.Constant(f),System.Linq.Expressions.Expression.Convert(p,typeof(object))),p).Compile(); };
                var interrupted=new List<object>();
                Action<object> record=c=>interrupted.Add(c);
                var recorder=System.Linq.Expressions.Expression.Parameter(commandBase,"c");
                var interrupt=System.Linq.Expressions.Expression.Lambda(typeof(Action<>).MakeGenericType(commandBase),System.Linq.Expressions.Expression.Invoke(System.Linq.Expressions.Expression.Constant(record),System.Linq.Expressions.Expression.Convert(recorder,typeof(object))),recorder).Compile();
                var retire=controller.GetMethod("RetireRiderOrders",BindingFlags.Static|BindingFlags.NonPublic);
                Func<object,Func<object,bool>,Func<object,bool>,List<string>> run=(container,slot,queue)=>{ interrupted.Clear();
                    var result=(IEnumerable)retire.Invoke(null,new object[]{container,predicate(slot),predicate(queue),interrupt});
                    var r=new List<string>(); foreach(var e in result){ var k=e.GetType().GetProperty("Key").GetValue(e,null); var w=(string)e.GetType().GetProperty("Value").GetValue(e,null); r.Add(w+":"+k.GetHashCode()); } return r; };
                var captureType=product.GetType("KingmakerMountedCombat.Domain.MountedStickOrderCapture",true);
                Func<object> newCapture=()=>Activator.CreateInstance(captureType);
                Action<object,long,IEnumerable<object>> begin=(c,g,o)=>captureType.GetMethod("Begin").Invoke(c,new object[]{g,o});
                Action<object,object> bind=(c,s)=>captureType.GetMethod("Bind").Invoke(c,new[]{s});
                Func<object,object,long,List<object>> take=(c,s,g)=>((IEnumerable)captureType.GetMethod("TakeForAdmission").Invoke(c,new object[]{s,g})).Cast<object>().ToList();
                var mudleaf=narlmarches.First(isMudleaf); var chest=narlmarches.First(a=>a.Class=="Kingmaker.View.MapObjects.LootComponent" && a.Type==1);
                var stickType=native.GetType("Kingmaker.UnitLogic.Commands.UnitMoveContiniously",true);
                var standard=(int)Enum.Parse(native.GetType("Kingmaker.UnitLogic.Commands.Base.UnitCommand+CommandType",true),"Standard");
                var swift=(int)Enum.Parse(native.GetType("Kingmaker.UnitLogic.Commands.Base.UnitCommand+CommandType",true),"Swift");
                var outcomes=new List<string>(); var ok=true;

                // (1) The stick takes over before the plant's first approach tick: unstarted, unbound, out of range, queue empty.
                var c1=newContainer(); var plant1=build(mudleaf,false)[0]; putSlot(c1,standard,plant1);
                var cap1=newCapture(); var stick1=blank(stickType);
                begin(cap1,1L,new[]{plant1}.Where(p=>captures(p,false)));
                bind(cap1,stick1);
                var taken1=take(cap1,stick1,1L);
                var r1=run(c1,o=>taken1.Contains(o) && !started(o) && !finished(o),null);
                ok&=r1.Count==1 && interrupted.Count==1 && ReferenceEquals(interrupted[0],plant1); outcomes.Add("takeover="+string.Join(",",r1.ToArray()));

                // (2) The stick admission fails (another command admitted, or none): the slot plant and the queued plant survive.
                var c2=newContainer(); var plant2=build(mudleaf,false)[0]; var queuedPlant2=build(mudleaf,false)[0]; putSlot(c2,standard,plant2); enqueue(c2,queuedPlant2);
                var cap2=newCapture(); var stick2=blank(stickType);
                begin(cap2,1L,new[]{plant2}.Where(p=>captures(p,false))); bind(cap2,stick2);
                // Native Run observed the stick without admitting it: the product discards the capture bound to it (Codex round 6).
                var discarded2=(bool)captureType.GetMethod("DiscardIfBoundTo").Invoke(cap2,new[]{stick2});
                var taken2=take(cap2,stick2,1L);
                var r2=run(c2,o=>taken2.Contains(o),null);
                ok&=discarded2 && !(bool)captureType.GetProperty("IsBound").GetValue(cap2,null) && (int)captureType.GetProperty("Count").GetValue(cap2,null)==0 && r2.Count==0 && interrupted.Count==0 && queued(c2).Count==1 && ReferenceEquals(queued(c2)[0],queuedPlant2); outcomes.Add("refused="+r2.Count+"/queue "+queued(c2).Count);

                // (3) Stick held, a new in-range chest clicked: never captured, so it resolves natively once.
                var c3=newContainer(); var chest3=build(chest,false)[0]; putSlot(c3,standard,chest3);
                var cap3=newCapture(); var stick3=blank(stickType);
                begin(cap3,1L,new[]{chest3}.Where(p=>captures(p,true))); bind(cap3,stick3);
                var taken3=take(cap3,stick3,1L);
                var r3=run(c3,o=>taken3.Contains(o),null);
                ok&=taken3.Count==0 && r3.Count==0 && interrupted.Count==0; outcomes.Add("inRangeChest captured="+taken3.Count);

                // (4) A ground redirect or an accepted rider attack: eligible slot and queued object orders end; unrelated work survives.
                var c4=newContainer(); var plant4=build(mudleaf,false)[0]; var queuedChest4=build(chest,false)[0];
                var ability=blank(native.GetType("Kingmaker.UnitLogic.Commands.UnitUseAbility",true)); var walk=blank(native.GetType("Kingmaker.UnitLogic.Commands.UnitMoveTo",true));
                putSlot(c4,standard,plant4); putSlot(c4,swift,ability); enqueue(c4,queuedChest4); enqueue(c4,walk);
                var r4=run(c4,eligible,eligible);
                ok&=r4.Count==2 && interrupted.Count==1 && ReferenceEquals(interrupted[0],plant4) && queued(c4).Count==1 && ReferenceEquals(queued(c4)[0],walk) &&
                    ReferenceEquals(((Array)rawField.GetValue(c4)).GetValue(swift),ability); outcomes.Add("redirect retired="+r4.Count+" queue left="+queued(c4).Count);
                var c5=newContainer(); var vendor=npc(true,true); var queuedVendor=npc(true,true); var gamepadNpc=npc(false,true); var aiNpc=npc(false,true);
                unitClick.BaseType.GetField("<AiAction>k__BackingField",All).SetValue(aiNpc,blank(native.GetType("Kingmaker.Controllers.Brain.Blueprints.BlueprintAiFollow",true)));
                putSlot(c5,standard,vendor); enqueue(c5,queuedVendor); enqueue(c5,gamepadNpc); enqueue(c5,aiNpc);
                var r5=run(c5,eligible,eligible);
                ok&=r5.Count==3 && interrupted.Count==1 && ReferenceEquals(interrupted[0],vendor) &&
                    queued(c5).Count==1 && ReferenceEquals(queued(c5)[0],aiNpc);
                outcomes.Add("NPC redirect retired="+r5.Count+" queue left="+queued(c5).Count);
                Console.WriteLine("INFO P2 containers: "+string.Join("; ",outcomes.ToArray())+" (native Interrupt is recorded through the interrupt seam: it needs the engine)");
                return ok;
            });
        Check("PRODUCT-EXECUTED the reader keeps the scene's approach loot components Container and the gate Door, and carries the barks and dialogs the rider must reach as objects; the live entry MountedCombatController.ClassifyCarriedInteraction treats a component Unity reports destroyed (these uninitialized objects compare equal to null) as no component, as the 0.2.21 Unity test did: NotInteraction",
            ()=>{
                Func<KmcAuthoredInteraction,string> seam=a=>classify(a,false);
                var loot=narlmarches.Where(a=>a.Class=="Kingmaker.View.MapObjects.LootComponent" && a.Type==1).Select(seam).Distinct().ToList();
                var door=narlmarches.Where(a=>a.Class=="Kingmaker.View.MapObjects.StandardDoor").Select(seam).Distinct().ToList();
                var others=narlmarches.Where(a=>a.Class=="Kingmaker.View.MapObjects.ShowBark" || a.Class=="Kingmaker.View.MapObjects.ShowDialog").Select(seam).Distinct().ToList();
                var live=controller.GetMethod("ClassifyCarriedInteraction",BindingFlags.Static|BindingFlags.NonPublic);
                var destroyed=narlmarches.Where(a=>a.Class=="Kingmaker.View.MapObjects.LootComponent" || isMudleaf(a)).Select(a=>{ var args=build(a,false); return live.Invoke(null,new[]{args[0],args[1]}).ToString(); }).Distinct().ToList();
                Console.WriteLine("INFO loot="+string.Join(",",loot.ToArray())+" door="+string.Join(",",door.ToArray())+" others="+string.Join(",",others.ToArray())+"; live entry on destroyed components="+string.Join(",",destroyed.ToArray()));
                return loot.SequenceEqual(new[]{"Container/ContainerInteraction"}) && door.SequenceEqual(new[]{"Door/None"}) && others.All(x=>x=="Object/ObjectInteraction" || x=="Other/None") && others.Contains("Object/ObjectInteraction") &&
                    destroyed.SequenceEqual(new[]{"NotInteraction"});
            });
        Check("PRODUCT-EXECUTED one eligibility decision lets a new real-time chest or ordinary skill-check order replace the pair's own earlier player travel, with unit and kingdom clicks sharing exactly the same redirect rules",
            ()=>{
                var commandKind=product.GetType("KingmakerMountedCombat.Domain.MountedCarriedCommandKind",true);
                var replaces=policy.GetMethod("ReplacesOwnPlayerTravel"); var newOrder=policy.GetMethod("NewOrderReplacesOwnTravel"); var displaces=policy.GetMethod("NewerOrderDisplacesRiderOrder");
                if(replaces==null || displaces==null) return false;
                var yes=new List<string>(); var ended=new List<string>();
                foreach(var k in Enum.GetValues(commandKind)){ if((bool)replaces.Invoke(null,new[]{k})) yes.Add(k.ToString()); if((bool)displaces.Invoke(null,new[]{k,false,false,false})) ended.Add(k.ToString()); }
                var skill=Enum.Parse(commandKind,"SkillCheckInteraction");
                const string expected="ContainerInteraction,SkillCheckInteraction,UnitInteraction,KingdomInteraction,ObjectInteraction";
                return string.Join(",",yes.ToArray())==expected && string.Join(",",ended.ToArray())==expected &&
                    (bool)newOrder.Invoke(null,new object[]{skill,true,false,true,true,false,true}) && !(bool)newOrder.Invoke(null,new object[]{skill,false,false,true,true,false,true}) &&
                    !(bool)displaces.Invoke(null,new object[]{skill,true,false,false}) && !(bool)displaces.Invoke(null,new object[]{skill,false,false,true});
            });
        Check("PRODUCT-IL the live classifier is the compiled decision and only the rider's own routed ground order reaches the rider: ClassifyCarriedInteraction returns MountedCarriedInteractionClassifier.Classify of the reader's Read; the travel capture uses ReplacesOwnPlayerTravel; the ground-click prefix hands OpenGroundOrder the addressed and the routed unit; ObserveGroundOrderRun ends the rider's displaced slot and queued orders (NewerOrderDisplacesRiderOrder) only for the rider's order rewritten to the mount; an accepted rider-addressed attack (AcceptStockRequest) ends them too; the stick drops only the queued ones, from ContinuousDriveHost.ReleaseRiderHold (reached once the stick command owns the mount's Move slot), never from EndRiderOrdersForContinuousDrive, and there retires the slot orders its takeover captured (CaptureRiderOrdersForStick at the Init prefix through StickCapturesRiderOrder, BindStickCapture after Init, RetireStickCapture at admission); every slot and queue change goes through RetireRiderOrders; the tick decision (TryTickCarriedApproach) classifies from the reader's one read",
            ()=>{
                if(reader==null) return false;
                var live=Body(Method(controller,"ClassifyCarriedInteraction"));
                var capture=Body(Method(controller,"ObserveContainerOrderRun"));
                var observe=Body(Method(controller,"ObserveGroundOrderRun"));
                var displace=Body(Method(controller,"DisplaceRiderObjectOrders"));
                var decide=Body(Method(controller,"DisplacedByNewerOrder"));
                var retireBody=Body(Method(controller,"RetireRiderOrders")); var interruptBody=Body(Method(controller,"InterruptRiderOrder"));
                var captureBody=Body(Method(controller,"CaptureRiderOrdersForStick")); var retireCapture=Body(Method(controller,"RetireStickCapture"));
                var accept=Body(Method(controller,"AcceptStockRequest"));
                var tick=Body(Method(controller,"TryTickCarriedApproach"));
                var relationshipType=product.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true);
                var stickEnd=Body(Method(relationshipType,"EndRiderOrdersForContinuousDrive"));
                var bindDrive=Body(Method(relationshipType,"BindContinuousDrive"));
                var observeDrive=Body(Method(relationshipType,"ObserveContinuousDriveRun")); var releaseDrive=Body(Method(relationshipType,"ReleaseContinuousDrive"));
                var settleDrive=Body(Method(relationshipType,"SettleContinuousDrive")); var forgetDrive=Body(Method(relationshipType.GetNestedType("ContinuousDriveHost",BindingFlags.NonPublic|BindingFlags.Public),"Forget"));
                var stagedOrder=Calls(bindDrive,"MountedCombatController","TakePendingStickOrders").Single()<Calls(bindDrive,"MountedContinuousDriveOwner","Bind").Single() &&
                    Calls(bindDrive,"MountedContinuousDriveOwner","Bind").Single()<Calls(bindDrive,"MountedCombatController","BindStickCapture").Single();
                var settleClears=Body(Method(controller,"DiscardStickCaptureUnlessDriveHolds")).Any(i=>i.Op==OpCodes.Stfld && i.Field!=null && i.Field.Name=="pendingStickOrders");
                var captureStages=captureBody.Any(i=>i.Op==OpCodes.Stfld && i.Field!=null && i.Field.Name=="pendingStickOrders") && Calls(captureBody,"MountedStickOrderCapture","Begin").Count==0;
                var forgetsTravel=Calls(interruptBody,"MountedCombatController","ForgetContainerOrder").Count==1 && Calls(displace,"MountedCombatController","ForgetContainerOrder").Count==1;
                var captureAfterInterrupts=Calls(stickEnd,"MountedCombatController","CaptureRiderOrdersForStick").Single()>Calls(stickEnd,"UnitCommands","InterruptMove").Single();
                var stick=Body(Method(relationshipType.GetNestedType("ContinuousDriveHost",BindingFlags.NonPublic|BindingFlags.Public),"ReleaseRiderHold"));
                var stickCall=Calls(stick,"MountedCombatController","DisplaceRiderObjectOrders"); var stickQueueOnly=stickCall.Count==1 && stickCall[0]>0 && stick[stickCall[0]-1].Op==OpCodes.Ldc_I4_0;
                var open=Method(controller,"OpenGroundOrder");
                var methods=product.GetType("KingmakerMountedCombat.Integration.MountedPatchController",true).GetNestedType("PatchMethods",BindingFlags.NonPublic|BindingFlags.Public);
                var prefix=Body(Method(methods,"GroundCommandPrefix"));
                var flag=observe.Any(i=>i.Field!=null && i.Field.Name=="groundOrderRiderToMount");
                return Calls(live,"MountedCarriedInteractionFactReader","Read").Count==1 && Calls(live,"MountedCarriedInteractionClassifier","Classify").Count==1 &&
                    Calls(capture,"MountedCarriedApproachPolicy","ReplacesOwnPlayerTravel").Count==1 &&
                    open.GetParameters().Length==2 && Calls(prefix,"MountedCombatController","OpenGroundOrder").Count==1 &&
                    flag && Calls(observe,"MountedCombatController","DisplaceRiderObjectOrders").Count==1 &&
                    Calls(decide,"MountedCarriedApproachPolicy","NewerOrderDisplacesRiderOrder").Count==1 &&
                    Calls(displace,"MountedCombatController","RetireRiderOrders").Count==1 && Calls(retireBody,"LinkedList`1","Remove").Count==1 && Calls(interruptBody,"UnitCommand","Interrupt").Count==1 &&
                    Calls(stick,"MountedCombatController","RetireStickCapture").Count==1 && Calls(stickEnd,"MountedCombatController","CaptureRiderOrdersForStick").Count==1 &&
                    Calls(bindDrive,"MountedCombatController","BindStickCapture").Count==1 && Calls(retireCapture,"MountedCombatController","RetireRiderOrders").Count==1 &&
                    Calls(captureBody,"MountedCarriedApproachPolicy","StickCapturesRiderOrder").Count==1 &&
                    Calls(observeDrive,"MountedCombatController","DiscardStickCaptureFor").Count==1 && Calls(releaseDrive,"MountedCombatController","DiscardStickCapture").Count==1 && captureAfterInterrupts &&
                    Calls(settleDrive,"MountedCombatController","DiscardStickCaptureUnlessDriveHolds").Count==1 && stagedOrder && settleClears && captureStages && forgetsTravel && Calls(forgetDrive,"MountedCombatController","DiscardStickCaptureUnlessDriveHolds").Count==1 &&
                    Calls(accept,"MountedCombatController","DisplaceRiderObjectOrders").Count==1 && Calls(stick,"MountedCombatController","DisplaceRiderObjectOrders").Count==1 && stickQueueOnly && Calls(stickEnd,"MountedCombatController","DisplaceRiderObjectOrders").Count==0 &&
                    Calls(tick,"MountedCarriedInteractionFactReader","Read").Count==1 && Calls(tick,"MountedCarriedInteractionClassifier","Classify").Count==1;
            });

        Console.WriteLine("SKILL CHECK APPROACH CONTRACT PASS="+passes+" FAIL="+failures+"; installed-asset, installed-assembly and compiled-product contracts, not native gameplay evidence");
        return failures==0?0:1;
    }
}
'@
try { $kmcCode=[KmcSkillCheckProbe]::Run($kmcManaged,$kmcDataDir,$kmcDll) }
catch { Write-Output $_.Exception.ToString(); exit 1 }
exit $kmcCode
