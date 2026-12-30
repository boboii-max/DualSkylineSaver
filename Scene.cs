namespace DualSkylineSaver;

internal partial class Scene
{
    public const int W=720, H=640;
    const int SunX=527, SunY=335, Radius=146;
    protected readonly int[] still=new int[W*H];
    protected readonly byte[] depth=new byte[W*H];
    public readonly int[] Pixels=GC.AllocateArray<int>(W*H, pinned:true);
    protected readonly Random rng=new(19860712);
    protected readonly List<(int pos,int color,double phase,double speed)> stars=[];
    protected readonly List<(int pos,int color,int dim,double phase)> lights=[];
    protected readonly List<(int x,int y,double phase)> beacons=[];
    protected readonly List<(int x,int y,int width)> glints=[];
    protected readonly List<(int x,int y,int width,int length,byte layer)> haze=[];
    static readonly int[] Matrix=[0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5];

    protected int R(int a,int b)=>rng.Next(a,b);
    protected static int O(int c)=>c|unchecked((int)0xff000000);
    protected static int Mix(int a,int b,double amount)
    {
        int f=(int)(256*Math.Clamp(amount,0,1)), g=256-f;
        return O(((((a&0xff00ff)*g+(b&0xff00ff)*f)>>8)&0xff00ff)
                     |((((a&0xff00)*g+(b&0xff00)*f)>>8)&0xff00));
    }
    static int Bayer(int x,int y)=>Matrix[(y&3)*4+(x&3)];
    int Band(int x,int y,int a,int b,int center,int width,double grain=1)
    {
        double f=(y-center)/(double)width+.5;
        if(f<=0) return O(a);
        if(f>=1) return O(b);
        double p=Bayer(x,y)+.5 + grain*(rng.NextDouble()-.5)*6;
        return p<16*f ? O(b) : O(a);
    }
    int minimumAltitude;
    public static Scene Create(bool spaceport,Size viewport=default)
    {
        if(spaceport) return new LockScene(viewport);
        var result=new Scene();
        if(viewport.Width>0) {
            var frame=Program.Cover(viewport,false);
            result.minimumAltitude=(int)Math.Ceiling(-frame.Y*(double)H/frame.Height)+24;
        }
        return result;
    }
    protected Scene(bool skipSunset) { }
    public Scene()
    {
        Sky();
        City();
        // Hide animation points covered by later building passes.
        lights.RemoveAll(l=>still[l.pos]!=l.color);
        beacons.RemoveAll(b=>depth[b.y*W+b.x]>0 && depth[(b.y-1)*W+b.x]>0);
        for(int i=0;i<80;i++)
            haze.Add((R(0,W),R(397,584),R(15,90),R(1,5),(byte)R(1,4)));
    }
    void Sky()
    {
        for(int y=0;y<H;y++)
        {
            int ripples=(y%11==1 || y%17==0)?R(-6,7):0;
            for(int x=0;x<W;x++)
            {
                int dy=y+ripples, sx=x-SunX, sy=y-SunY;
                double d=Math.Sqrt(sx*sx+sy*sy);
                int c=y switch {
                    <75 => Mix(0x04070d,0x080d16,y/75d),
                    <139=>Band(x,dy,0x080d16,0x0c2638,107,39),
                    <210=>Band(x,dy,0x0c2638,0x12374a,174,22),
                    <275=>Band(x,dy,0x12374a,0x1b4c60,243,32),
                    <336=>Band(x,dy,0x1b4c60,0x327b85,302,43),
                    _=> Mix(0x327b85,0x51a2a0,(y-340)/116d)
                };
                if(d<Radius)
                {
                    int sy2=y+(y%13==2? R(-4,4):0);
                    c=y switch {
                        <232=>Mix(0xffef67,0xffdd5b,(y-189)/43d),
                        <300=>Band(x,sy2,0xffdd5b,0xff9c42,270,48,1.45),
                        <339=>Mix(0xff9c42,0xfd7043,(y-300)/39d),
                        <396=>Band(x,sy2,0xfd7043,0xe84145,365,41,1.15),
                        _=>Mix(0xe84145,0xc72a4e,(y-396)/79d)
                    };
                    if(R(0,210)==0) c=Mix(c,R(0,2)==0?0x931e48:0xfff0a2,.36);
                }
                else
                {
                    double halo=Math.Exp(-(d-Radius)/35d);
                    c=Mix(c, y<305?0xffce70:0xff6555,.155*halo);
                    c=Mix(c,0x89dce2,rng.NextDouble()*.013);
                    if(y<450 && R(0,182)==0)
                    {
                        int star=R(0,5)==1?0xffe5c4:0xe7f9ff;
                        int color=Mix(c,star,.15+.82*Math.Pow(rng.NextDouble(),1.4));
                        stars.Add((y*W+x,color,rng.NextDouble()*6,.45+rng.NextDouble()*2));
                    }
                }
                still[y*W+x]=c;
            }
        }
        for(int i=0;i<36;i++) {
            int y=R(262,413), span=(int)Math.Sqrt(Radius*Radius-(y-SunY)*(y-SunY));
            glints.Add((SunX+R(-span+4,span-50),y,R(9,46)));
        }
    }
    protected void Dot(int x,int y,int c,double f=1,int layer=4)
    {
        if((uint)x>=W || (uint)y>=H) return;
        int p=y*W+x;
        if(depth[p]<=layer) Pixels[p]=f>=1?O(c):Mix(Pixels[p],c,f);
    }
    protected void Glow(int x,int y,int radius,int c,double power)
    {
        double squared=radius*radius;
        for(int j=-radius;j<=radius;j++) for(int i=-radius;i<=radius;i++) {
            double l=1-(i*i+j*j)/squared;
            if(l>0) Dot(x+i,y+j,c,power*l*l*l);
        }
    }
    protected void Starfield(double t)
    {
        still.CopyTo(Pixels,0);
        foreach(var s in stars)
        {
            if(depth[s.pos]>0) continue;
            double strength=.79+.21*Math.Sin(s.phase+t*s.speed);
            Pixels[s.pos]=Mix(still[s.pos],s.color,strength);
            if((s.color&255)>210 && s.pos%5==0 && strength>.81) {
                int x=s.pos%W, y=s.pos/W;
                double ray=(strength-.81)*1.6;
                Dot(x-1,y,s.color,ray); Dot(x+1,y,s.color,ray);
                Dot(x,y-1,s.color,ray); Dot(x,y+1,s.color,ray);
            }
        }
        double mt=(t+1.8)%10.5;
        if(mt<1.65) {
            int start=(int)(t+1.8)/10%3;
            ReadOnlySpan<int> origins=[264,636,430];
            int x=(int)(origins[start]-mt*134), y=(int)(24+mt*69);
            double strength=Math.Sin(mt/1.65*Math.PI);
            for(int i=0;i<70;i++) Dot(x+i,y-(int)(i*.514),0x85cffa,strength*Math.Pow(1-i/70d,3));
            Glow(x,y,4,0xc2e7ff,.5*strength); Dot(x,y,0xffffff,strength);
        }
    }
    public virtual void Render(double t)
    {
        Starfield(t);
        int k=0;
        foreach(var s in glints) {
            double phase=t*.73+k++*4.2;
            int x=s.x+(int)(7*Math.Sin(phase));
            double strength=.065*(1+Math.Sin(phase*1.8));
            for(int i=0;i<s.width;i++) Dot(x+i,s.y,0xffec8d,strength,0);
        }
        for(int j=0;j<7;j++) {
            int y=314+j*12, edge=(int)Math.Sqrt(Radius*Radius-(y-SunY)*(y-SunY));
            int r=(int)(2.85*Math.Sin(t*1.65+j*5));
            for(int x=-3;x<=3;x++) for(int z=0;z<1+(j%2);z++) {
                int p=(y+z)*W+SunX-edge+x;
                if(depth[p]==0) Pixels[p]=still[p+r];
                p+=edge*2;
                if(depth[p]==0 && depth[p+r]==0) Pixels[p]=still[p+r];
            }
        }
        foreach(var l in lights) {
            double f=Math.Sin(t*.65+l.phase);
            if(f>.7) Pixels[l.pos]=Mix(l.color,l.dim,(f-.7)*3.32);
        }
        foreach(var h in haze) {
            int x=(int)((h.x+t*(.7+.3*h.length))%(W+100))-100;
            for(int j=0;j<h.length;j++) {
                double strength=.025+.006*j;
                for(int i=j*3+1;i<h.width-j*2;i++) Dot(x+i,h.y+j,0xba99c5,strength,h.layer);
            }
        }
        Traffic(t);
        foreach(var b in beacons) {
            double f=Math.Pow(Math.Max(0,Math.Sin(t*2.8+b.phase)),5);
            Glow(b.x,b.y,5,0xff172c,.31*f);
            Dot(b.x,b.y,0xff2639,.33+.67*f);
            if(f>.85) Dot(b.x,b.y-1,0xff9d8a,(f-.85)*5);
        }
        Parade(t);
    }
}



