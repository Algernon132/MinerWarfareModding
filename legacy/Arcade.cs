using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

public static partial class Host {
    const BindingFlags All=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
    static Type globals;
    static object Global(string key){return globals.GetField(key,All).GetValue(null);}
    static object Read(object obj,string key){return obj.GetType().GetProperty(key,All).GetValue(obj,null);}
    static void Write(object obj,string key,object v){obj.GetType().GetProperty(key,All).SetValue(obj,v,null);}
    static string Name(object weapon){return Fields.Get<string>(Fields.Get<object>(weapon,"data"),"name");}
    static object Round(string name,int count,int gap,int cap,int speed,short damage,short life,int kind,short radius=0,int spread=0){
        var d=Gun(radius>0?"Rockets":"Photon",name,count,spread,gap,cap,speed);
        var a=Fields.Get<object>(d,"ammo");
        Fields.Set(a,"damage",damage);Fields.Set(a,"life",life);
        Fields.Set(a,"explosionRange",radius);
        Fields.Set(a,"special",Enum.ToObject(Fields.Get<object>(a,"special").GetType(),kind));
        Fields.Set(d,"ammo",a);return d;
    }
    static readonly List<object>[] stockBelt={new List<object>(),new List<object>(),new List<object>()};
    static readonly List<object>[] stockHand={new List<object>(),new List<object>(),new List<object>()};
    static void Expand(){
        globals=data.Assembly.GetType("FarseerPhysics.Globals");
        var list=new List<object>(guns);
        list.AddRange(new object[]{
            Round("Pop Rivet",1,19,19,54,23,50,0,2),
            Round("Scrap Fan",4,24,11,48,14,14,1,0,16),
            Round("Forklift",3,38,8,44,30,45,0,3),
            Round("Short Fuse",1,13,16,47,31,12,0,4),
            Round("Wrecking Crew",5,56,6,43,36,50,0,4,21),
            Round("Sinkhole",1,64,5,66,87,72,1,7),
            Explosive("Bomb","Tin Comet",4,42,26,55,4,10,31,0),
            Explosive("Bomb","Boiler Mine",2,19,35,124,8,18,110,5),
            Round("Mirror Tax",2,16,23,55,22,42,0),
            Round("U Turn",1,23,14,39,13,64,3),
            Round("Sidewinder",1,10,26,48,17,41,0),
            Round("Clockwork",4,27,10,45,14,58,3),
            Round("Wrong Gravity",3,28,14,39,22,60,0,0,14),
            Round("Skip Beat",2,24,13,39,23,58,4,0,16),
            Round("Prism Waltz",8,46,9,52,14,64,3),
            Round("Event Horizon",1,46,8,20,61,49,0,5),
            Round("Paper Storm",6,22,8,39,12,43,3,0,32),
            Explosive("Bomb","Black Hole",3,28,32,22,4,1,55,0),
            Explosive("Bomb","Jackpot",3,27,32,48,5,1,42,0),
            Explosive("Bomb","Time Out",2,30,40,12,4,2,52,0),
            Gun("Bomb","Taser",0,0,28,4,0),
            Gun("Flintlock","Spear",0,0,28,16,0),
            Gun("Flintlock","Epee",0,0,9,32,0)
        });
        if(Display.Expanded)AddShift(list);
        guns=list.ToArray();
        for(int i=0;i<guns.Length;i++){
            var d=guns[i];
            if(i>=28 && i<=35)Boost(d);
            bool belt=(i>=24 && i<=27)||i==34||i==35||(i>=45 && i<=48)||IsBelt(i);
            Fields.Set(d,"type",belt?2:1);
            Fields.Set(d,"texFileName",i==27?"HolyBelt":"Kit"+i);
            Fields.Set(d,"frame_count",4);
            Fields.Set(d,"frame_duration",i==49?4:2);
            if(belt && i<51 && i!=25 && i!=27 && i!=48){
                var a=Fields.Get<object>(d,"ammo");
                Fields.Set(a,"texFileName","Orb"+i);Fields.Set(a,"frame_duration",(short)8);
                Fields.Set(d,"ammo",a);
            }
        }
        for(int t=0;t<3;t++){
            var extra=t==0?new[]{48,50}:t==1?new[]{48,49}:new int[0];
            foreach(string suffix in new[]{"","_demo"}){
                var f=data.GetField("level"+(t+1)+"Wps"+suffix,All);
                if(f==null)continue;
                var old=(Array)f.GetValue(null);if(old==null)continue;
                var next=Array.CreateInstance(data,old.Length+extra.Length);old.CopyTo(next,0);
                for(int j=0;j<extra.Length;j++)next.SetValue(guns[extra[j]],old.Length+j);
                if(extra.Length>0)f.SetValue(null,next);
                if(suffix=="")foreach(object d in next)(Fields.Get<int>(d,"type")==2?stockBelt[t]:stockHand[t]).Add(d);
            }
        }
        AppDomain.CurrentDomain.SetData("MW.Armory",true);
    }
    public static double BeltChance(int tier){
        int n=stockBelt[tier].Count;
        return 1.5*(.75*n/Math.Max(1,n+stockHand[tier].Count)+(tier==1?1.0/12:0));
    }
    static int Choose(int role,int tier){
        if(Display.Expanded && role>=7)return ShiftPick(role,tier,rng.Next(tier==1?12:8));
        if(role==6)return rng.Next(4)==3?45+tier:36+tier*3+rng.Next(3);
        if(role==5){
            bool belt=rng.NextDouble()<BeltChance(tier);
            if(rng.Next(4)==0)return belt?34+rng.Next(2):28+tier*2+rng.Next(2);
            return belt?-2:-3;
        }
        return Roll(role,tier,rng.Next(tier==1?12:8));
    }
    public static int Blast(int damage,object victim){
        return picks[Fields.Get<int>(victim,"index")]==5?Math.Max(1,(int)Math.Round(damage*.8)):damage;
    }
    public static readonly int[] stun=new int[8],arc=new int[8];
    public static readonly float[] arcX=new float[8],arcY=new float[8];
    static readonly object[] locks=new object[8];
    static object Body(object p){return Read(p,"body");}
    static float X(object v){return Fields.Get<float>(v,"X");}
    static float Y(object v){return Fields.Get<float>(v,"Y");}
    static object Position(object p){return Read(Body(p),"Position");}
    static void Push(object p,float x,float y){
        var b=Body(p);var v=Read(b,"LinearVelocity");Fields.Set(v,"X",x);Fields.Set(v,"Y",y);Write(b,"LinearVelocity",v);
    }
    static void Freeze(object p,int i){
        if(locks[i]!=null)Write(Body(p),"Position",locks[i]);Push(p,0,0);
    }
    static void Zap(object p,int ticks){
        int i=Fields.Get<int>(p,"index");locks[i]=Position(p);stun[i]=Math.Max(stun[i],ticks);Freeze(p,i);
    }
    public static bool Frozen(object p){
        int i=Fields.Get<int>(p,"index");
        if(stun[i]<=0 || Fields.Get<int>(p,"_hp")<=0)return false;
        Freeze(p,i);return true;
    }
    static float Clear(object pos,float dx,float dy,float reach){
        var grid=(bool[,])Global("grid");
        for(float d=.45f;d<reach;d+=.15f){
            int x=(int)Math.Floor(X(pos)+dx*d)+1,y=(int)Math.Floor(Y(pos)+dy*d)+1;
            if(x<0 || y<0 || x>=grid.GetLength(0)||y>=grid.GetLength(1)||grid[x,y])return d;
        }
        return reach;
    }
    public static void Attack(object w){
        if(Display.Expanded && ShiftAttack(w))return;
        string n=Name(w);bool taser=n=="Taser",spear=n=="Spear";
        if(!taser && !spear && n!="Epee")return;
        var p=Fields.Get<object>(w,"player");var pos=Position(p);
        float a=Fields.Get<float>(w,"angle"),dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
        float reach=Clear(pos,dx,dy,taser?6f:spear?3.4f:2.6f);
        if(spear)Push(p,dx*23,dy*23);
        object hit=null;
        foreach(var q in (object[])Global("players")){
            if(q==null||q==p||Fields.Get<int>(q,"_hp")<=0||Fields.Get<int>(q,"spawn_timer")>0)continue;
            var v=Position(q);float x=X(v)-X(pos),y=Y(v)-Y(pos),along=x*dx+y*dy;
            if(along>0 && along<=reach && Math.Abs(x*dy-y*dx)<1.03f){
                hit=q;reach=along;
            }
        }
        if(taser){
            int i=Fields.Get<int>(p,"index");arc[i]=7;arcX[i]=16*dx*reach;arcY[i]=16*dy*reach;
            if(hit!=null)Zap(hit,120);
        }else if(hit!=null){
            int hp=Fields.Get<int>(hit,"_hp")-Damage(spear?55:30,picks[Fields.Get<int>(p,"index")])-(Display.Expanded?Bonus(p,hit):0);
            Write(hit,"hp",Math.Max(0,hp));
            if(hp<=0)w.GetType().GetMethod("record_kill_bullet",All).Invoke(w,new object[]{Fields.Get<int>(hit,"index")});
        }
    }
    public static float BlastRadius(float radius,object w){string n=Name(w);return n=="Black Hole" || n=="Time Out"?radius*(float)Math.Sqrt(2):radius;}
    public static double EffectRadius(string n){return n=="Jackpot"?9:Math.Sqrt(162);}
    public static void OddBlast(object w,object e){
        string n=Name(w);
        if(n!="Black Hole" && n!="Jackpot" && n!="Time Out")return;
        var center=Read(e,"position");
        foreach(var q in (object[])Global("players")){
            if(q==null || Fields.Get<int>(q,"_hp")<=0 || Fields.Get<int>(q,"spawn_timer")>0)continue;
            var v=Position(q);float x=X(center)-X(v),y=Y(center)-Y(v);
            float r=(float)Math.Sqrt(x*x+y*y);
            if(r>EffectRadius(n))continue;
            if(n=="Time Out"){if(q!=Fields.Get<object>(w,"player"))Zap(q,84);}
            else if(n=="Jackpot"){if(q!=Fields.Get<object>(w,"player")){Zap(q,30);}}
            else if(r>.1)Push(q,26*x/r,26*y/r);
        }
    }
    public static void Bend(object w){
        var bullets=Fields.Get<IList>(w,"bullets");if(bullets.Count==0)return;
        if(Display.Expanded)StockCover(bullets,w);
        string n=Name(w);
        if(n!="U Turn" && n!="Sidewinder" && n!="Clockwork" && n!="Wrong Gravity" && n!="Prism Waltz" && n!="Event Horizon" && n!="Paper Storm")return;
        foreach(var b in bullets){
            int life=Fields.Get<int>(b,"life");var v=Fields.Get<object>(b,"speed");
            float x=X(v),y=Y(v),turn=0;
            switch(n){
                case "U Turn":if(life==32){x=-x;y=-y;}break;
                case "Wrong Gravity":y-=1.45f;break;
                case "Event Horizon":x*=1.044f;y*=1.044f;break;
                case "Clockwork":turn=.085f;break;
                case "Prism Waltz":turn=-.067f;break;
                case "Sidewinder":turn=.16f*(float)Math.Sin(life*.52);break;
                case "Paper Storm":turn=life%12<6?.13f:-.13f;break;
            }
            float cos=(float)Math.Cos(turn),sin=(float)Math.Sin(turn);
            Fields.Set(v,"X",x*cos-y*sin);Fields.Set(v,"Y",x*sin+y*cos);Fields.Set(b,"speed",v);
        }
    }
}
