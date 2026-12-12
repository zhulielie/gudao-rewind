using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Gudao {
internal enum AppStage {
    None, Picking, Over, Feeding, Ready, Closing, Waiting, Burning,
    Closed, Reversing, Released, Reopened, Gone
}
internal sealed partial class Machine {
    internal AppStage Stage;
    internal string AppLabel="";
    internal ImageSource AppIcon;
    internal bool GrabHover;
    internal bool BackgroundApp;

    // Separate from the file input, options and the undo stack.
    internal bool OnGrab(Point p) {
        return Stage==AppStage.None && !Committed && !Over && !Reverse && !Returned &&
            (Time==0 || Time==3.4 || Time>=5.79) && new Rect(72,327,78,78).Contains(p);
    }
    static readonly Geometry grabber=Shape("M0,-20 V-9 M-8,-7 L-17,3 -9,15 M8,-7 L17,3 9,15");
    static readonly Geometry scan=Shape("M-57,-13 V-33 Q-57,-43 -47,-43 H-27 M27,-43 H47 Q57,-43 57,-33 V-13 M57,13 V33 Q57,43 47,43 H27 M-27,43 H-47 Q-57,43 -57,33 V13");
    static void Claw(DrawingContext c,Brush pen,double size,double x,double y) {
        Stamp(c,grabber,pen,x,y,4.4,size);
        Dot(c,pen,x,y-7*size,6.2*size,6.2*size);
        Dot(c,pen,x,y+9*size,4*size,4*size);
    }
    void GrabButton(DrawingContext c) {
        bool selected=Stage==AppStage.Picking || GrabHover, glow=selected||Controls;
        c.DrawEllipse(B(selected?"#86F6DB":glow?"#122535":"#DD142332"),
            Stroke(B(selected?"#E8FFF9":glow?"#A5FAE6":"#888CE3D9"),2),new Point(111,366),29,29);
        Claw(c,selected?ink:glow?lamp:B("#BDEEE7"),1,111,368);
    }
    bool AppButton(int i) {
        if(Stage==AppStage.Ready||Stage==AppStage.Waiting)return true;
        if(Stage==AppStage.Closed||Stage==AppStage.Gone)return i!=1;
        return Stage==AppStage.Feeding&&i==2;
    }
    // A generic window avoids implying that the selected app is Gudao itself.
    static readonly ImageSource genericApp=WindowGlyph();
    static ImageSource WindowGlyph() {
        var drawing=new DrawingGroup();
        using(var c=drawing.Open()) {
            c.DrawRoundedRectangle(B("#365994"),null,new Rect(0,0,96,96),18,18);
            c.DrawRoundedRectangle(B("#E7F9FF"),null,new Rect(10,17,76,62),7,7);
            c.DrawRoundedRectangle(B("#31BCA8"),null,new Rect(16,34,64,39),3,3);
            for(int i=0;i<3;i++)Dot(c,ink,20+i*9,26,2.6,2.6);
            Line(c,Brushes.White,30,47,65,47,5);
            Line(c,Brushes.White,30,58,52,58,5);
        }
        var glyph=new DrawingImage(drawing);glyph.Freeze();return glyph;
    }

    void AppLight(DrawingContext c) {
        string status;
        Mood face;
        string color="#8FF9D1";
        switch(Stage) {
            case AppStage.Picking:   status="抓取窗口";face=Mood.Peek;break;
            case AppStage.Over:      status="松手抓取";face=Mood.Peek;break;
            case AppStage.Feeding:   status="正在抓取";face=Time<1.5?Mood.Stars:Mood.Tease;break;
            case AppStage.Ready:     status=Hover==2?"后悔放手":"点火退出";face=Hover==2?Mood.Shy:Mood.Tease;break;
            case AppStage.Closing:   status="等待退出";face=Mood.Peek;color="#FFD187";break;
            case AppStage.Waiting:   status=BackgroundApp?"后台运行":"尚未退出";face=Mood.Wow;color="#FFD187";break;
            case AppStage.Burning:   status="已退出";face=Time<4.3?Mood.Wow:Mood.Shades;color="#FFD187";break;
            case AppStage.Closed:    status="已退出";face=Mood.Shades;break;
            case AppStage.Reversing: status=ReverseFrom>3.4?"正在重开":"正在放手";face=Time<1.6?Mood.Shy:Mood.Dizzy;break;
            case AppStage.Released:  status="已放手";face=Mood.Wink;break;
            case AppStage.Reopened:  status="已重开";face=Mood.Grin;break;
            default:                 status="自行退出";face=Mood.Wow;color="#FFD187";break;
        }
        double beat=0;
        if(SystemParameters.ClientAreaAnimation &&
            (Stage==AppStage.Feeding || Stage==AppStage.Reversing || Stage==AppStage.Burning))
            beat=.5-.5*Math.Cos(Time*5);
        CompactLight(c,face,beat,status,color);
    }
    static readonly Geometry optionsArrow=Shape("M429,873 L440,884 451,873");
    void DrawExitOptions(DrawingContext c) {
        // Extend the skin's own unlettered strip across the baked-in fire mark.
        // The bevel, highlight and hit target stay with the original button.
        var fill=new ImageBrush(Read(Shell(Theme))){
            Viewbox=new Rect(325.0/800,857.0/1000,6.0/800,51.0/1000)
        };
        c.DrawRectangle(fill,null,new Rect(326,857,148,51));
        string color=Theme==4?"#350537":Theme==3?"#4F0A24":Theme==8?"#332103":"#361606";
        Words(c,"选项",381,876,82,31,color);
        c.DrawGeometry(null,Stroke(B(color),5),optionsArrow);
    }
    void DrawApplication(DrawingContext c) {
        AppLight(c);
        if(Stage==AppStage.Waiting)DrawExitOptions(c);
        if(Stage==AppStage.Picking||Stage==AppStage.Over) {
            if(Stage==AppStage.Picking)GrabButton(c);
            if(Info.Length==0) {
                bool pick=Stage==AppStage.Picking;
                if(!pick)c.DrawRoundedRectangle(null,Stroke(lamp,5),new Rect(138,357,523,43),16,16);
                Stamp(c,scan,lamp,400,686,5);
                Claw(c,lamp,1.44,400,687);
            }
            return;
        }
        double t=Time;
        bool moving=Stage==AppStage.Feeding || Stage==AppStage.Reversing || Stage==AppStage.Burning;
        if(t<2.45&&(moving || Stage==AppStage.Released || Stage==AppStage.Reopened))DrawTile(c,t);
        if(t>0)DrawPieces(c,t);
        if(Info.Length!=0||!(Stage==AppStage.Ready || Stage==AppStage.Closing || Stage==AppStage.Waiting))return;
        var name=new FormattedText(String.IsNullOrWhiteSpace(AppLabel)?"应用程序":AppLabel,
            CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,bold,41,B("#F8F9F3"),1);
        name.MaxTextWidth=352;name.MaxLineCount=1;name.Trimming=TextTrimming.CharacterEllipsis;
        double x=400-(name.Width+91)/2;
        const double y=659;
        c.DrawImage(AppIcon??genericApp,new Rect(x,y-35,70,70));
        c.DrawText(name,new Point(x+91,y-name.Height/2));
    }

    void DrawTile(DrawingContext c,double t) {
        double progress=Math.Max(0,Math.Min(1,(t-.16)/2.2));
        c.PushClip(new RectangleGeometry(new Rect(152,0,496,382)));
        c.PushTransform(new TranslateTransform(400,249+274*progress));
        c.PushTransform(new RotateTransform(-4*(1-progress)));
        c.DrawRoundedRectangle(B("#77081522"),null,new Rect(-122,-123,258,258),48,48);
        var card=new LinearGradientBrush(Color.FromRgb(255,255,253),Color.FromRgb(202,237,239),80);
        c.DrawRoundedRectangle(card,Stroke(Brushes.White,3),new Rect(-128,-128,256,256),46,46);
        c.DrawImage(AppIcon??genericApp,new Rect(-113,-113,226,226));
        c.Pop();c.Pop();c.Pop();
    }

    // Each piece uses the corresponding part of the actual icon. Motion is a pure
    // function of the transport clock, so reversing retraces every bounce.
    const int across=10,down=8;
    readonly ImageBrush[] chips=new ImageBrush[across*down];
    static readonly Brush chipShade=B("#99091A23");
    void DrawPieces(DrawingContext c,double t) {
        var image=AppIcon??genericApp;
        c.PushClip(new RectangleGeometry(new Rect(130,552,540,263),13,13));
        if(t>3.4) {
            // Use only the flames, after the original document has burnt away.
            int frame=Math.Min(174,118+(int)Math.Round((t-3.4)*56/2.4));
            c.PushOpacity(Ease((t-3.4)/.45));
            c.DrawImage(Read(frame),new Rect(130,552,540,270));
            c.Pop();
        }
        if(t<3.92) {
            c.PushClip(new RectangleGeometry(new Rect(147,574,506,241)));
            for(int n=0;n<chips.Length;n++) {
                int col=n%across,row=n/across;
                double age=t-(.43+row*.25+(n*37%31)*.004);
                if(age<=0)continue;
                if(chips[n]==null||chips[n].ImageSource!=image){
                    chips[n]=new ImageBrush(image){
                        Viewbox=new Rect((double)col/across,1-(row+1.0)/down,1.0/across,1.0/down)
                    };
                }
                double dx=((n*43%79)-39)/39.0;
                double x=400+(col-4.5)*22.6;
                double destX=400+dx*211;
                double destY=800-(1-Math.Abs(dx))*(n*17%49);
                double fall=.53+(n*33%29)*.006;
                double k=Math.Min(age/fall,1);
                double bounce=Ease((age-fall)/.25);
                double y=558+(destY-558)*k*k-23*Math.Sin(Math.PI*bounce);
                double spin=(n%2==0?1:-1)*(159+n*41%376);
                x+=(destX-x)*k+19*Math.Sin(k*Math.PI)*Math.Sin(n+age*5);
                double tilt=spin*(k+.09*bounce);
                double size=1-Ease((t-3.4-.12*Math.Abs(dx))/.4);
                if(size<=0)continue;
                c.PushTransform(new TranslateTransform(x,y));
                c.PushTransform(new RotateTransform(tilt));
                c.PushTransform(new ScaleTransform(size,size*(1-.65*Math.Sin(k*Math.PI)*Math.Abs(Math.Sin(k*9+n)))));
                var part=new Rect(-11,-14,22,28);
                c.DrawRectangle(chipShade,null,new Rect(-10,-11,22,28));
                c.DrawRectangle(Brushes.AliceBlue,null,part);
                c.DrawRectangle(chips[n],null,part);
                c.Pop();c.Pop();c.Pop();
            }
            c.Pop();
        }
        c.Pop();
    }
}
}
