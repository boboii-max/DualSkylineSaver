namespace DualSkylineSaver;

internal partial class Scene
{
    protected byte layer;
    protected void Block(int x,int y,int width,int height,int c)
    {
        int a=Math.Max(0,x), b=Math.Min(x+width,W);
        if(b<=a) return;
        for(int j=Math.Max(0,y);j<Math.Min(y+height,H);j++) {
            Array.Fill(still,O(c),j*W+a,b-a);
            Array.Fill(depth,layer,j*W+a,b-a);
        }
    }
    void Mast(int x,int y,int h,int c,bool flash)
    {
        Block(x,y-h,1,h,c);
        if(h>22) Block(x-1,y-h/4,3,h/4,c);
        if(flash && x>=0 && x<W) beacons.Add((x,y-h-1,rng.NextDouble()*Math.Tau));
    }
    void City()
    {
        layer=1;
        for(int pass=0;pass<2;pass++) for(int x=-9;x<W;) {
            int w=R(7,27), y=R(385,469)+pass*31;
            double warmth=Math.Clamp((166-Math.Abs(x+w/2-SunX))/62d,0,1);
            int c=Mix(pass==0?0x265061:0x1b374d,pass==0?0x843d50:0x512744,warmth);
            c=Mix(c,0x40365b,rng.NextDouble()*.32);
            Block(x,y,w,H,c);
            Block(x+2,y-R(1,10),w-5,13,c);
            if(w>13) Mast(x+w-5,y,R(7,26),c,false);
            if(R(0,3)==0) Block(x+2,y+1,2,R(5,33),Mix(c,0xffffff,.09));
            for(int j=y+3;j<510;j+=R(2,8)) if(R(0,5)==0) Block(x+2,j,w-4,1,Mix(c,0xffdeca,.16));
            x+=w+R(-2,5);
        }
        layer=2;
        for(int x=-5;x<W;) {
            int w=R(10,31), y=R(420,520);
            double warmth=Math.Clamp((175-Math.Abs(x-SunX))/90d,0,1);
            int c=Mix(0x15273c,0x371e38,warmth);
            if(x<233 || x>655) y-=R(35,83);
            if(R(0,3)==0) {
                Block(x+3,y-11,w-6,14,c);
                Mast(x+w/2,y-10,R(8,25),c,R(0,5)==0);
            }
            Block(x,y,w,H,c);
            Block(x+w-4,y,4,H,Mix(c,0x040519,.27));
            for(int i=x+2;i<x+w-4;i+=3) for(int j=y+4;j<541;j+=4)
                if(R(0,4)==0) Block(i,j,1,1,Mix(c,R(0,4)>0?0x6494be:0xff9e67,rng.NextDouble()*.46));
            x+=w+R(-2,8);
        }
        Tower(18,383,17,1);
        Tower(100,374,26,0);
        Tower(205,392,27,1);
        Tower(293,409,20,1);
        Tower(396,405,15,2);
        Tower(466,438,26,0);
        Tower(540,402,19,1);
        Tower(674,384,23,0);
        // An elevated east-west transit deck glimpsed in the canyon.
        for(int i=0;i<8;i++) {
            int x=i*94;
            Block(x,514,4,H,0x151a2a);
            Block(x-4,514,12,7,0x151a2a);
        }
        Block(0,509,W,6,0x101828);
        for(int i=0;i<W;i+=5) Block(i,511,3,1,R(0,5)==0?0xff9d57:0x435168);
        layer=3;
        Tower(-14,419,44,0);
        Tower(51,345,42,3);
        Tower(34,416,24,0);
        Tower(130,366,25,0);
        Tower(173,332,35,1);
        Tower(153,403,26,3);
        Tower(218,386,28,0);
        Tower(259,467,21,1);
        Tower(327,482,31,0);
        Tower(429,461,18,1);
        Tower(501,438,26,1);
        Tower(574,407,24,0);
        Tower(611,328,42,2);
        Tower(598,454,66,3);
        Tower(684,443,40,0);
        for(int x=-11;x<W;) {
            int w=R(17,44);
            Tower(x,R(508,598),w,R(0,2)==0?0:3);
            x+=w+R(-4,7);
        }
        layer=4;
        for(int x=-17;x<W;) {
            int y=R(585,640),w=R(25,84);
            Block(x,y,w,H,0x060a12);
            Block(x+5,y-5,w-20,9,0x060a12);
            for(int i=0;i<R(2,5);i++) Block(x+R(2,w-6),y-R(4,21),R(1,5),23,0x060a12);
            for(int j=y+3;j<H;j+=6) for(int i=x+4;i<x+w-6;i+=7)
                if(R(0,5)<2) Block(i,j,5,1,R(0,28)==0?0x986741:0x172134);
            x+=w-1;
        }
        for(int j=478;j<H;j++) for(int i=0;i<W;i++) {
            double f=.12*(1-Math.Abs(j-554)/90d)*Math.Pow(.5+.5*Math.Sin(i/53d),2);
            int p=j*W+i;
            if(depth[p]<3) still[p]=Mix(still[p],0xe34a66,f);
        }
    }
    static readonly int[] Lamp=[0xffd966,0xffaf4a,0xffdf87,0xffab55,0x75ddf8,0xff7085,0xffe39d];
    void Tower(int x,int y,int w,int type)
    {
        double warmth=Math.Clamp((180-Math.Abs(x-SunX))/95d,0,1);
        int c=layer==2?Mix(0x112235,0x29182f,warmth):Mix(0x080b15,0x0e1522,rng.NextDouble()*.7);
        int steel=Mix(c,0x5c7daa,.39), edge=Mix(c,0x354461,.27);
        int center=x+w/2;
        if(type==2) {
            Mast(center,y,layer==3?67:31,c,true);
            for(int i=0;i<6;i++) {
                int width=Math.Max(4,(int)(w*(.16+i*.15)));
                int top=y+i*17;
                Block(center-width/2,top,width,19,c);
                for(int j=top+3;j<top+17;j+=3) {
                    Block(center-width/2+1,j,R(2,width-1),1,steel);
                    if(width>=15 && R(0,6)==0) Block(center+1,j,3,1,0xffce77);
                }
            }
            y+=101;
        }
        if(type==1) {
            Block(x+3,y-10,w-6,10,c); Block(x+5,y-15,w-10,9,c);
            Mast(x+6,y-14,R(12,31),c,true);
            Mast(x+w-6,y-14,R(7,20),c,false);
            for(int i=x+5;i<x+w-5;i+=3) Block(i,y-8,2,1,R(0,7)==0?0xff9868:steel);
        }
        if(type==0) {
            Block(x+3,y-R(2,7),w-6,7,c);
            if(R(0,2)==0) Mast(x+w-6,y,R(6,24),c,R(0,2)==0);
        }
        Block(x,y,w,H,c);
        Block(x,y,w,1,edge);
        int face=(type==3?w*2/3:w-4);
        Block(x+face,y+2,w-face,H,Mix(c,0x030610,.6));
        if(type==3) {
            for(int i=0;i<4;i++) Block(x+face-3+i*3,y-4+i*3,5,16,c);
            for(int j=y+6;j<H;j+=3) {
                Block(x+face,j,w-face-2,1,R(0,2)==0?edge:steel);
                if(j%5<2) Block(x+face+2,j,1,2,0x0b1121);
            }
        }
        int sign=R(0,3);
        if(w>30 && y<500) {
            Block(x+3,y+4,w/2,1,steel);
            Block(x+4,y+7,w/3,1,sign==0?0xe64d50:0x405570);
            if(type==3) {
                Block(x+w-4,y+27,1,40,0x942640);
                for(int j=0;j<4;j++) Block(x+w-5,y+26+j*11,2,2,0xf85f5e);
            }
        }
        int dx=type==3?5:3, dy=type==1?4:3;
        int density=R(8,19);
        for(int j=y+(w>30?11:4);j<H;j+=dy) {
            int row=R(0,12);
            if(row==0) continue;
            int tint=Lamp[R(0,Lamp.Length)];
            for(int i=x+2;i<x+face-1;i+=dx) {
                if(R(0,10)<3) continue;
                int width=type==3?R(2,5):1;
                bool lit=R(0,100)<(row==1?density*2:density);
                int value=lit?Mix(c,tint,rng.NextDouble()*.56+.44):Mix(c,steel,rng.NextDouble()*.97+.2);
                if(j>480) value=Mix(value,c,Math.Min(.60,(j-480)*.005));
                Block(i,j,width,1,value);
                if(lit) for(int k=i;k<i+width && k<W;k++) if(k>=0)
                    lights.Add((j*W+k,value,edge,(i+j*W)*.218));
            }
        }
    }
}


