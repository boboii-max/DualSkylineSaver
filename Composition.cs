using System.Runtime.InteropServices;

namespace DualSkylineSaver;

// Windows SDK dxgi1_2.h / dcomp.h. The swap chain and the D2D context share
// one hardware D3D11 device. DWM retains the last present across WM_PAINT.
internal unsafe sealed partial class Display
{
    [DllImport("d3d11.dll",ExactSpelling=true)]
    static extern int D3D11CreateDevice(nint adapter,int driver,nint software,uint flags,
        nint levels,uint levelCount,uint sdk,out nint device,nint level,nint immediateContext);
    [DllImport("d2d1.dll",ExactSpelling=true)]
    static extern int D2D1CreateDeviceContext(nint surface,nint properties,out nint context);
    [DllImport("dcomp.dll",ExactSpelling=true)]
    static extern int DCompositionCreateDevice(nint device,in Guid iid,out nint composition);

    [StructLayout(LayoutKind.Sequential)]
    struct SwapChainDesc {
        public int Width,Height,Format,Stereo,SampleCount,SampleQuality;
        public int Usage,BufferCount,Scaling,SwapEffect,AlphaMode,Flags;
    }

    nint swapChain,composition,compositionTarget,visual;
    bool committed;

    void CreateCompositionContext(nint hwnd)
    {
        nint device=0,dxgi=0,adapter=0,factory=0,surface=0;
        try {
            // D3D_DRIVER_TYPE_HARDWARE, D3D11_CREATE_DEVICE_BGRA_SUPPORT, D3D11_SDK_VERSION
            Check(D3D11CreateDevice(0,1,0,0x20,0,0,7,out device,0,0));
            Guid dxgiId=new("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            Check(Marshal.QueryInterface(device,in dxgiId,out dxgi));
            var getAdapter=(delegate* unmanaged[Stdcall]<nint,nint*,int>)Slot(dxgi,7);
            Check(getAdapter(dxgi,&adapter));
            Guid factoryId=new("50c83a1c-e072-4c48-87b0-3630fa36a6d0");
            var getParent=(delegate* unmanaged[Stdcall]<nint,Guid*,nint*,int>)Slot(adapter,6);
            Check(getParent(adapter,&factoryId,&factory));

            var desc=new SwapChainDesc {
                Width=size.Width,Height=size.Height,Format=87,SampleCount=1, // BGRA8_UNORM
                Usage=0x20,BufferCount=2,Scaling=0,SwapEffect=3,AlphaMode=1 // STRETCH, FLIP_SEQUENTIAL, PREMULTIPLIED
            };
            var createSwapChainForComposition=
                (delegate* unmanaged[Stdcall]<nint,nint,SwapChainDesc*,nint,nint*,int>)Slot(factory,24);
            nint chain=0;
            Check(createSwapChainForComposition(factory,device,&desc,0,&chain));
            swapChain=chain;
            Guid surfaceId=new("cafcb56c-6ac3-4889-bf47-9e23bbd260ec");
            var getBuffer=(delegate* unmanaged[Stdcall]<nint,uint,Guid*,nint*,int>)Slot(chain,9);
            Check(getBuffer(chain,0,&surfaceId,&surface));
            Check(D2D1CreateDeviceContext(surface,0,out target));

            Guid compositionId=new("c37ea93a-e7aa-450d-b16f-9746cb0407f3");
            Check(DCompositionCreateDevice(dxgi,compositionId,out composition));
            var createTargetForHwnd=(delegate* unmanaged[Stdcall]<nint,nint,int,nint*,int>)Slot(composition,6);
            var createVisual=(delegate* unmanaged[Stdcall]<nint,nint*,int>)Slot(composition,7);
            nint root=0,layer=0;
            Check(createTargetForHwnd(composition,hwnd,1,&root));
            compositionTarget=root;
            Check(createVisual(composition,&layer));
            visual=layer;
            var setContent=(delegate* unmanaged[Stdcall]<nint,nint,int>)Slot(layer,15);
            var setRoot=(delegate* unmanaged[Stdcall]<nint,nint,int>)Slot(root,3);
            Check(setContent(layer,chain));
            Check(setRoot(root,layer));
        } finally {
            Release(ref surface); Release(ref factory); Release(ref adapter);
            Release(ref dxgi); Release(ref device);
        }
    }

    void PresentComposition()
    {
        var present=(delegate* unmanaged[Stdcall]<nint,uint,uint,int>)Slot(swapChain,8);
        Check(present(swapChain,0,0));
        if(committed) return;
        // Attach only after the first complete frame. Later flips need no commit.
        var commit=(delegate* unmanaged[Stdcall]<nint,int>)Slot(composition,3);
        Check(commit(composition));
        committed=true;
    }

    void ReleaseComposition()
    {
        Release(ref visual); Release(ref compositionTarget); Release(ref composition);
        Release(ref swapChain);
    }
}
