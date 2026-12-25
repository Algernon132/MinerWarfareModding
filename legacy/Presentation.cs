using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

public static class Presentation
{
    static object device,target,batch,dest,white,black;
    static MethodInfo bind,clear,begin,draw,end;
    static object[] settings;
    static Rectangle area;
    static bool active;
    public static Rectangle Fit(int w,int h){
        int k=Math.Min(w/16,h/9);
        return new Rectangle((w-16*k)/2,(h-9*k)/2,16*k,9*k);
    }
    static object Get(object o,string n){return o.GetType().GetProperty(n).GetValue(o,null);}
    static object Static(Type t,string n){
        var p=t.GetProperty(n);
        return p!=null?p.GetValue(null,null):t.GetField(n).GetValue(null);
    }
    public static int Map(int x,int origin,int length,int units){
        return Math.Max(0,Math.Min(units-1,(int)Math.Round((x-origin)*(double)units/length)));
    }
    public static int X(int x){return active?Map(x,area.X,area.Width,1280):x;}
    public static int Y(int y){return active?Map(y,area.Y,area.Height,720):y;}
    public static int OutX(int x){return active?area.X+(int)Math.Round(x*area.Width/1280.0):x;}
    public static int OutY(int y){return active?area.Y+(int)Math.Round(y*area.Height/720.0):y;}
    public static int Width(int actual){return active?1280:actual;}
    public static int Height(int actual){return active?720:actual;}
    public static void Configure(object game,object manager,Form form,Rectangle bounds,bool exclusive){
        device=Get(game,"GraphicsDevice");
        Type d=device.GetType();
        Func<string,Type> gfx=n=>d.Assembly.GetType("Microsoft.Xna.Framework.Graphics."+n,true);
        Type rt=gfx("RenderTarget2D"), sb=gfx("SpriteBatch");
        bind=d.GetMethod("SetRenderTarget",new[]{rt});
        draw=Array.Find(sb.GetMethods(),m=>m.Name=="Draw" && m.GetParameters().Length==3 && m.GetParameters()[1].ParameterType.Name=="Rectangle");
        Type rect=draw.GetParameters()[1].ParameterType,color=draw.GetParameters()[2].ParameterType;
        clear=d.GetMethod("Clear",new[]{color});
        begin=Array.Find(sb.GetMethods(),m=>m.Name=="Begin" && m.GetParameters().Length==5);
        end=sb.GetMethod("End",Type.EmptyTypes);
        if(bind==null || begin==null || clear==null || end==null)throw new MissingMethodException("XNA presentation methods");
        white=Static(color,"White");black=Static(color,"Black");
        settings=new object[]{Enum.ToObject(gfx("SpriteSortMode"),0),Static(gfx("BlendState"),"Opaque"),Static(gfx("SamplerState"),"PointClamp"),null,null};
        var t=manager.GetType();
        Action<string,object> set=(n,v)=>t.GetProperty(n).SetValue(manager,v,null);
        Action apply=()=>t.GetMethod("ApplyChanges",Type.EmptyTypes).Invoke(manager,null);
        try {
            set("PreferMultiSampling",false);
            set("PreferredBackBufferWidth",bounds.Width);
            set("PreferredBackBufferHeight",bounds.Height);
            set("IsFullScreen",exclusive);
            apply();
            if(!exclusive){
                form.WindowState=FormWindowState.Normal;
                form.FormBorderStyle=FormBorderStyle.None;
                form.Bounds=bounds;
            }
            device=Get(game,"GraphicsDevice");
            var pp=Get(device,"PresentationParameters");
            int w=(int)Get(pp,"BackBufferWidth"),h=(int)Get(pp,"BackBufferHeight");
            area=Fit(w,h);
            dest=Activator.CreateInstance(rect,area.X,area.Y,area.Width,area.Height);
            target=Activator.CreateInstance(rt,device,1280,720);
            batch=Activator.CreateInstance(sb,device);
            active=true;
            Host.Log("Point scaling "+w+"x"+h+" play area "+area);
        }catch{
            active=false;
            set("IsFullScreen",false);set("PreferredBackBufferWidth",1280);set("PreferredBackBufferHeight",720);
            form.FormBorderStyle=FormBorderStyle.FixedSingle;apply();throw;
        }
    }
    public static object LogicalViewport(object viewport){
        if(!active)return viewport;
        return Activator.CreateInstance(viewport.GetType(),0,0,1280,720);
    }
    public static void Scene(){
        if(active)bind.Invoke(device,new[]{target});
    }
    public static void Finish(){
        if(!active)return;
        bind.Invoke(device,new object[]{null});
        clear.Invoke(device,new[]{black});
        begin.Invoke(batch,settings);
        draw.Invoke(batch,new[]{target,dest,white});
        end.Invoke(batch,null);
    }
}
