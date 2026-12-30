using System.ComponentModel;
using System.Runtime.InteropServices;

namespace DualSkylineSaver;

internal static partial class Desktop
{
    // One top-down BGRA surface and one DC for the entire client size lifetime.
    internal sealed class DibBuffer : IDisposable
    {
        [DllImport("gdi32.dll",SetLastError=true)] static extern nint CreateCompatibleDC(nint dc);
        [DllImport("gdi32.dll",SetLastError=true)] static extern nint CreateDIBSection(nint dc,
            ref Header info,uint usage,out nint bits,nint section,uint offset);
        [DllImport("gdi32.dll")] static extern nint SelectObject(nint dc,nint obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(nint obj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(nint dc);
        [DllImport("gdi32.dll")] static extern bool BitBlt(nint dest,int x,int y,int width,int height,
            nint src,int srcX,int srcY,uint operation);

        nint dc,bitmap,original;
        Graphics? canvas;
        public Size Size { get; }
        public DibBuffer(Size size)
        {
            Size=size;
            var header=new Header{Size=40,Width=size.Width,Height=-size.Height,Planes=1,Bits=32};
            try {
                dc=CreateCompatibleDC(0);
                if(dc==0) throw new Win32Exception();
                bitmap=CreateDIBSection(dc,ref header,0,out _,0,0);
                if(bitmap==0) throw new Win32Exception();
                original=SelectObject(dc,bitmap);
                if(original==0) throw new Win32Exception();
                canvas=Graphics.FromHdc(dc);
            } catch { Dispose(); throw; }
        }

        public void Draw(Scene scene,Clock clock)
        {
            var g=canvas!;
            if(!Paint(g,scene,Size)) Program.Paint(g,scene,clock,Size);
            else if(clock.Image is not null) g.DrawImageUnscaled(clock.Image,clock.Bounds.Location);
            g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
        }

        public bool CopyTo(Graphics window)
        {
            nint target=window.GetHdc();
            try { return BitBlt(target,0,0,Size.Width,Size.Height,dc,0,0,0xcc0020); }
            finally { window.ReleaseHdc(target); }
        }

        public void Dispose()
        {
            canvas?.Dispose();
            canvas=null;
            if(original!=0) SelectObject(dc,original);
            if(bitmap!=0) DeleteObject(bitmap);
            if(dc!=0) DeleteDC(dc);
            dc=bitmap=original=0;
        }
    }
}
