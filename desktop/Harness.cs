using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Specialized;
using System.Text;
using System.Diagnostics;
namespace Gudao {
class Harness {
    static string dest=Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
    static void Require(bool result,string reason) { if(!result)throw new Exception(reason); Console.WriteLine("PASS  "+reason); }
    static DataObject Dropped(params string[] paths){
        var obj=new DataObject();var files=new StringCollection(); files.AddRange(paths); obj.SetFileDropList(files);return obj;
    }
    static void Reject(Action test,string reason) {
        bool rejected=false;
        try{test();}catch(IOException){rejected=true;}
        Require(rejected,reason);
    }
    static int TextRuns(Drawing drawing){
        var group=drawing as DrawingGroup;
        if(group!=null)return group.Children.Sum(d=>TextRuns(d));
        return drawing is GlyphRunDrawing?1:0;
    }
    static int TextRuns(Machine face){
        var vis=new DrawingVisual();
        using(var c=vis.RenderOpen()){face.Draw(c);}
        return TextRuns(vis.Drawing);
    }
    static void CheckDisplay(Machine face) {
        for(int i=0;i<Options.Caps.Length;i++) {
            face.Theme=i;
            face.Controls=false;
            int plain=TextRuns(face);
            face.Controls=true;
            Require(plain==0&&TextRuns(face)==0,"quiet idle and pointer over skin "+i);
        }
        face.Controls=false;face.Theme=0;
        face.Over=true;
        Require(TextRuns(face)>0,"drag has release prompt");
        face.Over=false;
        face.Mode=FireMode.RecycleBin;
        Require(TextRuns(face)>0,"recycle mode visible at idle");
        face.Mode=FireMode.Permanent;
        Require(TextRuns(face)>0,"permanent mode visible at idle");
        face.Mode=FireMode.Preview;
    }
    static void Snap(Machine face,string name) {
        var b=new RenderTargetBitmap(1600,2000,96,96,PixelFormats.Pbgra32);
        var vis=new DrawingVisual();
        using(var c=vis.RenderOpen()) {c.PushTransform(new ScaleTransform(2,2));face.Draw(c);c.Pop();}
        b.Render(vis);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));
        using(var s=File.Create(Path.Combine(dest,name+".png")))png.Save(s);
        if(name=="idle"||name=="held"||name=="ashes"||name=="over"||name=="white"||name=="green"){
            var front=new DrawingVisual();
            using(var c=front.RenderOpen()){
                c.PushTransform(new TranslateTransform(-80,-305));
                face.Draw(c);
                c.Pop();
            }
            var panel=new RenderTargetBitmap(640,660,96,96,PixelFormats.Pbgra32);
            panel.Render(front);
            var image=new PngBitmapEncoder();image.Frames.Add(BitmapFrame.Create(panel));
            using(var file=File.Create(Path.Combine(dest,name+"-front.png")))image.Save(file);
        }
    }
    static void Record(Gadget g,string sample) {
        const int W=1600,H=2000;
        var start=new ProcessStartInfo("ffmpeg.exe","-v error -y -f rawvideo -pixel_format bgra -s 1600x2000 -r 30 -i pipe:0 -an -pix_fmt yuv420p -c:v libx264 -crf 14 -preset veryfast -movflags +faststart ../../film/assets/widget.mp4"){
            RedirectStandardInput=true,WorkingDirectory=dest,CreateNoWindow=true,UseShellExecute=false
        };
        using(var ff=Process.Start(start)){
            var data=new byte[4*H*W];
            using(var pipe=ff.StandardInput.BaseStream){
                for(int n=0;n<330;n++) {
                    if(n==102)g.Face.Over=true;
                    if(n==116){g.Accept(Dropped(sample));Require(!File.Exists(sample)&&g.Store.List().Count==1,"capture used real file move");}
                    if(n>=116&&n<196)g.Face.Time=3.4*(n-116)/80;
                    if(n==196)g.Finish();
                    if(n==204){g.Face.Hover=1;g.Fire();}
                    if(n==212)g.Face.Hover=-1;
                    if(n>=204&&n<272)g.Face.Time=3.4+2.4*(n-204)/68;
                    if(n==272)g.Finish();
                    if(n==0||n==102||(n>=116&&n<=196)||(n>=204&&n<=272)) {
                        var painter=new DrawingVisual();
                        using(var c=painter.RenderOpen()) {
                            c.DrawRectangle(new SolidColorBrush(Color.FromRgb(17,35,53)),null,new Rect(0,0,W,H));
                            c.PushTransform(new ScaleTransform(2,2));g.Face.Draw(c);c.Pop();
                        }
                        var bm=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);bm.Render(painter);bm.CopyPixels(data,4*W,0);
                        if(n%10==0){GC.Collect();GC.WaitForPendingFinalizers();}
                    }
                    pipe.Write(data,0,data.Length);
                }
            }
            ff.WaitForExit();
            Require(ff.ExitCode==0,"encode app footage");
        }
        g.Undo(null);g.Finish();Require(File.Exists(sample),"captured file put back");
    }
    [STAThread] static int Main(string[] args){
        try{
            var a=new Application();
            var dir=Directory.CreateDirectory(Path.Combine(dest,"run-"+Guid.NewGuid().ToString("N"))).FullName;
            string root=Path.Combine(dir,"vault"),p=Path.Combine(dir,"年终奖发放单.txt"),q=Path.Combine(dir,"周末加班通知.txt");
            byte[] bytes=Encoding.UTF8.GetBytes("年终奖发放单\r\n实发金额  ¥ 88,000.00  (演示)");
            File.WriteAllBytes(p,bytes);File.WriteAllText(q,"周六 08:00");
            var g=new Gadget(root);
            Require(g.AllowDrop && g.Topmost && g.AllowsTransparency,"drop enabled, topmost, transparent");
            CheckDisplay(g.Face);
            Snap(g.Face,"idle");g.Face.Over=true;Snap(g.Face,"over");g.Face.Over=false;
            Reject(()=>g.Accept(Dropped(p,q)),"reject multiple");
            Reject(()=>g.Accept(Dropped(dir)),"reject directory");
            Reject(()=>g.Accept(Dropped(@"\\test.invalid\share\file.txt")),"reject network path without access");
            g.Accept(Dropped(p));g.Face.Time=.18;Snap(g.Face,"paper");
            Require(!File.Exists(p)&&File.ReadAllBytes(g.Store.List()[0].Data).SequenceEqual(bytes),"hold bytes");
            g.Face.Time=1.7;Snap(g.Face,"cut");g.Finish();Snap(g.Face,"held");g.Fire();g.Face.Time=4.6;Snap(g.Face,"fire");g.Finish();Snap(g.Face,"ashes");
            Require(File.ReadAllBytes(g.Store.List()[0].Data).SequenceEqual(bytes),"fire does not delete");
            g.Close();
            g=new Gadget(root);
            Require(g.Face.Count==1&&g.Face.DocName==Path.GetFileName(p),"reopen recognizes storage");
            Require(g.Face.Time==3.4&&TextRuns(g.Face)>=3,"reopen retains name, mode and count");
            File.WriteAllText(p,"other");
            Reject(()=>g.Undo(null),"existing name protected");
            Require(File.ReadAllText(p)=="other"&&File.ReadAllBytes(g.Store.List()[0].Data).SequenceEqual(bytes),"both contents intact");
            File.Move(p,Path.Combine(dir,"other.txt"));
            g.Accept(Dropped(q));g.Finish();
            var older=g.Store.List().Last();
            g.Undo(older);g.Finish();
            Require(File.ReadAllBytes(p).SequenceEqual(bytes)&&!File.Exists(q),"restore by history");
            Snap(g.Face,"back");g.Undo(null);g.Finish();
            Require(File.Exists(q)&&g.Store.List().Count==0,"restore latest");
            g.Accept(Dropped(p));g.Face.Time=1.4;g.Undo(null);g.Finish();
            Require(File.ReadAllBytes(p).SequenceEqual(bytes),"undo partway");
            using(var fs=new FileStream(p,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                Reject(()=>g.Accept(Dropped(p)),"locked file intact");
            Require(File.Exists(p)&&g.Store.List().Count==0,"no residue");
            g.Close();
            var test=new Gadget(root);
            Require(test.Face.Mode==FireMode.Preview,"initial mode is effects only");
            string prefs=Path.Combine(dir,"preferences-v1.txt");
            File.WriteAllLines(prefs,new[]{"熊猫团子","只放特效"});
            var legacy=new Options(root);
            Require(legacy.Theme==7&&legacy.Mode==FireMode.Preview&&Options.Modes[0]=="保留文件","old preferences and new label");
            legacy.Save(7,FireMode.Preview);
            Require(File.ReadAllLines(prefs)[1]=="只放特效","roundtrip for older clients");
            test.Configure(1,FireMode.Permanent);
            Snap(test.Face,"white");test.Close();
            test=new Gadget(root);
            Require(test.Face.Theme==1&&test.Face.Mode==FireMode.Permanent,"cap and mode persisted");
            test.Accept(Dropped(q));test.Finish();
            var trial=test.Store.List().First();
            for(int n=0;n<Options.Caps.Length;n++){
                test.Wear(n);var saved=new Options(root);
                Require(saved.Theme==n&&test.Face.Theme==n&&saved.Mode==FireMode.Permanent&&test.Face.Mode==saved.Mode
                    &&test.Face.Time==3.4&&test.Face.DocName==Path.GetFileName(q)&&File.Exists(trial.Data)
                    &&test.Face.Preview(n).PixelWidth>1,"skin and persistence "+n);
            }
            test.Wear(1);
            test.Accept(Dropped(p));test.Finish();
            var keep=test.Store.List().Last();var target=test.Store.List().First();
            test.Fire();
            Require(File.Exists(target.Data)&&test.Store.List().Count==2,"cancel cannot remove anything");
            File.WriteAllText(p,"same name, new file");
            test.Decision=(ticket,mode)=>ticket.Dir==target.Dir&&mode==FireMode.Permanent;
            test.Fire();test.Finish();
            Require(!File.Exists(target.Data)&&File.Exists(keep.Data)&&test.Store.List().Count==1,"only confirmed payload deleted");
            Require(File.ReadAllText(p)=="same name, new file","permanent action preserves new namesake");
            test.Undo(null);Require(File.Exists(keep.Data),"no accidental undo of previous ticket");
            test.Close();
            test=new Gadget(root);
            test.Undo(null);test.Finish();
            test.Configure(2,FireMode.RecycleBin);Snap(test.Face,"green");
            Require(new RecycleGuard().PreDeleteItem(0,IntPtr.Zero)<0,"block shell fallback without recycle flag");
            string collision=Path.Combine(dir,"same.txt");File.WriteAllText(collision,"first");
            test.Accept(Dropped(collision));test.Finish();File.WriteAllText(collision,"second");
            test.Decision=delegate{return true;};
            Reject(()=>test.Fire(),"bin collision blocked");
            Require(File.ReadAllText(collision)=="second"&&File.Exists(test.Store.List().First().Data),"bin collision keeps both");
            File.Move(collision,Path.Combine(dir,"duplicate.txt"));test.Undo(null);test.Finish();test.Close();
            if(args.Contains("recycle")){
                var bin=new Gadget(root);
                string scratch=Path.Combine(dir,"Gudao-Recycle-Test-"+Guid.NewGuid().ToString("N")+".txt");
                File.WriteAllText(scratch,"Disposable test created by Gudao Rewind.");
                bin.Accept(Dropped(scratch));bin.Finish();
                bin.Decision=(ticket,mode)=>ticket.Original==scratch&&mode==FireMode.RecycleBin;
                bin.Fire();bin.Finish();
                Require(!File.Exists(scratch)&&bin.Store.List().Count==0&&bin.Face.Committed,"system recycle operation");
                Console.WriteLine(Path.GetFileName(scratch));
                bin.Close();
            }
            test=new Gadget(root);test.Configure(0,FireMode.Preview);
            for(int n=0;n<Options.Caps.Length;n++){test.Wear(n);Snap(test.Face,"skin-"+n);}
            test.Wear(0);
            var gallery=new SkinPicker(null,test.Face);
            Require(gallery.Tiles.Children.Count==Options.Caps.Length,"gallery count");
            var body=(FrameworkElement)gallery.Content;
            body.Measure(new Size(630,684));body.Arrange(new Rect(0,0,630,684));body.UpdateLayout();
            var thumb=new RenderTargetBitmap(856,930,96.0*856/630,96.0*930/684,PixelFormats.Pbgra32);thumb.Render(body);
            var galleryImage=new PngBitmapEncoder();galleryImage.Frames.Add(BitmapFrame.Create(thumb));
            using(var output=File.Create(Path.Combine(dest,"picker.png")))galleryImage.Save(output);
            gallery.Close();test.Close();
            if(args.Contains("film")){
                var w=new Gadget(root);
                string sample=Path.Combine(dir,"周报第38稿.txt");
                File.WriteAllText(sample,"演示文件"); Record(w,sample);
                w.Close();
            }
            return 0;
        } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
    }
}
}
