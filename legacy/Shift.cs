using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
public static partial class Host {
    // Keep the original slot numbers, with Random always last.
    public static int Cycle(int i,int d){
        int n=Display.Expanded?13:7;
        int k=((i==13?n:i)+d+n+1)%(n+1);
        return k==n?13:k;
    }
    public static int ShiftPick(int role,int tier,int roll){
        int start=51+7*(role-7);
        return tier==1&&roll==2?start+6:roll<2?start+2*tier+roll:-1;
    }
    static bool IsBelt(int id){return id>=108 || (id>=51&&id<93&&(id-51)%7==6);}
    static object Shared(object stock,int role,int t,int id){
        bool belt=id==-2 || (id==-1 && Fields.Get<int>(stock,"type")==2);
        var pool=belt?stockBelt[t]:stockHand[t];
        int n=belt?(t==2?1:2):5;
        int j=rng.Next(pool.Count+n);
        return Equip(j<pool.Count?(id==-1?stock:pool[j]):guns[(belt?108+t*2:93+t*5)+j-pool.Count],role);
    }
    static readonly Dictionary<string,int> ids=new Dictionary<string,int>();
    static void AddShift(List<object> list){
        Action<string,int,int> add=(name,cap,gap)=>{
            int id=list.Count;ids[name]=id;
            list.Add(Gun(IsBelt(id)?"Bomb":"Flintlock",name,0,0,gap,cap,0));
        };
        add("Pan Shot",14,26);
        add("Claim Stake",18,17);
        add("Sluice Gun",12,25);
        add("Gold Rush",10,27);
        add("Mother Lode",6,44);
        add("Stamp Mill",8,36);
        add("Lodestone",3,30);
        add("Pitons",24,13);
        add("Plumb Bob",12,24);
        add("Winch Rifle",10,29);
        add("Crossbrace",14,23);
        add("Freight Lift",6,39);
        add("Downshaft",8,33);
        add("Zip Spool",3,26);
        add("Gatekeeper",20,12);
        add("Baton",20,20);
        add("Portcullis",10,29);
        add("Rebuttal",12,20);
        add("Breach Ram",7,39);
        add("Honor Guard",9,33);
        add("Barricade",2,28);
        add("Sleet",24,14);
        add("Ice Chisel",18,19);
        add("Curling Stone",10,30);
        add("Cold Snap",12,22);
        add("Avalanche",6,42);
        add("Shatter",7,38);
        add("Ice Tray",3,26);
        add("Cutlass",24,16);
        add("Glove Pistol",16,19);
        add("Foil & Dagger",18,14);
        add("Heel Shot",12,21);
        add("Red Flourish",8,29);
        add("Last Word",6,32);
        add("Calling Card",3,26);
        add("Stinger",22,11);
        add("Wax Comb",12,24);
        add("Nectar Tap",14,17);
        add("Smoker",9,27);
        add("Queen's Orders",8,35);
        add("Honey Press",7,37);
        add("Pocket Hive",2,28);
        add("Nail Gun",24,9);
        add("Sawn-Off",10,42);
        add("Rock Hammer",18,33);
        add("Chalk Pistol",16,17);
        add("Bellows",14,20);
        add("Lever Action",14,39);
        add("Coach Gun",8,9);
        add("Rail Saw",12,27);
        add("Stapler",12,24);
        add("Echo Chamber",10,29);
        add("Elephant Gun",6,60);
        add("Tunnel Borer",7,44);
        add("Capacitor",9,24);
        add("Switchyard",8,18);
        add("Afterimage",7,36);
        add("Flare Stick",3,20);
        add("Pipe Bomb",4,26);
        add("Springboard",3,22);
        add("Scatter Charge",2,26);
        add("Recall Beacon",2,15);
    }
    class Miner {
        public int[] buffs=new int[3];
        public int rush,nextBee,ready,grip,wall,brace,block,parry,riposte,bees,mined,mark,markedBy=-1,slow,tag,combo=-1,comboEnd,focus=-1,focusEnd,streak,last,charge,nectar;
        public bool initialized,released;
        public float speed,acc,run,prevX,slide;
        public object charging,player;
        public bool Held(int j){return buffs[j]>clock;}
    }
    static Miner[] miners=Array.ConvertAll(new int[8],x=>new Miner());
    static void ResetMiner(int i){miners[i]=new Miner();}
    static void RestoreMotion(object p,int i){
        var s=miners[i];
        if(s.initialized&&s.player==p){
            Fields.Set(p,"player_acc_x",s.acc);Fields.Set(p,"max_speed_x",s.speed);
        }
    }
    static int Slot(object p){return Fields.Get<int>(p,"index");}
    static object Owner(object w){return Fields.Get<object>(w,"player");}
    static object[] Players(){return (object[])Global("players");}
    static bool Alive(object q){return q!=null && Fields.Get<int>(q,"_hp")>0 && Fields.Get<int>(q,"spawn_timer")<=0;}
    static int clock;
    static bool[,] grid;
    static short[,] life;
    static List<int> diamonds=new List<int>();
    static HashSet<object> rare=new HashSet<object>();
    static object digger;
    static float Len(float x,float y){return (float)Math.Sqrt(x*x+y*y);}
    static bool Solid(float x,float y){
        int a=(int)Math.Floor(x)+1,b=(int)Math.Floor(y)+1;
        return a<1||b<1||a>=grid.GetLength(0)-1||b>=grid.GetLength(1)-1||grid[a,b];
    }
    static bool Open(float x,float y){return !Solid(x-.43f,y-.45f)&&!Solid(x+.43f,y-.45f)&&!Solid(x-.43f,y+.45f)&&!Solid(x+.43f,y+.45f);}
    static object Vec(object v,float x,float y){Fields.Set(v,"X",x);Fields.Set(v,"Y",y);return v;}
    static void Move(object q,float x,float y){if(Open(x,y))Write(Body(q),"Position",Vec(Position(q),x,y));}
    public static void Seed(){
        if(!Display.Expanded)return;
        clock=0;coins.Clear();grenades.Clear();diamonds.Clear();chests.Clear();rare.Clear();items.Clear();shots.Clear();digger=null;
        for(int i=0;i<8;i++)ResetMiner(i);
        grid=(bool[,])Global("grid");life=(short[,])Global("life_grid");
        var types=(short[,])Global("type_grid");var tiles=new List<int>();
        for(int x=1;x<grid.GetLength(0)-1;x++)for(int y=1;y<grid.GetLength(1)-1;y++)
            if(grid[x,y] && types[x,y]>=0 && types[x,y]<32 && life[x,y]==30)tiles.Add(x*1000+y);
        int count=Math.Min(tiles.Count,rng.Next(1,11));
        for(int j=0;j<count;j++){
            int k=rng.Next(tiles.Count),v=tiles[k];tiles.RemoveAt(k);
            diamonds.Add(v);life[v/1000,v%1000]=90;
        }
        Log("Expanded map: "+count+" diamonds");
    }
    public static void Digger(object w){if(Display.Expanded)digger=w;}
    public static void EndDig(){digger=null;}
    static void Hatch(Miner s){s.bees=Math.Min(3,s.bees+1);}
    public static bool Mined(int x,int y){
        if(!Display.Expanded)return false;
        if(digger!=null && Fields.Get<int>(Fields.Get<object>(digger,"data"),"type")==0){
            int i=Slot(Owner(digger));var s=miners[i];
            if(picks[i]==12 && ++s.mined%4==0)Hatch(s);
        }
        if(!diamonds.Remove(x*1000+y))return false;
        var coins=(IList)Global("coins_to_add");var speeds=(IList)Global("coins_to_add_speeds");
        Type v=coins.GetType().GetGenericArguments()[0];
        for(int j=0;j<10;j++){
            coins.Add(Activator.CreateInstance(v,x-.5f,y-.5f));
            speeds.Add(Activator.CreateInstance(v,(j-4.5f)*.6f,-3f));
        }
        globals.GetField("coins_added",All).SetValue(null,(int)Global("coins_added")+10);
        return true;
    }
    public static void Rich(object p){
        if(!Display.Expanded || picks[Slot(p)]!=7)return;
        var s=miners[Slot(p)];if(clock>=s.ready){s.rush=clock+90;s.ready=clock+240;}
    }
    public static void Chest(object e){
        if(!Display.Expanded || Fields.Get<int[]>(e,"props")[0]==3)return;
        chests.Add(e);if(rng.Next(25)==0)rare.Add(e);
    }
    static HashSet<object> chests=new HashSet<object>();
    public static string Reward(object e,object player){
        if(!Display.Expanded)return null;
        chests.Remove(e);if(!rare.Remove(e))return null;
        int k=rng.Next(3);var s=miners[Slot(player)];
        for(int j=0;j<3 && s.Held(k);j++)k=(k+1)%3;
        s.buffs[k]=clock+720;
        return new[]{"HASTE","ARMOR","REGEN"}[k]+" 12S";
    }
    public static int Armor(object q,int hp){
        if(!Display.Expanded || hp<=-1000)return hp;
        int old=Fields.Get<int>(q,"_hp");
        return hp<old && miners[Slot(q)].Held(1)?hp+(old-hp)/3:hp;
    }
    static float Aim(object q){var w=Read(q,"weapon");return w==null?0:Fields.Get<float>(w,"angle");}
    static int Defend(int damage,object victim,float dx,float dy,object w){
        int j=Slot(victim);var s=miners[j];
        if((picks[j]!=9 || s.brace<27)&&(picks[j]!=11||s.parry<=clock))return damage;
        float a=Aim(victim);
        if(dx*Math.Cos(a)+dy*Math.Sin(a)<.707*Len(dx,dy))return damage;
        if(picks[j]==9){s.block=clock+60;return (damage+1)/2;}
        s.parry=0;s.riposte=clock+120;
        Fire(w,victim,0,damage,a,0,1);return 0;
    }
    public static int Guard(int damage,object w,int j){
        if(!Display.Expanded)return damage;
        if(Fields.Get<int>(Fields.Get<object>(w,"data"),"type")==0)return damage+Bonus(Owner(w),Players()[j]);
        if(Fields.Get<int>(Fields.Get<object>(w,"data"),"type")!=1)return damage;
        var v=Position(Owner(w));var q=Players()[j];var u=Position(q);
        return Defend(damage,q,X(v)-X(u),Y(v)-Y(u),w);
    }
    static bool Climb(object q,bool ground,object input,int button){
        if(grid==null)return false;
        var s=miners[Slot(q)];if(ground){s.grip=s.wall=0;return false;}
        var pos=Position(q);float x=X(pos),y=Y(pos);
        var sticks=Read(Read(input,"GamePadState"),"ThumbSticks");
        float axis=button==8192?Y(Read(sticks,"Right")):button==4?-Y(Read(sticks,"Left")):X(Read(sticks,"Left"));
        int side=Math.Abs(axis)>.22f?Math.Sign(axis):0;
        if(side==0||s.grip>=120||!Solid(x+.73f*side,y)){s.wall=0;return false;}
        s.wall=side;s.grip++;
        var m=input.GetType().GetMethod("IsNewButtonPress",All);
        Func<int,bool> down=key=>(bool)m.Invoke(input,new[]{Enum.ToObject(m.GetParameters()[0].ParameterType,key)});
        if(down(button)||(button==4096&&down(8388608))){
            Push(q,-16*side,-25);s.wall=0;s.grip=120;
        }else Push(q,0,0);
        return true;
    }
    class Thing {
        public object w,p,target;
        public int[] hits=new int[8];
        public int id,age,hp,delay,ttl,drill;
        public float x,y,vx,vy,travel,span;
        public bool turned;
    }
    static List<Thing> items=new List<Thing>(),shots=new List<Thing>();
    static Thing Put(int id,object p,float x,float y,int ttl,float span=0){
        var z=new Thing{id=id,p=p,x=x,y=y,ttl=ttl,span=span,hp=id==71?60:1};
        items.Add(z);return z;
    }
    static Thing Fire(object w,object p,int id,int hp,float a,float side=0,float speed=.72f){
        var u=Position(p);float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
        var b=new Thing{w=w,p=p,id=id,hp=hp,x=X(u)-side*dy,y=Y(u)+side*dx,vx=dx*speed,vy=dy*speed,ttl=65};
        shots.Add(b);return b;
    }
    static int Id(object w){int id;return ids.TryGetValue(Name(w)??"",out id)?id:-1;}
    static bool ExtraTrigger(object w){
        int id=Id(w);if(id<0)return false;
        var p=Owner(w);var s=miners[Slot(p)];
        float a=Fields.Get<float>(w,"angle");
        if(id==106){
            foreach(var b in shots)if(b.w==w && !b.turned){
                if(!s.released){return true;}
                float sign=b.vx*Math.Sin(a)-b.vy*Math.Cos(a)>0?1:-1;
                float v=b.vx;b.vx=-sign*b.vy;b.vy=sign*v;b.turned=true;s.released=false;return true;
            }
        }
        if(id==112){
            foreach(var z in items)if(z.w==w && z.id==112 && z.ttl>0){
                Move(p,z.x,z.y);z.ttl=0;Spend(w);return true;
            }
        }
        if(id==106 && shots.Exists(b=>b.w==w))return true;
        if(id!=84 && id!=105)return false;
        if(Fields.Get<int>(w,"curr_rec_time")>0)return true;
        if(Fields.Get<int>(w,"shootsInClip")<=0)return false;
        if(s.charging!=w){s.charging=w;s.charge=clock;}
        if(clock-s.charge>=(id==84?30:54))Release(w);
        return true;
    }
    static void Spend(object w){Fields.Set(w,"shootsInClip",Math.Max(0,Fields.Get<int>(w,"shootsInClip")-1));}
    public static void Release(object w){
        if(!Display.Expanded)return;
        var p=Owner(w);if(p==null)return;var s=miners[Slot(p)];
        if(Id(w)==106)s.released=true;
        if(s.charging!=w)return;
        s.charging=null;
        if(!Alive(p)||Fields.Get<int>(w,"shootsInClip")<=0)return;
        int ticks=clock-s.charge,id=Id(w);
        Fire(w,p,id,id==84?(ticks>=30?52:25):21+Math.Min(54,ticks)*37/54,Fields.Get<float>(w,"angle"));
        Spend(w);Fields.Set(w,"curr_rec_time",id==84?32:24);
    }
    static bool ShiftAttack(object w){
        int id=Id(w);var p=Owner(w);int i=Slot(p);var s=miners[i];
        if(id<0){
            if(picks[i]==11 && Fields.Get<int>(Fields.Get<object>(w,"data"),"type")==0 && s.ready<=clock){
                s.parry=clock+7;s.ready=clock+180;
            }
            return false;
        }
        var pos=Position(p);float x=X(pos),y=Y(pos),a=Fields.Get<float>(w,"angle"),dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
        int count=1,damage=0;float spread=0;
        switch(id){
        case 51:count=5;spread=.46f;damage=5;break;
        case 52:damage=19;break;
        case 53:damage=24;MoveGold(x+3*dx,y+3*dy,3,dx*10,dy*10);break;
        case 54:if(s.rush>clock){Fire(w,p,id,17,a,-.32f);Fire(w,p,id,17,a,.32f);return true;}damage=26;break;
        case 55:damage=46;break;
        case 56:for(int j=0;j<3;j++)Fire(w,p,id,15,dx<0?3.14159f:0,0,.36f).delay=6*j;return true;
        case 57:case 78:case 92:case 108:case 109:case 111:
            Fire(w,p,id,0,a,0,.39f).ttl=id==109?90:36;return true;
        case 58:damage=14;break;
        case 59:Fire(w,p,id,20,1.570796f);return true;
        case 60:damage=25;break;
        case 61:for(int j=-1;j<=1;j+=2)Fire(w,p,id,16,a-j*.16f,j*.65f);return true;
        case 62:damage=42;break;
        case 63:damage=34;if(s.wall!=0)Fire(w,p,id,16,a,.3f);break;
        case 64:float l=Clear(pos,-1,0,10),r=Clear(pos,1,0,10);
            if(l+r<=10.3f)Put(id,p,x-l,y+.65f,300,l+r);break;
        case 65:damage=16;if(s.brace<27)a+=(float)(rng.NextDouble()-.5)*.18f;break;
        case 66:case 73:case 79:case 81:case 83:case 89:case 95:case 97:
            Swing(w,p,id,x,y,dx,dy);return true;
        case 67:for(int j=-1;j<=1;j++)Fire(w,p,id,12,a,j*.62f);return true;
        case 68:damage=s.block>clock?35:22;s.block=0;break;
        case 69:damage=45;break;
        case 70:for(int j=0;j<(s.brace>=27?3:2);j++)Fire(w,p,id,j==2?12:21,a).delay=j*4;return true;
        case 71:Put(id,p,x+dx,y+.2f,240);return true;
        case 72:count=2;damage=8;spread=.1f;break;
        case 74:case 76:Fire(w,p,id,id==74?27:28,dx<0?3.14159f:0,0,.4f);return true;
        case 75:damage=26;break;
        case 77:damage=32;break;
        case 80:damage=18;break;
        case 82:damage=27;Push(p,-dx*14,-dy*14);break;
        case 85:damage=1;break;
        case 86:damage=15;break;
        case 87:count=6;damage=4;spread=.85f;break;
        case 88:damage=21;break;
        case 90:damage=30;break;
        case 91:damage=38;break;
        case 93:s.streak=clock-s.last<=11?s.streak+1:1;s.last=clock;damage=10;a+=(float)(rng.NextDouble()-.5)*(s.streak>5?.32f:.16f);break;
        case 94:count=7;damage=5;spread=1;break;
        case 96:damage=17;break;
        case 98:damage=32;break;
        case 99:count=6;damage=6;spread=.56f;
            var d=Fields.Get<object>(w,"data");Fields.Set(d,"rec_time",Fields.Get<int>(w,"shootsInClip")%2==1?66:9);Fields.Set(w,"data",d);break;
        case 100:Fire(w,p,id,32,dx<0?3.14159f:0,0,.46f);return true;
        case 101:damage=23;break;
        case 102:damage=24;break;
        case 103:damage=60;Push(p,-dx*16,-dy*16);break;
        case 104:damage=53;break;
        case 106:s.released=false;Fire(w,p,id,38,a,0,.34f);return true;
        case 107:damage=29;Fire(w,p,id,24,a).delay=36;break;
        case 110:Put(id,p,x,y+.52f,360);return true;
        case 112:Put(id,p,x,y,240).w=w;Fields.Set(w,"shootsInClip",Fields.Get<int>(w,"shootsInClip")+1);return true;
        }
        for(int j=0;j<count && damage>0;j++)Fire(w,p,id,damage,a+(count==1?0:spread*(j/(float)(count-1)-.5f)));
        return true;
    }
    static void Hurt(object q,int damage,object p,object w){
        if(!Alive(q)||damage<=0)return;
        int hp=Math.Max(0,Fields.Get<int>(q,"_hp")-Damage(damage,picks[Slot(p)]));
        Write(q,"hp",hp);
        if(Fields.Get<int>(q,"_hp")<=0){
            if(w==null || Owner(w)!=p)w=Fields.Get<object[]>(p,"weapons")[0];
            if(w!=null)w.GetType().GetMethod("record_kill_bullet",All).Invoke(w,new object[]{Slot(q)});
        }
    }
    static bool Visible(float x,float y,object q,float range){
        var v=Position(q);float a=x-X(v),b=y-Y(v),d=Len(a,b);
        return d<=range && (d<.1f||Clear(v,a/d,b/d,d)>=d);
    }
    static void Dig(float x,float y,int power){
        int i=(int)Math.Floor(x)+1,j=(int)Math.Floor(y)+1;
        if(i>0&&j>0&&i<grid.GetLength(0)-1&&j<grid.GetLength(1)-1&&grid[i,j])
            globals.GetMethod("damage_grid",All).Invoke(null,new object[]{i,j,(short)power,true});
    }
    static bool Ice(float x,float y){
        foreach(var z in items)if(z.id==72&&z.ttl>0&&Math.Abs(x-z.x)<=z.span/2 && Math.Abs(y+.6f-z.y)<.9f)return true;
        return false;
    }
    static void Floor(int id,object p,float x,float y,int ticks,float width){
        for(int j=0;j<15;j++,y+=.25f)if(Solid(x,y)){Put(id,p,x,(float)Math.Floor(y),ticks,width);return;}
    }
    static void Swing(object w,object p,int id,float x,float y,float dx,float dy){
        var s=miners[Slot(p)];bool cone=id==89||id==97;
        float reach=cone?id==89?4:3:id==83&&s.riposte>clock?3:2;
        float range=Clear(Position(p),dx,dy,reach);
        var slash=Put(79,p,x,y,8,range);slash.vx=dx;slash.vy=dy;
        if(id==95)Dig(x+dx*(range+.05f),y+dy*(range+.05f),68);
        if(id==73 && dy>.3f && Ice(x,y)){Fire(w,p,id,12,dx<0?3.14159f:0).ttl=6;return;}
        if(id==97)foreach(var e in grenades)if(Visible(x,y,e,3)){
            var u=Position(e);if((X(u)-x)*dx+(Y(u)-y)*dy>0)Push(e,dx*24,dy*24);
        }
        if(id==89)foreach(var z in items)if(z.id==86&&z.p==p){z.ttl=0;Hatch(s);}
        if(id==97)foreach(var b in shots)if(b.id==109 && Len(b.x-x,b.y-y)<3 && (b.x-x)*dx+(b.y-y)*dy>0){b.vx=.42f*dx;b.vy=.42f*dy;}
        foreach(var q in Players())if(q!=p && Alive(q) && Visible(x,y,q,reach+.35f)){
            var v=Position(q);float u=X(v)-x,h=Y(v)-y;
            if(id!=83 && u*dx+h*dy<(id==81?.78f:.35f)*Len(u,h))continue;
            int hit=id==66?25:id==73?22:id==79?23:id==81?(s.combo==Slot(q)&&s.comboEnd>clock?36:20):id==83?42:id==89?26:id==95?28:12;
            if(!cone)hit+=Bonus(p,q);
            if(id==81){s.combo=Slot(q);s.comboEnd=clock+36;}
            if(id==66||cone)Push(q,dx*(id==97?18:10),dy*12);
            Hurt(q,hit,p,w);
        }
    }
    static int Bonus(object p,object q){
        var s=miners[Slot(p)];var t=miners[Slot(q)];int n=0;
        if(s.riposte>clock){s.riposte=0;n+=15;}
        if(t.mark>clock && t.markedBy==Slot(p)){t.mark=0;n+=15;}
        return n;
    }
    static readonly HashSet<object> coins=new HashSet<object>(),grenades=new HashSet<object>();
    public static void Coin(object e){if(Display.Expanded)coins.Add(e);}
    public static void Grenade(object e){if(Display.Expanded)grenades.Add(e);}
    static void MoveGold(float x,float y,float radius,float dx,float dy){
        foreach(var c in coins){
            var v=Position(c);float u=x-X(v),h=y-Y(v);
            if(Len(u,h)<=radius && Visible(x,y,c,radius))Push(c,dx==0&&dy==0?u*4:dx,dx==0&&dy==0?h*4:dy);
        }
    }
    static void Ripple(Thing b){
        float x=b.x,y=b.y;object p=b.p;
        switch(b.id){
        case 52:Put(52,p,x,y,120);break;
        case 55:for(int k=0;k<6;k++)From(b,9,(float)Math.Atan2(-b.vy,-b.vx)+(k-2.5f)*.48f);break;
        case 57:Put(57,p,x,y,120);break;
        case 58:Put(58,p,x-.55f,y,120,1.1f);break;
        case 72:case 75:case 78:Floor(72,p,x,y,b.id==78?240:180,b.id==72?1:b.id==75?3:6);break;
        case 77:
            bool ice=false;
            foreach(var z in items)if(z.id==72 && z.ttl>0 && Len(z.x-x,z.y-y)<3){z.ttl=0;ice=true;}
            if(ice)foreach(var q in Players())if(q!=p&&Alive(q)&&Visible(x,y,q,3)){
                var u=Position(q);Put(77,p,X(u),Y(u),12);Hurt(q,18,p,b.w);
            }
            break;
        case 91:Floor(91,p,x,y,180,2);break;
        case 92:Put(92,p,x,y,360);break;
        case 102:From(b,31,(float)Math.Atan2(-b.vy,-b.vx)).delay=39;break;
        case 108:Put(108,p,x,y,240);break;
        case 109:
            Put(109,p,x,y,12);
            foreach(var q in Players())if(Alive(q)){
                var u=Position(q);int dmg=(int)Math.Ceiling(34*(1-Len(x-X(u),y-Y(u))/3));
                if(dmg>0)Hurt(q,Blast(dmg,q),p,b.w);
            }
            for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++)Dig(x+j,y+k,14);
            break;
        case 111:
            for(int k=-2;k<=2;k++)From(b,13,(float)Math.Atan2(-b.vy,-b.vx)+k*.64f).target=b;
            break;
        }
    }
    static Thing From(Thing b,int damage,float a){
        var z=Fire(b.w,b.p,0,damage,a);z.x=b.x;z.y=b.y;z.ttl=20;return z;
    }
    static void Impact(Thing b,object q){
        object p=b.p;int i=Slot(p),j=Slot(q);var s=miners[i];var t=miners[j];int hit=b.hp;
        if(b.target is Thing){
            var parent=(Thing)b.target;
            if(parent.hits[j]>=3)return;
            parent.hits[j]++;
        }
        hit=Defend(hit,q,-b.vx,-b.vy,b.w);if(hit<=0)return;
        switch(b.id){
        case 59:hit+=Math.Min(15,(int)b.travel*3);break;
        case 60:Push(q,-b.vx*21,-b.vy*21);break;
        case 62:Push(q,0,-24);break;
        case 69:Push(q,b.vx*31,b.vy*31);break;
        case 76:hit+=Math.Min(24,(int)b.travel*4);break;
        case 80:if(b.travel<=3)s.ready-=60;break;
        case 85:t.mark=clock+240;t.markedBy=i;return;
        case 86:s.focus=j;s.focusEnd=clock+120;break;
        case 88:if(++s.nectar%2==0)Hatch(s);break;
        case 90:
            if(Visible(X(Position(p)),Y(Position(p)),q,4)){hit+=8*s.bees;s.bees=0;}break;
        case 96:t.tag=clock+120;break;
        case 101:
            for(int d=0;d<16;d++){
                float x=b.x+2*(float)Math.Cos(d*.393),y=b.y+2*(float)Math.Sin(d*.393);
                if(!Solid(x,y))continue;
                foreach(var old in items)if(old.id==101 && old.p==p)old.ttl=0;
                Put(101,p,x,y,84).target=q;break;
            }break;
        case 105:if(hit==58)foreach(var r in Players())if(r!=p&&r!=q&&Alive(r)&&Visible(b.x,b.y,r,4)){Hurt(r,22,p,b.w);break;}break;
        }
        Hurt(q,hit,p,b.w);
        if(b.id==72||b.id==75||b.id==77||b.id==91)Ripple(b);
    }
    static void StockCover(IList bullets,object w){
        if(!items.Exists(t=>t.id==71||t.id==92||t.id==112))return;
        int power=Math.Max(1,(int)Fields.Get<short>(Fields.Get<object>(w,"ammo_data"),"damage"));
        for(int i=bullets.Count-1;i>=0;i--){
            var v=Fields.Get<object>(bullets[i],"Position");
            if(Blocked(X(v),Y(v),power))bullets.RemoveAt(i);
        }
    }
    static bool Blocked(float x,float y,int dmg){
        foreach(var z in items)if(z.ttl>0 && (z.id==71||z.id==92||z.id==112)&&Math.Abs(z.x-x)<.42 && Math.Abs(z.y-y)<(z.id==71?.53:.4)){
            z.hp-=dmg;if(z.hp<=0)z.ttl=0;return true;
        }
        return false;
    }
    static bool NextShot(Thing b){
        if(b.delay>0){b.delay--;return true;}
        b.age++;
        if(b.id==109||b.id==111||b.id==78||b.id==57||b.id==92)b.vy+=.013f;
        if(b.id==56||b.id==74||b.id==76||b.id==100){
            if(!Solid(b.x,b.y+.84f)){
                if(b.id==56&&b.age>2)return false;
                b.vy=Math.Min(.6f,b.vy+.06f);
            }else b.vy=0;
            if(b.id==74&&Ice(b.x,b.y))b.hp=37;
        }
        for(int k=0;k<4;k++){
            float u=b.x+b.vx*.25f,h=b.y+b.vy*.25f;
            if(Solid(u,h)){
                if(b.id==104&&b.drill<3){Dig(u,h,100);if(!Solid(u,h)){b.drill++;b.hp-=8;}}
                if(Solid(u,h)){
                    if(b.id==109){
                        if(Solid(u,b.y))b.vx*=-.65f;else b.vy*=-.65f;break;
                    }
                    Ripple(b);return false;
                }
            }
            b.x=u;b.y=h;b.travel+=Len(b.vx,b.vy)*.25f;
            if((b.id==94&&b.travel>4)||(b.id==53&&b.travel>6)||(b.id==100&&b.travel>8))return false;
            if(b.hp<=0)continue;
            if(Blocked(u,h,b.hp))return false;
            foreach(var q in Players())if(q!=b.p && Alive(q)){
                var v=Position(q);
                if(Math.Abs(u-X(v))<.65 && Math.Abs(h-Y(v))<.72){Impact(b,q);return false;}
            }
        }
        if(--b.ttl>0)return true;
        if(b.hp==0)Ripple(b);return false;
    }
    static void UpdateMiner(object p){
        int i=Slot(p);var s=miners[i];int role=picks[i];
        var pos=Position(p);float x=X(pos),y=Y(pos);
        var v=Read(Body(p),"LinearVelocity");float vx=X(v),vy=Y(v);
        bool floor=Solid(x,y+.79f)||Solid(x,y+.99f);
        if(!s.initialized){s.initialized=true;s.player=p;s.speed=Fields.Get<float>(p,"max_speed_x");s.acc=Fields.Get<float>(p,"player_acc_x");s.prevX=x;}
        if(s.Held(2)&&clock%60==0)Fields.Set(p,"_hp",Math.Min(MaxHP(p),Fields.Get<int>(p,"_hp")+5));
        if(role==9)s.brace=floor&&Math.Abs(vx)<.28f&&Math.Abs(vy)<.3f?s.brace+1:0;
        if(role==10){
            float change=x-s.prevX;
            if(!floor||change*s.run<0||Math.Abs(change)>1)s.run=0;
            if(floor)s.run+=change;
            if(Math.Abs(s.run)>3 && clock%4==0)Floor(72,p,x,y,180,1.7f);
        }
        s.prevX=x;
        bool icy=floor&&Ice(x,y);
        if(icy&&role!=10 && Math.Abs(vx)<Math.Abs(s.slide)*.88f && Math.Abs(s.slide)>1){
            s.slide*=.88f;Push(p,s.slide,vy);
        }else s.slide=icy?vx:0;
        float rate=(s.rush>clock?1.25f:1)*(s.Held(0)?1.3f:1)*(s.slow>clock?.5f:1)*(icy&&role==10?1.2f:1);
        Fields.Set(p,"max_speed_x",s.speed*rate);Fields.Set(p,"player_acc_x",s.acc*rate);
        if(s.bees>0&&s.nextBee<=clock){
            object best=null;foreach(var q in Players())if(q!=p&&Alive(q)&&Visible(x,y,q,4)){
                best=q;if(s.focusEnd>clock && s.focus==Slot(q))break;
            }
            if(best!=null){
                var z=Put(86,p,x,y,10);z.target=best;s.bees--;s.nextBee=clock+42;
            }
        }
    }
    static void AdvanceThing(Thing z){
        z.age++;
        if(z.id==57)MoveGold(z.x,z.y,5,0,0);
        if(z.id==92&&z.age%120==0&&Alive(z.p))Hatch(miners[Slot(z.p)]);
        if(z.id==112&&z.ttl==1)Spend(z.w);
        if(z.id==86){
            if(!Alive(z.target)){z.ttl=0;return;}
            var v=Position(z.target);z.x+=(X(v)-z.x)/z.ttl;z.y+=(Y(v)-z.y)/z.ttl;
            if(z.ttl==1 && Alive(z.p))Hurt(z.target,8,z.p,null);
        }
        if(z.id==101){
            if(!Solid(z.x,z.y)||!Alive(z.target)){z.ttl=0;return;}
            var v=Position(z.target);float dx=z.x-X(v),dy=z.y-Y(v);
            if(Len(dx,dy)>3)Push(z.target,dx*3,dy*3);
        }
        if(z.id==110||z.id==64||z.id==58||z.id==91||z.id==52)foreach(var q in Players())if(Alive(q)){
            var u=Position(q);float x=X(u),y=Y(u);
            if(z.id==52&&z.span>0)z.span--;
            if(z.id==52&&q!=z.p&&Len(x-z.x,y-z.y)<3)z.span=6;
            if(z.id==91&&Math.Abs(x-z.x)<1&&Math.Abs(y-z.y)<1.2)miners[Slot(q)].slow=clock+60;
            if(z.id==110&&z.age>=24&&Math.Abs(x-z.x)<.85&&Math.Abs(y-z.y)<.96){Push(q,0,-28);z.ttl=0;break;}
            if((z.id==58||z.id==64)&&x>=z.x&&x<=z.x+z.span&&y<z.y&&y>z.y-1){
                var v=Read(Body(q),"LinearVelocity");
                if(Y(v)>=0){Move(q,x,z.y-.66f);Push(q,X(v),0);}
            }
        }
        z.ttl--;
    }
    public static void StepWorld(){
        if(!Display.Expanded||grid==null)return;
        clock++;
        if(clock%15==0){
            var active=new HashSet<object>();foreach(object e in (IEnumerable)Global("draw_entities"))active.Add(e);
            coins.IntersectWith(active);grenades.IntersectWith(active);chests.IntersectWith(active);rare.IntersectWith(active);
        }
        foreach(var p in Players())if(Alive(p))UpdateMiner(p);
        for(int j=shots.Count-1;j>=0;j--)if(!NextShot(shots[j]))shots.RemoveAt(j);
        for(int j=items.Count-1;j>=0;j--){
            var z=items[j];if(z.ttl>0)AdvanceThing(z);
            if(z.ttl<=0){if(z.id==112&&z.hp<=0)Spend(z.w);items.RemoveAt(j);}
        }
    }
    static void Indicators(PickerArt a,object p,int i,object center){
        var s=miners[i];int x=(int)X(center),y=(int)Y(center);
        int count=0;for(int k=0;k<3;k++)if(s.Held(k))count++;
        int left=Math.Max(1,Math.Min(1279-count*14,x-count*7));
        int top=Math.Max(1,y-73);
        for(int k=0;k<3;k++)if(s.Held(k)){
            int c=k==0?2:k==1?6:5;
            a.Box(left,top,12,13,0);
            if(k==0)for(int j=0;j<4;j++)a.Box(left+j+3,top+2+j,2,8-j*2,c);
            if(k==1){a.Box(left+2,top+2,8,5,c);a.Box(left+4,top+7,4,2,c);}
            if(k==2){a.Box(left+2,top+4,8,3,c);a.Box(left+5,top+2,2,8,c);}
            a.Box(left+1,top+11,1+(s.buffs[k]-clock)*9/720,1,c);left+=14;
        }
        if(s.brace>=27||s.parry>clock){
            double aim=Aim(p);for(int j=-4;j<=4;j++){
                double r=aim+j*.19;a.Box(x+(int)(18*Math.Cos(r)),y+(int)(18*Math.Sin(r)),3,3,s.parry>clock?1:6);
            }
        }
        if(s.tag>clock){a.Box(x-12,y-14,24,1,1);a.Box(x-12,y+13,24,1,1);a.Box(x-12,y-14,1,28,1);a.Box(x+12,y-14,1,28,1);}
        if(s.mark>clock)a.Box(x-3,y-53,7,5,7);
        if(s.wall!=0)a.Box(x+11*s.wall,y-9,2,1+(120-s.grip)/6,2);
        if(s.rush>clock)a.Box(x-5,y+11,10,2,2);
        if(s.charging!=null)a.Box(x-10,y+14,1+Math.Min(20,(clock-s.charge)*20/(Id(s.charging)==84?30:54)),2,8);
        for(int j=0;j<s.bees;j++){
            double r=clock*.08+j*2.094;int u=x+(int)(17*Math.Cos(r)),v=y+(int)(12*Math.Sin(r));
            a.Box(u,v,6,4,2);a.Box(u+2,v,2,4,0);a.Box(u+1,v-2,3,2,1);
        }
    }
    public static void PaintWorld(){
        var a=mod.art;if(!Display.Expanded||grid==null||a==null)return;
        foreach(int v in diamonds){
            int x=(v/1000-1)*16,y=(v%1000-1)*16;
            a.Box(x,y,16,16,0);a.Box(x+1,y+1,14,14,6);
            for(int j=0;j<6;j++)a.Box(x+2+j,y+6+j,12-j*2,1,8);
            a.Box(x+3,y+4,10,2,1);a.Box(x+5,y+2,2,6,1);
            a.Box(x+1,y+14,life[v/1000,v%1000]*14/90,1,1);
        }
        foreach(var e in chests){
            var v=Position(e);int x=(int)(16*X(v)),y=(int)(16*Y(v));
            if(rare.Contains(e)){
                a.Box(x-16,y-14,32,28,0);a.Box(x-14,y-12,28,24,8);
                a.Box(x-14,y-4,28,4,0);a.Box(x-6,y-7,12,12,0);
                a.Box(x-4,y-2,8,3,5);a.Box(x-1,y-5,3,9,5);
                for(int j=-1;j<=1;j++)a.Box(x+j*10-1,y-18-(clock/5+j*3+9)%9,3,3,1);
            }
            foreach(var f in items)if(f.id==108&&Len(f.x-X(v),f.y-Y(v))<=5){
                a.Box(x-15,y-16,31,2,2);a.Box(x-15,y+14,31,2,2);
            }
        }
        foreach(var b in shots){
            int x=(int)(16*b.x),y=(int)(16*b.y);
            if(b.delay>0){if(b.id==102||b.id==107)a.Box(x-5,y-4,10,8,8);continue;}
            if(b.hp==0){
                a.Box(x-5,y-5,11,11,0);
                switch(b.id){
                    case 57:a.Box(x-4,y-4,3,8,7);a.Box(x+2,y-4,3,8,6);a.Box(x-3,y+2,6,2,1);break;
                    case 78:a.Box(x-4,y-3,9,6,6);a.Box(x-1,y-3,2,6,1);break;
                    case 92:a.Box(x-4,y-4,9,8,2);a.Box(x-2,y,4,3,0);break;
                    case 108:a.Box(x-2,y-5,4,10,7);a.Box(x-3,y-6,6,4,2);break;
                    case 109:a.Box(x-3,y-4,6,9,4);a.Box(x-1,y-6,3,4,clock%8<4?7:2);break;
                    case 111:for(int j=-1;j<=1;j++)a.Box(x+3*j-1,y-4,2,8,7);break;
                }
                continue;
            }
            int size=b.id==76?6+(int)Math.Min(8,b.travel):5;
            a.Box(x-size/2,y-size/2,size,size,2+b.id%7);a.Box(x-1,y-1,3,3,1);
        }
        foreach(var z in items){
            int x=(int)(16*z.x),y=(int)(16*z.y);
            switch(z.id){
            case 72:case 91:a.Box(x-(int)(z.span*8),y-2,(int)(16*z.span),3,z.id==72?6:2);break;
            case 58:case 64:a.Box(x,y,(int)(16*z.span),3,2);break;
            case 71:a.Box(x-5,y-10,10,20,6);a.Box(x-2,y-9,3,18,1);break;
            case 77:a.Box(x-3,y-17,6,30,6);break;
            case 79:for(int k=1;k<=z.span*8;k++)a.Box(x+(int)(2*k*z.vx),y+(int)(2*k*z.vy),3,3,1);break;
            case 101:var v=Position(z.target);for(int j=0;j<12;j++)a.Box(x+(int)((16*X(v)-x)*j/12),y+(int)((16*Y(v)-y)*j/12),2,2,7);break;
            case 109:for(int j=0;j<16;j++)a.Box(x+(int)(z.age*4*Math.Cos(j*.393)),y+(int)(z.age*4*Math.Sin(j*.393)),5,5,2);break;
            case 110:a.Box(x-11,y-3,22,6,5);break;
            case 52:a.Box(x-2,y-5,4,10,z.span>0?1:4);break;
            default:a.Box(x-5,y-5,10,10,z.id==112?8:z.id==57?7:2);a.Box(x-2,y-2,4,4,1);break;
            }
        }
    }
}
