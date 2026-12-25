using System;
using System.IO;
using System.Reflection;

static class Fields
{
    static FieldInfo Find(object obj,string name)
    {
        for(Type t=obj.GetType();t!=null;t=t.BaseType){
            var field=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
            if(field!=null)return field;
        }
        throw new MissingFieldException(obj.GetType().FullName,name);
    }
    public static T Get<T>(object obj,string name){return (T)Find(obj,name).GetValue(obj);}
    public static void Set(object obj,string name,object value){Find(obj,name).SetValue(obj,value);}
}
public static class Host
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
        Log("Legacy 4 game constructor "+game.GetType().FullName);
        AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){Log("Unhandled "+e.ExceptionObject);};
        mod.Start(game);
        picks=(int[])AppDomain.CurrentDomain.GetData("MW.Classes");
        data=game.GetType().Assembly.GetType("FarseerPhysics.WeaponData",true);
    }
    static void Init()
    {
            guns = new object[] {
                Gun("BoomStick", "Quarry Breaker", 10, 12, 26, 16, 51),
                Gun("Assault", "Rivet Driver", 4, 5, 19, 25, 73),
                Gun("Mini", "Iron Rain", 4, 9, 11, 45, 74),
                Gun("SuperShot", "Fault Line", 20, 6, 37, 12, 56),
                Gun("Mega", "Stampede", 6, 12, 8, 68, 80),
                Gun("Rocket4", "Caldera", 3, 7, 71, 5, 43),
                Gun("GlockParty", "Quickstep", 2, 6, 11, 36, 78),
                Gun("BoomStick", "Switchback", 5, 14, 15, 22, 53),
                Gun("Spread", "Dust Devil", 6, 17, 14, 36, 66),
                Gun("Ghost", "Slipstream", 1, 2, 10, 28, 78),
                Gun("Rampage", "Crosswind", 8, 23, 10, 50, 72),
                Gun("Ricochet", "Pinball", 8, 13, 29, 19, 48),
                Gun("Flintlock", "Plumb Line", 1, 0, 13, 35, 87),
                Gun("Assault", "Twin Sight", 2, 1, 12, 26, 91),
                Gun("Photon", "Needlepoint", 1, 0, 9, 37, 118),
                Gun("Mirrow", "Split Lens", 2, 2, 20, 22, 75),
                Gun("Gauss", "Longshot", 1, 0, 53, 5, 123),
                Gun("Spectre", "Night Watch", 1, 0, 51, 8, 36),
                Gun("Face", "Votive", 1, 3, 14, 17, 76),
                Gun("GlockParty", "Chorus", 3, 10, 17, 29, 69),
                Gun("Photon", "Sunbeam", 2, 3, 18, 24, 104),
                Gun("Mirrow", "Chapel Bell", 3, 9, 27, 17, 64),
                Gun("Ricochet", "Cathedral", 14, 14, 49, 14, 45),
                Gun("Rampage", "Jubilee", 11, 27, 15, 48, 64),
                Explosive("TNT","Seam Splitter",3,26,42,35,9,6,66,1),
                Explosive("Shuriken","Throwing Knives",6,65,14,32,3,4,56,5),
                Explosive("Bomb","Sticky Bomb",1,29,0,155,7,18,30000,5),
                Explosive("Bomb","Holy Hand Grenade",2,26,45,68,6,14,72,2),
            };
        AppDomain.CurrentDomain.SetData("MW.Armory",true);
        Log("28 weapons ready");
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
        return gun;
    }
    public static object Drop(object stock,object player,int tier)
    {
        if(guns==null || tier<0 || tier>2)return stock;
        int slot=Fields.Get<int>(player,"index");
        int id=Roll(picks[slot],tier,rng.Next(tier==1?12:8));
        if(id<0)return stock;
        var gun=guns[id];
        Log("P"+(slot+1)+" picked up "+Fields.Get<string>(gun,"name"));
        return gun;
    }
    static bool tried;
    public static void Tick(object game,object time)
    {
        if(!tried){tried=true;
            Log("First update");
            try{Display.Apply(game);}catch(Exception e){Log("Display failure "+e);}
            try{Init();}catch(Exception e){Log(e.ToString());}}
        mod.AfterUpdate(game,time);
    }
    static bool drawn;
    public static void Frame(object game,object time){
        if(!drawn){drawn=true;Log("First draw");}
        mod.AfterDraw(game,time);
    }
    public static void Player(object player){
        int index=Fields.Get<int>(player,"index");
        foreach(var key in new System.Collections.Generic.List<object>(armed.Keys))
            if(Fields.Get<int>(Fields.Get<object>(key,"player"),"index")==index)armed.Remove(key);
        mod.PlayerCreated(player);
    }

    public static int Roll(int role,int tier,int roll)
    {
        if(tier==1 && roll==2)return 24+role;
        return roll<2 ? role*6+tier*2+roll : -1;
    }
    static readonly bool[] used=new bool[8];
    public static void ResetAir(object player){used[Fields.Get<int>(player,"index")]=false;}
    public static bool Jump(object player,bool ground,object input,int button,object body)
    {
        int slot=Fields.Get<int>(player,"index");
        if(ground){used[slot]=false;return true;}
        if(picks[slot]!=1 || used[slot])return false;
        var method=input.GetType().GetMethod("IsNewButtonPress",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        Func<int,bool> pressed=key=>(bool)method.Invoke(input,new[]{Enum.ToObject(method.GetParameters()[0].ParameterType,key)});
        if(!pressed(button) && !(button==4096 && pressed(8388608)))return false;
        var velocity=body.GetType().GetProperty("LinearVelocity");
        object v=velocity.GetValue(body,null);
        Fields.Set(v,"Y",0f);
        velocity.SetValue(body,v,null);
        used[slot]=true;
        return true;
    }
    public static void Gear(object player,object center)
    {
        mod.DrawGear(picks[Fields.Get<int>(player,"index")],center);
    }
}
