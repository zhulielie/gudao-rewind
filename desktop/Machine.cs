using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;

namespace Gudao {
internal sealed class Machine : FrameworkElement {
    // All coordinates share the design grid of the original animation.
    public double Time;
    public int Count, Hover=-1;
    public bool Reverse, Over, Controls, Returned;
    public string DocName="", Info="";
    public FireMode Mode;
    public int Theme;
    public bool Committed;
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
    static void Ready(DrawingContext c) {
        var light=B("#8DF3D4");
        c.DrawRoundedRectangle(light,null,new Rect(520,451,11,21),5.5,5.5);
        c.DrawRoundedRectangle(light,null,new Rect(595,451,11,21),5.5,5.5);
        c.DrawGeometry(null,Stroke(light,5),smile);
    }
    public void Draw(DrawingContext c){
        double t=Time;
        int frame=(int)Math.Round(t*30);
        bool ash=t>=5.79, burning=t>3.4&&!ash, cutting=t>0&&t<3.4;
        bool loading=DocName.Length>0 && (cutting||Reverse||Returned||Count>0);
        if(t>0&&t<2.45)c.PushTransform(new TranslateTransform(Math.Sin(91*t)*1.4,Math.Cos(69*t)*1.3));
        c.DrawImage(Read(Shell(Theme)),new Rect(0,0,800,1000));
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
        bool idle=t==0&&!loading&&!Over&&!Returned&&!Reverse&&!Committed&&Count==0;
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
        if(Info.Length>0&&!Over) {
            c.DrawRoundedRectangle(B("#ee192834"),null,new Rect(133,607,534,148),24,24);
            Words(c,Info,400,682,508,31,"#ffdf94");
        }
        if(idle && Mode==FireMode.Preview) {
            Ready(c);
        } else {
            string led=Over?"松手暂存":Reverse?"正在复原":Returned?"已放回":Committed?(Mode==FireMode.Permanent?"已删除":"已回收"):cutting?"正在碎纸":burning?"正在点火":
                Count>0?"暂存 "+Count+" 件":Options.Modes[(int)Mode];
            var color=idle?(Mode==FireMode.Permanent?"#ff987a":"#ffc464"):(burning||cutting)?"#ffc464":"#8ff9d1";
            c.DrawEllipse(B(color),null,new Point(471,463),6,6);
            Words(c,led,573,464,179,29,color);
        }
        for(int i=0;i<3;i++) {
            int x=121+i*192;
            bool enabled=!Committed&&(i==0||(i==1?t==3.4:Count>0));
            if(!enabled)c.DrawRoundedRectangle(B("#700A1216"),null,new Rect(x,851,174,66),17,17);
            if(Hover==i&&enabled)c.DrawRoundedRectangle(B("#26ffffff"),new Pen(B("#faffff"),4),new Rect(x,850,174,67),17,17);
        }
        if(Controls&&!Over) {
            c.DrawEllipse(B(Hover==3?"#be391c":"#EA242322"),new Pen(B("#85ffffff"),2),new Point(689,366),29,29);
            var pen=new Pen(Brushes.White,4);
            c.DrawLine(pen,new Point(679,356),new Point(699,376));c.DrawLine(pen,new Point(699,356),new Point(679,376));
        }
        if(t>0&&t<2.45)c.Pop();
    }
    protected override void OnRender(DrawingContext c){Draw(c);}
}
}
