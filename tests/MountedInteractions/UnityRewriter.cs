using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using dnlib.DotNet;
using dnlib.DotNet.Emit;

// Test tool. Copies the installed UnityEngine modules and gives every native entry point a managed body, so the game's own
// assemblies run in an ordinary process. A native method calls the stand-in marked with its name; without one it returns the
// default value of its type. The output holds Unity's code: it stays in obj and is never committed.
static class UnityRewriter
{
    static int Main(string[] args)
    {
        string managed = args[0], output = args[1], standInPath = args[2];
        var context = ModuleDef.CreateModuleContext();
        var resolver = (AssemblyResolver)context.AssemblyResolver;
        resolver.PreSearchPaths.Add(managed);
        resolver.EnableTypeDefCache = true;

        var standIns = new Dictionary<string, MethodDef>();
        foreach (var type in ModuleDefMD.Load(File.ReadAllBytes(standInPath), context).GetTypes())
            foreach (var method in type.Methods)
                foreach (var mark in method.CustomAttributes.Where(attribute => attribute.AttributeType.Name == "NativeAttribute"))
                    standIns[mark.ConstructorArguments[0].Value.ToString()] = method;

        // Called where nothing stands in for a native method that has an answer to give.
        var noAnswer = standIns[""];
        standIns.Remove("");

        var used = new HashSet<string>();
        foreach (var file in Directory.GetFiles(managed, "UnityEngine*.dll"))
        {
            var module = ModuleDefMD.Load(File.ReadAllBytes(file), context);
            foreach (var method in module.GetTypes().SelectMany(type => type.Methods)) Rewrite(module, method, standIns, used, noAnswer);
            module.Write(Path.Combine(output, Path.GetFileName(file)));
        }
        var unused = standIns.Keys.Where(name => !used.Contains(name)).ToArray();
        foreach (var name in unused) Console.Error.WriteLine("No Unity method matches the stand-in " + name);
        return unused.Length == 0 ? 0 : 1;
    }

    // "Type::Name" stands in for a native method; "Type::Name(parameter types)" for that overload, native or not.
    static void Rewrite(ModuleDef module, MethodDef method, Dictionary<string, MethodDef> standIns, HashSet<string> used, MethodDef noAnswer)
    {
        var native = method.IsInternalCall || method.IsPinvokeImpl;
        var name = method.DeclaringType.FullName + "::" + method.Name;
        var overload = name + "(" + string.Join(",", method.MethodSig.Params.Select(parameter => parameter.FullName)) + ")";
        MethodDef standIn;
        if (standIns.TryGetValue(overload, out standIn)) used.Add(overload);
        else if (native && standIns.TryGetValue(name, out standIn)) used.Add(name);
        if (!native && standIn == null) return;

        method.ImplAttributes = MethodImplAttributes.IL | MethodImplAttributes.Managed;
        if (method.IsPinvokeImpl)
        {
            method.Attributes &= ~MethodAttributes.PinvokeImpl;
            method.ImplMap = null;
        }
        var body = new CilBody { InitLocals = true };
        if (standIn != null)
        {
            foreach (var parameter in method.Parameters) body.Instructions.Add(Instruction.Create(OpCodes.Ldarg, parameter));
            IMethod target = new MemberRefUser(module, standIn.Name, Signature(module, standIn.MethodSig), module.Import(standIn.DeclaringType));
            if (standIn.HasGenericParameters)
            {
                var arguments = Enumerable.Range(0, method.GenericParameters.Count).Select(index => (TypeSig)new GenericMVar(index, method)).ToArray();
                target = new MethodSpecUser((IMethodDefOrRef)target, new GenericInstMethodSig(arguments));
            }
            body.Instructions.Add(Instruction.Create(OpCodes.Call, target));
        }
        else if (Answers(method))
        {
            body.Instructions.Add(Instruction.Create(OpCodes.Ldstr, name));
            body.Instructions.Add(Instruction.Create(OpCodes.Call, new MemberRefUser(module, noAnswer.Name, Signature(module, noAnswer.MethodSig), module.Import(noAnswer.DeclaringType))));
        }
        if (standIn == null && method.MethodSig.RetType.RemoveModifiers().ElementType != ElementType.Void)
        {
            var value = new Local(method.MethodSig.RetType);
            body.Variables.Add(value);
            body.Instructions.Add(Instruction.Create(OpCodes.Ldloc, value));
        }
        body.Instructions.Add(Instruction.Create(OpCodes.Ret));
        method.Body = body;
    }

    // Whoever calls it expects to learn something: a result, or what it writes into its arguments.
    static bool Answers(MethodDef method) => method.MethodSig.RetType.RemoveModifiers().ElementType != ElementType.Void ||
        method.MethodSig.Params.Any(parameter => parameter.RemoveModifiers() is ByRefSig && !method.Name.String.StartsWith("INTERNAL_CALL_Set") && !method.Name.String.StartsWith("set_"));

    static MethodSig Signature(ModuleDef module, MethodSig source)
    {
        var signature = new MethodSig(source.CallingConvention, source.GenParamCount, Own(module, source.RetType));
        foreach (var parameter in source.Params) signature.Params.Add(Own(module, parameter));
        return signature;
    }

    // A type of the module being rewritten has to be named by its own definition; a reference back to itself does not load.
    static TypeSig Own(ModuleDef module, TypeSig type)
    {
        if (type is ByRefSig) return new ByRefSig(Own(module, type.Next));
        if (type is SZArraySig) return new SZArraySig(Own(module, type.Next));
        var named = type as ClassOrValueTypeSig;
        var definition = named == null ? null : module.Find(named.TypeDefOrRef.FullName, false);
        if (definition == null) return module.Import(type);
        return named is ClassSig ? (TypeSig)new ClassSig(definition) : new ValueTypeSig(definition);
    }
}
