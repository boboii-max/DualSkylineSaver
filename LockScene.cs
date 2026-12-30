namespace DualSkylineSaver;

internal sealed partial class LockScene : Scene
{
    const int Night=0x071527, Blue=0x12263f, Glass=0x35526d, Cloud=0x59869c;
    readonly int crop,skyShift,planetY,planetR;
    readonly bool compact,wide;
    public LockScene(Size viewport=default):base(true)
    {
        double shown=viewport.Width==0 ? H : Math.Min(H,W*viewport.Height/(double)viewport.Width);
        crop=(int)Math.Round((H-shown)*.94);
        wide=crop>68;
        compact=shown<343;
        skyShift=compact?crop-172:(int)(crop*.47);
        planetR=wide?Math.Clamp((int)(shown*.143),23,76):76;
        planetY=Math.Max(174,crop+planetR+(compact?9:17));
        Atmosphere();
        Planet(247,wide?crop+(int)(shown*.206):193,compact?11:17,0);
        Planet(wide?304:312,wide?crop+(int)(shown*.35):259,compact?16:29,1);
        Planet(543,planetY,planetR,2);
        if(compact) CompactPort();
        else { Valley(); Port(); }
        Deck();
    }
    void CompactPort()
    {
        // A panoramic deck with low-profile architecture leaves sky visible at 32:9.
        for(int pass=0;pass<3;pass++) {
            layer=(byte)(pass+1);
            for(int x=-4;x<W;) {
                int w=R(9,29),y=R(490,542)+23*pass;
                int c=pass switch{0=>0x284e66,1=>0x1b384e,_=>0x122940};
                Block(x,y,w,H,c);Block(x+3,y-6,w-6,8,c);
                Block(x+w/2,y-R(7,23),1,26,c);
                for(int j=y+3;j<598;j+=4)
                    if(R(0,3)==0) Block(x+2,j,w-5,1,Mix(c,0x83b4ce,.15));
                x+=w+R(-2,6);
            }
        }
        layer=4;
        for(int j=0;j<41;j++) {
            int span=(int)(89*Math.Sqrt(1-Math.Pow(1-j/53d,2)));
            for(int i=-span;i<=span;i++) {
                double u=i/(1d+span);
                int c=Mix(0xa2deee,Blue,j/41d-u*.15);
                if(Math.Abs(Math.Sin(u*14))<.1 || j%12==10) c=Mix(c,Night,.44);
                Block(68+i,490+j,1,1,c);
            }
        }
        Antenna(67,443,490,3);Antenna(74,456,490,2);
        Antenna(206,451,516,3,true);Unit(193,487,23,60,3);
        Unit(160,519,86,82,5);Unit(0,529,159,71,3);
        Unit(588,501,25,102);Unit(563,480,64,22,4);
        Unit(611,526,98,81,4);Unit(626,512,44,13);
        Antenna(602,457,480,1,true);
        for(int j=0;j<45;j++) Block(735-(int)Math.Sqrt(233*j),554+j,130,1,White);
    }
    void Atmosphere()
    {
        for(int y=0;y<H;y++) {
            int row=y-skyShift;
            int sky=row switch {
                <260=>Mix(0x061325,0x0a1b2d,row/260d),
                <328=>Mix(0x19314b,0x233f59,(row-260)/68d),
                <410=>Mix(0x274c65,0x34647c,(row-328)/82d),
                _=>Mix(0x34647c,0x548790,(row-410)/113d)
            };
            int stripe=row switch {
                241 or 247 or 252 or 255 or 258 or 259=>0x1b3047,
                262 or 264 or 267 or 333 or 336=>0x0e233c,
                321 or 325 or 357 or 405=>0x315671,
                406 or 410=>0x213e57,
                _=>sky
            };
            for(int x=0;x<W;x++) {
                int p=y*W+x;
                double n=Math.Sin(x*.042+y*.03)+.55*Math.Sin(x*.076-y*.066)+Math.Sin(x*.013+y*.05);
                if(x%R(16,73)==0) stripe=sky;
                still[p]=Mix(stripe,0x33516e,Math.Max(0,n*.02+rng.NextDouble()*.023));
                if(R(0,row<255?245:391)==0) {
                    int color=Mix(still[p],R(0,6)==0?0xffedda:0xe3f1ff,.25+rng.NextDouble()*.75);
                    stars.Add((p,color,rng.NextDouble()*6,.6+rng.NextDouble()*1.6));
                }
            }
        }
        for(int i=0;i<180;i++) {
            int y=R(0,2)==0?R(241,268):R(315,338);
            Block(R(-50,W),y+skyShift,R(6,95),1,y>300?0x274c64:R(0,2)==0?0x0a192b:0x172c42);
        }
        for(int i=0;i<24;i++) Block(R(0,W),307+skyShift,R(3,104),1,0x2c4b65);
    }
    void Planet(int cx,int cy,int r,int id)
    {
        layer=1;
        for(int dy=-r;dy<=r;dy++) {
            int w=(int)Math.Sqrt((r+.42)*(r+.42)-dy*dy);
            int band=(int)Math.Round(dy*(id==2?76d:id==1?29d:17d)/r);
            int c=id switch {
                0=>band switch {
                    -14 or -12 or -6 or 5=>0x587a99, >=-4 and <=0=>0x365a78,2 or 4=>0x82accb,
                    _=>Mix(0x486e90,0x99c2d8,(dy+r)/(2d*r))},
                1=>band switch {
                    -26 or -20 or -16 or -11 or -7 or -2 or 0 or 6 or 11=>0x8e365e,
                    -15 or -10 or 3 or 7=>0xfa7081,
                    _=>Mix(0xa73760,0xed5f73,(dy+r)/(2d*r))},
                _=>band switch {
                    -75 or -72 or -69 or -66 or -63 or -60 or -50 or -49 or -33 or -32
                        or 28 or 29 or 48 or 49 or 53 or 56 or 59 or 62 or 65 or 68 or 71 or 74=>0xd9765b,
                    >=-47 and <=-26 or >=22 and <33=>0xffda90,
                    _=>Mix(0xffbf82,0xffac74,Math.Pow(Math.Abs(dy)/(double)r,2))}
            };
            Block(cx-w,cy+dy,w*2+1,1,c);
            if(id==2 && (band==28||band==29||band==-33||band==-32)) for(int x=-w+4;x<w-3;x+=R(6,20))
                Block(cx+x,cy+dy,R(1,4),1,0xffd98b);
            if(id==1 && r>23 && dy>-12 && dy<11 && dy%3==0) Block(cx+R(-24,0),cy+dy,R(5,24),1,0x9f3d64);
        }
        if(id!=2) return;
        void Pit(int x,int y,int size)
        {
            size=Math.Max(1,size*r/76); x=x*r/76; y=y*r/76;
            for(int j=-size;j<=size;j++) for(int i=-size;i<=size;i++) {
                double d=Math.Sqrt(i*i+j*j);
                if(d<=size+.15) Block(cx+x+i,cy+y+j,1,1,
                    d>size*.71?0xffda8f:j>0?0xe79167:0xe2845f);
            }
        }
        Pit(36,-14,7);Pit(55,-17,3);Pit(-10,13,4);Pit(-25,16,3);
        Pit(-2,9,3);Pit(-32,-17,2);Pit(45,10,1);Pit(31,7,1);
    }
    void Valley()
    {
        for(int pass=0;pass<3;pass++) {
            layer=(byte)(pass+1);
            for(int x=-7;x<W;) {
                int w=R(9,29),y=R(357,489)+pass*54+(int)(26*Math.Cos(x*.032));
                int c=Mix(pass switch{0=>0x264964,1=>0x1b3650,_=>0x112338},0x6497af,rng.NextDouble()*.09);
                Block(x,y,w,H,c);
                Block(x+3,y-9,w-6,11,c);
                for(int k=0;k<3;k++) Block(x+R(2,w-2),y-R(7,34),1,37,c);
                if(w>=18) {
                    Block(x+4,y-14,w-8,7,c);
                    Block(x+3,y+1,3,R(12,67),Mix(c,0x83b5ce,.12));
                    for(int j=y+2;j<585;j+=4) if(R(0,4)==0)
                        Block(x+7,j,w-R(8,14),1,Mix(c,0x87b3ca,.19));
                }
                x+=w+R(-3,10);
            }
            for(int y=430;y<598;y++) for(int x=0;x<W;x++) {
                int pos=y*W+x;
                if(depth[pos]==layer) still[pos]=Mix(still[pos],0x43637a,(y-430)*.0013);
            }
        }
    }
    const int Black=0x040918, Metal=0x203854;
    void Unit(int x,int y,int w,int h,int light=0)
    {
        Block(x,y,w,h,Black);
        Block(x+1,y+1,w-2,h-2,0x0c1c32);
        Block(x+1,y+1,w-2,2,Metal);
        Block(x+2,y+4,w-5,h-7,0x11253f);
        Block(x+3,y+h-4,w-6,2,0x071125);
        for(int dx=4;dx<w-6;dx+=R(5,14)) Block(x+dx,y+4,R(1,4),h-7,Black);
        if(h>13) for(int i=0;i<3;i++) {
            int a=R(3,w/2),b=R(5,h-5);
            Block(x+a,y+b,R(3,w-a-1),1,R(0,2)==0?Metal:Black);
        }
        if(light>0) {
            int n=Math.Min(light,(w-6)/5);
            Block(x+3,y+h/2-2,n*5+2,5,Black);
            for(int i=0;i<n;i++) Block(x+4+i*5,y+h/2-1,2,2,R(0,2)==0?0xffb28a:0xd9565b);
        }
    }
    void Antenna(int x,int top,int end,int width,bool blink=false)
    {
        Block(x-width/2,top,width,end-top,Black);
        if(width>2) Block(x-width/2+1,top+2,1,end-top-3,Metal);
        Block(x-width/2-1,(top+end)/2,width+2,6,Blue);
        if(blink) beacons.Add((x,top-1,x*.16));
    }
    void Port()
    {
        layer=4;
        // Ribbed glass dome. Panel seams follow the widening latitude curves.
        for(int y=0;y<61;y++) {
            double theta=Math.Sqrt(1-Math.Pow(1-y/85d,2));
            int span=(int)(116*theta);
            for(int dx=-span;dx<=span;dx++) {
                double u=dx/(span+1d);
                int c=y switch {
                    <10=>Mix(0x87bddc,0xedfbff,(u+.65)/1.4),
                    <22=>Mix(0x608dae,0xb1e0f4,(u+1)*.5),
                    <36=>Mix(0x335a7d,0x87bddc,(u+1)*.5),
                    <47=>Mix(0x162744,0x547fa0,(u+1)*.5),
                    _=>Mix(0x091731,0x385671,(u+1)*.5)
                };
                if(Math.Abs(Math.Sin(u*15.7))<.10 || y is 10 or 11 or 36 or 48) c=Mix(c,Blue,.54);
                if(Math.Abs(Math.Sin(u*36))<.13 && y>4 && y<39 && u>0) c=Mix(c,0xdaecff,.48);
                if(dx>=span-3 && y<47 || y<6 && dx>2) c=0xf5ffff;
                Block(70+dx,375+y,1,1,c);
            }
        }
        for(int i=0;i<4;i++) Antenna(63+i*5,285+Math.Abs(i-1)*19,375,3);
        Block(57,371,26,5,Blue);Block(61,367,20,3,Black);
        Block(64,326,2,6,Silver);Block(71,338,2,13,Glass);
        Block(0,421,179,3,Night);Block(20,427,107,2,Metal);
        Block(0,435,197,H,Black);
        for(int i=0;i<6;i++) {
            Unit(-4,437+i*27,62,23);Unit(61,437+i*27,108,24,i%2==0?3:0);
        }
        Block(0,463,179,12,Black);Block(11,466,119,1,Metal);
        Block(87,445,35,1,0xc34b60);Block(91,446,21,1,0x63283c);
        Antenna(208,Math.Max(226,crop+32),397,2,true);
        Antenna(177,366,422,2);Antenna(231,334,439,1);Antenna(247,363,429,2,true);
        Block(196,322,23,105,Black);
        Unit(202,303,14,111);Unit(191,362,12,73);Unit(215,375,12,68);
        Block(207,312,3,66,Black);
        for(int i=0;i<14;i++) Block(206,317+4*i,4,1,Metal);
        Block(203,300,12,2,Glass);
        Block(169,403,82,153,Black);
        for(int i=0;i<5;i++) Unit(169+i*17,402+i%2*5,17,34,i==0?1:0);
        Unit(169,435,52,31);Unit(222,440,39,27,5);Unit(165,468,104,16);
        Block(168,469,93,1,Glass);Block(173,444,2,9,0xe65466);
        Unit(170,484,91,43);Unit(178,527,95,80,4);
        Unit(248,492,36,17,3);Unit(226,565,76,32,4);
        Block(269,508,10,77,Blue);
        // Elevated docking gantry and articulated control room.
        Block(571,398,22,H,Night);Block(578,389,7,154,Metal);
        Antenna(584,319,388,1,true);Antenna(609,306,399,1);
        Unit(561,347,56,17);Unit(570,363,45,12);
        Block(589,352,24,4,Glass);Block(573,356,13,1,0xbd515a);
        Block(584,375,4,23,Black);Block(596,374,2,52,Blue);
        Unit(564,394,31,44,3);Unit(556,430,44,105);
        Block(555,442,18,4,Glass);Block(555,449,18,1,Metal);
        Unit(536,488,51,122);Unit(577,470,85,138,4);
        Unit(579,456,96,20);Unit(599,446,65,11);
        Unit(631,490,74,119);Unit(671,438,63,22);
        Block(684,454,9,88,Black);Block(698,454,4,78,Blue);
        Block(580,459,87,3,Glass);
        Block(616,448,38,1,Silver);Block(586,448,14,1,Coral);
        for(int y=549;y<598;y++) {
            int edge=741-(int)Math.Sqrt(248*(y-548));
            Block(edge,y,156,1,y<588?White:0xe5f7ff);
            Block(edge+R(7,23),y,8,1,0xe5f3fa);
        }
    }
    void Deck()
    {
        Block(0,598,W,42,Black);
        Block(0,598,W,11,0xf7ffff);Block(0,600,W,7,0xd5e8ee);
        Block(0,606,W,2,Silver);Block(0,608,W,1,Glass);
        Block(0,610,W,7,0x0e2037);Block(0,622,W,2,Blue);
        for(int x=0;x<W;x+=29) {
            Block(x,612,1,4,Glass);Block(x+2,612,1,4,Black);
            Block(x+5,602,13,2,0xbdcfda);Block(x+14,606,9,1,0xeff8fa);
            Block(x+R(2,9),599,12,1,0xf6ffff);
            Block(x+12,624,3,16,Night);Block(x+13,625,1,15,Blue);
            Block(x+20,604,7,1,Silver);Block(x+16,607,6,1,Glass);
        }
    }
}


