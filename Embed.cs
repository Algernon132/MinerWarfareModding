using System;
using System.IO;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Build-time only. Wrap Main so the resolver is installed before the CLR
// compiles any method referencing the mod API, including third-party plugins.
class Embed
{
    static void Main(string[] args)
    {
        using (var m = ModuleDefinition.ReadModule(args[0]))
        {
            var original = m.EntryPoint;
            var type = new TypeDefinition("", "MinerModsBootstrap",
                TypeAttributes.Abstract | TypeAttributes.Sealed, m.TypeSystem.Object);
            m.Types.Add(type);
            var assembly = typeof(System.Reflection.Assembly);
            var cached = new FieldDefinition("Runtime", FieldAttributes.Static | FieldAttributes.Private,
                m.ImportReference(assembly));
            type.Fields.Add(cached);
            var resolve = new MethodDefinition("Resolve", MethodAttributes.Static | MethodAttributes.Private,
                cached.FieldType);
            type.Methods.Add(resolve);
            resolve.Parameters.Add(new ParameterDefinition(m.TypeSystem.Object));
            resolve.Parameters.Add(new ParameterDefinition(m.ImportReference(typeof(ResolveEventArgs))));
            var il = resolve.Body.GetILProcessor();
            var miss = il.Create(OpCodes.Ldnull);
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Callvirt, m.ImportReference(typeof(ResolveEventArgs).GetProperty("Name").GetGetMethod()));
            il.Emit(OpCodes.Newobj, m.ImportReference(typeof(System.Reflection.AssemblyName).GetConstructor(new[]{typeof(string)})));
            il.Emit(OpCodes.Callvirt, m.ImportReference(typeof(System.Reflection.AssemblyName).GetProperty("Name").GetGetMethod()));
            il.Emit(OpCodes.Ldstr, "MinerMods");
            il.Emit(OpCodes.Call, m.ImportReference(typeof(string).GetMethod("op_Equality", new[]{typeof(string),typeof(string)})));
            il.Emit(OpCodes.Brfalse, miss);
            il.Emit(OpCodes.Ldsfld, cached);
            il.Emit(OpCodes.Ret);
            il.Append(miss);
            il.Emit(OpCodes.Ret);

            var entry = new MethodDefinition("Launch", MethodAttributes.Static | MethodAttributes.Private,
                original.ReturnType);
            type.Methods.Add(entry);
            foreach (var p in original.Parameters) entry.Parameters.Add(new ParameterDefinition(p.ParameterType));
            foreach (var attr in original.CustomAttributes) entry.CustomAttributes.Add(attr);
            original.Attributes = (original.Attributes & ~MethodAttributes.MemberAccessMask) | MethodAttributes.Assembly;
            il = entry.Body.GetILProcessor();
            il.Emit(OpCodes.Ldstr, Convert.ToBase64String(File.ReadAllBytes(args[1])));
            il.Emit(OpCodes.Call, m.ImportReference(typeof(Convert).GetMethod("FromBase64String")));
            il.Emit(OpCodes.Call, m.ImportReference(assembly.GetMethod("Load", new[]{typeof(byte[])})));
            il.Emit(OpCodes.Stsfld, cached);
            il.Emit(OpCodes.Call, m.ImportReference(typeof(AppDomain).GetProperty("CurrentDomain").GetGetMethod()));
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ldftn, resolve);
            il.Emit(OpCodes.Newobj, m.ImportReference(typeof(ResolveEventHandler).GetConstructor(new[]{typeof(object),typeof(IntPtr)})));
            il.Emit(OpCodes.Callvirt, m.ImportReference(typeof(AppDomain).GetEvent("AssemblyResolve").GetAddMethod()));
            foreach (var p in entry.Parameters) il.Emit(OpCodes.Ldarg, p);
            il.Emit(OpCodes.Call, original);
            il.Emit(OpCodes.Ret);
            m.EntryPoint = entry;
            m.Write(args[2]);
        }
    }
}
