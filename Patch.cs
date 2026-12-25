using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Patch
{
    const string Supported = "3D530D905A480DDB2A9E716D71A5FF0D0CEE3022B7F6E7CF27FEF5D1A682E97D";
    static MethodReference Hook(ModuleDefinition module, string name)
    {
        return module.ImportReference(typeof(MinerMods.Host).GetMethod(name));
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
                throw new InvalidDataException("Unsupported Miner Warfare.exe. Keep the original Steam executable.");
        using (var module = ModuleDefinition.ReadModule(new MemoryStream(bytes)))
        {
            var game = module.GetType("FarseerPhysics.SamplesFramework.MinerWarfareGame");
            Tail(game.Methods.Single(m => m.Name == ".ctor"), "Start", false);
            Tail(game.Methods.Single(m => m.Name == "Update"), "Tick", true);
            Tail(game.Methods.Single(m => m.Name == "Draw"), "Frame", true);
            var player = module.GetType("FarseerPhysics.Player");
            Tail(player.Methods.Single(m => m.Name == ".ctor" && m.Parameters.Count == 4), "Player", false);

            // All tier branches converge at this load. Local 1 holds List<WeaponData>.
            var roll = module.GetType("FarseerPhysics.WeaponData").Methods.Single(m => m.Name == "randomWeapon");
            var il = roll.Body.GetILProcessor();
            var anchor = roll.Body.Instructions.Single(i => i.OpCode == OpCodes.Ldsfld &&
                ((FieldReference)i.Operand).Name == "Random");
            var field = (FieldReference)anchor.Operand;
            if (roll.Body.Variables[1].VariableType.FullName != "System.Collections.Generic.List`1<FarseerPhysics.WeaponData>")
                throw new InvalidDataException("Unexpected crate pool");
            anchor.OpCode = OpCodes.Ldarg_0;
            anchor.Operand = null;
            var next = anchor.Next;
            il.InsertBefore(next, il.Create(OpCodes.Ldloc_1));
            il.InsertBefore(next, il.Create(OpCodes.Call, Hook(module, "Pool")));
            il.InsertBefore(next, il.Create(OpCodes.Ldsfld, field));
            var path = Path.Combine(dir, "Miner Warfare.Modded.exe");
            module.Write(path);
            using (var check = ModuleDefinition.ReadModule(path))
            {
                var calls = check.Types.SelectMany(t => t.Methods).Where(m => m.HasBody)
                    .SelectMany(m => m.Body.Instructions).Where(i => i.OpCode == OpCodes.Call)
                    .Select(i => (MethodReference)i.Operand).Where(m => m.DeclaringType.FullName == "MinerMods.Host");
                if (calls.Count() != 5) throw new InvalidDataException("Hook verification failed");
            }
            Console.WriteLine("Verified five hooks in " + path);
        }
    }
}
