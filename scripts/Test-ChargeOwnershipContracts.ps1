[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release')
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab=[IO.Path]::GetFullPath((Join-Path $repo '../..'))
$layout=(Get-Content -Raw (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed=Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data/Managed'
$dll=Join-Path $repo "bin/$Configuration/KingmakerMountedCombat.dll"
if((Get-FileHash (Join-Path $managed 'Assembly-CSharp.dll')).Hash.ToLowerInvariant() -cne '3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb'){throw 'Installed native identity changed.'}
# Detached production-adapter probes. Native containers and commands are real types;
# only the inaccessible engine/logging boundary is substituted. No game is launched.
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
public static class ChargeOwnershipProbe {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
 static int passed;
 static Action observeCreation;
 static object acquiredFact;
 static T ObserveThenReturn<T>() where T:class {observeCreation();return (T)acquiredFact;}
 static bool NativeUnavailable(ref bool __result){__result=false;return false;}
 static bool SkipExternalInterruptFx(){return false;}
 static void Check(bool ok,string text){if(!ok)throw new InvalidOperationException(text);passed++;Console.WriteLine("PASS "+text);}
 static object Blank(Type t){return FormatterServices.GetUninitializedObject(t);}
 static FieldInfo Field(Type t,string name){for(;t!=null;t=t.BaseType){var f=t.GetField(name,F);if(f!=null)return f;}throw new MissingFieldException(name);}
 static void Set(object o,string n,object v){Field(o.GetType(),n).SetValue(o,v);}
 static object Get(object o,string n){return Field(o.GetType(),n).GetValue(o);}
 static object Call(object o,string n,params object[] args){return o.GetType().GetMethod(n,F).Invoke(o,args);}
 sealed class LoggerProxy:RealProxy {
  internal LoggerProxy(Type t):base(t){}
  public override IMessage Invoke(IMessage m){return new ReturnMessage(null,null,0,null,(IMethodCallMessage)m);}
 }
  static readonly System.Collections.Generic.Dictionary<object,string> actorIds = new System.Collections.Generic.Dictionary<object,string>();
  static string ActorId<T>(T actor) { return actorIds[actor]; }
  sealed class Callback {
   internal Action Action;
   internal void Invoke<T>(T value) { Action(); }
  }
  static void ProbePairOwnership(Assembly mod, Assembly native) {
   var unitType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
   var serviceType=mod.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true);
   var registryType=mod.GetType("KingmakerMountedCombat.Domain.MountedPairRegistry`2",true).MakeGenericType(unitType,serviceType);
   var idDelegate=Delegate.CreateDelegate(typeof(Func<,>).MakeGenericType(unitType,typeof(string)),
    typeof(ChargeOwnershipProbe).GetMethod("ActorId",F).MakeGenericMethod(unitType));
   var registry=Activator.CreateInstance(registryType,F,null,new object[]{idDelegate},null);
   var loggerType=mod.GetType("KingmakerMountedCombat.Logging.IModLogger",true);
   var settingsType=mod.GetTypes().Single(t=>t.Name=="DiagnosticSettings");
   Func<object> service=()=>Activator.CreateInstance(serviceType,F,null,new[]{
    new LoggerProxy(loggerType).GetTransparentProxy(),Activator.CreateInstance(settingsType),registry},null);
   var a=service();var b=service();var world=new object();var campaign=Guid.NewGuid().ToString("N");
   Func<object> actor=()=>{var value=Blank(unitType);actorIds.Add(value,Guid.NewGuid().ToString("N"));return value;};
   var ar=actor();var am=actor();var br=actor();var bm=actor();var readyB=false;var retainedB=true;
   Func<object,object,object,Func<bool>,Func<bool>,object> mount=(boundary,rider,mountActor,retained,ready)=>{
    var args=new object[]{world,campaign,rider,mountActor,1L,boundary,retained,ready,ready,null,null,6,null};
    Check((bool)Call(registry,"TryReserve",args),"compiled registry reserves both actor roles before external attachment");
    var owner=args[9];Call(registry,"Commit",owner);Set(boundary,"<PairOwner>k__BackingField",owner);
    Set(boundary,"mountedPairGeneration",1L);
    var runtime=Get(boundary,"runtime");Set(runtime,"rider",rider);Set(runtime,"mount",mountActor);
    return owner;
   };
   // Native actor containers are detached; no Prepare, view attachment, world or save exists.
   var first=mount(a,ar,am,()=>false,()=>true);
   var second=mount(b,br,bm,()=>retainedB||(bool)Get(b,"cleanupRetryRequired"),()=>readyB);
   Check(ReferenceEquals(Call(a,"ResolveActorOwner",ar,true),a)&&ReferenceEquals(Call(a,"ResolveActorOwner",am,true),a)&&
    ReferenceEquals(Call(a,"ResolveActorOwner",br,true),b)&&ReferenceEquals(Call(a,"ResolveActorOwner",bm,true),b),
    "compiled relationship service routes both actor roles to their independent boundary");
   Check((bool)Call(a,"IsCurrentPairOwner",first)&&!(bool)Call(a,"IsCurrentPairOwner",second),
    "compiled command owner check accepts only its captured registration");
   Check(!(bool)Call(a,"get_AllSaveOwnersReady")&&!(bool)Call(a,"get_AllTeardownOwnersReady"),
    "compiled service readiness observes the other owner without a second native save operation");
   // The capacity bound is exercised by ProbePairCapacity in its own registry. This probe once
   // asserted a two-pair bound here; under the reviewed six-pair contract two owners leave
   // capacity, so the neighbouring fact is a read-only admission query that mutates nothing.
   var nativeCapacity=(int)serviceType.GetField("NativePairCapacity",F).GetRawConstantValue();
   Check(Call(registry,"AdmissionRefusal",world,campaign,actor(),actor(),nativeCapacity)==null&&
    ((Array)Call(registry,"get_Owners")).Length==2&&(int)Call(registry,"get_ActiveCount")==2,
    "compiled native adapter still admits a third independent pair beside two owners without reserving it");
   var cleanupEvent=serviceType.GetEvent("Dismounting",F);var trigger=cleanupEvent.EventHandlerType.GetGenericArguments()[0];
   var visited=0;var fail=true;
   var failing=new Callback{Action=()=>{if(fail)throw new InvalidOperationException("external subscriber failed");}};
   var later=new Callback{Action=()=>visited++};
   foreach(var target in new[]{failing,later}) cleanupEvent.GetAddMethod(true).Invoke(b,new object[]{
    Delegate.CreateDelegate(cleanupEvent.EventHandlerType,target,typeof(Callback).GetMethod("Invoke",F).MakeGenericMethod(trigger))});
   var failed=Call(b,"Dismount",Enum.Parse(trigger,"Exception"));
   Check(!(bool)Call(failed,"get_Succeeded")&&visited==1&&ReferenceEquals(Call(a,"ResolveActorOwner",br,false),b)&&
    ReferenceEquals(Call(a,"ResolveActorOwner",ar,true),a),
    "compiled dismount attempts independent subscribers and retains failed B cleanup without disturbing A");
   readyB=true;
   Check((bool)Call(a,"get_AllSaveOwnersReady")&&(bool)Call(a,"get_AllTeardownOwnersReady"),
    "compiled settled readiness permits retained participation rather than blanket refusal");
   retainedB=false;fail=false;var settled=Call(b,"Dismount",Enum.Parse(trigger,"Exception"));
   Check((bool)Call(settled,"get_Succeeded")&&visited==2&&Call(a,"ResolveActorOwner",br,false)==null&&
    ReferenceEquals(Call(a,"ResolveActorOwner",ar,true),a),"compiled cleanup retry retires only B after its postconditions settle");
   Set(a,"mountedPairGeneration",2L);
   Check(!(bool)Call(a,"IsCurrentPairOwner",first),"compiled delayed command refuses the replacement generation");
  }
  // The reviewed supported limit. It is deliberately a literal: a production capacity change
  // fails here until it is reviewed, instead of being inherited by the probe.
  const int ReviewedPairCapacity=6;
  static bool SameOwners(Array before,Array after){
   if(before.Length!=after.Length)return false;
   for(var i=0;i<before.Length;i++)if(!ReferenceEquals(before.GetValue(i),after.GetValue(i)))return false;
   return true;
  }
  // Isolated capacity exercise: its registry, services, actors and session are its own and
  // nothing is shared with the two-pair probe. It runs the compiled production ownership
  // implementation: the registry the production service constructor builds (production actor
  // identity), each pair's compiled GameMountedRelationshipService as its boundary, and the
  // service's own Dismount for retirement. The bound is the constant the production adapter
  // passes to that registry, never a number chosen here.
  // Substituted: logging, the world/campaign session, and the view/movement attachment that
  // MountRiderOn performs between reservation and commit. The service wrappers that read the
  // session (TryReserveOwnership, NativeAdmissionRefusal, CaptureNativeRequest) cannot run
  // detached, because Kingmaker.Game's type initializer needs the Unity player. They are not
  // executed here; the capacity each compiled wrapper passes to the registry is read from its
  // IL and must be the capacity this exercise uses.
  // No native Prepare, action budget, command, view or save is touched.
  static int? CapacityPassedTo(MethodInfo site,string registryMethod){
   var one=new System.Collections.Generic.Dictionary<int,System.Reflection.Emit.OpCode>();
   var two=new System.Collections.Generic.Dictionary<int,System.Reflection.Emit.OpCode>();
   foreach(var field in typeof(System.Reflection.Emit.OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static)){
    var known=(System.Reflection.Emit.OpCode)field.GetValue(null);
    if(known.Size==1)one[known.Value&0xFF]=known;else two[known.Value&0xFF]=known;
   }
   var il=site.GetMethodBody().GetILAsByteArray();int? last=null;
   for(var i=0;i<il.Length;){
    var code=il[i]==0xFE?two[il[i+1]]:one[il[i]];i+=code.Size;
    if(code.Name=="ldc.i4.m1")last=-1;
    else if(code.Name=="ldc.i4.s")last=(sbyte)il[i];
    else if(code.Name=="ldc.i4")last=BitConverter.ToInt32(il,i);
    else if(code.Name.StartsWith("ldc.i4."))last=int.Parse(code.Name.Substring(7));
    else if(code.OperandType==System.Reflection.Emit.OperandType.InlineMethod){
     var callee=site.Module.ResolveMethod(BitConverter.ToInt32(il,i),site.DeclaringType.GetGenericArguments(),null);
     // The last integer constant loaded before the registry call is its capacity argument.
     if(callee.Name==registryMethod&&callee.DeclaringType.Name=="MountedPairRegistry`2")return last;
    }
    switch(code.OperandType){
     case System.Reflection.Emit.OperandType.InlineNone:break;
     case System.Reflection.Emit.OperandType.ShortInlineBrTarget:
     case System.Reflection.Emit.OperandType.ShortInlineI:
     case System.Reflection.Emit.OperandType.ShortInlineVar:i+=1;break;
     case System.Reflection.Emit.OperandType.InlineVar:i+=2;break;
     case System.Reflection.Emit.OperandType.InlineI8:
     case System.Reflection.Emit.OperandType.InlineR:i+=8;break;
     case System.Reflection.Emit.OperandType.InlineSwitch:i+=4+4*BitConverter.ToInt32(il,i);break;
     default:i+=4;break;
    }
   }
   return null;
  }
  static void ProbePairCapacity(Assembly mod, Assembly native) {
   var unitType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
   var serviceType=mod.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true);
   var registryType=mod.GetType("KingmakerMountedCombat.Domain.MountedPairRegistry`2",true).MakeGenericType(unitType,serviceType);
   var formatType=mod.GetType("KingmakerMountedCombat.Integration.NativeMountedSaveFormat",true);
   var trigger=mod.GetType("KingmakerMountedCombat.Domain.CleanupTrigger",true);
   var capacity=(int)serviceType.GetField("NativePairCapacity",F).GetRawConstantValue();
   Check(capacity==ReviewedPairCapacity&&(int)formatType.GetField("NativePairCapacity",F).GetRawConstantValue()==capacity&&
    (int)registryType.GetField("MaximumActivePairs",F).GetRawConstantValue()==capacity,
    "production admission, archive and registry all declare the reviewed six-pair capacity");
   Check(CapacityPassedTo(serviceType.GetMethod("TryReserveOwnership",F),"TryReserve")==capacity&&
    CapacityPassedTo(serviceType.GetMethod("NativeAdmissionRefusal",F),"AdmissionRefusal")==capacity&&
    CapacityPassedTo(serviceType.GetMethod("CaptureNativeRequest",F),"CaptureRequest")==capacity,
    "compiled production reservation, admission and request call sites pass exactly that capacity to the registry");
   {
    var world=new object();var campaign=Guid.NewGuid().ToString("N");
    var logger=new LoggerProxy(mod.GetType("KingmakerMountedCombat.Logging.IModLogger",true)).GetTransparentProxy();
    var settings=Activator.CreateInstance(mod.GetTypes().Single(t=>t.Name=="DiagnosticSettings"));
    // The public constructor builds the production registry with the production actor identity.
    var founder=Activator.CreateInstance(serviceType,new object[]{logger,settings});
    var registry=Call(founder,"get_Ownership");
    Check(registry.GetType()==registryType&&((Array)Call(registry,"get_Owners")).Length==0,
     "production service constructor supplies its own empty registry for this exercise");
    Func<object> service=()=>Activator.CreateInstance(serviceType,F,null,new[]{logger,settings,registry},null);
    Func<object> actor=()=>{var value=Blank(unitType);Set(value,"<UniqueId>k__BackingField",Guid.NewGuid().ToString());return value;};
    // Arguments in the order of the production reservation: the next generation of this
    // boundary, the boundary itself, and retention read from that boundary's own cleanup state.
    Func<object,object,object,string> reserve=(boundary,rider,mount)=>{
     var args=new object[]{world,campaign,rider,mount,checked((long)Get(boundary,"mountedPairGeneration")+1),boundary,
      new Func<bool>(()=>(bool)Get(boundary,"cleanupRetryRequired")||!(bool)Call(Get(boundary,"runtime"),"get_NoPreparedPairResidue")),
      new Func<bool>(()=>true),new Func<bool>(()=>true),null,null,capacity,null};
     if(!(bool)Call(registry,"TryReserve",args))return (string)args[10]??"<refused without a reason>";
     Set(boundary,"<PairOwner>k__BackingField",args[9]);return null;
    };
    Action<object,object,object> commit=(boundary,rider,mount)=>{
     // What MountRiderOn commits after its external attachment succeeds.
     var reserved=Call(boundary,"get_PairOwner");
     Set(boundary,"mountedPairGeneration",(long)Get(reserved,"Generation"));
     Call(registry,"Commit",reserved);
     var runtime=Get(boundary,"runtime");Set(runtime,"rider",rider);Set(runtime,"mount",mount);
    };
    Func<object,object,object,string> admission=(boundary,rider,mount)=>(string)Call(registry,"AdmissionRefusal",world,campaign,rider,mount,capacity);
    Func<object,object> find=unit=>Call(registry,"FindOwner",unit);
    Func<Array> owners=()=>(Array)Call(registry,"get_Owners");
    Func<int> active=()=>(int)Call(registry,"get_ActiveCount");
    Func<object,string> stateOf=owner=>Call(owner,"get_State").ToString();
    Func<object,bool> current=boundary=>(bool)Call(boundary,"IsCurrentPairOwner",Call(boundary,"get_PairOwner"));
    var services=new object[capacity];var riders=new object[capacity];var mounts=new object[capacity];
    Action<int> admit=index=>{
     var refusal=admission(services[index],riders[index],mounts[index]);
     var reservation=refusal==null?reserve(services[index],riders[index],mounts[index]):refusal;
     var reserved=reservation==null?Call(services[index],"get_PairOwner"):null;
     Check(reserved!=null&&stateOf(reserved)=="Reserved"&&ReferenceEquals(find(riders[index]),reserved)&&
      ReferenceEquals(find(mounts[index]),reserved),
      "compiled production registry reserves both exact actor roles for pair "+(index+1)+" of "+capacity+": "+(reservation??"reserved"));
     commit(services[index],riders[index],mounts[index]);
     Check(stateOf(reserved)=="Active"&&current(services[index])&&active()==index+1&&owners().Length==index+1&&
      ReferenceEquals(Call(founder,"ResolveActorOwner",riders[index],true),services[index])&&
      ReferenceEquals(Call(founder,"ResolveActorOwner",mounts[index],true),services[index]),
      "compiled service owns committed pair "+(index+1)+" of "+capacity+" and routes both roles to its own boundary");
    };
    services[0]=founder;riders[0]=actor();mounts[0]=actor();admit(0);
    services[1]=service();riders[1]=actor();mounts[1]=actor();admit(1);
    // Overlap while four active slots remain: every refusal below is for ownership, and the
    // same boundary is admitted with free actors immediately afterwards.
    var third=service();var freeRider=actor();var freeMount=actor();var beforeOverlap=owners();
    var riderOverlap=reserve(third,riders[0],freeMount);var mountOverlap=reserve(third,freeRider,mounts[1]);
    var mountAsRider=reserve(third,mounts[0],freeMount);var riderAsMount=reserve(third,freeRider,riders[1]);
    Check(active()<capacity&&riderOverlap!=null&&mountOverlap!=null&&mountAsRider!=null&&riderAsMount!=null&&
     Call(third,"get_PairOwner")==null&&find(freeRider)==null&&find(freeMount)==null&&
     SameOwners(beforeOverlap,owners())&&active()==2&&current(services[0])&&current(services[1]),
     "overlapping rider or mount ownership in either role is refused while capacity remains, creating no owner and leaving both registrations exact");
    services[2]=third;riders[2]=freeRider;mounts[2]=freeMount;admit(2);
    for(var slot=3;slot<capacity;slot++){services[slot]=service();riders[slot]=actor();mounts[slot]=actor();admit(slot);}
    var full=owners();var fullIds=full.Cast<object>().Select(owner=>Get(owner,"Id")).ToArray();
    var fullGenerations=full.Cast<object>().Select(owner=>Get(owner,"Generation")).ToArray();
    Func<bool> fullUnchanged=()=>SameOwners(full,owners())&&active()==capacity&&
     full.Cast<object>().Select(owner=>Get(owner,"Id")).SequenceEqual(fullIds)&&
     full.Cast<object>().Select(owner=>Get(owner,"Generation")).SequenceEqual(fullGenerations)&&
     full.Cast<object>().All(owner=>stateOf(owner)=="Active")&&services.All(current)&&
     Enumerable.Range(0,capacity).All(index=>ReferenceEquals(Call(founder,"ResolveActorOwner",riders[index],true),services[index])&&
      ReferenceEquals(Call(founder,"ResolveActorOwner",mounts[index],true),services[index]));
    var extra=service();var extraRider=actor();var extraMount=actor();
    var admissionRefusal=admission(extra,extraRider,extraMount);
    var extraRequest=Call(registry,"CaptureRequest",world,campaign,extraRider,extraMount,(long)Get(extra,"mountedPairGeneration"),extra,false,capacity);
    var capacityRefusal=reserve(extra,extraRider,extraMount);
    Check(admissionRefusal!=null&&extraRequest==null&&capacityRefusal==admissionRefusal&&Call(extra,"get_PairOwner")==null&&
     find(extraRider)==null&&find(extraMount)==null&&fullUnchanged(),
     "pair "+(capacity+1)+" is refused before reservation with no owner, request or actor index, and all "+capacity+" registrations are unchanged");
    Check(capacityRefusal!=riderOverlap&&riderOverlap==mountOverlap&&reserve(extra,riders[0],extraMount)==riderOverlap&&
     reserve(extra,extraRider,mounts[capacity-1])==riderOverlap&&Call(extra,"get_PairOwner")==null&&fullUnchanged(),
     "at full capacity an overlapping request is still refused for ownership rather than capacity, and changes nothing");
    // Legitimate retirement: the production Dismount path, whose own postconditions settle and
    // release the exact owner. Nothing is removed from the registry by the probe.
    var retiring=capacity/2;var retiredOwner=Call(services[retiring],"get_PairOwner");
    var dismounted=Call(services[retiring],"Dismount",Enum.Parse(trigger,"Manual"));
    Check((bool)Call(dismounted,"get_Succeeded")&&stateOf(retiredOwner)=="Retired"&&Call(services[retiring],"get_PairOwner")==null&&
     find(riders[retiring])==null&&find(mounts[retiring])==null&&owners().Length==capacity-1&&active()==capacity-1&&
     !owners().Cast<object>().Any(owner=>ReferenceEquals(owner,retiredOwner))&&
     Enumerable.Range(0,capacity).Where(index=>index!=retiring).All(index=>current(services[index])&&
      ReferenceEquals(find(riders[index]),Call(services[index],"get_PairOwner"))),
     "production dismount retires exactly one settled relationship and leaves the other "+(capacity-1)+" owners active and exact");
    Check(admission(extra,extraRider,extraMount)==null&&reserve(extra,extraRider,extraMount)==null,
     "the previously refused pair is admitted into the released capacity");
    commit(extra,extraRider,extraMount);
    var replacement=Call(extra,"get_PairOwner");
    Check(stateOf(replacement)=="Active"&&current(extra)&&active()==capacity&&owners().Length==capacity&&
     !ReferenceEquals(replacement,retiredOwner)&&!Object.Equals(Get(replacement,"Id"),Get(retiredOwner,"Id"))&&
     ReferenceEquals(Call(founder,"ResolveActorOwner",extraRider,true),extra)&&
     Call(founder,"ResolveActorOwner",riders[retiring],false)==null,
     "the replacement holds its own new owner identity and the retired actors keep no ownership");
    var overflow=service();
    Check(reserve(overflow,riders[retiring],mounts[retiring])==capacityRefusal&&Call(overflow,"get_PairOwner")==null&&
     active()==capacity&&owners().Length==capacity,
     "the bound still holds after replacement: the retired pair cannot return while "+capacity+" pairs are active");
    foreach(var remaining in services.Where((value,index)=>index!=retiring).Concat(new[]{extra}))
     Check((bool)Call(Call(remaining,"Dismount",Enum.Parse(trigger,"Manual")),"get_Succeeded")&&Call(remaining,"get_PairOwner")==null,
      "production dismount releases each remaining owner");
    Check(owners().Length==0&&active()==0&&riders.Concat(mounts).Concat(new[]{extraRider,extraMount}).All(unit=>find(unit)==null),
     "every reservation is released: no owner, active slot or actor index remains");
   }
  }
   static void ProbeWorldTurnDispatch(Assembly mod, Assembly native) {
    var unitType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
    var turnType=native.GetType("TurnBased.Controllers.TurnController",true);
    var serviceType=mod.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true);
    var registryType=mod.GetType("KingmakerMountedCombat.Domain.MountedPairRegistry"+(char)96+"2",true).MakeGenericType(unitType,serviceType);
    var idDelegate=Delegate.CreateDelegate(typeof(Func<,>).MakeGenericType(unitType,typeof(string)),
     typeof(ChargeOwnershipProbe).GetMethod("ActorId",F).MakeGenericMethod(unitType));
    var registry=Activator.CreateInstance(registryType,F,null,new object[]{idDelegate},null);
    var settings=Activator.CreateInstance(mod.GetTypes().Single(t=>t.Name=="DiagnosticSettings"));
    settings.GetType().GetProperty("EnablePairedActivation",F).SetValue(settings,true,null);
    var logger=new LoggerProxy(mod.GetType("KingmakerMountedCombat.Logging.IModLogger",true)).GetTransparentProxy();
    Func<object> service=()=>Activator.CreateInstance(serviceType,F,null,new[]{logger,settings,registry},null);
    var a=service();var b=service();
    var schedulerType=mod.GetType("KingmakerMountedCombat.Integration.MountedPairCommandScheduler",true);
    Func<object,object> scheduler=boundary=>Activator.CreateInstance(schedulerType,F,null,new[]{boundary,settings,logger},null);
    var worldType=mod.GetType("KingmakerMountedCombat.Integration.UnifiedMountedTurnCoordinator",true);
    var world=Activator.CreateInstance(worldType,F,null,new[]{a,settings,scheduler(a),logger},null);
    var pa=Call(world,"get_Primary");var pb=Call(world,"AddParticipant",b,scheduler(b));
    var ledger=Get(world,"movementState");
    Check(ReferenceEquals(Get(pa,"movementState"),ledger)&&ReferenceEquals(Get(pb,"movementState"),ledger),
     "two native turn participants share exactly one world allocation ledger");
    Func<object> actor=()=>{var value=Blank(unitType);actorIds.Add(value,Guid.NewGuid().ToString("N"));return value;};
    var ar=actor();var am=actor();var br=actor();var bm=actor();var unrelated=actor();
    var activationType=mod.GetType("KingmakerMountedCombat.Domain.PairedActivation"+(char)96+"2",true).MakeGenericType(unitType,turnType);
    Set(pa,"activation",Activator.CreateInstance(activationType,new[]{ar,am}));
    Set(pb,"activation",Activator.CreateInstance(activationType,new[]{br,bm}));
    var findActor=worldType.GetMethod("Find",F,null,new[]{unitType},null);
    var findContext=worldType.GetMethod("Find",F,null,new[]{turnType,turnType},null);
    Check(ReferenceEquals(findActor.Invoke(world,new[]{ar}),pa)&&ReferenceEquals(findActor.Invoke(world,new[]{am}),pa)&&
     ReferenceEquals(findActor.Invoke(world,new[]{br}),pb)&&ReferenceEquals(findActor.Invoke(world,new[]{bm}),pb),
     "world dispatch resolves both exact actor roles independently of a primary projection");
    Check(findActor.Invoke(world,new[]{unrelated})==null,"unrelated actor has no pair execution fallback");
    var turnA=Blank(turnType);var turnB=Blank(turnType);
    Set(pa,"preparedRiderTurn",turnA);Set(pb,"preparedRiderTurn",turnB);
    Check(ReferenceEquals(findContext.Invoke(world,new[]{turnA,null}),pa)&&ReferenceEquals(findContext.Invoke(world,new[]{turnB,null}),pb),
     "world dispatch keeps native context bindings separate across participants");
    var foreignTurn=Blank(turnType);Set(foreignTurn,"Unit",ar);
    Check(findContext.Invoke(world,new[]{foreignTurn,null})==null,
     "foreign context cannot borrow an existing actor participation binding");
    Check(ReferenceEquals(findContext.Invoke(world,new[]{foreignTurn,foreignTurn}),pa),
     "actual native current context binds the exact principal without selecting a pair");
    var partnerTurn=Blank(turnType);Set(partnerTurn,"Unit",bm);Set(pb,"partnerContext",partnerTurn);
    Check(ReferenceEquals(findContext.Invoke(world,new[]{partnerTurn,turnA}),pb),
     "registered private partner context remains exact during another observed principal callback");
    Set(pb,"partnerContext",null);
    Check(!(bool)Call(world,"HandleTurnPreparingAtCurrent",foreignTurn,null),
     "foreign owned-actor context cannot trigger native preparation or a new grant");
    Set(pa,"preparedRiderTurn",null);Set(turnA,"Unit",ar);
    Check(findContext.Invoke(world,new[]{turnA,null})==null,
     "retired context cannot rebind through its formerly owned actor");
    Check(!(bool)Call(world,"HandleTurnPreparingAtCurrent",turnA,null),
     "retired owned-actor context cannot refresh an existing allocation");
    Set(foreignTurn,"Unit",unrelated);
    Check((bool)Call(world,"HandleTurnPreparingAtCurrent",foreignTurn,null),
     "unrelated native actor preparation remains pass-through");
    Set(ledger,"preparingTurn",turnA);
    Check((bool)Call(world,"get_HasUnsettledPreparation"),
     "world save readiness retains the exact native preparation callback scope");
    Set(ledger,"preparingTurn",null);Set(pb,"nativeConditionForfeitContext",turnB);
    Check((bool)Call(world,"get_HasUnsettledPreparation")&&(bool)Call(pb,"get_HasUnsettledPreparation"),
     "world save readiness retains one pair native condition forfeiture scope");
    Set(pb,"nativeConditionForfeitContext",null);
    Check(!(bool)Call(world,"get_HasUnsettledPreparation"),
     "only completed native scopes release world preparation readiness");
    var combatType=mod.GetType("KingmakerMountedCombat.Integration.SavedCombatData",true);
    var snapshot=Activator.CreateInstance(combatType);
    var refused=false;
    try {Call(world,"CapturePersistence",snapshot);}catch(TargetInvocationException e){refused=e.InnerException is InvalidOperationException;}
    Check(refused,"legacy capture refuses multiple participation records instead of choosing the primary");
    var allocations=(System.Collections.IDictionary)Get(ledger,"allocations");
    var allocationType=ledger.GetType().GetNestedType("Allocation",BindingFlags.NonPublic);
    allocations.Add(ar,Activator.CreateInstance(allocationType,true));
    var original=allocations[ar];var aState=Get(pa,"activation");
    Set(foreignTurn,"Unit",ar);
    Check(!(bool)Call(world,"HandleTurnPreparingAtCurrent",foreignTurn,null)&&ReferenceEquals(allocations[ar],original),
     "foreign preparation cannot replace the exact shared expenditure record");
    Call(pb,"DiscardParticipation");
    Check(allocations.Count==1&&ReferenceEquals(allocations[ar],original)&&ReferenceEquals(Get(pa,"activation"),aState),
     "discarding pair B participation preserves pair A and the same actor expenditure record");
    Call(pb,"Dispose");
    Check(allocations.Count==1&&ReferenceEquals(allocations[ar],original),
     "disposing pair B does not clear the world expenditure ledger");
    Call(world,"DiscardPersistenceWorld");
    Check(allocations.Count==0&&Get(pa,"activation")==null,
     "explicit world discard clears all participation and the allocation ledger once");
   }
  static void ProbeRetainedSplit(Assembly mod, Assembly native) {
   var unitType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
   var turnType=native.GetType("TurnBased.Controllers.TurnController",true);
   var coordinatorType=mod.GetType("KingmakerMountedCombat.Integration.MountedPairTurnParticipant",true);
   var activationType=mod.GetType("KingmakerMountedCombat.Domain.PairedActivation"+(char)96+"2",true).MakeGenericType(unitType,turnType);
   var settings=Activator.CreateInstance(mod.GetTypes().Single(t=>t.Name=="DiagnosticSettings"));
   settings.GetType().GetProperty("EnablePairedActivation",F).SetValue(settings,true,null);
   var logger=new LoggerProxy(mod.GetType("KingmakerMountedCombat.Logging.IModLogger",true)).GetTransparentProxy();
   Func<object> coordinator=()=>{var value=Blank(coordinatorType);Set(value,"settings",settings);Set(value,"logger",logger);
    Set(value,"activation",Activator.CreateInstance(activationType,new[]{Blank(unitType),Blank(unitType)}));return value;};
   var a=coordinator();var b=coordinator();
   var trigger=mod.GetType("KingmakerMountedCombat.Domain.CleanupTrigger",true);
   Call(a,"SplitPairedActivationAtRound",Enum.Parse(trigger,"Manual"),7);
   Check((int)Get(a,"splitReleaseRound")==7&&(bool)Call(Get(a,"activation"),"get_Split"),
    "R1 first dismount retains participation through its observed native round");
   // External engine boundary: round N+1 is observed before expiry refresh,
   // then the retained actor's incapacity cleanup reaches the same split owner.
   Call(a,"SplitPairedActivationAtRound",Enum.Parse(trigger,"Incapacitated"),8);
   Check((int)Get(a,"splitReleaseRound")==7,
    "R1 repeated detached cleanup must not restart the split-release round after native advance");
   Check(!(bool)Call(Get(b,"activation"),"get_Split"),"R1 cleanup preserves unrelated pair participation");
   Check(8>(int)Get(a,"splitReleaseRound"),"R1 former mount has passed its independent-turn exclusion boundary");
   Call(a,"SplitPairedActivationAtRound",Enum.Parse(trigger,"Exception"),8);
   Check((int)Get(a,"splitReleaseRound")==7,"R1 cleanup retry also preserves the original release boundary");
  }
 public static void Run(string managed,string dll){
  AppDomain.CurrentDomain.AssemblyResolve+=(s,a)=>{
   var leaf=new AssemblyName(a.Name).Name+".dll";
   foreach(var root in new[]{managed,Path.Combine(managed,"UnityModManager")}){var path=Path.Combine(root,leaf);if(File.Exists(path))return Assembly.LoadFrom(path);}return null;
  };
  var native=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));var mod=Assembly.LoadFrom(dll);
  ProbeRetainedSplit(mod,native);
  ProbeWorldTurnDispatch(mod,native);
  ProbePairOwnership(mod,native);
  ProbePairCapacity(mod,native);
  Check(native.ManifestModule.ModuleVersionId.ToString()=="07fa1e4d-8618-41b3-9b8d-faa17d3b26f7","pinned native MVID");
  var controlsType=mod.GetType("KingmakerMountedCombat.Integration.NativeMountedControlService",true);
  var controlKind=mod.GetType("KingmakerMountedCombat.Domain.NativeMountedControlKind",true);
  var controlGuid=controlsType.GetMethod("AbilityGuid",F);
  foreach(var mapping in new[]{new[]{"MountCompanion","MountAbilityGuid"},new[]{"Dismount","DismountAbilityGuid"},
   new[]{"RiderPrimary","RiderPrimaryAbilityGuid"},new[]{"MountPrimary","MountPrimaryAbilityGuid"},
   new[]{"MountedCharge","MountedChargeAbilityGuid"}}){
   var actual=(string)controlGuid.Invoke(null,new[]{Enum.Parse(controlKind,mapping[0])});
   var expected=(string)controlsType.GetField(mapping[1],F).GetRawConstantValue();
   Check(actual==expected,"native activation identifies the exact "+mapping[0]+" ability");
  }
  Check((string)controlGuid.Invoke(null,new[]{Enum.ToObject(controlKind,-1)})=="<none>",
   "unknown native control does not borrow another ability identity");
  var commandType=native.GetType("Kingmaker.UnitLogic.Commands.Base.UnitCommand",true);
  var commandsType=native.GetType("Kingmaker.UnitLogic.Commands.UnitCommands",true);
  var nativeRemove=commandsType.GetMethods(F).Single(m=>m.Name=="InterruptAll"&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType.IsGenericType);
  Check(nativeRemove.MetadataToken==0x060026C0,"exact native predicate removal token");
  Func<object> container=()=>{var c=Blank(commandsType);Set(c,"m_Commands",Array.CreateInstance(commandType,4));Set(c,"m_Queue",Activator.CreateInstance(Field(commandsType,"m_Queue").FieldType));return c;};
  var riderCommands=container();var mountCommands=container();var foreignCommands=container();
  var pairType=mod.GetType("KingmakerMountedCombat.Integration.MountedPairAttackCommand",true);
  var command=Blank(pairType);Set(command,"chargeMode",true);
  Set(command,"chargeCarriers",Activator.CreateInstance(Field(pairType,"chargeCarriers").FieldType));
  Set(command,"transaction",Activator.CreateInstance(mod.GetType("KingmakerMountedCombat.Domain.MountedCombatTransaction",true)));
  var result=commandType.GetProperty("Result",F).PropertyType;
  Set(command,"<Result>k__BackingField",Enum.Parse(result,"Interrupt"));
  // Reproduce native Interrupt's partial terminal trap: result already Interrupt,
  // terminal false. Do not call ForceFinish or fabricate a committed action.
  Set(command,"<IsFinished>k__BackingField",false);
  var foreign=Blank(native.GetType("Kingmaker.UnitLogic.Commands.UnitMoveTo",true));
  var raw=(Array)Get(riderCommands,"m_Commands");raw.SetValue(command,1);raw.SetValue(foreign,3);
  var queue=Get(riderCommands,"m_Queue");var add=queue.GetType().GetMethod("AddLast",new[]{commandType});
  add.Invoke(queue,new[]{command});add.Invoke(queue,new[]{foreign});
  ((Array)Get(foreignCommands,"m_Commands")).SetValue(foreign,1);
  var controller=Blank(mod.GetType("KingmakerMountedCombat.Integration.MountedCombatController",true));
  Set(controller,"logger",new LoggerProxy(mod.GetType("KingmakerMountedCombat.Logging.IModLogger",true)).GetTransparentProxy());
  Set(controller,"pairedCommandScheduler",Blank(mod.GetType("KingmakerMountedCombat.Integration.MountedPairCommandScheduler",true)));
  var shell=Blank(native.GetType("Kingmaker.UnitLogic.Commands.UnitUseAbility",true));
  Set(shell,"<IsFinished>k__BackingField",true);
  var owner=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,17L,0);
  // Reflection does not supply the optional argument used at the ordinary Run boundary.
  var runRoute=Enum.Parse(mod.GetType("KingmakerMountedCombat.Domain.MountedChargeRequestRoute",true),"Run");
  var admission=controller.GetType().GetMethod("AdmitChargeCommand",F).GetParameters();
  Check(admission.Length==3 && admission[2].IsOptional && runRoute.Equals(admission[2].DefaultValue),"ordinary charge admission still defaults to Run");
  Set(owner,"Command",command);Set(controller,"chargeOwner",owner);Set(controller,"activeCommand",command);
  Check(!(bool)Call(controller,"AdmitChargeCommand",riderCommands,foreign,runRoute)&&Object.ReferenceEquals(Get(controller,"chargeOwner"),owner),"replacement admission drains first and refuses while native terminal remains unresolved");
  Check(!(bool)Call(controller,"TryDrainChargeOwnership","interrupt callback failed"),"partial native terminal cannot drain even after exact dequeue");
  Check(Object.ReferenceEquals(Get(controller,"chargeOwner"),owner)&&Object.ReferenceEquals(Get(controller,"activeCommand"),command),"controller retains exact owner and command after failed postcondition");
  Check(raw.GetValue(1)==null&&Object.ReferenceEquals(raw.GetValue(3),foreign)&&
   (int)queue.GetType().GetProperty("Count").GetValue(queue,null)==1,"exact native removal leaves unrelated slot and queue intact");
  Check(!(bool)commandType.GetProperty("IsActed").GetValue(command,null)&&!(bool)commandType.GetProperty("IsStarted").GetValue(foreign,null),"cleanup neither commits the attack nor starts foreign queued work");
  Check(!(bool)Call(controller,"AdmitChargeCommand",riderCommands,foreign,runRoute),"retained debt blocks new exact-rider commands");
  Check(!(bool)Call(controller,"AdmitsReaction",riderCommands)&&!(bool)Call(controller,"AdmitsReaction",mountCommands)&&(bool)Call(controller,"AdmitsReaction",foreignCommands)&&Object.ReferenceEquals(Get(controller,"chargeOwner"),owner),"a reaction is told of the same refusal beforehand, and asking changes nothing");
  Check((bool)Call(controller,"AdmitChargeCommand",foreignCommands,foreign,runRoute),"retained debt leaves unrelated actor admission alone");
  // Native terminal completion is an external observation in this detached probe.
  Set(command,"<IsFinished>k__BackingField",true);
  Check((bool)Call(controller,"TryDrainChargeOwnership","native terminal observed"),"second observed-terminal attempt drains retained original container: "+Call(controller,"get_ChargeCleanupStatus"));
  Check(Get(controller,"chargeOwner")==null&&Get(controller,"activeCommand")==null,"only a fully drained owner is released");
  Check((bool)Call(controller,"AdmitChargeCommand",riderCommands,foreign,runRoute),"ordinary action admission resumes after debt drains");
  Check((bool)Call(controller,"AdmitsReaction",riderCommands),"and so do reactions");
  var inAction=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,17L,0);
  Set(controller,"chargeOwner",inAction);
  var actionScope=(Action<bool>)Call(controller,"BeginChargeNativeAction",shell);
  Check(!(bool)Call(controller,"TryDrainChargeOwnership","reentrant save before process assignment")&&Object.ReferenceEquals(Get(controller,"chargeOwner"),inAction),"native action registration window retains owner before shell process assignment");
  actionScope(true);
  Check((bool)Call(controller,"TryDrainChargeOwnership","native action returned"),"normal action return permits observed process settlement without advancing it");
  // Exercise the actual Harmony12-patched native body, not a method-shape proxy.
  var actionPatches=mod.GetType("KingmakerMountedCombat.Integration.MountedPatchController",true);
  var actionBridge=actionPatches.GetNestedType("PatchBridge",F);
  var actionMethods=actionPatches.GetNestedType("PatchMethods",F);
  var actionCombat=actionBridge.GetField("Combat",F);var actionControls=actionBridge.GetField("NativeControls",F);
  var actionOldCombat=actionCombat.GetValue(null);var actionOldControls=actionControls.GetValue(null);
  var actionService=actionBridge.GetField("Service",F);var actionOldService=actionService.GetValue(null);
  var actionUnitType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
  var actionRider=Blank(actionUnitType);var actionMount=Blank(actionUnitType);
  actorIds.Add(actionRider,Guid.NewGuid().ToString("N"));actorIds.Add(actionMount,Guid.NewGuid().ToString("N"));
  var actionServiceType=mod.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true);
  var actionRegistryType=mod.GetType("KingmakerMountedCombat.Domain.MountedPairRegistry"+(char)96+"2",true).MakeGenericType(actionUnitType,actionServiceType);
  var actionIds=Delegate.CreateDelegate(typeof(Func<,>).MakeGenericType(actionUnitType,typeof(string)),
   typeof(ChargeOwnershipProbe).GetMethod("ActorId",F).MakeGenericMethod(actionUnitType));
  var actionRegistry=Activator.CreateInstance(actionRegistryType,F,null,new object[]{actionIds},null);
  var actionBoundaryService=Activator.CreateInstance(actionServiceType,F,null,new[]{Get(controller,"logger"),
   Activator.CreateInstance(mod.GetTypes().Single(t=>t.Name=="DiagnosticSettings")),actionRegistry},null);
  actionServiceType.GetProperty("CombatOwner",F).SetValue(actionBoundaryService,controller,null);
  var actionReservation=new object[]{new object(),Guid.NewGuid().ToString("N"),actionRider,actionMount,1L,actionBoundaryService,
   new Func<bool>(()=>true),new Func<bool>(()=>true),new Func<bool>(()=>true),null,null,6,null};
  Check((bool)Call(actionRegistry,"TryReserve",actionReservation),"native action callback fixture reserves exact actor owner");
  Call(actionRegistry,"Commit",actionReservation[9]);
  var actionBoundary=mod.GetType("KingmakerMountedCombat.Integration.NativeChargeActionBoundary",true);
  var codeInstruction=actionBoundary.GetMethod("Wrap",F).GetParameters()[0].ParameterType.GetGenericArguments()[0];
  var harmonyAssembly=codeInstruction.Assembly;
  var harmonyType=harmonyAssembly.GetType("Harmony12.HarmonyInstance",true);
  var harmonyMethod=harmonyAssembly.GetType("Harmony12.HarmonyMethod",true);
  var actionHarmony=harmonyType.GetMethod("Create",F).Invoke(null,new object[]{"KMC.detached.charge-action-exit"});
  var actionTranspiler=Activator.CreateInstance(harmonyMethod,new object[]{actionMethods.GetMethod("NativeAbilityActionTranspiler",F)});
  var actionPostfix=Activator.CreateInstance(harmonyMethod,new object[]{actionMethods.GetMethod("NativeAbilityActionPostfix",F)});
  var nativeAction=native.ManifestModule.ResolveMethod(0x06002737);
  var unavailablePrefix=Activator.CreateInstance(harmonyMethod,new object[]{typeof(ChargeOwnershipProbe).GetMethod("NativeUnavailable",F)});
  var noFxPrefix=Activator.CreateInstance(harmonyMethod,new object[]{typeof(ChargeOwnershipProbe).GetMethod("SkipExternalInterruptFx",F)});
  harmonyType.GetMethod("Patch",F).Invoke(actionHarmony,new object[]{native.ManifestModule.ResolveMethod(0x06002B48),unavailablePrefix,null,null});
  harmonyType.GetMethod("Patch",F).Invoke(actionHarmony,new object[]{native.ManifestModule.ResolveMethod(0x06002713),unavailablePrefix,null,null});
  harmonyType.GetMethod("Patch",F).Invoke(actionHarmony,new object[]{native.ManifestModule.ResolveMethod(0x06002733),noFxPrefix,null,null});
  harmonyType.GetMethod("Patch",F).Invoke(actionHarmony,new object[]{nativeAction,null,actionPostfix,actionTranspiler});
  try {
   actionCombat.SetValue(null,controller);actionControls.SetValue(null,null);actionService.SetValue(null,actionBoundaryService);
   commandType.GetProperty("Executor",F).SetValue(shell,actionRider,null);
   var throwingOwner=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,19L,0);
   Set(controller,"chargeOwner",throwingOwner);
   Exception nativeActionError=null;
   // Absent external Spell causes the real native body to throw before mutation.
   try{nativeAction.Invoke(shell,null);}catch(TargetInvocationException error){nativeActionError=error.InnerException;}
   Check(nativeActionError is NullReferenceException&&!(bool)Get(throwingOwner,"NativeActionInProgress")&&
    (bool)Get(throwingOwner,"NativeActionFailed"),"real native exceptional exit closes action scope and retires delivery without swallowing its exception");
   Check((bool)Call(controller,"TryDrainChargeOwnership","native action exception before registration")&&Get(controller,"chargeOwner")==null,
    "actual exceptional exit with no process drains exact ownership instead of stranding the save fence");
   var returningOwner=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,19L,0);
   Set(controller,"chargeOwner",returningOwner);Set(shell,"Spell",Blank(native.GetType("Kingmaker.UnitLogic.Abilities.AbilityData",true)));
   var nativeResult=nativeAction.Invoke(shell,null);
   Check(Convert.ToInt32(nativeResult)==1&&!(bool)Get(returningOwner,"NativeActionInProgress")&&
    !(bool)Get(returningOwner,"NativeActionFailed")&&!(bool)commandType.GetProperty("IsActed").GetValue(shell,null),
    "actual native early return preserves its result and closes scope without committing or fabricating an action");
   Check((bool)Call(controller,"TryDrainChargeOwnership","native early return settled"),"normal native return drains before any process acquisition");
   Set(shell,"Spell",null);
   var independentShell=Blank(shell.GetType());nativeActionError=null;
   try{nativeAction.Invoke(independentShell,null);}catch(TargetInvocationException error){nativeActionError=error.InnerException;}
   Check(nativeActionError is NullReferenceException&&Get(controller,"chargeOwner")==null,
    "unowned native action preserves the original exception without acquiring charge state");
  }finally{actionCombat.SetValue(null,actionOldCombat);actionControls.SetValue(null,actionOldControls);actionService.SetValue(null,actionOldService);
    commandType.GetProperty("Executor",F).SetValue(shell,null,null);}
  // Real native Execute registers before either returned-field assignment. No
  // native process is ticked in this detached probe; its end is an external input.
  var executionType=native.GetType("Kingmaker.Controllers.AbilityExecutionController",true);
  var processType=native.GetType("Kingmaker.Controllers.AbilityExecutionProcess",true);
  var executionContextType=native.GetType("Kingmaker.UnitLogic.Abilities.AbilityExecutionContext",true);
  var ruleType=native.GetType("Kingmaker.RuleSystem.Rules.Abilities.RuleCastSpell",true);
  var executor=Blank(executionType);
  var processList=Activator.CreateInstance(Field(executionType,"m_Abilities").FieldType);
  Set(executor,"m_Abilities",processList);
  var orphanContext=Blank(executionContextType);var orphanRule=Blank(ruleType);Set(orphanRule,"Context",orphanContext);
  var registeredOwner=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,20L,0);
  Set(controller,"chargeOwner",registeredOwner);
  var registeredScope=(Action<bool>)Call(controller,"BeginChargeNativeAction",shell);
  Check((bool)Call(controller,"CaptureChargeNativeRule",shell,orphanRule,executor),"owned action retains exact rule context and original executor before registration");
  var process=native.ManifestModule.ResolveMethod(0x06008FCA).Invoke(executor,new[]{orphanContext});
  Check(Get(shell,"<ExecutionProcess>k__BackingField")==null&&Get(orphanRule,"<ExecutionProcess>k__BackingField")==null,
   "real native registration precedes rule and shell process assignment");
  var actionSave=new object();
  Check(!(bool)Call(controller,"AcquireChargeSaveFence",actionSave)&&Object.ReferenceEquals(Get(controller,"chargeOwner"),registeredOwner),
   "save requested inside native action refuses before capture while exact registered process remains live");
  registeredScope(false);
  Check(Object.ReferenceEquals(Get(registeredOwner,"Process"),process)&&!(bool)Get(registeredOwner,"NativeActionInProgress")&&
   !(bool)Call(controller,"TryDrainChargeOwnership","native action failed after registration"),
   "exceptional scope retains original executor process even though both native result fields were never assigned");
  var unrelatedContext=Blank(executionContextType);
  var unrelatedProcess=native.ManifestModule.ResolveMethod(0x06008FCA).Invoke(executor,new[]{unrelatedContext});
  Check((int)Get(registeredOwner,"Processes").GetType().GetProperty("Count").GetValue(Get(registeredOwner,"Processes"),null)==1,
   "charge owner does not acquire unrelated native context");
  // Only simulate the inaccessible native completion observation, never invoke
  // a command, tick a coroutine, or change any action/resource state.
  Set(process,"<IsEnded>k__BackingField",true);
  var observeFault=mod.GetType("KingmakerMountedCombat.Integration.MountedChargeAdmissionFault",true).GetField("BeforeCleanupStep",F);
  observeFault.SetValue(null,new Action<string>(step=>{if(step=="observe-process")throw new InvalidOperationException("observer unavailable");}));
  try{
   Check(!(bool)Call(controller,"AcquireChargeSaveFence",actionSave)&&(bool)Get(registeredOwner,"ProcessObservationPending")&&
    Object.ReferenceEquals(Get(controller,"chargeOwner"),registeredOwner),"completed process cannot bypass an unresolved observation fault at save");
  }finally{observeFault.SetValue(null,null);}
  Check((bool)Call(controller,"AcquireChargeSaveFence",actionSave)&&Get(controller,"chargeOwner")==null&&
   !(bool)processType.GetProperty("IsEnded",F).GetValue(unrelatedProcess,null),
   "second exact observation drains retained debt without ending unrelated process or refunding the action");
  Call(controller,"ReleaseChargeSaveFence",actionSave);
  var failedObservationOwner=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,21L,0);
  Set(controller,"chargeOwner",failedObservationOwner);
  var failedObservationScope=(Action<bool>)Call(controller,"BeginChargeNativeAction",shell);
  observeFault.SetValue(null,new Action<string>(step=>{if(step=="observe-process")throw new InvalidOperationException("finally observation fault");}));
  try{
   failedObservationScope(false);
   Check(!(bool)Get(failedObservationOwner,"NativeActionInProgress")&&(bool)Get(failedObservationOwner,"ProcessObservationPending")&&
    (string)Get(failedObservationOwner,"ProcessObservationError")=="InvalidOperationException: finally observation fault"&&
    !(bool)Call(controller,"TryDrainChargeOwnership","exceptional observation failed"),
    "finally observation failure closes only the action scope, retains exact debt and cannot mask the native failure");
  }finally{observeFault.SetValue(null,null);}
  Check((bool)Call(controller,"TryDrainChargeOwnership","finally observation retry"),"later bounded observation drains the same retained failed owner");
  var replacementContext=Blank(executionContextType);var replacementRule=Blank(ruleType);Set(replacementRule,"Context",replacementContext);
  var replacementOwner=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,22L,0);
  Set(controller,"chargeOwner",replacementOwner);
  var replacementScope=(Action<bool>)Call(controller,"BeginChargeNativeAction",shell);
  Call(controller,"CaptureChargeNativeRule",shell,replacementRule,executor);
  var originalProcess=native.ManifestModule.ResolveMethod(0x06008FCA).Invoke(executor,new[]{replacementContext});
  var extraProcess=native.ManifestModule.ResolveMethod(0x06008FCA).Invoke(executor,new[]{replacementContext});
  replacementScope(true);
  Check((int)Get(replacementOwner,"Processes").GetType().GetProperty("Count").GetValue(Get(replacementOwner,"Processes"),null)==2&&
   !(bool)Call(controller,"TryDrainChargeOwnership","unexpected same-context process"),
   "unexpected same-context replacement retires delivery and retains both exact native processes");
  Set(originalProcess,"<IsEnded>k__BackingField",true);
  Check(!(bool)Call(controller,"TryDrainChargeOwnership","only original process ended")&&Object.ReferenceEquals(Get(controller,"chargeOwner"),replacementOwner),
   "finishing the original process cannot discard a still-live replacement");
  Set(extraProcess,"<IsEnded>k__BackingField",true);
  Check((bool)Call(controller,"TryDrainChargeOwnership","both original and replacement ended"),
   "all retained native process postconditions must pass before ownership drains");
  var first=new object();var second=new object();
  Check((bool)Call(controller,"AcquireChargeSaveFence",first),"settled save acquires exact operation fence");
  Call(controller,"ReleaseChargeSaveFence",second);
  Check(Object.ReferenceEquals(Get(controller,"chargeAdmissionFence"),first),"foreign completion cannot release save fence");
  var overlap=false;try{Call(controller,"AcquireChargeSaveFence",second);}catch(TargetInvocationException e){overlap=e.InnerException is InvalidOperationException;}
  Check(overlap&&Object.ReferenceEquals(Get(controller,"chargeAdmissionFence"),first),"overlapping save cannot steal operation fence");
  var persistence=Blank(mod.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true));Set(persistence,"combat",controller);
  Check(Call(persistence,"DrainForTeardown",0).ToString()=="Refused","selected pre-enumeration save refuses teardown before activeSave exists");
  Call(controller,"ReleaseChargeSaveFence",first);
  Check(Call(persistence,"DrainForTeardown",0).ToString()=="Clear","released pre-enumeration fence permits ordinary teardown");
  var faults=mod.GetType("KingmakerMountedCombat.Integration.MountedChargeAdmissionFault",true);
  var faultHook=faults.GetField("BeforeCleanupStep",F);
  var targetActorType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
  var combatStateType=native.GetType("Kingmaker.Controllers.Combat.UnitCombatState",true);
  var targetRider=Blank(targetActorType);var chargeTarget=Blank(targetActorType);var laterTarget=Blank(targetActorType);
  var targetState=Blank(combatStateType);Set(targetRider,"<CombatState>k__BackingField",targetState);
  var targetProperty=combatStateType.GetProperty("ManualTarget",F);
  var targetOwner=Call(controller,"CreateChargeOwner",targetRider,null,chargeTarget,riderCommands,mountCommands,shell,17L,0);
  Set(controller,"chargeOwner",targetOwner);Call(controller,"OwnChargeManualTarget",targetRider,chargeTarget);
  Check((bool)Get(targetOwner,"ManualTargetOwned")&&Object.ReferenceEquals(targetProperty.GetValue(targetState,null),chargeTarget),
   "charge retains exact native manual-target ownership before one-shot delivery");
  faultHook.SetValue(null,new Action<string>(step=>{if(step=="release-manual-target")throw new InvalidOperationException("target release fault");}));
  try{
   Check(!(bool)Call(controller,"AcquireChargeSaveFence",first)&&Object.ReferenceEquals(Get(controller,"chargeOwner"),targetOwner)&&
    Object.ReferenceEquals(targetProperty.GetValue(targetState,null),chargeTarget),"failed target cleanup retains exact owner and refuses capture");
  }finally{faultHook.SetValue(null,null);}
  var replacementState=Blank(combatStateType);targetProperty.SetValue(replacementState,laterTarget,null);
  Set(targetRider,"<CombatState>k__BackingField",replacementState);
  Check((bool)Call(controller,"AcquireChargeSaveFence",first)&&Get(controller,"chargeOwner")==null&&
   targetProperty.GetValue(targetState,null)==null&&Object.ReferenceEquals(targetProperty.GetValue(replacementState,null),laterTarget),
   "retry drains retained original native attack intent without touching replacement state");
  Call(controller,"ReleaseChargeSaveFence",first);
  targetOwner=Call(controller,"CreateChargeOwner",targetRider,null,chargeTarget,riderCommands,mountCommands,shell,17L,0);
  Set(controller,"chargeOwner",targetOwner);Call(controller,"OwnChargeManualTarget",targetRider,chargeTarget);
  targetProperty.SetValue(replacementState,laterTarget,null);
  Check((bool)Call(controller,"TryDrainChargeOwnership","later independent target")&&
   Object.ReferenceEquals(targetProperty.GetValue(replacementState,null),laterTarget),"charge cleanup preserves a later independent manual target");
  foreach(var boundary in new[]{"rider-remove","abandon-scheduler","shell-remove"}){
   raw.SetValue(command,1);add.Invoke(queue,new[]{command});
   var retained=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,17L,0);
   Set(retained,"Command",command);Set(controller,"chargeOwner",retained);Set(controller,"activeCommand",command);
   faultHook.SetValue(null,new Action<string>(step=>{if(step==boundary)throw new InvalidOperationException("injected "+step);}));
   try{
    Check(!(bool)Call(controller,"TryDrainChargeOwnership","injected "+boundary)&&Object.ReferenceEquals(Get(controller,"chargeOwner"),retained),"actual adapter retains owner when "+boundary+" throws");
    Check(!(bool)Call(controller,"AcquireChargeSaveFence",first),"actual pending cleanup defers save at "+boundary);
   }finally{faultHook.SetValue(null,null);}
   Check((bool)Call(controller,"AcquireChargeSaveFence",first)&&Get(controller,"chargeOwner")==null,"actual second attempt drains "+boundary+" before save readiness");
   Call(controller,"ReleaseChargeSaveFence",first);
   Check(Object.ReferenceEquals(raw.GetValue(3),foreign)&&!(bool)commandType.GetProperty("IsActed").GetValue(command,null),"fault retry preserves foreign command and commitment at "+boundary);
  }
  var leaseType=mod.GetType("KingmakerMountedCombat.Integration.MountedChargeLease",true);
  var restoreCounter=leaseType.GetMethod("TryRestoreChargingCounter",F);
  var agentType=native.GetType("Kingmaker.View.UnitMovementAgent",true);
  var counter=agentType.GetField("m_ChargingCounter",F);
  Check(counter.MetadataToken==0x040011B2,"exact charging counter observation token");
  var agent=Blank(agentType);
  counter.SetValue(agent,2);
  var releaseArgs=new object[]{agent,1,false};
  Check((bool)restoreCounter.Invoke(null,releaseArgs)&&(int)counter.GetValue(agent)==1&&(bool)releaseArgs[2],"restore balances KMC increment while preserving prior native charging");
  Check((bool)restoreCounter.Invoke(null,releaseArgs)&&(int)counter.GetValue(agent)==1,"charging retry does not decrement an already restored counter");
  Check(!(bool)restoreCounter.Invoke(null,new object[]{agent,1,false})&&(int)counter.GetValue(agent)==1,"external decrement before KMC release retains ambiguous debt");
  counter.SetValue(agent,3);
  Check(!(bool)restoreCounter.Invoke(null,new object[]{agent,1,false})&&(int)counter.GetValue(agent)==3,"unattributable counter change is retained without overwriting it");
  var unitType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
  var lease=Activator.CreateInstance(leaseType,F,null,new[]{Blank(unitType),Blank(unitType),Blank(unitType),Get(controller,"logger")},null);
  counter.SetValue(agent,1);Set(lease,"appliedMountAgent",agent);Set(lease,"chargingBefore",true);Set(lease,"chargingCounterBefore",1);
  var cleanupStep=mod.GetType("KingmakerMountedCombat.Domain.MountedChargeCleanupStep",true);
  var laterOwned=true;
  var lateStep=Activator.CreateInstance(cleanupStep,new object[]{"late native callback",new Func<bool>(()=>laterOwned),new Func<bool>(()=>{
   agentType.GetProperty("MaxSpeedOverride",F).SetValue(agent,(float?)7f,null);laterOwned=false;return true;})});
  var steps=Array.CreateInstance(cleanupStep,1);steps.SetValue(lateStep,0);
  var ledger=Activator.CreateInstance(mod.GetType("KingmakerMountedCombat.Domain.MountedChargeCleanupLedger",true),new object[]{steps});
  Set(lease,"cleanup",ledger);Call(ledger,"Attempt");
  Check((bool)Call(ledger,"get_Complete")&&!(bool)Call(lease,"get_RollbackComplete")&&(bool)Call(lease,"get_HasCleanupDebt"),"later native callback invalidating an earlier restore retains lease debt despite completed undo steps: "+Call(ledger,"Describe")+";nativeSpeed="+agentType.GetProperty("MaxSpeedOverride",F).GetValue(agent,null)+";rollback="+Call(lease,"get_RollbackComplete")+";debt="+Call(lease,"get_HasCleanupDebt"));
  agentType.GetProperty("MaxSpeedOverride",F).SetValue(agent,null,null);
  Check((bool)Call(lease,"get_RollbackComplete")&&!(bool)Call(lease,"get_HasCleanupDebt"),"final observed native postconditions drain only after residue is gone");
  var buffType=native.GetType("Kingmaker.UnitLogic.Buffs.Buff",true);
  var blueprint=Blank(native.GetType("Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff",true));
  Set(blueprint,"m_AssetGuid","f36da144a379d534cad8e21667079066");
  var armor=Blank(native.GetType("Kingmaker.UnitLogic.FactLogic.AddStatBonus",true));
  Set(armor,"Value",-2);Set(armor,"Stat",Enum.Parse(Field(armor.GetType(),"Stat").FieldType,"AC"));
  var configuredCondition=Blank(native.GetType("Kingmaker.UnitLogic.FactLogic.AddCondition",true));
  Set(configuredCondition,"Condition",Enum.Parse(Field(configuredCondition.GetType(),"Condition").FieldType,"StealthForbidden"));
  var attackBonus=Blank(native.GetType("Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus",true));
  Set(attackBonus,"NotAttackOfOpportunity",true);Set(attackBonus,"AttackBonus",1);
  var configuredValue=Blank(native.GetType("Kingmaker.UnitLogic.Mechanics.ContextValue",true));Set(configuredValue,"Value",2);Set(attackBonus,"Value",configuredValue);
  var configuredComponents=Array.CreateInstance(native.GetType("Kingmaker.Blueprints.BlueprintComponent",true),3);
  configuredComponents.SetValue(armor,0);configuredComponents.SetValue(configuredCondition,1);configuredComponents.SetValue(attackBonus,2);
  Set(blueprint,"Components",configuredComponents);var validateSurface=mod.GetType("KingmakerMountedCombat.Integration.MountedChargeBuffSurface",true).GetMethod("Read",F);
  var observed=validateSurface.Invoke(null,new[]{blueprint});
  Check(Object.ReferenceEquals(observed.GetType().GetProperty("Root",F).GetValue(observed,null),blueprint) &&
    (string)observed.GetType().GetProperty("Id",F).GetValue(observed,null)=="native-base","compiled charge admission accepts all three exact authored native components and their configuration");
  Set(configuredValue,"Value",3);var shapeRefused=false;try{validateSurface.Invoke(null,new[]{blueprint});}catch(TargetInvocationException e){shapeRefused=e.InnerException is InvalidOperationException;}
  Check(shapeRefused,"compiled charge admission refuses changed native buff consequences");Set(configuredValue,"Value",2);
  var incomplete=Array.CreateInstance(native.GetType("Kingmaker.Blueprints.BlueprintComponent",true),1);incomplete.SetValue(armor,0);Set(blueprint,"Components",incomplete);
  shapeRefused=false;try{validateSurface.Invoke(null,new[]{blueprint});}catch(TargetInvocationException e){shapeRefused=e.InnerException is InvalidOperationException;}
  Check(shapeRefused,"incomplete preview177 AddStatBonus-only assumption cannot qualify the native buff");
  var buffCollectionType=native.GetType("Kingmaker.UnitLogic.Buffs.BuffCollection",true);
  var contextType=native.GetType("Kingmaker.UnitLogic.Mechanics.MechanicsContext",true);
  var buff=Blank(buffType);var wrongBuff=Blank(buffType);var originalBuffs=Blank(buffCollectionType);var foreignBuffs=Blank(buffCollectionType);
  var stateType=native.GetType("Kingmaker.UnitLogic.UnitState",true);var state=Blank(stateType);
  var conditionType=native.GetType("Kingmaker.UnitLogic.UnitCondition",true);var condition=Enum.Parse(conditionType,"StealthForbidden");
  var conditionCounters=new sbyte[128];conditionCounters[40]=2;
  native.ManifestModule.ResolveField(0x040015F9).SetValue(state,conditionCounters);Set(lease,"appliedRiderState",state);
  Set(lease,"buffOwnerThread",System.Threading.Thread.CurrentThread.ManagedThreadId);
  var parent=Blank(contextType);var child=Blank(contextType);var otherChild=Blank(contextType);
  native.ManifestModule.ResolveField(0x04001707).SetValue(child,parent);
  native.ManifestModule.ResolveField(0x04001B6F).SetValue(buff,child);
  native.ManifestModule.ResolveField(0x04001B6F).SetValue(wrongBuff,otherChild);
  Set(lease,"appliedBuffCollection",originalBuffs);Set(lease,"buffAcquisitionContext",parent);
  var factOwner=Get(lease,"buffOwnership");var observer=leaseType.GetMethod("ObserveChargeBuffCreated",F);
  var activeAcquisition=leaseType.GetField("acquiringBuffLease",F);var previousAcquisition=activeAcquisition.GetValue(null);
  acquiredFact=buff;
  observeCreation=()=>{
   observer.Invoke(null,new[]{foreignBuffs,buff});observer.Invoke(null,new[]{originalBuffs,wrongBuff});
   Check(Call(factOwner,"get_Fact")==null,"compiled buff observer ignores foreign collection and acquisition context");
   observer.Invoke(null,new[]{originalBuffs,buff});
   Check(Object.ReferenceEquals(Call(factOwner,"get_Fact"),buff)&&!(bool)buffType.GetProperty("Active",F).GetValue(buff,null),"compiled buff observer captures exact fact before native activation");
  };
  try{
   activeAcquisition.SetValue(null,lease);
   var callbackType=typeof(Func<>).MakeGenericType(buffType);
   var callback=Delegate.CreateDelegate(callbackType,typeof(ChargeOwnershipProbe).GetMethod("ObserveThenReturn",F).MakeGenericMethod(buffType));
   Call(factOwner,"Acquire",callback);
  }finally{activeAcquisition.SetValue(null,previousAcquisition);observeCreation=null;acquiredFact=null;}
  Check((bool)Call(factOwner,"get_Acquired"),"exact observed native buff return completes acquisition");
  Set(lease,"buffOwnerThread",System.Threading.Thread.CurrentThread.ManagedThreadId+1);
  Check(!(bool)Call(lease,"TryUndoChargeBuff")&&!(bool)Call(factOwner,"get_RemovalAttempted")&&(bool)Call(factOwner,"get_Outstanding"),
   "wrong-thread buff cleanup retains ownership without invoking native removal or reading native residue");
  Set(lease,"buffOwnerThread",System.Threading.Thread.CurrentThread.ManagedThreadId);
  var conditionObserver=Get(lease,"buffCondition");var observerType=conditionObserver.GetType();
  var conditionComponent=Blank(native.GetType("Kingmaker.UnitLogic.FactLogic.AddCondition",true));
  native.ManifestModule.ResolveField(0x0400607B).SetValue(conditionComponent,buff);Set(conditionComponent,"Condition",condition);
  var invokeCondition=observerType.GetMethod("Invoke",F);var observeMutation=observerType.GetMethod("ObserveMutation",F);
  var nativeConditionCalls=0;
  Action addCondition=()=>{nativeConditionCalls++;conditionCounters[40]++;observeMutation.Invoke(null,new[]{state,condition,buff});};
  invokeCondition.Invoke(null,new object[]{state,condition,buff,conditionComponent,true,addCondition});
  Check(nativeConditionCalls==1&&conditionCounters[40]==3&&!(bool)Call(conditionObserver,"get_Drained"),"compiled observer retains exact native shared-counter acquisition without replay");
  conditionCounters[40]+=3; // Detached native boundary: unrelated owners acquire their contributions.
  Action removeCondition=()=>{nativeConditionCalls++;conditionCounters[40]--;observeMutation.Invoke(null,new[]{state,condition,null});throw new InvalidOperationException("callback after decrement");};
  var propagated=false;try{invokeCondition.Invoke(null,new object[]{state,condition,null,conditionComponent,false,removeCondition});}
  catch(TargetInvocationException e){propagated=e.InnerException is InvalidOperationException;}
  Check(propagated&&nativeConditionCalls==2&&conditionCounters[40]==5&&(bool)Call(conditionObserver,"get_Drained"),"compiled observer propagates callback failure after exact decrement and preserves all foreign contributions; propagated="+propagated+";calls="+nativeConditionCalls+";counter="+conditionCounters[40]+";facts="+Call(conditionObserver,"CaptureEvidence"));
  Check(observerType.GetField("current",F).GetValue(null)==null,"throwing native component callback closes its observation scope in finally");
  observeMutation.Invoke(null,new[]{state,condition,null});
  Check((bool)Call(conditionObserver,"get_Drained"),"later unrelated mutation cannot inherit a throwing component scope");
  var ruleContextType=native.GetType("Kingmaker.RuleSystem.RulebookEventContext",true);var ruleContext=Blank(ruleContextType);
  var stackField=native.ManifestModule.ResolveField(0x04004A3D);var stack=(System.Collections.IList)Activator.CreateInstance(stackField.FieldType);
  stackField.SetValue(ruleContext,stack);
  Func<bool> buffSettled=()=>(bool)Call(lease,"BuffResiduePostcondition",buff,ruleContext,System.Threading.Thread.CurrentThread.ManagedThreadId);
  var nativeFacts=native.ManifestModule.ResolveField(0x04006075);nativeFacts.SetValue(originalBuffs,Activator.CreateInstance(nativeFacts.FieldType));
  native.ManifestModule.ResolveField(0x04006961).SetValue(buff,true);
  var component=Blank(native.GetType("Kingmaker.UnitLogic.FactLogic.AddStatBonus",true));
  ((System.Collections.IList)Get(lease,"buffComponents")).Add(component);
  var listening=native.ManifestModule.ResolveField(0x0400607C);listening.SetValue(component,true);
  Check(!buffSettled(),"removed disposed buff with retained native event listener remains cleanup debt");
  listening.SetValue(component,false);
  var statType=native.GetType("Kingmaker.EntitySystem.Stats.ModifiableValue",true);var stat=Blank(statType);
  var modifiersField=native.ManifestModule.ResolveField(0x0400536A);modifiersField.SetValue(stat,Activator.CreateInstance(modifiersField.FieldType));
  var stats=Array.CreateInstance(statType,1);stats.SetValue(stat,0);Set(lease,"buffStats",stats);
  var modifier=Blank(native.GetType("Kingmaker.EntitySystem.Stats.ModifiableValue+Modifier",true));
  ((System.Collections.IList)Get(lease,"buffModifiers")).Add(modifier);
  var appliedTo=native.ManifestModule.ResolveField(0x04008C66);appliedTo.SetValue(modifier,stat);
  Check(!buffSettled(),"removed disposed buff with modifier AppliedTo retained remains cleanup debt");
  appliedTo.SetValue(modifier,null);
  stack.Add(Blank(native.GetType("Kingmaker.RuleSystem.Rules.RuleAttackRoll",true)));
  Check(!buffSettled(),"removed buff retains ownership during an in-flight native rule dispatch");
  stack.Clear();Set(lease,"buffOwnerThread",System.Threading.Thread.CurrentThread.ManagedThreadId+1);
  Check(!buffSettled(),"a foreign thread cannot establish native rule dispatch settlement");
  Set(lease,"buffOwnerThread",System.Threading.Thread.CurrentThread.ManagedThreadId);
  Check(buffSettled(),"exact native listeners lists and modifiers all drained establishes buff residue postcondition");
  foreach(var lifecycleToken in new[]{0x04006962,0x04006963,0x04006964}){
   var scopeFlag=native.ManifestModule.ResolveField(lifecycleToken);scopeFlag.SetValue(buff,true);
   Check(!buffSettled(),"native fact lifecycle scope retains cleanup debt: "+scopeFlag.Name);
   var beforeAttempt=(bool)Call(factOwner,"get_RemovalAttempted");
   Check(!(bool)Call(lease,"TryUndoChargeBuff")&&(bool)Call(factOwner,"get_RemovalAttempted")==beforeAttempt,
    "reentrant cleanup never removes a fact during "+scopeFlag.Name);
   scopeFlag.SetValue(buff,false);
  }
  Check(buffSettled(),"native lifecycle return permits later observed settlement without state fabrication");
  var nextContext=Blank(ruleContextType);stackField.SetValue(nextContext,Activator.CreateInstance(stackField.FieldType));
  ruleContext=nextContext;
  Check(buffSettled(),"native outer-event context replacement does not pin a stale context at acquisition");
  ruleContext=null;
  Check(!buffSettled(),"missing native rule context cannot prove settlement");
  Call(conditionObserver,"Release");
  var modern=Assembly.LoadFrom(Path.Combine(managed,"UnityModManager/0Harmony.dll"));
  var read=modern.GetType("HarmonyLib.PatchProcessor",true).GetMethods(F).Single(m=>m.Name=="GetOriginalInstructions"&&m.GetParameters().Length==2&&!m.GetParameters()[1].ParameterType.IsByRef);
  var legacyAssembly=observerType.GetMethod("Wrap",F).GetParameters()[0].ParameterType.GetGenericArguments()[0].Assembly;
  var instructionType=legacyAssembly.GetType("Harmony12.CodeInstruction",true);
  var listType=typeof(System.Collections.Generic.List<>).MakeGenericType(instructionType);
  foreach(var token in new[]{0x06002448,0x06002449,0x0600244A}){
   var original=native.ManifestModule.ResolveMethod(token);var input=(System.Collections.IList)Activator.CreateInstance(listType);
   foreach(var instruction in (System.Collections.IEnumerable)read.Invoke(null,new object[]{original,null})){
    var type=instruction.GetType();input.Add(Activator.CreateInstance(instructionType,new[]{type.GetField("opcode").GetValue(instruction),type.GetField("operand").GetValue(instruction)}));
   }
   var output=(System.Collections.IEnumerable)observerType.GetMethod("Wrap",F).Invoke(null,new object[]{input,original});var wrappers=0;var nativeCalls=0;
   foreach(var instruction in output){var operand=instructionType.GetField("operand").GetValue(instruction) as MethodBase;if(operand==null)continue;
    if(operand.DeclaringType==observerType)wrappers++;
    if(operand.DeclaringType==stateType&&(operand.MetadataToken==0x06001FB7||operand.MetadataToken==0x06001FB9))nativeCalls++;
   }
   Check(wrappers==1&&nativeCalls==0,"compiled transformer wraps exactly the pinned native condition mutation in "+original.Name);
  }
  var boundaryType=mod.GetType("KingmakerMountedCombat.Domain.MountedChargeBoundaryQueue",true);
  var kindType=mod.GetType("KingmakerMountedCombat.Domain.MountedChargeBoundaryKind",true);
  var boundaries=Activator.CreateInstance(boundaryType,true);Set(controller,"chargeBoundaries",boundaries);
  var writing=true;var retired=0;
  controller.GetType().GetProperty("ChargeArchiveWorkerRunning",F).SetValue(controller,new Func<bool>(()=>writing),null);
  var actorType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
  var destroyedOne=Blank(actorType);var destroyedTwo=Blank(actorType);
  Call(controller,"RetainDestroyedActorBoundary",destroyedOne,new Action(()=>retired+=1));
  Call(controller,"RetainDestroyedActorBoundary",destroyedTwo,new Action(()=>retired+=10));
  Call(controller,"RetainDestroyedActorBoundary",destroyedOne,new Action(()=>retired+=100));
  Call(controller,"ResumeChargeNativeBoundaries");
  Check(retired==0&&(bool)Call(controller,"get_ChargeNativeBoundaryPending"),"actual archive worker retains distinct actor retirement continuations");
  Check(!(bool)Call(controller,"AcquireChargeSaveFence",first),"new snapshot cannot cross retained native notifications");
  Check((bool)Call(controller,"ContinueChargeSaveFence",first),"same captured save can finish with post-save notifications queued");
  Check(!(bool)Call(controller,"ContinueChargeSaveFence",second),"foreign save cannot continue another operation's archive fence");
  Call(controller,"ReleaseChargeSaveFence",first);
  writing=false;Call(controller,"ResumeChargeNativeBoundaries");Call(controller,"ResumeChargeNativeBoundaries");
  Check(retired==110&&!(bool)Call(controller,"get_ChargeNativeBoundaryPending"),"actual settled retry retires both exact actors once and coalesces only duplicate identity");
  var movementType=mod.GetType("KingmakerMountedCombat.Integration.MountedMovementStateAdapter",true);
  var movement=Activator.CreateInstance(movementType,true);var allocationType=movementType.GetNestedType("Allocation",F);
  var allocations=(System.Collections.IDictionary)Get(movement,"allocations");
  allocations.Add(destroyedOne,Activator.CreateInstance(allocationType,true));allocations.Add(destroyedTwo,Activator.CreateInstance(allocationType,true));
  var unified=Blank(mod.GetType("KingmakerMountedCombat.Integration.UnifiedMountedTurnCoordinator",true));
  Set(unified,"participants",Activator.CreateInstance(Field(unified.GetType(),"participants").FieldType));Set(unified,"movementState",movement);
  writing=true;
  Call(controller,"RetainDestroyedActorBoundary",destroyedOne,new Action(()=>Call(unified,"RetireDestroyedActor",destroyedOne)));
  Check(allocations.Contains(destroyedOne)&&allocations.Contains(destroyedTwo),"archive holds actual native allocation records until retirement may execute");
  writing=false;Call(controller,"ResumeChargeNativeBoundaries");
  Check(!allocations.Contains(destroyedOne)&&allocations.Contains(destroyedTwo),"deferred production retirement removes exact stale allocation without changing foreign actor; fault="+Call(boundaries,"get_Fault"));
  var nativeController=Blank(native.GetType("TurnBased.Controllers.CombatController",true));
  var modeKind=Enum.Parse(kindType,"Mode");
  Set(controller,"chargeBoundaryPermitController",nativeController);Set(controller,"chargeBoundaryPermitKind",modeKind);
  Set(controller,"chargeBoundaryPermitValue",true);Set(controller,"chargeBoundaryPermit",true);
  Check((bool)Call(controller,"AdmitChargeNativeBoundary",nativeController,modeKind,true)&&!(bool)Get(controller,"chargeBoundaryPermit"),"actual exact native replay consumes its permit once");
  var patches=mod.GetType("KingmakerMountedCombat.Integration.MountedPatchController",true);
  var bridge=patches.GetNestedType("PatchBridge",F);var methods=patches.GetNestedType("PatchMethods",F);
  var bridgeCombat=bridge.GetField("Combat",F);var bridgePersistence=bridge.GetField("Persistence",F);
  var oldCombat=bridgeCombat.GetValue(null);var oldPersistence=bridgePersistence.GetValue(null);var notifications=0;
  var modeEvent=controller.GetType().GetEvent("ChargeNativeModeResumed",F);var onMode=new Action<bool>(value=>notifications++);
  modeEvent.GetAddMethod(true).Invoke(controller,new object[]{onMode});
  try{
   bridgeCombat.SetValue(null,controller);bridgePersistence.SetValue(null,null);
   methods.GetMethod("ChargeModeBoundaryPostfix",F).Invoke(null,new object[]{true,false});
   Check(notifications==0,"skipped native mode body does not emit KMC completion");
   methods.GetMethod("ChargeModeBoundaryPostfix",F).Invoke(null,new object[]{true,true});
   Check(notifications==1,"admitted native mode body emits one KMC completion");
   // Native Activate refreshes this handler on controller reactivation. Its
   // Enable/Disable bodies return before any mutation when m_Enabled already
   // equals the request. Execute that exact no-op body in both directions.
   var heldModeOwner=Call(controller,"CreateChargeOwner",null,null,null,riderCommands,mountCommands,shell,17L,0);
   Set(heldModeOwner,"NativeActionInProgress",true);
   Set(controller,"chargeOwner",heldModeOwner);Set(controller,"activeCommand",command);
   var modeAttempts=Call(controller,"get_ChargeCleanupAttemptCount");
   foreach(var enabled in new[]{false,true}){
    Set(nativeController,"m_Enabled",enabled);
    var arguments=new object[]{nativeController,enabled,false};var ran=false;Exception modeError=null;
    try{ran=(bool)methods.GetMethod("ChargeModeBoundaryPrefix",F).Invoke(null,arguments);}
    catch(TargetInvocationException e){modeError=e.InnerException;}
    Check(modeError==null&&ran&&!(bool)arguments[2]&&Object.ReferenceEquals(Get(controller,"chargeOwner"),heldModeOwner)&&
     Object.ReferenceEquals(Get(controller,"activeCommand"),command)&&Object.Equals(modeAttempts,Call(controller,"get_ChargeCleanupAttemptCount")),
     "native unchanged mode refresh retains exact command/charge ownership without a cleanup attempt: "+enabled+"; error="+(modeError==null?"none":modeError.GetType().Name));
    Call(nativeController,"HandleTurnBasedModeStateChanged",enabled);
    methods.GetMethod("ChargeModeBoundaryPostfix",F).Invoke(null,new object[]{enabled,arguments[2]});
    Check(notifications==1&&(bool)Get(nativeController,"m_Enabled")==enabled&&
     Object.ReferenceEquals(Get(controller,"chargeOwner"),heldModeOwner)&&!(bool)Call(controller,"get_ChargeNativeBoundaryPending"),
     "actual native no-op body preserves mode and owner without lifecycle cancellation or deferred work: "+enabled);
   }
   Set(controller,"chargeOwner",null);Set(controller,"activeCommand",null);
   Call(boundaries,"Enqueue",modeKind,nativeController,new Func<bool>(()=>true),new Action(()=>{}));
   foreach(var tickName in new[]{"ChargeTransitionTickPrefix","CombatControllerTickPrefix"})
    Check(!(bool)methods.GetMethod(tickName,F).Invoke(null,null),"actual pending native notification fences "+tickName);
   Call(controller,"ResumeChargeNativeBoundaries");
   foreach(var tickName in new[]{"ChargeTransitionTickPrefix","CombatControllerTickPrefix"})
    Check((bool)methods.GetMethod(tickName,F).Invoke(null,null),"settled native notification releases "+tickName);
  }finally{bridgeCombat.SetValue(null,oldCombat);bridgePersistence.SetValue(null,oldPersistence);modeEvent.GetRemoveMethod(true).Invoke(controller,new object[]{onMode});}
  Console.WriteLine("CHARGE OWNERSHIP ADAPTER PASS="+passed+" FAIL=0; detached, not native gameplay qualification");
 }
}
'@
try { [ChargeOwnershipProbe]::Run($managed,$dll) }
catch { Write-Output $_.Exception.ToString(); exit 1 }
