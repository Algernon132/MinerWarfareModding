using System;
using System.Collections;
using System.Reflection;
using System.IO;

public sealed class MinerClasses
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    readonly int[] picks = {0,1,2,3,0,1,2,3};
    readonly string[] names = {"HEAVY","SCOUT","SNIPER","CLERIC","DEFAULT","JUNKER","WILDCARD","PROSPECTOR","RIGGER","WARDEN","FROSTBITE","DUELIST","BEEKEEPER","RANDOM"};
    FieldInfo playerList;
    readonly int[] previous = new int[8];
    FieldInfo batch, font;
    bool menu, paused, broken;
    int ticks;
    readonly int[] healing=new int[8];
    public void Start(object game)
    {
        AppDomain.CurrentDomain.SetData("MW.Classes", picks);
        globals = game.GetType().Assembly.GetType("FarseerPhysics.Globals", true);
        playerList = globals.GetField("players", All);
        batch = globals.GetField("SpriteBatch", All);
        font = globals.GetField("font", All);
    }
    public void PlayerCreated(object player)
    {
        int s = Fields.Get<int>(player, "index");

        previous[s] = 0;
        int role = picks[s];
        healing[s]=0;
        if(role==4){Host.Log("P"+(s+1)+" DEFAULT");return;}
        Fields.Set(player, "player_acc_x", new float[]{2.35f,4.5f,3.1f,3f,3f,3.2f,3f,3f,3f,3f,3f,3f,3f}[role]);
        Fields.Set(player, "player_jump_impulse", new float[]{108,120,128,132,120,120,120,120,120,120,120,120,120}[role]);
        Host.Log("P" + (s+1) + " " + names[role]);
    }
    public void AfterUpdate(object game, object time)
    {
        try { UpdatePicker(game); } catch(Exception e) { Recover(e); }
        if (menu || paused) return;
        var players = (object[])playerList.GetValue(null);
        if (players == null) return;
        ticks++;
        for (int i=0; i<8; i++)
        {
            var p = players[i];
            if (p == null) continue;
            int hp = Fields.Get<int>(p,"_hp");
            if (hp > 0)
            {
                if (picks[i] == 0 && hp < previous[i]) hp += (previous[i]-hp)/4;
                if (picks[i] == 3 && ticks % 60 == 0) {
                    healing[i]+=39;
                    hp=Math.Min(100,hp+healing[i]/5);
                    healing[i]%=5;
                }
                Fields.Set(p,"_hp",hp);
            }
            previous[i] = hp;
        }
    }
    Type globals;
    object manager, lobby, input;
    ClassPicker picker;
    int roster, approved;
    readonly int[] done = new int[4];
    internal PickerArt art;
    bool banner, armory;
    T Global<T>(string name) { return (T)globals.GetField(name,All).GetValue(null); }
    bool Press(int code)
    {
        var method=input.GetType().GetMethod("IsNewButtonPress",All);
        return (bool)method.Invoke(input,new[]{Enum.ToObject(method.GetParameters()[0].ParameterType,code)});
    }
    void Close(bool commit)
    {
        if(picker==null) return;
        manager.GetType().GetMethod("RemoveScreen",All).Invoke(manager,new object[]{picker});
        picker=null;
        approved=commit ? roster : 0;
        Fields.Set(lobby,"timer",commit ? 180 : -1);
        if(!commit) Array.Clear(Global<bool[]>("ready"),0,4);
        Host.Log(commit ? "Classes confirmed" : "Returned to lobby");
    }
    void Recover(Exception e)
    {
        Host.Log("Class screen error "+e);
        broken=true;
        Close(false);
    }
    string lastScreen,lastRoster;
    bool rendered;
    static bool IsLobby(object screen)
    {
        for(Type t=screen==null ? null : screen.GetType();t!=null;t=t.BaseType)
            if(t.Name=="LobbyScreen")return true;
        return false;
    }
    void UpdatePicker(object game)
    {
        if(broken) return;
        manager=game.GetType().GetProperty("ScreenManager",All).GetValue(game,null);
        var screens=Fields.Get<IList>(manager,"_screens");
        object top=screens.Count==0 ? null : screens[screens.Count-1];
        string name=top==null ? "" : top.GetType().Name;
        if(lastScreen!=name){Host.Log("Screen "+name+" lobby="+IsLobby(top));lastScreen=name;lastRoster=null;}
        paused=name=="PauseScreen";
        menu=name!="MyGameScreen";
        banner=false;
        if(picker!=null && top!=picker) { Close(false); return; }
        if(picker==null && !IsLobby(top)) { approved=0; return; }
        if(picker==null) lobby=top;
        input=Fields.Get<object>(manager,"_input");
        var connected=Fields.Get<bool[]>(input,"Connected_Pads");
        var joined=Global<bool[]>("joined");
        var split=Global<bool[]>("double_mode");
        var ready=Global<bool[]>("ready");
        int mask=0;
        bool all=true;
        for(int i=0;i<4;i++) if(joined[i])
        {
            mask|=1<<i;
            if(split[i]) mask|=16<<i;
            all &= connected[i] && ready[i];
        }
        string state="Roster "+mask+" ready="+String.Join(",",ready)+" connected="+String.Join(",",connected)+" all="+all;
        if(lastRoster!=state){Host.Log(state);lastRoster=state;}
        armory=object.Equals(AppDomain.CurrentDomain.GetData("MW.Armory"),true);
        if(picker==null)
        {
            banner=Fields.Get<int>(lobby,"title_mode")==0;
            if(!all || mask==0) { approved=0; return; }
            if(approved==mask) return;
            roster=mask;
            Array.Clear(done,0,4);
            picker=new ClassPicker();
            manager.GetType().GetMethod("AddScreen",All).Invoke(manager,new object[]{picker});
            Host.Log("Class selection opened");
            return;
        }
        if(!all || mask!=roster) { Close(false); return; }
        int old=Fields.Get<int>(input,"selected_index");
        bool complete=true;
        try
        {
            for(int i=0;i<4;i++) if(joined[i])
            {
                Fields.Set(input,"selected_index",i);
                if(Press(32) || Press(8192)) { Close(false); return; }
                int count=split[i]?2:1;
                if(done[i]>=count) continue;
                int slot=i+4*done[i];
                if(Press(2097152)||Press(4)) picks[slot]=Host.Cycle(picks[slot],-1);
                if(Press(1073741824)||Press(8)) picks[slot]=Host.Cycle(picks[slot],1);
                if(Press(4096)){if(picks[slot]==13)picks[slot]=Host.RandomClass();done[i]++;}
                complete &= done[i]==count;
            }
        }
        finally { Fields.Set(input,"selected_index",old); }
        if(complete) Close(true);
    }
    readonly string[] traits={"ARMOR   SLOWER","FAST   DOUBLE JUMP","PRECISE FIRE","EXTRA HEALING","STANDARD MINER","BLAST RESIST   85 HP","CHAOS LOOT ONLY","GOLD RUSH","WALL GRIP","BRACE TO GUARD","ICE TRAIL","PICKAXE PARRY","MINE FOR BEES","ROLL ON CONFIRM"};
    bool gearFailed;
    public void DrawGear(int role,object center,int scale=1,int hp=0,int max=100,int pulse=0)
    {
        if(gearFailed)return;
        try {
            if(art==null)art=new PickerArt(batch.GetValue(null),font.GetValue(null));
            if(role!=4)art.Gear(role,center,scale);
            if(scale==1 && hp>0 && (Display.Bars || pulse>0))art.Status(role,center,hp,max,pulse);
        } catch(Exception e){gearFailed=true;Host.Log("Gear "+e);}
    }
    public void Sight(object center,float angle){if(art!=null)art.Sight(center,angle);}
    public void Effects(object center,int slot){
        if(art!=null)art.Effects(center,slot);
    }
    public void AfterDraw(object game,object time)
    {
        if(broken || (picker==null && !banner)) return;
        try
        {
            if(art==null) art=new PickerArt(batch.GetValue(null),font.GetValue(null));
            var a=art;
            a.Begin();
            if(!rendered){rendered=true;Host.Log("Class UI drawing");}
            try
            {
                if(picker==null)
                {
                    a.Box(420,116,440,28,0);
                    a.Label(armory?"CLASS PACK 9   "+(Display.Expanded?"EXPANDED":"CLASSIC")+" READY":"CLASSES ON   ARMORY OFF",640,130,400,17,2);
                    return;
                }
                a.Box(0,0,1280,720,0);
                a.Box(0,0,1280,9,2);
                a.Label("CHOOSE YOUR CLASS",640,62,860,46,1);
                a.Label("DEFAULT   REGULAR LOOT      WILDCARD   EXCLUSIVE LOOT",640,116,990,20,2);
                for(int i=0;i<4;i++)
                {
                    int x=175+310*i;
                    a.Box(x-146,164,292,414,3);
                    if((roster&(1<<i))==0) { a.Label("EMPTY",x,364,220,22,4); continue; }
                    bool pair=(roster&(16<<i))!=0;
                    bool locked=done[i]==(pair?2:1);
                    int slot=pair && done[i]>0?i+4:i;
                    int role=picks[slot], accent=5+i;
                    a.Box(x-146,164,292,8,accent);
                    a.Label("PLAYER "+(slot+1),x,211,240,21,accent);
                    if(role==13)a.Label("?",x,330,228,94,2); else if(role!=4)a.Portrait(role,x); else a.Label("CLASSIC",x,330,228,34,accent);
                    a.Label(names[role],x,414,246,32,1);
                    a.Label(traits[role],x,455,262,18,2);
                    if(pair && done[i]>0) a.Label("P"+(i+1)+"  "+names[picks[i]],x,483,255,16,accent);
                    a.Label(locked?"READY":"CHOOSE",x,536,246,24,locked?5:2);
                }
                a.Label("A OR D OR LEFT STICK     A BUTTON OR SPACE TO LOCK",640,630,1180,22,1);
                a.Label("B BUTTON OR ESC TO RETURN TO LOBBY",640,676,1050,18,2);
            }
            finally { a.End(); }
        }
        catch(Exception e) { Recover(e); }
    }
}

internal sealed class ClassPicker : FarseerPhysics.SamplesFramework.GameScreen
{
    public ClassPicker() { IsPopup=true; }
}

// Bind to the game's loaded XNA types so the build needs no XNA SDK.
internal sealed class PickerArt
{
    readonly object batch,font,pixel,zero,none;
    readonly object[] colors=new object[10];
    readonly Type rect,vec;
    readonly FieldInfo fx,fy;
    readonly MethodInfo begin,end,draw,text,measure;
    public PickerArt(object b,object f)
    {
        batch=b; font=f;
        var t=b.GetType();
        var graphics=t.Assembly;
        var texture=graphics.GetType("Microsoft.Xna.Framework.Graphics.Texture2D",true);
        var effects=graphics.GetType("Microsoft.Xna.Framework.Graphics.SpriteEffects",true);
        none=Enum.ToObject(effects,0);
        measure=f.GetType().GetMethod("MeasureString",new[]{typeof(string)});
        vec=measure.ReturnType;
        fx=vec.GetField("X"); fy=vec.GetField("Y");
        zero=Activator.CreateInstance(vec);
        rect=vec.Assembly.GetType("Microsoft.Xna.Framework.Rectangle",true);
        var color=vec.Assembly.GetType("Microsoft.Xna.Framework.Color",true);
        int[] palette={0x1b100e,0xfff7df,0xffcf60,0x39251d,0x896349,0x72ed83,0x72caff,0xff8870,0xdfa5ff,0xff4456};
        for(int i=0;i<palette.Length;i++)
        {
            int rgb=palette[i];
            colors[i]=Activator.CreateInstance(color,rgb>>16,(rgb>>8)&255,rgb&255);
        }
        var device=t.GetProperty("GraphicsDevice").GetValue(b,null);
        pixel=Activator.CreateInstance(texture,device,1,1);
        colors[9]=Activator.CreateInstance(color,139,37,47,139);
        var data=Array.CreateInstance(color,1);
        data.SetValue(Activator.CreateInstance(color,255,255,255),0);
        bool uploaded=false;
        foreach(var m in texture.GetMethods())
            if(m.Name=="SetData" && m.IsGenericMethodDefinition && m.GetParameters().Length==1)
            {
                m.MakeGenericMethod(color).Invoke(pixel,new object[]{data});
                uploaded=true; break;
            }
        if(!uploaded) throw new MissingMethodException("Texture2D.SetData");
        begin=t.GetMethod("Begin",Type.EmptyTypes);
        end=t.GetMethod("End",Type.EmptyTypes);
        draw=t.GetMethod("Draw",new[]{texture,rect,color});
        text=t.GetMethod("DrawString",new[]{f.GetType(),typeof(string),vec,color,typeof(float),vec,typeof(float),effects,typeof(float)});
    }
    readonly object[] portraits=new object[13],gear=new object[13];
    readonly string[] equipment={"H1","S4","N2","C2","","J5","W6","P7","R8","W9","F10","D11","B12"};
    readonly int[] dx={-16,-17,-15,-13,0,-16,-16,-17,-16,-16,-17,-18,-16}, dy={-32,-23,-30,-37,0,-30,-32,-30,-31,-31,-32,-35,-31};
    readonly int[] widths={31,33,30,25,0,32,32,34,32,32,34,36,32}, heights={21,15,22,26,0,22,24,22,23,23,24,27,23};
    object white;
    public void Portrait(int role,int x)
    {
        if(portraits[role]==null)
        {
            var type=pixel.GetType();
            MethodInfo load=null;
            foreach(var m in type.GetMethods())if(m.Name=="FromStream" && m.GetParameters().Length==2)load=m;
            if(load==null)return;
            using(var stream=File.OpenRead(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"class"+role+".png")))
                portraits[role]=load.Invoke(null,new[]{batch.GetType().GetProperty("GraphicsDevice").GetValue(batch,null),stream});
        }
        draw.Invoke(batch,new[]{portraits[role],Activator.CreateInstance(rect,x-78,236,156,156),colors[1]});
    }
    public void Gear(int role,object center,int scale)
    {
        if(gear[role]==null)
        {
            var type=pixel.GetType();
            var load=Array.Find(type.GetMethods(),m=>m.Name=="FromStream" && m.GetParameters().Length==2);
            using(var stream=File.OpenRead(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,equipment[role]+".png")))
                gear[role]=load.Invoke(null,new[]{batch.GetType().GetProperty("GraphicsDevice").GetValue(batch,null),stream});
            white=Activator.CreateInstance(colors[0].GetType(),255,255,255);
        }
        int x=(int)(float)fx.GetValue(center),y=(int)(float)fy.GetValue(center);
        draw.Invoke(batch,new[]{gear[role],Activator.CreateInstance(rect,x+(scale==2?2:0)+scale*dx[role],y+(scale==2?4:0)+scale*dy[role],scale*widths[role],scale*heights[role]),white});
    }
    public void Sight(object center,float angle){
        float x=(float)fx.GetValue(center),y=(float)fy.GetValue(center);
        float dx=(float)Math.Cos(angle),dy=(float)Math.Sin(angle);
        for(int d=34;d<1480;d+=12){
            int u=(int)Math.Round(x+d*dx),v=(int)Math.Round(y+d*dy);
            if(u<0 || v<0 || u>=1280 || v>=720)break;
            Box(u,v,2,2,9);
        }
    }
    public void Effects(object center,int i){
        int x=(int)(float)fx.GetValue(center),y=(int)(float)fy.GetValue(center);
        if(Host.stun[i]>0){
            int shift=Host.stun[i]/5%3;
            for(int k=-1;k<=1;k++){
                int yy=y-48+((k+shift+3)%3)*2;
                Box(x+7*k-1,yy,3,2,2);Box(x+7*k-2,yy+2,2,2,6);
            }
        }
        if(Host.arc[i]>0){
            for(int j=1;j<=16;j++){
                float t=Host.arcX[i]*j/16,u=Host.arcY[i]*j/16;
                Box(x+(int)t,y+(int)u+(j%2==0?1:-1),3,2,j%2==0?6:1);
            }
        }
    }
    public void Status(int role,object center,int hp,int max,int pulse){
        int x=(int)(float)fx.GetValue(center);
        int y=Math.Max(3,(int)(float)fy.GetValue(center)+(role==4?-16:dy[role])-8);
        if(Display.Bars){
            Box(x-15,y,30,5,0);
            Box(x-14,y+1,28,3,3);
            Box(x-14,y+1,Math.Max(1,Math.Min(28,(28*hp+max-1)/max)),3,hp*4<=max?7:hp*2<=max?2:5);
        }
        if(pulse>0){
            int h=Math.Max(1,y+(Display.Bars?-6:0)-(36-pulse)/9);
            Box(x-1,h,3,2,6);
            Box(x-3,h+2,2,2,6);Box(x+2,h+2,2,2,6);
        }
    }
    public void Begin(){begin.Invoke(batch,null);}
    public void End(){end.Invoke(batch,null);}
    public void Box(int x,int y,int w,int h,int c)
    {
        draw.Invoke(batch,new[]{pixel,Activator.CreateInstance(rect,x,y,w,h),colors[c]});
    }
    public void Label(string s,int x,int y,int width,int height,int c)
    {
        var size=measure.Invoke(font,new object[]{s});
        float w=(float)fx.GetValue(size),h=(float)fy.GetValue(size);
        float scale=Math.Min(width/w,height/h);
        var pos=Activator.CreateInstance(vec,(float)Math.Round(x-w*scale/2),(float)Math.Round(y-h*scale/2));
        text.Invoke(batch,new object[]{font,s,pos,colors[c],0f,zero,scale,none,0f});
    }
}
