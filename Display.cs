using System.Runtime.InteropServices;
using System.Drawing.Imaging;

namespace DualSkylineSaver;

// Windows SDK d2d1.h, x64 COM ABI. Only the small scene changes every frame.
// The full-resolution clock texture is uploaded once per second (or minute).
internal unsafe sealed partial class Display : IDisposable
{
    [DllImport("d2d1.dll",ExactSpelling=true)]
    static extern int D2D1CreateFactory(int type, in Guid iid, nint options, out nint factory);

    [StructLayout(LayoutKind.Sequential)]
    struct TargetProps { public int Type,Format,Alpha; public float X,Y; public int Usage,Level; }
    [StructLayout(LayoutKind.Sequential)]
    struct WindowProps { public nint Handle; public Size Size; public int Options; }
    [StructLayout(LayoutKind.Sequential)]
    struct TextureProps { public int Format,Alpha; public float X,Y; }
    [StructLayout(LayoutKind.Sequential)]
    struct Box(Rectangle r) { public float Left=r.Left,Top=r.Top,Right=r.Right,Bottom=r.Bottom; }
    nint target,sceneMap,clockMap;
    Size clockSize;
    readonly Size size;
    public Size Size=>size;
    static void Check(int hr)
    {
        if(hr<0) throw new COMException($"Graphics failure 0x{hr:X8}",hr);
    }
    static nint Slot(nint obj,int i)=>(*(nint**)obj)[i];
    static void Release(ref nint obj)
    {
        if(obj!=0) Marshal.Release(obj);
        obj=0;
    }
    public void Dispose() {
        Release(ref clockMap); Release(ref sceneMap); Release(ref target);
        ReleaseComposition();
    }
    public Display(nint handle,Size size,bool wallpaper=false)
    {
        this.size=size;
        try {
            if(wallpaper) CreateCompositionContext(handle);
            else CreateWindowTarget(handle);
            sceneMap=Texture(new(Scene.W,Scene.H),false);
        } catch { Dispose(); throw; }
    }
    void CreateWindowTarget(nint handle)
    {
        Guid iid=new("06152247-6f50-465a-9245-118bfd3b6007");
        Check(D2D1CreateFactory(0,iid,0,out var factory));
        try {
            var props=new TargetProps{X=96,Y=96};
            var window=new WindowProps{Handle=handle,Size=size,Options=2};
            nint result=0;
            var create=(delegate* unmanaged[Stdcall]<nint,TargetProps*,WindowProps*,nint*,int>)Slot(factory,14);
            Check(create(factory,&props,&window,&result));
            target=result;
        } finally { Release(ref factory); }
    }
    nint Texture(Size dims,bool alpha)
    {
        var props=new TextureProps{Format=87,Alpha=alpha?1:3,X=96,Y=96}; // BGRA8
        var create=(delegate* unmanaged[Stdcall]<nint,Size,nint,int,TextureProps*,nint*,int>)Slot(target,4);
        nint result=0;
        Check(create(target,dims,0,0,&props,&result));
        return result;
    }
    static void Upload(nint map,nint data,int stride)
    {
        var copy=(delegate* unmanaged[Stdcall]<nint,nint,nint,int,int>)Slot(map,10);
        Check(copy(map,0,data,stride));
    }
    void Draw(nint map,Rectangle rect)
    {
        Box box=new(rect);
        var draw=(delegate* unmanaged[Stdcall]<nint,nint,Box*,float,int,nint,void>)Slot(target,26);
        draw(target,map,&box,1f,0,0); // D2D1_BITMAP_INTERPOLATION_MODE_NEAREST_NEIGHBOR
    }
    public void Present(Scene scene,Clock clock,bool changed)
    {
        fixed(int* p=scene.Pixels) Upload(sceneMap,(nint)p,Scene.W*4);
        if(clock.Image is Bitmap b && (changed || clockMap==0)) {
            if(clockMap==0 || clockSize!=b.Size) {
                Release(ref clockMap);
                clockMap=Texture(b.Size,true);
                clockSize=b.Size;
            }
            var data=b.LockBits(new(Point.Empty,b.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            try { Upload(clockMap,data.Scan0,data.Stride); } finally { b.UnlockBits(data); }
        }
        ((delegate* unmanaged[Stdcall]<nint,void>)Slot(target,48))(target);
        Draw(sceneMap,Program.Cover(size,scene is LockScene));
        if(clockMap!=0) Draw(clockMap,clock.Bounds);
        var end=(delegate* unmanaged[Stdcall]<nint,nint,nint,int>)Slot(target,49);
        Check(end(target,0,0));
        if(swapChain!=0) PresentComposition();
    }
}

