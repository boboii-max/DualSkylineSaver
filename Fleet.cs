namespace DualSkylineSaver;

// Sprite coordinates are local, with engines at the left. Draw once at startup,
// then scale to the appropriate distance on the integer pixel grid.
internal partial class Scene
{
    protected sealed class Hull(int width,int height)
    {
        public readonly int Width=width,Height=height;
        public readonly int[] Data=new int[width*height];
        public void Rect(int x,int y,int w,int h,int color)
        {
            for(int j=Math.Max(0,y);j<Math.Min(Height,y+h);j++)
                for(int i=Math.Max(0,x);i<Math.Min(Width,x+w);i++) Data[j*Width+i]=O(color);
        }
        public void Poly(int color,params ReadOnlySpan<int> p)
        {
            Span<int> edges=stackalloc int[p.Length/2];
            for(int y=0;y<Height;y++) {
                int n=0;
                for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2) {
                    if((p[i+1]>y)==(p[j+1]>y)) continue;
                    edges[n++]=(int)Math.Round(p[i]+(p[j]-p[i])*(y-p[i+1])/(double)(p[j+1]-p[i+1]));
                }
                edges[..n].Sort();
                for(int i=0;i<n;i+=2) Rect(edges[i],y,edges[i+1]-edges[i]+1,1,color);
            }
        }
    }
    protected const int Ink=0x080f20,Deep=0x1b3046,Steel=0x46617b,Silver=0x8eacbf,Frost=0xdce9f0,
        White=0xfffcf5,Red=0xd14b55,Coral=0xf78373,Ice=0x74e4ff;
    protected static readonly Hull Shuttle=BuildShuttle(),Arrow=BuildArrow(),Cruiser=BuildCruiser(),
        Delta=BuildDelta(),Scout=BuildScout(),Patrol=BuildPatrol();
    static Hull BuildShuttle()
    {
        var s=new Hull(160,55);
        s.Poly(Ink,10,0,28,0,42,14,61,18,65,21,79,26,144,33,159,41,159,44,82,48,60,53,7,54,1,43,0,32,8,24,9,17,20,15);
        s.Poly(White,11,0,27,0,40,15,21,15);
        s.Poly(Silver,22,0,24,0,37,15,34,15);
        s.Poly(Frost,15,1,19,1,32,14,25,14);
        s.Rect(16,2,5,2,0xe3afad);
        s.Poly(0x756575,6,41,110,41,77,47,43,51,8,52);
        s.Rect(6,46,29,2,0x514556);
        s.Poly(0xb9afba,35,41,159,42,149,44,62,45,42,48);
        s.Poly(White,37,20,60,20,75,26,143,34,158,41,38,41);
        s.Poly(Ink,61,21,74,26,61,26);
        s.Poly(0xe1666a,39,32,132,35,128,38,39,37);
        s.Rect(50,28,7,2,0xbe575c); s.Rect(76,29,8,3,Red); s.Rect(105,32,6,1,Red);
        s.Rect(41,23,2,8,0xbac3ce); s.Rect(50,22,1,5,0xc9c2c1);
        s.Rect(8,17,28,25,White); s.Rect(11,14,49,6,White);
        s.Rect(10,19,48,1,Silver); s.Rect(34,14,5,4,0xe9c0be);
        s.Rect(36,20,3,26,Deep); s.Rect(37,22,1,17,Silver);
        s.Rect(13,23,8,5,0xe77d7c); s.Rect(22,23,5,5,0xea9288);
        s.Rect(6,30,24,13,Frost); s.Rect(7,31,6,11,Deep);
        for(int j=13;j<29;j+=2) s.Rect(j,31,1,10,Ink);
        s.Rect(14,36,15,1,Steel); s.Rect(6,43,25,2,Steel);
        s.Rect(1,32,3,10,0xbcbac8); s.Rect(3,29,3,13,White);
        s.Rect(31,29,4,2,Silver); s.Rect(39,41,91,1,Ink);
        for(int i=0;i<6;i++) s.Rect(40+6*i,46,4,1,Deep);
        s.Rect(138,35,5,2,0xf6d59c); s.Rect(143,38,4,2,Frost);
        return s;
    }
    static Hull BuildArrow()
    {
        var s=new Hull(112,33);
        for(int j=0;j<2;j++) {
            int top=j*27;
            s.Rect(1,top,21,4,White); s.Rect(1,top+2,9,2,Red);
            s.Poly(Ink,15,top+2,24,top+2,45,16,25,16);
            s.Poly(Frost,18,top,22,top,42,16,39,16);
        }
        s.Poly(Ink,8,11,49,9,70,12,103,15,111,20,106,23,30,27,8,21);
        s.Poly(White,17,12,51,10,64,13,105,15,111,19,16,19);
        s.Poly(Silver,15,19,111,19,100,22,33,24,14,22);
        s.Poly(Red,23,14,89,16,83,17,24,17);
        s.Poly(Frost,25,6,44,6,57,12,25,13);
        s.Poly(Ink,35,7,46,7,54,11,38,11);
        s.Rect(39,7,6,1,Ice);
        s.Rect(26,15,31,2,Red); s.Rect(60,16,12,1,Red);
        s.Rect(32,2,23,4,White); s.Rect(43,3,3,3,Steel);
        s.Rect(6,12,20,9,Ink); s.Rect(9,13,14,7,Steel);
        s.Rect(13,13,9,6,Frost); s.Rect(11,13,2,6,Silver);
        s.Rect(4,14,4,5,Red); s.Rect(4,15,3,3,White);
        s.Rect(28,24,21,2,Deep); s.Rect(34,23,7,1,Ice);
        s.Rect(65,13,8,1,Ink); s.Rect(64,12,2,2,White);
        return s;
    }
    static Hull BuildCruiser()
    {
        var s=new Hull(126,39);
        s.Poly(Ink,0,9,10,9,17,5,57,5,68,9,111,9,122,13,125,23,106,26,99,30,70,30,62,36,13,36,8,29,0,29);
        s.Rect(20,2,25,6,Deep);s.Rect(23,2,17,1,Silver);
        s.Rect(25,0,2,4,Ink);s.Rect(35,0,1,4,Ink);
        s.Poly(0x344b64,4,10,18,6,53,6,65,10,110,10,119,13,6,13);
        s.Rect(4,10,44,2,Steel);s.Rect(27,7,19,1,Silver);
        s.Rect(5,14,114,5,Deep);s.Rect(56,11,35,1,Silver);
        s.Poly(Steel,95,12,115,12,122,17,99,17);
        s.Rect(95,18,27,2,Ink);
        for(int i=0;i<6;i++) s.Rect(98+4*i,16,3,1,i==1?Ice:0xffca7a);
        for(int i=0;i<7;i++) {
            int x=17+i*9;
            s.Rect(x,13,8,11,0x14243d);s.Rect(x,13,8,2,Steel);
            s.Rect(x,15,1,7,0x405774); s.Rect(x+2,16,5,4,Deep);
            s.Rect(x+2,22,3,1,i%3==1?0xffab62:Silver);
            s.Rect(x,26,8,4,Deep);s.Rect(x,26,6,1,Steel);
        }
        s.Rect(18,31,43,2,0x243952);s.Rect(81,21,32,1,Steel);
        s.Rect(85,23,13,3,0x243650);s.Rect(99,12,5,2,Red);
        for(int k=0;k<2;k++) {
            int y=9+k*15;
            s.Rect(0,y,14,7,Ink);s.Rect(4,y+1,10,4,Steel);
            s.Rect(0,y+1,3,5,0x328bbb);s.Rect(0,y+2,2,3,Ice);
            for(int i=6;i<14;i+=3) s.Rect(i,y+2,1,5,Deep);
        }
        return s;
    }
    static Hull BuildDelta()
    {
        var s=new Hull(83,31);
        s.Poly(0x090b20,0,0,18,1,81,14,82,16,11,31,0,31,15,22,7,21,7,10,15,9);
        s.Poly(0x403a69,4,1,17,2,68,13,27,11);
        s.Poly(0x252444,4,29,29,20,66,17,11,29);
        s.Poly(0x695d88,22,7,66,13,29,13);
        s.Poly(0x242448,18,12,46,12,79,15,44,16,20,16);
        s.Poly(0xa2599b,7,1,15,1,36,7,24,5);
        s.Poly(0x63d8ff,49,12,56,12,65,14,48,14);
        s.Rect(9,12,2,7,0xf396ff);s.Rect(13,12,4,1,0xb97cfe);
        s.Rect(12,23,7,1,0xf479dd);s.Rect(27,17,21,1,0x6a3e87);
        return s;
    }
    static Hull BuildScout()
    {
        var s=new Hull(50,15);
        s.Poly(Ink,1,0,12,0,23,4,44,6,49,8,35,10,21,11,12,15,1,15,7,10,1,9,1,5,7,5);
        s.Poly(Frost,2,0,11,1,23,5,11,6);
        s.Poly(Silver,2,14,11,10,22,10,10,14);
        s.Poly(White,6,6,25,5,48,8,9,8);
        s.Rect(13,7,18,1,Red);s.Rect(25,5,8,1,Ice);
        s.Rect(2,6,2,3,0xffb06a);s.Rect(5,1,5,1,Red);
        return s;
    }
    static Hull BuildPatrol()
    {
        var s=new Hull(68,21);
        s.Poly(Ink,10,1,32,1,37,6,62,8,67,11,60,14,39,15,30,20,9,20);
        for(int i=0;i<2;i++) {
            int y=15*i;
            s.Rect(0,y,34,6,Ink); s.Rect(4,y+1,28,2,Steel);
            s.Rect(6,y+1,14,1,Silver);s.Rect(0,y+1,2,4,Coral);
            s.Rect(19,y+3,6,1,Red);
        }
        s.Poly(Deep,9,8,37,6,60,9,65,11,31,12,9,12);
        s.Rect(40,8,12,1,Ice);s.Rect(14,8,11,2,Steel);s.Rect(21,9,4,1,Coral);
        return s;
    }
    protected void Blit(Hull s,int x,int y,int dir,double scale=1,int layer=4)
    {
        int w=(int)(s.Width*scale), h=(int)(s.Height*scale);
        for(int j=0;j<h;j++) for(int i=0;i<w;i++) {
            int c=s.Data[(j*s.Height/h)*s.Width+i*s.Width/w];
            if(c!=0) Dot(x+i*dir,y+j,c,1,layer);
        }
    }
    protected void Jet(int x,int y,int dir,int length,int radius,int c,double t,int layer=4)
    {
        length=Math.Max(1,(int)(length*(1+.09*Math.Sin(t*19+y)+.06*Math.Cos(t*27))));
        for(int i=0;i<length;i++) {
            double f=1-i/(double)length;
            int w=(int)(radius*f);
            for(int j=-w;j<=w;j++) Dot(x-dir*i,y+j,Mix(c,0xffffdc,(f-.64)*3.2-Math.Abs(j)*.2),Math.Min(1,f*2.6),layer);
        }
    }
    protected void Vapor(int x,int y,int dir,int length,int c,double strength,int layer=4)
    {
        for(int j=0;j<length;j++) Dot(x-j*dir,y,c,strength*(1-j/(double)length),layer);
    }
    // Distances per pass include the approach from off-screen and the fading wake.
    void Parade(double t)
    {
        ReadOnlySpan<double> durations=[19,14,27,11,16,21];
        double phase=(t+4)%108;
        int kind=0;
        while(kind<5 && phase>=durations[kind]) phase-=durations[kind++];
        double u=phase/durations[kind],fade=Math.Min(1,(1-u)*8);
        if(kind==0) {
            Fighter(t,phase*44-60);
            return;
        }
        int dir=kind==2 || kind==5?-1:1;
        int x=(int)(u*1000)-170;
        if(dir<0) x=W-x;
        int y=(int)(Math.Sin(t*.52)*4)+(kind switch {
            1=>259,2=>310,3=>225,4=>280,_=>301});
        y=Math.Max(minimumAltitude+(kind==4?12:0),y);
        switch(kind) {
            case 1:
                Vapor(x,y,dir,420,0xfff2c5,.9*fade);
                Jet(x+5,y,dir,33,3,0xff9d3a,t);
                Blit(Arrow,x,y-16,dir);
                Glow(x+5,y,11,0xff7843,.36);
                break;
            case 2:
                for(int j=-1;j<=1;j+=2) {
                    int cy=y+(j<0?-8:7);
                    Vapor(x,cy,dir,201,Ice,.7*fade);
                    Jet(x,cy,dir,30,4,0x48ceff,t);
                    Glow(x,cy,14,0x26bcff,.35);
                }
                Blit(Cruiser,x,y-20,dir);
                break;
            case 3:
                Vapor(x,y,dir,364,0xff63ee,.9*fade);
                Vapor(x,y+1,dir,209,Ice,.75*fade);
                Jet(x+10,y,dir,39,4,0xc359ff,t);
                Blit(Delta,x,y-15,dir);
                break;
            case 4:
                for(int i=-1;i<=1;i++) {
                    int px=x-Math.Abs(i)*54,py=y+i*22+(int)(Math.Sin(i+t)*2);
                    Vapor(px,py,dir,233,0xffd493,.8*fade);
                    Jet(px+2,py,dir,19,2,0xff7134,t);
                    Blit(Scout,px,py-7,dir);
                }
                break;
            case 5:
                Vapor(x,y,dir,181,0xff9153,.8*fade);
                Jet(x,y,dir,25,4,0xff661f,t);
                Blit(Shuttle,x,y-25,dir,.69);
                Glow(x-17,y-24,5,0xff172c,.8*Math.Pow(Math.Max(0,Math.Sin(t*5)),4));
                break;
        }
    }
}





