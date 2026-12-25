using System;
using System.Collections;
using System.Reflection;
using System.IO;

public sealed class MinerClasses
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    readonly int[] picks = {0,1,2,3,0,1,2,3};
    readonly string[] names = {"HEAVY","SCOUT","SNIPER","CLERIC"};
    FieldInfo playerList;
    readonly int[] previous = new int[8];
    FieldInfo batch, font;
    bool menu, paused, broken;
    int ticks;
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
        Fields.Set(player, "player_acc_x", new float[]{2.35f,4.5f,3.1f,3f}[role]);
        Fields.Set(player, "player_jump_impulse", new float[]{108,120,128,120}[role]);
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
                if (picks[i] == 3 && ticks % 60 == 0) hp = Math.Min(100,hp+6);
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
    PickerArt art;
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
                if(Press(2097152)||Press(4)) picks[slot]=(picks[slot]+3)%4;
                if(Press(1073741824)||Press(8)) picks[slot]=(picks[slot]+1)%4;
                if(Press(4096)) done[i]++;
                complete &= done[i]==count;
            }
        }
        finally { Fields.Set(input,"selected_index",old); }
        if(complete) Close(true);
    }
    readonly string[] traits={"ARMOR   SLOWER","FAST   DOUBLE JUMP","PRECISE FIRE","EXTRA HEALING"};
    bool gearFailed;
    public void DrawGear(int role,object center)
    {
        if(gearFailed)return;
        try {
            if(art==null)art=new PickerArt(batch.GetValue(null),font.GetValue(null));
            art.Gear(role,center);
        } catch(Exception e){gearFailed=true;Host.Log("Gear "+e);}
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
                    a.Label(armory?"CLASS PACK 3   READY TO CHOOSE":"CLASSES ON   ARMORY OFF",640,130,400,17,2);
                    return;
                }
                a.Box(0,0,1280,720,0);
                a.Box(0,0,1280,9,2);
                a.Label("CHOOSE YOUR CLASS",640,62,860,46,1);
                a.Label("25 PERCENT CLASS DROPS   75 PERCENT REGULAR DROPS",640,116,990,20,2);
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
                    a.Portrait(role,x);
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
    readonly object[] colors=new object[9];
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
        int[] palette={0x1b100e,0xfff7df,0xffcf60,0x39251d,0x896349,0x72ed83,0x72caff,0xff8870,0xdfa5ff};
        for(int i=0;i<palette.Length;i++)
        {
            int rgb=palette[i];
            colors[i]=Activator.CreateInstance(color,rgb>>16,(rgb>>8)&255,rgb&255);
        }
        var device=t.GetProperty("GraphicsDevice").GetValue(b,null);
        pixel=Activator.CreateInstance(texture,device,1,1);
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
    readonly object[] portraits=new object[4],gear=new object[4];
    readonly int[] inks={0x12111e,0x3e394e,0x888699,0xff841a,0xfff2be,0x06cedb,0x216996,0x883fbb,0xbaff37,0xffcc32};
    static readonly string[][] hats={
        new[]{"....00000000....","..001233332100..",".01221344312210.",".01211344311210.","0111113333111110","0222222222222220","0000000000000000","0110........0110","010..........010"},
        new[]{"..00000..00000..",".03333300333330.","0364456336445630","0364556336455630","0365556336555630",".03333300333330.","..00000..00000.."},
        new[]{"......0000......","....00777700....","...0777777770...","..077117777770..",".07717997777770.","0771970099777700","07190....0009900","0790.....0988900","090......0888800","00.......0988900","..........0000.."},
        new[]{"....99999999....","..994444444499..",".949........949.",".949........949.","..994444444499..","....99999999....","................",".......99.......","......9449......",".....944449.....","......9449......"}
    };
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
    public void Gear(int role,object center)
    {
        var rows=hats[role];
        if(gear[role]==null)
        {
            var t=pixel.GetType();
            var tex=Activator.CreateInstance(t,batch.GetType().GetProperty("GraphicsDevice").GetValue(batch,null),16,rows.Length);
            var color=colors[0].GetType();
            var pixels=Array.CreateInstance(color,16*rows.Length);
            for(int j=0;j<rows.Length;j++)for(int i=0;i<16;i++)
            {
                char k=rows[j][i];if(k=='.')continue;
                int rgb=inks[k-'0'];
                pixels.SetValue(Activator.CreateInstance(color,rgb>>16,(rgb>>8)&255,rgb&255),j*16+i);
            }
            foreach(var m in t.GetMethods())if(m.Name=="SetData" && m.IsGenericMethodDefinition && m.GetParameters().Length==1)
                m.MakeGenericMethod(color).Invoke(tex,new object[]{pixels});
            gear[role]=tex;
        }
        int x=(int)(float)fx.GetValue(center),y=(int)(float)fy.GetValue(center);
        draw.Invoke(batch,new[]{gear[role],Activator.CreateInstance(rect,x-16,y-(role==3?31:role==1?19:22),32,2*rows.Length),colors[1]});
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
