using System.ComponentModel;

namespace DualSkylineSaver;

// MainForm intentionally stays null. The message loop and its timer must
// outlive the child HWND, including when Explorer destroys it externally.
internal sealed class WallpaperHost : ApplicationContext
{
    readonly Preferences prefs;
    readonly System.Windows.Forms.Timer probe=new();
    Desktop.Host host;
    Saver? child;
    int backoff=500;

    public WallpaperHost(Preferences prefs)
    {
        this.prefs=prefs;
        probe.Tick+=(_,_)=>CheckHost();
        probe.Interval=1;
        probe.Start();
    }

    void CheckHost()
    {
        bool useDib=false;
        if(child!=null) {
            bool attached=!child.IsDisposed && child.IsHandleCreated && host.Attached(child.Handle);
            if(attached && !child.NeedsDib && !child.PlacementFailed) return;
            // WS_EX_NOREDIRECTIONBITMAP cannot host a GDI backbuffer. Recreate
            // the child once with the layered style after repeated GPU failure.
            useDib=attached && child.NeedsDib;
            probe.Stop();
            child.Dispose();
            child=null;
        } else probe.Stop();
        try {
            if(!useDib) host=Desktop.FindHost();
            if(host.IsCurrent) {
                child=new Saver(prefs,host.Parent,host,useDib:useDib);
                child.Show();
                if(child.IsHandleCreated && host.Attached(child.Handle) && !child.PlacementFailed) {
                    backoff=500;
                    Schedule(500);
                    return;
                }
            }
        } catch(Exception ex) when(ex is Win32Exception or InvalidOperationException or ArgumentException) {
            // The shell can disappear between discovery, CreateWindow and SetParent.
            System.Diagnostics.Trace.WriteLine(ex);
        }
        child?.Dispose();
        child=null;
        Schedule(backoff);
        backoff=Math.Min(2000,backoff*2);
    }

    void Schedule(int ms)
    {
        probe.Interval=ms;
        probe.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing) {
            probe.Dispose();
            child?.Dispose();
            child=null;
        }
        base.Dispose(disposing);
    }
}
