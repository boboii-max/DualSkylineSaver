using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text.Json;

namespace DualSkylineSaver;

internal sealed record Preferences(int Clock=1,bool TwelveHour=false,bool Seconds=true,double Speed=1,bool Spaceport=true)
{
    static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DualSkylineSaver","config.json");
    public static Preferences Load()
    {
        try {
            var p=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PathName));
            if(p is {Clock:>=0 and <=2,Speed:.5 or 1 or 1.5}) return p;
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException) {}
        return new();
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
        string tmp=PathName+Guid.NewGuid()+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(this));
        File.Move(tmp,PathName,true);
    }
}

internal static class Program
{
    sealed record Owner(nint Handle) : IWin32Window;
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var prefs=Preferences.Load();
        var arg=(args.FirstOrDefault()??"/s").ToLowerInvariant().Split(':',2);
        int themeIndex=Array.IndexOf(args,"--theme");
        if(themeIndex>=0) {
            string? value=args.ElementAtOrDefault(themeIndex+1)?.ToLowerInvariant();
            if(value is not ("sunset" or "lock")) return 2;
            bool spaceport=value=="lock";
            prefs=prefs with {Spaceport=spaceport,Clock=spaceport?1:0};
        }
        if(args.Contains("--no-clock")) prefs=prefs with {Clock=2};
        if(arg[0]=="--wallpaper") {
            using var unique=new Mutex(false,@"Local\DualSkylineWallpaper",out bool first);
            if(!first) return 0;
            bool port=themeIndex>=0 && prefs.Spaceport;
            int wallClock=args.Contains("--no-clock")?2:(port?1:0);
            var background=prefs with {Spaceport=port,Clock=wallClock};
            using var host=new WallpaperHost(background);
            Application.Run(host);
            return 0;
        }
        if(arg[0]=="--snapshot" && args.Length>=2) {
            double Read(string flag,double fallback) {
                int i=Array.IndexOf(args,flag);
                return i>=0 && i+1<args.Length && double.TryParse(args[i+1],CultureInfo.InvariantCulture,out double d)?d:fallback;
            }
            int w=(int)Read("--width",2160), h=(int)Read("--height",1920);
            if(w<16 || h<16 || (long)w*h>64000000) return 2;
            using var frame=new Bitmap(w,h,prefs.Clock==2?PixelFormat.Format32bppRgb:PixelFormat.Format32bppPArgb);
            using var clock=new Clock(prefs);
            clock.Update(ClockArea(frame.Size,prefs.Clock),DateTime.Now);
            var scene=Scene.Create(prefs.Spaceport,frame.Size);
            scene.Render(Math.Max(0,Read("--time",1)));
            using(var g=Graphics.FromImage(frame)) {
                if(prefs.Clock!=2 || !Desktop.Paint(g,scene,frame.Size)) Paint(g,scene,clock,frame.Size);
            }
            frame.Save(args[1],ImageFormat.Png);
            return 0;
        }
        if(arg[0]=="--bench" && args.Length>=2) {
            var scene=Scene.Create(prefs.Spaceport);
            for(int i=0;i<300;i++) scene.Render(i/60d);
            var timer=Stopwatch.StartNew();
            const int count=1200;
            for(int i=0;i<count;i++) scene.Render(i/60d);
            timer.Stop();
            File.WriteAllText(args[1],$"720x640 CPU scene, {count} frames, {timer.Elapsed.TotalMilliseconds/count:F3} ms/frame (excludes presentation).");
            return 0;
        }
        string? owner=arg.ElementAtOrDefault(1)??args.ElementAtOrDefault(1);
        nint.TryParse(owner,out nint hwnd);
        bool lockOnExit=args.Contains("--lock");
        switch(arg[0].TrimStart('/','-')) {
            case "s":
                if(lockOnExit) {
                    using var active=new Mutex(false,@"Local\DualSkylineLockActive",out bool firstLock);
                    if(!firstLock) return 0;
                    Application.Run(new Saver(prefs,lockOnExit:true));
                } else Application.Run(new Saver(prefs));
                break;
            case "p":
                if(hwnd==0 || !Saver.IsWindow(hwnd)) return 2;
                Application.Run(new Saver(prefs,hwnd));
                break;
            case "c":
                using(var settings=new Settings(prefs)) {
                    if(hwnd!=0 && Saver.IsWindow(hwnd)) {
                        settings.ShowDialog(new Owner(hwnd));
                    } else settings.ShowDialog();
                }
                break;
            default: return 2;
        }
        return 0;
    }
    public static Rectangle ClockArea(Size size,int clock)
    {
        // A snapshot has no monitor metadata. Infer the standard single/paired formats.
        double ratio=size.Width/(double)size.Height;
        bool pair=ratio is >=1.0 and <=1.3 or >=2.7;
        if(!pair) return new Rectangle(Point.Empty,size);
        return new Rectangle(clock==0?size.Width/2:0,0,size.Width/2,size.Height);
    }
    public static Rectangle Cover(Size size,bool port)
    {
        double scale=Math.Max(size.Width/(double)Scene.W,size.Height/(double)Scene.H);
        int w=(int)Math.Round(Scene.W*scale),h=(int)Math.Round(Scene.H*scale);
        double anchorX=port?.52:.68;
        double anchorY=port?.94:Math.Min(.62,250*scale/Math.Max(1,h-size.Height));
        return new Rectangle((int)Math.Round((size.Width-w)*anchorX),(int)Math.Round((size.Height-h)*anchorY),w,h);
    }
    public static unsafe void Paint(Graphics g, Scene scene, Clock clock, Size size)
    {
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.CompositingMode=CompositingMode.SourceCopy;
        fixed(int* p=scene.Pixels) {
            using var b=new Bitmap(Scene.W,Scene.H,Scene.W*4,PixelFormat.Format32bppPArgb,(nint)p);
            g.DrawImage(b,Cover(size,scene is LockScene),0,0,Scene.W,Scene.H,GraphicsUnit.Pixel);
        }
        g.CompositingMode=CompositingMode.SourceOver;
        if(clock.Image is not null) g.DrawImageUnscaled(clock.Image,clock.Bounds.Location);
    }
}





