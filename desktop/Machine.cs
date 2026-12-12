using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Threading;

namespace Gudao {
internal sealed partial class Machine : FrameworkElement {
    // All coordinates share the design grid of the original animation.
    public double Time;
    public int Count, Hover=-1;
    public bool Reverse, Over, Controls, Returned;
    public string DocName="", Info="";
    public FireMode Mode;
    public int Theme;
    public bool Committed;
    internal bool QuickReopen;
    public BitmapSource Mark { get { return Read(-2); } }
    readonly byte[][] frames=new byte[176+Options.Caps.Length][];
    readonly BitmapSource[] previews=new BitmapSource[Options.Caps.Length];
    static int Shell(int i){return i==0?-1:174+i;}
    public BitmapSource Preview(int i) {
        if(previews[i]!=null)return previews[i];
        using(var stream=new MemoryStream(frames[Shell(i)+2],false)){
            var bitmap=new BitmapImage();
            bitmap.BeginInit(); bitmap.CacheOption=BitmapCacheOption.OnLoad;
            bitmap.StreamSource=stream;bitmap.DecodePixelWidth=400;bitmap.EndInit();bitmap.Freeze();
            var crop=new CroppedBitmap(bitmap,new Int32Rect(26,136,348,361));
            crop.Freeze();previews[i]=crop;return crop;
        }
    }
    readonly Dictionary<int,BitmapSource> cache=new Dictionary<int,BitmapSource>();
    readonly Queue<int> recent=new Queue<int>();
    readonly Typeface bold=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
    readonly Typeface normal=new Typeface("Microsoft YaHei UI");
    public Machine() {
        Width=800;Height=1000;
        using(var br=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("art"))) {
            for (int i=0;i<frames.Length;i++)frames[i]=br.ReadBytes(br.ReadInt32());
        }
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        wake.Tick+=delegate{StepSmile();};
        Loaded+=delegate{SyncSmile();};
        IsVisibleChanged+=delegate{SyncSmile();};
        Unloaded+=delegate{StopSmile();};
    }
    BitmapSource Read(int i) {
        BitmapSource b;
        if(cache.TryGetValue(i,out b))return b;
        using(var s=new MemoryStream(frames[i+2],false)) {
            b=BitmapDecoder.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
            b.Freeze();
        }
        cache.Add(i,b);
        if(i>=0){recent.Enqueue(i); if(recent.Count>8) cache.Remove(recent.Dequeue());}
        return b;
    }
    static SolidColorBrush B(string c) {
        var b=(SolidColorBrush)new BrushConverter().ConvertFromString(c); b.Freeze();return b;
    }
    void Words(DrawingContext c,string value,double x,double y,double w,double sz,string color,bool strong=true) {
        var f=new FormattedText(value,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,
            strong?bold:normal,sz,B(color),1);
        f.TextAlignment=TextAlignment.Center;
        f.MaxTextWidth=w; f.MaxLineCount=1; f.Trimming=TextTrimming.CharacterEllipsis;
        c.DrawText(f,new Point(x-w/2,y-f.Height/2));
    }
    public static int Zone(Point p,bool controls) {
        if(controls && p.Y>=330 && p.Y<405 && p.X>653 && p.X<729)return 3;
        if(p.Y>=837&&p.Y<940 && p.X>=109 && p.X<689) return Math.Min(2,(int)((p.X-109)/192));
        return -1;
    }
    // Etched paper and feed slot, on the same 800 x 1000 grid as the shell.
    static readonly Geometry page=Shape("M370,725 Q361,725 361,716 L361,638 Q361,629 370,629 L415,629 L439,653 L439,716 Q439,725 430,725 Z M415,629 V645 Q415,653 423,653 H439");
    static readonly Geometry feed=Shape("M400,660 V701 M383,685 L400,702 L417,685");
    static readonly Geometry smile=Shape("M549,467 C555,479 571,479 577,467");
    static Geometry Shape(string data) {
        var g=Geometry.Parse(data);g.Freeze();return g;
    }
    static Pen Stroke(Brush b,double width) {
        return new Pen(b,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    }
    static void FeedMark(DrawingContext c,bool active) {
        var edge=B(active?"#FFA3FFE1":"#888CCBCD");
        var ink=B(active?"#FFE8FFF4":"#BC9FEADD");
        c.DrawGeometry(B(active?"#2254ECC8":"#0C95E5E2"),Stroke(edge,4.5),page);
        c.DrawGeometry(null,Stroke(ink,6),feed);
        c.DrawRoundedRectangle(edge,null,new Rect(345,740,110,5),2.5,2.5);
    }
    // Keep the idle display independent of the paper animation's clock.
    bool Idle { get { return Stage==AppStage.None && Time==0 && Count==0 && !Over && !Returned && !Reverse && !Committed; } }
    internal bool CanSmile { get { return Idle && Mode==FireMode.Preview && Info.Length==0; } }
    readonly DispatcherTimer wake=new DispatcherTimer(DispatcherPriority.Background);
    readonly Stopwatch action=new Stopwatch(),lastHello=new Stopwatch();
    // Idle, greeting and play are separate. Only a deliberate tap advances this sequence.
    static readonly Mood[] play={
        Mood.Shy,Mood.Grin,Mood.Love,Mood.Wink,Mood.Cat,Mood.Tease,Mood.Laugh,Mood.Stars,
        Mood.Shades,Mood.Sing,Mood.Peek,Mood.Wow,Mood.Dizzy,Mood.Pout,Mood.Cry,Mood.Doze
    };
    readonly Stopwatch quiet=new Stopwatch();
    int tap;
    Mood mood;
    double expressionMs=-1;
    bool manualStill,sleeping,automatic;
    internal bool AfterAction;
    internal double ReverseFrom;
    internal bool OnDisplay(Point p) {
        return CanSmile && new Rect(449,434,228,58).Contains(p);
    }
    internal Mood ChooseMood() {
        var result=play[tap];
        tap=(tap+1)%play.Length;
        return result;
    }
    internal static Mood IdleMood(long ms) {
        return ms>=45000?Mood.Doze:ms>=14000?Mood.Sing:Mood.Peek;
    }
    // Read display state only. A face cannot initiate or confirm a file operation.
    internal Mood? Reaction {
        get {
            if(Stage!=AppStage.None || Mode!=FireMode.Preview || Committed || (Info.Length>0&&!Over))return null;
            if(Over)return Mood.Peek;
            if(Returned)return Mood.Grin;
            if(Reverse){
                double left=Time/Math.Max(.001,ReverseFrom);
                return left>.72?Mood.Wow:left>.29?Mood.Dizzy:Mood.Grin;
            }
            if(Count<=0)return null;
            if(Time>0 && Time<3.4)return Time<2.5?Mood.Stars:Mood.Shades;
            if(Time>3.4 && Time<5.79)return Time<4.35?Mood.Wow:Mood.Shy;
            if(Hover==2)return Mood.Shy;
            if(Hover==1 && Time==3.4)return Mood.Peek;
            if(AfterAction)return Time>=5.79?Mood.Wink:Mood.Shades;
            return null;
        }
    }
    bool Awake {
        get {
            if(!CanSmile || !IsVisible || !IsLoaded || !SystemParameters.ClientAreaAnimation)return false;
            var window=Window.GetWindow(this);
            return window!=null && window.WindowState!=WindowState.Minimized;
        }
    }
    void Schedule(int ms) {
        wake.Stop();
        wake.Interval=TimeSpan.FromMilliseconds(ms);
        wake.Start();
    }
    internal void StopSmile() {
        wake.Stop();action.Reset();quiet.Reset();
        expressionMs=-1;manualStill=sleeping=automatic=false;
    }
    internal void SyncSmile() {
        if(!Awake){
            if(!manualStill || !CanSmile || !IsVisible)StopSmile();
        }else if(!wake.IsEnabled && !sleeping){
            manualStill=false;quiet.Restart();Schedule(1450);
        }
    }
    internal void Greet() {
        if(!Awake || (lastHello.IsRunning && lastHello.ElapsedMilliseconds<1800))return;
        Respond(sleeping?Mood.Wow:Mood.Wink);
    }
    internal void NextFace() {
        if(CanSmile)Respond(ChooseMood());
    }
    void Respond(Mood choice) {
        StopSmile();quiet.Restart();lastHello.Restart();
        mood=choice;
        if(!SystemParameters.ClientAreaAnimation){
            manualStill=true;expressionMs=420;InvalidateVisual();return;
        }
        action.Restart();StepSmile();
    }
    void StepSmile() {
        if(!Awake){StopSmile();InvalidateVisual();return;}
        if(!action.IsRunning){
            automatic=true;mood=IdleMood(quiet.ElapsedMilliseconds);action.Restart();
        }
        if(automatic && mood==Mood.Doze && action.ElapsedMilliseconds>=930){
            // Hold the sleeping face with no periodic wake-ups until the next interaction.
            wake.Stop();action.Reset();sleeping=true;expressionMs=1000;InvalidateVisual();return;
        }
        int wait=SampleSmile(action.Elapsed.TotalMilliseconds,mood);
        if(wait==0){
            action.Reset();
            long now=quiet.ElapsedMilliseconds;
            long next=!automatic?7500:mood==Mood.Peek?14000:45000;
            wait=(int)Math.Max(1,next-now);
        }
        Schedule(wait);
        InvalidateVisual();
    }
    static double Ease(double t){
        t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);
    }
    // One short accent per expression, with no redraws during the hold.
    internal int SampleSmile(double ms,Mood choice) {
        mood=choice;
        expressionMs=ms>=2100?-1:ms;
        if(expressionMs<0)return 0;
        if(ms>=930 && ms<1850)return (int)Math.Ceiling(1850-ms);
        return 33;
    }
    static readonly Brush lamp=B("#8DF3D4");
    void Ready(DrawingContext c) {
        double t=CanSmile?expressionMs:-1;
        if(t<=100 || t>=2020) {
            double blink=t<0?0:t<=100?Ease(t/90):1-Ease((t-2020)/80);
            double w=11+7*blink,h=21-15*blink;
            foreach(double x in new[]{525.5,600.5})
                c.DrawRoundedRectangle(lamp,null,new Rect(x-w/2,461.5+3*blink-h/2,w,h),w/2,w/2);
            c.PushTransform(new TranslateTransform(0,blink));
            c.PushTransform(new ScaleTransform(1+blink*.06,1,563,467));
            c.DrawGeometry(null,Stroke(lamp,5),smile);
            c.Pop();c.Pop();
        }else{
            double k=t<280?Ease((t-100)/180):1-Ease((t-1850)/170);
            double beat=t<340||t>930?0:Math.Sin(Math.PI*(t-340)/590);
            c.PushTransform(new TranslateTransform(563,463+2*(1-k)));
            c.PushTransform(new ScaleTransform(.88+.12*k,.25+.75*k));
            c.PushOpacity(.58+.42*k);
            DrawMood(c,mood,beat*beat);
            c.Pop();c.Pop();c.Pop();
        }
    }
    static readonly Point grabCenter=new Point(111,366);
    void CompactLight(DrawingContext c,Mood face,double pulse,string led,string color) {
        c.PushTransform(new TranslateTransform(501,463));
        c.PushTransform(new ScaleTransform(.65,.76));
        if(face==Mood.Grin)DrawRelief(c,pulse);
        else DrawMood(c,face,pulse,true);
        c.Pop();c.Pop();
        Words(c,led,612,464,122,27,color);
    }
    void DrawFile(DrawingContext c){
        double t=Time;
        int frame=(int)Math.Round(t*30);
        bool ash=t>=5.79, burning=t>3.4&&!ash, cutting=t>0&&t<3.4;
        bool loading=DocName.Length>0 && (cutting||Reverse||Returned||Count>0);
        if(frame>0){
            c.PushClip(new RectangleGeometry(new Rect(130,552,540,267),13,13));
            c.DrawImage(Read(Math.Min(frame,174)),new Rect(130,552,540,270));
            c.Pop();
        }
        if(loading&&t<2.39) {
            double k=Math.Min(1,Math.Max(0,(t-.02)/2.36));k=k*k*(3-2*k);
            c.PushClip(new RectangleGeometry(new Rect(100,0,600,381)));
            c.PushTransform(new TranslateTransform(400,381+371*k));
            c.PushTransform(new RotateTransform(-2*(1-k)));
            c.DrawRoundedRectangle(B("#44041116"),null,new Rect(-195,-343,401,354),5,5);
            c.DrawRoundedRectangle(B("#FFFCF2"),new Pen(B("#d0cfbd"),2),new Rect(-201,-353,402,360),5,5);
            c.DrawImage(Mark,new Rect(-174,-326,45,45));
            Words(c,"鼓捣星球", -61,-303,134,25,"#222e35");
            string ext=Path.GetExtension(DocName).TrimStart('.').ToUpperInvariant();
            Words(c,ext.Length==0?"FILE":ext,108,-303,121,25,"#227164");
            c.DrawRectangle(B("#228276"),null,new Rect(-173,-264,346,3));
            Words(c,Path.GetFileNameWithoutExtension(DocName),0,-198,368,43,"#232a30");
            Words(c,DocName,0,-138,350,25,"#46626a",false);
            c.DrawRoundedRectangle(B("#E5F1EE"),null,new Rect(-170,-94,340,62),10,10);
            Words(c,Reverse||Returned?"已放回原位置":"本机暂存",0,-65,318,27,"#126C60");
            c.Pop();c.Pop();c.Pop();
        }
        bool idle=Idle;
        if(Over){
            c.DrawRoundedRectangle(B("#E3102D32"),new Pen(B("#78ffe1"),5),new Rect(126,548,548,267),24,24);
            FeedMark(c,true);
            c.DrawRoundedRectangle(null,new Pen(B("#7affd9"),7),new Rect(135,357,528,43),16,16);
        } else if(idle) {
            if(Info.Length==0)FeedMark(c,false);
        } else if(ash&&!Reverse) {
            Words(c,!Committed?"文件还在暂存区":Mode==FireMode.Permanent?"已永久删除":"已移入回收站",400,655,482,46,"#ffbc88");
            Words(c,!Committed?"按「后悔」放回原处":Mode==FireMode.Permanent?"无法用后悔键恢复":"可在系统回收站还原",400,726,504,32,"#fff5e6");
        } else if(t==3.4&&!Reverse&&!Committed) {
            c.DrawRoundedRectangle(B("#DA11232F"),null,new Rect(147,580,506,88),15,15);
            Words(c,DocName,400,603,470,30,"#fffef0");
            Words(c,Mode==FireMode.Preview?"点火后仍可还原":"点火  ·  "+Options.Modes[(int)Mode],400,643,470,32,Mode==FireMode.Permanent?"#ffae86":"#8ff9d1");
        } else if(Returned) {
            Words(c,"已放回原位置",400,686,498,44,"#97ffda");
        }
        if(idle && Mode==FireMode.Preview) {
            Ready(c);
        } else {
            string led=Over?"松手暂存":Reverse?"正在复原":Returned?"已放回":Committed?(Mode==FireMode.Permanent?"已删除":"已回收"):cutting?"正在碎纸":burning?"正在点火":
                Count>0?"暂存 "+Count+" 件":Options.Modes[(int)Mode];
            var color=idle?(Mode==FireMode.Permanent?"#ff987a":"#ffc464"):(burning||cutting)?"#ffc464":"#8ff9d1";
            Mood? reaction=Reaction;
            if(reaction.HasValue && led.Length<=7){
                if(led.Length==7)led=led.Replace(" ","");
                double pulse=0;
                if(SystemParameters.ClientAreaAnimation && !Over && !Returned) {
                    if(Reverse)pulse=Math.Sin(Math.PI*Time/Math.Max(.001,ReverseFrom));
                    else if(cutting)pulse=.5-.5*Math.Cos(Time*5);
                    else if(burning)pulse=.5-.5*Math.Cos((Time-3.4)*5);
                }
                CompactLight(c,reaction.Value,pulse,led,color);
            } else {
                c.DrawEllipse(B(color),null,new Point(471,463),6,6);
                Words(c,led,573,464,179,29,color);
            }
        }
    }
    public void Draw(DrawingContext c){
        double t=Time;
        bool app=Stage!=AppStage.None;
        bool shake=t>0&&t<2.45&&(!app||Stage==AppStage.Feeding||Stage==AppStage.Reversing);
        if(shake)c.PushTransform(new TranslateTransform(Math.Sin(91*t)*1.4,Math.Cos(69*t)*1.3));
        c.DrawImage(Read(Shell(Theme)),new Rect(0,0,800,1000));
        if(app)DrawApplication(c);
        else {
            DrawFile(c);
            if(OnGrab(grabCenter))GrabButton(c);
        }
        if(Info.Length>0&&(!Over||app)) {
            c.DrawRoundedRectangle(B("#ee192834"),null,new Rect(133,607,534,148),24,24);
            Words(c,Info,400,682,508,31,"#ffdf94");
        }
        for(int i=0;i<3;i++) {
            int x=121+i*192;
            bool enabled=app?AppButton(i):!Committed&&(i==0||(i==1?t==3.4:Count>0||(QuickReopen&&Idle)));
            if(!enabled)c.DrawRoundedRectangle(B("#700A1216"),null,new Rect(x,851,174,66),17,17);
            if(Hover==i&&enabled)c.DrawRoundedRectangle(B("#26ffffff"),new Pen(B("#faffff"),4),new Rect(x,850,174,67),17,17);
        }
        if(Controls&&!Over&&Stage!=AppStage.Over) {
            c.DrawEllipse(B(Hover==3?"#be391c":"#EA242322"),new Pen(B("#85ffffff"),2),new Point(689,366),29,29);
            var pen=new Pen(Brushes.White,4);
            c.DrawLine(pen,new Point(679,356),new Point(699,376));c.DrawLine(pen,new Point(699,356),new Point(679,376));
        }
        if(shake)c.Pop();
    }
    protected override void OnRender(DrawingContext c){SyncSmile();Draw(c);}
}
}
