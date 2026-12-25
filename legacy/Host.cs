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
        Log("Legacy 2 game constructor "+game.GetType().FullName);
        AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){Log("Unhandled "+e.ExceptionObject);};
        mod.Start(game);
        picks=(int[])AppDomain.CurrentDomain.GetData("MW.Classes");
        data=game.GetType().Assembly.GetType("FarseerPhysics.WeaponData",true);
    }
    static void Init()
    {
            guns = new object[] {
                Gun("Mini", "Iron Rain", 5, 8, 10, 48, 72),
                Gun("BoomStick", "Quarry Breaker", 15, 11, 38, 12, 54),
                Gun("GlockParty", "Quickstep", 2, 4, 7, 36, 82),
                Gun("Spread", "Dust Devil", 6, 16, 14, 24, 64),
                Gun("Gauss", "Longshot", 1, 0, 46, 6, 125),
                Gun("Assault", "Twin Sight", 2, 1, 19, 22, 105),
                Gun("Photon", "Sunbeam", 2, 2, 16, 24, 100),
                Gun("Mirrow", "Chapel Bell", 4, 8, 24, 18, 65)
            };
        AppDomain.CurrentDomain.SetData("MW.Armory",true);
        Log("Eight weapons ready");
    }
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
    public static object Drop(object stock,object player)
    {
        if(guns==null)return stock;
        int slot=Fields.Get<int>(player,"index");
        var gun=guns[2*picks[slot]+rng.Next(2)];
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
    public static void Player(object player){mod.PlayerCreated(player);}
}
