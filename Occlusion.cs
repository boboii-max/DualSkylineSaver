using System.Runtime.InteropServices;

namespace DualSkylineSaver;

internal static partial class Desktop
{
    const int DwmFrameBounds=9,DwmCloaked=14;
    const int Transparent=0x20,Layered=0x80000;
    [StructLayout(LayoutKind.Sequential)]
    struct Rect {
        public int Left,Top,Right,Bottom;
        public readonly Rectangle Bounds=>Rectangle.FromLTRB(Left,Top,Right,Bottom);
    }

    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint hwnd);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd,out Rect rect);
    [DllImport("user32.dll")] static extern int GetWindowRgnBox(nint hwnd,out Rect rect);
    [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(nint hwnd,out uint key,out byte alpha,out uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern unsafe int GetClassName(nint hwnd,char* name,int maxCount);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint hwnd,int attribute,out int data,int bytes);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint hwnd,int attribute,out Rect data,int bytes);

    static unsafe bool OpaqueWindow(nint hwnd,out Rectangle bounds)
    {
        bounds=default;
        if(!IsWindowVisible(hwnd) || IsIconic(hwnd) || GetWindowThreadProcessId(hwnd,out uint pid)==0 ||
           pid==Environment.ProcessId || !GetWindowRect(hwnd,out var rect)) return false;

        int style=WindowStyle(hwnd,-20);
        if((style&Transparent)!=0) return false;
        // Per-pixel alpha and color-keyed windows cannot prove coverage.
        if((style&Layered)!=0 && (!GetLayeredWindowAttributes(hwnd,out _,out byte alpha,out uint flags) ||
                                  flags!=2 || alpha!=255)) return false;

        char* buffer=stackalloc char[256];
        int length=GetClassName(hwnd,buffer,256);
        if(length==0 || new ReadOnlySpan<char>(buffer,length) is
            "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd") return false;
        if(DwmGetWindowAttribute(hwnd,DwmCloaked,out int cloaked,4)!=0 || cloaked!=0) return false;

        // Exclude invisible resize margins and non-rectangular windows.
        bounds=DwmGetWindowAttribute(hwnd,DwmFrameBounds,out Rect frame,16)==0?frame.Bounds:rect.Bounds;
        switch(GetWindowRgnBox(hwnd,out var region)) {
            case 1 or 3: return false; // NULLREGION or COMPLEXREGION
            case 2:
                var box=region.Bounds;
                box.Offset(rect.Left,rect.Top);
                bounds.Intersect(box);
                break;
        }
        return true;
    }

    public static bool AllScreensCovered()
    {
        var screens=Screen.AllScreens;
        int remaining=screens.Length;
        if(remaining==0) return false;
        var covered=new bool[remaining];
        EnumWindows((hwnd,_)=>{
            if(!OpaqueWindow(hwnd,out var bounds)) return true;
            for(int i=0;i<screens.Length;i++) {
                if(covered[i]) continue;
                // A maximized window leaves the taskbar visible by design.
                var screen=screens[i];
                if(!bounds.Contains(screen.Bounds) && !(IsZoomed(hwnd) && bounds.Contains(screen.WorkingArea)))
                    continue;
                covered[i]=true;
                remaining--;
            }
            return remaining!=0;
        },0);
        return remaining==0;
    }
}
