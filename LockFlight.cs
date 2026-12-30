namespace DualSkylineSaver;

internal sealed partial class LockScene
{
    public override void Render(double t)
    {
        Starfield(t);
        for(int j=0;j<10;j++) {
            int x=543+(int)((-54+(t*3.1+j*16)%96)*planetR/76);
            int y=planetY+(-29+j*6)*planetR/76;
            double strength=.065+.055*Math.Sin(t+j);
            for(int i=0;i<8;i++) Dot(x+i,y,0xffefb7,strength);
        }
        foreach(var b in beacons) {
            double f=.24+.76*Math.Pow(Math.Max(0,Math.Sin(t*3+b.phase)),4);
            Glow(b.x,b.y,7,0xff3244,f*.4);
            for(int i=-1;i<=0;i++) for(int j=-3;j<=0;j++) Dot(b.x+i,b.y+j,0xff5264,f);
        }
        for(int j=0;j<12;j++) {
            int y=343+j*15;
            int dir=j%3==0?1:-1;
            int x=(int)((t*(31+j*1.75)+181*j)%830)-45;
            if(dir<0) x=W-x;
            int c=j%2==0?0xff6771:0xb2e8ff;
            Vapor(x,y,dir,23,c,.7,2);
            for(int k=0;k<8;k++) Dot(x+dir*k,y,k==0?c:Night,1,2);
            Dot(x+dir*3,y-1,Blue,1,2);
        }
        int cy=compact?495:wide?Math.Max(310,crop+142):279;
        int heavy=834-(int)((t*23+153)%953);
        Blit(Cruiser,heavy,cy,-1,.56);
        for(int j=0;j<2;j++) Jet(heavy,cy+7+j*8,-1,16,2,0xee4460,t+j);
        int arrow=(int)((t*74+178)%1000)-147;
        int ay=(compact?522:wide?cy+44:354)+(int)(Math.Sin(t*.6)*5);
        Vapor(arrow,ay,1,116,0xeffaff,.98,3);
        Jet(arrow,ay,1,12,2,0xabddff,t,3);
        Blit(Arrow,arrow,ay-7,1,.46,3);
        int patrol=838-(int)((t*42+285)%933);
        Blit(Patrol,patrol,compact?470:wide?cy+22:327,-1,.58,3);
        for(int j=0;j<2;j++) Jet(patrol,(compact?471:wide?cy+23:328)+j*9,-1,14,1,0xff5c6a,t,3);
        int scout=(int)((t*93+34)%919)-100;
        Vapor(scout,420,1,58,0xf7ffff,.88,2);
        Blit(Scout,scout,418,1,.35,2);
        int speeder=875-(int)((t*104+27)%972);
        Vapor(speeder,compact?539:443,-1,123,0xe63852,.89);
        Vapor(speeder,compact?540:444,-1,94,0xe63852,.71);
        Jet(speeder,compact?539:443,-1,34,3,0xff4053,t);
        Blit(Delta,speeder,compact?533:437,-1,.45);
        for(int x=0;x<W;x+=36) {
            double f=.16+.84*Math.Pow(Math.Max(0,Math.Cos(x*.022-t*2.4)),5);
            Glow(x,610,5,0x5ad7ff,.3*f);
            for(int i=0;i<4;i++) Dot(x+i,610,0x92efff,f);
        }
        // Fixed interceptor on deck, nose facing the arrival lane.
        for(int j=0;j<9;j++) {
            Dot(504+j,589+j,Silver); Dot(489-j,589+j,Silver);
            Dot(485+j,597,Ink); Dot(507+j,597,Ink);
        }
        Blit(Arrow,534,559,-1,1.03);
        Jet(530,576,-1,8,3,0xff5a4f,t);
        Glow(530,576,8,0xff5747,.37+.08*Math.Sin(t*7));
        // Cargo cycle: idle, heat up, rise, depart; a new hull taxis in from the west.
        double p=t%24;
        static double Ease(double v) { v=Math.Clamp(v,0,1); return v*v*(3-2*v); }
        double lift=Ease((p-4)/4)-Ease((p-19)/4);
        int sx=p<16 ? 31+(int)(12*Math.Pow(Math.Max(0,p-6.4),2)) : -175+(int)(206*Ease((p-16)/5));
        int sy=535-(int)(89*lift);
        double thrust=.21+.79*(Ease((p-2.5)/2)-Ease((p-19)/3));
        double gearLength=10*(1-lift);
        for(int j=0;j<gearLength;j++) {
            Dot(sx+50+j,sy+53+j,Silver);Dot(sx+51+j,sy+53+j,Steel);
            Dot(sx+14-j,sy+53+j,Silver);
        }
        if(lift<.02) {
            for(int i=0;i<13;i++) { Dot(sx+53+i,597,Deep); Dot(sx+i,597,Deep); }
        }
        Vapor(sx,sy+36,1,(int)(thrust*174),0xff3449,thrust*.88);
        Jet(sx,sy+36,1,(int)(14+thrust*48),6,0xff4237,t);
        Glow(sx,sy+36,15,0xff5d42,.52*thrust);
        Blit(Shuttle,sx,sy,1);
    }
}


