using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
class Launch
{
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    static extern int MessageBox(IntPtr owner,string message,string title,uint flags);
    static void Extract(string dir)
    {
        using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("game.gz"))
        using(var r=new BinaryReader(new GZipStream(raw,CompressionMode.Decompress)))
        {
            int count=r.ReadInt32();
            if(count<1 || count>1000) throw new InvalidDataException();
            for(int i=0;i<count;i++)
            {
                string name=Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
                string path=Path.GetFullPath(Path.Combine(dir,name));
                if(!path.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.Ordinal)) throw new InvalidDataException(name);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                int length=r.ReadInt32();
                if(length<0 || length>32000000)throw new InvalidDataException(name);
                byte[] data=r.ReadBytes(length);
                if(data.Length!=length)throw new EndOfStreamException(name);
                using(var stream=File.Open(path,FileMode.CreateNew,FileAccess.Write))stream.Write(data,0,data.Length);
            }
        }
    }
    [STAThread]
    static int Main(string[] args)
    {
        string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MinerWarfareLegacy");
        string dir=Path.Combine(root,"run-"+Guid.NewGuid().ToString("N"));
        bool verify=args.Length==1 && args[0]=="--extract";
        try
        {
            Directory.CreateDirectory(dir);
            int mode=0;
            if(!verify){
                Display.Log("=== Legacy Class Pack 9 launcher ===");
                mode=Display.Choose();
                if(mode<0)return 0;
            }
            Extract(dir);
            if(verify){Console.WriteLine(dir);return 0;}
            var start=new ProcessStartInfo(Path.Combine(dir,"Miner Warfare.exe"));
            start.WorkingDirectory=dir;
            start.UseShellExecute=false;
            start.EnvironmentVariables["MW_EXPANDED"]=Display.Expanded?"1":"0";
            start.EnvironmentVariables["MW_BARS"]=Display.Bars?"1":"0";
            start.EnvironmentVariables["MW_LEGACY_DISPLAY"]=mode.ToString();
            Display.Log("Extraction complete. Starting game");
            using(var game=Process.Start(start)){
                game.WaitForExit(); Display.Log("Exit code "+game.ExitCode);
                if(game.ExitCode!=0)throw new Exception("Game exited with code "+game.ExitCode+". Check XNA Framework 4.0 and .NET Framework 4.x.");
            }
            return 0;
        }
        catch(Exception e)
        {
            if(verify){Console.Error.WriteLine(e);return 1;}
            try {File.AppendAllText(Path.Combine(root,"Legacy.log"),e+Environment.NewLine);}catch(IOException){}catch(UnauthorizedAccessException){}
            MessageBox(IntPtr.Zero,e.Message+"\n\nLog folder: "+root,"Miner Warfare Legacy",16);
            return 1;
        }
        finally
        {
            if(!verify && Directory.Exists(dir))try{Directory.Delete(dir,true);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
