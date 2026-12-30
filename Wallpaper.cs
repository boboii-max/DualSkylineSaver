using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace DualSkylineSaver;

internal static partial class Desktop
{
    // Explorer on recent Windows 11 builds uses three siblings under Progman:
    // the icon layer, this window, and the shell's own opaque WorkerW bitmap.
    internal readonly record struct Host(nint Progman,nint Worker,nint View,nint ViewParent,bool Raised=false) {
        public nint Parent=>Raised?Progman:Worker;
        public nint IconLayer=>Raised?View:0;
        public bool IsCurrent=>Saver.IsWindow(Progman) && Saver.IsWindow(Worker) &&
            Saver.IsWindow(View) && GetParent(View)==ViewParent && (!Raised || GetParent(Worker)==Progman);
        public bool Attached(nint hwnd)=>IsCurrent && GetParent(hwnd)==Parent;
    }
    delegate bool EnumProc(nint hwnd,nint param);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern nint FindWindowEx(nint parent,nint after,string name,string? caption);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc visit,nint param);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern nint SendMessageTimeout(nint h,uint msg,nint w,nint l,uint flags,uint ms,out nint result);
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint action,uint p,out int data,uint flags);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int WindowStyle(nint hwnd,int index);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(nint hwnd,uint key,byte alpha,uint flags);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd,nint after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern nint GetWindow(nint hwnd,uint command);
    [DllImport("user32.dll")] static extern nint GetParent(nint hwnd);
    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(nint hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(nint hwnd,int id);

    public static bool IsSaving()=>SystemParametersInfo(0x72,0,out int running,0) && running!=0;
    public static bool IsLockOverlayActive()
    {
        if(!Mutex.TryOpenExisting(@"Local\DualSkylineLockActive",out var existing)) return false;
        existing.Dispose();
        return true;
    }
    static int launching;
    public static void StartSaver()
    {
        string? path=Environment.ProcessPath;
        if(string.IsNullOrEmpty(path) || Interlocked.CompareExchange(ref launching,1,0)!=0) return;
        _=Task.Run(async ()=>{
            try {
                using var child=System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo(path,"/s --lock"){UseShellExecute=false});
                if(child!=null) await child.WaitForExitAsync().ConfigureAwait(false);
            } catch(Exception ex) {
                System.Diagnostics.Trace.WriteLine(ex);
            } finally { Interlocked.Exchange(ref launching,0); }
        });
    }

    public static Host FindHost()
    {
        nint prog=FindWindowEx(0,0,"Progman",null);
        if(prog==0) return default;
        GetWindowThreadProcessId(prog,out uint shell);
        SendMessageTimeout(prog,0x052c,0xD,1,2,500,out _); // SMTO_ABORTIFHUNG
        nint view=FindWindowEx(prog,0,"SHELLDLL_DefView",null);
        nint worker=FindWindowEx(prog,0,"WorkerW",null);
        if(view!=0 && worker!=0) return new(prog,worker,view,prog,true);
        if((WindowStyle(prog,-20)&0x00200000)!=0) return default; // raised host still starting
        Host result=default;
        EnumWindows((wnd,_)=>{
            nint icons=FindWindowEx(wnd,0,"SHELLDLL_DefView",null);
            if(icons==0) return true;
            GetWindowThreadProcessId(wnd,out uint pid);
            if(pid!=shell) return true;
            nint sibling=FindWindowEx(0,wnd,"WorkerW",null);
            if(sibling!=0 && GetWindowThreadProcessId(sibling,out pid)!=0 && pid==shell &&
                FindWindowEx(sibling,0,"SHELLDLL_DefView",null)==0 && IsWindowVisible(sibling))
                result=new(prog,sibling,icons,wnd);
            return result.Parent==0;
        },0);
        return result;
    }
    public static bool NeedsReorder(nint hwnd,Host host)=>
        host.Raised && GetWindow(hwnd,3)!=host.IconLayer; // GW_HWNDPREV
    public static bool Place(nint hwnd,Host host,Size size,bool useDib)
    {
        if(GetParent(hwnd)!=host.Parent) return false;
        if(useDib && host.Raised && !SetLayeredWindowAttributes(hwnd,0,255,2)) return false;
        return SetWindowPos(hwnd,host.IconLayer,0,0,size.Width,size.Height,0x10|0x40);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Header {
        public uint Size;
        public int Width,Height;
        public ushort Planes,Bits;
        public uint Compression,Bytes;
        public int DpiX,DpiY;
        public uint Used,Important;
    }
    [DllImport("gdi32.dll")] static extern int SetStretchBltMode(nint dc,int mode);
    [DllImport("gdi32.dll")] static extern unsafe int StretchDIBits(nint dc,int x,int y,int w,int h,
        int sx,int sy,int sw,int sh,int* pixels,ref Header header,uint usage,uint op);
    // COLORONCOLOR preserves the pixel grid on the persistent DIB and snapshots.
    public static unsafe bool Paint(Graphics g,Scene scene,Size size)
    {
        var dest=Program.Cover(size,scene is LockScene);
        var header=new Header {Size=40,Width=Scene.W,Height=-Scene.H,Planes=1,Bits=32};
        nint dc=g.GetHdc();
        try {
            int old=SetStretchBltMode(dc,3); // COLORONCOLOR
            int lines;
            fixed(int* p=scene.Pixels)
                lines=StretchDIBits(dc,dest.X,dest.Y,dest.Width,dest.Height,0,0,Scene.W,Scene.H,p,ref header,0,0xcc0020);
            if(old!=0) SetStretchBltMode(dc,old);
            return lines!=0 && lines!=-1;
        } finally { g.ReleaseHdc(dc); }
    }
}

internal sealed partial class Saver
{
    const int LockHotkey=0x4371;
    static readonly Guid ConsoleDisplayState=new("6fe69556-704a-47a0-8f24-c28d936fda47");
    [DllImport("user32.dll")] static extern nint RegisterPowerSettingNotification(nint recipient,in Guid setting,uint flags);
    [DllImport("user32.dll")] static extern bool UnregisterPowerSettingNotification(nint registration);

    readonly bool wallpaper,useDib;
    readonly Desktop.Host host;
    Rectangle desktopBounds;
    bool suspended=true,registered,displayOff;
    volatile bool locked,disconnected,layoutDirty;
    nint powerNotification;
    double lastMs,animatedMs,checkAt;

    internal bool PlacementFailed { get; private set; }
    internal bool NeedsDib=>wallpaper && fallback && !useDib;
    bool Unavailable=>locked || disconnected || displayOff;

    void StartWallpaper()
    {
        SystemEvents.SessionSwitch+=SessionChanged;
        SystemEvents.DisplaySettingsChanged+=LayoutChanged;
        powerNotification=RegisterPowerSettingNotification(Handle,ConsoleDisplayState,0);
        registered=Desktop.RegisterHotKey(Handle,LockHotkey,0x4003,0x4C);
        RefreshLayout();
    }

    void LayoutChanged(object? sender,EventArgs e)=>layoutDirty=true;
    void RefreshLayout()
    {
        layoutDirty=false;
        var next=SystemInformation.VirtualScreen;
        if(!desktopBounds.IsEmpty && next.Size!=desktopBounds.Size) scene=Scene.Create(prefs.Spaceport,next.Size);
        desktopBounds=next;
        Bounds=new Rectangle(Point.Empty,next.Size);
        SetMonitor();
        PlacementFailed=!Desktop.Place(Handle,host,next.Size,useDib);
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if(wallpaper) layoutDirty=true;
    }

    void SessionChanged(object sender,SessionSwitchEventArgs e)
    {
        switch(e.Reason) {
            case SessionSwitchReason.SessionLock: locked=true; break;
            case SessionSwitchReason.SessionUnlock: locked=false; break;
            case SessionSwitchReason.RemoteDisconnect:
            case SessionSwitchReason.ConsoleDisconnect: disconnected=true; break;
            case SessionSwitchReason.RemoteConnect:
            case SessionSwitchReason.ConsoleConnect: disconnected=false; break;
            default: return;
        }
        try { BeginInvoke((Action)Recheck); }
        catch(InvalidOperationException) { } // Explorer destroyed this child.
    }

    void Recheck()
    {
        if(!timer.IsRunning || IsDisposed || Disposing) return;
        lastMs=checkAt=due=0;
        wake.Change(1,Timeout.Infinite);
    }

    bool Idle(double ms)
    {
        if(!Unavailable && !NeedsDib && !PlacementFailed && (ms>=checkAt || layoutDirty)) {
            checkAt=ms+500;
            if(layoutDirty || Desktop.NeedsReorder(Handle,host) ||
               SystemInformation.VirtualScreen!=desktopBounds || ClientSize!=desktopBounds.Size)
                RefreshLayout();
            suspended=Desktop.IsSaving() || Desktop.IsLockOverlayActive() || Desktop.AllScreensCovered();
        }
        if(Unavailable || suspended || NeedsDib || PlacementFailed) {
            lastMs=due=0;
            wake.Change(500,Timeout.Infinite);
            return true;
        }
        if(lastMs!=0) animatedMs+=Math.Min(250,ms-lastMs);
        lastMs=ms;
        return false;
    }

    void StopWallpaper()
    {
        if(registered && IsHandleCreated) Desktop.UnregisterHotKey(Handle,LockHotkey);
        registered=false;
        if(powerNotification!=0) UnregisterPowerSettingNotification(powerNotification);
        powerNotification=0;
        SystemEvents.SessionSwitch-=SessionChanged;
        SystemEvents.DisplaySettingsChanged-=LayoutChanged;
    }

    protected override void WndProc(ref Message m)
    {
        if(wallpaper) {
            if(m.Msg==0x84) { m.Result=-1; return; } // HTTRANSPARENT
            if(m.Msg is 0x7e or 0x2e0 or 0x2e3) layoutDirty=true;
            if(m.Msg==0x218 && m.WParam==0x8013 && m.LParam!=0 &&
               Marshal.PtrToStructure<Guid>(m.LParam)==ConsoleDisplayState &&
               Marshal.ReadInt32(m.LParam,16)==4) {
                // POWERBROADCAST_SETTING contains a GUID, DWORD length, then DWORD state.
                displayOff=Marshal.ReadInt32(m.LParam,20)==0;
                Recheck();
                m.Result=1;
                return;
            }
            if(m.Msg==0x312 && m.WParam==LockHotkey) {
                if(!Unavailable && !Desktop.IsSaving() && !Desktop.IsLockOverlayActive()) Desktop.StartSaver();
                return;
            }
        }
        base.WndProc(ref m);
    }
}
