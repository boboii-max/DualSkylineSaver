using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DualSkylineSaver;

internal sealed partial class Saver : Form
{
    [DllImport("user32.dll")] static extern bool GetClientRect(nint hwnd,out Rectangle rect);
    [DllImport("user32.dll")] static extern nint SetParent(nint child,nint parent);
    [DllImport("user32.dll")] internal static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] static extern bool LockWorkStation();
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
    Scene scene;
    readonly Clock clock;
    readonly Preferences prefs;
    readonly nint parent;
    readonly bool lockOnExit;
    readonly Stopwatch timer=new();
    readonly System.Threading.Timer wake;
    Display? display;
    Desktop.DibBuffer? dib;
    System.Windows.Forms.Timer? exitTimer;
    int failures;
    bool fallback,hidden,period,exiting;
    Point origin;
    double due;
    Rectangle monitor;
    public Saver(Preferences p,nint parent=0,Desktop.Host host=default,bool lockOnExit=false,bool useDib=false)
    {
        this.parent=parent;
        this.host=host;
        this.lockOnExit=lockOnExit;
        wallpaper=host.Parent!=0;
        this.useDib=useDib;
        prefs=p;
        scene=Scene.Create(p.Spaceport,SystemInformation.VirtualScreen.Size);
        clock=new(p);
        Action tick=Tick;
        wake=new(_=>{
            try { BeginInvoke(tick); }
            catch(InvalidOperationException) { } // closed between wake-up and dispatch
        },null,Timeout.Infinite,Timeout.Infinite);
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None;
        BackColor=Color.Black;
        SetStyle(ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint,true);
        if(wallpaper) SetStyle(ControlStyles.OptimizedDoubleBuffer,false);
        if(parent==0) {
            TopMost=true;
            Bounds=SystemInformation.VirtualScreen;
        } else {
            GetClientRect(parent,out var bounds);
            Bounds=bounds;
        }
    }
    protected override CreateParams CreateParams {
        get {
            var cp=base.CreateParams;
            if(parent!=0) {
                cp.Style=(cp.Style & 0x7fffffff)|0x40000000;
                cp.Parent=parent;
                if(wallpaper) {
                    cp.ExStyle|=0x08000000|0x80|0x20; // NOACTIVATE, TOOLWINDOW, TRANSPARENT
                    cp.ExStyle|=useDib?(host.Raised?0x80000:0):0x00200000; // LAYERED or NOREDIRECTIONBITMAP
                }
            }
            return cp;
        }
    }
    protected override bool ShowWithoutActivation=>parent!=0;
    void SetMonitor()
    {
        var screens=Screen.AllScreens.OrderBy(s=>s.Bounds.Left).ToArray();
        monitor=(screens.Length==1 || prefs.Clock==1?screens[0]:screens[^1]).Bounds;
        var screen=SystemInformation.VirtualScreen;
        monitor.Offset(-screen.Left,-screen.Top);
    }
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if(parent!=0) {
            SetParent(Handle,parent);
            GetClientRect(parent,out var r);
            Bounds=r;
            if(wallpaper) {
                Bounds=new Rectangle(Point.Empty,SystemInformation.VirtualScreen.Size);
                SetMonitor();
                period=timeBeginPeriod(1)==0;
                StartWallpaper();
            } else {
                monitor=Program.ClockArea(r.Size,prefs.Clock);
                if(prefs.Spaceport) scene=new LockScene(r.Size);
            }
        } else {
            Bounds=SystemInformation.VirtualScreen;
            SetMonitor();
            Cursor.Hide();
            hidden=true;
            origin=Cursor.Position;
            period=timeBeginPeriod(1)==0;
        }
        timer.Start();
        wake.Change(1,Timeout.Infinite);
    }
    void Tick()
    {
        if(IsDisposed || !IsHandleCreated || !timer.IsRunning) return;
        double ms=timer.Elapsed.TotalMilliseconds;
        if(parent!=0) {
            if(!IsWindow(parent)) { if(!wallpaper) Close(); return; }
            if(wallpaper && Idle(ms)) return;
        } else {
            Point p=Cursor.Position;
            if(ms<400) origin=p;
            int dx=p.X-origin.X,dy=p.Y-origin.Y;
            if(dx*dx+dy*dy>256 || Bounds!=SystemInformation.VirtualScreen) { Dismiss(); return; }
        }
        if(wallpaper && !useDib) {
            // No GDI invalidation or full-sized window DC on the composition path.
            if(ClientSize.Width>0 && ClientSize.Height>0) TryPresent(RenderFrame());
        } else {
            Invalidate();
            Update();
        }
        if(IsDisposed || !timer.IsRunning) return;
        double delta=1000d/(parent==0 || wallpaper?60:24);
        due=Math.Max(ms-delta,due)+delta;
        wake.Change(Math.Max(1,(int)Math.Round(due-timer.Elapsed.TotalMilliseconds)),Timeout.Infinite);
    }
    bool RenderFrame()
    {
        scene.Render((wallpaper?animatedMs/1000:timer.Elapsed.TotalSeconds)*prefs.Speed);
        return clock.Update(monitor,DateTime.Now);
    }

    bool TryPresent(bool changed)
    {
        try {
            if(display!=null && display.Size!=ClientSize) {
                display.Dispose();
                display=null;
            }
            display??=new(Handle,ClientSize,wallpaper);
            display.Present(scene,clock,changed);
            failures=0;
            return true;
        } catch(Exception ex) when(ex is COMException or DllNotFoundException or EntryPointNotFoundException or ArgumentException) {
            // D2DERR_RECREATE_TARGET, DXGI_ERROR_DEVICE_REMOVED and DEVICE_RESET
            // all invalidate resources. Rebuild the entire target on the next tick.
            bool lost=ex.HResult is unchecked((int)0x8899000C) or unchecked((int)0x887A0005) or unchecked((int)0x887A0007);
            Trace.WriteLine($"Graphics {(lost?"device lost":"failure")}: {ex.Message}");
            display?.Dispose();
            display=null;
            if(++failures>=3) {
                fallback=true;
                if(!wallpaper) DoubleBuffered=true;
            }
            return false;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if(ClientSize.Width<1 || ClientSize.Height<1 || exiting) return;
        if(wallpaper) {
            if(!useDib) return; // DWM retains the composition visual.
            if(suspended || Unavailable || PlacementFailed) {
                if(dib?.Size==ClientSize) dib.CopyTo(e.Graphics);
                return;
            }
            RenderFrame();
            if(dib?.Size!=ClientSize) {
                dib?.Dispose();
                dib=null;
                try { dib=new(ClientSize); }
                catch(System.ComponentModel.Win32Exception) { Program.Paint(e.Graphics,scene,clock,ClientSize); return; }
            }
            dib.Draw(scene,clock);
            if(!dib.CopyTo(e.Graphics)) Program.Paint(e.Graphics,scene,clock,ClientSize);
            return;
        }
        bool changed=RenderFrame();
        if(!fallback && TryPresent(changed)) return;
        Program.Paint(e.Graphics,scene,clock,ClientSize);
    }
    bool Armed=>parent==0 && !exiting && timer.ElapsedMilliseconds>=400;
    void Dismiss()
    {
        if(exiting || IsDisposed) return;
        exiting=true;
        timer.Stop();
        wake.Change(Timeout.Infinite,Timeout.Infinite);
        if(lockOnExit) {
            bool ok=LockWorkStation();
            bool retry=!ok;
            exitTimer=new(){Interval=retry?100:350};
            exitTimer.Tick+=(_,_)=>{
                exitTimer.Stop();
                if(retry) {
                    retry=false;
                    if(!LockWorkStation()) Trace.WriteLine("LockWorkStation failed twice.");
                    exitTimer.Interval=350;
                    exitTimer.Start();
                    return;
                }
                if(!IsDisposed) Close();
            };
            exitTimer.Start();
            return;
        }
        Close();
    }
    protected override void OnMouseDown(MouseEventArgs e) { if(Armed) Dismiss(); }
    protected override void OnMouseWheel(MouseEventArgs e) { if(Armed) Dismiss(); }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
        if(parent!=0) return base.ProcessCmdKey(ref msg,keyData);
        if(Armed) Dismiss();
        return true;
    }
    protected override void OnKeyDown(KeyEventArgs e) { if(Armed) Dismiss(); }
    protected override void OnDeactivate(EventArgs e) {
        base.OnDeactivate(e);
        if(Armed && timer.IsRunning && !Disposing && !IsDisposed) BeginInvoke((Action)Dismiss);
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing) {
            timer.Stop();
            exitTimer?.Stop();
            exitTimer?.Dispose();
            exitTimer=null;
            if(wallpaper) StopWallpaper();
            wake.Dispose();
            display?.Dispose();
            dib?.Dispose();
            clock.Dispose();
            if(period) { timeEndPeriod(1); period=false; }
            if(hidden) { Cursor.Show(); hidden=false; }
        }
        base.Dispose(disposing);
    }
}



