using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;

internal static class Display
{
    public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinerWarfareLegacy");
    public static readonly string LogPath=Path.Combine(Root,"Legacy.log");
    static readonly string Config=Path.Combine(Root,"Display.txt");
    static readonly string[] Modes={"Windowed","Fullscreen","Borderless windowed"};
    public static void Log(string text)
    {
        try {
            Directory.CreateDirectory(Root);
            File.AppendAllText(LogPath,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+"  "+text+Environment.NewLine);
        } catch(IOException){} catch(UnauthorizedAccessException){}
    }
    public static int Choose()
    {
        Application.EnableVisualStyles();
        using(var f=new Form())
        {
            f.Text="Miner Warfare Legacy  |  Class Pack 3";
            f.StartPosition=FormStartPosition.CenterScreen;
            f.FormBorderStyle=FormBorderStyle.FixedDialog;
            f.MaximizeBox=false;
            f.ClientSize=new Size(420,262);
            f.AutoScaleMode=AutoScaleMode.Dpi;
            f.AutoScaleDimensions=new SizeF(96,96);
            f.BackColor=Color.FromArgb(36,26,22);
            f.ForeColor=Color.WhiteSmoke;
            f.Font=new Font("Segoe UI",10);
            f.Controls.Add(new Label{Text="GRAPHICS",Location=new Point(24,18),Size=new Size(360,29),ForeColor=Color.Gold,Font=new Font("Segoe UI",14,FontStyle.Bold)});
            int last=0;
            try {if(File.Exists(Config))int.TryParse(File.ReadAllText(Config),out last);}catch(IOException){}
            var options=new RadioButton[3];
            for(int i=0;i<3;i++)
            {
                options[i]=new RadioButton{Text=Modes[i],Location=new Point(26,54+31*i),AutoSize=true,Checked=i==(last>=0 && last<3?last:0)};
                f.Controls.Add(options[i]);
            }
            f.Controls.Add(new Label{Text="Ready up in the lobby to choose your class.",Location=new Point(24,158),Size=new Size(380,30)});
            var logs=new Button{Text="Open log",Location=new Point(24,199),Size=new Size(122,40),ForeColor=Color.Black,BackColor=Color.Wheat};
            logs.Click+=delegate{Process.Start("notepad.exe","\""+LogPath+"\"");};
            f.Controls.Add(logs);
            var play=new Button{Text="Play",Location=new Point(246,199),Size=new Size(150,40),DialogResult=DialogResult.OK,ForeColor=Color.Black,BackColor=Color.Gold};
            f.Controls.Add(play);
            f.AcceptButton=play;
            if(f.ShowDialog()!=DialogResult.OK)return -1;
            int mode=Array.FindIndex(options,x=>x.Checked);
            try{File.WriteAllText(Config,mode.ToString());}catch(IOException e){Log(e.Message);}
            Log("Selected "+Modes[mode]);
            return mode;
        }
    }
    public static void Apply(object game)
    {
        string mode=Environment.GetEnvironmentVariable("MW_LEGACY_DISPLAY");
        if(mode==null)return;
        var window=game.GetType().GetProperty("Window").GetValue(game,null);
        var handle=(IntPtr)window.GetType().GetProperty("Handle").GetValue(window,null);
        var form=Control.FromHandle(handle) as Form;
        if(form==null)throw new InvalidOperationException("XNA window unavailable");
        form.Text="Miner Warfare Legacy | Class Pack 3";
        var g=game.GetType().GetField("_graphics",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance).GetValue(game);
        var full=g.GetType().GetProperty("IsFullScreen");
        if(mode=="1" && !(bool)full.GetValue(g,null))
            g.GetType().GetMethod("ToggleFullScreen",Type.EmptyTypes).Invoke(g,null);
        if(mode=="2")
        {
            var bounds=Screen.FromHandle(handle).Bounds;
            form.WindowState=FormWindowState.Normal;
            form.FormBorderStyle=FormBorderStyle.None;
            form.Bounds=bounds;
        }
        Log("Display applied. Fullscreen="+full.GetValue(g,null)+" border="+form.FormBorderStyle+" client="+form.ClientSize);
    }
}
