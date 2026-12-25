using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;

static class Fields
{
    [ThreadStatic] static Dictionary<Type,Dictionary<string,FieldInfo>> cache;
    static FieldInfo Find(object obj,string name)
    {
        if(cache==null)cache=new Dictionary<Type,Dictionary<string,FieldInfo>>();
        Dictionary<string,FieldInfo> map;
        if(!cache.TryGetValue(obj.GetType(),out map))cache[obj.GetType()]=map=new Dictionary<string,FieldInfo>();
        FieldInfo known;if(map.TryGetValue(name,out known))return known;
        for(Type t=obj.GetType();t!=null;t=t.BaseType){
            var field=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
            if(field!=null)return map[name]=field;
        }
        throw new MissingFieldException(obj.GetType().FullName,name);
    }
    public static T Get<T>(object obj,string name){return (T)Find(obj,name).GetValue(obj);}
    public static void Set(object obj,string name,object value){Find(obj,name).SetValue(obj,value);}
}
public static partial class Host
{
    static readonly MinerClasses mod=new MinerClasses();
    static readonly Random rng=new Random();
    static int[] picks;
    static object[] guns;
    static Type data;
    public static void Log(string line)
    {
        try {
            var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinerWarfareLegacy");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir,"Legacy.log"),DateTime.Now.ToString("s")+" "+line+Environment.NewLine);
        } catch(IOException){} catch(UnauthorizedAccessException){}
    }
    public static void Start(object game)
    {
        Log("Legacy 9 game constructor expanded="+Display.Expanded+"  "+game.GetType().FullName);
        AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){Log("Unhandled "+e.ExceptionObject);};
        mod.Start(game);
        picks=(int[])AppDomain.CurrentDomain.GetData("MW.Classes");
        data=game.GetType().Assembly.GetType("FarseerPhysics.WeaponData",true);
    }
    static void Init()
    {
            guns = new object[] {
                Gun("BoomStick", "Quarry Breaker", 10, 12, 26, 16, 51),
                Gun("Rockets", "Bore Charge", 1, 0, 35, 9, 48),
                Gun("Mini", "Iron Rain", 4, 9, 11, 45, 74),
                Gun("Rockets", "Blast Hammer", 1, 1, 44, 7, 56),
                Gun("Mega", "Stampede", 6, 12, 8, 68, 80),
                Gun("Rocket4", "Caldera", 3, 7, 71, 5, 43),
                Gun("GlockParty", "Quickstep", 2, 6, 11, 36, 78),
                Gun("BoomStick", "Switchback", 5, 14, 15, 22, 53),
                Gun("Spread", "Dust Devil", 6, 17, 14, 36, 66),
                Gun("Ghost", "Slipstream", 1, 2, 10, 28, 78),
                Gun("Rampage", "Crosswind", 7, 23, 12, 44, 72),
                Gun("Ricochet", "Pinball", 8, 13, 29, 19, 48),
                Gun("Flintlock", "Plumb Line", 1, 0, 13, 35, 87),
                Gun("Assault", "Twin Sight", 2, 1, 12, 26, 91),
                Gun("Photon", "Needlepoint", 1, 0, 9, 37, 118),
                Gun("Mirrow", "Split Lens", 2, 2, 20, 22, 75),
                Gun("Gauss", "Longshot", 1, 0, 53, 5, 123),
                Gun("Spectre", "Night Watch", 1, 0, 51, 8, 36),
                Gun("Face", "Votive", 1, 3, 14, 17, 76),
                Gun("GlockParty", "Chorus", 3, 10, 17, 29, 69),
                Gun("Photon", "Dawn Pulse", 16, 180, 38, 9, 55),
                Gun("Mirrow", "Chapel Bell", 3, 9, 27, 17, 64),
                Gun("Ricochet", "Cathedral", 14, 14, 49, 14, 45),
                Gun("Photon", "Supernova", 32, 180, 50, 8, 72),
                Explosive("TNT","Seam Splitter",3,26,42,35,9,6,66,1),
                Explosive("Shuriken","Throwing Knives",6,65,14,32,3,4,56,5),
                Explosive("Bomb","Sticky Bomb",1,29,0,155,7,18,30000,5),
                Explosive("Bomb","Holy Hand Grenade",2,26,45,68,6,14,72,2),
            };
        
        Expand();Log(guns.Length+" weapons ready");
    }
    static object Explosive(string source,string name,int count,float speed,int cooldown,short damage,short radius,short power,short life,int special)
    {
        var gun=Gun(source,name,1,0,cooldown,count,speed);
        var a=Fields.Get<object>(gun,"ammo");
        Fields.Set(a,"damage",damage);
        Fields.Set(a,"explosionRange",radius);
        Fields.Set(a,"explosionPower",power);
        Fields.Set(a,"life",life);
        Fields.Set(a,"special",Enum.ToObject(Fields.Get<object>(a,"special").GetType(),special));
        if(name=="Holy Hand Grenade"){
            Fields.Set(gun,"texFileName","HolyBelt");
            Fields.Set(a,"texFileName","HolyOrb");
        }
        if(source=="Shuriken"){
            Fields.Set(a,"texFileName","ScoutKnife");
            Fields.Set(a,"frame_duration",(short)0);
            Fields.Set(a,"gravity_effect",false);
        }
        Fields.Set(gun,"ammo",a);
        return gun;
    }
    // Keep a single visible charge in slot 2 until the next press.
    static readonly System.Collections.Generic.Dictionary<object,object> armed=new System.Collections.Generic.Dictionary<object,object>();
    public static void Fuse(object weapon,object timer)
    {
        if(Fields.Get<string>(Fields.Get<object>(weapon,"data"),"name")!="Sticky Bomb")return;
        Fields.Set(timer,"_time",int.MaxValue);
        Fields.Set(timer,"repeat",false);
        armed[weapon]=timer;
        Fields.Set(weapon,"shootsInClip",2);
        Log("Sticky bomb armed");
    }
    public static bool Trigger(object weapon)
    {
        object timer;
        if(Display.Expanded && ExtraTrigger(weapon))return true;
        if(!armed.TryGetValue(weapon,out timer))return false;
        armed.Remove(weapon);
        Fields.Set(timer,"_time",0);
        Fields.Set(weapon,"shootsInClip",0);
        Log("Sticky bomb triggered");
        return true;
    }
    public static void Disarm(object weapon)
    {
        object timer;
        if(!armed.TryGetValue(weapon,out timer))return;
        armed.Remove(weapon);
        // Keep the game's removal callback, suppress the blast on replacement.
        var callbacks=Fields.Get<Delegate>(timer,"on_expire");
        foreach(var f in callbacks.GetInvocationList())
            if(f.Target==weapon)callbacks=Delegate.Remove(callbacks,f);
        Fields.Set(timer,"on_expire",callbacks);
        Fields.Set(timer,"_time",0);
    }
    public static object Pad(int slot,object state){return Pads.Read(slot,state);}
    static object Gun(string source,string name,int shots,int spread,int delay,int capacity,float speed)
    {
        object gun=data.GetField(source,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).GetValue(null);
        Fields.Set(gun,"name",name);
        Fields.Set(gun,"manyshot",shots);
        Fields.Set(gun,"accuracyDeg",spread);
        Fields.Set(gun,"rec_time",delay);
        Fields.Set(gun,"clipCapacity",capacity);
        Fields.Set(gun,"exitSpeed",speed);
        bool light=name=="Dawn Pulse" || name=="Supernova";
        if(light || name=="Twin Sight" || name=="Split Lens" || source=="Rockets"){
            object ammo=Fields.Get<object>(gun,"ammo");
            bool bore=name=="Bore Charge";
            int kind=source=="Rockets"?(bore?1:0):3;
            Fields.Set(ammo,"special",Enum.ToObject(Fields.Get<object>(ammo,"special").GetType(),kind));
            if(source=="Rockets"){
                Fields.Set(ammo,"damage",(short)(bore?17:53));
                Fields.Set(ammo,"explosionRange",(short)(bore?4:5));
                Fields.Set(ammo,"explosionPower",(short)(bore?3:8));
            }else{
                Fields.Set(ammo,"damage",(short)(light?(shots==16?9:13):(name=="Twin Sight"?10:16)));
                Fields.Set(ammo,"life",(short)(light?(shots==16?24:35):65));
            }
            Fields.Set(gun,"ammo",ammo);
        }
        return gun;
    }
    public static bool IsBomb(string texture,string bomb){
        return texture==bomb || texture=="HolyOrb" || texture=="Orb26" || texture.StartsWith("Orb3") || texture.StartsWith("Orb4");
    }
    public static short Terrain(short stock,object weapon){
        string n=Fields.Get<string>(Fields.Get<object>(weapon,"data"),"name");
        if(n=="Bore Charge")return 90;
        if(n=="Dawn Pulse" || n=="Supernova" || n=="Twin Sight" || n=="Split Lens")return 0;
        return stock;
    }
    public static float Direction(float angle,object weapon,int remaining){
        object d=Fields.Get<object>(weapon,"data");
        string name=Fields.Get<string>(d,"name");
        float basis=Fields.Get<float>(weapon,"angle");
        if(name=="Mirror Tax")return basis+(remaining==1?0:(float)Math.PI);
        if(name=="Clockwork")return basis+remaining*(float)Math.PI/2;
        if(name=="Prism Waltz")return basis+remaining*(float)Math.PI/4;
        if(name=="Forklift")return basis+(remaining-2)*.26f;
        if(name!="Dawn Pulse" && name!="Supernova")return angle;
        return Fields.Get<float>(weapon,"angle")+(float)(2*Math.PI*(remaining-1)/Fields.Get<int>(d,"manyshot"));
    }
    public static int Damage(int value,int role){return role==3?(int)Math.Round(value*1.2):value;}
    static void Boost(object d){
        var a=Fields.Get<object>(d,"ammo");
        Fields.Set(a,"damage",(short)Damage(Fields.Get<short>(a,"damage"),3));
        Fields.Set(d,"ammo",a);
    }
    public static object Equip(object d,int role){
        if(role!=3)return d;
        var copy=System.Runtime.CompilerServices.RuntimeHelpers.GetObjectValue(d);
        Boost(copy);return copy;
    }
    public static float Rise(float max,object player){
        return picks[Fields.Get<int>(player,"index")]==3?max*(float)Math.Sqrt(1.2):max;
    }
    public static int RandomClass(){return rng.Next(Display.Expanded?13:7);}
    public static object Drop(object stock,object player,int tier)
    {
        if(guns==null || tier<0 || tier>2)return stock;
        int slot=Fields.Get<int>(player,"index");
        int id=Choose(picks[slot],tier);
        if(Display.Expanded && id<0)return Shared(stock,picks[slot],tier,id);
        if(id==-2 || id==-3){var pool=id==-2?stockBelt[tier]:stockHand[tier];if(pool.Count>0)return pool[rng.Next(pool.Count)];}
        if(id<0)return Equip(stock,picks[slot]);
        var gun=guns[id];
        Log("P"+(slot+1)+" picked up "+Fields.Get<string>(gun,"name"));
        return Equip(gun,picks[slot]);
    }
    static bool tried;
    public static void Tick(object game,object time)
    {
        if(!tried){tried=true;
            Log("First update");
            try{Display.Configure=Presentation.Configure;Display.Apply(game);}catch(Exception e){Log("Display failure "+e);}
            try{Init();}catch(Exception e){Log(e.ToString());}}
        mod.AfterUpdate(game,time);
    }
    static bool drawn;
    public static void Frame(object game,object time){
        if(!drawn){drawn=true;Log("First draw");}
        mod.AfterDraw(game,time);Presentation.Finish();
    }
    public static void Player(object player){
        int index=Fields.Get<int>(player,"index");
        foreach(var key in new System.Collections.Generic.List<object>(armed.Keys))
            if(Fields.Get<int>(Fields.Get<object>(key,"player"),"index")==index)armed.Remove(key);
        ResetAir(player);mod.PlayerCreated(player);
    }

    public static int Roll(int role,int tier,int roll)
    {
        if(role==4)return -1;
        if(tier==1 && roll==2)return 24+role;
        return roll<2 ? role*6+tier*2+roll : -1;
    }
    public static int MaxHP(object player){int r=picks[Fields.Get<int>(player,"index")];return r==0?150:r==5?85:r==8||r==10?95:r==12?90:100;}
    public static object Pick(object gun,object player){
        if(MaxHP(player)==150){
            var ammo=Fields.Get<object>(gun,"ammo");
            Fields.Set(ammo,"damage",(short)7);
            Fields.Set(gun,"ammo",ammo);
        }
        return Equip(gun,picks[Fields.Get<int>(player,"index")]);
    }
    public static void ScoreGear(int slot,object center){mod.DrawGear(picks[slot],center,2);}
    static readonly int[] pulse=new int[8];
    static readonly int[] cooldown=new int[8];
    public static void Advance(object player){
        int i=Fields.Get<int>(player,"index");
        if(pulse[i]>0)pulse[i]--;
        if(arc[i]>0)arc[i]--;
        if(stun[i]>0){Freeze(player,i);stun[i]--;}
        if(cooldown[i]>0 && --cooldown[i]==0)pulse[i]=36;
    }
    static readonly bool[] used=new bool[8];
    public static void ResetAir(object player){int i=Fields.Get<int>(player,"index");used[i]=false;cooldown[i]=pulse[i]=arc[i]=stun[i]=0;locks[i]=null;RestoreMotion(player,i);ResetMiner(i);}
    public static bool Jump(object player,bool ground,object input,int button,object body)
    {
        int slot=Fields.Get<int>(player,"index");
        if(Display.Expanded && picks[slot]==8 && Climb(player,ground,input,button))return false;
        if(ground){used[slot]=false;if(picks[slot]==1)Fields.Set(player,"player_jump_impulse",120f);return true;}
        if(picks[slot]!=1 || used[slot] || cooldown[slot]>0)return false;
        var method=input.GetType().GetMethod("IsNewButtonPress",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        Func<int,bool> pressed=key=>(bool)method.Invoke(input,new[]{Enum.ToObject(method.GetParameters()[0].ParameterType,key)});
        if(!pressed(button) && !(button==4096 && pressed(8388608)))return false;
        var velocity=body.GetType().GetProperty("LinearVelocity");
        object v=velocity.GetValue(body,null);
        // Apply 30% more than the v6 air jump, preserving horizontal movement.
        Fields.Set(v,"Y",-18.2f);
        velocity.SetValue(body,v,null);
        Fields.Set(player,"player_jump_impulse",0f);
        cooldown[slot]=300;used[slot]=true;
        return true;
    }
    public static void Gear(object player,object center)
    {
        int i=Fields.Get<int>(player,"index");
        mod.DrawGear(picks[i],center,1,Fields.Get<int>(player,"_hp"),MaxHP(player),pulse[i]);
        if(stun[i]>0 || arc[i]>0)mod.Effects(center,i);
        if(Display.Expanded && mod.art!=null)Indicators(mod.art,player,i,center);
        if(picks[i]==2){
            var w=Read(player,"weapon");
            if(w!=null && (Pierces(w)||Name(w)=="Tunnel Borer"))mod.Sight(center,Fields.Get<float>(w,"angle"));
        }
    }
    public static bool Pierces(object weapon){
        return Convert.ToInt32(Fields.Get<object>(Fields.Get<object>(weapon,"ammo_data"),"special"))==3;
    }
}
