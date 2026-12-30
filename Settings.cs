namespace DualSkylineSaver;

internal sealed class Settings : Form
{
    readonly ComboBox monitor,format,speed,theme;
    readonly CheckBox seconds;
    readonly Font bodyFont=new("Segoe UI",10),titleFont=new("Segoe UI Semibold",15);
    static readonly Color PanelColor=Color.FromArgb(28,38,56);
    static readonly Color Accent=Color.FromArgb(255,184,93);
    public Settings(Preferences prefs)
    {
        Text="Dual Skyline";
        Font=bodyFont;
        BackColor=Color.FromArgb(12,18,29);
        ForeColor=Color.WhiteSmoke;
        ClientSize=new(425,490);
        AutoScaleDimensions=new(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterScreen;
        MaximizeBox=MinimizeBox=false;
        ShowIcon=false;
        using var frame=new Bitmap(425,112);
        var scene=Scene.Create(prefs.Spaceport);
        scene.Render(1);
        using(var g=Graphics.FromImage(frame))
        using(var empty=new Clock(new(Clock:2))) {
            g.TranslateTransform(0,prefs.Spaceport?21:41);
            Program.Paint(g,scene,empty,frame.Size);
        }
        BackgroundImage=new Bitmap(frame);
        BackgroundImageLayout=ImageLayout.None;
        var banner=new PictureBox{Bounds=new Rectangle(0,0,425,112),Image=BackgroundImage,SizeMode=PictureBoxSizeMode.StretchImage};
        Controls.Add(banner);
        Controls.Add(new Label{Text="Dual Skyline",Font=titleFont,Bounds=new(22,126,360,35)});
        theme=Choice("Saver theme",177,prefs.Spaceport?0:1,"Spaceport (锁屏)","Sunset Skyline (落日)");
        monitor=Choice("Clock monitor",221,prefs.Clock,"Right Screen","Left Screen","Off");
        theme.SelectedIndexChanged+=(_,_)=>{
            if(monitor.SelectedIndex!=2) monitor.SelectedIndex=theme.SelectedIndex==0?1:0;
        };
        format=Choice("Time format",265,prefs.TwelveHour?1:0,"24-Hour","12-Hour");
        seconds=new(){Text="Show seconds",Checked=prefs.Seconds,Bounds=new(175,305,220,28),FlatStyle=FlatStyle.Flat};
        Controls.Add(seconds);
        speed=Choice("Animation speed",347,(int)(prefs.Speed*2)-1,"0.5x","1.0x","1.5x");
        var preview=Action("Preview",22,false);
        var save=Action("Save",220,true);
        preview.Click+=(_,_)=>{ using var saver=new Saver(Read()); saver.ShowDialog(this); };
        save.Click+=(_,_)=>{
            try { Read().Save(); Close(); }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Error);
            }
        };
        monitor.SelectedIndexChanged+=(_,_)=>format.Enabled=seconds.Enabled=monitor.SelectedIndex!=2;
        format.Enabled=seconds.Enabled=monitor.SelectedIndex!=2;
        AcceptButton=save;
    }
    Preferences Read()=>new(monitor.SelectedIndex,format.SelectedIndex==1,seconds.Checked,(speed.SelectedIndex+1)*.5,theme.SelectedIndex==0);
    ComboBox Choice(string name,int y,int selected,params string[] options)
    {
        Controls.Add(new Label{Text=name,Bounds=new(24,y+3,148,26)});
        var box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new(175,y,225,30),
            BackColor=PanelColor,ForeColor=ForeColor,FlatStyle=FlatStyle.Flat};
        box.Items.AddRange(options);
        box.SelectedIndex=selected;
        Controls.Add(box);
        return box;
    }
    Button Action(string text,int x,bool primary)
    {
        var b=new Button{Text=text,Bounds=new(x,419,182,43),BackColor=primary?Accent:PanelColor,
            ForeColor=primary?BackColor:ForeColor,FlatStyle=FlatStyle.Flat};
        b.FlatAppearance.BorderSize=0;
        Controls.Add(b);
        return b;
    }
    protected override void Dispose(bool disposing) {
        if(disposing) BackgroundImage?.Dispose();
        base.Dispose(disposing);
        if(disposing) { titleFont.Dispose(); bodyFont.Dispose(); }
    }
}

