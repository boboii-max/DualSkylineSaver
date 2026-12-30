using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;

namespace DualSkylineSaver;

internal sealed class Clock(Preferences prefs) : IDisposable
{
    public Bitmap? Image {get; private set;}
    public Rectangle Bounds {get; private set;}
    long last=-1;
    public void Dispose()=>Image?.Dispose();
    public bool Update(Rectangle monitor, DateTime now)
    {
        if(prefs.Clock==2) return false;
        long key=now.Ticks/(prefs.Seconds?TimeSpan.TicksPerSecond:TimeSpan.TicksPerMinute);
        float s=Math.Min(monitor.Width/360f,monitor.Height/(monitor.Width>monitor.Height?540f:640f));
        int w=(int)(340*s),h=(int)(125*s);
        Bounds=new(monitor.Left+(monitor.Width-w)/2,monitor.Top+(int)(monitor.Height*(prefs.Spaceport?(prefs.Clock==1?.25f:.72f):.84f))-h/2,w,h);
        if(w<8 || h<8) return false;
        if(last==key && Image?.Size==Bounds.Size) return false;
        last=key;
        if(Image?.Size!=Bounds.Size) {
            Image?.Dispose();
            Image=new(w,h,PixelFormat.Format32bppPArgb);
        }
        using var g=Graphics.FromImage(Image);
        g.Clear(Color.Transparent);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.ScaleTransform(s,s);
        using var path=new GraphicsPath();
        path.AddEllipse(1,1,338,123);
        using var shadow=new PathGradientBrush(path) {
            CenterColor=Color.FromArgb(prefs.Spaceport && prefs.Clock==1?105:215,4,7,14),
            SurroundColors=[Color.FromArgb(0,4,7,14)],
            FocusScales=new(.41f,.4f)
        };
        g.FillPath(shadow,path);
        var inv=CultureInfo.InvariantCulture;
        string day=now.ToString("dddd",inv).ToUpperInvariant();
        float step=26;
        using var pen=new Pen(Color.FromArgb(253,251,244),2.6f) {LineJoin=LineJoin.Bevel};
        g.TranslateTransform(170-(day.Length-1)*step*.5f-7,34);
        foreach(char c in day) {
            pen.StartCap=pen.EndCap=(c is 'D' or 'S')?LineCap.Square:LineCap.Flat;
            Letter(g,pen,c);
            g.TranslateTransform(step,0);
        }
        g.ResetTransform();
        g.ScaleTransform(s,s);
        Caption(g,now.ToString("dd MMM, yyyy.",inv).ToUpperInvariant(),64,8.6f);
        string fmt=(prefs.TwelveHour?"h:mm":"HH:mm")+(prefs.Seconds?":ss":"")+(prefs.TwelveHour?" tt":"");
        Caption(g,now.ToString(fmt,inv),83,10.3f);
        return true;
    }
    static void Caption(Graphics g,string text,float y,float size)
    {
        using var font=new FontFamily("Segoe UI");
        using var path=new GraphicsPath();
        using var format=StringFormat.GenericTypographic;
        path.AddString(text,font,(int)FontStyle.Bold,size,PointF.Empty,format);
        var bounds=path.GetBounds();
        using var m=new Matrix();
        m.Translate(170-bounds.Width/2-bounds.X,y-bounds.Height/2-bounds.Y);
        path.Transform(m);
        g.FillPath(Brushes.WhiteSmoke,path);
    }
    static void Letter(Graphics g,Pen pen,char c)
    {
        void L(params PointF[] points)=>g.DrawLines(pen,points);
        void Arc(float x,float y,float w,float h,float angle,float sweep)=>g.DrawArc(pen,x,y,w,h,angle,sweep);
        switch(c) {
            case 'A': L(new(0,14),new(7,0),new(14,14)); break;
            case 'D': L(new(0,1),new(7,1)); Arc(1,1,12,12,-90,180); L(new(7,13),new(0,13)); break;
            case 'E': for(int i=1;i<=13;i+=6) L(new(1,i),new(13,i)); break;
            case 'F': L(new(13,1),new(1,1),new(1,14)); L(new(6,7),new(12,7)); break;
            case 'H': L(new(1,0),new(1,14)); L(new(13,0),new(13,14)); L(new(1,7),new(13,7)); break;
            case 'I': L(new(7,0),new(7,14)); break;
            case 'M': L(new(0,14),new(0,0),new(7,9),new(14,0),new(14,14)); break;
            case 'N': L(new(1,14),new(1,0),new(13,14),new(13,0)); break;
            case 'O': Arc(1,1,12,12,0,360); break;
            case 'R': L(new(1,14),new(1,1),new(9,1)); Arc(5.5f,1,7,7,-90,180); L(new(9,8),new(6,8),new(13,14)); break;
            case 'S': L(new(12,1),new(6,1)); Arc(3,1,6,6,90,180); L(new(6,7),new(9,7)); Arc(6,7,6,6,-90,180); L(new(9,13),new(2,13)); break;
            case 'T': L(new(0,1),new(14,1)); L(new(7,1),new(7,14)); break;
            case 'U': L(new(1,0),new(1,7)); Arc(1,1,12,12,0,180); L(new(13,7),new(13,0)); break;
            case 'W': L(new(-1,0),new(3,14),new(7,6),new(11,14),new(15,0)); break;
            case 'Y': L(new(0,0),new(7,8)); L(new(14,0),new(2,14)); break;
        }
    }
}



