using System;
using System.Collections;
using System.Reflection;
using MinerMods;

public sealed class MinerClasses : Mod
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    readonly int[] picks = {0,1,2,3,0,1,2,3};
    readonly string[] names = {"HEAVY","SCOUT","SNIPER","CLERIC"};
    FieldInfo playerList;
    readonly int[] previous = new int[8];
    readonly bool[] held = new bool[8];
    FieldInfo batch, font;
    bool menu, paused, broken;
    int ticks;
    MethodInfo keyboard;
    public override void Start(object game)
    {
        AppDomain.CurrentDomain.SetData("MW.Classes", picks);
        var globals = game.GetType().Assembly.GetType("FarseerPhysics.Globals", true);
        playerList = globals.GetField("players", All);
        batch = globals.GetField("SpriteBatch", All);
        font = globals.GetField("font", All);
    }
    public override void PlayerCreated(object player)
    {
        int s = Fields.Get<int>(player, "index");

        previous[s] = 0;
        int role = picks[s];
        Fields.Set(player, "player_acc_x", new float[]{2.35f,4.5f,3.1f,3f}[role]);
        Fields.Set(player, "player_jump_impulse", new float[]{108,145,128,120}[role]);
        Host.Log("P" + (s+1) + " " + names[role]);
    }
    public override void AfterUpdate(object game, object time)
    {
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
    static Type Xna(string name)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            if (a.GetName().Name == "Microsoft.Xna.Framework")
                return a.GetType("Microsoft.Xna.Framework." + name, true);
        throw new TypeLoadException(name);
    }
    void Input()
    {
        if (keyboard == null) keyboard = Xna("Input.Keyboard").GetMethod("GetState",Type.EmptyTypes);
        var state = keyboard.Invoke(null,null);
        var keys = (Array)state.GetType().GetMethod("GetPressedKeys",Type.EmptyTypes).Invoke(state,null);
        for(int s=0;s<8;s++)
        {
            bool down = false;
            foreach(object key in keys) if (key.ToString()=="F"+(s+1)) down=true;
            if(down && !held[s]) picks[s]=(picks[s]+1)%4;
            held[s]=down;
        }
    }
    string Row(int first)
    {
        string row="";
        for(int i=first;i<first+4;i++) row+="F"+(i+1)+" "+names[picks[i]]+"    ";
        return row;
    }
    public override void AfterDraw(object game, object time)
    {
        if (broken) return;
        try
        {
            var manager = game.GetType().GetProperty("ScreenManager",All).GetValue(game,null);
            bool show=false, playing=false;
            paused=false;
            foreach(var screen in Fields.Get<IEnumerable>(manager,"_screens"))
            {
                string n=screen.GetType().Name;
                if(n=="MyGameScreen") playing=true;
                if(n=="PauseScreen") paused=true;
                if(n=="StartScreen" || n=="LogoScreen" || n=="LobbyScreen") show=true;
            }
            show = show && !playing;
            menu=show;
            if (!show) return;
            Input();
            var b=batch.GetValue(null);
            var f=font.GetValue(null);
            if(b==null || f==null) return;
            var type=b.GetType();
            var v=Xna("Vector2");
            var color=Xna("Color");
            var draw=type.GetMethod("DrawString",new[]{f.GetType(),typeof(string),v,color});
            var black=color.GetProperty("Black").GetValue(null,null);
            var gold=color.GetProperty("Gold").GetValue(null,null);
            var white=color.GetProperty("White").GetValue(null,null);
            float spacing=Convert.ToSingle(f.GetType().GetProperty("LineSpacing").GetValue(f,null));
            bool ready=object.Equals(AppDomain.CurrentDomain.GetData("MW.Armory"),true);
            string[] lines={ready?"CLASSES LOADED   8 WEAPONS READY":"CLASSES LOADED   ARMORY OFF",Row(0),Row(4)};
            type.GetMethod("Begin",Type.EmptyTypes).Invoke(b,null);
            try
            {
                for(int i=0;i<3;i++)
                {
                    float y=8+i*spacing;
                    draw.Invoke(b,new[]{f,lines[i],Activator.CreateInstance(v,15f,y+2),black});
                    draw.Invoke(b,new[]{f,lines[i],Activator.CreateInstance(v,13f,y),i==0?gold:white});
                }
            }
            finally { type.GetMethod("End",Type.EmptyTypes).Invoke(b,null); }
        }
        catch(Exception e) { broken=true; Host.Log("Menu overlay error: "+e); }
    }
}
