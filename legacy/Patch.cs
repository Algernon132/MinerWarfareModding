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
            var input=module.GetType("FarseerPhysics.SamplesFramework.InputHelper");
            Func<string,MethodReference> present=n=>module.ImportReference(typeof(Presentation).GetMethod(n));
            var render=module.GetType("FarseerPhysics.SamplesFramework.ScreenManager").Methods.Single(m=>m.Name=="Draw");
            var ri=render.Body.GetILProcessor();
            // After transition textures have been rendered, start the fixed-size scene before Clear.
            var black=render.Body.Instructions.Single(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="get_Black");
            ri.InsertBefore(black,ri.Create(OpCodes.Call,present("Scene")));
            foreach(var i in render.Body.Instructions.Where(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name.StartsWith("get_BackBuffer")).ToArray()){
                var n=((MethodReference)i.Operand).Name;
                if(n=="get_BackBufferWidth" || n=="get_BackBufferHeight")
                    ri.InsertAfter(i,ri.Create(OpCodes.Call,present(n.Substring(14))));
            }
            foreach(var m in input.Methods.Where(m=>m.Name=="get_virtual_state" || m.Name=="Fix_Mouse")){
                var b=m.Body.GetILProcessor();
                foreach(var x in m.Body.Instructions.ToArray()){
                    var method=x.Operand as MethodReference;
                    if(method!=null && method.DeclaringType.Name=="MouseState" && (method.Name=="get_X" || method.Name=="get_Y"))
                        b.InsertAfter(x,b.Create(OpCodes.Call,present(method.Name.Substring(4))));
                    if(m.Name=="Fix_Mouse" && x.OpCode==OpCodes.Conv_I4)
                        b.InsertAfter(x,b.Create(OpCodes.Call,present(x.Previous.Operand is FieldReference && ((FieldReference)x.Previous.Operand).Name=="X"?"OutX":"OutY")));
                }
                foreach(var x in m.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))
                    x.OpCode=(OpCode)typeof(OpCodes).GetFields().Single(f=>f.FieldType==typeof(OpCode) && ((OpCode)f.GetValue(null)).Name==x.OpCode.Name.Substring(0,x.OpCode.Name.Length-2)).GetValue(null);
            }
            var update=input.Methods.Single(m=>m.Name=="Update");
            var original=(MethodReference)update.Body.Instructions.First(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="GetState").Operand;
            var wrapper=new MethodDefinition("ReadController",MethodAttributes.Private|MethodAttributes.Static,original.ReturnType);
            input.Methods.Add(wrapper);
            wrapper.Parameters.Add(new ParameterDefinition(original.Parameters[0].ParameterType));
            var code=wrapper.Body.GetILProcessor();
            code.Emit(OpCodes.Ldarg_0);
            code.Emit(OpCodes.Ldarg_0);
            code.Emit(OpCodes.Call,original);
            code.Emit(OpCodes.Box,original.ReturnType);
            code.Emit(OpCodes.Call,Hook(module,"Pad"));
            code.Emit(OpCodes.Unbox_Any,original.ReturnType);
            code.Emit(OpCodes.Ret);
            foreach(var m in input.Methods.Where(m=>m!=wrapper && m.HasBody))
                foreach(var x in m.Body.Instructions.Where(x=>x.Operand==original))x.Operand=wrapper;
            var check=update.Body.Instructions.Single(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="get_IsConnected");
            var u=update.Body.GetILProcessor();
            var store=check.Next;
            u.InsertBefore(store,u.Create(OpCodes.Ldloc_0));
            u.InsertBefore(store,u.Create(OpCodes.Call,module.ImportReference(typeof(Pads).GetMethod("Connected"))));
            var weapon=module.GetType("FarseerPhysics.Weapon");
            foreach(string action in new[]{"shoot","update_bullets","Explode"}){
                var m=weapon.Methods.Single(z=>z.Name==action && (action!="Explode" || z.Parameters[0].ParameterType.Name=="Entity"));
                var b=m.Body.GetILProcessor();var first=m.Body.Instructions.First();
                b.InsertBefore(first,b.Create(OpCodes.Ldarg_0));
                if(action=="Explode")b.InsertBefore(first,b.Create(OpCodes.Ldarg_1));
                b.InsertBefore(first,b.Create(OpCodes.Call,Hook(module,action=="shoot"?"Attack":action=="Explode"?"OddBlast":"Bend")));
            }
            var damage=weapon.NestedTypes.SelectMany(z=>z.Methods).Single(z=>z.Name=="<apply_explosion>b__5");
            var db=damage.Body.GetILProcessor();
            // Scale the radius (and the query diameter) by sqrt(2) for twice the area.
            foreach(var m in new[]{damage,weapon.Methods.Single(z=>z.Name=="apply_explosion")}){
                var b=m.Body.GetILProcessor();
                foreach(var x in m.Body.Instructions.Where(i=>i.Operand is FieldReference && ((FieldReference)i.Operand).Name=="explosionRange").ToArray()){
                    var conv=x.Next;
                    if(conv.OpCode==OpCodes.Ldc_I4_2)conv=conv.Next.Next;
                    if(conv.OpCode!=OpCodes.Conv_R4)throw new InvalidDataException("Explosion range conversion");
                    var n=conv.Next;
                    b.InsertBefore(n,b.Create(OpCodes.Ldarg_0));
                    if(m==damage)b.InsertBefore(n,b.Create(OpCodes.Ldfld,damage.DeclaringType.Fields.Single(f=>f.Name=="<>4__this")));
                    b.InsertBefore(n,b.Create(OpCodes.Call,Hook(module,"BlastRadius")));
                }
                foreach(var x in m.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))
                    x.OpCode=(OpCode)typeof(OpCodes).GetFields().Single(f=>f.FieldType==typeof(OpCode) && ((OpCode)f.GetValue(null)).Name==x.OpCode.Name.Substring(0,x.OpCode.Name.Length-2)).GetValue(null);
            }
            var save=damage.Body.Instructions.Single(i=>i.Offset==227 && i.OpCode==OpCodes.Stloc_2);
            db.InsertBefore(save,db.Create(OpCodes.Ldloc_1));
            db.InsertBefore(save,db.Create(OpCodes.Call,Hook(module,"Blast")));
            foreach(var x in damage.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))
                x.OpCode=(OpCode)typeof(OpCodes).GetFields().Single(f=>f.FieldType==typeof(OpCode) && ((OpCode)f.GetValue(null)).Name==x.OpCode.Name.Substring(0,x.OpCode.Name.Length-2)).GetValue(null);
            // The native bomb collision shape and origin depend on the texture name.
            var bombCheck=weapon.Methods.Single(m=>m.Name==".ctor").Body.Instructions.Single(i=>i.Offset==482);
            if(((MethodReference)bombCheck.Operand).Name!="op_Equality")throw new InvalidDataException("bomb check");
            bombCheck.Operand=Hook(module,"IsBomb");
            foreach(var type in module.Types.Where(v=>v.Name=="Camera2D" || v.Name=="BackgroundScreen" || v.Name=="InputHelper"))
            foreach(var m in type.Methods.Where(v=>v.HasBody)){
                var b=m.Body.GetILProcessor();
                foreach(var x in m.Body.Instructions.Where(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="get_Viewport").ToArray()){
                    var n=x.Next;
                    var vt=((MethodReference)x.Operand).ReturnType;
                    b.InsertBefore(n,b.Create(OpCodes.Box,vt));
                    b.InsertBefore(n,b.Create(OpCodes.Call,present("LogicalViewport")));
                    b.InsertBefore(n,b.Create(OpCodes.Unbox_Any,vt));
                }
            }
            var add=weapon.Methods.Single(m=>m.Name=="add_bullet");
            var fuse=add.Body.Instructions.Single(x=>x.Offset==494);
            var a=add.Body.GetILProcessor();
            a.InsertBefore(fuse,a.Create(OpCodes.Ldarg_0));
            a.InsertBefore(fuse,a.Create(OpCodes.Ldloc_3));
            a.InsertBefore(fuse,a.Create(OpCodes.Call,Hook(module,"Fuse")));
            foreach(string name in new[]{"try_shoot","dispose"}){
                var w=weapon.Methods.Single(m=>m.Name==name);
                var start=w.Body.Instructions.First();
                var b=w.Body.GetILProcessor();
                b.InsertBefore(start,b.Create(OpCodes.Ldarg_0));
                b.InsertBefore(start,b.Create(OpCodes.Call,Hook(module,name=="dispose"?"Disarm":"Trigger")));
                if(name=="try_shoot"){
                    b.InsertBefore(start,b.Create(OpCodes.Brfalse,start));
                    b.InsertBefore(start,b.Create(OpCodes.Ldc_I4_1));
                    b.InsertBefore(start,b.Create(OpCodes.Ret));
                }
            }
            Tail(game.Methods.Single(m => m.Name == ".ctor"), "Start", false);
            Tail(game.Methods.Single(m => m.Name == "Update"), "Tick", true);
            Tail(game.Methods.Single(m => m.Name == "Draw"), "Frame", true);
            var player = module.GetType("FarseerPhysics.Player");
            foreach(var m in player.Methods.Where(v=>v.Name=="set_hp" || v.Name=="Update" || v.Name=="respawn")){
                var b=m.Body.GetILProcessor();
                var cap=m.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldc_I4_S && (sbyte)i.Operand==100);
                cap.OpCode=OpCodes.Ldarg_0;cap.Operand=null;
                b.InsertAfter(cap,b.Create(OpCodes.Call,Hook(module,"MaxHP")));
                if(m.Name=="Update"){
                    var start=m.Body.Instructions.First();
                    b.InsertBefore(start,b.Create(OpCodes.Ldarg_0));
                    b.InsertBefore(start,b.Create(OpCodes.Call,Hook(module,"Advance")));
                }
            }
            var ctor=player.Methods.Single(m=>m.Name==".ctor" && m.Parameters.Count==3);
            var pick=ctor.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldsfld && ((FieldReference)i.Operand).Name=="MinePick");
            var pt=((FieldReference)pick.Operand).FieldType;
            var builder=ctor.Body.GetILProcessor();
            var target=pick.Next;
            builder.InsertBefore(target,builder.Create(OpCodes.Box,pt));
            builder.InsertBefore(target,builder.Create(OpCodes.Ldarg_0));
            builder.InsertBefore(target,builder.Create(OpCodes.Call,Hook(module,"Pick")));
            builder.InsertBefore(target,builder.Create(OpCodes.Unbox_Any,pt));
            foreach(var m in weapon.Methods.Where(v=>v.Name=="apply_explosion" || v.Name=="update_bullets")){
                var b=m.Body.GetILProcessor();
                foreach(var x in m.Body.Instructions.Where(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="get_damage_to_terrain").ToArray()){
                    var n=x.Next;
                    b.InsertBefore(n,b.Create(OpCodes.Ldarg_0));
                    b.InsertBefore(n,b.Create(OpCodes.Call,Hook(module,"Terrain")));
                }
                foreach(var x in m.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))
                    x.OpCode=(OpCode)typeof(OpCodes).GetFields().Single(f=>f.FieldType==typeof(OpCode) && ((OpCode)f.GetValue(null)).Name==x.OpCode.Name.Substring(0,x.OpCode.Name.Length-2)).GetValue(null);
            }
            var shot=weapon.Methods.Single(m=>m.Name=="shoot");
            var fire=shot.Body.GetILProcessor();
            var angle=shot.Body.Instructions.First(i=>i.OpCode==OpCodes.Stloc_1);
            fire.InsertBefore(angle,fire.Create(OpCodes.Ldarg_0));
            fire.InsertBefore(angle,fire.Create(OpCodes.Ldloc_0));
            fire.InsertBefore(angle,fire.Create(OpCodes.Call,Hook(module,"Direction")));
            var score=module.GetType("FarseerPhysics.SamplesFramework.ScoreScreen").Methods.Single(m=>m.Name=="Draw");
            var sb=score.Body.GetILProcessor();
            var endDraw=score.Body.Instructions.Single(i=>i.Offset==493);
            var units=module.GetType("FarseerPhysics.SamplesFramework.ConvertUnits").Methods.Single(m=>m.Name=="ToIntDisplayUnits");
            // Query the animated entity after drawing so split players follow their own gold column.
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Ldloc_0));
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Ldarg_0));
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Ldfld,module.GetType("FarseerPhysics.SamplesFramework.ScoreScreen").Fields.Single(f=>f.Name=="_chars")));
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Ldloc_0));
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Ldelem_Ref));
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Callvirt,module.GetType("FarseerPhysics.Entity").Methods.Single(m=>m.Name=="get_position")));
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Call,units));
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Box,units.ReturnType));
            sb.InsertBefore(endDraw,sb.Create(OpCodes.Call,Hook(module,"ScoreGear")));
            Tail(player.Methods.Single(m => m.Name == ".ctor" && m.Parameters.Count == 3), "Player", false);

            Tail(player.Methods.Single(m=>m.Name=="respawn"),"ResetAir",false);
            foreach(var m in player.Methods.Where(m=>m.Name=="HandleInput" || m.Name=="HandleInputSplit" || m.Name=="Draw"))
            {
                var p=m.Body.GetILProcessor();
                foreach(var x in m.Body.Instructions.Where(x=>x.OpCode.OperandType==OperandType.ShortInlineBrTarget))
                    x.OpCode=(OpCode)typeof(OpCodes).GetFields().Single(f=>f.FieldType==typeof(OpCode) && ((OpCode)f.GetValue(null)).Name==x.OpCode.Name.Substring(0,x.OpCode.Name.Length-2)).GetValue(null);
                if(m.Name=="Draw")
                {
                    var end=m.Body.Instructions.Single(x=>x.Offset==641);
                    p.InsertBefore(end,p.Create(OpCodes.Ldarg_0));
                    foreach(var x in m.Body.Instructions.Where(x=>x.Offset>=565 && x.Offset<=576).ToArray())
                        p.InsertBefore(end,x.Operand==null?p.Create(x.OpCode):p.Create(x.OpCode,(MethodReference)x.Operand));
                    p.InsertBefore(end,p.Create(OpCodes.Box,((MethodReference)m.Body.Instructions.Single(x=>x.Offset==576).Operand).ReturnType));
                    p.InsertBefore(end,p.Create(OpCodes.Call,Hook(module,"Gear")));
                    continue;
                }
                // Only raise the upward clamp. Leave terminal falling speed unchanged.
                foreach(var lim in m.Body.Instructions.Where(i=>i.Operand is FieldReference && ((FieldReference)i.Operand).Name=="max_speed_y" && i.Next.OpCode==OpCodes.Neg).ToArray()){
                    var neg=lim.Next;
                    p.InsertBefore(neg,p.Create(OpCodes.Ldarg_0));
                    p.InsertBefore(neg,p.Create(OpCodes.Call,Hook(module,"Rise")));
                }
                var first=m.Body.Instructions.First();
                p.InsertBefore(first,p.Create(OpCodes.Ldarg_0));
                p.InsertBefore(first,p.Create(OpCodes.Call,Hook(module,"Frozen")));
                p.InsertBefore(first,p.Create(OpCodes.Brfalse,first));
                p.InsertBefore(first,p.Create(OpCodes.Ret));
                var body=(MethodReference)m.Body.Instructions.First(x=>x.Operand is MethodReference && ((MethodReference)x.Operand).Name=="get_body").Operand;
                foreach(var x in m.Body.Instructions.Where(x=>x.Operand is MethodReference && ((MethodReference)x.Operand).Name=="touching_ground").ToArray())
                {
                    var after=x.Next;
                    p.InsertBefore(x,p.Create(OpCodes.Dup));
                    p.InsertBefore(after,p.Create(OpCodes.Ldarg_1));
                    p.InsertBefore(after,p.Create(OpCodes.Ldc_I4,m.Name=="HandleInput"?4096:x.Offset<300?8192:4));
                    p.InsertBefore(after,p.Create(OpCodes.Ldarg_0));
                    p.InsertBefore(after,p.Create(OpCodes.Call,body));
                    p.InsertBefore(after,p.Create(OpCodes.Call,Hook(module,"Jump")));
                }
            }
            // Gold has a separate branch. Replace only the result of the weapon roll.
            var collect = module.GetType("FarseerPhysics.Globals").Methods.Single(m=>m.Name=="<.cctor>b__c");
            var roll = collect.Body.Instructions.Single(i=>i.OpCode==OpCodes.Call &&
                ((MethodReference)i.Operand).Name=="randomWeapon");
            var next=roll.Next;
            var data=((MethodReference)roll.Operand).ReturnType;
            var il=collect.Body.GetILProcessor();
            var tier=new VariableDefinition(module.TypeSystem.Int32);
            collect.Body.Variables.Add(tier);
            il.InsertBefore(roll,il.Create(OpCodes.Dup));
            il.InsertBefore(roll,il.Create(OpCodes.Stloc,tier));
            il.InsertBefore(next,il.Create(OpCodes.Box,data));
            il.InsertBefore(next,il.Create(OpCodes.Ldloc_0));
            il.InsertBefore(next,il.Create(OpCodes.Ldloc,tier));
            il.InsertBefore(next,il.Create(OpCodes.Call,Hook(module,"Drop")));
            il.InsertBefore(next,il.Create(OpCodes.Unbox_Any,data));
            // V9 offsets refer to the supported original game only.
            var world=module.Types.Single(t=>t.Name=="MyGameScreen");
            var globals=module.GetType("FarseerPhysics.Globals");
            Action<MethodDefinition,int,string> inject=(m,offset,hook)=>{
                var b=m.Body.GetILProcessor();
                b.InsertBefore(m.Body.Instructions.First(x=>x.Offset==offset),b.Create(OpCodes.Call,Hook(module,hook)));
            };
            inject(world.Methods.Single(m=>m.Name=="LoadContent"),712,"Seed");
            inject(world.Methods.Single(m=>m.Name=="Update"),545,"StepWorld");
            inject(world.Methods.Single(m=>m.Name=="Draw"),309,"PaintWorld");
            var mint=globals.Methods.Single(m=>m.Name=="create_coin");
            var mb=mint.Body.GetILProcessor();var coinAdd=mint.Body.Instructions.Single(x=>x.Offset==340);
            mb.InsertBefore(coinAdd,mb.Create(OpCodes.Dup));mb.InsertBefore(coinAdd,mb.Create(OpCodes.Call,Hook(module,"Coin")));
            a.InsertBefore(fuse,a.Create(OpCodes.Ldloc_1));a.InsertBefore(fuse,a.Create(OpCodes.Call,Hook(module,"Grenade")));
            var crate=globals.Methods.Single(m=>m.Name=="create_crate");
            var cb=crate.Body.GetILProcessor();var ready=crate.Body.Instructions.Single(x=>x.Offset==170);
            cb.InsertBefore(ready,cb.Create(OpCodes.Dup));
            cb.InsertBefore(ready,cb.Create(OpCodes.Call,Hook(module,"Chest")));
            // Reuse the game's normal opening animation and floating reward text.
            var props=collect.Body.Instructions.Single(x=>x.Offset==122);
            il.InsertBefore(props,il.Create(OpCodes.Dup));
            il.InsertBefore(props,il.Create(OpCodes.Ldloc_0));
            il.InsertBefore(props,il.Create(OpCodes.Call,Hook(module,"Reward")));
            il.InsertBefore(props,il.Create(OpCodes.Stloc_1));
            il.InsertBefore(props,il.Create(OpCodes.Ldloc_1));
            il.InsertBefore(props,il.Create(OpCodes.Brfalse,props));
            il.InsertBefore(props,il.Create(OpCodes.Pop));
            il.InsertBefore(props,il.Create(OpCodes.Br,collect.Body.Instructions.Single(x=>x.Offset==156)));
            var dig=globals.Methods.Single(m=>m.Name=="damage_grid");
            var di=dig.Body.GetILProcessor();var coin=dig.Body.Instructions.Single(x=>x.Offset==222);
            var firstDig=di.Create(OpCodes.Ldarg_0);
            dig.Body.Instructions.Single(x=>x.Offset==96).Operand=firstDig;
            di.InsertBefore(coin,firstDig);di.InsertBefore(coin,di.Create(OpCodes.Ldarg_1));
            di.InsertBefore(coin,di.Create(OpCodes.Call,Hook(module,"Mined")));
            di.InsertBefore(coin,di.Create(OpCodes.Brfalse,coin));di.InsertBefore(coin,di.Create(OpCodes.Ret));
            var bullets=weapon.Methods.Single(m=>m.Name=="update_bullets");
            var bi=bullets.Body.GetILProcessor();
            foreach(var x in bullets.Body.Instructions.Where(i=>i.Offset==310||i.Offset==1005).ToArray()){
                bi.InsertBefore(x,bi.Create(OpCodes.Ldarg_0));
                bi.InsertBefore(x,bi.Create(OpCodes.Call,Hook(module,"Digger")));
                bi.InsertAfter(x,bi.Create(OpCodes.Call,Hook(module,"EndDig")));
            }
            var sub=bullets.Body.Instructions.Single(x=>x.Offset==802);
            bi.InsertBefore(sub,bi.Create(OpCodes.Ldarg_0));bi.InsertBefore(sub,bi.Create(OpCodes.Ldloc,bullets.Body.Variables[6]));
            bi.InsertBefore(sub,bi.Create(OpCodes.Call,Hook(module,"Guard")));
            var hp=player.Methods.Single(m=>m.Name=="set_hp");
            var hi=hp.Body.GetILProcessor();var top=hp.Body.Instructions.First();
            hi.InsertBefore(top,hi.Create(OpCodes.Ldarg_0));hi.InsertBefore(top,hi.Create(OpCodes.Ldarg_1));
            hi.InsertBefore(top,hi.Create(OpCodes.Call,Hook(module,"Armor")));hi.InsertBefore(top,hi.Create(OpCodes.Starg,hp.Parameters[0]));
            var stop=weapon.Methods.Single(m=>m.Name=="stop_shooting");
            var si=stop.Body.GetILProcessor();var st=stop.Body.Instructions.First();
            si.InsertBefore(st,si.Create(OpCodes.Ldarg_0));si.InsertBefore(st,si.Create(OpCodes.Call,Hook(module,"Release")));
            foreach(var m in globals.NestedTypes.SelectMany(t=>t.Methods).Where(m=>m.Name.StartsWith("<create_coin>") && m.HasBody)){
                var b=m.Body.GetILProcessor();
                foreach(var x in m.Body.Instructions.Where(i=>i.OpCode==OpCodes.Stfld && ((FieldReference)i.Operand).Name=="money").ToArray()){
                    var dup=x.Previous.Previous.Previous.Previous;
                    b.InsertBefore(dup,b.Create(OpCodes.Dup));b.InsertBefore(dup,b.Create(OpCodes.Call,Hook(module,"Rich")));
                }
            }
            foreach(var m in new[]{dig,collect,crate,bullets,world.Methods.Single(z=>z.Name=="Update"),world.Methods.Single(z=>z.Name=="Draw"),world.Methods.Single(z=>z.Name=="LoadContent")}.Concat(globals.NestedTypes.SelectMany(t=>t.Methods).Where(m=>m.Name.StartsWith("<create_coin>") && m.HasBody)))
                foreach(var x in m.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))
                    x.OpCode=(OpCode)typeof(OpCodes).GetFields().Single(f=>f.FieldType==typeof(OpCode) && ((OpCode)f.GetValue(null)).Name==x.OpCode.Name.Substring(0,x.OpCode.Name.Length-2)).GetValue(null);
            module.Write(Path.Combine(dir,"Miner Warfare.exe"));
        }
    }
}
