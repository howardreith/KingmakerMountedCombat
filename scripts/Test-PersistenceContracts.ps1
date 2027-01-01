[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release')
$ErrorActionPreference='Stop'
$kmcRepo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$kmcLab=[IO.Path]::GetFullPath((Join-Path $kmcRepo '../..'))
$kmcLayout=(Get-Content -Raw (Join-Path $kmcLab 'environment-intake.json')|ConvertFrom-Json).requestedLayout
$kmcManaged=Join-Path $kmcLayout.kingmakerInstallDir 'Kingmaker_Data/Managed'
$kmcDll=Join-Path $kmcRepo "bin/$Configuration/KingmakerMountedCombat.dll"
$kmcOwned=Join-Path $kmcLab ('analysis-cache/chunk5-contract-tests/'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($kmcOwned)
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Reflection;
public static class KmcPersistenceContractProbe
{
    private static int passes;
    private static void Check(bool value, string label)
    {
        if(!value) throw new InvalidOperationException(label);
        passes++;
        Console.WriteLine("PASS "+label);
    }
    private static void SetMember(object instance, string name, object value)
    {
        var type=instance.GetType();var property=type.GetProperty(name);
        if(property!=null) property.SetValue(instance,value,null);
        else type.GetField(name).SetValue(instance,value);
    }

    // Ratnook door repair: native call order of the door transition route, read from the exact installed IL.
    private static System.Collections.Generic.List<MethodBase> RouteCalls(MethodInfo read, MethodBase method)
    {
        var found=new System.Collections.Generic.List<MethodBase>();
        foreach(var ins in (System.Collections.IEnumerable)read.Invoke(null,new object[]{method,null}))
        {
            var call=ins.GetType().GetField("operand").GetValue(ins) as MethodBase;
            if(call!=null) found.Add(call);
        }
        return found;
    }
    private static int RouteIndex(System.Collections.Generic.List<MethodBase> calls, Func<MethodBase,bool> match)
    {
        for(var i=0;i<calls.Count;i++) if(match(calls[i])) return i;
        return -1;
    }
    private static Func<MethodBase,bool> RouteRaise(string handler)
    {
        return m=>m.Name=="RaiseEvent" && m.IsGenericMethod && m.GetGenericArguments()[0].FullName==handler;
    }
    private static Func<MethodBase,bool> RouteToken(Assembly native, int token)
    {
        return m=>m.Module==native.ManifestModule && m.MetadataToken==token;
    }
    // Every instruction as (flow control, operand) so ordering checks can see branches, not only calls.
    private static System.Collections.Generic.List<object[]> RouteInstructions(MethodInfo read, MethodBase method)
    {
        var found=new System.Collections.Generic.List<object[]>();
        foreach(var ins in (System.Collections.IEnumerable)read.Invoke(null,new object[]{method,null}))
        {
            var opcode=(System.Reflection.Emit.OpCode)ins.GetType().GetField("opcode").GetValue(ins);
            found.Add(new object[]{opcode.FlowControl,ins.GetType().GetField("operand").GetValue(ins)});
        }
        return found;
    }
    private static int RouteInstructionIndex(System.Collections.Generic.List<object[]> instructions, Func<MethodBase,bool> match)
    {
        for(var i=0;i<instructions.Count;i++){var m=instructions[i][1] as MethodBase; if(m!=null && match(m)) return i;}
        return -1;
    }
    // Methods of the native assembly whose IL calls the exact method token (callvirt or call, little-endian token).
    private static System.Collections.Generic.List<string> RouteCallers(Assembly native, int token)
    {
        var callers=new System.Collections.Generic.List<string>();
        Type[] types;
        try { types=native.GetTypes(); } catch(ReflectionTypeLoadException e) { types=e.Types; }
        var t0=(byte)(token&0xFF); var t1=(byte)((token>>8)&0xFF); var t2=(byte)((token>>16)&0xFF); var t3=(byte)((token>>24)&0xFF);
        foreach(var type in types)
        {
            if(type==null) continue;
            foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly))
            {
                byte[] il=null;
                try { var body=method.GetMethodBody(); if(body!=null) il=body.GetILAsByteArray(); } catch { }
                if(il==null) continue;
                for(var i=0;i+4<il.Length;i++)
                    if((il[i]==0x6F||il[i]==0x28) && il[i+1]==t0 && il[i+2]==t1 && il[i+3]==t2 && il[i+4]==t3)
                    { callers.Add(type.FullName+"::"+method.Name); break; }
            }
        }
        return callers;
    }

    private static void VerifyNativeColdDescriptor(Assembly native, Assembly candidate, string owned)
    {
        var infoType=native.GetType("Kingmaker.EntitySystem.Persistence.SaveInfo",true);
        var expectedType=candidate.GetType("KingmakerMountedCombat.Diagnostics.RuntimeSaveDescriptor",true);
        var verify=candidate.GetType("KingmakerMountedCombat.Diagnostics.WorkingFixtureLoader",true)
            .GetMethod("VerifyDescriptor",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(var category in new[]{"Manual","Quick","Auto"})
        {
            var path=Path.Combine(owned,category+"_1.zks");
            var info=Activator.CreateInstance(infoType);var expected=Activator.CreateInstance(expectedType);
            foreach(var name in new[]{"Name","GameId","GameName"}) SetMember(info,name,"owned");
            SetMember(info,"FolderName",path);SetMember(info,"CompatibilityVersion",1);
            SetMember(info,"Type",Enum.Parse(infoType.GetNestedType("SaveType"),category));
            foreach(var pair in new[]{new[]{"InternalName","owned"},new[]{"FileName",Path.GetFileName(path)},
                new[]{"GameId","owned"},new[]{"GameName","owned"}}) SetMember(expected,pair[0],pair[1]);
            verify.Invoke(null,new object[]{info,expected,path,category});
            Check(true,"real native "+category+" descriptor admits only its declared category");
            bool rejected=false;
            try{verify.Invoke(null,new object[]{info,expected,path,category=="Manual"?"Quick":"Manual"});}
            catch(TargetInvocationException e){rejected=e.InnerException is InvalidOperationException;}
            Check(rejected,"real native "+category+" descriptor rejects category substitution");
            SetMember(expected,"GameId","foreign");rejected=false;
            try{verify.Invoke(null,new object[]{info,expected,path,category});}
            catch(TargetInvocationException e){rejected=e.InnerException is InvalidOperationException;}
            Check(rejected,"real native "+category+" descriptor retains campaign identity protection");
        }
    }

    // Reflection does not apply C# optional parameters; a trailing optional one
    // (the deferred wait's timeout description, 2026-11-22) takes its declared default.
    private sealed class PaddedConstructor
    {
        private readonly ConstructorInfo constructor;
        internal PaddedConstructor(ConstructorInfo constructor) { this.constructor = constructor; }
        internal object Invoke(object[] args)
        {
            var parameters = constructor.GetParameters();
            var full = new object[parameters.Length];
            for (var i = 0; i < parameters.Length; i++)
            {
                if (i < args.Length) { full[i] = args[i]; continue; }
                if (!parameters[i].IsOptional) throw new TargetParameterCountException("Missing required parameter " + parameters[i].Name);
                full[i] = parameters[i].DefaultValue;
            }
            return constructor.Invoke(full);
        }
    }

    private sealed class DisposeProbe : System.Collections.Generic.IEnumerator<object>
    {
        internal int Disposals, Moves;
        internal bool FailDispose, FailMove;
        internal Exception MoveException;
        public object Current { get { return null; } }
        object System.Collections.IEnumerator.Current { get { return Current; } }
        public bool MoveNext() { Moves++; if(MoveException!=null) throw MoveException; if(FailMove) throw new InvalidOperationException("native move"); return true; }
        public void Reset() { throw new NotSupportedException(); }
        public void Dispose() { Disposals++; if(FailDispose) throw new InvalidOperationException("owned disposal"); }
    }
    private static void VerifyNativeTouchCommitment(Assembly native, Assembly candidate)
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        Func<Type,object> blank=t=>System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
        var actorType=native.GetType("Kingmaker.EntitySystem.Entities.UnitEntityData",true);
        var descriptorType=native.GetType("Kingmaker.UnitLogic.UnitDescriptor",true);
        var partType=native.GetType("Kingmaker.UnitLogic.Parts.UnitPartTouch",true);
        var abilityType=native.GetType("Kingmaker.UnitLogic.Abilities.Ability",true);
        var dataType=native.GetType("Kingmaker.UnitLogic.Abilities.AbilityData",true);
        var commandType=native.GetType("Kingmaker.UnitLogic.Commands.UnitUseAbility",true);
        var baseCommand=native.GetType("Kingmaker.UnitLogic.Commands.Base.UnitCommand",true);
        var actor=blank(actorType);var descriptor=blank(descriptorType);
        actorType.GetField("<Descriptor>k__BackingField",flags).SetValue(actor,descriptor);
        var partsField=descriptorType.GetField("m_Parts",flags);
        var manager=Activator.CreateInstance(partsField.FieldType,new[]{descriptor});
        partsField.SetValue(descriptor,manager);
        var parts=(System.Collections.IDictionary)manager.GetType().GetField("m_Parts",flags).GetValue(manager);
        var command=blank(commandType);var ability=blank(abilityType);var data=blank(dataType);var part=blank(partType);
        var effect=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveEffectBoundary",true);
        var settle=effect.GetMethod("CommandNeedsSettlement",BindingFlags.Static|BindingFlags.NonPublic);
        var start=effect.GetMethod("MayStartDuringWait",BindingFlags.Static|BindingFlags.NonPublic);
        Check(!(bool)settle.Invoke(null,new[]{command}) && !(bool)start.Invoke(null,new[]{command}),
            "new unowned native cast cannot start during a save wait");
        baseCommand.GetField("<Executor>k__BackingField",flags).SetValue(command,actor);
        commandType.GetField("Spell").SetValue(command,data);
        abilityType.GetField("Data").SetValue(ability,data);
        partType.GetField("<Ability>k__BackingField",flags).SetValue(part,ability);
        parts.Add(partType,part);
        Check((bool)settle.Invoke(null,new[]{command}) && (bool)start.Invoke(null,new[]{command}),
            "exact native held-touch command starts and settles the already spent spell");
        commandType.GetField("Spell").SetValue(command,blank(dataType));
        Check(!(bool)settle.Invoke(null,new[]{command}) && !(bool)start.Invoke(null,new[]{command}),
            "another selected spell cannot use an existing touch part to bypass the wait");
        commandType.GetField("Spell").SetValue(command,data);parts.Remove(partType);
        Check(!(bool)settle.Invoke(null,new[]{command}) && !(bool)start.Invoke(null,new[]{command}),
            "removed native touch ownership cannot authorize stale delivery");
        parts.Add(partType,part);
        baseCommand.GetProperty("IsFinished").GetSetMethod(true).Invoke(command,new object[]{true});
        Check(!(bool)settle.Invoke(null,new[]{command}) && !(bool)start.Invoke(null,new[]{command}),
            "completed touch delivery cannot run again or delay the save");
    }

    // X05 (Hunting Grounds, 2026-12-22): a scripted kill ends an attacker between two hits of its full attack. Real native
    // objects and controller gates; only the object graph is built here. Not gameplay evidence.
    private static void VerifyFinalDeathStrandedCommand(Assembly native, Assembly candidate)
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        Func<string,Type> type=n=>native.GetType(n,true);
        Func<Type,object> blank=t=>System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
        var unitType=type("Kingmaker.EntitySystem.Entities.UnitEntityData");var descriptorType=type("Kingmaker.UnitLogic.UnitDescriptor");
        var stateType=type("Kingmaker.UnitLogic.UnitState");var lifeType=stateType.GetProperty("LifeState").PropertyType;
        var commandsType=type("Kingmaker.UnitLogic.Commands.UnitCommands");var commandType=type("Kingmaker.UnitLogic.Commands.Base.UnitCommand");
        var attackType=type("Kingmaker.UnitLogic.Commands.UnitAttack");var reactionType=type("Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity");
        var handleType=commandType.GetProperty("Animation").PropertyType;
        Action<Type,object,string,object> put=(owner,instance,name,value)=>{
            var field=owner.GetField(name,flags) ?? owner.GetField("<"+name+">k__BackingField",flags);
            if(field==null) throw new InvalidOperationException("Missing native member "+owner.Name+"."+name);
            field.SetValue(instance,value);
        };
        Func<string,bool,object> actor=(life,final)=>{
            var unit=blank(unitType);var descriptor=blank(descriptorType);var state=blank(stateType);
            put(unitType,unit,"Descriptor",descriptor);put(descriptorType,descriptor,"State",state);
            put(stateType,state,"LifeState",Enum.Parse(lifeType,life));put(stateType,state,"IsFinallyDead",final);
            put(unitType,unit,"Commands",Activator.CreateInstance(commandsType,new[]{unit}));
            return unit;
        };
        Func<object,object> commands=unit=>unitType.GetProperty("Commands").GetValue(unit,null);
        Func<object,Array> raw=unit=>(Array)commandsType.GetProperty("Raw").GetValue(commands(unit),null);
        // Between two hits: started, acted, no result, and the hit's animation still playing.
        Func<Type,object,bool,object> swing=(kind,unit,inRaw)=>{
            var command=blank(kind);var handle=blank(handleType);
            put(handleType.BaseType,handle,"IsReleased",true);
            put(commandType,command,"Executor",unit);put(commandType,command,"IsStarted",true);
            put(commandType,command,"IsActed",true);put(commandType,command,"Animation",handle);
            put(commandType,command,"Type",Enum.Parse(commandType.GetNestedType("CommandType"),"Standard"));
            if(inRaw) raw(unit).SetValue(command,(int)commandType.GetProperty("Type").GetValue(command,null));
            return command;
        };
        Func<object,bool> running=c=>(bool)commandType.GetProperty("IsRunning").GetValue(c,null);
        var interruptAll=commandsType.GetMethod("InterruptAll",new[]{typeof(bool)});
        Func<string,object,bool> ticks=(controller,unit)=>(bool)type("Kingmaker.Controllers.Units."+controller).GetMethod("ShouldTickOnUnit",flags)
            .Invoke(blank(type("Kingmaker.Controllers.Units."+controller)),new[]{unit});

        var effect0=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveEffectBoundary",true);
        var corpse=actor("Dead",true);var stranded=swing(attackType,corpse,true);
        interruptAll.Invoke(commands(corpse),new object[]{false});
        Check(running(stranded) && ReferenceEquals(raw(corpse).GetValue((int)commandType.GetProperty("Type").GetValue(stranded,null)),stranded),
            "native death interruption skips an acted attack whose animation still plays and leaves it running in its slot");
        Check(!ticks("UnitActionController",corpse) && !ticks("UnitLifeController",corpse),
            "no native controller ticks a finally dead unit, so neither its command nor its death interruption runs again");
        var fallen=actor("Dead",false);var retried=swing(attackType,fallen,true);
        Check(!ticks("UnitActionController",fallen) && ticks("UnitLifeController",fallen),
            "a dead unit that is not finally dead still gets its native death interruption every tick");
        var describe=effect0.GetMethod("ConditionOfCommand",BindingFlags.Static|BindingFlags.NonPublic);
        var corpseLine=(string)describe.Invoke(null,new object[]{stranded,false});var fallenLine=(string)describe.Invoke(null,new object[]{retried,false});
        Check(corpseLine.Contains("life=Dead; finallyDead=True; inGame=False; ") && corpseLine.Contains("; actionTick=False; awake=") && corpseLine.Contains("; body=<no view>") && fallenLine.Contains("finallyDead=False"),
            "a held save's line names life, presence and the native action controller's own decision: "+corpseLine);
        var retriedHandle=commandType.GetProperty("Animation").GetValue(retried,null);

        var effect=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveEffectBoundary",true);
        var settle=effect.GetMethod("CommandNeedsSettlement",BindingFlags.Static|BindingFlags.NonPublic);
        Func<object,bool> holds=c=>(bool)settle.Invoke(null,new[]{c});
        var living=actor("Conscious",false);var live=swing(attackType,living,true);
        put(unitType.BaseType,live.GetType().GetProperty("Executor").GetValue(live,null),"m_IsInGame",true);
        Check(((string)describe.Invoke(null,new object[]{live,false})).Contains("; inGame=True; actionTick=True; "),"a living unit's line says that the native action controller accepts it");
        Check(holds(live),"a living unit's attack with the same visible state still holds the save");
        Check(holds(swing(attackType,actor("Unconscious",false),true)),"an unconscious unit's running attack still holds the save");
        Check(holds(retried),"a dead unit's attack holds the save while native death still settles it");
        put(handleType.BaseType,retriedHandle,"IsFinished",true);
        interruptAll.Invoke(commands(fallen),new object[]{false});
        Check(!running(retried) && !holds(retried),"native death settles that attack itself once its animation ends");
        Check(holds(swing(attackType,actor("Dead",true),false)),"a command its own executor's native slots and queue do not hold stays protected");
        // A reaction already charged when its unit dies mid-swing: native death leaves the queue behind the skipped attack.
        Func<object,System.Collections.IEnumerable> queued=unit=>(System.Collections.IEnumerable)commandsType.GetProperty("Queue").GetValue(commands(unit),null);
        Func<object,int> depth=unit=>(int)queued(unit).GetType().GetProperty("Count").GetValue(queued(unit),null);
        Func<object,object> behind=unit=>{ var command=blank(reactionType);put(commandType,command,"Executor",unit);
            queued(unit).GetType().GetMethod("AddLast",new[]{commandType}).Invoke(queued(unit),new[]{command});return command; };
        var watcher=actor("Conscious",false);swing(attackType,watcher,true);
        Check(holds(behind(watcher)),"a living unit's queued reaction still holds the save");
        var slain=actor("Dead",true);var slainAttack=swing(attackType,slain,true);var owedReaction=behind(slain);
        interruptAll.Invoke(commands(slain),new object[]{false});
        Check(depth(slain)==1,"native death interruption that skips an acted attack also leaves the queue behind it");
        Check(!holds(slainAttack) && !holds(owedReaction),"a finally dead unit's queued reaction is stranded with its attack");
        var before=actor("Dead",true);swing(attackType,before,true);
        commandsType.GetMethod("Run",new[]{commandType}).Invoke(commands(before),new[]{blank(reactionType)});
        Check(depth(before)==0,"native Run refuses a dead unit, so nothing new can join a stranded command");
        var wrapper=candidate.GetType("KingmakerMountedCombat.Integration.MountedPairAttackCommand",true);
        var mounted=swing(wrapper,actor("Dead",true),true);
        var transactionType=candidate.GetType("KingmakerMountedCombat.Domain.MountedCombatTransaction",true);
        var transaction=Activator.CreateInstance(transactionType);
        wrapper.GetField("transaction",flags).SetValue(mounted,transaction);
        transactionType.GetMethod("Arm").Invoke(transaction,new[]{Enum.Parse(candidate.GetType("KingmakerMountedCombat.Domain.MountedCombatActionKind",true),"RiderMelee")});
        transactionType.GetMethod("AcceptTarget").Invoke(transaction,new object[]{"owned-target",true});
        transactionType.GetMethod("Arrive").Invoke(transaction,new object[]{"owned-target"});
        transactionType.GetMethod("TryStartSingleAttack").Invoke(transaction,new object[]{"owned-target"});
        Check(holds(mounted),"a mounted attack wrapper stays with its own pair cleanup and is never treated as stranded");
        Check(!holds(stranded),"a finally dead unit's stranded attack no longer holds the save");

        var owed=effect.GetMethod("StrandedCommands",BindingFlags.Static|BindingFlags.NonPublic);
        var end=effect.GetMethod("EndStrandedCommands",BindingFlags.Static|BindingFlags.NonPublic);
        Func<object,int> retire=unit=>{ var owing=(Array)owed.Invoke(null,new[]{unit});end.Invoke(null,new[]{unit});
            return owing.Length-((Array)owed.Invoke(null,new[]{unit})).Length; };
        Check(retire(living)==0 && running(live) && holds(live),"retirement leaves a living unit's attack untouched");
        Check(retire(corpse)==1 && !running(stranded) &&
            raw(corpse).GetValue((int)commandType.GetProperty("Type").GetValue(stranded,null))==null &&
            commandType.GetProperty("Result").GetValue(stranded,null).ToString()=="Interrupt",
            "the stranded attack ends through the native interruption and leaves its slot, so a revived unit cannot resume it");
        Check(retire(corpse)==0,"retirement is exactly once");
        Check(retire(slain)==2 && depth(slain)==0 && commandType.GetProperty("Result").GetValue(owedReaction,null).ToString()=="Interrupt",
            "retirement ends the queue left behind the stranded attack as well");
    }

    // Pro review R1 of af4108c6: what a refusal at the header really meets in Kingmaker 2.1.7b.
    private static void VerifyRefusedHeader(Assembly native, Assembly candidate, MethodInfo read)
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var managerType=native.GetType("Kingmaker.EntitySystem.Persistence.SaveManager",true);
        var step=managerType.GetNestedType("<SaveRoutine>d__46",BindingFlags.NonPublic).GetMethod("MoveNext",flags);
        var body=step.GetMethodBody();var il=body.GetILAsByteArray();
        var catches=new System.Collections.Generic.List<ExceptionHandlingClause>(body.ExceptionHandlingClauses).FindAll(c=>c.Flags==ExceptionHandlingClauseOptions.Clause).ToArray();
        Check(step.MetadataToken==0x0600BEF3 && catches.Length==1 && catches[0].CatchType==typeof(Exception) &&
            il[catches[0].HandlerOffset+catches[0].HandlerLength-2]==0xFE && il[catches[0].HandlerOffset+catches[0].HandlerLength-1]==0x1A,
            "native SaveRoutine rethrows from its only catch, the header block; it does not swallow the failure");
        var headers=new System.Collections.Generic.List<int>();
        for(var i=0;i+4<il.Length;i++) if(il[i]==0x72 && il[i+4]==0x70)
        { try{ if(step.Module.ResolveString(BitConverter.ToInt32(il,i+1))=="header") headers.Add(i); }catch(ArgumentException){} }
        var written=-1;
        for(var i=headers.Count==1?headers[0]+5:il.Length;written<0 && i+4<il.Length;i++) if(il[i]==0x6F)
        { try{ if(step.Module.ResolveMethod(BitConverter.ToInt32(il,i+1)).Name=="SaveJson") written=i; }catch(ArgumentException){} }
        Check(headers.Count==1 && headers[0]>=catches[0].TryOffset && written>headers[0] && written+5<=catches[0].TryOffset+catches[0].TryLength,
            "the one native header write, where Mounted Combat's hook runs, stands inside that rethrowing block");
        var update=RouteCalls(read,native.GetType("Kingmaker.EntitySystem.Persistence.LoadingProcess",true).GetMethod("Update",flags));
        var report=native.GetType("Kingmaker.Runner",true).GetMethod("ReportException",BindingFlags.Static|BindingFlags.Public);
        Check(RouteIndex(update,m=>m.Name=="Clear")>=0 && RouteIndex(update,m=>m.Name=="ReportException")>=0 &&
            RouteIndex(RouteCalls(read,report),m=>m.Name=="ResetToMainMenu")>=0,
            "an unknown failure in the native loading queue drops every queued operation and returns to the main menu");
        var saveType=native.GetType("Kingmaker.EntitySystem.Persistence.SaveInfo",true);
        var blank=new Func<Type,object>(t=>System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t));
        var recovery=candidate.GetType("KingmakerMountedCombat.Integration.NativeRefusedSaveRecovery",true);
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(recovery.TypeHandle);
        Check(true,"the refused save recovery binds the exact private save list, ironman and lock fields");
        var restore=recovery.GetMethod("RestoreList",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(var existing in new[]{true,false})
        {
            // SaveManager itself cannot be initialized outside the engine, so only the list step runs here.
            var saves=(System.Collections.IList)Activator.CreateInstance(managerType.GetField("m_SavedGames",flags).FieldType);
            var other=blank(saveType);var requested=blank(saveType);var prepared=blank(saveType);var folder=saveType.GetProperty("FolderName");
            if(existing) folder.SetValue(requested,"owned-previous.zks",null);folder.SetValue(prepared,"owned-new.zks",null);
            saves.Add(other);saves.Add(prepared);
            restore.Invoke(null,new[]{saves,requested,prepared});restore.Invoke(null,new[]{saves,requested,prepared});
            Check(saves.Count==(existing?2:1) && ReferenceEquals(saves[0],other) && (!existing||ReferenceEquals(saves[1],requested)) && !saves.Contains(prepared) &&
                folder.GetValue(prepared,null)==null,
                "a refused save leaves the native save list as its own worker failure would; previous archive="+existing);
        }
    }

    private static void VerifyStrandedRetirementOrder(Assembly candidate, MethodInfo read)
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var service=candidate.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true);
        var pin=RouteCalls(read,service.GetMethod("PinWorldSaveScope",flags));
        Check(RouteIndex(pin,m=>m.Name=="EvaluateSnapshotReadiness")>=0 && RouteIndex(pin,m=>m.Name=="AcquireWorldSaveFence")>=0 &&
            RouteIndex(pin,m=>m.DeclaringType!=null && m.DeclaringType.Name=="CompletedSaveFailureException")>=0,
            "the snapshot barrier verifies the whole world and refuses with the failure that retires only this save");
        Check(RouteIndex(pin,m=>m.Name=="RetireStrandedCommands"||m.Name=="EndStrandedCommands"||m.Name=="InterruptAll")<0,"the snapshot barrier ends no command");
        var ended=RouteCalls(read,candidate.GetType("KingmakerMountedCombat.Integration.MountedLifecycleSubscriber",true).GetMethod("HandlePartyCombatStateChanged",flags));
        var battle=RouteIndex(ended,m=>m.Name=="ObservePartyCombat");
        Check(battle>=0 && battle<RouteIndex(ended,m=>m.Name=="ClearPendingRangedTravel") && battle<RouteIndex(ended,m=>m.Name=="Observe"),
            "both native party combat events reach every queued save before any fallible work");
        foreach(var name in new[]{"EvaluateSaveEffects","SaveEffectsReady","EvaluateSnapshotReadiness"})
            Check(RouteIndex(RouteCalls(read,service.GetMethod(name,flags)),m=>m.Name=="RetireStrandedCommands"||m.Name=="EndStrandedCommands"||m.Name=="InterruptAll")<0,
                name+" only reads the world");
    }

    private static void VerifyNativeAbilitySettlement(Assembly native, Assembly candidate)
    {
        var controllerType=native.GetType("Kingmaker.Controllers.AbilityExecutionController",true);
        var processType=native.GetType("Kingmaker.Controllers.AbilityExecutionProcess",true);
        var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var field=controllerType.GetField("m_Abilities",flags);
        var controller=Activator.CreateInstance(controllerType);
        var list=(System.Collections.IList)field.GetValue(controller);
        var adapter=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveEffectBoundary",true);
        var read=adapter.GetMethod("HasUnresolvedAbilities",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{controllerType},null);
        Check(field.MetadataToken==0x04005D50 && !(bool)read.Invoke(null,new[]{controller}),
            "exact native empty ability controller is save-safe");
        var process=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(processType);
        list.Add(process);
        Check((bool)read.Invoke(null,new[]{controller}),"native ability effect remains unsettled without any live command");
        var firstAbility=adapter.GetMethod("FirstUnresolvedAbility",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{controllerType},null);
        var describeAbility=(string)adapter.GetMethod("DescribeAbility",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new[]{process});
        Check(ReferenceEquals(firstAbility.Invoke(null,new[]{controller}),process) && describeAbility.Contains("ended=False") &&
            describeAbility.Contains("caster=<none>") && list.Count==1,
            "the deferred save names the exact unfinished native ability process without retiring it");
        Check(list.Count==1 && object.ReferenceEquals(list[0],process) && processType.GetField("m_Process",flags).GetValue(process)==null,
            "save admission does not enumerate or retire native ability effects");
        processType.GetProperty("IsEnded").GetSetMethod(true).Invoke(process,new object[]{true});
        Check(!(bool)read.Invoke(null,new[]{controller}),"completed native ability awaiting controller retirement permits a save");
        list.Add(System.Runtime.Serialization.FormatterServices.GetUninitializedObject(processType));
        Check((bool)read.Invoke(null,new[]{controller}),"a second unfinished native spell cannot hide behind a completed process");
    }

    // Review of PR #31 (P2): a logger that throws must not interrupt save-scope cleanup. Every IModLogger call throws.
    private sealed class ThrowingLogger : System.Runtime.Remoting.Proxies.RealProxy
    {
        internal int Calls;
        internal ThrowingLogger(Type type) : base(type) {}
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage message)
        {
            Calls++;
            return new System.Runtime.Remoting.Messaging.ReturnMessage(new InvalidOperationException("terminal logger failed"),
                (System.Runtime.Remoting.Messaging.IMethodCallMessage)message);
        }
    }

    // Drives the actual compiled ReleaseSaveScope on a detached service: a completed save whose completion report throws
    // still releases its scope, its relationships' serialization suspension and the service's ownership fields, records
    // the completion, and leaves the next save and load admissible. No game is launched.
    private static void VerifySaveCompletionReportIsolation(Assembly candidate)
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var serviceType=candidate.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true);
        var scopeType=serviceType.GetNestedType("SaveScope",BindingFlags.NonPublic);
        var relationshipType=candidate.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true);
        var loggerType=candidate.GetType("KingmakerMountedCombat.Logging.IModLogger",true);
        var service=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(serviceType);
        var throwing=new ThrowingLogger(loggerType);
        serviceType.GetField("logger",flags).SetValue(service,throwing.GetTransparentProxy());
        var scope=Activator.CreateInstance(scopeType,true);
        scopeType.GetField("Completed",flags).SetValue(scope,true);
        var relationship=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(relationshipType);
        var suspended=relationshipType.GetProperty("SaveSerializationSuspended",flags);
        suspended.SetValue(relationship,true,null);
        var relationships=Array.CreateInstance(relationshipType,1);relationships.SetValue(relationship,0);
        scopeType.GetField("Relationships",flags).SetValue(scope,relationships);
        foreach(var field in new[]{"activeSave","drainingSave","releasingSave"}) serviceType.GetField(field,flags).SetValue(service,scope);
        var release=serviceType.GetMethod("ReleaseSaveScope",flags);
        Exception escaped=null;
        try { release.Invoke(service,new[]{scope}); } catch(TargetInvocationException error) { escaped=error.InnerException; }
        Check(throwing.Calls>=1,"the completion report actually reached the throwing logger");
        Check(escaped==null,"a throwing completion report does not escape save-scope release: "+(escaped==null?"":escaped.Message));
        Check((bool)scopeType.GetField("Released",flags).GetValue(scope) && !(bool)suspended.GetValue(relationship,null),
            "a throwing completion report still releases the scope and its relationships' serialization suspension");
        Check(serviceType.GetField("activeSave",flags).GetValue(service)==null && serviceType.GetField("drainingSave",flags).GetValue(service)==null &&
            serviceType.GetField("releasingSave",flags).GetValue(service)==null,
            "a throwing completion report still clears the active, draining and releasing save ownership");
        Check((int)serviceType.GetProperty("CompletedSaveCount",flags).GetValue(service,null)==1 &&
            serviceType.GetProperty("LastCompletedSave",flags).GetValue(service,null)!=null &&
            (int)serviceType.GetProperty("CompletedSaveReportFailureCount",flags).GetValue(service,null)==1,
            "the completion is recorded once and the failed report is counted, not lost");
        Check(!(bool)serviceType.GetProperty("HasActiveSaveScope",flags).GetValue(service,null) &&
            !(bool)serviceType.GetProperty("SaveDraining",flags).GetValue(service,null),
            "after a throwing completion report the next save and load are not held by the finished scope");
        var next=Activator.CreateInstance(scopeType,true);
        serviceType.GetField("activeSave",flags).SetValue(service,next);
        try { release.Invoke(service,new[]{next}); } catch(TargetInvocationException error) { escaped=error.InnerException; }
        Check(escaped==null && serviceType.GetField("activeSave",flags).GetValue(service)==null &&
            (int)serviceType.GetProperty("CompletedSaveCount",flags).GetValue(service,null)==1,
            "a subsequent (uncompleted) operation still acquires and releases ownership normally");
    }

    // Known issues S01 diagnostics (observation only; the saving report's cause is not established). Drives the actual
    // compiled save-began report and save-admission hold report on a detached service whose logger throws on every
    // call, and reads from IL that the began report runs only after the operation owns the save and that the admission
    // gate reports through one call that cannot change its answer. No game is launched.
    private static void VerifySaveObservationIsolation(Assembly candidate, MethodInfo read)
    {
        var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var serviceType=candidate.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true);
        var scopeType=serviceType.GetNestedType("SaveScope",BindingFlags.NonPublic);
        var loggerType=candidate.GetType("KingmakerMountedCombat.Logging.IModLogger",true);
        var service=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(serviceType);
        var throwing=new ThrowingLogger(loggerType);
        serviceType.GetField("logger",flags).SetValue(service,throwing.GetTransparentProxy());
        var scope=Activator.CreateInstance(scopeType,true);
        Exception escaped=null;
        try { serviceType.GetMethod("ReportBegunSave",flags).Invoke(service,new[]{scope}); } catch(TargetInvocationException error) { escaped=error.InnerException; }
        Check(throwing.Calls==1 && escaped==null && (int)serviceType.GetProperty("BegunSaveCount",flags).GetValue(service,null)==1 &&
            (int)serviceType.GetProperty("BegunSaveReportFailureCount",flags).GetValue(service,null)==1,
            "a throwing save-began report does not escape the operation's first step; the begin is counted and the failed report is counted");
        MethodBase begin=null; var reporters=0;
        foreach(var nested in serviceType.GetNestedTypes(BindingFlags.NonPublic))
            foreach(var method in nested.GetMethods(BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly))
            {
                System.Collections.Generic.List<MethodBase> calls;
                try { calls=RouteCalls(read,method); } catch(Exception) { continue; }
                if(RouteIndex(calls,m=>m.Name=="ReportBegunSave")<0) continue;
                reporters++; begin=method;
            }
        var owned=-1; var reported=-1; var index=0;
        if(begin!=null)
            foreach(var ins in (System.Collections.IEnumerable)read.Invoke(null,new object[]{begin,null}))
            {
                var opcode=(System.Reflection.Emit.OpCode)ins.GetType().GetField("opcode").GetValue(ins);
                var operand=ins.GetType().GetField("operand").GetValue(ins);
                var field=operand as FieldInfo; var call=operand as MethodBase;
                if(opcode==System.Reflection.Emit.OpCodes.Stfld && field!=null && field.Name=="activeSave") owned=index;
                if(call!=null && call.Name=="ReportBegunSave") reported=index;
                index++;
            }
        Check(reporters==1 && owned>=0 && reported>owned,
            "the save-began report has one caller, the operation's begin step, and runs only after that step owns the save");

        var hold=serviceType.GetMethod("ObserveSaveAdmissionHold",flags);
        var holds=serviceType.GetProperty("SaveAdmissionHoldCount",flags);
        var before=throwing.Calls; escaped=null;
        try
        {
            hold.Invoke(service,new object[]{false,null});
            Check(throwing.Calls==before && (int)holds.GetValue(service,null)==0, "an open save admission is not reported");
            hold.Invoke(service,new object[]{true,null}); hold.Invoke(service,new object[]{true,null}); hold.Invoke(service,new object[]{true,null});
            Check(throwing.Calls==before+1 && (int)holds.GetValue(service,null)==1, "a held save admission is reported once, not per query");
            hold.Invoke(service,new object[]{false,null}); hold.Invoke(service,new object[]{false,null});
            Check(throwing.Calls==before+2 && (int)holds.GetValue(service,null)==1, "the end of the hold is reported once");
        }
        catch(TargetInvocationException error) { escaped=error.InnerException; }
        Check(escaped==null,"a throwing logger never escapes the save admission gate: "+(escaped==null?"":escaped.Message));
        var gate=serviceType.GetMethod("NativeCombatBlocksSave",flags);
        var gateCalls=RouteCalls(read,gate);
        var observed=0; foreach(var call in gateCalls) if(call.Name=="ObserveSaveAdmissionHold") observed++;
        // Every write the observation makes, calls and fields alike: its own transition flag and its own counter only.
        var writes=new System.Collections.Generic.List<string>();
        foreach(var ins in (System.Collections.IEnumerable)read.Invoke(null,new object[]{hold,null}))
        {
            var opcode=(System.Reflection.Emit.OpCode)ins.GetType().GetField("opcode").GetValue(ins);
            var operand=ins.GetType().GetField("operand").GetValue(ins);
            var written=operand as FieldInfo; var called=operand as MethodBase;
            if((opcode==System.Reflection.Emit.OpCodes.Stfld || opcode==System.Reflection.Emit.OpCodes.Stsfld) && written!=null) writes.Add(written.Name);
            if(called!=null && called.Name.StartsWith("set_",StringComparison.Ordinal)) writes.Add(called.Name);
        }
        writes.Sort(StringComparer.Ordinal);
        Check(observed==1 && gate.ReturnType==typeof(bool) && hold.ReturnType==typeof(void) &&
            string.Join(",",writes.ToArray())=="saveAdmissionHoldObserved,set_SaveAdmissionHoldCount",
            "the native save gate reports through one void observation whose only writes are its own transition flag and counter ("+string.Join(",",writes.ToArray())+")");
        // The request line's new fields are built apart from it, so a failed read cannot lose the line.
        var describe=serviceType.GetMethod("DescribeNativeSaveOutcome",BindingFlags.Static|BindingFlags.NonPublic);
        var requestCalls=RouteCalls(read,serviceType.GetMethod("ObserveSaveRequest",flags));
        var described=0; foreach(var call in requestCalls) if(call.Name=="DescribeNativeSaveOutcome") described++;
        var guarded=false;
        foreach(var clause in describe.GetMethodBody().ExceptionHandlingClauses)
            if(clause.Flags==ExceptionHandlingClauseOptions.Clause && clause.CatchType==typeof(Exception) && clause.TryOffset==0) guarded=true;
        Check(described==1 && guarded && (string)describe.Invoke(null,new object[]{null,null,true})=="; nativeOutcome=unknown (no descriptor)",
            "the save request line takes its native-outcome fields from one helper whose whole body is guarded, and a request without a descriptor still reports");    }
    private static void VerifyNativeDeferredOwner(Assembly native, Assembly candidate)
    {
        var serviceType=candidate.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true);
        var faultType=serviceType.GetNestedType("SaveWaitFault",BindingFlags.NonPublic);
        var saveType=native.GetType("Kingmaker.EntitySystem.Persistence.SaveInfo",true);
        var faultSave=Activator.CreateInstance(saveType);
        var faultOwner=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(serviceType);
        var fault=faultType.GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic)[0].Invoke(new[]{faultOwner,faultSave});
        var claim=faultType.GetMethod("TryClaim",BindingFlags.Instance|BindingFlags.NonPublic);
        Check(!(bool)claim.Invoke(fault,new object[]{null}) && !(bool)claim.Invoke(fault,new[]{Activator.CreateInstance(saveType)}) &&
            (bool)claim.Invoke(fault,new[]{faultSave}) && !(bool)claim.Invoke(fault,new[]{faultSave}),
            "owned wait fault can affect only one exact native request");
        ((IDisposable)fault).Dispose();
        Check(!(bool)claim.Invoke(fault,new[]{faultSave}),"disposed wait fault cannot affect another save");
        var requireOwned=candidate.GetType("KingmakerMountedCombat.Integration.NativePersistenceIsolation",true)
            .GetMethod("RequireOwnedWrite",BindingFlags.Static|BindingFlags.NonPublic);
        var unboundRejected=false;
        try{requireOwned.Invoke(null,new[]{faultSave});}
        catch(TargetInvocationException e){unboundRejected=e.InnerException is InvalidOperationException;}
        Check(unboundRejected,"fault injection cannot arm outside isolated write authority");
        var ownerType=native.GetType("Kingmaker.EntitySystem.Persistence.LoadingProcess",true);
        var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var queuedType=ownerType.GetNestedType("QueuedProcess",BindingFlags.NonPublic);
        var process=queuedType.GetField("Process");
        var owner=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(ownerType);
        var queue=Activator.CreateInstance(ownerType.GetField("m_Queue",flags).FieldType);
        ownerType.GetField("m_Queue",flags).SetValue(owner,queue);
        var wrapperType=candidate.GetType("KingmakerMountedCombat.Domain.DeferredSaveEnumerator`1",true).MakeGenericType(typeof(object));
        var constructor=new PaddedConstructor(wrapperType.GetConstructors(flags)[0]);
        var currentInner=new DisposeProbe { FailDispose=true };
        var queuedInner=new DisposeProbe();
        var foreign=new DisposeProbe();
        var restored=0; var failures=0;
        Func<DisposeProbe,object> wrap=inner=>constructor.Invoke(new object[]{inner,
            new Func<bool>(()=>false),new Func<double>(()=>0),new Action(()=>{}),new Action(()=>{}),
            new Action(()=>restored++),30d,null});
        var current=wrap(currentInner);var next=wrap(queuedInner);
        wrapperType.GetMethod("Activate",flags).Invoke(current,new object[]{new Action(()=>{})});
        var record=Activator.CreateInstance(queuedType,true);process.SetValue(record,current);
        ownerType.GetField("m_CurrentProcess",flags).SetValue(owner,record);
        foreach(var item in new object[]{next,foreign})
        {
            var entry=Activator.CreateInstance(queuedType,true);process.SetValue(entry,item);
            queue.GetType().GetMethod("Enqueue").Invoke(queue,new[]{entry});
        }
        var adapter=candidate.GetType("KingmakerMountedCombat.Integration.NativeDeferredSave",true);
        var waiting=adapter.GetMethod("Waiting",BindingFlags.NonPublic|BindingFlags.Static);
        Check((bool)waiting.Invoke(null,new[]{owner}),"selected native queued save owns the live wait");
        var abandon=adapter.GetMethod("AbandonOwned",BindingFlags.NonPublic|BindingFlags.Static);
        var report=new Action<Exception>(e=>{failures++;});
        abandon.Invoke(null,new object[]{owner,report});abandon.Invoke(null,new object[]{owner,report});
        Check(!(bool)waiting.Invoke(null,new[]{owner}) && currentInner.Disposals==1 && queuedInner.Disposals==1 &&
            restored==1 && failures==1,"native owner cancellation releases current and queued owned iterators despite disposal failure");
        Check(foreign.Disposals==0 && (int)queue.GetType().GetProperty("Count").GetValue(queue,null)==2,
            "owned cleanup leaves foreign iterators and native queue mutation to native StopAll");
        ownerType.GetField("m_CurrentProcess",flags).SetValue(owner,null);
        Check(!(bool)waiting.Invoke(null,new[]{owner}),"no current save leaves the native loading predicate unchanged");

        var callbackField=queuedType.GetField("Callback");
        Check(callbackField.MetadataToken==0x04008CAF,"exact native completion callback signature");
        var tick=adapter.GetMethod("MoveNext",BindingFlags.Static|BindingFlags.NonPublic);
        var now=0d; var timeoutInner=new DisposeProbe(); var timeoutRestored=0;
        var timeout=constructor.Invoke(new object[]{timeoutInner,new Func<bool>(()=>false),
            new Func<double>(()=>now),new Action(()=>{}),new Action(()=>{}),new Action(()=>timeoutRestored++),30d,null});
        wrapperType.GetMethod("Activate",flags).Invoke(timeout,new object[]{new Action(()=>{})}); now=31;
        var failedRecord=Activator.CreateInstance(queuedType,true);process.SetValue(failedRecord,timeout);
        var callback=new Action(()=>{throw new Exception("Failed save callback must never run");});
        callbackField.SetValue(failedRecord,callback);ownerType.GetField("m_CurrentProcess",flags).SetValue(owner,failedRecord);
        Check(!(bool)tick.Invoke(null,new object[]{timeout,owner}) && callbackField.GetValue(failedRecord)==null &&
            timeoutInner.Disposals==1 && timeoutInner.Moves==0 && timeoutRestored==1 &&
            object.ReferenceEquals(ownerType.GetField("m_CurrentProcess",flags).GetValue(owner),failedRecord),
            "owned timeout retires only its success callback after full cleanup and retains native queue ownership");
        // X05: combat overtakes a waiting exploration save, here the travel autosave ahead of the native area unload.
        var fighting=false;var holds=adapter.GetMethod("HoldsCommands",BindingFlags.NonPublic|BindingFlags.Static);
        var travelInner=new DisposeProbe();var travelRestored=0;var queuedBefore=(int)queue.GetType().GetProperty("Count").GetValue(queue,null);
        var travel=constructor.Invoke(new object[]{travelInner,new Func<bool>(()=>{ if(fighting) throw new InvalidOperationException("combat began"); return false; }),
            new Func<double>(()=>0),new Action(()=>{}),new Action(()=>{}),new Action(()=>travelRestored++),30d,null,null,null,new Func<bool>(()=>fighting)});
        wrapperType.GetMethod("Activate",flags).Invoke(travel,new object[]{new Action(()=>{})});
        var travelRecord=Activator.CreateInstance(queuedType,true);process.SetValue(travelRecord,travel);callbackField.SetValue(travelRecord,callback);
        ownerType.GetField("m_CurrentProcess",flags).SetValue(owner,travelRecord);
        Check((bool)waiting.Invoke(null,new[]{owner}) && (bool)holds.Invoke(null,new[]{owner}),"a waiting exploration save holds new commands");
        fighting=true;
        Check((bool)waiting.Invoke(null,new[]{owner}) && !(bool)holds.Invoke(null,new[]{owner}),
            "combat lifts the command hold at once while the native queue still owns the unfinished wait");
        Check(!(bool)tick.Invoke(null,new object[]{travel,owner}) && callbackField.GetValue(travelRecord)==null && travelInner.Moves==0 &&
            travelInner.Disposals==1 && travelRestored==1 && !(bool)waiting.Invoke(null,new[]{owner}) &&
            (int)queue.GetType().GetProperty("Count").GetValue(queue,null)==queuedBefore,
            "the overtaken save retires unwritten without its success callback, and the native operations queued behind it remain");
        ownerType.GetField("m_CurrentProcess",flags).SetValue(owner,null);
        Check(!(bool)holds.Invoke(null,new[]{owner}),"no current save holds no command");
        foreach(var phase in new[]{"foreign","serialized","cleanup","unselected"})
        {
            var inner=new DisposeProbe { FailMove=phase=="foreign"||phase=="serialized",FailDispose=phase=="cleanup" };
            now=0;object iterator=inner;
            if(phase!="foreign") {
                iterator=constructor.Invoke(new object[]{inner,new Func<bool>(()=>phase=="serialized"),
                    new Func<double>(()=>now),new Action(()=>{}),new Action(()=>{}),new Action(()=>{}),30d,null});
                wrapperType.GetMethod("Activate",flags).Invoke(iterator,new object[]{new Action(()=>{})});
                now=31;
            }
            var entry=Activator.CreateInstance(queuedType,true);
            process.SetValue(entry,phase=="unselected"?(object)new DisposeProbe():iterator);
            callbackField.SetValue(entry,callback);ownerType.GetField("m_CurrentProcess",flags).SetValue(owner,entry);
            var rejected=false;
            try { tick.Invoke(null,new object[]{iterator,owner}); }
            catch(TargetInvocationException) { rejected=true; }
            Check(rejected && object.ReferenceEquals(callbackField.GetValue(entry),callback),
                "save recovery propagates "+phase+" failures without clearing a native callback");
        }
        foreach(var cleanupFails in new[]{false,true})
        {
            var marker=(Exception)Activator.CreateInstance(candidate.GetType(
                "KingmakerMountedCombat.Domain.CompletedSaveFailureException",true),
                BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{"completed failed worker"},null);
            var inner=new DisposeProbe {MoveException=marker,FailDispose=cleanupFails};
            var operation=constructor.Invoke(new object[]{inner,new Func<bool>(()=>true),
                new Func<double>(()=>0),new Action(()=>{}),new Action(()=>{}),new Action(()=>{}),30d,null});
            wrapperType.GetMethod("Activate",flags).Invoke(operation,new object[]{new Action(()=>{})});
            var entry=Activator.CreateInstance(queuedType,true);process.SetValue(entry,operation);
            callbackField.SetValue(entry,callback);ownerType.GetField("m_CurrentProcess",flags).SetValue(owner,entry);
            var threw=false;var result=true;
            try {result=(bool)tick.Invoke(null,new object[]{operation,owner});}catch(TargetInvocationException){threw=true;}
            Check(threw==cleanupFails && (cleanupFails ? object.ReferenceEquals(callbackField.GetValue(entry),callback) :
                !result && callbackField.GetValue(entry)==null) && inner.Disposals==1,
                "completed worker failure retires success only after complete cleanup; cleanup-fails="+cleanupFails);
        }
        ownerType.GetField("m_CurrentProcess",flags).SetValue(owner,null);

        var commandType=native.GetType("Kingmaker.UnitLogic.Commands.Base.UnitCommand",true);
        var attack=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(native.GetType("Kingmaker.UnitLogic.Commands.UnitAttack",true));
        var reaction=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(native.GetType("Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity",true));
        var effect=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveEffectBoundary",true);
        var settle=effect.GetMethod("CommandNeedsSettlement",BindingFlags.Static|BindingFlags.NonPublic);
        var mayStart=effect.GetMethod("MayStartDuringWait",BindingFlags.Static|BindingFlags.NonPublic);
        Check(!(bool)settle.Invoke(null,new[]{attack}) && !(bool)mayStart.Invoke(null,new[]{attack}),
            "unstarted native ordinary intent can snapshot without starting a new attack");
        Check((bool)settle.Invoke(null,new[]{reaction}) && (bool)mayStart.Invoke(null,new[]{reaction}),
            "already charged native reaction must start and settle before the snapshot");
        commandType.GetProperty("IsStarted").GetSetMethod(true).Invoke(attack,new object[]{true});
        Check((bool)settle.Invoke(null,new[]{attack}),"started native action remains outside the snapshot barrier");
        var describeCommand=(string)effect.GetMethod("DescribeCommand",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{null,attack,false});
        Check(describeCommand.Contains("type=Kingmaker.UnitLogic.Commands.UnitAttack") && describeCommand.Contains("started=True") &&
            describeCommand.Contains("ownership=raw") && describeCommand.Contains("executor=<none>") && describeCommand.Contains("reaction=False"),
            "the deferred save names the exact started native command that holds it");
        var mountedType=candidate.GetType("KingmakerMountedCombat.Integration.MountedPairAttackCommand",true);
        var mounted=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(mountedType);
        var transactionType=candidate.GetType("KingmakerMountedCombat.Domain.MountedCombatTransaction",true);
        var transaction=Activator.CreateInstance(transactionType);
        mountedType.GetField("transaction",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(mounted,transaction);
        var actionType=candidate.GetType("KingmakerMountedCombat.Domain.MountedCombatActionKind",true);
        transactionType.GetMethod("Arm").Invoke(transaction,new[]{Enum.Parse(actionType,"RiderMelee")});
        transactionType.GetMethod("AcceptTarget").Invoke(transaction,new object[]{"owned-target",true});
        commandType.GetProperty("IsStarted").GetSetMethod(true).Invoke(mounted,new object[]{true});
        Check(!(bool)settle.Invoke(null,new[]{mounted}),
            "running mounted approach wrapper can snapshot like unmounted native approach");
        transactionType.GetMethod("Arrive").Invoke(transaction,new object[]{"owned-target"});
        Check(!(bool)settle.Invoke(null,new[]{mounted}),
            "arrival alone is not the native attack start or a delivered effect");
        transactionType.GetMethod("TryStartSingleAttack").Invoke(transaction,new object[]{"owned-target"});
        Check((bool)settle.Invoke(null,new[]{mounted}),
            "started mounted native attack still waits for complete effects before saving");
        commandType.GetProperty("IsFinished").GetSetMethod(true).Invoke(mounted,new object[]{true});
        Check(!(bool)settle.Invoke(null,new[]{mounted}),"completed mounted attack does not delay the next native snapshot");
        commandType.GetProperty("IsFinished").GetSetMethod(true).Invoke(reaction,new object[]{true});
        Check(!(bool)settle.Invoke(null,new[]{reaction}),"completed native reaction does not delay its already delivered effect");
        var service=candidate.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true);
        var saveScope=service.GetNestedType("SaveScope",BindingFlags.NonPublic);
        var scope=Activator.CreateInstance(saveScope,true);
        var track=service.GetMethod("TrackNativeSave",BindingFlags.Static|BindingFlags.NonPublic);
        var beforeStep=saveScope.GetField("BeforeNativeStep",flags);
        var writerProbe=new DisposeProbe(); var barrierVisits=0;
        beforeStep.SetValue(scope,new Action(()=>{
            barrierVisits++;
            if(barrierVisits==2) throw new InvalidOperationException("charge barrier refused");
            Check(writerProbe.Moves==0,"charge barrier precedes first native save step");
        }));
        var fenced=(System.Collections.Generic.IEnumerator<object>)track.Invoke(null,new object[]{writerProbe,scope});
        Check(fenced.MoveNext() && writerProbe.Moves==1,"settled charge barrier permits one native step");
        var fenceRefused=false;
        try{fenced.MoveNext();}catch(InvalidOperationException error){fenceRefused=error.Message=="charge barrier refused";}finally{fenced.Dispose();}
        Check(fenceRefused && barrierVisits==2 && writerProbe.Moves==1 && writerProbe.Disposals==1,
            "later charge barrier refuses outside native catch without advancing the writer and disposes once");
        scope=Activator.CreateInstance(saveScope,true);
        var empty=new object[0];
        var tracked=(System.Collections.Generic.IEnumerator<object>)track.Invoke(null,new object[]{
            ((System.Collections.Generic.IEnumerable<object>)empty).GetEnumerator(),scope});
        var noSnapshotRejected=false;
        // Pin the exact reason: a bare InvalidOperationException here would also
        // be satisfied by an unrelated iterator-identity failure.
        try{tracked.MoveNext();}catch(InvalidOperationException error){noSnapshotRejected=error.Message.Contains("before its snapshot");}finally{tracked.Dispose();}
        Check(noSnapshotRejected,"empty native save enumeration cannot report a successful write");
        saveScope.GetField("Json",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(scope,"bounded snapshot");
        tracked=(System.Collections.Generic.IEnumerator<object>)track.Invoke(null,new object[]{
            ((System.Collections.Generic.IEnumerable<object>)empty).GetEnumerator(),scope});
        var foreignCompletionRejected=false;
        // A foreign iterator is rejected by the identity check that guards the
        // worker task, before the null-task check can be reached.
        try{tracked.MoveNext();}catch(InvalidOperationException error){foreignCompletionRejected=error.Message.Contains("save iterator identity changed");}finally{tracked.Dispose();}
        Check(foreignCompletionRejected,"snapshot data alone cannot turn a foreign empty iterator into a completed native write");

        var worker=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveWorkerBoundary",true);
        var nativeIterator=native.GetType("Kingmaker.EntitySystem.Persistence.SaveManager+<SaveRoutine>d__46",true);
        var taskField=nativeIterator.GetField("<saveTask>5__2",flags);
        var taskSource=new System.Threading.Tasks.TaskCompletionSource<bool>();
        var iteratorBlank=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(nativeIterator);
        taskField.SetValue(iteratorBlank,taskSource.Task);
        Check(taskField.MetadataToken==0x04008CEA &&
            object.ReferenceEquals(worker.GetMethod("TaskOf",BindingFlags.NonPublic|BindingFlags.Static)
                .Invoke(null,new[]{iteratorBlank}),taskSource.Task),
            "exact native iterator exposes its real background save task independently of enumerator completion");

        // A save scope may release its AI, control and serialization protections
        // only when no archive worker can still commit. Native StopAll disposes
        // the owned wrapper without the worker having finished, and nothing in
        // the engine can cancel a started worker, so a running task must defer
        // the release rather than allow it.
        var release=worker.GetMethod("CanReleaseScope",BindingFlags.NonPublic|BindingFlags.Static);
        var running=new System.Threading.Tasks.TaskCompletionSource<bool>();
        var finished=new System.Threading.Tasks.TaskCompletionSource<bool>();
        finished.SetResult(true);
        var broken=new System.Threading.Tasks.TaskCompletionSource<bool>();
        broken.SetException(new InvalidOperationException("owned serializer fault"));
        var stopped=new System.Threading.Tasks.TaskCompletionSource<bool>();
        stopped.SetCanceled();
        Check((bool)release.Invoke(null,new object[]{true,null}),
            "a save that never started a worker may release its scope immediately");
        Check(!(bool)release.Invoke(null,new object[]{true,running.Task}),
            "a running archive worker defers the owned save scope release");
        Check((bool)release.Invoke(null,new object[]{true,finished.Task}),
            "a completed archive worker releases the owned save scope");
        Check((bool)release.Invoke(null,new object[]{true,broken.Task}),
            "a faulted archive worker is finished and releases the owned save scope");
        Check((bool)release.Invoke(null,new object[]{true,stopped.Task}),
            "a canceled archive worker is finished and releases the owned save scope");
        // The step that publishes the worker can run after the cache was last
        // refreshed, so a scope whose cached task is null but whose routine
        // already carries a RUNNING worker must not be treated as releasable.
        // Reading only before MoveNext left exactly that window.
        var resolve=service.GetMethod("ResolveWorker",BindingFlags.NonPublic|BindingFlags.Static);
        var latePublish=new System.Threading.Tasks.TaskCompletionSource<bool>();
        var lateIterator=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(nativeIterator);
        taskField.SetValue(lateIterator,latePublish.Task);
        var lateScope=Activator.CreateInstance(saveScope,true);
        saveScope.GetField("Routine",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(lateScope,lateIterator);
        Check(saveScope.GetField("Worker",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(lateScope)==null,
            "a scope that has not cached its worker starts with none");
        var lateArgs=new object[]{lateScope,null};
        var lateOk=(bool)resolve.Invoke(null,lateArgs);
        var resolved=lateArgs[1];
        Check(lateOk && object.ReferenceEquals(resolved,latePublish.Task),
            "the release decision resolves a late-published worker from its own routine");
        Check(!(bool)release.Invoke(null,new object[]{true,resolved}),
            "a late-published running worker still defers the owned save scope release");
        latePublish.SetResult(true);
        var settledArgs=new object[]{lateScope,null};
        Check((bool)release.Invoke(null,new object[]{(bool)resolve.Invoke(null,settledArgs),settledArgs[1]}),
            "that same late-published worker releases once it finishes");
        // Ownership must be ESTABLISHED, not merely unobserved. A scope that
        // never began enumeration, or none at all, genuinely owns no worker; a
        // routine whose field cannot be read answers nothing and must defer.
        var emptyScope=Activator.CreateInstance(saveScope,true);
        var emptyArgs=new object[]{emptyScope,null};
        Check((bool)resolve.Invoke(null,emptyArgs) && emptyArgs[1]==null,
            "a scope whose enumeration never began establishes that it owns no worker");
        var nullArgs=new object[]{null,null};
        Check((bool)resolve.Invoke(null,nullArgs) && nullArgs[1]==null,
            "no scope at all establishes that there is no owned worker");
        Check(!(bool)release.Invoke(null,new object[]{false,null}),
            "an unestablished worker answer defers instead of releasing");
        Check(!(bool)release.Invoke(null,new object[]{false,finished.Task}),
            "an unestablished answer defers even when the observed task has finished");
        // A routine that is not the native save iterator owns no worker of ours,
        // which is a real answer rather than an unreadable one.
        var readWorker=worker.GetMethod("TryReadWorker",BindingFlags.NonPublic|BindingFlags.Static);
        var foreignArgs=new object[]{System.Linq.Enumerable.Empty<object>().GetEnumerator(),null};
        Check((bool)readWorker.Invoke(null,foreignArgs) && foreignArgs[1]==null,
            "a foreign routine establishes that no owned archive worker exists");
        var nativeBlankArgs=new object[]{System.Runtime.Serialization.FormatterServices.GetUninitializedObject(nativeIterator),null};
        Check((bool)readWorker.Invoke(null,nativeBlankArgs) && nativeBlankArgs[1]==null,
            "the native iterator with no published task establishes that none started");
        var nullRoutineArgs=new object[]{null,null};
        Check(!(bool)readWorker.Invoke(null,nullRoutineArgs),
            "a missing routine establishes nothing about owned worker ownership");
        // What happened to an interrupted save's archive is decided at the commit
        // boundary, never inferred from task state. The native commit is
        // File.Replace returning; descriptor rebinding, ownership completion,
        // worker cleanup and notification all run after it and can throw without
        // un-writing the bytes. A faulted worker therefore does not establish
        // that nothing was written, and never establishes unchanged old bytes.
        var outcomeType=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveCommitOutcome",true);
        var decide=outcomeType.GetMethod("Decide",BindingFlags.NonPublic|BindingFlags.Static);
        var kindType=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveCommitKind",true);
        Func<string,object> kind=n=>Enum.Parse(kindType,n);
        Func<bool,Func<string,bool>> onDisk=present=>(Func<string,bool>)(p=>present);
        var target=@"C:\saves\Manual_300_KMC_P01.zks";
        var prepared=@"C:\saves\Manual_301_KMC_P01.zks";
        Check(decide.Invoke(null,new object[]{4,4,null,target,prepared,onDisk(true)}).Equals(kind("NotWritten")),
            "no commit during the operation reports that nothing was written");
        Check(decide.Invoke(null,new object[]{4,5,target,target,prepared,onDisk(true)}).Equals(kind("Committed")),
            "a commit on the requested archive reports the save as written");
        // The post-commit fault case: the worker committed and then failed. The
        // decision sees only the commit boundary, so it still reports written.
        Check(decide.Invoke(null,new object[]{4,5,prepared,target,prepared,onDisk(true)}).Equals(kind("Committed")),
            "a commit on this operation's own prepared leaf still reports the save as written");
        Check(decide.Invoke(null,new object[]{4,5,@"C:\saves\Manual_900_OTHER.zks",target,prepared,onDisk(true)}).Equals(kind("Unconfirmed")),
            "a commit that belongs to another operation leaves this outcome unconfirmed");
        Check(decide.Invoke(null,new object[]{4,5,target,target,prepared,onDisk(false)}).Equals(kind("Unconfirmed")),
            "a recorded commit whose archive is absent is unconfirmed rather than written");
        Check(decide.Invoke(null,new object[]{4,5,null,target,prepared,onDisk(true)}).Equals(kind("Unconfirmed")),
            "a commit with no recorded destination leaves this outcome unconfirmed");
        Check(decide.Invoke(null,new object[]{4,4,target,null,null,onDisk(true)}).Equals(kind("NotWritten")),
            "a first-ever save with no previous archive still reports nothing written");

        // Teardown: the verdict a caller must CONSUME. Refused means nothing was
        // released -- an expired bounded wait is not evidence of safety, and an
        // unestablished answer never authorizes cleanup. Exercised on a bare
        // service with real scopes and real tasks; the service keeps this path
        // logger-free precisely so it can be.
        var bare=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(service);
        var relationshipType=candidate.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true);
        var controlsType=candidate.GetType("KingmakerMountedCombat.Integration.NativeMountedControlService",true);
        service.GetField("relationship",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(bare,
            System.Runtime.Serialization.FormatterServices.GetUninitializedObject(relationshipType));
        service.GetField("controls",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(bare,
            System.Runtime.Serialization.FormatterServices.GetUninitializedObject(controlsType));
        var activeField=service.GetField("activeSave",BindingFlags.Instance|BindingFlags.NonPublic);
        var teardown=service.GetMethod("DrainForTeardown",BindingFlags.Instance|BindingFlags.NonPublic);
        var verdictType=candidate.GetType("KingmakerMountedCombat.Domain.OwnedWorkerTeardownVerdict",true);
        Func<string,object> verdict=n=>Enum.Parse(verdictType,n);
        var releasedField=saveScope.GetField("Released",BindingFlags.Instance|BindingFlags.NonPublic);
        var workerField=saveScope.GetField("Worker",BindingFlags.Instance|BindingFlags.NonPublic);
        Check(teardown.Invoke(bare,new object[]{50}).Equals(verdict("Clear")),
            "teardown with nothing owned is clear");
        var settledScope=Activator.CreateInstance(saveScope,true);
        var settledTask=new System.Threading.Tasks.TaskCompletionSource<bool>(); settledTask.SetResult(true);
        workerField.SetValue(settledScope,settledTask.Task);
        activeField.SetValue(bare,settledScope);
        Check(teardown.Invoke(bare,new object[]{50}).Equals(verdict("Settled")) &&
            (bool)releasedField.GetValue(settledScope) && activeField.GetValue(bare)==null,
            "teardown finalizes an active, settled, never-abandoned scope exactly once");
        Check(teardown.Invoke(bare,new object[]{50}).Equals(verdict("Clear")),
            "a second teardown after finalization finds nothing owned");
        var liveScope=Activator.CreateInstance(saveScope,true);
        var liveTask=new System.Threading.Tasks.TaskCompletionSource<bool>();
        workerField.SetValue(liveScope,liveTask.Task);
        activeField.SetValue(bare,liveScope);
        var teardownClock=System.Diagnostics.Stopwatch.StartNew();
        var liveVerdict=teardown.Invoke(bare,new object[]{80});
        Check(liveVerdict.Equals(verdict("Refused")) && !(bool)releasedField.GetValue(liveScope) &&
            object.ReferenceEquals(activeField.GetValue(bare),liveScope) && teardownClock.ElapsedMilliseconds<5000,
            "teardown refuses a live worker after its bounded wait and releases nothing");
        Check(teardown.Invoke(bare,new object[]{80}).Equals(verdict("Refused")) && !(bool)releasedField.GetValue(liveScope),
            "a repeated teardown request while still live refuses again without releasing");
        liveTask.SetResult(true);
        Check(teardown.Invoke(bare,new object[]{80}).Equals(verdict("Settled")) &&
            (bool)releasedField.GetValue(liveScope) && activeField.GetValue(bare)==null,
            "the same scope is finalized exactly once when its worker settles");
        var idleScope=Activator.CreateInstance(saveScope,true);
        activeField.SetValue(bare,idleScope);
        Check(teardown.Invoke(bare,new object[]{50}).Equals(verdict("Settled")) && (bool)releasedField.GetValue(idleScope),
            "teardown finalizes a scope whose enumeration never started a worker without waiting");

        var yieldedScope=Activator.CreateInstance(saveScope,true);
        saveScope.GetField("Began",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(yieldedScope,true);
        activeField.SetValue(bare,yieldedScope);
        Check(teardown.Invoke(bare,new object[]{0}).Equals(verdict("Refused")) && !(bool)releasedField.GetValue(yieldedScope),
            "a begun iterator before worker creation refuses teardown and retains its scope");
        workerField.SetValue(yieldedScope,settledTask.Task);
        Check(teardown.Invoke(bare,new object[]{0}).Equals(verdict("Refused")) && !(bool)releasedField.GetValue(yieldedScope),
            "a completed worker cannot retire a still resumable native iterator");
        saveScope.GetField("EnumerationRetired",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(yieldedScope,true);
        Check(teardown.Invoke(bare,new object[]{0}).Equals(verdict("Settled")) && (bool)releasedField.GetValue(yieldedScope),
            "retired iterator and settled worker release the exact scope");
        var saveBarrier=service.GetMethod("RequireChargeSaveBarrier",BindingFlags.Instance|BindingFlags.NonPublic);
        var retiredRefused=false;
        try{saveBarrier.Invoke(bare,new[]{yieldedScope});}catch(TargetInvocationException error){retiredRefused=error.InnerException is InvalidOperationException && error.InnerException.Message.Contains("retired save");}
        Check(retiredRefused,"released operation cannot reacquire admission or resume native serialization");
        // The external AI-lease callbacks substitute only the engine field write;
        // the compiled world save scope owns their independent release/retry.
        var cleanupScope=Activator.CreateInstance(saveScope,true);
        workerField.SetValue(cleanupScope,settledTask.Task);
        activeField.SetValue(bare,cleanupScope);
        service.GetField("admittedSave",flags).SetValue(bare,cleanupScope);
        var aiReleases=(System.Collections.IList)saveScope.GetField("RestoreAiOwners",flags).GetValue(cleanupScope);
        var firstAiAttempts=0;var secondAiAttempts=0;
        aiReleases.Add(new Action(()=>{firstAiAttempts++;if(firstAiAttempts==1)throw new InvalidOperationException("owned AI lease still changing");}));
        aiReleases.Add(new Action(()=>{secondAiAttempts++;}));
        Check(teardown.Invoke(bare,new object[]{0}).Equals(verdict("Refused")) &&
            firstAiAttempts==1&&secondAiAttempts==1&&aiReleases.Count==1&&!(bool)releasedField.GetValue(cleanupScope)&&
            object.ReferenceEquals(activeField.GetValue(bare),cleanupScope)&&
            (bool)service.GetProperty("HasSaveAdmissionFence",flags).GetValue(bare),
            "one failed owner release still visits the other owner and retains exact save custody");
        Check(teardown.Invoke(bare,new object[]{0}).Equals(verdict("Settled"))&&
            firstAiAttempts==2&&secondAiAttempts==1&&aiReleases.Count==0&&(bool)releasedField.GetValue(cleanupScope)&&
            !(bool)service.GetProperty("HasSaveAdmissionFence",flags).GetValue(bare),
            "save cleanup retry releases only the unfinished owner and then clears world admission");
        Check(teardown.Invoke(bare,new object[]{0}).Equals(verdict("Clear"))&&firstAiAttempts==2&&secondAiAttempts==1,
            "settled multi-owner save release cannot replay successful AI cleanup");


        // The ordinary failure report is keyed to the RETIRED operation and
        // decided at the commit boundary. Two saves queued to different slots: a
        // commit that lands on B's slot is B's and is not credited to A; an
        // operation that never began cannot have committed; an operation this
        // service never wrapped is unconfirmed.
        var describe=service.GetMethod("DescribeFailedOperation",BindingFlags.Instance|BindingFlags.NonPublic);
        var table=service.GetProperty("ScopesByOperation",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(bare);
        var addOperation=table.GetType().GetMethod("Add");
        var commitType=candidate.GetType("KingmakerMountedCombat.Integration.NativeMountedArchiveCommit",true);
        var recordCommit=commitType.GetMethod("RecordCommit",BindingFlags.NonPublic|BindingFlags.Static);
        var commitCount=commitType.GetProperty("CommitCount",BindingFlags.NonPublic|BindingFlags.Static);
        var reportType=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveOutcomeReport",true);
        Func<object,string> kindOf=rep=>reportType.GetField("Kind",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(rep).ToString();
        Func<object,string> messageOf=rep=>(string)reportType.GetField("Message",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(rep);
        Func<object,bool> failedOf=rep=>(bool)reportType.GetField("CountsAsFailed",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(rep);
        var slots=Path.Combine(Path.GetTempPath(),"kmc-outcome-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(slots);
        try
        {
            var slotA=Path.Combine(slots,"Manual_300_KMC_P01.zks"); var slotB=Path.Combine(slots,"Manual_301_KMC_P01.zks");
            File.WriteAllBytes(slotA,new byte[]{1});
            var opA=new object(); var opB=new object(); var opC=new object();
            var scopeA=Activator.CreateInstance(saveScope,true); var scopeB=Activator.CreateInstance(saveScope,true); var scopeC=Activator.CreateInstance(saveScope,true);
            Action<object,bool,string,bool> arrange=(sc,began,path,prev)=>{
                saveScope.GetField("Began",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(sc,began);
                saveScope.GetField("CommitsAtStart",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(sc,(int)commitCount.GetValue(null));
                saveScope.GetField("RequestedPath",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(sc,path);
                saveScope.GetField("PreviousExisted",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(sc,prev);
            };
            arrange(scopeA,true,slotA,true); arrange(scopeB,true,slotB,false); arrange(scopeC,false,slotB,false);
            addOperation.Invoke(table,new[]{opA,scopeA}); addOperation.Invoke(table,new[]{opB,scopeB}); addOperation.Invoke(table,new[]{opC,scopeC});
            var aBefore=describe.Invoke(bare,new object[]{opA,new InvalidOperationException("timed out")});
            Check(kindOf(aBefore)=="NotWritten" && failedOf(aBefore) && messageOf(aBefore).Contains("previous complete save is unchanged"),
                "an operation that never committed, whose previous archive is still present, reports it unchanged");
            recordCommit.Invoke(null,new object[]{slotB}); File.WriteAllBytes(slotB,new byte[]{2});
            var bAfter=describe.Invoke(bare,new object[]{opB,new InvalidOperationException("cleanup threw")});
            Check(kindOf(bAfter)=="Committed" && !failedOf(bAfter) && messageOf(bAfter).StartsWith("The save was written"),
                "a queued save whose archive committed and whose cleanup then failed is reported as written, not failed");
            var aAfter=describe.Invoke(bare,new object[]{opA,new InvalidOperationException("later")});
            Check(kindOf(aAfter)=="Unconfirmed" && failedOf(aAfter) && !messageOf(aAfter).Contains("unchanged"),
                "a commit that landed on another queued save's slot leaves this operation unconfirmed and promises no unchanged bytes");
            var cReport=describe.Invoke(bare,new object[]{opC,new InvalidOperationException("world changed")});
            Check(kindOf(cReport)=="NotWritten" && messageOf(cReport).Contains("previous complete save is unchanged"),
                "an operation that never began cannot have committed; its slot's current archive is its previous one");
            var unknownReport=describe.Invoke(bare,new object[]{new object(),new InvalidOperationException("x")});
            Check(kindOf(unknownReport)=="Unconfirmed" && !messageOf(unknownReport).Contains("unchanged"),
                "an operation this service never wrapped is unconfirmed");
        }
        finally { Directory.Delete(slots,true); }

        // Teardown waits — bounded — because unload has no later frame,
        // and reporting whether the worker really settled rather than assuming
        // it did. A faulted or canceled worker makes Task.Wait throw and is
        // nonetheless finished; treating that as unsettled would make every
        // failed save appear to hang the unload.
        var settleWait=worker.GetMethod("WaitForWorkerSettlement",BindingFlags.NonPublic|BindingFlags.Static);
        var slow=new System.Threading.Tasks.TaskCompletionSource<bool>();
        Check((bool)settleWait.Invoke(null,new object[]{null,50}),
            "teardown settles immediately when no archive worker ever started");
        var spun=System.Diagnostics.Stopwatch.StartNew();
        Check(!(bool)settleWait.Invoke(null,new object[]{slow.Task,150}) && spun.ElapsedMilliseconds<5000,
            "teardown stops waiting for a still-running archive worker at its bound");
        Check((bool)settleWait.Invoke(null,new object[]{finished.Task,50}),
            "teardown settles on an archive worker that already finished");
        Check((bool)settleWait.Invoke(null,new object[]{broken.Task,50}),
            "teardown settles on a faulted archive worker instead of propagating its fault");
        Check((bool)settleWait.Invoke(null,new object[]{stopped.Task,50}),
            "teardown settles on a canceled archive worker instead of propagating its cancellation");
        slow.SetResult(true);
        Check((bool)settleWait.Invoke(null,new object[]{slow.Task,50}),
            "that same worker settles teardown once it actually finishes");
        running.SetResult(true);
        Check((bool)release.Invoke(null,new object[]{true,running.Task}),
            "the same worker releases its scope once it actually finishes");
        System.GC.KeepAlive(broken.Task.Exception);
        var sources=new System.Threading.Tasks.TaskCompletionSource<bool>[4];
        for(int n=0;n<4;n++)sources[n]=new System.Threading.Tasks.TaskCompletionSource<bool>();
        sources[0].SetException(new IOException("bounded serializer fault"));sources[2].SetResult(true);
        var started=new System.Threading.ManualResetEventSlim();
        var drain=System.Threading.Tasks.Task.Factory.StartNew(()=>{
            started.Set();
            try { worker.GetMethod("WaitForAll",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{
                new[]{sources[0].Task,sources[2].Task},sources[1].Task,sources[3].Task});return false; }
            catch(TargetInvocationException e){return e.InnerException is AggregateException;}
        });
        bool waited;
        try {started.Wait();waited=!drain.Wait(100);}
        finally {sources[1].SetResult(true);sources[3].SetResult(true);}
        Check(waited && drain.Wait(5000) && drain.Result,
            "a native serializer fault is reported only after all four worker tasks drain");

    }

    private static void VerifyNativeEffectBoundary(Assembly native, Assembly candidate)
    {
        var controllerType=native.GetType("Kingmaker.Controllers.Projectiles.ProjectileController",true);
        var projectileType=native.GetType("Kingmaker.Controllers.Projectiles.Projectile",true);
        var boundary=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveEffectBoundary",true);
        var flags=BindingFlags.Static|BindingFlags.NonPublic;
        var read=boundary.GetMethod("HasUnresolvedProjectiles",flags,null,new[]{controllerType},null);
        var mark=boundary.GetMethod("HitCompleted",flags);var clear=boundary.GetMethod("Clear",flags);
        var snapshot=boundary.GetMethod("CaptureUnresolvedProjectiles",flags);
        var controller=Activator.CreateInstance(controllerType);
        var pending=(System.Collections.IList)controllerType.GetField("m_NewProjectiles",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(controller);
        var active=controllerType.GetField("m_Projectiles",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(controller);
        var updating=controllerType.GetField("m_Updating",BindingFlags.NonPublic|BindingFlags.Instance);
        var p=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(projectileType);
        var q=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(projectileType);
        clear.Invoke(null,null);
        Check(!(bool)read.Invoke(null,new[]{controller}),"native empty projectile controller is save-safe");
        pending.Add(p);
        Check((bool)read.Invoke(null,new[]{controller}),"pending native projectile cannot escape the save barrier");
        active.GetType().GetMethod("Add").Invoke(active,new[]{q});
        projectileType.GetProperty("IsHit").GetSetMethod(true).Invoke(q,new object[]{true});
        SetMember(p,"Cleared",true);
        Check((bool)read.Invoke(null,new[]{controller}) && !(bool)updating.GetValue(controller),
            "arrival is not delivery and save admission leaves the native updating flag unchanged");
        var enumerable=(System.Collections.IEnumerable)controllerType.GetProperty("Projectiles").GetValue(controller,null);
        var outer=enumerable.GetEnumerator();
        try
        {
            Check(outer.MoveNext() && (bool)updating.GetValue(controller),"native outer projectile iteration is active");
            Check((bool)read.Invoke(null,new[]{controller}) && (bool)updating.GetValue(controller),
                "nested save admission must preserve the native outer projectile iteration");
            var captured=(Array)snapshot.Invoke(null,new[]{controller});
            Check(captured.Length==1 && ReferenceEquals(captured.GetValue(0),q) && (bool)updating.GetValue(controller),
                "native pending effect observation retains exact identity without changing outer iteration");
        }
        finally { while(outer.MoveNext()) { } var disposable=outer as IDisposable; if(disposable!=null) disposable.Dispose(); }
        // Incident 2026-11-22: the deferred save names the exact projectile the barrier waits for, from the same predicate.
        var first=boundary.GetMethod("FirstUnresolvedProjectile",flags,null,new[]{controllerType,typeof(bool).MakeByRefType()},null);
        var describe=boundary.GetMethod("DescribeProjectile",flags);var summarize=boundary.GetMethod("SummarizeProjectile",flags);
        var firstArgs=new object[]{controller,null};
        Check(ReferenceEquals(first.Invoke(null,firstArgs),q) && !(bool)firstArgs[1] && !(bool)updating.GetValue(controller),
            "the save barrier's first unresolved projectile is the exact active offender, read without native iteration");
        var described=(string)describe.Invoke(null,new object[]{q,false});
        Check(described.Contains("membership=active") && described.Contains("isHit=True") && described.Contains("hitObserved=False") &&
            described.Contains("cleared=False") && described.Contains("launcher=<none>") && ((string)summarize.Invoke(null,new[]{q})).EndsWith(" projectile"),
            "blocked-save diagnostics describe an arrived but undelivered native projectile");
        mark.Invoke(null,new[]{q});mark.Invoke(null,new[]{q});
        Check(!(bool)read.Invoke(null,new[]{controller}) && !(bool)updating.GetValue(controller),
            "completed delivery is idempotent and need not wait for visual particle expiry");
        var launched=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(projectileType);
        pending.Add(launched);firstArgs=new object[]{controller,null};
        Check(ReferenceEquals(first.Invoke(null,firstArgs),launched) && (bool)firstArgs[1] &&
            ((string)describe.Invoke(null,new object[]{launched,true})).Contains("membership=pending") &&
            ((string)describe.Invoke(null,new object[]{q,false})).Contains("hitObserved=True"),
            "a launched projectile not yet in the active set is named as pending; a delivered one as observed");
        pending.Remove(launched);
        clear.Invoke(null,null);
        Check((bool)read.Invoke(null,new[]{controller}),"old-world completion cannot classify a new restoration");
        pending.Clear();active.GetType().GetMethod("Clear").Invoke(active,null);clear.Invoke(null,null);
        Check(native.GetType("Kingmaker.Controllers.Combat.UnitCombatPrepareController",true).GetMethod("Tick").MetadataToken==0x0600936F &&
            projectileType.GetMethod("OnHit").MetadataToken==0x06009270,
            "exact native RT preparation and completed projectile delivery seams");
    }

    private static string Hash(string path)
    {
        using(var algorithm=System.Security.Cryptography.SHA256.Create())
        using(var stream=File.OpenRead(path))
            return BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    private static System.Collections.Generic.IEnumerator<object> WriteHeader(Type type,object saver)
    {
        type.GetMethod("SaveJson").Invoke(saver,new object[]{"header","{\"LoadedTimes\":99}"});
        type.GetMethod("Save").Invoke(saver,null);
        yield break;
    }
    private static object Entry(Type entryType, string file, string name, string type, string area, bool writable, string campaign, bool beforeArea)
    {
        var entry=Activator.CreateInstance(entryType,true);
        entryType.GetProperty("FileName").SetValue(entry,file,null);
        entryType.GetProperty("InternalName").SetValue(entry,name,null);
        entryType.GetProperty("SaveType").SetValue(entry,type,null);
        entryType.GetProperty("Area").SetValue(entry,area,null);
        entryType.GetProperty("Writable").SetValue(entry,writable,null);
        entryType.GetProperty("Campaign").SetValue(entry,campaign,null);
        entryType.GetProperty("AdmitsBeforeArea").SetValue(entry,beforeArea,null);
        return entry;
    }
    private static object Target(Type targetType, string root, string name, string file, string type, string gameId, string gameName, string area)
    {
        var target=Activator.CreateInstance(targetType,true);
        targetType.GetProperty("InternalName").SetValue(target,name,null);
        targetType.GetProperty("FileName").SetValue(target,file,null);
        targetType.GetProperty("FullPath").SetValue(target,Path.Combine(root,file),null);
        targetType.GetProperty("SaveType").SetValue(target,type,null);
        targetType.GetProperty("GameId").SetValue(target,gameId,null);
        targetType.GetProperty("GameName").SetValue(target,gameName,null);
        targetType.GetProperty("Area").SetValue(target,area,null);
        return target;
    }
    private static bool Rejects(Func<object> act)
    {
        try { act(); return false; }
        catch(TargetInvocationException e) { return e.InnerException is ArgumentException || e.InnerException is InvalidOperationException; }
    }

    // The bootstrap campaign contract, against the real authority with no game:
    // declared before the run, opened once immediately before the native new
    // game, minted only by the engine's own first admitted write, frozen once,
    // and sealed from the fixture campaign in both directions.
    private static void VerifyBootstrapCampaign(Assembly candidate, string owned)
    {
        var run=Path.Combine(owned,"bootstrap");
        var isolated=Path.Combine(run,"Saved Games");
        Directory.CreateDirectory(isolated);
        try
        {
            var entryType=candidate.GetType("KingmakerMountedCombat.Diagnostics.PersistenceSaveEntry",true);
            var authorityType=candidate.GetType("KingmakerMountedCombat.Diagnostics.PersistenceSaveAuthorization",true);
            var targetType=candidate.GetType("KingmakerMountedCombat.Diagnostics.RuntimeSaveTarget",true);
            var operationType=candidate.GetType("KingmakerMountedCombat.Diagnostics.RuntimeSaveOperation",true);
            ConstructorInfo ctor=null;
            foreach(var c in authorityType.GetConstructors(BindingFlags.NonPublic|BindingFlags.Instance)) if(c.GetParameters().Length==5) ctor=c;
            var aArea=new string('a',32); var bArea=new string('b',32);
            Func<object[],object> build=items=>{
                var array=Array.CreateInstance(entryType,items.Length);
                for(int i=0;i<items.Length;i++) array.SetValue(items[i],i);
                return ctor.Invoke(new object[]{run,"campaign-a","Hero",new string('c',64),array});
            };
            var aLeaf=Entry(entryType,"Manual_300_KMC_P01.zks","KMC_P01","Manual",aArea,true,null,false);
            var bAuto=Entry(entryType,"Auto_1.zks","Autosave1","Auto",bArea,true,"B",true);
            var bManual=Entry(entryType,"Manual_302_KMC_B.zks","KMC_B","Manual",bArea,true,"B",false);
            Check(Rejects(()=>build(new[]{aLeaf,Entry(entryType,"Auto_2.zks","Autosave2","Auto",bArea,false,"B",false)})),"a read-only bootstrap leaf is refused");
            Check(Rejects(()=>build(new[]{aLeaf,Entry(entryType,"Manual_303_X.zks","X","Manual",bArea,true,"B",true)})),"before-area admission is refused on a bootstrap manual leaf");
            Check(Rejects(()=>build(new[]{aLeaf,Entry(entryType,"Auto_2.zks","Autosave2","Auto",aArea,true,null,true)})),"before-area admission is refused on a fixture-campaign leaf");
            Check(Rejects(()=>build(new[]{bAuto,bManual})),"a bootstrap campaign without the fixture campaign is refused");
            Check(Rejects(()=>build(new[]{aLeaf,Entry(entryType,"Manual_304_Y.zks","Y","Manual",bArea,true,"C",false)})),"an unknown campaign tag is refused");
            var authority=build(new[]{aLeaf,bAuto,bManual});
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            Func<string,object> prop=n=>authorityType.GetProperty(n,flags).GetValue(authority,null);
            Check((bool)prop("DeclaresBootstrapCampaign") && !(bool)prop("BootstrapWindowOpen") && prop("BootstrapGameId")==null && (int)prop("BootstrapFreezeCount")==0,
                "bootstrap campaign is declared, closed and unminted at construction");
            var validate=authorityType.GetMethod("Validate",flags);
            var project=authorityType.GetMethod("ProjectNewRequest",flags);
            var open=authorityType.GetMethod("OpenBootstrapWindow",flags);
            var write=Enum.Parse(operationType,"Write"); var load=Enum.Parse(operationType,"Load");
            var minted="11111111-2222-3333-4444-555555555555";
            var other="66666666-7777-8888-9999-000000000000";
            Func<object,object,string> check=(op,t)=>(string)validate.Invoke(authority,new object[]{op,t,isolated});
            var bAutoTarget=Target(targetType,isolated,"Autosave1","Auto_1.zks","Auto",minted,"Newcomer",null);
            var refusal=check(write,bAutoTarget);
            Check(refusal!=null && refusal.IndexOf("not minted",StringComparison.Ordinal)>=0 && prop("BootstrapGameId")==null,
                "a bootstrap write before the window is refused as unminted");
            Check(Rejects(()=>project.Invoke(authority,new object[]{bAutoTarget,isolated})),
                "a fresh-identity projection before the window is refused as a foreign campaign");
            var aOnB=Target(targetType,isolated,"Autosave1","Auto_1.zks","Auto","campaign-a","Hero",null);
            var projected=project.Invoke(authority,new object[]{aOnB,isolated});
            Check(ReferenceEquals(projected,aOnB) && check(write,aOnB)!=null,"the fixture campaign never reaches a bootstrap leaf");
            open.Invoke(authority,null);
            Check((bool)prop("BootstrapWindowOpen"),"the bootstrap window opens once, immediately before the native new game");
            Check(Rejects(()=>open.Invoke(authority,null)),"the bootstrap window cannot be opened twice");
            var stale=Target(targetType,isolated,"Autosave1","Auto_1.zks","Auto","campaign-a","Hero",null);
            Check(check(write,stale)!=null && prop("BootstrapGameId")==null,"the fixture identity cannot mint the bootstrap campaign");
            var notGuid=Target(targetType,isolated,"Autosave1","Auto_1.zks","Auto","not-a-guid","Newcomer",null);
            Check(check(write,notGuid)!=null && prop("BootstrapGameId")==null,"a non-GUID identity cannot mint the bootstrap campaign");
            Check(check(load,bAutoTarget)!=null && prop("BootstrapGameId")==null,"a load cannot mint the bootstrap campaign");
            projected=project.Invoke(authority,new object[]{bAutoTarget,isolated});
            Check((string)targetType.GetProperty("FileName").GetValue(projected,null)=="Auto_1.zks" && prop("BootstrapGameId")==null,
                "the open window projects the minted request onto the bootstrap autosave leaf without freezing");
            Check(check(write,bAutoTarget)==null && (string)prop("BootstrapGameId")==minted && (string)prop("BootstrapGameName")=="Newcomer" &&
                !(bool)prop("BootstrapWindowOpen") && (int)prop("BootstrapFreezeCount")==1,
                "the first admitted write, before any area, freezes the minted identity and closes the window");
            var committedAuto=Target(targetType,isolated,"Autosave1","Auto_1.zks","Auto",minted,"Newcomer",bArea);
            Check(check(write,committedAuto)==null,"the frozen identity is admitted in its declared commit area");
            var foreign=Target(targetType,isolated,"KMC_B","Manual_302_KMC_B.zks","Manual",other,"Newcomer",bArea);
            Check(check(write,foreign)!=null && (int)prop("BootstrapFreezeCount")==1,"a second fresh identity is refused after the freeze");
            Check(Rejects(()=>project.Invoke(authority,new object[]{foreign,isolated})),"a second fresh identity is not projected after the freeze");
            Check(Rejects(()=>open.Invoke(authority,null)),"the window cannot reopen after the freeze");
            var bManualTarget=Target(targetType,isolated,"KMC_B","Manual_302_KMC_B.zks","Manual",minted,"Newcomer",bArea);
            projected=project.Invoke(authority,new object[]{bManualTarget,isolated});
            Check((string)targetType.GetProperty("FileName").GetValue(projected,null)=="Manual_302_KMC_B.zks" && check(write,bManualTarget)==null,
                "the frozen identity projects onto and is admitted at the bootstrap manual leaf");
            var wrongArea=Target(targetType,isolated,"KMC_B","Manual_302_KMC_B.zks","Manual",minted,"Newcomer",aArea);
            Check(check(write,wrongArea)!=null,"the bootstrap manual leaf is not admitted outside its declared area");
            var beforeAreaManual=Target(targetType,isolated,"KMC_B","Manual_302_KMC_B.zks","Manual",minted,"Newcomer",null);
            Check(check(write,beforeAreaManual)!=null,"only the bootstrap autosave admits before any area is loaded");
            var aTarget=Target(targetType,isolated,"KMC_P01","Manual_300_KMC_P01.zks","Manual","campaign-a","Hero",aArea);
            Check(check(write,aTarget)==null,"the fixture campaign still admits its own leaf after the freeze");
            var mintedOnA=Target(targetType,isolated,"KMC_P01","Manual_300_KMC_P01.zks","Manual",minted,"Newcomer",aArea);
            Check(check(write,mintedOnA)!=null,"the minted identity never reaches a fixture-campaign leaf");
        }
        finally
        {
            if(Directory.Exists(isolated)) Directory.Delete(isolated);
            if(Directory.Exists(run)) Directory.Delete(run);
        }
    }

    public static void Run(string managed, string candidatePath, string owned)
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
        var candidate=Assembly.LoadFrom(candidatePath);
        Check(native.ManifestModule.ModuleVersionId==new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"),"exact Kingmaker persistence MVID");
        var hp=native.GetType("Kingmaker.EntitySystem.Stats.CharacterStats",true).GetField("HitPoints");
        var hpBase=native.GetType("Kingmaker.EntitySystem.Stats.ModifiableValue",true)
            .GetField("m_BaseValue",BindingFlags.Instance|BindingFlags.NonPublic);
        Check(hp!=null && hpBase!=null && hpBase.FieldType==typeof(int) &&
            Attribute.IsDefined(hp,Type.GetType("Newtonsoft.Json.JsonPropertyAttribute, Newtonsoft.Json",true)) &&
            Attribute.IsDefined(hpBase,Type.GetType("Newtonsoft.Json.JsonPropertyAttribute, Newtonsoft.Json",true)),
            "native fixture HP and base value are native JSON members, not supplemental mod state");
        var harmonyAssembly=Assembly.LoadFrom(Path.Combine(managed,"UnityModManager/0Harmony12.dll"));
        var harmonyType=harmonyAssembly.GetType("Harmony12.HarmonyInstance",true);
        const string id="KingmakerMountedCombat.PersistenceDetachedTest";
        var harmony=harmonyType.GetMethod("Create").Invoke(null,new object[]{id});
        var isolation=candidate.GetType("KingmakerMountedCombat.Integration.NativePersistenceIsolation",true);
        try
        {
            var patch=isolation.GetMethod("Patch",BindingFlags.Static|BindingFlags.NonPublic);
            var manager=native.GetType("Kingmaker.EntitySystem.Persistence.SaveManager",true);
            patch.Invoke(null,new object[]{harmony,manager,"get_SavePath",0x0600800C,Type.EmptyTypes,"SavePathPrefix",null});
            patch.Invoke(null,new object[]{harmony,manager,"UpdateSaveListAsync",0x0600800E,Type.EmptyTypes,null,"SaveRootTranspiler"});
            Check(true,"native save-root getter and refresh patches construct");
            // PrepareSave directly references Unity ECalls. Decode its real IL and
            // exercise the production transformer; its JIT installation requires
            // the actual Unity process and receives no detached PASS claim.
            var modern=Assembly.LoadFrom(Path.Combine(managed,"UnityModManager/0Harmony.dll"));
            var processor=modern.GetType("HarmonyLib.PatchProcessor",true);
            MethodInfo read=null;
            foreach(var method in processor.GetMethods(BindingFlags.Public|BindingFlags.Static))
                if(method.Name=="GetOriginalInstructions" && method.GetParameters().Length==2 &&
                    !method.GetParameters()[1].ParameterType.IsByRef) read=method;
            var areaLoad=native.ManifestModule.ResolveMethod(0x06000CD5);
            var areaReady=native.ManifestModule.ResolveMethod(0x06000CD7);
            Check(areaLoad.DeclaringType.FullName=="Kingmaker.Game" && areaLoad.Name=="LoadArea" &&
                areaLoad.GetParameters().Length==5 && areaLoad.GetParameters()[0].Name=="area" &&
                areaLoad.GetParameters()[4].Name=="saveInfo" && areaReady.Name=="OnAreaLoaded",
                "exact native area request and post-placement Harmony parameter contract");
            var areaCalls=new System.Collections.Generic.List<int>();
            foreach(var ins in (System.Collections.IEnumerable)read.Invoke(null,new object[]{areaLoad,null})) {
                var call=ins.GetType().GetField("operand").GetValue(ins) as MethodBase;
                if(call!=null && call.Module==native.ManifestModule) areaCalls.Add(call.MetadataToken);
            }
            Check(areaCalls.IndexOf(0x06008029)<areaCalls.IndexOf(0x06000CD7) &&
                areaCalls.LastIndexOf(0x06008029)>areaCalls.IndexOf(0x06000CD7) &&
                areaCalls.IndexOf(0x06000CD8)>areaCalls.LastIndexOf(0x06008029),
                "native before-exit and after-entry saves surround entity placement before final completion");
            var readyCalls=new System.Collections.Generic.List<int>();
            foreach(var ins in (System.Collections.IEnumerable)read.Invoke(null,new object[]{areaReady,null})) {
                var call=ins.GetType().GetField("operand").GetValue(ins) as MethodBase;
                if(call!=null && call.Module==native.ManifestModule) readyCalls.Add(call.MetadataToken);
            }
            Check(readyCalls.IndexOf(0x06001906)>readyCalls.IndexOf(0x06000DD1) &&
                readyCalls.IndexOf(0x06000DD1)>readyCalls.IndexOf(0x06007E66),
                "native area post-hook follows scene activation, party load and navmesh placement");
            // Ratnook door repair: the door's party-leave event is followed synchronously by LoadArea 06000CC9, which
            // sends an enter point of the loaded area to Game.Teleport 06000CCB (never the full load or OnAreaLoaded);
            // TeleportParty places the party before raising ITeleportHandler.HandlePartyTeleport 06007512.
            var execute=native.ManifestModule.ResolveMethod(0x0600263E);
            var enterLoad=native.ManifestModule.ResolveMethod(0x06000CC9);
            var teleport=native.ManifestModule.ResolveMethod(0x06000CCB);
            var teleportHandler=native.ManifestModule.ResolveMethod(0x06007512);
            Check(execute.DeclaringType.FullName=="Kingmaker.UnitLogic.Commands.AreaTransitionGroupCommand" && execute.Name=="ExecuteTransition" &&
                enterLoad.Name=="LoadArea" && enterLoad.GetParameters().Length==2 && teleport.Name=="Teleport" &&
                teleport.GetParameters().Length==1 && teleport.GetParameters()[0].Name=="areaEnterPoint" &&
                teleportHandler.DeclaringType.FullName=="Kingmaker.PubSubSystem.ITeleportHandler" && teleportHandler.Name=="HandlePartyTeleport",
                "exact native door transition, enter-point load, local teleport and party-teleport handler contracts");
            var executeCalls=RouteCalls(read,execute);
            var leave=RouteIndex(executeCalls,RouteRaise("Kingmaker.PubSubSystem.IPartyLeaveAreaHandler"));
            var dispatch=RouteIndex(executeCalls,RouteToken(native,0x06000CC9));
            var executeIl=RouteInstructions(read,execute);
            var leaveIl=RouteInstructionIndex(executeIl,RouteRaise("Kingmaker.PubSubSystem.IPartyLeaveAreaHandler"));
            var dispatchIl=RouteInstructionIndex(executeIl,RouteToken(native,0x06000CC9));
            var straight=leaveIl>=0 && dispatchIl>leaveIl;
            for(var i=leaveIl+1;straight && i<dispatchIl;i++)
            {
                var flow=(System.Reflection.Emit.FlowControl)executeIl[i][0];
                if(flow!=System.Reflection.Emit.FlowControl.Next && flow!=System.Reflection.Emit.FlowControl.Call) straight=false;
            }
            Check(leave>=0 && dispatch==executeCalls.Count-1 && dispatch>leave && straight &&
                executeCalls.GetRange(leave+1,dispatch-leave-1).TrueForAll(m=>m.Name=="get_Instance" || m.Name=="get_AreaEnterPoint"),
                "the door raises party-leave and then dispatches LoadArea 06000CC9 synchronously, with no branch between them");
            var enterCalls=RouteCalls(read,enterLoad);
            var enterIl=RouteInstructions(read,enterLoad);
            var equality=RouteInstructionIndex(enterIl,m=>m.Name=="op_Equality");
            var teleportIl=RouteInstructionIndex(enterIl,RouteToken(native,0x06000CCB));
            Check(RouteIndex(enterCalls,m=>m.Name=="get_CurrentlyLoadedArea")>=0 && RouteIndex(enterCalls,m=>m.Name=="get_Area")>=0 &&
                equality>=0 && teleportIl==equality+4 &&
                (System.Reflection.Emit.FlowControl)enterIl[equality+1][0]==System.Reflection.Emit.FlowControl.Cond_Branch,
                "LoadArea 06000CC9 takes Game.Teleport exactly when CurrentlyLoadedArea equals the enter point's area");
            Check(RouteIndex(enterCalls,RouteToken(native,0x06000CCB))>=0 && RouteIndex(enterCalls,RouteToken(native,0x06000CD5))>RouteIndex(enterCalls,RouteToken(native,0x06000CCB)) &&
                RouteIndex(enterCalls,RouteToken(native,0x06000CD7))<0,
                "an enter point of the loaded area takes Game.Teleport; only another area reaches the full LoadArea 06000CD5");
            var teleportCalls=RouteCalls(read,teleport);
            Check(RouteIndex(teleportCalls,m=>m.Name=="TeleportParty")>=0 && RouteIndex(teleportCalls,RouteToken(native,0x06007FC4))>=0 &&
                RouteIndex(teleportCalls,RouteToken(native,0x06000CD5))<0 && RouteIndex(teleportCalls,RouteToken(native,0x06000CD7))<0,
                "Game.Teleport queues only the TeleportParty loading process (no full load, no OnAreaLoaded)");
            var party=native.ManifestModule.ResolveMethod(0x0600A304);
            var partyCalls=RouteCalls(read,party);
            var processName=(string)candidate.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true)
                .GetField("NativeTeleportProcessName",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue();
            Check(party.Name=="MoveNext" && party.DeclaringType.Name==processName &&
                party.DeclaringType.DeclaringType.FullName=="Kingmaker.Game" &&
                RouteIndex(partyCalls,RouteToken(native,0x06000DCC))>=0 &&
                RouteIndex(partyCalls,RouteRaise("Kingmaker.PubSubSystem.ITeleportHandler"))>RouteIndex(partyCalls,RouteToken(native,0x06000DCC)),
                "TeleportParty (the product's exact process name) places the party before HandlePartyTeleport");
            var raisers=RouteCallers(native,0x06007512);
            Check(raisers.Count==1 && raisers[0]=="Kingmaker.Game+<>c::<TeleportParty>b__161_0" &&
                RouteIndex(partyCalls,m=>m.Name=="<TeleportParty>b__161_0")>=0,
                "HandlePartyTeleport has exactly one native caller, the delegate raised by TeleportParty");
            var loading=native.GetType("Kingmaker.EntitySystem.Persistence.LoadingProcess",true);
            var queuedNames=loading.GetProperty("QueuedNames").GetGetMethod();
            var queuedIl=RouteInstructions(read,queuedNames);
            var readsQueue=false; var readsCurrent=false; MethodBase selector=null;
            foreach(var ins in queuedIl)
            {
                var field=ins[1] as FieldInfo;
                if(field!=null && field.Name=="m_Queue") readsQueue=true;
                if(field!=null && field.Name=="m_CurrentProcess") readsCurrent=true;
                var m=ins[1] as MethodBase;
                if(m!=null && m.Name.StartsWith("<get_QueuedNames>")) selector=m;
            }
            var selectorCalls=selector==null?null:RouteCalls(read,selector);
            Check(readsQueue && !readsCurrent && selectorCalls!=null && RouteIndex(selectorCalls,m=>m.Name=="GetType")>=0 &&
                RouteIndex(selectorCalls,m=>m.Name=="get_Name")>RouteIndex(selectorCalls,m=>m.Name=="GetType"),
                "LoadingProcess.QueuedNames lists only queued processes (never the current one) by coroutine type name");
            // First World fog repair: the only two raisers of OnAreaBeginUnloading, and the in-place mechanics reload between them.
            var reload=native.ManifestModule.ResolveMethod(0x06000CD4);
            var unloading=native.ManifestModule.ResolveMethod(0x060074E2);
            Check(reload.DeclaringType.FullName=="Kingmaker.Game" && reload.Name=="ReloadAreaMechanic" && reload.GetParameters().Length==1 &&
                reload.GetParameters()[0].ParameterType==typeof(bool) &&
                unloading.DeclaringType.FullName=="Kingmaker.PubSubSystem.ISceneHandler" && unloading.Name=="OnAreaBeginUnloading",
                "exact native area mechanics reload and unload event contracts");
            var unloadRaisers=RouteCallers(native,0x060074E2);
            Check(unloadRaisers.Count==2 && unloadRaisers.Exists(n=>n.Contains("<HandleAreaBeginUnloading>")) &&
                unloadRaisers.Exists(n=>n.Contains("<ReloadAreaMechanic>")) && unloadRaisers.TrueForAll(n=>n.StartsWith("Kingmaker.Game+<>c::")),
                "OnAreaBeginUnloading is raised only by Game.HandleAreaBeginUnloading and Game.ReloadAreaMechanic");
            var reloadCallers=RouteCallers(native,0x06000CD4);
            Check(reloadCallers.Count==1 && reloadCallers[0]=="Kingmaker.Designers.EventConditionActionSystem.Actions.ReloadMechanic::RunAction",
                "the ReloadMechanic action is the only native caller of ReloadAreaMechanic");
            var reloadCalls=RouteCalls(read,reload);
            var reloadRaise=RouteIndex(reloadCalls,RouteRaise("Kingmaker.PubSubSystem.ISceneHandler"));
            Check(reloadRaise>=0 && RouteIndex(reloadCalls,m=>m.Name=="ReloadAreaMechanicsCoroutine")>reloadRaise &&
                RouteIndex(reloadCalls,RouteToken(native,0x06007FC4))>reloadRaise &&
                RouteIndex(reloadCalls,RouteToken(native,0x06000CD5))<0 && RouteIndex(reloadCalls,RouteToken(native,0x06000CCB))<0 &&
                RouteIndex(reloadCalls,RouteToken(native,0x06000CD7))<0 && RouteIndex(reloadCalls,m=>m.Name=="StopAllModes")<0,
                "ReloadAreaMechanic raises the unload inside the call, then queues its coroutine; no full load, teleport, OnAreaLoaded or mode change");
            var reloadBody=native.ManifestModule.ResolveMethod(0x0600BF68);
            var reloadBodyCalls=RouteCalls(read,reloadBody);
            Check(reloadBody.Name=="MoveNext" && reloadBody.DeclaringType.Name.StartsWith("<ReloadAreaMechanicsCoroutine>") &&
                RouteIndex(reloadBodyCalls,m=>m.Name=="MatchAreaStaticAndDynamicScenesCoroutine")>=0 &&
                RouteIndex(reloadBodyCalls,RouteToken(native,0x06000DCC))<0 &&
                RouteIndex(reloadBodyCalls,m=>m.Name=="get_CrossSceneState" || m.Name=="get_CrossSceneRoot" || m.Name=="UnloadEntitiesCoroutine")<0,
                "the reload coroutine itself neither places the party nor touches the cross-scene state that holds it");
            // What the pair is made of survives: only dynamic views without a game state are destroyed, neither root of the party's views is
            // replaced, and the unit and pet handlers of the two events keep a living party member's view.
            Check(RouteIndex(reloadBodyCalls,m=>m.Name=="get_DynamicRoot")>=0 &&
                RouteIndex(reloadBodyCalls,m=>m.Name=="get_IsInState")>RouteIndex(reloadBodyCalls,m=>m.Name=="get_DynamicRoot") &&
                RouteIndex(reloadBodyCalls,m=>m.Name=="Destroy")>RouteIndex(reloadBodyCalls,m=>m.Name=="get_IsInState") &&
                reloadBodyCalls.FindAll(m=>m.Name=="Destroy").Count==1 &&
                RouteIndex(reloadBodyCalls,m=>m.Name=="set_DynamicRoot" || m.Name=="set_CrossSceneRoot" || m.Name=="DetachView" || m.Name=="AttachToViewOnLoad")<0,
                "the reload destroys only dynamic views that belong to no game state and replaces neither native root");
            var viewUnload=RouteCalls(read,native.GetType("Kingmaker.View.UnitEntityView",true).GetMethod("OnAreaBeginUnloading"));
            Check(RouteIndex(viewUnload,m=>m.Name=="get_IsFinallyDead")>=0 && RouteIndex(viewUnload,m=>m.Name=="get_IsPlayerFaction")>=0 &&
                RouteIndex(viewUnload,m=>m.Name=="Destroy")>RouteIndex(viewUnload,m=>m.Name=="get_IsPlayerFaction"),
                "a unit view destroys itself at the unload event only for a finally dead unit outside the player's faction");
            var modeRepeat=RouteCalls(read,native.GetType("TurnBased.Controllers.CombatController",true).GetMethod("OnAreaDidLoad"));
            var modeOff=RouteCalls(read,native.GetType("TurnBased.Controllers.CombatController",true).GetMethod("OnAreaBeginUnloading"));
            Check(RouteIndex(modeOff,RouteToken(native,0x06000BEA))>=0 && RouteIndex(modeRepeat,RouteRaise("Kingmaker.PubSubSystem.ITurnBasedModeEnabledHandler"))>=0,
                "the turn-based controller switches itself off at the unload event and repeats the setting at OnAreaDidLoad");
            var gameTick=RouteCalls(read,native.ManifestModule.ResolveMethod(0x06000CBA));
            Check(RouteIndex(gameTick,RouteToken(native,0x06007FBC))>=0 &&
                RouteIndex(gameTick,RouteToken(native,0x06007FBC))<RouteIndex(gameTick,m=>m.Name=="TickRealTime"),
                "Game.Tick asks the loading process before it ticks a game mode");
            const BindingFlags productFlags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
            var lifecycleType=candidate.GetType("KingmakerMountedCombat.Integration.MountedLifecycleSubscriber",true);
            // Straight order of the handler's body: decide; kept or nothing mounted -> observe and return; refused -> clean up and return; else the transfer.
            var unloadIl=RouteInstructions(read,lifecycleType.GetMethod("OnAreaBeginUnloading",productFlags));
            var unloadSteps=new System.Collections.Generic.List<string>();
            foreach(var ins in unloadIl)
            {
                var stepCall=ins[1] as MethodBase;
                if(stepCall!=null && (stepCall.Name=="ClassifyMechanicsReload"||stepCall.Name=="Observe"||stepCall.Name=="Cleanup"||stepCall.Name=="SuspendArea")) unloadSteps.Add(stepCall.Name);
                else if((System.Reflection.Emit.FlowControl)ins[0]==System.Reflection.Emit.FlowControl.Return) unloadSteps.Add("return");
            }
            Check(string.Join(",",unloadSteps.ToArray())=="ClassifyMechanicsReload,Observe,return,Cleanup,return,SuspendArea,return",
                "product: the unload handler observes a reload that detaches nothing, cleans up a refused one, and leaves every other unload to the area transfer; steps="+string.Join(",",unloadSteps.ToArray()));
            var persistenceType=candidate.GetType("KingmakerMountedCombat.Integration.MountedPersistenceService",true);
            var reloadEntry=RouteCalls(read,persistenceType.GetMethod("ObserveMechanicsReload",productFlags));
            Check(RouteIndex(reloadEntry,m=>m.Name=="Decide" && m.DeclaringType.Name=="MountedMechanicsReloadPolicy")>=0 &&
                RouteIndex(reloadEntry,m=>m.Name=="ReleaseAtWorldBoundary")>=0 &&
                RouteIndex(reloadEntry,m=>m.Name=="SuspendPairs" || m.Name=="GuardWorldBoundary" || m.Name=="GuardBoundary" || m.Name=="Dismount" || m.Name=="Cancel")<0,
                "product: a reload is decided by MountedMechanicsReloadPolicy, releases the UI scene's presentation and detaches or cancels nothing");
            var modeRepeatIl=RouteCalls(read,lifecycleType.GetMethod("CompleteNativeModeObservation",productFlags));
            var modeGuard=RouteIndex(modeRepeatIl,m=>m.Name=="get_MechanicsReloadReannouncesMode");
            Check(modeGuard>=0 && RouteIndex(modeRepeatIl,m=>m.Name=="VisitCombatOwners")>modeGuard &&
                RouteIndex(modeRepeatIl,m=>m.Name=="ClearPendingRangedTravel")>modeGuard &&
                RouteIndex(RouteCalls(read,lifecycleType.GetMethod("OnAreaDidLoad",productFlags)),m=>m.Name=="ObserveAreaDidLoad")>=0 &&
                RouteIndex(RouteCalls(read,persistenceType.GetMethod("Update",productFlags)),m=>m.Name=="ObserveMechanicsReloadLoader")>=0,
                "product: the mode a reload repeats is told apart before anything of the pair is cancelled, and that scope closes");
            var reloadPatches=candidate.GetType("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods",true);
            Check(RouteIndex(RouteCalls(read,reloadPatches.GetMethod("MechanicsReloadPrefix",productFlags)),m=>m.Name=="BeginMechanicsReload")>=0 &&
                RouteIndex(RouteCalls(read,reloadPatches.GetMethod("MechanicsReloadPostfix",productFlags)),m=>m.Name=="EndMechanicsReload")>=0 &&
                reloadPatches.GetMethod("MechanicsReloadPrefix",productFlags).ReturnType==typeof(void),
                "product: the reload patch only opens and closes its scope; native ReloadAreaMechanic always runs");
            // Save/load and entrance repair (2026-11-12).
            var loadGame=native.ManifestModule.ResolveMethod(0x06000CE0);
            var loadGameCalls=RouteCalls(read,loadGame);
            var loadGameIl=RouteInstructions(read,loadGame);
            var fullLoad=RouteInstructionIndex(loadGameIl,RouteToken(native,0x06000CD5));
            Check(loadGame.Name=="LoadGame" && RouteIndex(loadGameCalls,m=>m.Name=="PrecheckSaveCorruption")>=0 &&
                RouteIndex(loadGameCalls,RouteToken(native,0x06000CD5))>RouteIndex(loadGameCalls,m=>m.Name=="PrecheckSaveCorruption") &&
                fullLoad>0 && loadGameIl[fullLoad-1][1] is FieldInfo && ((FieldInfo)loadGameIl[fullLoad-1][1]).Name=="saveInfo",
                "Game.LoadGame calls the full LoadArea 06000CD5 with the selected SaveInfo as its last argument (a world replacement, not travel)");
            var saveGame=native.ManifestModule.ResolveMethod(0x06000CE4);
            var saveGameCalls=RouteCalls(read,saveGame);
            Check(saveGame.Name=="SaveGame" && saveGame.GetParameters().Length==2 && saveGame.GetParameters()[0].Name=="saveInfo" &&
                RouteIndex(saveGameCalls,RouteToken(native,0x06008028))>=0 &&
                RouteIndex(saveGameCalls,RouteToken(native,0x06008029))>RouteIndex(saveGameCalls,RouteToken(native,0x06008028)),
                "Game.SaveGame consults IsSaveAllowed before it queues SaveRoutine (a refusal there leaves only a UI warning)");
            // Known issues S01 diagnostic: the refusals after IsSaveAllowed, in the order the request line reports them.
            // The two settings are fields of the native settings root, so the order is read from every instruction.
            var saveOrder=new System.Collections.Generic.Dictionary<string,int>(StringComparer.Ordinal);
            var saveIndex=0;
            foreach(var ins in (System.Collections.IEnumerable)read.Invoke(null,new object[]{saveGame,null}))
            {
                var saveOperand=ins.GetType().GetField("operand").GetValue(ins);
                var saveMember=saveOperand as MemberInfo;
                var saveKey=saveMember==null?null:saveMember.DeclaringType.Name+"."+saveMember.Name;
                if(saveKey!=null && !saveOrder.ContainsKey(saveKey)) saveOrder.Add(saveKey,saveIndex);
                saveIndex++;
            }
            Check(saveOrder.ContainsKey("SettingsListScreen.OnlyOneSave") && saveOrder.ContainsKey("SettingsListScreen.AutosaveEnabled") &&
                saveOrder["SaveManager.IsSaveAllowed"]<saveOrder["SettingsListScreen.OnlyOneSave"] &&
                saveOrder["SettingsListScreen.OnlyOneSave"]<saveOrder["SaveManager.IsIronmanSave"] &&
                saveOrder["SaveManager.IsIronmanSave"]<saveOrder["SaveInfo.set_Type"] &&
                saveOrder["SaveInfo.set_Type"]<saveOrder["SettingsListScreen.AutosaveEnabled"] &&
                saveOrder["SettingsListScreen.AutosaveEnabled"]<saveOrder["SaveManager.SaveRoutine"] &&
                saveOrder["SaveManager.SaveRoutine"]<saveOrder["LoadingProcess.StartLoadingProcess"],
                "Game.SaveGame decides IsSaveAllowed, then the one-save mode and its single slot, then the autosave setting, all before SaveRoutine is constructed and queued");
            var start=native.ManifestModule.ResolveMethod(0x0600378A);
            var startCalls=RouteCalls(read,start);
            var partyList=RouteIndex(startCalls,RouteToken(native,0x06000DE0));
            var selectAll=RouteIndex(startCalls,m=>m.Name=="SelectAll");
            var moveSelected=RouteIndex(startCalls,m=>m.Name=="MoveSelectedUnitsToPoint");
            Check(start.Name=="StartAreaTransition" && RouteIndex(startCalls,m=>m.Name=="get_IsInCombat")>=0 &&
                partyList>=0 && selectAll>partyList && moveSelected>selectAll && RouteIndex(startCalls,m=>m.Name=="<StartAreaTransition>b__0")>=0,
                "an entrance click builds its group from the party list, selects all, then orders only the selected units");
            var callback=native.ManifestModule.ResolveMethod(0x0600AE7E);
            var runTransition=native.ManifestModule.ResolveMethod(0x0600378B);
            var runCalls=RouteCalls(read,runTransition);
            Check(RouteIndex(RouteCalls(read,callback),RouteToken(native,0x0600378B))>=0 &&
                RouteIndex(runCalls,RouteToken(native,0x0600264D))>=0 && RouteIndex(runCalls,RouteToken(native,0x060026B2))>RouteIndex(runCalls,RouteToken(native,0x0600264D)),
                "each selected unit receives its own UnitAreaTransition through UnitCommands.Run (the KMC Run patch sees the rider's)");
            var selectAllNative=native.ManifestModule.ResolveMethod(0x060034FE);
            Check(RouteIndex(RouteCalls(read,selectAllNative),RouteToken(native,0x060034F5))>=0,
                "SelectionManager.SelectAll selects through MultiSelect (KMC projects a mounted horse onto its rider there)");
            var partyCalls2=RouteCalls(read,native.ManifestModule.ResolveMethod(0x06000DE0));
            Check(RouteIndex(partyCalls2,m=>m.Name=="get_ControllableCharacters")>=0 &&
                RouteIndex(RouteCalls(read,native.ManifestModule.ResolveMethod(0x0600A38E)),m=>m.Name=="get_IsDirectlyControllable")>=0,
                "group membership comes from the directly controllable party, not the selection (a mounted horse is a member)");
            var proximity=RouteInstructions(read,native.ManifestModule.ResolveMethod(0x0600263F));
            var thirtySix=false; foreach(var ins in proximity) if(ins[1] is float && (float)ins[1]==36f) thirtySix=true;
            Check(thirtySix && RouteInstructionIndex(proximity,m=>m.Name=="SqrMechanicsDistance")>=0,
                "an entrance group may also start once every member stands within 6 m of the transition");
            var ended=RouteCalls(read,native.ManifestModule.ResolveMethod(0x060026D0));
            Check(RouteIndex(ended,RouteToken(native,0x06002748))>=0 && RouteIndex(ended,RouteToken(native,0x0600274D))>=0,
                "a member command that ends without success interrupts the whole group; a successful one counts its unit once");
            var transitionType=native.GetType("Kingmaker.UnitLogic.Commands.UnitAreaTransition",true);
            var groupField=native.GetType("Kingmaker.UnitLogic.Commands.UnitGroupCommand",true).GetField("GroupCommand");
            var publicCtor=false;
            foreach(var ctor in transitionType.GetConstructors())
            {
                var ps=ctor.GetParameters();
                if(ps.Length==2 && ps[0].ParameterType.FullName=="Kingmaker.UnitLogic.Commands.AreaTransitionGroupCommand" &&
                    ps[1].ParameterType.FullName=="UnityEngine.Vector3" && ctor.MetadataToken==0x0600264D) publicCtor=true;
            }
            var groupCtorAssigns=false;
            foreach(var ins in RouteInstructions(read,native.ManifestModule.ResolveMethod(0x060026CE)))
                if(ins[1] is FieldInfo && ((FieldInfo)ins[1]).MetadataToken==0x04001A4A) groupCtorAssigns=true;
            var transitionCtorCalls=RouteCalls(read,native.ManifestModule.ResolveMethod(0x0600264D));
            Check(publicCtor && groupField!=null && groupField.IsPublic && groupCtorAssigns &&
                RouteIndex(transitionCtorCalls,RouteToken(native,0x060026CE))>=0,
                "the product's entrance carrier uses the public native UnitAreaTransition constructor and group field");
            var original=native.ManifestModule.ResolveMethod(0x06008025);
            var instructions=(System.Collections.IEnumerable)read.Invoke(null,new object[]{original,null});
            var legacyInstruction=harmonyAssembly.GetType("Harmony12.CodeInstruction",true);
            var listType=typeof(System.Collections.Generic.List<>).MakeGenericType(legacyInstruction);
            var legacy=(System.Collections.IList)Activator.CreateInstance(listType);
            foreach(var instruction in instructions)
            {
                var type=instruction.GetType();
                legacy.Add(Activator.CreateInstance(legacyInstruction,new[]{
                    type.GetField("opcode").GetValue(instruction),type.GetField("operand").GetValue(instruction)}));
            }
            var transformed=(System.Collections.IEnumerable)isolation.GetMethod("SaveRootTranspiler",
                BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{legacy,original});
            var replaced=0; var retained=0;
            foreach(var instruction in transformed)
            {
                var operandMember=legacyInstruction.GetField("operand").GetValue(instruction) as MethodInfo;
                if(operandMember==null) continue;
                if(operandMember.DeclaringType==isolation && operandMember.Name=="IsolatedDataParent") replaced++;
                if(operandMember.Module==native.ManifestModule && operandMember.MetadataToken==0x06001BC7) retained++;
            }
            Check(replaced==2 && retained==0,"both exact native descriptor path branches are rewritten");
            foreach (var adapterName in new[]{"NativeCombatActorPersistence","NativeTurnPersistence","NativeCombatTurnPersistence"})
            {
                var adapter=candidate.GetType("KingmakerMountedCombat.Integration."+adapterName,true);
                System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(adapter.TypeHandle);
                Check(true,"exact native field/signature bindings: "+adapterName);
            }
            var deferred=candidate.GetType("KingmakerMountedCombat.Integration.NativeDeferredSave",true);
            var startOriginal=native.ManifestModule.ResolveMethod(0x06007FC5);
            var startLegacy=(System.Collections.IList)Activator.CreateInstance(listType);
            var startOps=new System.Collections.Generic.List<object>();
            var startOperands=new System.Collections.Generic.List<object>();
            foreach(var instruction in (System.Collections.IEnumerable)read.Invoke(null,new object[]{startOriginal,null}))
            {
                var t=instruction.GetType();var op=t.GetField("opcode").GetValue(instruction);
                var operand=t.GetField("operand").GetValue(instruction);
                startOps.Add(op);startOperands.Add(operand);
                startLegacy.Add(Activator.CreateInstance(legacyInstruction,new[]{op,operand}));
            }
            var startResult=(System.Collections.IEnumerable)deferred.GetMethod("TransformStart",
                BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{startLegacy});
            int startIndex=0,startChanges=0;
            var gotInserted=false;
            foreach(var instruction in startResult)
            {
                var op=legacyInstruction.GetField("opcode").GetValue(instruction);
                var operand=legacyInstruction.GetField("operand").GetValue(instruction);
                var expected=startOperands[startIndex] as MethodInfo;
                if(expected!=null && expected.MetadataToken==0x06007FC9 && expected.Module==native.ManifestModule)
                {
                    if(!gotInserted)
                    {
                        if(!op.Equals(System.Reflection.Emit.OpCodes.Ldarg_1) || operand!=null)
                            throw new InvalidOperationException("Native queued operation argument was not preserved.");
                        gotInserted=true;continue;
                    }
                    var replacement=operand as MethodInfo;
                    if(replacement==null || replacement.DeclaringType!=deferred || replacement.Name!="StartScreen" ||
                        !op.Equals(System.Reflection.Emit.OpCodes.Call))
                        throw new InvalidOperationException("Unexpected native loading activation rewrite.");
                    startChanges++;
                }
                else if(!Equals(op,startOps[startIndex]) || !Equals(operand,startOperands[startIndex]))
                    throw new InvalidOperationException("Native loading queue/owner/timer instruction changed.");
                startIndex++;
            }
            Check(startChanges==1 && startIndex==startOps.Count && gotInserted,
                "real native activation rewrite changes only screen admission; queue owner, callbacks and timers retained");

            var tickOriginal=native.ManifestModule.ResolveMethod(0x06007FC2);
            var tickLegacy=(System.Collections.IList)Activator.CreateInstance(listType);
            var tickOps=new System.Collections.Generic.List<object>();
            var tickOperands=new System.Collections.Generic.List<object>();
            foreach(var instruction in (System.Collections.IEnumerable)read.Invoke(null,new object[]{tickOriginal,null})) {
                var t=instruction.GetType();var op=t.GetField("opcode").GetValue(instruction);
                var operand=t.GetField("operand").GetValue(instruction);
                tickOps.Add(op);tickOperands.Add(operand);
                tickLegacy.Add(Activator.CreateInstance(legacyInstruction,new[]{op,operand}));
            }
            var tickResult=(System.Collections.IEnumerable)deferred.GetMethod("TransformTick",
                BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{tickLegacy});
            var tickIndex=0;var tickChanges=0;var tickInserted=false;
            foreach(var instruction in tickResult) {
                var op=legacyInstruction.GetField("opcode").GetValue(instruction);
                var operand=legacyInstruction.GetField("operand").GetValue(instruction);
                var expected=tickOperands[tickIndex] as MethodInfo;
                if(expected!=null && expected.DeclaringType==typeof(System.Collections.IEnumerator) && expected.Name=="MoveNext") {
                    if(!tickInserted) {
                        if(!op.Equals(System.Reflection.Emit.OpCodes.Ldarg_0)||operand!=null) throw new Exception("Native owner argument differs");
                        tickInserted=true;continue;
                    }
                    var replacement=operand as MethodInfo;
                    if(replacement==null||replacement.DeclaringType!=deferred||replacement.Name!="MoveNext"||
                        !op.Equals(System.Reflection.Emit.OpCodes.Call)) throw new Exception("Unexpected native tick rewrite");
                    tickChanges++;
                } else if(!Equals(op,tickOps[tickIndex])||!Equals(operand,tickOperands[tickIndex])) throw new Exception("Native queue completion changed");
                tickIndex++;
            }
            Check(tickChanges==1 && tickIndex==tickOps.Count && tickInserted,
                "exact native tick rewrite preserves progress, queue, screen, timer and callback bookkeeping");

            // KI03A3: native Update empties the queue itself when a loading fails; only that one call is redirected.
            var pumpOriginal=native.ManifestModule.ResolveMethod(0x06007FC1);
            var pumpLegacy=(System.Collections.IList)Activator.CreateInstance(listType);
            var pumpOps=new System.Collections.Generic.List<object>();
            var pumpOperands=new System.Collections.Generic.List<object>();
            foreach(var instruction in (System.Collections.IEnumerable)read.Invoke(null,new object[]{pumpOriginal,null})) {
                var t=instruction.GetType();var op=t.GetField("opcode").GetValue(instruction);
                var operand=t.GetField("operand").GetValue(instruction);
                pumpOps.Add(op);pumpOperands.Add(operand);
                pumpLegacy.Add(Activator.CreateInstance(legacyInstruction,new[]{op,operand}));
            }
            var pumpResult=(System.Collections.IEnumerable)deferred.GetMethod("TransformFailure",
                BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{pumpLegacy});
            var pumpIndex=0;var pumpChange=-1;
            foreach(var instruction in pumpResult) {
                var op=legacyInstruction.GetField("opcode").GetValue(instruction);
                var operand=legacyInstruction.GetField("operand").GetValue(instruction);
                var replacement=operand as MethodInfo;
                if(replacement!=null && replacement.DeclaringType==deferred) {
                    var expected=pumpOperands[pumpIndex] as MethodInfo;
                    if(pumpChange>=0 || expected==null || expected.Name!="Clear" || replacement.Name!="DropQueue" ||
                        !op.Equals(System.Reflection.Emit.OpCodes.Call)) throw new Exception("Unexpected native failure rewrite");
                    pumpChange=pumpIndex;
                } else if(!Equals(op,pumpOps[pumpIndex])||!Equals(operand,pumpOperands[pumpIndex])) throw new Exception("Native failure handling changed");
                pumpIndex++;
            }
            var reported=pumpOperands.FindIndex(x=>x is MethodInfo && ((MethodInfo)x).Name=="ReportException");
            Check(pumpOriginal.Name=="Update" && pumpIndex==pumpOps.Count && pumpChange>=0 && reported>pumpChange,
                "exact native failure rewrite ends the owned saves where native empties its queue, in front of its own report and way out");

            VerifyNativeDeferredOwner(native,candidate);
            VerifySaveCompletionReportIsolation(candidate);
            VerifySaveObservationIsolation(candidate,read);
            VerifyNativeAbilitySettlement(native,candidate);
            VerifyNativeTouchCommitment(native,candidate);
            VerifyFinalDeathStrandedCommand(native,candidate);
            VerifyStrandedRetirementOrder(candidate,read);
            VerifyRefusedHeader(native,candidate,read);
            var saveGate=native.ManifestModule.ResolveMethod(0x06008028);
            var saveInstructions=(System.Collections.IEnumerable)read.Invoke(null,new object[]{saveGate,null});
            var saveLegacy=(System.Collections.IList)Activator.CreateInstance(listType);
            var originalOps=new System.Collections.Generic.List<object>();
            var originalOperands=new System.Collections.Generic.List<object>();
            foreach(var instruction in saveInstructions)
            {
                var type=instruction.GetType();
                var op=type.GetField("opcode").GetValue(instruction);
                var operand=type.GetField("operand").GetValue(instruction);
                originalOps.Add(op); originalOperands.Add(operand);
                saveLegacy.Add(Activator.CreateInstance(legacyInstruction,new[]{op,operand}));
            }
            var persistencePatches=candidate.GetType("KingmakerMountedCombat.Integration.MountedPatchController",true)
                .GetNestedType("PatchMethods",BindingFlags.NonPublic);
            var gateResult=(System.Collections.IEnumerable)persistencePatches.GetMethod("CombatSaveAdmissionTranspiler",
                BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{saveLegacy});
            int gateCount=0,gateChanges=0;
            foreach(var instruction in gateResult)
            {
                var op=legacyInstruction.GetField("opcode").GetValue(instruction);
                var operand=legacyInstruction.GetField("operand").GetValue(instruction);
                var oldMethod=originalOperands[gateCount] as MethodInfo;
                if(oldMethod!=null && oldMethod.Module==native.ManifestModule && oldMethod.MetadataToken==0x06000DBF)
                {
                    var changed=operand as MethodInfo;
                    Check(changed!=null && changed.Name=="CombatBlocksSave" &&
                        op.Equals(System.Reflection.Emit.OpCodes.Call),"only native combat predicate delegates to persistence");
                    gateChanges++;
                }
                else if(!Equals(op,originalOps[gateCount]) || !Equals(operand,originalOperands[gateCount]))
                    throw new InvalidOperationException("An unrelated native save predicate changed.");
                gateCount++;
            }
            Check(gateChanges==1 && gateCount==originalOps.Count,
                "native area/game-over/dialog/cutscene/encounter/dual-companion gates and branches retained");
            var buffTick=native.ManifestModule.ResolveMethod(0x06002A02);
            var buffLegacy=(System.Collections.IList)Activator.CreateInstance(listType);
            var buffOps=new System.Collections.Generic.List<object>();
            var buffOperands=new System.Collections.Generic.List<object>();
            var currentSites=new System.Collections.Generic.List<int>();
            foreach(var instruction in (System.Collections.IEnumerable)read.Invoke(null,new object[]{buffTick,null}))
            {
                var type=instruction.GetType();
                var op=type.GetField("opcode").GetValue(instruction);
                var operand=type.GetField("operand").GetValue(instruction);
                var buffMember=operand as MethodInfo;
                if(buffMember!=null && buffMember.Module==native.ManifestModule && buffMember.MetadataToken==0x06000BFA)
                    currentSites.Add(buffOps.Count);
                buffOps.Add(op); buffOperands.Add(operand);
                buffLegacy.Add(Activator.CreateInstance(legacyInstruction,new[]{op,operand}));
            }
            Check(currentSites.Count==2,"exact native buff owner and caster comparisons");
            var changedBuff=new System.Collections.Generic.List<object>();
            foreach(var instruction in (System.Collections.IEnumerable)persistencePatches.GetMethod("PairedBuffTimerTranspiler",
                BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{buffLegacy})) changedBuff.Add(instruction);
            int cursor=0;
            for(int i=0;i<buffOps.Count;i++)
            {
                var op=legacyInstruction.GetField("opcode").GetValue(changedBuff[cursor]);
                var operand=legacyInstruction.GetField("operand").GetValue(changedBuff[cursor]);
                if(i==currentSites[0]+4 || i==currentSites[1]+5)
                {
                    var hook=operand as MethodInfo;
                    var branch=changedBuff[++cursor];
                    if(!op.Equals(System.Reflection.Emit.OpCodes.Call) || hook==null || hook.Name!="PairedBuffTimerActor" ||
                        !legacyInstruction.GetField("opcode").GetValue(branch).Equals(System.Reflection.Emit.OpCodes.Brtrue) ||
                        !Equals(legacyInstruction.GetField("operand").GetValue(branch),buffOperands[i]))
                        throw new InvalidOperationException("Native buff eligibility replacement changed its continuation.");
                }
                else if(!Equals(op,buffOps[i]) || !Equals(operand,buffOperands[i]))
                    throw new InvalidOperationException("Native timer or effect body changed.");
                cursor++;
            }
            Check(cursor==changedBuff.Count && cursor==buffOps.Count+2,
                "both buff eligibility comparisons extended; native timers, loops, death cleanup and delivery unchanged");
            var buffType=native.GetType("Kingmaker.UnitLogic.Buffs.Buff",true);
            foreach(var field in new[]{"RoundNumber","NextTickTime","TickTime"})
            {
                var property=buffType.GetProperty(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                Check(property!=null && Attribute.IsDefined(property,
                    Type.GetType("Newtonsoft.Json.JsonPropertyAttribute, Newtonsoft.Json",true)),
                    "native serialized buff timer member "+field);
            }
            var commit=native.ManifestModule.ResolveMethod(0x0600802A);
            var commitLegacy=(System.Collections.IList)Activator.CreateInstance(listType);
            var commitOps=new System.Collections.Generic.List<object>();
            var commitOperands=new System.Collections.Generic.List<object>();
            foreach(var instruction in (System.Collections.IEnumerable)read.Invoke(null,new object[]{commit,null}))
            {
                var type=instruction.GetType();var op=type.GetField("opcode").GetValue(instruction);
                var operand=type.GetField("operand").GetValue(instruction);
                commitOps.Add(op);commitOperands.Add(operand);
                commitLegacy.Add(Activator.CreateInstance(legacyInstruction,new[]{op,operand}));
            }
            var workerBoundary=candidate.GetType("KingmakerMountedCombat.Integration.NativeSaveWorkerBoundary",true);
            var workerLegacy=(System.Collections.IList)Activator.CreateInstance(listType);
            for(int i=0;i<commitOps.Count;i++)
                workerLegacy.Add(Activator.CreateInstance(legacyInstruction,new[]{commitOps[i],commitOperands[i]}));
            var workerChanged=new System.Collections.Generic.List<object>();
            foreach(var instruction in (System.Collections.IEnumerable)workerBoundary.GetMethod("Transform",
                BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{workerLegacy,commit})) workerChanged.Add(instruction);
            int workerCursor=0,workerReplaced=0;
            for(int i=0;i<commitOps.Count;i++)
            {
                var oldCall=commitOperands[i] as MethodInfo;
                if(oldCall!=null && oldCall.DeclaringType==typeof(System.Threading.Tasks.Task) && oldCall.Name=="WaitAny")
                {
                    foreach(var expectedLocal in new[]{4,6}) {
                        var instruction=workerChanged[workerCursor++];
                        var local=legacyInstruction.GetField("operand").GetValue(instruction) as LocalVariableInfo;
                        if(!legacyInstruction.GetField("opcode").GetValue(instruction).Equals(System.Reflection.Emit.OpCodes.Ldloc_S) ||
                            local==null || local.LocalIndex!=expectedLocal) throw new Exception("Save worker task argument changed");
                    }
                    var replacement=workerChanged[workerCursor++];
                    var call=legacyInstruction.GetField("operand").GetValue(replacement) as MethodInfo;
                    if(call==null || call.DeclaringType!=workerBoundary || call.Name!="WaitForAll" ||
                        !legacyInstruction.GetField("opcode").GetValue(replacement).Equals(System.Reflection.Emit.OpCodes.Call))
                        throw new Exception("Save worker wait replacement changed");
                    workerReplaced++;
                }
                else {
                    var instruction=workerChanged[workerCursor++];
                    if(!Equals(legacyInstruction.GetField("opcode").GetValue(instruction),commitOps[i]) ||
                        !Equals(legacyInstruction.GetField("operand").GetValue(instruction),commitOperands[i]))
                        throw new Exception("Unrelated native save worker instruction changed");
                }
            }
            Check(workerReplaced==1 && workerCursor==workerChanged.Count && workerCursor==commitOps.Count+2,
                "exact worker drains all four real tasks; snapshot, commit, catches and native cleanup instructions retained");
            var atomic=candidate.GetType("KingmakerMountedCombat.Integration.NativeMountedArchiveCommit",true);
            var changedCommit=new System.Collections.Generic.List<object>();
            foreach(var instruction in (System.Collections.IEnumerable)atomic.GetMethod("Transform",
                BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{commitLegacy})) changedCommit.Add(instruction);
            int commitCursor=0, replacementCalls=0;
            for(int i=0;i<commitOps.Count;i++)
            {
                var nativeCall=commitOperands[i] as MethodInfo;
                var token=nativeCall==null || nativeCall.Module!=native.ManifestModule ? 0 : nativeCall.MetadataToken;
                var instruction=changedCommit[commitCursor];
                var op=legacyInstruction.GetField("opcode").GetValue(instruction);
                var operand=legacyInstruction.GetField("operand").GetValue(instruction);
                if(token==0x06007FB2 || token==0x0600806D)
                {
                    if(!op.Equals(token==0x06007FB2 ? System.Reflection.Emit.OpCodes.Ldarg_1 : System.Reflection.Emit.OpCodes.Ldarg_3))
                        throw new InvalidOperationException("Native commit argument identity changed.");
                    instruction=changedCommit[++commitCursor];
                    var hook=legacyInstruction.GetField("operand").GetValue(instruction) as MethodInfo;
                    if(!legacyInstruction.GetField("opcode").GetValue(instruction).Equals(System.Reflection.Emit.OpCodes.Call) ||
                        hook==null || hook.DeclaringType!=atomic || hook.Name!=(token==0x06007FB2 ? "PreservePrevious" : "Replace"))
                        throw new InvalidOperationException("Native commit replacement hook differs.");
                    replacementCalls++;
                }
                else if(!Equals(op,commitOps[i]) || !Equals(operand,commitOperands[i]))
                    throw new InvalidOperationException("Native serialization, callbacks or failure handling changed.");
                commitCursor++;
            }
            Check(replacementCalls==2 && commitCursor==changedCommit.Count && commitCursor==commitOps.Count+2,
                "native worker only replaces original-delete/ZIP-rename; serialization, folder path and failure handling unchanged");
            var settingsRefresh=native.GetType("Kingmaker.UI.SettingsUI.SettingsRoot",true)
                .GetMethod("HandleSettingsUpdated",BindingFlags.Public|BindingFlags.Static);
            Check(settingsRefresh!=null && settingsRefresh.MetadataToken==0x0600346B &&
                settingsRefresh.GetParameters().Length==0,"exact native boolean cache refresh seam");
            isolation.GetMethod("SettingsRefreshPostfix",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
            Check(true,"unbound persistence cache callback leaves ordinary configuration untouched");
            var slider=native.GetType("Kingmaker.UI.SettingsUI.SettingsEntitySlider",true);
            var boolean=native.GetType("Kingmaker.UI.SettingsUI.SettingsEntityBool",true);
            patch.Invoke(null,new object[]{harmony,slider,"get_CurrentValue",0x060033EE,Type.EmptyTypes,"NativeSlotCountPrefix",null});
            patch.Invoke(null,new object[]{harmony,boolean,"get_CurrentValue",0x06003364,Type.EmptyTypes,"NativeAutosaveEnabledPrefix",null});
            Check(true,"exact native slot count and autosave getters accept scoped test prefixes");
            var floatArgs=new object[]{null,7f};var boolArgs=new object[]{null,false};
            Check((bool)isolation.GetMethod("NativeSlotCountPrefix",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,floatArgs) &&
                (float)floatArgs[1]==7f &&
                (bool)isolation.GetMethod("NativeAutosaveEnabledPrefix",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,boolArgs) &&
                !(bool)boolArgs[1],"unbound native category getters preserve all settings");
            var nativeSaver=native.GetType("Kingmaker.EntitySystem.Persistence.ZipSaver",true);
            patch.Invoke(null,new object[]{harmony,nativeSaver,"SaveJson",0x06008063,new[]{typeof(string),typeof(string)},"LoadHeaderJsonPrefix",null});
            patch.Invoke(null,new object[]{harmony,nativeSaver,"Save",0x06008068,Type.EmptyTypes,"LoadHeaderCommitPrefix",null});
            patch.Invoke(null,new object[]{harmony,nativeSaver,"Clear",0x06008067,Type.EmptyTypes,"ClearPrefix",null});
            patch.Invoke(null,new object[]{harmony,nativeSaver,"RenameFile",0x0600806D,new[]{typeof(string)},"RenamePrefix",null});
            Check(true,"narrow native header, commit, clear and rename guards construct without iterator rewriting");
            // The write leases are observed and released by the isolation itself, on
            // the exact native PrepareSave and worker tokens, so the integration-absent
            // process (persistence controller unpatched) still commits its own write.
            // Those engine methods carry Unity internal calls and cannot be compiled by
            // Harmony here, so the probe resolves the seams by token and binds the
            // postfix descriptor parameters by name, exactly as Harmony will.
            var resolveSeam=isolation.GetMethod("ResolveWriteSeam",BindingFlags.Static|BindingFlags.NonPublic);
            var seamManager=native.GetType("Kingmaker.EntitySystem.Persistence.SaveManager",true);
            var seamSave=native.GetType("Kingmaker.EntitySystem.Persistence.SaveInfo",true);
            var seamDto=native.GetType("Kingmaker.EntitySystem.Persistence.SavesStorage.SaveCreateDTO",true);
            var preparedSeam=(MethodBase)resolveSeam.Invoke(null,new object[]{seamManager,"PrepareSave",0x06008025,new[]{seamSave}});
            var workerSeam=(MethodBase)resolveSeam.Invoke(null,new object[]{seamManager,"SerializeAndSaveThread",0x0600802A,new[]{seamSave,seamDto,seamSave}});
            var preparedPostfix=isolation.GetMethod("PreparedWritePostfix",BindingFlags.Static|BindingFlags.NonPublic);
            var workerPostfix=isolation.GetMethod("WorkerCompletePostfix",BindingFlags.Static|BindingFlags.NonPublic);
            Check(preparedSeam.MetadataToken==0x06008025 && workerSeam.MetadataToken==0x0600802A &&
                preparedPostfix!=null && preparedPostfix.GetParameters().Length==1 && preparedPostfix.GetParameters()[0].ParameterType==seamSave &&
                preparedPostfix.GetParameters()[0].Name==preparedSeam.GetParameters()[0].Name &&
                workerPostfix!=null && workerPostfix.GetParameters().Length==1 && workerPostfix.GetParameters()[0].ParameterType==seamSave &&
                workerPostfix.GetParameters()[0].Name==workerSeam.GetParameters()[0].Name,
                "isolation-owned write lease seams resolve the exact native PrepareSave and worker tokens and bind their descriptor parameters by name");
            bool wrongSeamRefused=false;
            try { resolveSeam.Invoke(null,new object[]{seamManager,"PrepareSave",0x06008026,new[]{seamSave}}); }
            catch(TargetInvocationException e) { wrongSeamRefused=e.InnerException is InvalidOperationException; }
            Check(wrongSeamRefused,"a write seam whose native token differs is refused before any patch is constructed");
            Check((bool)isolation.GetMethod("CloudPrefix",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null),
                "unbound isolation leaves ordinary cloud behavior unchanged");
            Console.WriteLine("TODO native Unity construction of PrepareSave/load/stash/cloud isolation; no native write authorized");
        }
        finally { harmonyType.GetMethod("UnpatchAll").Invoke(harmony,new object[]{id}); }
        // Use the real strict authorization service and a real qualified fixture
        // DTO. The unavailable game-world boundary is a sentinel: touching it
        // before rejecting the invalid request must fail this test.
        var testPath=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(candidatePath),"..","Tests",
            new DirectoryInfo(Path.GetDirectoryName(candidatePath)).Name,"KingmakerMountedCombat.Tests.exe"));
        var component=Assembly.LoadFrom(testPath);
        var fixtureSource=component.GetType("KingmakerMountedCombat.Tests.RuntimeSaveAuthorizationTests",true)
            .GetMethod("ValidFixture",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
        var json=Assembly.LoadFrom(Path.Combine(managed,"Newtonsoft.Json.dll")).GetType("Newtonsoft.Json.JsonConvert",true);
        var fixtureJson=(string)json.GetMethod("SerializeObject",new[]{typeof(object)}).Invoke(null,new[]{fixtureSource});
        var fixture=json.GetMethod("DeserializeObject",new[]{typeof(string),typeof(Type)}).Invoke(null,new object[]{
            fixtureJson,candidate.GetType("KingmakerMountedCombat.Diagnostics.RuntimeFixtureIdentity",true)});
        var authorizationType=candidate.GetType("KingmakerMountedCombat.Diagnostics.RuntimeSaveAuthorization",true);
        var authorization=Activator.CreateInstance(authorizationType,true);
        var lease=(IDisposable)authorizationType.GetMethod("Activate").Invoke(authorization,new object[]{fixture,owned,false});
        var controller=candidate.GetType("KingmakerMountedCombat.Integration.MountedPatchController",true);
        var bridge=controller.GetNestedType("PatchBridge",BindingFlags.NonPublic);
        var callbacks=controller.GetNestedType("PatchMethods",BindingFlags.NonPublic);
        var flags=BindingFlags.NonPublic|BindingFlags.Static;
        try
        {
            bridge.GetField("SaveAuthorization",flags).SetValue(null,authorization);
            bridge.GetField("Service",flags).SetValue(null,System.Runtime.Serialization.FormatterServices.GetUninitializedObject(
                candidate.GetType("KingmakerMountedCombat.Integration.GameMountedRelationshipService",true)));
            var saveArgs=new object[]{null,null,false,null,false};
            Check(!(bool)callbacks.GetMethod("SavePrefix",flags).Invoke(null,saveArgs) && !(bool)saveArgs[4],
                "denied native save returns before relationship/control cleanup");
            var loadArgs=new object[]{null,null,false,null,false};
            Check(!(bool)callbacks.GetMethod("LoadPrefix",flags).Invoke(null,loadArgs) && !(bool)loadArgs[4],
                "denied native load returns before relationship cleanup");
            Check((int)authorizationType.GetProperty("UnauthorizedWriteCount").GetValue(authorization,null)==1 &&
                (int)authorizationType.GetProperty("UnauthorizedLoadCount").GetValue(authorization,null)==1,
                "denied boundaries retain strict authorization telemetry");
        }
        finally
        {
            bridge.GetField("SaveAuthorization",flags).SetValue(null,null);
            bridge.GetField("Service",flags).SetValue(null,null);
            lease.Dispose();
        }
        var saverType=native.GetType("Kingmaker.EntitySystem.Persistence.ZipSaver",true);
        var path=Path.Combine(owned,"owned-native-archive.zks");
        var renamed=Path.Combine(owned,"owned-renamed.zks");
        const string member="kmc-mounted-state";
        const string metadata="{\"schemaVersion\":1,\"campaignId\":\"fixture\",\"riderId\":\"native-actor\"}";
        var loaderType=native.GetType("Kingmaker.EntitySystem.Persistence.ThreadedGameLoader",true);
        var loader=Activator.CreateInstance(loaderType,new object[]{null,false});
        var inventory=loaderType.GetMethod("CreateStateData",BindingFlags.NonPublic|BindingFlags.Instance);
        Check(inventory.MetadataToken==0x06008055,"exact native archive area-inventory contract");
        inventory.Invoke(loader,new object[]{new System.Collections.Generic.List<string>{"header.json",member}});
        Check(true,"extensionless metadata does not create a native area record");
        object saver=Activator.CreateInstance(saverType,new object[]{path});
        try
        {
            saverType.GetMethod("SaveJson").Invoke(saver,new object[]{"header","{\"Name\":\"owned storage probe\"}"});
            saverType.GetMethod("SaveBytes").Invoke(saver,new object[]{member,System.Text.Encoding.UTF8.GetBytes(metadata)});
            Check(!File.Exists(path),"native metadata addition does not write before Save");
            saverType.GetMethod("Save").Invoke(saver,null);
            Check(File.Exists(path),"native archive Save writes an owned archive");
            Check(System.Text.Encoding.UTF8.GetString((byte[])saverType.GetMethod("ReadBytes").Invoke(saver,new object[]{member}))==metadata,
                "owned metadata survives native archive commit");
            ((IDisposable)saver).Dispose();
            var clone=saverType.GetMethod("Clone").Invoke(saver,null);
            try
            {
                Check(System.Text.Encoding.UTF8.GetString((byte[])saverType.GetMethod("ReadBytes").Invoke(clone,new object[]{member}))==metadata,
                    "metadata reads through a fresh native saver clone");
                saverType.GetMethod("SaveJson").Invoke(clone,new object[]{"header","{\"LoadedTimes\":1}"});
                saverType.GetMethod("Save").Invoke(clone,null);
            }
            finally { ((IDisposable)clone).Dispose(); }
            Check(System.Text.Encoding.UTF8.GetString((byte[])saverType.GetMethod("ReadBytes").Invoke(saver,new object[]{member}))==metadata,
                "native header update preserves unknown archive members");
            ((IDisposable)saver).Dispose();
            saverType.GetMethod("RenameFile").Invoke(saver,new object[]{renamed});
            Check(!File.Exists(path) && File.Exists(renamed),"native rename moves the whole owned archive");
            Check(System.Text.Encoding.UTF8.GetString((byte[])saverType.GetMethod("ReadBytes").Invoke(saver,new object[]{member}))==metadata,
                "metadata survives rename without original filename or sidecar");
        }
        finally
        {
            ((IDisposable)saver).Dispose();
            foreach(var file in new[]{path,renamed}) if(File.Exists(file)) File.Delete(file);
        }
        var atomicType=candidate.GetType("KingmakerMountedCombat.Integration.NativeMountedArchiveCommit",true);
        var originalPath=Path.Combine(owned,"atomic-original.zks");
        var stagedPath=Path.Combine(owned,"atomic-staged.zks");
        var originalSaver=Activator.CreateInstance(saverType,new object[]{originalPath});
        var stagedSaver=Activator.CreateInstance(saverType,new object[]{stagedPath});
        foreach(var entry in new[]{new[]{"LoadGame","06000CE0"},new[]{"LoadGameFromMainMenu","06000CE2"},new[]{"LoadGameForSmokeTest","06000CE1"}})
        {
            var method=native.GetType("Kingmaker.Game",true).GetMethod(entry[0],BindingFlags.Instance|BindingFlags.Public,
                null,new[]{native.GetType("Kingmaker.EntitySystem.Persistence.SaveInfo",true)},null);
            Check(method!=null && method.MetadataToken==Convert.ToInt32(entry[1],16),
                "exact native "+entry[0]+" admission precedes the queued load iterator");
        }
        VerifyNativeColdDescriptor(native,candidate,owned);
        VerifyNativeEffectBoundary(native,candidate);
        VerifyBootstrapCampaign(candidate,owned);
        var saveInfoType=native.GetType("Kingmaker.EntitySystem.Persistence.SaveInfo",true);
        var originalInfo=Activator.CreateInstance(saveInfoType);
        var stagedInfo=Activator.CreateInstance(saveInfoType);
        saveInfoType.GetProperty("Saver").SetValue(originalInfo,originalSaver,null);
        saveInfoType.GetProperty("Saver").SetValue(stagedInfo,stagedSaver,null);
        try
        {
            saverType.GetMethod("SaveJson").Invoke(originalSaver,new object[]{"header","{\"Name\":\"old native slot\"}"});
            saverType.GetMethod("SaveBytes").Invoke(originalSaver,new object[]{member,System.Text.Encoding.UTF8.GetBytes("old metadata")});
            saverType.GetMethod("Save").Invoke(originalSaver,null);
            saverType.GetMethod("SaveJson").Invoke(stagedSaver,new object[]{"header","{\"Name\":\"new native snapshot\"}"});
            saverType.GetMethod("SaveBytes").Invoke(stagedSaver,new object[]{member,System.Text.Encoding.UTF8.GetBytes(metadata)});
            saverType.GetMethod("Save").Invoke(stagedSaver,null);
            var oldHash=Hash(originalPath);var newHash=Hash(stagedPath);
            atomicType.GetMethod("PreservePrevious",flags).Invoke(null,new[]{originalSaver,stagedInfo});
            Check(Hash(originalPath)==oldHash,"native replacement preparation retains last-good complete bytes");
            bool failed=false;
            using(var held=new FileStream(originalPath,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                try { atomicType.GetMethod("Replace",flags).Invoke(null,new[]{stagedSaver,originalPath,originalInfo}); }
                catch(TargetInvocationException error){failed=error.InnerException is IOException;}
            }
            Check(failed && Hash(originalPath)==oldHash && Hash(stagedPath)==newHash,
                "failed actual native-saver replacement leaves both complete archives intact");
            atomicType.GetMethod("Replace",flags).Invoke(null,new[]{stagedSaver,originalPath,originalInfo});
            Check(!File.Exists(stagedPath) && Hash(originalPath)==newHash &&
                (string)saverType.GetProperty("FolderName").GetValue(stagedSaver,null)==originalPath,
                "actual native-saver replacement atomically moves exact complete archive and rebinds path");
            Check(System.Text.Encoding.UTF8.GetString((byte[])saverType.GetMethod("ReadBytes").Invoke(stagedSaver,new object[]{member}))==metadata,
                "atomic replacement preserves archive-scoped metadata without rewriting contents");
        }
        finally
        {
            ((IDisposable)originalSaver).Dispose();((IDisposable)stagedSaver).Dispose();
            foreach(var file in new[]{originalPath,stagedPath}) if(File.Exists(file))File.Delete(file);
        }
        var isolated=Path.Combine(owned,"Saved Games");
        Directory.CreateDirectory(isolated);
        var readPath=Path.Combine(isolated,"owned-read.zks");
        var readSaver=Activator.CreateInstance(saverType,new object[]{readPath});
        var binding=BindingFlags.NonPublic|BindingFlags.Static;
        try
        {
            saverType.GetMethod("SaveJson").Invoke(readSaver,new object[]{"header","{\"LoadedTimes\":0}"});
            saverType.GetMethod("Save").Invoke(readSaver,null);
            var before=Hash(readPath);
            var entryType=candidate.GetType("KingmakerMountedCombat.Diagnostics.PersistenceSaveEntry",true);
            var entry=Activator.CreateInstance(entryType,true);
            foreach(var pair in new[]{new[]{"FileName","owned-read.zks"},new[]{"InternalName","owned"},
                new[]{"SaveType","Manual"},new[]{"Area",new string('a',32)},new[]{"InitialSha256",before}})
                entryType.GetProperty(pair[0]).SetValue(entry,pair[1],null);
            var writable=Activator.CreateInstance(entryType,true);
            foreach(var pair in new[]{new[]{"FileName","owned-write.zks"},new[]{"InternalName","owned-write"},
                new[]{"SaveType","Manual"},new[]{"Area",new string('a',32)}})
                entryType.GetProperty(pair[0]).SetValue(writable,pair[1],null);
            entryType.GetProperty("Writable").SetValue(writable,true,null);
            var entries=Array.CreateInstance(entryType,2);entries.SetValue(entry,0);entries.SetValue(writable,1);
            var authorityType=candidate.GetType("KingmakerMountedCombat.Diagnostics.PersistenceSaveAuthorization",true);
            var authority=authorityType.GetConstructors(BindingFlags.NonPublic|BindingFlags.Instance)[0].Invoke(
                new object[]{owned,"owned-campaign","owned",new string('b',64),entries});
            isolation.GetMethod("Bind",binding).Invoke(null,new[]{authority});
            var patch=isolation.GetMethod("Patch",binding);
            patch.Invoke(null,new object[]{harmony,saverType,"SaveJson",0x06008063,new[]{typeof(string),typeof(string)},"LoadHeaderJsonPrefix",null});
            patch.Invoke(null,new object[]{harmony,saverType,"Save",0x06008068,Type.EmptyTypes,"LoadHeaderCommitPrefix",null});
            // The integration-absent load keeps every isolated load read-only
            // through the isolation's own LoadRoutine seam, bound to the exact
            // native token, and installs it at most once.
            var detachedSeam=isolation.GetMethod("InstallDetachedReadOnlyLoad",binding,null,new[]{harmonyType},null);
            detachedSeam.Invoke(null,new object[]{harmony});
            detachedSeam.Invoke(null,new object[]{harmony});
            Check((bool)isolation.GetProperty("DetachedReadOnlyLoadInstalled",binding).GetValue(null,null),
                "detached read-only load seam constructs once on the exact native LoadRoutine token");
            var routine=(System.Collections.Generic.IEnumerator<object>)isolation.GetMethod("WrapReadOnlyLoad",binding).Invoke(
                null,new object[]{WriteHeader(saverType,readSaver),readPath});
            using(routine){while(routine.MoveNext()){}}
            Check(Hash(readPath)==before,"enumerated isolated load preserves actual native archive bytes");
            bool unleasedDenied=false;
            try { using(var ordinary=WriteHeader(saverType,readSaver)){while(ordinary.MoveNext()){}} }
            catch(TargetInvocationException e) { unleasedDenied=e.InnerException is InvalidOperationException; }
            Check(unleasedDenied && Hash(readPath)==before,"outside-load commit requires an explicit write lease");
            var writePath=Path.Combine(isolated,"owned-write.zks");
            var writeSaver=Activator.CreateInstance(saverType,new object[]{writePath});
            var targetType=candidate.GetType("KingmakerMountedCombat.Diagnostics.RuntimeSaveTarget",true);
            var target=Activator.CreateInstance(targetType,true);
            foreach(var pair in new[]{new[]{"InternalName","owned-write"},new[]{"FileName","owned-write.zks"},
                new[]{"FullPath",writePath},new[]{"SaveType","Manual"},new[]{"GameId","owned-campaign"},
                new[]{"GameName","owned"},new[]{"Area",new string('a',32)}})
                targetType.GetProperty(pair[0]).SetValue(target,pair[1],null);
            var writeLease=authorityType.GetMethod("BeginWrite",BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(authority,new[]{target,isolated});
            var pending=(System.Collections.IDictionary)isolation.GetField("writes",binding).GetValue(null);
            var transactionType=isolation.GetNestedType("WriteTransaction",BindingFlags.NonPublic);
            var descriptor=Activator.CreateInstance(native.GetType("Kingmaker.EntitySystem.Persistence.SaveInfo",true));
            var transaction=Activator.CreateInstance(transactionType,BindingFlags.NonPublic|BindingFlags.Instance,null,
                new object[]{descriptor,writePath,writeLease},null);
            pending.Add(writeSaver,transaction);
            try
            {
                saverType.GetMethod("SaveJson").Invoke(writeSaver,new object[]{"header","{}"});
                Check(!File.Exists(writePath),"authorized native metadata stage does not claim a disk write");
                saverType.GetMethod("Save").Invoke(writeSaver,null);
                Check(File.Exists(writePath) && pending.Contains(writeSaver),"real native archive commit retains ownership through the worker boundary");
                authorityType.GetMethod("AssertReadableArchive",BindingFlags.NonPublic|BindingFlags.Instance)
                    .Invoke(authority,new object[]{writePath});
                Check(true,"completed native archive becomes readable through the same strict authority");
                var clear=isolation.GetMethod("ClearPrefix",binding);
                Check(!(bool)clear.Invoke(null,new[]{writeSaver}) && !File.Exists(writePath) && pending.Contains(writeSaver),
                    "failed native worker may remove only its own completed staging archive");
                bool readDenied=false;
                try { clear.Invoke(null,new[]{readSaver}); } catch(TargetInvocationException e){readDenied=e.InnerException is InvalidOperationException;}
                Check(readDenied && Hash(readPath)==before,"worker cleanup cannot delete the read-only loaded archive");
                isolation.GetMethod("ObserveWorkerComplete",binding).Invoke(null,new[]{descriptor});
                isolation.GetMethod("ObserveWorkerComplete",binding).Invoke(null,new[]{descriptor});
                Check(!pending.Contains(writeSaver),"native worker completion releases its transaction exactly once");
            }
            finally { ((IDisposable)writeSaver).Dispose(); ((IDisposable)writeLease).Dispose(); pending.Remove(writeSaver); if(File.Exists(writePath)) File.Delete(writePath); }
            isolation.GetField("authority",binding).SetValue(null,null);
            using(var ordinary=WriteHeader(saverType,readSaver)){while(ordinary.MoveNext()){}}
            Check(Hash(readPath)!=before,"unbound ordinary native writer retains normal behavior");
        }
        finally
        {
            harmonyType.GetMethod("UnpatchAll").Invoke(harmony,new object[]{id});
            isolation.GetField("authority",binding).SetValue(null,null);
            ((IDisposable)readSaver).Dispose();
            if(File.Exists(readPath)) File.Delete(readPath);
            Directory.Delete(isolated);
        }
        Console.WriteLine("PERSISTENCE ASSEMBLY/STORAGE CONTRACT PASS="+passes+" FAIL=0; not native gameplay qualification");
    }
}
'@
try { [KmcPersistenceContractProbe]::Run($kmcManaged,$kmcDll,$kmcOwned) }
catch { Write-Output $_.Exception.ToString(); exit 1 }
finally {
    # Remove only this exact empty probe directory, never recursively.
    if((Test-Path -LiteralPath $kmcOwned)-and @(Get-ChildItem -LiteralPath $kmcOwned -Force).Count-eq0){
        [IO.Directory]::Delete($kmcOwned)
    }
}
