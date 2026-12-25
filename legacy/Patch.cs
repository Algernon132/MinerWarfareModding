using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Patch
{
    const string Supported = "38B3B847E9391752CCF71DA2FA00B0B86E7AFC298C524DE71B84AE9D6F2280DF";
    static MethodReference Hook(ModuleDefinition module, string name)
    {
        return module.ImportReference(typeof(Host).GetMethod(name));
    }

    // Keep branch targets pointing at the first instruction of the hook.
    static void Tail(MethodDefinition method, string hook, bool time)
    {
        var il = method.Body.GetILProcessor();
        var end = method.Body.Instructions.Single(i => i.OpCode == OpCodes.Ret);
        if (end != method.Body.Instructions.Last()) throw new InvalidDataException(method.FullName);
        end.OpCode = OpCodes.Ldarg_0;
        if (time) il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Call, Hook(method.Module, hook));
        il.Emit(OpCodes.Ret);
    }

    static void Main(string[] args)
    {
        string dir = Path.GetFullPath(args[0]);
        var bytes = File.ReadAllBytes(Path.Combine(dir, "Miner Warfare.exe"));
        using (var hash = SHA256.Create())
            if (BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "") != Supported)
                throw new InvalidDataException("Unsupported Miner Warfare.exe. Keep the original 2012 executable.");
        using (var module = ModuleDefinition.ReadModule(new MemoryStream(bytes)))
        {
            var game = module.GetType("FarseerPhysics.SamplesFramework.FarseerPhysicsGame");
            Tail(game.Methods.Single(m => m.Name == ".ctor"), "Start", false);
            Tail(game.Methods.Single(m => m.Name == "Update"), "Tick", true);
            Tail(game.Methods.Single(m => m.Name == "Draw"), "Frame", true);
            var player = module.GetType("FarseerPhysics.Player");
            Tail(player.Methods.Single(m => m.Name == ".ctor" && m.Parameters.Count == 3), "Player", false);

            // Gold has a separate branch. Replace only the result of the weapon roll.
            var collect = module.GetType("FarseerPhysics.Globals").Methods.Single(m=>m.Name=="<.cctor>b__c");
            var roll = collect.Body.Instructions.Single(i=>i.OpCode==OpCodes.Call &&
                ((MethodReference)i.Operand).Name=="randomWeapon");
            var next=roll.Next;
            var data=((MethodReference)roll.Operand).ReturnType;
            var il=collect.Body.GetILProcessor();
            il.InsertBefore(next,il.Create(OpCodes.Box,data));
            il.InsertBefore(next,il.Create(OpCodes.Ldloc_0));
            il.InsertBefore(next,il.Create(OpCodes.Call,Hook(module,"Drop")));
            il.InsertBefore(next,il.Create(OpCodes.Unbox_Any,data));
            module.Write(Path.Combine(dir,"Miner Warfare.exe"));
        }
    }
}
