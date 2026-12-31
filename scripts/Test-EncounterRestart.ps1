# A fight that native ends and starts again before the mod's next update (a scene inside a fight). The product's own hooks, turn service
# and relationship service run on real native types in this process; only the game world around them is empty. No game is launched.
[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release',[string]$DllPath)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab=[IO.Path]::GetFullPath((Join-Path $repo '../..'))
$layout=(Get-Content -Raw (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed=Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data/Managed'
if(-not $DllPath){$DllPath=Join-Path $repo "bin/$Configuration/KingmakerMountedCombat.dll"}
$DllPath=(Resolve-Path -LiteralPath $DllPath).ProviderPath
if((Get-FileHash (Join-Path $managed 'Assembly-CSharp.dll')).Hash.ToLowerInvariant() -cne '3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb'){throw 'Installed native identity changed.'}
$tools=@('0Harmony.dll','dnlib.dll' | ForEach-Object { Join-Path $managed "UnityModManager/$_" })
foreach($tool in $tools){[void][Reflection.Assembly]::LoadFrom($tool)}
Add-Type -ReferencedAssemblies $tools -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using System.Runtime.Serialization;
public static class EncounterRestartProbe {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
 static int passed,failed;
 static readonly List<string> log=new List<string>();
 static Assembly native,mod;
 static Type T(string name){return mod.GetType("KingmakerMountedCombat."+name,true);}
 static Type N(string name){return native.GetType(name,true);}
 static object Blank(Type t){return FormatterServices.GetUninitializedObject(t);}
 static FieldInfo Field(Type t,string name){for(;t!=null;t=t.BaseType){var f=t.GetField(name,F)??t.GetField("<"+name+">k__BackingField",F);if(f!=null)return f;}throw new MissingFieldException(name);}
 static object Set(object o,string n,object v){Field(o.GetType(),n).SetValue(o,v);return o;}
 static object Get(object o,string n){return Field(o.GetType(),n).GetValue(o);}
 static object Call(object o,string n,params object[] args){
  for(var t=o as Type??o.GetType();t!=null;t=t.BaseType)foreach(var m in t.GetMethods(F))if(m.Name==n&&m.GetParameters().Length==args.Length)
   try{return m.Invoke(o is Type?null:o,args);}catch(TargetInvocationException e){throw new InvalidOperationException(n+": "+e.InnerException,e.InnerException);}
  throw new MissingMethodException(n);
 }
 static void Case(string text,Action body){
  try{body();passed++;Console.WriteLine("PASS "+text);}catch(Exception e){failed++;Console.WriteLine("FAIL "+text+": "+(e is Unmet?e.Message:e.ToString()));}
 }
 sealed class Unmet:Exception{internal Unmet(string m):base(m){}}
 static void Is(bool ok,string expected){if(!ok)throw new Unmet("expected "+expected);}
 sealed class Logger:RealProxy {
  internal Logger(Type t):base(t){}
  public override IMessage Invoke(IMessage m){var c=(IMethodCallMessage)m;var line=c.MethodName+" "+string.Join(" ",c.Args.Select(a=>""+a).ToArray());log.Add(line);
   if(broken!=null&&line.Contains(broken))return new ReturnMessage(new IOException("the log fails"),c);return new ReturnMessage(null,null,0,null,c);}
 }
 // One native world: the party's flag, its combat controller and as many mounted pairs as asked for.
 sealed class World {
  internal object Player,Controller,Turns,Hooks;
  internal readonly List<Pair> Pairs=new List<Pair>();
  internal World(int pairs){
   log.Clear();
   Player=Blank(N("Kingmaker.Player"));Controller=Blank(N("TurnBased.Controllers.CombatController"));
   var state=Set(Blank(Field(N("Kingmaker.Game"),"State").FieldType),"PlayerState",Player);
   var game=Set(Set(Blank(N("Kingmaker.Game")),"State",state),"TurnBasedCombatController",Controller);
   Field(N("Kingmaker.Game"),"s_Instance").SetValue(null,game);
   var logger=new Logger(T("Logging.IModLogger")).GetTransparentProxy();
   var settings=Activator.CreateInstance(mod.GetTypes().Single(t=>t.Name=="DiagnosticSettings"));
   settings.GetType().GetProperty("EnablePairedActivation",F).SetValue(settings,true,null);
   for(var i=0;i<pairs;i++)Pairs.Add(new Pair(i,logger,settings));
   var turns=T("Integration.UnifiedMountedTurnCoordinator");
   Turns=turns.GetConstructors(F)[0].Invoke(new[]{Pairs[0].Relationship,settings,Blank(T("Integration.MountedPairCommandScheduler")),logger});
   for(var i=1;i<pairs;i++)Call(Turns,"AddParticipant",Pairs[i].Relationship,Blank(T("Integration.MountedPairCommandScheduler")));
   var participants=((System.Collections.IEnumerable)Get(Turns,"participants")).Cast<object>().ToArray();
   for(var i=0;i<pairs;i++)Pairs[i].Turn=participants[i];
   Hooks=mod.GetTypes().Single(t=>t.Name=="PatchMethods");
   var bridge=mod.GetTypes().Single(t=>t.Name=="PatchBridge");
   Field(bridge,"UnifiedTurn").SetValue(null,Turns);Field(bridge,"Service").SetValue(null,Pairs[0].Relationship);
   Field(bridge,"Persistence").SetValue(null,null);
  }
  internal void Party(bool fights){Set(Player,"IsInCombat",fights);}
  internal void Update(){foreach(var p in Pairs)Call(p.Turn,"MaintainPairedLifetime");}
  // Native start and end as CombatController runs them, with the product's hooks around the native body.
  internal void Start(bool partyChanged){
   Is((bool)Call(Hooks,"PairedEncounterPrefix",Controller,partyChanged),"native start to run");
   Set(Controller,"Initialized",true);Set(Controller,"RoundNumber",1);
  }
  internal void End(){
   var state=new object[]{null};((Type)Hooks).GetMethod("NativeCombatEndPrefix",F).Invoke(null,state);
   Set(Controller,"Initialized",false);Set(Controller,"RoundNumber",0);
   Call(Hooks,"NativeCombatEndPostfix",Controller,state[0]);
  }
  // The hooks of an old end that arrives late: native itself changes nothing any more.
  internal void LateEnd(){
   var state=new object[]{null};((Type)Hooks).GetMethod("NativeCombatEndPrefix",F).Invoke(null,state);Call(Hooks,"NativeCombatEndPostfix",Controller,state[0]);
  }
  internal void Join(){foreach(var p in Pairs){p.Fights(true,true);}Party(true);}
  internal void FirstFight(){Update();Join();Start(true);foreach(var p in Pairs){Is(p.Activation!=null,"the first fight to be paired");
   // Native has asked the pair for its turn of this round. Builds before the rejoin repair do not remember that.
   try{Set(p.Turn,"preparedRound",1);}catch(MissingFieldException){}}}
  internal void Leave(Pair p,bool mountFirst){
   foreach(var mount in new[]{mountFirst,!mountFirst}){var unit=mount?p.Mount:p.Rider;Fight(unit,false);Call(Hooks,"PairedActorRemovalPrefix",Controller,unit);}
  }
 }
 // Three things need the engine. The Game type builds the whole game once: that is left out and each case sets its own. And the frame number
 // in log lines and the loading screen: the product is read into memory with these two reads answered by 0 and by none; the file is only read.
 static bool NoGame(){return false;}
 static string broken;
 static bool turnBased;
 static bool TurnBased(ref bool __result){__result=turnBased;return false;}
 static Assembly Product(string dll){
  var module=dnlib.DotNet.ModuleDefMD.Load(File.ReadAllBytes(dll));var answered=0;
  foreach(var type in module.GetTypes())foreach(var method in type.Methods)if(method.HasBody)foreach(var i in method.Body.Instructions){
   var called=i.Operand as dnlib.DotNet.IMethod;
   if(called!=null&&called.FullName=="System.Int32 UnityEngine.Time::get_frameCount()"){i.OpCode=dnlib.DotNet.Emit.OpCodes.Ldc_I4_0;i.Operand=null;answered++;}
   if(called!=null&&called.Name=="get_Instance"&&called.DeclaringType.FullName=="Kingmaker.EntitySystem.Persistence.LoadingProcess"){i.OpCode=dnlib.DotNet.Emit.OpCodes.Ldnull;i.Operand=null;}
  }
  if(answered==0)throw new InvalidOperationException("The product reads no frame number any more: load it unchanged.");
  using(var bytes=new MemoryStream()){module.Write(bytes);return Assembly.Load(bytes.ToArray());}
 }
 static void Fight(object unit,bool fights){Set(Get(unit,"CombatState"),"m_InCombat",fights);}
 sealed class Pair {
  internal object Rider,Mount,Relationship,Turn;
  internal object Activation{get{return Get(Turn,"activation");}}
  internal string Encounter{get{return Activation==null?null:""+Activation.GetType().GetProperty("EncounterId",F).GetValue(Activation,null);}}
  internal bool Armed{get{return Get(Turn,"armedRider")==Rider&&Get(Turn,"armedMount")==Mount;}}
  internal Pair(int index,object logger,object settings){
   Rider=Unit("rider"+index);Mount=Unit("mount"+index);
   var service=T("Integration.GameMountedRelationshipService");
   var unit=N("Kingmaker.EntitySystem.Entities.UnitEntityData");
   var id=Delegate.CreateDelegate(typeof(Func<,>).MakeGenericType(unit,typeof(string)),typeof(EncounterRestartProbe).GetMethod("Id",F).MakeGenericMethod(unit));
   var registry=Activator.CreateInstance(T("Domain.MountedPairRegistry"+(char)96+"2").MakeGenericType(unit,service),F&~BindingFlags.DeclaredOnly,null,new object[]{id},null);
   Relationship=Activator.CreateInstance(service,F&~BindingFlags.DeclaredOnly,null,new[]{logger,settings,registry},null);
   var runtime=Get(Relationship,"runtime");Set(runtime,"rider",Rider);Set(runtime,"mount",Mount);
   State("Mounted");
  }
  internal void State(string name){Set(Get(Relationship,"coordinator"),"State",Enum.Parse(T("Domain.RelationshipState"),name));}
  internal void Fights(bool rider,bool mount){Fight(Rider,rider);Fight(Mount,mount);}
 }
 static string Id<U>(U unit){return (string)Get(unit,"UniqueId");}
 static object Unit(string id){
  var unit=Set(Blank(N("Kingmaker.EntitySystem.Entities.UnitEntityData")),"UniqueId",id);
  return Set(unit,"CombatState",Blank(N("Kingmaker.Controllers.Combat.UnitCombatState")));
 }
 public static int Run(string managed,string dll){
  AppDomain.CurrentDomain.AssemblyResolve+=(s,a)=>{var leaf=new AssemblyName(a.Name).Name+".dll";
   foreach(var root in new[]{managed,Path.Combine(managed,"UnityModManager")}){var path=Path.Combine(root,leaf);if(File.Exists(path))return Assembly.LoadFrom(path);}return null;};
  native=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));mod=Product(dll);
  new HarmonyLib.Harmony("kmc.test.encounter-restart").Patch(N("Kingmaker.Game").GetConstructors(F).Single(c=>!c.IsStatic),
   new HarmonyLib.HarmonyMethod(typeof(EncounterRestartProbe).GetMethod("NoGame",F)));
  // Native reads the game's settings and mode here; the one case that needs it says what it answers.
  new HarmonyLib.Harmony("kmc.test.encounter-restart").Patch(N("TurnBased.Controllers.CombatController").GetMethod("IsInTurnBasedCombat",F),
   new HarmonyLib.HarmonyMethod(typeof(EncounterRestartProbe).GetMethod("TurnBased",F)));
  foreach(var mountFirst in new[]{false,true})Case("a fight that ends and starts again before any update is paired again, once ("+(mountFirst?"mount":"rider")+" leaves first)",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();var old=p.Encounter;
   w.Leave(p,mountFirst);Is(p.Activation==null&&!p.Armed,"the removal to retire the old turn ownership");
   w.Party(false);w.End();Is(p.Armed&&p.Activation==null,"the pair registered, and nothing prepared or granted, at the end of the fight");
   Is(Get(p.Turn,"pendingSplitMount")==null,"no exclusion of the old fight left");
   w.Join();w.Start(true);Is(p.Encounter!=null&&p.Encounter!=old,"one new paired encounter");
   Is(!log.Any(l=>l.Contains("without paired turns")),"no complaint");
  });
  Case("with an ordinary update between the fights the result is the same",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();var old=p.Encounter;w.Leave(p,false);w.Party(false);w.End();w.Update();w.Update();
   w.Join();w.Start(true);Is(p.Encounter!=null&&p.Encounter!=old,"one new paired encounter");
  });
  Case("two pairs are registered independently",()=>{
   var w=new World(2);w.FirstFight();w.Leave(w.Pairs[1],true);w.Leave(w.Pairs[0],false);w.Party(false);w.End();
   w.Join();w.Start(true);Is(w.Pairs.All(p=>p.Encounter!=null)&&w.Pairs[0].Encounter!=w.Pairs[1].Encounter,"one new encounter for each pair");
  });
  Case("native shutdown while the party still fights (turns switched off) registers nothing",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();w.Leave(p,false);p.Fights(false,false);w.End();
   Is(!p.Armed&&p.Activation==null,"no registration while the party fights");
  });
  foreach(var mount in new[]{false,true})Case("one actor still in combat ("+(mount?"mount":"rider")+") keeps the pair unregistered",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();w.Leave(p,false);p.Fights(!mount,mount);w.Party(false);w.End();Is(!p.Armed,"no registration");
  });
  Case("a dismounted pair is not registered, and its mount is free in the next fight",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();
   Fight(p.Rider,false);Call(w.Hooks,"PairedActorRemovalPrefix",w.Controller,p.Rider);Is(Get(p.Turn,"pendingSplitMount")==p.Mount,"the exclusion of the running fight");
   Fight(p.Mount,false);p.State("Unmounted");w.Party(false);w.End();
   Is(!p.Armed&&Get(p.Turn,"pendingSplitMount")==null,"neither a registration nor an old exclusion");
   w.Join();w.Start(true);Is(p.Activation==null&&!log.Any(l=>l.Contains("without paired turns")),"ordinary turns for both");
  });
  Case("the exclusion of a mount left in the fight lasts through a scene and ends with turn-based play",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();
   Fight(p.Rider,false);Call(w.Hooks,"PairedActorRemovalPrefix",w.Controller,p.Rider);p.State("Unmounted");
   turnBased=false;Call(p.Turn,"Update");Is(Get(p.Turn,"pendingSplitMount")==p.Mount,"the exclusion kept while the scene interrupts the same round");
   Set(w.Controller,"RoundNumber",2);Call(p.Turn,"Update");Is(Get(p.Turn,"pendingSplitMount")==null,"release in the next round");
   Set(p.Turn,"pendingSplitMount",p.Mount);Set(p.Turn,"pendingSplitRound",2);Set(w.Controller,"Initialized",false);Call(p.Turn,"Update");
   Is(Get(p.Turn,"pendingSplitMount")==null,"release when turns are switched off");
  });
  Case("a rider who dismounts keeps the mount waiting through a scene",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();
   Call(p.Turn,"SplitPairedActivationAtRound",Enum.Parse(T("Domain.CleanupTrigger"),"Manual"),1);p.State("Unmounted");
   turnBased=false;Is(!(bool)Call(p.Turn,"CanReplaceActivationForAdoption"),"the shared round kept during the scene");
   Set(w.Controller,"RoundNumber",2);Is((bool)Call(p.Turn,"CanReplaceActivationForAdoption"),"release in the next round");
   Set(w.Controller,"RoundNumber",1);Set(w.Controller,"Initialized",false);Is((bool)Call(p.Turn,"CanReplaceActivationForAdoption"),"release when turns are switched off");
  });
  foreach(var peace in new[]{false,true})Case("an end that a charge holds back leaves nothing of the old fight, and nobody is registered over its turn ("+(peace?"updates in between":"next fight at once")+")",()=>{
   var w=new World(2);var p=w.Pairs[0];var q=w.Pairs[1];w.FirstFight();
   Fight(p.Rider,false);Call(w.Hooks,"PairedActorRemovalPrefix",w.Controller,p.Rider);p.State("Unmounted");
   foreach(var one in w.Pairs)one.Fights(false,false);
   var turn=Set(Blank(N("TurnBased.Controllers.TurnController")),"Unit",q.Rider);Set(w.Controller,"m_CurrentTurn",turn);
   Call(w.Turns,"CompleteNativeEncounterEnd");Is(q.Activation!=null&&Get(p.Turn,"pendingSplitMount")==p.Mount,"nothing released while the party fights");
   w.Party(false);Call(w.Turns,"CompleteNativeEncounterEnd");
   Is(log.Any(l=>l.Contains("releasedExclusion="+Id(p.Mount))),"the released wait in the log");
   if(peace){w.Update();w.Update();}
   Is(q.Activation==null&&!q.Armed&&Get(p.Turn,"pendingSplitMount")==null,"neither the old turn, a registration nor the old wait");
   w.Join();Is((bool)Call(w.Hooks,"PairedEncounterPrefix",w.Controller,true)&&q.Activation==null,"the next start to run");
   Set(w.Controller,"m_CurrentTurn",null);foreach(var one in w.Pairs)one.Fights(false,false);w.Party(false);w.End();Is(q.Armed,"the pair registered at the next real end");
  });
  Case("a log that fails changes neither the end nor the start of a fight",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();w.Leave(p,false);w.Party(false);
   broken="Paired ";try{w.End();}finally{broken=null;}Is(p.Armed,"the pair registered");
   w=new World(1);p=w.Pairs[0];w.FirstFight();p.Fights(false,false);w.Party(false);broken="Paired ";try{w.End();}finally{broken=null;}
   Is(p.Armed&&p.Activation==null,"the old turn retired and the pair registered");
   w=new World(1);p=w.Pairs[0];w.Join();broken="without paired turns";try{w.Start(true);}finally{broken=null;}Is(p.Activation==null,"ordinary turns");
  });
  Case("another rider or mount since the fight: only the present pair is registered",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();w.Leave(p,false);w.Party(false);
   p.Mount=Unit("other mount");Set(Get(p.Relationship,"runtime"),"mount",p.Mount);w.End();Is(p.Armed,"the present pair");
  });
  Case("the end reported again in the new fight changes nothing",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();w.Leave(p,false);w.Party(false);w.End();w.End();w.Join();w.Start(true);var now=p.Encounter;var running=p.Activation;
   Is(now!=null,"a new paired encounter to disturb");w.LateEnd();w.LateEnd();Is(ReferenceEquals(p.Activation,running)&&p.Encounter==now,"the running encounter kept");
   w.Start(true);Is(ReferenceEquals(p.Activation,running)&&p.Encounter==now,"no second encounter");
  });
  Case("while a load replaces the world the end registers nothing",()=>{
   var w=new World(1);var p=w.Pairs[0];w.FirstFight();w.Leave(p,false);w.Party(false);
   var service=T("Integration.MountedPersistenceService");var persistence=Blank(service);var scope=Blank(Field(service,"restoreLoad").FieldType);
   Set(scope,"World",Blank(Field(scope.GetType(),"World").FieldType));Set(persistence,"restoreLoad",scope);
   Field(mod.GetTypes().Single(t=>t.Name=="PatchBridge"),"Persistence").SetValue(null,persistence);
   w.End();Is(!p.Armed,"no registration");
  });
  Case("a mounted pair that enters a fight unregistered is reported once",()=>{
   var w=new World(1);var p=w.Pairs[0];w.Join();w.Start(true);Is(p.Activation==null&&log.Count(l=>l.Contains("without paired turns"))==1,"one report and no invented turn");
  });
  Console.WriteLine("ENCOUNTER RESTART PASS="+passed+" FAIL="+failed+"; product hooks and services outside the game, not a game run");
  return failed;
 }
}
'@
Write-Host ("Judged DLL: {0} (SHA-256 {1})" -f $DllPath,(Get-FileHash -LiteralPath $DllPath).Hash.ToLowerInvariant())
try{$failures=[EncounterRestartProbe]::Run($managed,$DllPath)}catch{Write-Output $_.Exception.ToString();exit 1}
if($failures){throw 'Encounter restart regression'}
