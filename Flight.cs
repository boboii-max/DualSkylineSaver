namespace DualSkylineSaver;

internal partial class Scene
{
    void Traffic(double t)
    {
        ReadOnlySpan<int> levels=[351,374,408,427,443,472,491,503,510];
        for(int i=0;i<levels.Length;i++) {
            int dir=i%3==0?-1:1;
            int x=(int)((t*(11+i*2.33)+91+i*179)%760)-20;
            if(dir<0) x=W-x;
            int y=levels[i]+(int)(1.2*Math.Sin(i+t*.7));
            int c=i%2==0?0x9eeaff:0xff7150;
            for(int j=1;j<13;j++) Dot(x-dir*j,y,c,.6-j*.045,2);
            for(int j=0;j<3+i%4;j++) Dot(x+dir*j,y,0x111628,1,2);
            Dot(x,y,c,1,2); Dot(x+dir*2,y-1,0x303d55,1,2);
            Dot(x+dir*(2+i%4),y,0xffda98,1,2);
        }
    }
    // Hand-placed rows from the upper stabilizer to the keel.
    static readonly string[] Ship=[
        "#####################",
        " ###aaaabbbbbbaaaaaa####",
        "   ##ccbccccccccccceeee####",
        "    ###dddaaaaaaaaaaaacccc####",
        "      ###cccccbbbbbbbbbeeeeee######",
        "        ###ddddcccccccccccccdddddddd####",
        "      #####ddddd####ddddd##################",
        "    ##############ddd##########ccccccccc#############",
        "    ##ee##dd##dd########ccccccceeeeeeeeeeeeee##################",
        "     ######d##d##ccccccdddddddddddddddddddddddd###bbbbbbbbbbbbb####",
        "     ##d###d##d#ccccbbbb#############ccccccccddd##ccccccccccccc######",
        "     ##d###d##d#cccccccccdddddddddddddddddddccdd###########################",
        "     ##d###d##d#cccccccccddddddddddddddddddddddd##fffffffffffff##################",
        "     ######d##d##ddcccccccccccccccccdddddddddddd##ggggggggggggg######",
        "    ##ee##dd##dd##############################dd###################",
        "    #################ddddd#######################################",
        "       ###dddddccccccccccccccccc#########",
        "        ###ddccccccbbbeeeeeeee######",
        "      ###cccccbbbbaaaaaa#######",
        "     ##cccbbbaaaaaaa########",
        "   ###bbeeecccccccccc####",
        " ###eeeecccccccccc####",
        "###################"];
    static int Alt(double time)=>(int)Math.Round(288+5*Math.Sin(time*.38)+1.8*Math.Sin(time*.87));
    void Fighter(double t,double travel)
    {

        int x=(int)travel-40, y=Alt(t);
        for(int i=0;i<537;i++) {
            int tx=x+6-i;
            if(tx<0) break;
            int ty=Alt(t-i/44d);
            double opacity=(1-i/537d)*.88*Math.Clamp((776-travel)/72,0,1);
            Dot(tx,ty,0xff4438,opacity);
            Dot(tx,ty+1,0xff714b,opacity*.18);
            Dot(tx,ty-1,0xff4438,opacity*.12);
        }
        if(x>W+70) return;
        Glow(x-1,y,17,0xff4c35,.38);
        for(int k=-1;k<=1;k+=2) {
            int fy=y+3*k;
            int len=(int)(26+3*Math.Sin(24*t+k)+2*Math.Sin(41*t));
            for(int i=0;i<len;i++) {
                int r=(int)(3.2*(1-i/(double)len));
                for(int h=-r;h<=r;h++) {
                    int c=i+Math.Abs(h)*4<8?0xffed90:i+Math.Abs(h)*3<15?0xff9449:0xff4739;
                    Dot(x+6-i,fy+h,c,Math.Min(1,1.55-i/(double)len));
                }
            }
            for(int i=0;i<8;i++) {
                double f=(t*1.83+i*.379+Math.Abs(k+i)*.179)%1;
                Dot(x-(int)(f*57),fy+(int)(k*f*(i%4+2)),0xff914e,1-f);
            }
        }
        for(int j=0;j<Ship.Length;j++) for(int i=0;i<Ship[j].Length;i++) {
            int c=Ship[j][i] switch {
                '#'=>0x080914,'a'=>0x8990a7,'b'=>0x636b88,'c'=>0x434b66,
                'd'=>0x1f243a,'e'=>0xb45359,'f'=>0xffef9d,'g'=>0xe1ad59,_=>0};
            if(c!=0) Dot(x+i,y+j-12,c);
        }
        Glow(x+59,y,6,0xffc555,.16);
        Dot(x+18,y-11,0xff8b66,.65+.35*Math.Sin(t*8));
    }
}


