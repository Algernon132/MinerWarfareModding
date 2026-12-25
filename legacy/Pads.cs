using System;
using System.Reflection;
using System.Runtime.InteropServices;

public static class Pads
{
    const CallingConvention C=CallingConvention.Cdecl;
    [DllImport("SDL2.dll",CallingConvention=C)] static extern int SDL_InitSubSystem(uint flags);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern int SDL_SetHint(string name,string value);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern int SDL_NumJoysticks();
    [DllImport("SDL2.dll",CallingConvention=C)] static extern int SDL_JoystickGetDeviceInstanceID(int index);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern int SDL_GameControllerTypeForIndex(int index);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern IntPtr SDL_GameControllerOpen(int index);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern void SDL_GameControllerClose(IntPtr pad);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern int SDL_GameControllerGetAttached(IntPtr pad);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern void SDL_GameControllerUpdate();
    [DllImport("SDL2.dll",CallingConvention=C)] static extern short SDL_GameControllerGetAxis(IntPtr pad,int axis);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern byte SDL_GameControllerGetButton(IntPtr pad,int button);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern int SDL_GameControllerEventState(int state);
    [DllImport("SDL2.dll",CallingConvention=C)] static extern int SDL_JoystickEventState(int state);
    static readonly IntPtr[] handles=new IntPtr[4];
    static readonly int[] ids={-1,-1,-1,-1};
    static readonly int[] masks={4096,8192,16384,32768,32,0,16,64,128,256,512,1,2,4,8};
    static bool initialized,failed;
    static int scan;
    static ConstructorInfo ctor;
    static Type vector,button;
    static PropertyInfo connected;
    static MethodInfo nativeRead;
    static bool Native(int slot){
        if(nativeRead==null)return false;
        object index=Enum.ToObject(nativeRead.GetParameters()[0].ParameterType,slot);
        return (bool)connected.GetValue(nativeRead.Invoke(null,new[]{index}),null);
    }
    static void Scan()
    {
        for(int i=0;i<4;i++)if(handles[i]!=IntPtr.Zero && (SDL_GameControllerGetAttached(handles[i])==0 || Native(i))){
            SDL_GameControllerClose(handles[i]);handles[i]=IntPtr.Zero;ids[i]=-1;
            Host.Log("DualSense disconnected P"+(i+1));
        }
        for(int i=0;i<SDL_NumJoysticks();i++){
            if(SDL_GameControllerTypeForIndex(i)!=7)continue; // SDL_CONTROLLER_TYPE_PS5
            int id=SDL_JoystickGetDeviceInstanceID(i);
            if(id<0 || Array.IndexOf(ids,id)>=0)continue;
            int slot=0;
            while(slot<4 && (ids[slot]>=0 || Native(slot)))slot++;
            if(slot==4)break;
            IntPtr pad=SDL_GameControllerOpen(i);
            if(pad==IntPtr.Zero)continue;
            ids[slot]=id;handles[slot]=pad;
            Host.Log("DualSense detected, controller "+(slot+1));
        }
    }
    static readonly bool[] supplied=new bool[4];
    public static bool Connected(bool native,int slot){return native || supplied[slot];}
    public static float Axis(int raw){
        float v=Math.Max(-1f,raw/32767f);
        return Math.Abs(v)<=.18f?0f:Math.Sign(v)*(Math.Abs(v)-.18f)/.82f;
    }
    public static int Map(int b){return masks[b];}
    public static object Read(int slot,object state)
    {
        supplied[slot]=false;
        if(failed)return state;
        try{
            if(!initialized){
                Type t=state.GetType();
                var padType=t.Assembly.GetType("Microsoft.Xna.Framework.Input.GamePad");
                if(padType!=null)nativeRead=Array.Find(padType.GetMethods(),m=>m.Name=="GetState" && m.GetParameters().Length==1);
                connected=t.GetProperty("IsConnected");
                ctor=Array.Find(t.GetConstructors(),x=>x.GetParameters().Length==5 && x.GetParameters()[4].ParameterType.IsArray);
                vector=ctor.GetParameters()[0].ParameterType;
                button=ctor.GetParameters()[4].ParameterType.GetElementType();
                SDL_SetHint("SDL_JOYSTICK_HIDAPI_PS5","1");
                if(SDL_InitSubSystem(0x2000)!=0)throw new Exception("SDL controller init failed");
                SDL_GameControllerEventState(0);SDL_JoystickEventState(0);
                initialized=true;Host.Log("SDL DualSense input ready");
            }
            if(slot==0 || scan==0){
                SDL_GameControllerUpdate();
                if(scan++%30==0)Scan();
            }
            // A native XInput controller at the same index takes priority.
            IntPtr h=handles[slot];
            if(h==IntPtr.Zero || (bool)connected.GetValue(state,null) || SDL_GameControllerGetAttached(h)==0)return state;
            Func<int,float> axis=i=>Axis(SDL_GameControllerGetAxis(h,i));
            object left=Activator.CreateInstance(vector,axis(0),-axis(1));
            object right=Activator.CreateInstance(vector,axis(2),-axis(3));
            int mask=0;
            for(int i=0;i<masks.Length;i++)if(SDL_GameControllerGetButton(h,i)!=0)mask|=masks[i];
            var keys=Array.CreateInstance(button,1);
            keys.SetValue(Enum.ToObject(button,mask),0);
            var result=ctor.Invoke(new object[]{left,right,Math.Max(0f,SDL_GameControllerGetAxis(h,4)/32767f),Math.Max(0f,SDL_GameControllerGetAxis(h,5)/32767f),keys});
            supplied[slot]=true;
            return result;
        }catch(Exception e){failed=true;Host.Log("DualSense fallback to XNA "+e);return state;}
    }
}
