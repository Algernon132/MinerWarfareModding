using System;
using Microsoft.Xna.Framework.Input;
namespace Microsoft.Xna.Framework.Input {
    public enum PadIndex {One,Two,Three,Four}
    public enum Buttons {None}
    public struct Stick {public float x,y; public Stick(float a,float b){x=a;y=b;}}
    public struct State {
        public bool IsConnected {get;set;}
        public int mask;
        public float x,y,r;
        public State(Stick left,Stick right,float lt,float rt,params Buttons[] keys):this(){
            IsConnected=true;x=left.x;y=right.y;r=rt;mask=(int)keys[0];
        }
    }
    public static class GamePad {
        public static State GetState(PadIndex i){return new State{IsConnected=i==PadIndex.One};}
    }
}
class PadTest {
    static void Main(){
        var native=GamePad.GetState(PadIndex.One);
        if(((State)Host.Pad(0,native)).mask!=0)throw new Exception("Native pad overwritten");
        var s=(State)Host.Pad(1,new State());
        if(!s.IsConnected || s.x<.99f || s.y<.99f || s.r!=1 || s.mask!=(4096|512))throw new Exception("Input mapping");
        if(((State)Host.Pad(2,new State())).IsConnected)throw new Exception("Duplicate");
        Console.WriteLine("PASS simulated DualSense, native pad, axes, trigger, Cross, R1");
    }
}
