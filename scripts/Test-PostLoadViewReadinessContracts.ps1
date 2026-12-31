[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release',[string]$ProductDll)
# Known issues S02: premature post-load dismount (view activation timing).
#
# Two groups of contracts, read from IL without launching anything:
#   NATIVE   the installed Assembly-CSharp contracts the recorded ordering rests on: a "sleeping" unit has an inactive
#            view; world-map, kingdom and settlement modes put every unit to sleep; only the Default-family mode
#            controller wakes one; Game.Tick runs no game mode while a loading process is active; OnAreaLoaded neither
#            ticks a mode nor writes the sleeping flag. Together: a party arriving from the world map has inactive
#            views from OnAreaLoaded until the first Default tick after the loader is idle.
#   PRODUCT  the compiled KingmakerMountedCombat.dll: the arrival and in-area restoration read the exact views through
#            one read-only adapter BEFORE their decision and before any attachment, the compiled decisions defer rather
#            than attach, an explicit dismount releases the retained row, and the mounted invariant itself is unchanged.
#            Review R1: the arrival placement of a deferred pair survives the compiled save conversion, codec and load
#            adoption (the build of the reviewed commit f71fabe7 must FAIL these), and nothing else gains one.
# -ProductDll reads another build (for example the build of the commit before this repair, which must FAIL the
# PRODUCT group). Every check runs; the script exits 1 if any failed. This is not native gameplay evidence.
$ErrorActionPreference='Stop'
$kmcRepo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$kmcLab=[IO.Path]::GetFullPath((Join-Path $kmcRepo '../..'))
$kmcLayout=(Get-Content -Raw (Join-Path $kmcLab 'environment-intake.json')|ConvertFrom-Json).requestedLayout
$kmcManaged=Join-Path $kmcLayout.kingmakerInstallDir 'Kingmaker_Data/Managed'
$kmcDll=if($ProductDll){[IO.Path]::GetFullPath($ProductDll)}else{Join-Path $kmcRepo "bin/$Configuration/KingmakerMountedCombat.dll"}
if(-not(Test-Path -LiteralPath $kmcDll -PathType Leaf)){Write-Output "The product build is missing: $kmcDll";exit 1}
Add-Type -TypeDefinition @'
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
public static class KmcPostLoadViewReadinessProbe
{
    private static int passes, failures;
    private static MethodInfo read;
    private const BindingFlags All=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;

    private static void Check(string label, Func<bool> body)
    {
        string detail=null; var ok=false;
        try { ok=body(); }
        catch(Exception error)
        {
            var inner=error is TargetInvocationException && error.InnerException!=null ? error.InnerException : error;
            detail=inner.GetType().Name+": "+inner.Message;
        }
        if(ok){ passes++; Console.WriteLine("PASS "+label); }
        else { failures++; Console.WriteLine("FAIL "+label+(detail!=null?" ["+detail+"]":"")); }
    }

    private sealed class Ins { public OpCode Op; public object Operand; public MethodBase Call; public FieldInfo Field; }

    // A stand-in IModLogger: counts every call and, when asked to, throws from every call.
    private sealed class ProbeLogger : System.Runtime.Remoting.Proxies.RealProxy
    {
        internal int Calls; internal bool Throw;
        internal ProbeLogger(Type type) : base(type) {}
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage message)
        {
            Calls++;
            var call=(System.Runtime.Remoting.Messaging.IMethodCallMessage)message;
            if(Throw) return new System.Runtime.Remoting.Messaging.ReturnMessage(new InvalidOperationException("logger failed"),call);
            return new System.Runtime.Remoting.Messaging.ReturnMessage(null,null,0,call.LogicalCallContext,call);
        }
    }

    private static object Row(Type pairType, string rider, string mount)
    {
        var row=Activator.CreateInstance(pairType,true);
        pairType.GetField("RiderId",All).SetValue(row,rider); pairType.GetField("MountId",All).SetValue(row,mount);
        return row;
    }

    private static object Slot(Type slotType, string actor)
    {
        var slot=Activator.CreateInstance(slotType,true);
        var field=slotType.GetField("ActorId",All);
        if(field!=null) field.SetValue(slot,actor); else slotType.GetProperty("ActorId",All).SetValue(slot,actor,null);
        return slot;
    }

    private static string SlotActor(object slot)
    {
        var field=slot.GetType().GetField("ActorId",All);
        return (string)(field!=null?field.GetValue(slot):slot.GetType().GetProperty("ActorId",All).GetValue(slot,null));
    }

    private static List<Ins> Body(MethodBase method)
    {
        if(method==null) throw new InvalidOperationException("the method does not exist in this build");
        var found=new List<Ins>();
        foreach(var raw in (IEnumerable)read.Invoke(null,new object[]{method,null}))
        {
            var ins=new Ins();
            ins.Op=(OpCode)raw.GetType().GetField("opcode").GetValue(raw);
            ins.Operand=raw.GetType().GetField("operand").GetValue(raw);
            ins.Call=ins.Operand as MethodBase; ins.Field=ins.Operand as FieldInfo;
            found.Add(ins);
        }
        return found;
    }

    private static bool Is(Ins ins, string type, string name)
    {
        return ins.Call!=null && ins.Call.Name==name && (type==null || ins.Call.DeclaringType.Name==type || ins.Call.DeclaringType.FullName==type);
    }

    private static List<int> Find(List<Ins> body, string type, string name)
    {
        var found=new List<int>();
        for(var i=0;i<body.Count;i++) if(Is(body[i],type,name)) found.Add(i);
        return found;
    }

    private static int One(List<Ins> body, string type, string name)
    {
        var found=Find(body,type,name);
        if(found.Count!=1) throw new InvalidOperationException(name+" is referenced "+found.Count+" times, expected once");
        return found[0];
    }

    private static MethodBase Method(Type type, string name, int parameters)
    {
        foreach(var member in type.GetMember(name,MemberTypes.Method|MemberTypes.Constructor,All))
        {
            var method=(MethodBase)member;
            if(parameters<0 || method.GetParameters().Length==parameters) return method;
        }
        return null;
    }

    // The game modes one controller is registered for, read from GameModesFactory.Initialize.
    private static string RegisteredModes(List<Ins> initialize, Type controller, Type modeType)
    {
        for(var i=0;i<initialize.Count;i++)
        {
            if(initialize[i].Op!=OpCodes.Newobj || initialize[i].Call==null || initialize[i].Call.DeclaringType!=controller) continue;
            for(var j=i+1;j<initialize.Count && j<i+12;j++)
            {
                if(Is(initialize[j],"GameModesFactory","Register")) break;
                if(initialize[j].Op!=OpCodes.Ldtoken || initialize[j].Field==null || !Is(initialize[j+1],"RuntimeHelpers","InitializeArray")) continue;
                var count=0;
                for(var k=j-1;k>i;k--) if(initialize[k].Op==OpCodes.Newarr){ count=Constant(initialize[k-1]); break; }
                var values=new int[count];
                System.Runtime.CompilerServices.RuntimeHelpers.InitializeArray(values,initialize[j].Field.FieldHandle);
                var names=new List<string>();
                foreach(var value in values) names.Add(Enum.GetName(modeType,value));
                names.Sort(StringComparer.Ordinal);
                return string.Join(",",names.ToArray());
            }
            throw new InvalidOperationException("the registration of "+controller.Name+" is not a constant mode array");
        }
        throw new InvalidOperationException(controller.Name+" is not registered");
    }

    // Travel-encounter repair: every method of the module whose raw IL calls (call, callvirt or newobj) the given token.
    // A stray byte pattern can only add a caller, so an exact caller set cannot pass by accident.
    private static List<string> Callers(Module module, int token)
    {
        var callers=new List<string>();
        var bytes=BitConverter.GetBytes(token);
        // Review F11: an incomplete enumeration or an unreadable body fails the check instead of hiding a caller.
        var types=module.GetTypes();
        foreach(var type in types)
        {
            foreach(var member in type.GetMembers(All))
            {
                var method=member as MethodBase;
                if(method==null) continue;
                var body=method.GetMethodBody();
                var il=body==null?null:body.GetILAsByteArray();
                if(il==null)
                {
                    if(body!=null || (!method.IsAbstract && (method.GetMethodImplementationFlags()&(MethodImplAttributes.InternalCall|MethodImplAttributes.Runtime))==0 &&
                        (method.Attributes&MethodAttributes.PinvokeImpl)==0))
                        throw new InvalidOperationException("unreadable IL: "+type.FullName+"."+method.Name);
                    continue;
                }
                // call, callvirt, newobj; review R2 F8: and delegate bindings (ldftn FE 06, ldvirtftn FE 07).
                for(var i=0;i+4<il.Length;i++)
                    if(((il[i]==0x28 || il[i]==0x6F || il[i]==0x73) && il[i+1]==bytes[0] && il[i+2]==bytes[1] && il[i+3]==bytes[2] && il[i+4]==bytes[3]) ||
                        (i+5<il.Length && il[i]==0xFE && (il[i+1]==0x06 || il[i+1]==0x07) && il[i+2]==bytes[0] && il[i+3]==bytes[1] && il[i+4]==bytes[2] && il[i+5]==bytes[3]))
                    { callers.Add(type.FullName+"."+method.Name+"#"+method.MetadataToken.ToString("X8")); break; }
            }
        }
        callers.Sort(StringComparer.Ordinal);
        return callers;
    }

    private static int Constant(Ins ins)
    {
        if(ins.Op==OpCodes.Ldc_I4_0) return 0; if(ins.Op==OpCodes.Ldc_I4_1) return 1; if(ins.Op==OpCodes.Ldc_I4_2) return 2;
        if(ins.Op==OpCodes.Ldc_I4_3) return 3; if(ins.Op==OpCodes.Ldc_I4_4) return 4; if(ins.Op==OpCodes.Ldc_I4_5) return 5;
        if(ins.Op==OpCodes.Ldc_I4_6) return 6; if(ins.Op==OpCodes.Ldc_I4_7) return 7; if(ins.Op==OpCodes.Ldc_I4_8) return 8;
        if(ins.Op==OpCodes.Ldc_I4_S || ins.Op==OpCodes.Ldc_I4) return Convert.ToInt32(ins.Operand);
        throw new InvalidOperationException("the array length is not a constant");
    }

    // Detached reader only. The asset is alive and the controller is a mouse. Keep the installed
    // scene getters, normalizer and the complete production BlueprintArea decision executable.
    public static bool DetachedTrue(ref bool __result) { __result=true; return false; }

    public static int Run(string managed, string productPath)
    {
        ResolveEventHandler resolver=(sender,args)=>{
            var leaf=new AssemblyName(args.Name).Name+".dll";
            foreach(var folder in new[]{managed,Path.Combine(managed,"UnityModManager")})
            {
                var dependency=Path.Combine(folder,leaf);
                if(File.Exists(dependency)) return Assembly.LoadFrom(dependency);
            }
            return null;
        };
        AppDomain.CurrentDomain.AssemblyResolve+=resolver;
        var native=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
        var product=Assembly.LoadFrom(productPath);
        Console.WriteLine("INFO product "+productPath+" MVID "+product.ManifestModule.ModuleVersionId);
        var modern=Assembly.LoadFrom(Path.Combine(managed,"UnityModManager/0Harmony.dll"));
        foreach(var method in modern.GetType("HarmonyLib.PatchProcessor",true).GetMethods(BindingFlags.Public|BindingFlags.Static))
            if(method.Name=="GetOriginalInstructions" && method.GetParameters().Length==2 && !method.GetParameters()[1].ParameterType.IsByRef) read=method;
        if(read==null) throw new InvalidOperationException("The installed Harmony instruction reader is unavailable.");

        // ---- NATIVE: the installed engine contracts behind the recorded ordering ----
        Check("NATIVE exact Kingmaker Assembly-CSharp MVID",
            ()=>native.ManifestModule.ModuleVersionId==new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"));
        var unit=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
        var viewBase=native.GetType("Kingmaker.View.EntityViewBase",true);
        var allSleeping=native.GetType("Kingmaker.Controllers.AllUnitsSleepingController",true);
        var sleeping=native.GetType("Kingmaker.Controllers.SleepingUnitsController",true);
        var factory=native.GetType("Kingmaker.GameModes.GameModesFactory",true);
        var modeType=native.GetType("Kingmaker.GameModes.GameModeType",true);
        var game=native.GetType("Kingmaker.Game",true);
        Check("NATIVE UnitEntityData.IsViewActive (060082F4) is false for a unit that is out of the game or sleeping",
            ()=>{
                var getter=unit.GetProperty("IsViewActive",All).GetGetMethod(true);
                var body=Body(getter);
                return getter.MetadataToken==0x060082F4 && One(body,"EntityDataBase","get_IsInGame")<One(body,"UnitEntityData","get_IsSleeping") &&
                    One(body,"UnitEntityData","get_IsSleeping")<One(body,"UnitEntityData","get_IsDeathRevealed");
            });
        Check("NATIVE EntityViewBase.UpdateViewActive (0600176F) sets the view object active exactly as IsViewActive says",
            ()=>{
                var update=Method(viewBase,"UpdateViewActive",0);
                var body=Body(update);
                return update.MetadataToken==0x0600176F && One(body,"EntityDataBase","get_IsViewActive")<One(body,"GameObject","get_activeSelf") &&
                    One(body,"GameObject","get_activeSelf")<One(body,"GameObject","SetActive");
            });
        Check("NATIVE the IsSleeping setter updates the view's activity",
            ()=>Find(Body(unit.GetProperty("IsSleeping",All).GetSetMethod(true)),"EntityViewBase","UpdateViewActive").Count==1);
        Check("NATIVE AllUnitsSleepingController.Tick (06008FE3) puts every unit of the loaded state to sleep",
            ()=>{
                var tick=Method(allSleeping,"Tick",0);
                var body=Body(tick);
                var set=One(body,"UnitEntityData","set_IsSleeping");
                return tick.MetadataToken==0x06008FE3 && body[set-1].Op==OpCodes.Ldc_I4_1 && One(body,null,"get_All")<set;
            });
        Check("NATIVE that controller runs in exactly the GlobalMap, Kingdom and KingdomSettlement game modes",
            ()=>{
                var modes=RegisteredModes(Body(Method(factory,"Initialize",0)),allSleeping,modeType);
                if(modes!="GlobalMap,Kingdom,KingdomSettlement") throw new InvalidOperationException("registered for "+modes);
                return true;
            });
        Check("NATIVE the controller that wakes a unit (SleepingUnitsController) runs in exactly Cutscene, Default, Dialog, Pause and Rest",
            ()=>{
                var modes=RegisteredModes(Body(Method(factory,"Initialize",0)),sleeping,modeType);
                if(modes!="Cutscene,Default,Dialog,Pause,Rest") throw new InvalidOperationException("registered for "+modes);
                var body=Body(Method(sleeping,"Tick",0));
                return One(body,"SleepingUnitsController","ShouldBeSleeping")<One(body,"UnitEntityData","set_IsSleeping");
            });
        Check("NATIVE that controller wakes nothing when its mode starts: Activate is empty, only Tick writes the flag",
            ()=>{
                var activate=Body(Method(sleeping,"Activate",0));
                return activate.Count==1 && activate[0].Op==OpCodes.Ret;
            });
        Check("NATIVE Game.Tick (06000CBA) returns before any game-mode tick while a loading process is active",
            ()=>{
                var tick=Method(game,"Tick",0);
                var body=Body(tick);
                var loading=Find(body,"LoadingProcess","get_IsLoadingInProcess")[0];
                var firstReturn=-1;
                for(var i=0;i<body.Count;i++) if(body[i].Op==OpCodes.Ret){ firstReturn=i; break; }
                var modeTick=One(body,"GameMode","Tick");
                return tick.MetadataToken==0x06000CBA && loading==1 && (body[2].Op==OpCodes.Brfalse_S || body[2].Op==OpCodes.Brfalse) &&
                    loading<firstReturn && firstReturn<modeTick;
            });
        Check("NATIVE Game.OnAreaLoaded (06000CD7) starts the arrival mode but ticks no mode and never writes the sleeping flag",
            ()=>{
                var loaded=native.ManifestModule.ResolveMethod(0x06000CD7);
                var body=Body(loaded);
                return loaded.Name=="OnAreaLoaded" && Find(body,"Game","StartMode").Count==1 && Find(body,"GameMode","Tick").Count==0 &&
                    Find(body,"UnitEntityData","set_IsSleeping").Count==0 && Find(body,null,"UpdateViewActive").Count==0;
            });

        // ---- NATIVE TRAVEL: the installed order behind the travel-encounter repair ----
        var combatJoin=native.GetType("Kingmaker.Controllers.Combat.UnitCombatJoinController",true);
        var encounterInitializer=native.GetType("Kingmaker.Globalmap.CombatEncounterInitializer",true);
        Check("NATIVE TRAVEL UnitEntityData.JoinCombat (06008355) has one caller, UnitCombatJoinController.TickUnit (06009361), whose one caller is Tick (06009360)",
            ()=>{
                var join=native.ManifestModule.ResolveMethod(0x06008355);
                var tickUnit=native.ManifestModule.ResolveMethod(0x06009361);
                var tick=native.ManifestModule.ResolveMethod(0x06009360);
                if(join.Name!="JoinCombat" || join.DeclaringType!=unit || tickUnit.Name!="TickUnit" || tickUnit.DeclaringType!=combatJoin ||
                    tick.Name!="Tick" || tick.DeclaringType!=combatJoin) throw new InvalidOperationException("the pinned tokens moved");
                var joinCallers=string.Join(",",Callers(native.ManifestModule,0x06008355).ToArray());
                var tickUnitCallers=string.Join(",",Callers(native.ManifestModule,0x06009361).ToArray());
                if(joinCallers!="Kingmaker.Controllers.Combat.UnitCombatJoinController.TickUnit#06009361") throw new InvalidOperationException("JoinCombat callers: "+joinCallers);
                if(tickUnitCallers!="Kingmaker.Controllers.Combat.UnitCombatJoinController.Tick#06009360") throw new InvalidOperationException("TickUnit callers: "+tickUnitCallers);
                return true;
            });
        Check("NATIVE TRAVEL UnitCombatState.JoinCombat, which enrols a unit, is called only by UnitEntityData.JoinCombat in the game assembly",
            ()=>{
                var state=native.GetType("Kingmaker.Controllers.Combat.UnitCombatState",true);
                var enrol=Method(state,"JoinCombat",0);
                var callers=string.Join(",",Callers(native.ManifestModule,enrol.MetadataToken).ToArray());
                if(callers!="Kingmaker.EntitySystem.Entities.UnitEntityData.JoinCombat#06008355") throw new InvalidOperationException("callers: "+callers);
                return true;
            });
        Check("NATIVE TRAVEL the combat-join controller runs in exactly Default, and is registered after the waking controller, so it ticks after it in each Default GameMode.Tick",
            ()=>{
                var initialize=Body(Method(factory,"Initialize",0));
                // A one-mode registration is a one-element array stored element by element: newarr, dup, 0, mode, stelem.
                var modes="";
                for(var i=0;i<initialize.Count;i++)
                {
                    if(initialize[i].Op!=OpCodes.Newobj || initialize[i].Call==null || initialize[i].Call.DeclaringType!=combatJoin) continue;
                    if(Constant(initialize[i+1])!=1 || initialize[i+2].Op!=OpCodes.Newarr || initialize[i+3].Op!=OpCodes.Dup ||
                        Constant(initialize[i+4])!=0 || initialize[i+6].Op!=OpCodes.Stelem_I4 || !Is(initialize[i+7],"GameModesFactory","Register"))
                        throw new InvalidOperationException("the registration of the combat-join controller is not one constant mode");
                    modes+=Enum.GetName(modeType,Constant(initialize[i+5]));
                }
                if(modes!="Default") throw new InvalidOperationException("registered for "+modes);
                int wake=-1, join=-1;
                for(var i=0;i<initialize.Count;i++)
                    if(initialize[i].Op==OpCodes.Newobj && initialize[i].Call!=null)
                    {
                        if(initialize[i].Call.DeclaringType==sleeping) wake=i;
                        if(initialize[i].Call.DeclaringType==combatJoin) join=i;
                    }
                // Register appends; Create keeps that order (a Where over the list, no ordering); GameMode.Tick walks the array.
                var register=Body(Method(factory,"Register",2));
                var create=Body(Method(factory,"Create",1));
                var modeTick=Body(Method(native.GetType("Kingmaker.GameModes.GameMode",true),"Tick",0));
                foreach(var ins in create)
                    if(ins.Call!=null && (ins.Call.Name.StartsWith("OrderBy",StringComparison.Ordinal) || ins.Call.Name=="Reverse" || ins.Call.Name.StartsWith("ThenBy",StringComparison.Ordinal)))
                        throw new InvalidOperationException("Create reorders the controllers");
                // Review R2 F8: GameMode.Tick walks the array forward: index from 0, step +1, bound by the length, no subtraction.
                var ldelem=false; var add=false; var sub=false; var ldlen=false; var zero=false;
                for(var i=0;i<modeTick.Count;i++)
                {
                    var op=modeTick[i].Op;
                    if(op==OpCodes.Ldelem_Ref) ldelem=true; if(op==OpCodes.Add) add=true; if(op==OpCodes.Sub) sub=true; if(op==OpCodes.Ldlen) ldlen=true;
                    if(op==OpCodes.Ldc_I4_0 && i+1<modeTick.Count && modeTick[i+1].Op.Name.StartsWith("stloc",StringComparison.Ordinal)) zero=true;
                }
                if(!(add && ldlen && zero) || sub) throw new InvalidOperationException("GameMode.Tick does not walk its controllers forward");
                return wake>=0 && join>wake && Find(register,null,"Add").Count==1 && Find(create,"Enumerable","Where").Count==1 &&
                    ldelem && One(modeTick,"IController","Tick")>0;
            });
        Check("NATIVE TRAVEL a randomized encounter loads its area through Game.LoadArea(enter point, mode) and only then subscribes its initializer",
            ()=>{
                var rules=native.GetType("Kingmaker.Globalmap.GlobalMapRules",true);
                var enter=Body(Method(rules,"EnterEncounter",0));
                var loads=Find(enter,"Game","LoadArea");
                var subscribe=One(enter,"CombatEncounterInitializer","InitializeOnAreaLoaded");
                return loads.Count==2 && loads[1]<subscribe;
            });
        Check("NATIVE TRAVEL Game.OnAreaLoaded (06000CD7) seeds a failed avoidance as enemy memory only (StartCombatIfNeeded adds to memory, enrols nobody)",
            ()=>{
                var loaded=Body(native.ManifestModule.ResolveMethod(0x06000CD7));
                var start=Body(Method(encounterInitializer,"StartCombatIfNeeded",0));
                return One(loaded,"CombatEncounterInitializer","StartCombatIfNeeded")>One(loaded,"Game","StartMode") &&
                    Find(start,"UnitMemoryController","AddToMemory").Count==1 && Find(start,null,"JoinCombat").Count==0 &&
                    Find(start,null,"get_AvoidanceCheckResult").Count==1;
            });

        // ---- PRODUCT: the compiled mod ----
        var runtime=product.GetType("KingmakerMountedCombat.Integration.KingmakerMountedPairRuntime",true);
        var persistence=product.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true);
        var relationship=product.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true);
        var intent=product.GetType("KingmakerMountedCombat.Domain.MountedRetainedIntentPolicy",true);
        const string Adapter="RestoreViewReadinessRefusal";
        Check("PRODUCT the restore view adapter only reads: the exact views' activity and the native party selector, as the invariant does, into the readiness policy",
            ()=>{
                var body=Body(Method(runtime,Adapter,3));
                var allowed=new HashSet<string>(StringComparer.Ordinal){"get_View","op_Inequality","op_Equality","op_Implicit","get_gameObject",
                    "get_activeSelf","get_activeInHierarchy","Concat","ToString","Refusal","get_Instance","get_UI","get_Canvas","get_GroupManager"};
                foreach(var ins in body)
                {
                    if(ins.Call!=null && !allowed.Contains(ins.Call.Name)) throw new InvalidOperationException("unexpected call "+ins.Call.DeclaringType.Name+"."+ins.Call.Name);
                    if(ins.Op==OpCodes.Stfld || ins.Op==OpCodes.Stsfld) throw new InvalidOperationException("the adapter writes a field");
                }
                // The selector is a member of the native UI canvas (a field or a property, whichever the build has).
                var selector=0;
                foreach(var ins in body) if((ins.Field!=null && ins.Field.Name=="GroupManager") || (ins.Call!=null && ins.Call.Name=="get_GroupManager")) selector++;
                // Two unit views and the selector object, each read for activeSelf and activeInHierarchy.
                return Find(body,"GameObject","get_activeSelf").Count==3 && Find(body,"GameObject","get_activeInHierarchy").Count==3 &&
                    Find(body,"GameObject","SetActive").Count==0 && selector==1 &&
                    One(body,"MountedRestoreViewReadinessPolicy","Refusal")>Find(body,"GameObject","get_activeInHierarchy")[2];
            });        Check("PRODUCT the arrival restoration reads the views before each arrival decision, and decides before any ownership import or attachment",
            ()=>{
                var body=Body(Method(persistence,"RestoreAreaPair",0));
                var reads=Find(body,"KingmakerMountedPairRuntime",Adapter);
                if(reads.Count!=2) throw new InvalidOperationException("the views are read "+reads.Count+" times, expected once per arrival decision");
                var carried=One(body,"MountedRetainedIntentPolicy","DecideCarriedArrival");
                var departing=One(body,"MountedRetainedIntentPolicy","DecideDepartingArrival");
                if(!(reads[0]<carried && carried<reads[1] && reads[1]<departing)) throw new InvalidOperationException("the views are not read before their decisions");
                var attachments=0;
                foreach(var name in new[]{"RestoreRetainedPair","RestoreSavedPair","ImportSavedOwnership","RestoreParticipation"})
                    foreach(var index in Find(body,null,name))
                    {
                        attachments++;
                        if(index<departing) throw new InvalidOperationException(name+" precedes the arrival decisions");
                    }
                // Each deferral records the arrival placement (two call sites: carried and departing).
                return attachments>=4 && Find(body,"MountedPersistenceService","MarkArrivalDeferred").Count==2;
            });
        Check("PRODUCT the in-area retry waits for settled play, reads the views at every evaluation, then decides, then attaches",
            ()=>{
                var body=Body(Method(persistence,"RestoreRetainedIntentCore",1));
                var decide=One(body,"MountedRetainedIntentPolicy","Decide");
                var settled=One(body,"MountedRetainedIntentPolicy","Settled");
                var views=One(body,"KingmakerMountedPairRuntime",Adapter);
                var patience=One(body,"MountedRetainedIntentPolicy","PatienceExpired");
                var pair=One(body,"MountedRetainedIntentPolicy","DecidePair");
                var attach=One(body,"MountedPersistenceService","RestoreRetainedPair");
                // Review R1: the placement is judged from the row's recorded arrival placement.
                var placement=One(body,"MountedRetainedIntentPolicy","StandsAtArrivalPlacement");
                return decide<settled && settled<views && views<pair && patience<pair && placement<pair && pair<attach;
            });
        Check("PRODUCT an explicit dismount is delivered to the retained custody: the world constructor subscribes the pair-dismount notification",
            ()=>{
                MethodBase constructor=null;
                foreach(var candidate in persistence.GetConstructors(All))
                    if(candidate.GetParameters().Length==3 && candidate.GetParameters()[0].ParameterType.Name=="MountedWorldService") constructor=candidate;
                var body=Body(constructor);
                return One(body,"MountedPersistenceService","ObservePairDismounting")<One(body,"MountedWorldService","add_PairDismounting");
            });
        Check("PRODUCT that notification consults the explicit-dismount policy before it releases anything",
            ()=>{
                var body=Body(Method(persistence,"ObservePairDismounting",2));
                return One(body,"MountedRetainedIntentPolicy","ReleasedByDismount")<One(body,"MountedPersistenceService","ReleaseRetainedPair");
            });
        // The actual compiled release and notification, driven on a detached service with real custody rows.
        var transferType=persistence.GetNestedType("AreaTransfer",BindingFlags.NonPublic);
        var pairType=persistence.GetNestedType("AreaPair",BindingFlags.NonPublic);
        Check("NATIVE kingdom entry and return use LoadArea and both UI scene aliases normalize to their platform scenes",
            ()=>{
                var helper=native.GetType("Kingmaker.Designers.GameHelper",true);
                var scenes=native.GetType("Kingmaker.SceneName",true);
                var normalize=Body(Method(scenes,"GetCustomUIName",1));
                var names=new HashSet<string>();
                foreach(var ins in normalize) if(ins.Op==OpCodes.Ldstr) names.Add((string)ins.Operand);
                return One(Body(Method(helper,"EnterKingdomArea",1)),"Game","LoadArea")>=0 &&
                    One(Body(Method(helper,"LeaveKingdomArea",0)),"Game","LoadArea")>=0 &&
                    names.IsSupersetOf(new[]{"UI_Kingdom_Scene","UI_Kingdom_Scene_Console","CityBuilderUI","UI_CityBuilder_Scene_Console"}) &&
                    One(normalize,"SceneName","get_KingdomUi")>=0 && One(normalize,"SceneName","get_CityBuilderUi")>=0;
            });
        Check("PRODUCT area admission uses normalized kingdom and settlement scenes, with retention before local lookup and hold during retries",
            ()=>{
                var route=Body(Method(persistence,"NonPhysicalDestination",1));
                var arrival=Body(Method(persistence,"RestoreAreaPair",0));
                var retain=One(arrival,"MountedPersistenceService","TryRetainNonPhysicalArrival");
                var retryBody=Body(Method(persistence,"RestoreRetainedIntentCore",1));
                var stateRead=arrival.FindIndex(i=>i.Op==OpCodes.Ldfld && i.Field!=null && i.Field.DeclaringType==game && i.Field.Name=="State");
                return route.Exists(i=>i.Field!=null && i.Field.Name=="HasCustomUI") &&
                    One(route,"SceneName","GetCustomUIName")<One(route,"MountedRetainedIntentPolicy","IsKingdomArea") &&
                    One(route,"SceneName","get_KingdomUi")>=0 && One(route,"SceneName","get_CityBuilderUi")>=0 &&
                    One(Body(Method(persistence,"BeginAreaTransition",4)),"MountedPersistenceService","NonPhysicalDestination")>=0 &&
                    One(arrival,"MountedAreaTransferLifecycle","BeginRestore")<retain && retain<stateRead &&
                    retain<One(arrival,"GameMountedRelationshipService","RestoreSavedPair") &&
                    One(retryBody,"MountedPersistenceService","NonPhysicalDestination")<One(retryBody,"MountedRetainedIntentPolicy","Decide");
            });
        Check("PRODUCT the completed selected world seeds its archive before a second save or departure can capture or release placement",
            ()=>{
                var begin=Body(Method(persistence,"BeginAreaTransition",4));
                var seed=One(begin,"MountedPersistenceService","EnsureLoadedPlacement");
                var header=Body(Method(persistence,"CaptureNativeHeader",2));
                var beforeSave=One(header,"MountedPersistenceService","EnsureLoadedPlacement");
                var ensure=Body(Method(persistence,"EnsureLoadedPlacement",1));
                var apply=One(ensure,"NativeMountedControlService","SeedLoadedPlacement");
                var clear=begin.FindIndex(i=>i.Op==OpCodes.Stfld && i.Field!=null && i.Field.Name=="presentationPending");
                var controlsType=product.GetType("KingmakerMountedCombat.Integration.NativeMountedControlService",true);
                var adapter=Body(Method(controlsType,"SeedLoadedPlacement",3));
                return One(ensure,null,"CanPresent")<apply && One(ensure,null,"get_RestorableArchive")<apply &&
                    ensure.FindIndex(i=>i.Op==OpCodes.Stfld && i.Field!=null && i.Field.Name=="PlacementSeeded")>apply &&
                    Find(header,"NativeMountedSaveFormat","CaptureOrPreserve").Count==2 &&
                    beforeSave<Find(header,"NativeMountedSaveFormat","CaptureOrPreserve")[0] &&
                    seed<clear && seed<One(begin,null,"ClearArchiveRestoration") &&
                    seed<One(begin,null,"CapturePersistentSlots") && One(adapter,null,"PlacementRows")<One(adapter,null,"SeedLoadedPlacement") &&
                    Find(adapter,null,"Update").Count==0;
            });
        object kingdomDestination=null;
        Check("PRODUCT raw kingdom and settlement scenes enter management and hold through Default, map travels and local areas remain physical",
            ()=>{
                const string id="KingmakerMountedCombat.DetachedManagementScenes";
                var harmony=modern.GetType("HarmonyLib.Harmony",true);
                var patcher=Activator.CreateInstance(harmony,new object[]{id});
                var prefix=Activator.CreateInstance(modern.GetType("HarmonyLib.HarmonyMethod",true),
                    new object[]{typeof(KmcPostLoadViewReadinessProbe).GetMethod("DetachedTrue")});
                var areaType=native.GetType("Kingmaker.Blueprints.Area.BlueprintArea",true);
                var unity=areaType;
                while(unity.FullName!="UnityEngine.Object") unity=unity.BaseType;
                try
                {
                    foreach(var getter in new[]{Method(native.GetType("Kingmaker.SceneName",true),"get_PC",0),Method(unity,"IsNativeObjectAlive",1)})
                        harmony.GetMethod("Patch").Invoke(patcher,new object[]{getter,prefix,null,null,null});
                    var route=Method(persistence,"NonPhysicalDestination",1);
                    Func<bool,string,object> classify=(custom,raw)=>{
                        var area=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(areaType);
                        var scene=areaType.GetField("CustomUIScene",All);
                        var reference=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(scene.FieldType);
                        scene.FieldType.GetField("m_SceneName",All).SetValue(reference,raw);
                        scene.SetValue(area,reference);
                        areaType.GetField("HasCustomUI",All).SetValue(area,custom);
                        var result=route.Invoke(null,new[]{area});
                        Console.WriteLine("INFO custom="+custom+" scene="+raw+" destination="+(result??"physical"));
                        return result;
                    };
                    foreach(var raw in new[]{"UI_Kingdom_Scene_Console","CityBuilderUI","UI_Kingdom_Scene","UI_CityBuilder_Scene_Console"})
                    {
                        var result=classify(true,raw);
                        if(Convert.ToString(result)!="KingdomManagement") return false;
                        var managementRetry=Method(intent,"Decide",9).Invoke(null,new object[]{result,true,false,result!=null,"Default",false,false,false,false});
                        if(managementRetry.ToString()!="Hold") return false;
                        if(raw=="UI_Kingdom_Scene_Console") kingdomDestination=result;
                    }
                    return Convert.ToString(classify(true,"UI_Globalmap_Scene"))=="WorldMapTravel" &&
                        classify(false,"CityBuilderUI")==null && classify(false,null)==null &&
                        classify(true,"UI_Kingdom_Scene_extra")==null && classify(true,null)==null;
                }
                finally { harmony.GetMethod("UnpatchAll").Invoke(patcher,new object[]{id}); }
            });
        Check("PRODUCT a direct rider and a carried pair cross management with exact owners, participation and controls, no unrelated slot or fresh travel, local placement stays physical",
            ()=>{
                var method=Method(persistence,"TryRetainNonPhysicalArrival",1);
                if(method==null) return false;
                var service=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(persistence);
                var transfer=Activator.CreateInstance(transferType,true);
                var source=persistence.GetField("areaTransfer",All);
                var held=persistence.GetField("retainedIntent",All);
                var destination=transferType.GetField("NonPhysicalDestination",All);
                var kind=transferType.GetField("CarriedKind",All);
                var world=new WeakReference(new object());
                transferType.GetField("World",All).SetValue(transfer,world);
                transferType.GetField("CampaignId",All).SetValue(transfer,"campaign");
                transferType.GetField("AreaId",All).SetValue(transfer,"management");
                kind.SetValue(transfer,Enum.Parse(kind.FieldType,"WorldMapTravel"));
                source.SetValue(service,transfer);
                if((bool)method.Invoke(service,new[]{transfer}) || source.GetValue(service)!=transfer || held.GetValue(service)!=null) return false;
                if(kingdomDestination==null) return false;
                destination.SetValue(transfer,kingdomDestination);
                var a=Row(pairType,"r1","m1"); var b=Row(pairType,"r2","m2");
                var participation=pairType.GetField("Participation",All);
                var state=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(participation.FieldType);
                participation.SetValue(a,state);
                pairType.GetField("OwnerId",All).SetValue(a,"owner");
                pairType.GetField("Generation",All).SetValue(a,8L);
                pairType.GetField("RodeMounted",All).SetValue(a,true);
                pairType.GetField("Carried",All).SetValue(b,true);
                pairType.GetField("FreshTravelTransfer",All).SetValue(b,12L);
                var pairs=transferType.GetField("Pairs",All);
                var rows=Array.CreateInstance(pairType,2); rows.SetValue(a,0); rows.SetValue(b,1); pairs.SetValue(transfer,rows);
                var slotsField=transferType.GetField("Slots",All);
                var slotType=slotsField.FieldType.GetElementType();
                var slots=Array.CreateInstance(slotType,3);
                slots.SetValue(Slot(slotType,"r1"),0); slots.SetValue(Slot(slotType,"other"),1); slots.SetValue(Slot(slotType,"m2"),2);
                slotsField.SetValue(transfer,slots);
                if(!(bool)method.Invoke(service,new[]{transfer})) return false;
                var custody=held.GetValue(service);
                var kept=(Array)pairs.GetValue(custody); var controls=(Array)slotsField.GetValue(custody);
                var first=kept.GetValue(0); var second=kept.GetValue(1);
                return source.GetValue(service)==null && persistence.GetField("areaRestoreFailure",All).GetValue(service)==null &&
                    persistence.GetField("retainedIntentKind",All).GetValue(service).ToString()=="KingdomManagement" &&
                    transferType.GetField("World",All).GetValue(custody)==world && (string)transferType.GetField("CampaignId",All).GetValue(custody)=="campaign" &&
                    kept.Length==2 && first!=a && second!=b && (bool)pairType.GetField("Carried",All).GetValue(first) &&
                    (bool)pairType.GetField("Carried",All).GetValue(second) && (bool)pairType.GetField("RodeMounted",All).GetValue(first) &&
                    !(bool)pairType.GetField("RodeMounted",All).GetValue(second) && (long)pairType.GetField("FreshTravelTransfer",All).GetValue(second)==-1L &&
                    (string)pairType.GetField("OwnerId",All).GetValue(first)=="owner" && (long)pairType.GetField("Generation",All).GetValue(first)==8L &&
                    participation.GetValue(first)==state && controls.Length==2 && controls.GetValue(0)==slots.GetValue(0) && controls.GetValue(1)==slots.GetValue(2);
            });
        var loggerType=product.GetType("KingmakerMountedCombat.Logging.IModLogger",true);
        var triggerType=product.GetType("KingmakerMountedCombat.Domain.CleanupTrigger",true);
        var handler=Method(persistence,"ObservePairDismounting",2);
        var release=Method(persistence,"ReleaseRetainedPair",3);
        Check("PRODUCT the compiled release drops exactly the rows and control rows that share an actor with the dismounted pair, and ends an emptied custody",
            ()=>{
                var slotType=transferType.GetField("Slots",All).FieldType.GetElementType();
                var service=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(persistence);
                var log=new ProbeLogger(loggerType);
                persistence.GetField("logger",All).SetValue(service,log.GetTransparentProxy());
                var custody=Activator.CreateInstance(transferType,true);
                var rows=Array.CreateInstance(pairType,3);
                rows.SetValue(Row(pairType,"r1","m1"),0); rows.SetValue(Row(pairType,"r2","m2"),1); rows.SetValue(Row(pairType,"r3","m3"),2);
                var slots=Array.CreateInstance(slotType,3);
                slots.SetValue(Slot(slotType,"r1"),0); slots.SetValue(Slot(slotType,"m2"),1); slots.SetValue(Slot(slotType,"r3"),2);
                transferType.GetField("Pairs",All).SetValue(custody,rows); transferType.GetField("Slots",All).SetValue(custody,slots);
                var held=persistence.GetField("retainedIntent",All);
                held.SetValue(service,custody);
                Func<string> remaining=()=>{
                    var list=new List<string>();
                    foreach(var row in (Array)transferType.GetField("Pairs",All).GetValue(custody)) list.Add((string)pairType.GetField("RiderId",All).GetValue(row));
                    foreach(var slot in (Array)transferType.GetField("Slots",All).GetValue(custody)) list.Add("slot:"+SlotActor(slot));
                    return string.Join(",",list.ToArray());
                };
                // A pair that shares nothing, and an unknown pair, release nothing.
                release.Invoke(service,new object[]{"r9","m9","probe"}); release.Invoke(service,new object[]{null,null,"probe"});
                if(remaining()!="r1,r2,r3,slot:r1,slot:m2,slot:r3" || log.Calls!=0) throw new InvalidOperationException("an unrelated pair released rows: "+remaining());
                // The rider of one row.
                release.Invoke(service,new object[]{"r1","m1","probe"});
                if(remaining()!="r2,r3,slot:m2,slot:r3" || held.GetValue(service)!=custody) throw new InvalidOperationException("after r1/m1: "+remaining());
                // Only the mount is shared (the rider now rides something else): still that pair's row.
                release.Invoke(service,new object[]{"x","m2","probe"});
                if(remaining()!="r3,slot:r3" || held.GetValue(service)!=custody) throw new InvalidOperationException("after x/m2: "+remaining());
                // The notification itself: a non-explicit trigger releases nothing; nothing is released for an owner without a pair.
                handler.Invoke(service,new object[]{null,Enum.Parse(triggerType,"AreaSuspension")});
                handler.Invoke(service,new object[]{null,Enum.Parse(triggerType,"Manual")});
                if(remaining()!="r3,slot:r3") throw new InvalidOperationException("the notification released a row without a matching pair: "+remaining());
                release.Invoke(service,new object[]{"r3","m3","probe"});
                return held.GetValue(service)==null && (int)persistence.GetProperty("RetainedExplicitReleaseCount",All).GetValue(service,null)==3 &&
                    (int)persistence.GetProperty("RetainedDropCount",All).GetValue(service,null)==3 && log.Calls==3;
            });
        Check("PRODUCT a failure inside that release, with a logger that also throws, never escapes the dismount notification",
            ()=>{
                var service=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(persistence);
                var log=new ProbeLogger(loggerType); log.Throw=true;
                persistence.GetField("logger",All).SetValue(service,log.GetTransparentProxy());
                // Custody whose rows cannot be read: the release throws inside the notification.
                var broken=Activator.CreateInstance(transferType,true);
                transferType.GetField("Pairs",All).SetValue(broken,null);
                persistence.GetField("retainedIntent",All).SetValue(service,broken);
                handler.Invoke(service,new object[]{null,Enum.Parse(triggerType,"Manual")});
                if(log.Calls!=1) throw new InvalidOperationException("the failure did not reach the throwing logger ("+log.Calls+" calls)");
                // And a release whose own log line throws is still a completed release.
                var custody=Activator.CreateInstance(transferType,true);
                var rows=Array.CreateInstance(pairType,1); rows.SetValue(Row(pairType,"r1","m1"),0);
                transferType.GetField("Pairs",All).SetValue(custody,rows);
                transferType.GetField("Slots",All).SetValue(custody,Array.CreateInstance(transferType.GetField("Slots",All).FieldType.GetElementType(),0));
                persistence.GetField("retainedIntent",All).SetValue(service,custody);
                try { release.Invoke(service,new object[]{"r1","m1","probe"}); } catch(TargetInvocationException) { }
                return persistence.GetField("retainedIntent",All).GetValue(service)==null;
            });        Check("PRODUCT the mounted invariant is unchanged: it still judges view activity through MountedViewActivityPolicy and has no readiness allowance",
            ()=>{
                var invariant=Body(Method(runtime,"ValidateMountedInvariants",1));
                var validate=Body(Method(relationship,"ValidateActivePair",0));
                foreach(var body in new[]{invariant,validate})
                    foreach(var ins in body)
                        if(ins.Call!=null && (ins.Call.Name==Adapter || ins.Call.DeclaringType.Name=="MountedRestoreViewReadinessPolicy" ||
                            ins.Call.DeclaringType.Name=="MountedRetainedIntentPolicy"))
                            throw new InvalidOperationException("the invariant consults the restoration readiness");
                return One(invariant,"MountedViewActivityPolicy","IsAdmissible")>Find(invariant,"GameObject","get_activeInHierarchy")[1] &&
                    Find(invariant,"GameObject","get_activeSelf").Count>=2 &&
                    One(validate,"KingmakerMountedPairRuntime","ValidateMountedInvariants")<Find(validate,"GameMountedRelationshipService","Dismount")[0];
            });
        Check("PRODUCT compiled decisions: inactive views are not ready, and an eligible pair with such views is retained or deferred, never restored",
            ()=>{
                var readiness=product.GetType("KingmakerMountedCombat.Domain.MountedRestoreViewReadinessPolicy",true);
                var notReady=(string)readiness.GetField("NotReady").GetValue(null);
                var refusal=readiness.GetMethod("Refusal");
                if(refusal.Invoke(null,new object[]{true,true,true,true,false})!=null) throw new InvalidOperationException("active views are refused");
                foreach(var observation in new[]{new object[]{false,false,false,false,false},new object[]{false,true,true,true,false},new object[]{true,false,true,true,false},
                    new object[]{true,true,false,true,false},new object[]{true,true,true,false,false}})
                    if((string)refusal.Invoke(null,observation)!=notReady) throw new InvalidOperationException("an inactive view is ready");
                // The invariant's own Default-mode allowance: under the native party selector the invariant keeps the pair.
                if(refusal.Invoke(null,new object[]{false,false,false,false,true})!=null) throw new InvalidOperationException("readiness differs from the invariant under the party selector");
                var carried=intent.GetMethod("DecideCarriedArrival");
                var departing=intent.GetMethod("DecideDepartingArrival");
                var pair=intent.GetMethod("DecidePair");
                var regroup=Enum.Parse(pair.GetParameters()[10].ParameterType,"Unavailable");
                Func<bool,string,float,bool,string> decidePair=(expired,views,separation,arrival)=>
                    pair.Invoke(null,new object[]{true,true,false,false,null,separation,6f,true,expired,false,regroup,false,views,arrival}).ToString();
                var placement=intent.GetMethod("ArrivalPlacementHeld");
                return carried.Invoke(null,new object[]{false,true,true,false,null,false,notReady}).ToString()=="Retain" &&
                    carried.Invoke(null,new object[]{false,true,true,false,null,false,null}).ToString()=="Restore" &&
                    departing.Invoke(null,new object[]{null,false,notReady}).ToString()=="Defer" &&
                    departing.Invoke(null,new object[]{null,false,null}).ToString()=="Restore" &&
                    departing.Invoke(null,new object[]{"refused",false,notReady}).ToString()=="Fail" &&
                    decidePair(false,notReady,1f,false)=="Retry" && decidePair(true,notReady,1f,false)=="Drop" && decidePair(false,null,1f,false)=="Restore" &&
                    // The untouched arrival placement keeps its own geometry; a relocated pair does not.
                    decidePair(false,null,9f,true)=="Restore" && decidePair(false,null,9f,false)=="Drop" && decidePair(false,notReady,9f,true)=="Retry" &&
                    (bool)placement.Invoke(null,new object[]{true,0.1f,0f}) && !(bool)placement.Invoke(null,new object[]{true,0.2f,0f}) &&
                    !(bool)placement.Invoke(null,new object[]{false,0f,0f});
            });        Check("PRODUCT compiled bounds: five settled frames and 0.3 s before a restoration, ten seconds of patience, and only a Manual dismount releases",
            ()=>{
                var trigger=product.GetType("KingmakerMountedCombat.Domain.CleanupTrigger",true);
                var released=intent.GetMethod("ReleasedByDismount");
                foreach(var value in Enum.GetValues(trigger))
                    if((bool)released.Invoke(null,new object[]{value})!=(value.ToString()=="Manual")) throw new InvalidOperationException(value+" is misjudged");
                var settled=intent.GetMethod("Settled"); var patience=intent.GetMethod("PatienceExpired");
                return (bool)settled.Invoke(null,new object[]{5,0.3f}) && !(bool)settled.Invoke(null,new object[]{4,9f}) && !(bool)settled.Invoke(null,new object[]{9,0.29f}) &&
                    (bool)patience.Invoke(null,new object[]{0f,10.01f}) && !(bool)patience.Invoke(null,new object[]{0f,10f}) && !(bool)patience.Invoke(null,new object[]{-1f,999f});
            });

        // ---- PRODUCT, review R1: a deferred pair's arrival placement through a save and its load ----
        // The compiled conversions themselves, driven detached: custody row -> save row (ToRecords) -> member text
        // (the capture conversion and codec) -> decoded record -> adopted rows -> custody row (ToAdoptedPairs).
        var pairRecord=product.GetType("KingmakerMountedCombat.Domain.MountedRetainedIntentPairRecord",true);
        var intentRecord=product.GetType("KingmakerMountedCombat.Domain.MountedRetainedIntentRecord",true);
        var capture=product.GetType("KingmakerMountedCombat.Domain.MountedRetainedIntentCapture",true);
        var kindType=product.GetType("KingmakerMountedCombat.Domain.MountedRetainedIntentKind",true);
        var adoption=product.GetType("KingmakerMountedCombat.Domain.MountedRetainedIntentAdoption",false);
        var placementType=product.GetType("KingmakerMountedCombat.Domain.MountedRetainedArrivalPlacement",false);
        const string SavedCampaign="f7e1c1a8-2b7d-4a55-9c3e-5d1b0a6e4f21", SavedArea="0123456789abcdef0123456789abcdef";
        const string SavedRider="11111111-2222-3333-4444-555555555555", SavedMount="66666666-7777-8888-9999-aaaaaaaaaaaa";
        const string SavedOwner="aaaaaaaabbbbccccddddeeeeeeeeeeee", SavedProfile="medium-humanoid-horse-v1";
        const string VersionOne="KMC-RETAINED-INTENT 1\ncampaign "+SavedCampaign+"\narea "+SavedArea+"\ntime 42\nkind WorldMapTravel\npair "+
            SavedRider+" "+SavedMount+" "+SavedProfile+" "+SavedOwner+" 3\n";
        // A custody row of a retained pair. With an area: deferred at a nine-metre arrival placement observed there.
        Func<string,object> custodyRow=observedIn=>{
            var row=Row(pairType,SavedRider,SavedMount);
            pairType.GetField("ProfileId",All).SetValue(row,SavedProfile);
            pairType.GetField("OwnerId",All).SetValue(row,SavedOwner);
            pairType.GetField("Generation",All).SetValue(row,3L);
            if(observedIn==null) return row;
            var arrivalField=pairType.GetField("Arrival",All);
            if(arrivalField!=null){ arrivalField.SetValue(row,Activator.CreateInstance(placementType,new object[]{observedIn,0f,0f,0f,9f,0f,0f})); return row; }
            // The reviewed build held the same fact as a flag and two positions that no save carried.
            pairType.GetField("ArrivalDeferred",All).SetValue(row,true);
            var vector=pairType.GetField("ArrivalMountPosition",All).FieldType;
            pairType.GetField("ArrivalRiderPosition",All).SetValue(row,Activator.CreateInstance(vector,new object[]{0f,0f,0f}));
            pairType.GetField("ArrivalMountPosition",All).SetValue(row,Activator.CreateInstance(vector,new object[]{9f,0f,0f}));
            return row;
        };
        Func<object,bool,string> saveText=(row,retainedCustody)=>{
            var rows=Array.CreateInstance(pairType,1); rows.SetValue(row,0);
            var toRecords=Method(persistence,"ToRecords",-1);
            var records=toRecords.GetParameters().Length==2 ? toRecords.Invoke(null,new object[]{rows,retainedCustody}) : toRecords.Invoke(null,new object[]{rows});
            var mounted=new HashSet<string>();
            var kind=Enum.Parse(kindType,"WorldMapTravel");
            var save=capture.GetMethod("SaveText");
            if(save!=null) return (string)save.Invoke(null,new object[]{SavedCampaign,SavedArea,42L,kind,records,mounted,null});
            // The reviewed build composed the record inside CaptureRetainedIntentRecord: the same steps, by hand.
            var record=Activator.CreateInstance(intentRecord);
            intentRecord.GetProperty("CampaignId").SetValue(record,SavedCampaign,null);
            intentRecord.GetProperty("AreaId").SetValue(record,SavedArea,null);
            intentRecord.GetProperty("GameTimeTicks").SetValue(record,42L,null);
            intentRecord.GetProperty("Kind").SetValue(record,kind,null);
            intentRecord.GetProperty("Pairs").SetValue(record,intentRecord.GetMethod("Recordable").Invoke(null,new object[]{records,mounted}),null);
            return (string)intentRecord.GetMethod("Encode").Invoke(record,null);
        };
        Func<string,string,Array> adoptedRows=(text,campaign)=>{
            var decoded=intentRecord.GetMethod("Decode").Invoke(null,new object[]{text});
            if(adoption==null) throw new InvalidOperationException("this build has no adoption conversion: the load rebuilds a custody row from its identity fields only");
            var adopted=adoption.GetMethod("Pairs").Invoke(null,new object[]{decoded,campaign,SavedArea,42L,null});
            return (Array)Method(persistence,"ToAdoptedPairs",1).Invoke(null,new object[]{adopted});
        };
        Func<float,bool,string> retry=(separation,placementHeld)=>{
            var pair=intent.GetMethod("DecidePair");
            return pair.Invoke(null,new object[]{true,true,false,false,null,separation,6f,true,false,false,
                Enum.Parse(pair.GetParameters()[10].ParameterType,"Unavailable"),false,null,placementHeld}).ToString();
        };
        Check("PRODUCT R1 a deferred pair's arrival placement survives the compiled save conversion, codec and adoption conversion, and the compiled retry then restores the nine-metre pair",
            ()=>{
                var text=saveText(custodyRow(SavedArea),true);
                if(pairRecord.GetProperty("Arrival")==null)
                    throw new InvalidOperationException("the saved pair row has nowhere to hold the arrival placement; the save text is "+text.Replace("\n","/"));
                var rows=adoptedRows(text,SavedCampaign);
                if(rows.Length!=1) throw new InvalidOperationException(rows.Length+" rows were adopted");
                var row=rows.GetValue(0);
                var arrival=pairType.GetField("Arrival",All).GetValue(row);
                if(arrival==null) throw new InvalidOperationException("the adopted custody row has no arrival placement");
                if((string)pairType.GetField("RiderId",All).GetValue(row)!=SavedRider || (string)pairType.GetField("MountId",All).GetValue(row)!=SavedMount ||
                    (string)pairType.GetField("ProfileId",All).GetValue(row)!=SavedProfile || (string)pairType.GetField("OwnerId",All).GetValue(row)!=SavedOwner ||
                    (long)pairType.GetField("Generation",All).GetValue(row)!=3L || !(bool)pairType.GetField("Carried",All).GetValue(row))
                    throw new InvalidOperationException("the adopted custody row lost its identity");
                var stands=intent.GetMethod("StandsAtArrivalPlacement");
                var held=(bool)stands.Invoke(null,new object[]{arrival,SavedArea,true,0f,0f,0f,9f,0f,0f});
                var moved=(bool)stands.Invoke(null,new object[]{arrival,SavedArea,true,0f,0f,0f,12f,0f,0f});
                var unresolved=(bool)stands.Invoke(null,new object[]{arrival,SavedArea,false,0f,0f,0f,9f,0f,0f});
                var elsewhere=(bool)stands.Invoke(null,new object[]{arrival,"fedcba9876543210fedcba9876543210",true,0f,0f,0f,9f,0f,0f});
                if(elsewhere) throw new InvalidOperationException("the placement was honoured in another area than the one it was observed in");
                return text==VersionOne.Replace("KMC-RETAINED-INTENT 1","KMC-RETAINED-INTENT 2")+"arrival "+SavedRider+" "+SavedMount+" 0 0 0 9 0 0\n" &&
                    held && !moved && !unresolved && retry(9f,held)=="Restore" && retry(12f,moved)=="Drop";
            });
        Check("PRODUCT R1 compiled: a row without a placement, a placement of another area, a transfer row, a version 1 text and another world stay ordinary retained intent or adopt nothing",
            ()=>{
                if(saveText(custodyRow(null),true)!=VersionOne) throw new InvalidOperationException("the version 1 text of an ordinary retained pair changed");
                if(saveText(custodyRow("fedcba9876543210fedcba9876543210"),true)!=VersionOne) throw new InvalidOperationException("a placement observed in another area was saved");
                if(saveText(custodyRow(SavedArea),false)!=VersionOne) throw new InvalidOperationException("a row of a transfer in flight saved an arrival placement");
                var rows=adoptedRows(VersionOne,SavedCampaign);
                if(rows.Length!=1 || pairType.GetField("Arrival",All).GetValue(rows.GetValue(0))!=null)
                    throw new InvalidOperationException("a version 1 record gained an arrival placement at adoption");
                if(adoptedRows(saveText(custodyRow(SavedArea),true),"7f9619ff-8b86-d011-b42d-00cf4fc964ff").Length!=0)
                    throw new InvalidOperationException("another campaign adopted the record");
                var stands=intent.GetMethod("StandsAtArrivalPlacement");
                return !(bool)stands.Invoke(null,new object[]{null,SavedArea,true,0f,0f,0f,9f,0f,0f}) && retry(9f,false)=="Drop" && retry(4f,false)=="Restore";
            });
        Check("PRODUCT R1 the load adoption admits the selecting load, then the exact world, then takes its rows from the adoption conversion; the save takes its text from the capture conversion",
            ()=>{
                var adopt=Body(Method(persistence,"AdoptLoadedRetainedIntent",0));
                var current=One(adopt,"MountedRetainedIntentAdoption","SelectingLoadIsCurrent");
                var world=One(adopt,"MountedRetainedIntentRecord","MatchesLoadedWorld");
                var rows=One(adopt,"MountedRetainedIntentAdoption","Pairs");
                var project=One(adopt,"MountedPersistenceService","ToAdoptedPairs");
                var slots=One(adopt,"MountedRetainedIntentAdoption","Slots");
                var save=Body(Method(persistence,"CaptureRetainedIntentRecord",0));
                var records=Find(save,"MountedPersistenceService","ToRecords");
                // Rows of the retained custody may carry a placement (true); rows of a transfer in flight never (false).
                return current<world && world<rows && rows<project && project<slots &&
                    records.Count==2 && save[records[0]-1].Op==OpCodes.Ldc_I4_1 && save[records[1]-1].Op==OpCodes.Ldc_I4_0 &&
                    One(save,"MountedRetainedIntentCapture","PendingRows")<One(save,"MountedRetainedIntentCapture","SaveText") &&
                    Find(save,"MountedRetainedIntentRecord","Encode").Count==0;
            });
        Check("PRODUCT R1 a custody row's arrival placement is written only at an arrival deferral and when a saved row is adopted, so no newer transfer or world-map custody inherits it",
            ()=>{
                var arrivalField=pairType.GetField("Arrival",All);
                if(arrivalField==null) throw new InvalidOperationException("the custody row has no arrival placement field in this build");
                var types=new List<Type>{persistence};
                types.AddRange(persistence.GetNestedTypes(BindingFlags.Public|BindingFlags.NonPublic));
                var writers=new List<string>();
                var scanned=0;
                foreach(var type in types)
                    foreach(var member in type.GetMembers(All))
                    {
                        var method=member as MethodBase;
                        if(method==null || method.GetMethodBody()==null) continue;
                        scanned++;
                        foreach(var ins in Body(method))
                            if(ins.Op==OpCodes.Stfld && ins.Field!=null && ins.Field.DeclaringType==pairType && ins.Field.Name=="Arrival") writers.Add(method.Name);
                    }
                writers.Sort(StringComparer.Ordinal);
                var names=string.Join(",",writers.ToArray());
                if(scanned<200 || writers.Count!=2 || !writers.Contains("MarkArrivalDeferred") || names.IndexOf("ToAdoptedPairs",StringComparison.Ordinal)<0)
                    throw new InvalidOperationException("scanned "+scanned+" methods; written by "+names);
                return true;
            });
        Check("PRODUCT R1 a row carried into a newer transfer, world-map or kingdom custody, or a deferral is a new row without the arrival placement, and those three sites copy through it",
            ()=>{
                var copy=Method(pairType,"CarriedCopy",0);
                var row=custodyRow(SavedArea);
                pairType.GetField("EligibleSince",All).SetValue(row,3f);
                pairType.GetField("RegroupAttempts",All).SetValue(row,2);
                pairType.GetField("StagingBoundary",All).SetValue(row,"scene");
                var participationField=pairType.GetField("Participation",All);
                var participation=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(participationField.FieldType);
                participationField.SetValue(row,participation);
                var copied=copy.Invoke(row,null);
                if(ReferenceEquals(copied,row)) throw new InvalidOperationException("the carried row is the same object");
                if(pairType.GetField("Arrival",All).GetValue(row)==null) throw new InvalidOperationException("the probe row has no placement");
                if(pairType.GetField("Arrival",All).GetValue(copied)!=null) throw new InvalidOperationException("the carried row kept the arrival placement");
                if((string)pairType.GetField("RiderId",All).GetValue(copied)!=SavedRider || (string)pairType.GetField("MountId",All).GetValue(copied)!=SavedMount ||
                    (string)pairType.GetField("ProfileId",All).GetValue(copied)!=SavedProfile || (string)pairType.GetField("OwnerId",All).GetValue(copied)!=SavedOwner ||
                    (long)pairType.GetField("Generation",All).GetValue(copied)!=3L || !(bool)pairType.GetField("Carried",All).GetValue(copied) ||
                    !ReferenceEquals(participationField.GetValue(copied),participation))
                    throw new InvalidOperationException("the carried row lost its identity or its captured participation");
                if((float)pairType.GetField("EligibleSince",All).GetValue(copied)!=-1f || (int)pairType.GetField("RegroupAttempts",All).GetValue(copied)!=0 ||
                    pairType.GetField("StagingBoundary",All).GetValue(copied)!=null)
                    throw new InvalidOperationException("the carried row kept transient state");
                var types=new List<Type>{persistence};
                types.AddRange(persistence.GetNestedTypes(BindingFlags.Public|BindingFlags.NonPublic));
                int departure=0, arrival=0, suspended=0;
                foreach(var type in types)
                    foreach(var member in type.GetMembers(All))
                    {
                        var method=member as MethodBase;
                        if(method==null || method.GetMethodBody()==null) continue;
                        var copies=Find(Body(method),"AreaPair","CarriedCopy").Count;
                        if(method.Name.IndexOf("BeginAreaTransition",StringComparison.Ordinal)>=0) departure+=copies;
                        else if(method.Name.IndexOf("RestoreAreaPair",StringComparison.Ordinal)>=0) arrival+=copies;
                        else if(method.Name.IndexOf("TryRetainNonPhysicalArrival",StringComparison.Ordinal)>=0) suspended+=copies;
                        else if(copies!=0) throw new InvalidOperationException("an unexpected site copies a carried row: "+method.Name);
                    }
                // One departure, one non-physical arrival and one deferred physical arrival.
                if(departure!=1 || suspended!=1 || arrival!=1)
                    throw new InvalidOperationException("carried copies: departure "+departure+", suspended "+suspended+", arrival "+arrival);
                return true;
            });
        Check("PRODUCT R1 the retained-intent member and its bound are unchanged: kmc-retained-intent, 4096 bytes in storage and 4096 characters in the record",
            ()=>{
                var storage=product.GetType("KingmakerMountedCombat.Integration.NativeMountedSaveStorage",true);
                return (int)storage.GetField("MaximumRetainedIntentBytes",All).GetRawConstantValue()==4096 &&
                    (int)intentRecord.GetField("MaximumCharacters").GetRawConstantValue()==4096 &&
                    (string)storage.GetField("RetainedIntentMember",All).GetRawConstantValue()=="kmc-retained-intent";
            });
        // ---- PRODUCT TRAVEL: the compiled travel-encounter repair ----
        var patches=product.GetType("KingmakerMountedCombat.Integration.MountedPatchController",true);
        var patchMethods=patches.GetNestedType("PatchMethods",BindingFlags.Public|BindingFlags.NonPublic);
        Check("PRODUCT TRAVEL the patch controller installs CombatJoinTickPrefix as the prefix argument of PatchExact for exactly UnitCombatJoinController.Tick (06009360)",
            ()=>{
                var found=0;
                foreach(var member in patches.GetMembers(All))
                {
                    var method=member as MethodBase;
                    if(method==null || method.GetMethodBody()==null) continue;
                    var body=Body(method);
                    for(var i=0;i<body.Count;i++)
                    {
                        if(body[i].Op!=OpCodes.Ldstr || (string)body[i].Operand!="CombatJoinTickPrefix") continue;
                        // Review F10: ldtoken type, ldstr "Tick", ldc.i4 token, ldsfld Type.EmptyTypes, ldstr prefix, null postfix,
                        // null transpiler, call PatchExact: the name is the prefix argument, not a later one.
                        if(!(i>=4 && body[i-4].Op==OpCodes.Ldtoken && body[i-4].Operand is Type &&
                            ((Type)body[i-4].Operand).FullName=="Kingmaker.Controllers.Combat.UnitCombatJoinController" &&
                            Is(body[i-3],"Type","GetTypeFromHandle") || i>=5 && body[i-5].Op==OpCodes.Ldtoken && body[i-5].Operand is Type &&
                            ((Type)body[i-5].Operand).FullName=="Kingmaker.Controllers.Combat.UnitCombatJoinController" && Is(body[i-4],"Type","GetTypeFromHandle")))
                            throw new InvalidOperationException("the prefix is not bound to the exact native type");
                        if(!(body[i-1].Op==OpCodes.Ldsfld && body[i-1].Field!=null && body[i-1].Field.Name=="EmptyTypes" &&
                            body[i-2].Op==OpCodes.Ldc_I4 && Convert.ToInt32(body[i-2].Operand)==0x06009360 &&
                            body[i-3].Op==OpCodes.Ldstr && (string)body[i-3].Operand=="Tick" &&
                            body[i+1].Op==OpCodes.Ldnull && body[i+2].Op==OpCodes.Ldnull && Is(body[i+3],"MountedPatchController","PatchExact")))
                            throw new InvalidOperationException("the prefix name is not the prefix argument of the exact PatchExact call");
                        found++;
                    }
                }
                return found==1;
            });
        Check("PRODUCT TRAVEL the prefix cannot skip the native join: void, parameterless, one guarded call into the persistence service",
            ()=>{
                var prefix=(MethodInfo)Method(patchMethods,"CombatJoinTickPrefix",0);
                var body=Body(prefix);
                // The outer catch reports through a logger call that is itself guarded (two catch clauses, no finally).
                var clauses=prefix.GetMethodBody().ExceptionHandlingClauses;
                var catches=0; foreach(var clause in clauses) if(clause.Flags==ExceptionHandlingClauseOptions.Clause) catches++;
                return prefix.ReturnType==typeof(void) && prefix.GetParameters().Length==0 &&
                    One(body,"MountedPersistenceService","RestoreFreshTravelBeforeCombatJoin")>=0 && clauses.Count==2 && catches==2;
            });
        Check("PRODUCT TRAVEL the before-join entry retires a finished transfer through its idle path first, evaluates once, and always spends the evidence",
            ()=>{
                var entry=Method(persistence,"RestoreFreshTravelBeforeCombatJoin",0);
                var body=Body(entry);
                var finallies=0; foreach(var clause in entry.GetMethodBody().ExceptionHandlingClauses) if(clause.Flags==ExceptionHandlingClauseOptions.Finally) finallies++;
                // Review F10: the entry asks for the before-join evaluation (true) and the ordinary update for the ordinary one.
                var core=One(body,"MountedPersistenceService","RestoreRetainedIntentCore");
                var ordinary=Body(Method(persistence,"TryRestoreRetainedIntent",0));
                var ordinaryCore=One(ordinary,"MountedPersistenceService","RestoreRetainedIntentCore");
                return One(body,"MountedPersistenceService","CompleteAreaTransitionIfReady")<core && body[core-1].Op==OpCodes.Ldc_I4_1 &&
                    ordinary[ordinaryCore-1].Op==OpCodes.Ldc_I4_0 && Find(body,"MountedPersistenceService","SpendFreshTravel").Count==2 && finallies==1 &&
                    Find(body,"MountedRetainedIntentPolicy","Settled").Count==0 && Find(body,"MountedPersistenceService","DropRetainedIntent").Count==0;
            });
        Check("PRODUCT TRAVEL the shared restore core gates the before-join evaluation after the ordinary decision and acts only on a per-pair Restore",
            ()=>{
                var body=Body(Method(persistence,"RestoreRetainedIntentCore",1));
                var gate=One(body,"MountedPersistenceService","DecideFreshTravelArrival");
                var gateBody=Body(Method(persistence,"DecideFreshTravelArrival",5));
                var scene=One(body,"MountedPersistenceService","SpendFreshTravelAt");
                // Review R2 F7: the settle wait is guarded by the before-join argument (ldarg.1; brtrue) just before it.
                var settledAt=One(body,"MountedRetainedIntentPolicy","Settled");
                var guarded=false;
                for(var i=Math.Max(0,settledAt-30);i+1<settledAt;i++)
                    if(body[i].Op==OpCodes.Ldarg_1 && (body[i+1].Op==OpCodes.Brtrue || body[i+1].Op==OpCodes.Brtrue_S)) guarded=true;
                if(!guarded) throw new InvalidOperationException("the settle wait is not guarded by the before-join argument");
                // Review R2 F2: restored rows keep their slots on the residue path before the join and at the end.
                if(Find(body,"MountedPersistenceService","RestoreRetainedSlots").Count!=2) throw new InvalidOperationException("restored slots are not replayed on both paths");
                return One(body,"MountedRetainedIntentPolicy","Decide")<scene && scene<gate && gate<One(body,"MountedRetainedIntentPolicy","Settled") &&
                    One(body,"MountedRetainedIntentPolicy","DecidePair")<One(body,"KingmakerMountedPairRuntime","BothViewsActive") &&
                    One(body,"KingmakerMountedPairRuntime","BothViewsActive")<One(body,"MountedTravelEncounterPolicy","RestoresPairBeforeCombatJoin") &&
                    One(body,"MountedTravelEncounterPolicy","RestoresPairBeforeCombatJoin")<One(body,"MountedPersistenceService","RestoreRetainedPair") &&
                    One(gateBody,"MountedTravelEncounterPolicy","DecideBeforeCombatJoin")>0;
            });
        Check("PRODUCT TRAVEL every retained restoration arms the pair for paired initiative in the same call, after its participation import",
            ()=>{
                var body=Body(Method(persistence,"RestoreRetainedPair",6));
                var arm=One(body,"MountedPairTurnParticipant","ArmRestoredPairOutsideCombat");
                var participant=product.GetType("KingmakerMountedCombat.Integration.MountedPairTurnParticipant",true);
                var armBody=Body(Method(participant,"ArmRestoredPairOutsideCombat",0));
                var armed=Body(Method(participant,"ArmPairedEncounter",2));
                return One(body,"GameMountedRelationshipService","CompleteSavedParticipationImport")<arm &&
                    One(armBody,"MountedPairTurnParticipant","ArmPairedEncounter")>=0 &&
                    One(armed,"UnifiedMountedTurnPolicy","ShouldArmPairedEncounter")>=0 &&
                    One(Body(Method(participant,"BeginNativeEncounter",2)),"UnifiedMountedTurnPolicy","ShouldOwnNativeEncounterStart")>=0;
            });
        Check("PRODUCT TRAVEL the departure records the evidence on the transfer and the arrival marks only from the carried decision",
            ()=>{
                var begin=Body(Method(persistence,"BeginAreaTransition",4));
                var arrival=Body(Method(persistence,"RestoreAreaPair",0));
                var marks=One(arrival,"MountedTravelEncounterPolicy","MarksFreshArrival");
                var teleport=Body(Method(persistence,"CompleteLocalTeleportPlacement",0));
                var adopt=Body(Method(persistence,"AdoptLoadedRetainedIntent",0));
                var rodeWriters=0;
                foreach(var ins in adopt) if(ins.Op==OpCodes.Stfld && ins.Field!=null && ins.Field.Name=="RodeMounted") rodeWriters++;
                var prefix=Body(Method(patchMethods,"AreaTransitionPrefix",3));
                var sceneCapture=Body(Method(patchMethods,"CaptureScenePlacement",3));
                var placementViews=Find(arrival,"KingmakerMountedPairRuntime","BothViewsActive");
                if(placementViews.Count!=1 || placementViews[0]>marks) throw new InvalidOperationException("the placement does not read the actual views before marking");
                // Review R3 F3: positions are captured before the operation and only the rows it moved are spent after it.
                var sceneAttribute=Body(Method(patchMethods,"AttributeScenePlacement",1));
                var complete=Body(Method(persistence,"CompleteFreshTravelPlacement",0));
                if(One(sceneCapture,"MountedPersistenceService","CaptureFreshTravelPlacement")>Find(sceneCapture,"MountedScenePlacementAttribution","Take")[0] ||
                    One(sceneAttribute,"MountedPersistenceService","CompleteFreshTravelPlacement")>One(sceneAttribute,"MountedScenePlacementAttribution","Attribute") ||
                    One(complete,"MountedPersistenceService","SpendFreshTravelRow")<0)
                    throw new InvalidOperationException("a scene placement does not spend exactly the rows it moved");
                if(Find(arrival,"MountedTravelEncounterPolicy","HoldsWalkerAtEncounterEntry").Count!=1)
                    throw new InvalidOperationException("the encounter entry does not hold walkers at placement");
                // Review R6 F1: a row a scripted placement moved is excluded both from the placement's wake override and from
                // marking, both before the marking decision.
                var placed=new List<int>();
                for(var i=0;i<arrival.Count;i++) if(arrival[i].Op==OpCodes.Ldfld && arrival[i].Field!=null && arrival[i].Field.Name=="ScenePlacedInFlight") placed.Add(i);
                if(placed.Count!=2 || placed[0]>placementViews[0] || placed[1]>marks)
                    throw new InvalidOperationException("ScenePlacedInFlight is read "+placed.Count+" times in the placement, expected for the wake override and the mark");
                // Review R4 F7: the entrance is chosen by the tested domain selection, and Harmony binds the prefix's enterPoint to
                // native parameter 1 of Game.LoadArea (06000CD5) by name.
                var entrance=Body(Method(persistence,"IsEncounterEntrance",4));
                if(One(entrance,"MountedTravelEncounterPolicy","SelectEncounterEntrance")<0) throw new InvalidOperationException("the entrance selection is not the domain policy");
                var nativeLoad=native.ManifestModule.ResolveMethod(0x06000CD5);
                var prefixParameters=Method(patchMethods,"AreaTransitionPrefix",3).GetParameters();
                if(nativeLoad.GetParameters()[1].Name!="enterPoint" || prefixParameters[1].Name!="enterPoint" ||
                    prefixParameters[1].ParameterType!=nativeLoad.GetParameters()[1].ParameterType)
                    throw new InvalidOperationException("the prefix's enterPoint does not bind to native parameter 1");
                var bound=One(prefix,"MountedPersistenceService","BeginAreaTransition");
                if(!(prefix[bound-1].Op==OpCodes.Ldarg_1 || prefix[bound-1].Op==OpCodes.Ldarg_S && Convert.ToInt32(prefix[bound-1].Operand is ParameterInfo ? ((ParameterInfo)prefix[bound-1].Operand).Position : -1)==1))
                    throw new InvalidOperationException("the full-load prefix does not hand its enter point to the transfer");
                return One(begin,"MountedTravelEncounterPolicy","DepartsFreshWorldMapTravel")>One(begin,"MountedPersistenceService","IsEncounterEntrance") &&
                    One(teleport,"MountedPersistenceService","SpendFreshTravelAt")<One(teleport,"MountedPersistenceService","RestoreAreaPair") &&
                    rodeWriters==1 &&
                    One(arrival,"MountedRetainedIntentPolicy","DeferHeldCarriedArrival")<marks &&
                    marks<One(arrival,"MountedPersistenceService","MarkFreshTravelArrival") &&
                    marks<One(arrival,"MountedRetainedIntentPolicy","DecideDepartingArrival");
            });
        Check("PRODUCT TRAVEL the evidence is written only where it is marked and spent, never saved, adopted or copied into a newer transfer",
            ()=>{
                var types=new List<Type>{persistence};
                types.AddRange(persistence.GetNestedTypes(BindingFlags.Public|BindingFlags.NonPublic));
                var writers=new List<string>(); var readers=new List<string>();
                foreach(var type in types)
                    foreach(var member in type.GetMembers(All))
                    {
                        var method=member as MethodBase;
                        if(method==null || method.GetMethodBody()==null) continue;
                        foreach(var ins in Body(method))
                        {
                            var evidence=ins.Field!=null && ins.Field.DeclaringType==pairType && ins.Field.Name.StartsWith("FreshTravel",StringComparison.Ordinal);
                            if(evidence && ins.Op==OpCodes.Stfld && !writers.Contains(method.Name)) writers.Add(method.Name);
                            if((evidence && ins.Op==OpCodes.Ldfld || Is(ins,"AreaPair","get_HasFreshTravel")) && !readers.Contains(method.Name)) readers.Add(method.Name);
                        }
                    }
                writers.Sort(StringComparer.Ordinal);
                var names=string.Join(",",writers.ToArray());
                // KI08A: a load marks through its own judged writer and nowhere else (the next check).
                if(names!=".ctor,MarkFreshTravelArrival,MarkLoadedTravelArrival,SpendFreshTravelRow") throw new InvalidOperationException("written by "+names);
                foreach(var forbidden in new[]{"CarriedCopy","ToRecords","ToAdoptedPairs","CaptureRetainedIntentRecord","AdoptLoadedRetainedIntent","SuspendPairs"})
                    foreach(var reader in readers)
                        if(reader.IndexOf(forbidden,StringComparison.Ordinal)>=0) throw new InvalidOperationException(reader+" reads the evidence");
                var row=custodyRow(null);
                pairType.GetField("FreshTravelTransfer",All).SetValue(row,7L);
                pairType.GetField("FreshTravelAreaId",All).SetValue(row,SavedArea);
                var copied=Method(pairType,"CarriedCopy",0).Invoke(row,null);
                if((long)pairType.GetField("FreshTravelTransfer",All).GetValue(copied)!=-1L || pairType.GetField("FreshTravelAreaId",All).GetValue(copied)!=null)
                    throw new InvalidOperationException("a carried copy kept the evidence");
                var fresh=Activator.CreateInstance(pairType,true);
                return (long)pairType.GetField("FreshTravelTransfer",All).GetValue(fresh)==-1L;
            });
        Check("PRODUCT TRAVEL (KI08A) a load marks an arrival only from its adoption, after the placement, encounter and combat reads, by the one policy, before any write; the before-join entry ends that load first",
            ()=>{
                var mark=Method(persistence,"MarkLoadedTravelArrival",3); var body=Body(mark);
                var callers=new List<string>();
                foreach(var method in persistence.GetMethods(All)) if(method.GetMethodBody()!=null && Find(Body(method),"MountedPersistenceService","MarkLoadedTravelArrival").Count!=0) callers.Add(method.Name);
                if(string.Join(",",callers.ToArray())!="AdoptLoadedRetainedIntent") throw new InvalidOperationException("called by "+string.Join(",",callers.ToArray()));
                var policy=One(body,"MountedTravelEncounterPolicy","MarksLoadedArrival");
                var write=body.FindIndex(ins=>ins.Op==OpCodes.Stfld && ins.Field!=null && ins.Field.Name=="FreshTravelTransfer");
                var entry=Body(Method(persistence,"RestoreFreshTravelBeforeCombatJoin",0));
                var end=One(entry,"MountedPersistenceService","RestoreLoadedPresentation");
                return One(body,"MountedRetainedIntentPolicy","StandsAtArrivalPlacement")<policy && One(body,"AreaPersistentState","get_Encounter")<policy &&
                    One(body,"Player","get_IsInCombat")<policy && policy<write && end<One(entry,"MountedPersistenceService","RestoreRetainedIntentCore") &&
                    entry.FindIndex(ins=>ins.Field!=null && ins.Field.Name=="presentationPending")<end;
            });
        Console.WriteLine("POST-LOAD VIEW READINESS CONTRACT PASS="+passes+" FAIL="+failures+"; installed-assembly and compiled-product contracts, not native gameplay evidence");
        return failures==0?0:1;
    }
}
'@
try { $kmcCode=[KmcPostLoadViewReadinessProbe]::Run($kmcManaged,$kmcDll) }
catch { Write-Output $_.Exception.ToString(); exit 1 }
exit $kmcCode
