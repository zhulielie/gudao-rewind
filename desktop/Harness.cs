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
    static byte[] Display(Machine face) {
        // Only read the 240 x 64 status display on the synthetic fixture.
        var vis=new DrawingVisual();
        using(var c=vis.RenderOpen()) {
            c.PushTransform(new TranslateTransform(-443,-431));face.Draw(c);c.Pop();
        }
        var b=new RenderTargetBitmap(240,64,96,96,PixelFormats.Pbgra32);
        b.Render(vis);
        var pixels=new byte[240*64*4];b.CopyPixels(pixels,240*4,0);
        return pixels;
    }
    static void CheckApplications(Gadget g,string folder) {
        foreach(string s in new[]{"退出 Arke","Quit Arke","結束 Arke","Arke beenden","Arke を終了","Выйти из Arke","Sair do Arke","Salir de Arke","Quitter Arke","Arke 종료"})
            Require(TrayExit.ArkeQuit(s),"Arke tray quit label "+s);
        foreach(string s in new[]{"退出","退出登录","Quit Arke Plus","更新到 Arke","退出 Arke 账号","Open Arke","Quit","退出 Arke…","Exit Full Screen","退出 Arke\tUpdate"})
            Require(!TrayExit.ArkeQuit(s),"not an Arke tray quit label "+s);
        foreach(string s in new[]{"退出","退出(&X)","退出 程序甲","退出程序甲","&Quit","Exit","Quit 程序甲\tCtrl+Q","Exit 程序甲"})
            Require(TrayExit.IsQuit(s,"程序甲"),"recognized exit "+s);
        foreach(string s in new[]{"退出登录","退出帐号","退出会议","退出全屏","强制退出","注销","退出另一个程序","退出并清空","Quit Other","Exit Full Screen","Sign out","Quit…","Quit & save","Update and exit"})
            Require(!TrayExit.IsQuit(s,"程序甲"),"not an exit "+s);
        Require(!TrayExit.IsQuit("退出登录","登录")&&!TrayExit.IsQuit("Exit Full Screen","Full Screen"),"account and view commands excluded even on name match");
        foreach(string s in new[]{"退出汽水音乐","退出 汽水音乐","Quit Soda Music","Exit Soda Music"}){
            Require(TrayExit.QuitLabel(s,"SodaMusic","SodaMusic"),"recognized Soda Music exit "+s);
            Require(!TrayExit.QuitLabel(s,"SodaMusic",null),"no aliases without player metadata "+s);
        }
        foreach(string s in new[]{"退出登录","退出账号","退出汽水音乐账号","退出全屏","退出汽水音乐并清空","退出汽水音乐…","Quit Soda Music Player","Exit Full Screen"})
            Require(!TrayExit.QuitLabel(s,"SodaMusic","SodaMusic"),"not a Soda Music exit "+s);
        Require(TrayExit.QuitLabel("退出 蔚蓝笔记","SkyNote","蔚蓝笔记"),"exact product name from local version info");
        Require(!TrayExit.QuitLabel("退出登录","Other","登录"),"exclude account actions for metadata aliases");
        Require(!TrayExit.QuitLabel("退出 蔚蓝笔记账号","SkyNote","蔚蓝笔记"),"no prefix match for account actions");
        Require(TrayExit.PairedTitle("打开小花园","退出 小花园")=="小花园","localized Open and Quit use the same app name");
        foreach(string feature in new[]{"登录","账号","浏览器全屏","账号登录","会议","全屏","清空数据","隐身模式","直播","房间","文件同步","切换用户","团队","注销","下载","A-B","A"})
            Require(TrayExit.PairedTitle("打开"+feature,"退出"+feature)==null,"exclude feature "+feature);
        var face=g.Face;
        var center=new Point(111,366);
        Require(face.ToolTip==null&&!System.Windows.Controls.ToolTipService.GetIsEnabled(face),"no tooltip strip over machine");
        face.QuickReopen=true;
        Require(face.CanSmile && face.OnGrab(center) && TextRuns(face)==0,"restart available without an idle label");
        face.QuickReopen=false;
        Require(face.OnGrab(center)&&!face.OnDisplay(center)&&Machine.Zone(center,true)==-1,"grabber has separate hit area");
        Require(!face.OnGrab(new Point(690,365))&&!face.OnGrab(new Point(563,463))&&!face.OnGrab(new Point(400,880)),"close, smile and fire excluded");
        var all=DragDropEffects.Link|DragDropEffects.Copy|DragDropEffects.Move;
        foreach(var ext in new[]{".exe",".Lnk",".ExE. ",".com",".cmd",".url",".msi",".scr",".appref-ms"}) {
            string p=Path.Combine(folder,"星球画板"+ext);
            Require(Gadget.DropEffect(p,all)==DragDropEffects.Link &&
                Gadget.DropEffect(p,DragDropEffects.Move)==DragDropEffects.None &&
                Gadget.DropEffect(p,DragDropEffects.Move|DragDropEffects.Copy)==DragDropEffects.Copy,
                "program drag never offers move: "+ext.TrimEnd());
        }
        Require(Gadget.DropEffect("note.exe.txt",all)==DragDropEffects.Move &&
                Gadget.DropEffect("note.txt",DragDropEffects.Copy)==DragDropEffects.None,"ordinary file still requires move");
        foreach(var ext in new[]{".exe",".lnk"}) {
            string p=Path.Combine(folder,"本地测试"+ext);
            File.WriteAllText(p,"synthetic");
            Reject(()=>g.Store.Hold(p),"storage independently refuses "+ext);
            Require(File.ReadAllText(p)=="synthetic"&&g.Store.List().Count==0,"no program moved or stored");
        }
        face.AppLabel="星球画板";
        foreach(var stage in (AppStage[])Enum.GetValues(typeof(AppStage))) {
            if(stage==AppStage.None)continue;
            face.Stage=stage;
            Require(!face.CanSmile&&!face.OnGrab(center)&&TextRuns(face)>0,"program view separated: "+stage);
        }
        face.Stage=AppStage.None;face.AppLabel="";
    }
    static void CheckSmile(Machine face) {
        var rest=Display(face);
        var moods=(Mood[])Enum.GetValues(typeof(Mood));
        var seen=new System.Collections.Generic.HashSet<string>();
        Require(face.CanSmile&&face.OnDisplay(new Point(563,463))&&!face.OnDisplay(new Point(400,760))&&!face.OnDisplay(new Point(690,365)),"screen target excludes body and close");
        Require(!Gadget.Moved(new Point(50,60),new Point(50,60))&&Gadget.Moved(new Point(50,60),new Point(130,120)),"tap and move thresholds");
        Mood? last=null;
        for(int pass=0;pass<64;pass++){
            var round=new System.Collections.Generic.HashSet<Mood>();
            foreach(Mood unused in moods){
                Mood next=face.ChooseMood();
                if(last==next||!round.Add(next))throw new Exception("Repeated face");
                last=next;
            }
        }
        Require(moods.Length==16,"64 manual rounds, no immediate repeats");
        Require(Machine.IdleMood(1450)==Mood.Peek&&Machine.IdleMood(14000)==Mood.Sing&&
            Machine.IdleMood(45000)==Mood.Doze,"idle attention follows elapsed time");
        Require(face.ChooseMood()==Mood.Shy && face.ChooseMood()==Mood.Grin && face.ChooseMood()==Mood.Love,"tap sequence starts shy, smile, love");
        face.SampleSmile(100,Mood.Grin);
        var blink=Display(face);
        Require(!blink.SequenceEqual(rest),"blink changes the display");
        foreach(Mood m in moods){
            face.SampleSmile(310,m);var normal=Display(face);
            face.SampleSmile(635,m);var accent=Display(face);
            Require(seen.Add(Convert.ToBase64String(normal))&&!normal.SequenceEqual(rest)&&!accent.SequenceEqual(normal)&&!normal.SequenceEqual(blink)
                && TextRuns(face)==0&&face.SampleSmile(1000,m)==850&&normal.SequenceEqual(Display(face))
                && face.SampleSmile(2100,m)==0&&rest.SequenceEqual(Display(face)),"distinct animated expression and clean return "+m);
        }
        face.SampleSmile(420,Mood.Wink);
        var joy=Display(face);
        face.Over=true;
        var drag=Display(face);
        face.StopSmile();
        Require(!face.CanSmile && !face.OnDisplay(new Point(563,463)) && drag.SequenceEqual(Display(face)) && !joy.SequenceEqual(drag),"drop prompt replaces mood immediately");
        face.Over=false;
        foreach(FireMode mode in new[]{FireMode.RecycleBin,FireMode.Permanent}){
            face.Mode=mode;face.SampleSmile(420,Mood.Love);
            var message=Display(face);face.StopSmile();face.NextFace();
            Require(!face.CanSmile && message.SequenceEqual(Display(face)) && !blink.SequenceEqual(message),"mode warning takes priority "+mode);
            face.Over=true;Require(face.Reaction==null,"no playful drop in "+mode);face.Over=false;
        }
        face.Mode=FireMode.Preview;
        face.Returned=true;Require(!face.CanSmile,"restored status takes priority");face.Returned=false;
        face.Info="提示";Require(!face.CanSmile,"no motion over tip");face.Info="";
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
            CheckApplications(g,dir);
            CheckSmile(g.Face);
            Snap(g.Face,"idle");g.Face.Over=true;Snap(g.Face,"over");
            Require(g.Face.Reaction==Mood.Peek&&TextRuns(g.Face)>0,"valid drag looks curious and retains instruction");
            g.Face.Over=false;
            Reject(()=>g.Accept(Dropped(p,q)),"reject multiple");
            Reject(()=>g.Accept(Dropped(dir)),"reject directory");
            Reject(()=>g.Accept(Dropped(@"\\test.invalid\share\file.txt")),"reject network path without access");
            Require(!g.Face.AfterAction && !g.Face.Reaction.HasValue,"rejected drops get no success reaction");
            g.Accept(Dropped(p));g.Face.Time=.18;Snap(g.Face,"paper");
            Require(!File.Exists(p)&&File.ReadAllBytes(g.Store.List()[0].Data).SequenceEqual(bytes),"hold bytes");
            g.Face.Time=1.7;Snap(g.Face,"cut");
            Require(g.Face.Reaction==Mood.Stars,"paper feed shows stars");
            g.Finish();Snap(g.Face,"held");
            Require(g.Face.Reaction==Mood.Shades&&TextRuns(g.Face)>=3,"successful hold looks proud and retains count");
            g.Face.Hover=2;
            Require(g.Face.Reaction==Mood.Shy,"undo hover looks sheepish");
            g.Face.Hover=-1;g.Fire();g.Face.Time=3.8;
            Require(g.Face.Reaction==Mood.Wow,"surprised at ignition");
            g.Face.Time=4.6;Snap(g.Face,"fire");
            Require(g.Face.Reaction==Mood.Shy,"sheepish during flame");
            g.Finish();Snap(g.Face,"ashes");
            Require(g.Face.Reaction==Mood.Wink&&TextRuns(g.Face)>=3,"wink still shows file status");
            Require(File.ReadAllBytes(g.Store.List()[0].Data).SequenceEqual(bytes),"fire does not delete");
            g.Close();
            g=new Gadget(root);
            Require(g.Face.Count==1&&g.Face.DocName==Path.GetFileName(p),"reopen recognizes storage");
            Require(g.Face.Time==3.4&&TextRuns(g.Face)>=3,"reopen retains name, mode and count");
            Require(!g.Face.CanSmile,"no idle face over stored document");
            Require(!g.Face.Reaction.HasValue,"no stale celebration on startup");
            File.WriteAllText(p,"other");
            Reject(()=>g.Undo(null),"existing name protected");
            Require(!g.Face.Returned && !g.Face.Reverse && g.Face.Reaction==null,"restore conflict never signals success");
            Require(File.ReadAllText(p)=="other"&&File.ReadAllBytes(g.Store.List()[0].Data).SequenceEqual(bytes),"both contents intact");
            File.Move(p,Path.Combine(dir,"other.txt"));
            g.Accept(Dropped(q));g.Finish();
            var older=g.Store.List().Last();
            g.Undo(older);
            Require(g.Face.Reverse&&g.Face.Reaction==Mood.Wow,"undo begins surprised");
            g.Face.Time=1.6;
            Require(g.Face.Reaction==Mood.Dizzy,"rewind looks dizzy");
            g.Finish();
            Require(g.Face.Returned&&g.Face.Reaction==Mood.Grin&&TextRuns(g.Face)>0,"relief follows actual restore");
            Require(File.ReadAllBytes(p).SequenceEqual(bytes)&&!File.Exists(q),"restore by history");
            Snap(g.Face,"back");g.Undo(null);g.Finish();
            Require(File.Exists(q)&&g.Store.List().Count==0,"restore latest");
            g.Accept(Dropped(p));g.Face.Time=1.4;g.Undo(null);
            Require(g.Face.Reaction==Mood.Wow&&g.Face.ReverseFrom==1.4,"interrupted feed scales undo reaction");
            g.Finish();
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
            Require(!test.Face.Reaction.HasValue,"cancelled permanent action stays factual");
            File.WriteAllText(p,"same name, new file");
            test.Decision=(ticket,mode)=>ticket.Dir==target.Dir&&mode==FireMode.Permanent;
            test.Fire();test.Finish();
            Require(!File.Exists(target.Data)&&File.Exists(keep.Data)&&test.Store.List().Count==1,"only confirmed payload deleted");
            Require(test.Face.Committed && !test.Face.Reaction.HasValue,"permanent deletion never celebrates");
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
