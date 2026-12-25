// Headless fixtures for the class pack. Compile as "Miner Warfare.exe" in isolation.
using System;
using System.Collections.Generic;
using FarseerPhysics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace FarseerPhysics.SamplesFramework {
 public abstract class GameScreen {public bool IsPopup{get;protected set;}}
}
namespace Microsoft.Xna.Framework {
 public struct Vector2 {public float X,Y; public Vector2(float x,float y){X=x;Y=y;}}
 public struct Color {public Color(int r,int g,int b){}}
 public struct Rectangle {public Rectangle(int x,int y,int w,int h){}}
 namespace Graphics {
 public enum SpriteEffects {None}
 public class Texture2D {public Texture2D(object d,int w,int h){} public void SetData<T>(T[] data){}}
 }
}
namespace FarseerPhysics {
 public class Fixture { public Fixture Body{get{return this;}} public object UserData{get;set;} }
 public class Contact{}
 public delegate bool Handler(Fixture a,Fixture b,Contact c);
 public class Motion {public Vector2 Position{get;set;} public Vector2 LinearVelocity{get;set;}}
 public class Player {public Motion body{get;set;} public int hp{get{return _hp;}set{_hp=value;}} public int spawn_timer; public int index,_hp=80; public float player_acc_x,player_jump_impulse; }
 public class Crate {public int[] props=new[]{0,0};}
 public enum Special {Normal,Terrain,Players}
 public struct Ammo { public short damage,explosionRange,explosionPower,life,frame_duration; public bool gravity_effect; public Special special; public string texFileName; }
 public class FuseTimer {public int _time=1;public bool repeat=true;public Action on_expire;}
 public class Launcher {public Ammo ammo_data;public Player player; public int kills;public void record_kill_bullet(int slot){kills++;} public float angle;public WeaponData data;public int shootsInClip=1; public void Blast(){throw new Exception("disposed charge exploded");}}
 public struct WeaponData {
 public Ammo ammo;
 static WeaponData[] Pool(int length,int belt){
  var a=new WeaponData[length];for(int i=0;i<length;i++)a[i]=new WeaponData{type=i<belt?2:1,name="Base"};return a;
 }
 public static WeaponData[] level1Wps=Pool(9,3),level2Wps=Pool(12,3),level3Wps=Pool(8,2);
 public static WeaponData TNT,Bomb,Shuriken,Rockets;
 public static List<WeaponData> allWeapons=new List<WeaponData>{new WeaponData{name="Base"}};
 public string name,texFileName; public int type,frame_count,frame_duration; public int manyshot,accuracyDeg,rec_time,clipCapacity; public float exitSpeed;
 public static WeaponData Flintlock,Face,SuperShot,Mega,Rampage,Rocket4,Ghost,Spectre,Ricochet,Mini,BoomStick,GlockParty,Spread,Gauss,Assault,Photon,Mirrow;
 }
 public static class Globals {
 public static bool[,] grid=new bool[90,50];
 public static bool[] joined={true,true,false,false},ready=new bool[4],double_mode={true,false,false,false};
 public static Batch SpriteBatch=new Batch(); public static Font font=new Font();
 public static Player[] players=new Player[8];
 public static string last;
 public static Handler collect_crate=delegate(Fixture a,Fixture b,Contact c){last=WeaponData.allWeapons[0].name;return false;};
 }
}
public class Font {public Vector2 MeasureString(string s){return new Vector2(s.Length*12,20);}}
public class Batch {
 public object GraphicsDevice{get{return this;}}
 public string Text="";
 public void Begin(){Text="";} public void End(){}
 public int boxes;public void Draw(Texture2D t,Rectangle r,Color c){boxes++;}
 public void DrawString(Font f,string s,Vector2 p,Color c,float a,Vector2 o,float scale,SpriteEffects e,float z){Text+=s;}
}
class LobbyScreen {private int timer=180,title_mode=0; public int Timer{get{return timer+title_mode;}}}
class StartScreen:LobbyScreen{}
class VictoryScreen:LobbyScreen{}
enum Button {None}
class Game {
 public Vector2 LinearVelocity{get;set;}
 public Game ScreenManager{get{return this;}}
 public Game _input;
 public List<object> _screens=new List<object>{new StartScreen()};
 public bool[] Connected_Pads={true,true,true,true};
 public int selected_index=3;
 int[] buttons=new int[4];
 public bool IsNewButtonPress(Button b){return buttons[selected_index]==(int)b;}
 public void AddScreen(object s){_screens.Add(s);}
 public void RemoveScreen(object s){_screens.Remove(s);}
 void Step(int a=0,int b=0){
 buttons[0]=a;buttons[1]=b;
 Host.Tick(this,null);Host.Frame(this,null);
 Check(selected_index==3);
 }
 static void Check(bool ok){if(!ok)throw new Exception("Failed "+Globals.SpriteBatch.Text);}
 static void Main(){
 var fit=Presentation.Fit(1920,1200);
 Check(fit.X==0 && fit.Y==60 && fit.Width==1920 && fit.Height==1080);
 Check(Presentation.Map(600,fit.Y,fit.Height,720)==360 && Presentation.Map(20,60,1080,720)==0);
 Check(Presentation.Fit(2560,1600).Y==80 && Presentation.Fit(3440,1440).X==440 && Presentation.Fit(1920,1080).Y==0);
 var g=new Game();g._input=g;
 Host.Start(g);g.Step();
 Check(Globals.SpriteBatch.Text.Contains("CLASS PACK"));
 Globals.ready[0]=true;g.Step();Check(g._screens.Count==1);
 Globals.ready[1]=true;g.Step(4096,4096);
 Check(g._screens.Count==2 && Globals.SpriteBatch.Text.Contains("CHOOSE YOUR CLASS"));
 g.Step(32); Check(!Globals.ready[0] && g._screens.Count==1);
 Globals.ready[0]=Globals.ready[1]=true;g.Step();
 g.Connected_Pads[1]=false;g.Step();Check(g._screens.Count==1 && !Globals.ready[1]);
 g.Connected_Pads[1]=Globals.ready[0]=Globals.ready[1]=true;g.Step();
 g.Step(1073741824,4);g.Step(4096,4096);
 Check(g._screens.Count==2 && Globals.SpriteBatch.Text.Contains("PLAYER 5"));
 g.Step(2097152);Check(Globals.SpriteBatch.Text.Contains("RANDOM"));g.Step(4096);g.Step();
 var roles=(int[])AppDomain.CurrentDomain.GetData("MW.Classes");
 Check(roles[0]==1 && roles[1]==0 && roles[4]>=0 && roles[4]<7 && g._screens.Count==1 && ((LobbyScreen)g._screens[0]).Timer==180);
 g._screens[0]=new VictoryScreen();Globals.ready[0]=false;g.Step();
 Globals.ready[0]=true;g.Step();Check(g._screens.Count==2);g.Step(32);
 for(int i=0;i<8;i++) roles[i]=i%4;
 g._screens.Clear();g._screens.Add(new MyGameScreen());g.Step();
 var seen=new HashSet<string>();
 for(int i=0;i<8;i++){
 var p=Globals.players[i]=new Player{index=i};Host.Player(p);
 for(int tier=0;tier<3;tier++){
 var personal=new HashSet<string>();
 for(int roll=0;roll<(tier==1?12:8);roll++)Check(Host.Roll(i%4,tier,roll)==(roll<2?6*(i%4)+tier*2+roll:tier==1 && roll==2?24+i%4:-1));
 for(int j=0;j<180;j++){
 var gun=(WeaponData)Host.Drop(WeaponData.allWeapons[0],p,tier);
 if(gun.name!="Base"){personal.Add(gun.name);seen.Add(gun.name);}
 }
 Check(personal.Count==(tier==1?3:2));
 }}
 Check(seen.Count==28);
 var heavy=Globals.players[0];Check(Host.MaxHP(heavy)==150);
 var normal=Globals.players[2];roles[2]=4;
 normal.player_acc_x=3;Host.Player(normal);Check(normal.player_acc_x==3 && Host.MaxHP(normal)==100);
 for(int tier=0;tier<3;tier++)for(int j=0;j<12;j++)Check(Host.Roll(4,tier,j)==-1);
 var pick=new WeaponData{ammo=new Ammo{damage=5}};
 Check(((WeaponData)Host.Pick(pick,heavy)).ammo.damage==7 && ((WeaponData)Host.Pick(pick,normal)).ammo.damage==5);
 var guns=(object[])typeof(Host).GetField("guns",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null);
 var holy=(WeaponData)guns[27];Check(holy.texFileName=="HolyBelt" && holy.ammo.texFileName=="HolyOrb");
 Check(Host.IsBomb("HolyOrb","Boom - Bomb") && !Host.IsBomb("ScoutKnife","Boom - Bomb"));
 var cross=(WeaponData)guns[10];Check(cross.manyshot==7 && cross.rec_time==12 && cross.clipCapacity==44);
 foreach(int idx in new[]{13,15,20,23}){
    var test=new Launcher{data=(WeaponData)guns[idx],angle=.2f};
    Check((int)test.data.ammo.special==3 && Host.Terrain(10,test)==0);
    if(idx>=20){
        int rays=idx==20?16:32;
        Check(test.data.manyshot==rays);
        for(int j=1;j<=rays;j++)Check(Math.Abs(Host.Direction(0,test,j)-(.2+2*Math.PI*(j-1)/rays))<.00001);
    }
 }
 Check(Host.Terrain(34,new Launcher{data=(WeaponData)guns[1]})==90);
 roles[2]=2;
 var w=new Launcher{data=new WeaponData{name="Sticky Bomb"}};
 var timer=new FuseTimer();
 Check(!Host.Trigger(w));Host.Fuse(w,timer);w.shootsInClip--;
 Check(timer._time==int.MaxValue && w.shootsInClip==1 && !timer.repeat);
 Check(Host.Trigger(w) && timer._time==0 && w.shootsInClip==0 && !Host.Trigger(w));
 bool removed=false;timer.on_expire=w.Blast;timer.on_expire+=delegate{removed=true;};
 Host.Fuse(w,timer);Host.Disarm(w);timer.on_expire();
 Check(removed && !Host.Trigger(w));
 Check(Pads.Map(0)==4096 && Pads.Map(10)==512 && Pads.Axis(400)==0 && Pads.Axis(-32768)<-.99f);
 foreach(int key in new[]{4096,8192,4,8388608}){
 g.selected_index=0;g.buttons[0]=key;
 g.LinearVelocity=new Vector2(5,14);
 var p=Globals.players[1];
 int btn=key==8388608?4096:key;
 Check(Host.Jump(p,true,g,btn,g));
 Check(Host.Jump(p,false,g,btn,g));
 Check(g.LinearVelocity.X==5 && g.LinearVelocity.Y==-18.2f);
 Check(p.player_jump_impulse==0);Check(Host.Jump(p,true,g,btn,g) && p.player_jump_impulse==120);for(int j=0;j<299;j++)Host.Advance(p);
 Check(!Host.Jump(p,false,g,btn,g));
 Host.Advance(p);
 var ready=(int[])typeof(Host).GetField("pulse",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null);Check(ready[1]==36);
 Check(!Host.Jump(Globals.players[0],false,g,btn,g));
 }
 g.selected_index=3;
 Host.Tick(g,null);Globals.players[0]._hp=60;Host.Tick(g,null);Check(Globals.players[0]._hp==65);
 for(int k=0;k<60;k++) Host.Tick(g,null);
 Check(Globals.players[3]._hp==87);
 Globals.players[3]._hp=10;
 for(int k=0;k<300;k++) Host.Tick(g,null);
 Check(Globals.players[3]._hp==49);
 var batch=Globals.SpriteBatch;var art=typeof(Host).Assembly.GetType("PickerArt");var hud=Activator.CreateInstance(art,batch,Globals.font);var bars=typeof(Host).Assembly.GetType("Display").GetField("Bars");
 bars.SetValue(null,true);batch.boxes=0;art.GetMethod("Status").Invoke(hud,new object[]{4,new Vector2(40,80),50,100,0});Check(batch.boxes==3);
 bars.SetValue(null,false);batch.boxes=0;art.GetMethod("Status").Invoke(hud,new object[]{1,new Vector2(40,80),50,100,36});Check(batch.boxes==3);
 var a=Globals.players[0];var b=Globals.players[1];
 for(int i=0;i<8;i++)Globals.players[i].body=new Motion{Position=new Vector2(10+2*i,15)};
 Check(WeaponData.level1Wps[9].name=="Taser" && WeaponData.level1Wps[10].name=="Epee" && WeaponData.level2Wps[13].name=="Spear");
 roles[0]=5;Check(Host.MaxHP(a)==85 && Host.Blast(100,a)==80 && Host.Blast(100,b)==100);
 for(int t=0;t<3;t++){
    int belts=0;var unique=new HashSet<string>();
    for(int j=0;j<3000;j++){
        var item=(WeaponData)Host.Drop(new WeaponData{name="Regular"},a,t);
        if(item.type==2)belts++;
        roles[1]=6;var wild=(WeaponData)Host.Drop(new WeaponData{name="Regular"},b,t);
        unique.Add(wild.name);Check(wild.name!="Regular");
    }
    Check(Math.Abs(belts/3000.0-Host.BeltChance(t))<.05 && unique.Count==4);
 }
 var tool=new Launcher{player=a,data=(WeaponData)guns[48]};
 Check(tool.data.manyshot==0 && tool.data.clipCapacity==4);
 Globals.grid[12,16]=true;Host.Attack(tool);Check(!Host.Frozen(b));
 Globals.grid[12,16]=false;Host.Attack(tool);Check(Host.Frozen(b));
 for(int j=0;j<119;j++)Host.Advance(b);Check(Host.Frozen(b));Host.Advance(b);Check(!Host.Frozen(b));
 b.hp=100;tool.data=(WeaponData)guns[49];Host.Attack(tool);Check(b.hp==45 && a.body.LinearVelocity.X==23);
 tool.data=(WeaponData)guns[50];Host.Attack(tool);Check(b.hp==15);Host.Attack(tool);Check(b.hp==0 && tool.kills==1);
 Check(((WeaponData)guns[46]).ammo.damage==36 && ((WeaponData)guns[39]).clipCapacity==10 && ((WeaponData)guns[44]).clipCapacity==8);
 foreach(int idx in new[]{37,41,44})Check(((WeaponData)guns[idx]).exitSpeed==39);
 Check(((WeaponData)guns[28]).ammo.damage==28 && ((WeaponData)guns[35]).ammo.damage==149);
 var baseline=new WeaponData{ammo=new Ammo{damage=30}};
 object boxed=baseline;Check(((WeaponData)Host.Equip(boxed,3)).ammo.damage==36 && ((WeaponData)boxed).ammo.damage==30);
 roles[1]=3;Check(Math.Abs(Host.Rise(28,b)*Host.Rise(28,b)/784-1.2)<.00001 && Host.Rise(28,a)==28);
 Check(Host.Pierces(new Launcher{ammo_data=new Ammo{special=(Special)3}}) && !Host.Pierces(new Launcher()));
 batch.boxes=0;art.GetMethod("Sight").Invoke(hud,new object[]{new Vector2(40,80),0f});Check(batch.boxes>70);
 Check(Math.Abs(Host.BlastRadius(4,new Launcher{data=(WeaponData)guns[47]})-Math.Sqrt(32))<.001);
 Check(Math.Abs(Host.EffectRadius("Black Hole")*Host.EffectRadius("Time Out")-162)<.001);
 b.hp=100;tool.data=(WeaponData)guns[47];Host.OddBlast(tool,new {position=new Vector2(0,15)});Check(Host.stun[1]==84 && Host.stun[2]==0);
 Console.WriteLine("PASS 51 weapons, pools, stun, melee, class mechanics, HUD");
 }
}
class MyGameScreen{}
