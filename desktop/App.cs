using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Controls.Primitives;
using System.IO;
using System.Media;
using System.Diagnostics;
using System.Reflection;
using System.Threading;

[assembly: AssemblyFileVersion("1.2.5.0")]
[assembly: AssemblyInformationalVersion("1.2.5")]

namespace Gudao {
internal sealed partial class Gadget : Window {
    internal readonly Vault Store;
    internal readonly Machine Face = new Machine();
    readonly Options options;
    Ticket shown;
    bool confirming;
#if HARNESS
    internal Func<Ticket,FireMode,bool> Decision=delegate{return false;};
#endif
    readonly DispatcherTimer ticks=new DispatcherTimer(),clear=new DispatcherTimer(),delay=new DispatcherTimer();
    readonly Stopwatch watch=new Stopwatch();
    readonly SoundPlayer sound=new SoundPlayer();
    bool running,fx=true;
    double from,to,seconds;
    public Gadget(string root) {
        Store=new Vault(root); Title="后悔牌碎纸机  ·  鼓捣星球"; Icon=Face.Mark;
        options=new Options(root);Face.Theme=options.Theme;Face.Mode=options.Mode;
        WindowStyle=WindowStyle.None; AllowsTransparency=true; ResizeMode=ResizeMode.NoResize;
        Background=Brushes.Transparent; Topmost=true; AllowDrop=true;
        ShowInTaskbar=true; ShowActivated=false;
        Face.AllowDrop=true;
        Content=new Viewbox{Child=Face,Stretch=Stretch.Uniform,AllowDrop=true};
        Resize(344);
        var work=SystemParameters.WorkArea;
        Left=Math.Max(work.Left, work.Right-Width-6);
        Top=Math.Max(work.Top, work.Bottom-Height-12);
        Reload();
        // Keep the shell unobstructed. The help menu contains the full instructions.
        ToolTipService.SetIsEnabled(Face,false);
        MouseEnter+=delegate{Face.Controls=true;Face.Greet();Face.InvalidateVisual();};
        MouseLeave+=delegate{Face.GrabHover=false;Face.Controls=false;Face.Hover=-1;Face.InvalidateVisual();};
        poll.Tick+=delegate{CheckTarget();};
        Point? press=null;
        AppTarget firePress=null;
        LostMouseCapture+=delegate{press=null;firePress=null;CancelPick();};
        MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
            if(Face.Stage==AppStage.Picking){e.Handled=true;PickEnd();return;}
            if(firePress!=null){
                bool fire=firePress==selected&&Machine.Zone(e.GetPosition(Face),true)==1;
                firePress=null;ReleaseMouseCapture();e.Handled=true;
                if(fire&&(Face.Stage==AppStage.Ready||Face.Stage==AppStage.Waiting))Fire();
                return;
            }
            if(!press.HasValue)return;
            bool tap=!Moved(press.Value,e.GetPosition(this)) && Face.OnDisplay(e.GetPosition(Face));
            press=null;ReleaseMouseCapture();e.Handled=true;
            if(tap && !running && !confirming)Face.NextFace();
        };
        MouseMove+=delegate(object o,MouseEventArgs e){
            if(Face.Stage==AppStage.Picking){
                if(e.LeftButton!=MouseButtonState.Pressed)CancelPick();
                return;
            }
            if(press.HasValue && Moved(press.Value,e.GetPosition(this))){
                press=null;ReleaseMouseCapture();
                if(e.LeftButton==MouseButtonState.Pressed)DragMove();
                return;
            }
            var p=e.GetPosition(Face); int zone=Machine.Zone(p,true);
            bool hit=!running&&!confirming&&Face.OnGrab(p);
            if(Face.GrabHover!=hit){
                Face.GrabHover=hit;Face.InvalidateVisual();
            }
            if(Face.Hover!=zone){Face.Hover=zone;Face.InvalidateVisual();}
            Cursor=hit||zone>=0||Face.OnDisplay(p)?Cursors.Hand:Cursors.SizeAll;
        };
        MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
            int zone=Machine.Zone(e.GetPosition(Face),true);
            if(zone==3){Close();return;}
            if(CanTake&&Face.OnGrab(e.GetPosition(Face))){e.Handled=true;PickStart();return;}
            if(!running&&!confirming&&Face.OnDisplay(e.GetPosition(Face))&&CaptureMouse()){
                press=e.GetPosition(this);e.Handled=true;return;
            }
            if(zone==-1){DragMove();return;}
            if(Face.Committed||confirming)return;
            if(InApp){
                if(zone==2)UndoApp();
                // Do not open a tray menu under a mouse button that is still down.
                if(zone==1&&!running&&(Face.Stage==AppStage.Ready||Face.Stage==AppStage.Waiting)){
                    if(CaptureMouse())firePress=selected;
                    e.Handled=true;
                }
                if(zone==0&&HasAppMenu)Menu(true);
                return;
            }
            if(running&&!(zone==2&&!Face.Reverse)){Tip("等一下，机器正在转");return;}
            if(zone==0) Menu(true);
            if(zone==1) Fire();
            if(zone==2) Undo(null);
        };
        MouseRightButtonUp+=delegate{
            if(Face.Stage==AppStage.Picking){CancelPick();return;}
            if(HasAppMenu||(!InApp&&!running&&!confirming&&!Face.Committed))Menu(InApp);
        };
        KeyDown+=delegate(object o,KeyEventArgs e) {
            if(e.Key==Key.Escape){
                if(!InApp)Close();
                else if(Face.Stage==AppStage.Picking)CancelPick();
                else if(Face.Stage==AppStage.Closed)ResetTarget();
                else UndoApp();
                e.Handled=true;return;
            }
            if(e.Key==Key.Z && Keyboard.Modifiers==ModifierKeys.Control&&!Face.Reverse&&!e.IsRepeat&&!confirming&&!Face.Committed)Undo(null);
        };
        PreviewDragEnter+=Drag;PreviewDragOver+=Drag;
        PreviewDragLeave+=delegate{EndOver();};
        PreviewDrop+=Receive;
        ticks.Interval=TimeSpan.FromMilliseconds(1000.0/60);
        ticks.Tick+=delegate{
            double k=Math.Min(1,watch.Elapsed.TotalSeconds/seconds);
            Face.Time=k==1?to:from+(to-from)*k;
            Face.InvalidateVisual();
            if(k>=1)Finish();
        };
        clear.Interval=TimeSpan.FromSeconds(2.3);
        clear.Tick+=delegate {clear.Stop();Face.Info="";Face.AfterAction=false;Face.InvalidateVisual();};
        delay.Tick+=delegate {delay.Stop();if(InApp)ResetTarget();else Reload();};
        StateChanged+=delegate{Face.SyncSmile();Face.InvalidateVisual();};
        Closed+=delegate{lastClosed=null;StopTarget();Face.StopSmile();delay.Stop();ticks.Stop();clear.Stop();sound.Stop();sound.Dispose();};
    }
    void ReturnSoon(int milliseconds=1650){
        delay.Stop();
        delay.Interval=TimeSpan.FromMilliseconds(milliseconds);
        delay.Start();
    }
    internal static bool Moved(Point down,Point now){
        return Math.Abs(down.X-now.X)>=SystemParameters.MinimumHorizontalDragDistance
            || Math.Abs(down.Y-now.Y)>=SystemParameters.MinimumVerticalDragDistance;
    }
    void Resize(double width){
        double dx=Width,dy=Height;
        Width=width;Height=width*1.25;
        if(!Double.IsNaN(dx)){
            var area=SystemParameters.WorkArea;
            Left=Math.Max(area.Left,Math.Min(area.Right-Width,Left+dx-Width));
            Top=Math.Max(area.Top,Math.Min(area.Bottom-Height,Top+dy-Height));
        }
    }
    void Reload(){
        var l=Store.List();Face.Count=l.Count;Face.AfterAction=false;
        shown=l.Count==0?null:l[0];Face.Committed=false;
        if(shown!=null)Face.QuickReopen=false;
        Face.DocName=l.Count==0?"":l[0].Name;
        Face.Time=l.Count>0?3.4:0;Face.Returned=false;Face.Reverse=false;Face.InvalidateVisual();
    }
    void Tip(string s) {
        Face.AfterAction=false;Face.Info=s;clear.Stop();clear.Start();Face.InvalidateVisual();
    }
    void Error(Exception e) {
        MessageBox.Show(this,e.Message,"鼓捣星球 · 操作未完成",MessageBoxButton.OK,MessageBoxImage.Information);
    }
    internal static DragDropEffects DropEffect(string path,DragDropEffects offered) {
        if(AppDrop.IsProgram(path)){
            if((offered&DragDropEffects.Link)!=0)return DragDropEffects.Link;
            if((offered&DragDropEffects.Copy)!=0)return DragDropEffects.Copy;
        }else if((offered&DragDropEffects.Move)!=0)return DragDropEffects.Move;
        return DragDropEffects.None;
    }
    void EndOver(){
        if(Face.Stage==AppStage.Over)AppState(AppStage.None);
        Face.Over=false;Face.InvalidateVisual();
    }
    void Drag(object o,DragEventArgs e) {
        e.Handled=true;e.Effects=DragDropEffects.None;
        if(!CanTake)return;
        try{e.Effects=DropEffect(Vault.FromDrop(e.Data),e.AllowedEffects);}catch{}
        bool program=e.Effects==DragDropEffects.Copy||e.Effects==DragDropEffects.Link;
        bool file=e.Effects==DragDropEffects.Move;
        if(Face.Over!=file||(Face.Stage==AppStage.Over)!=program){
            Face.Over=file;Face.GrabHover=false;
            if(program)ClearHint();
            AppState(program?AppStage.Over:AppStage.None);
        }
    }
    void Receive(object o,DragEventArgs e) {
        e.Handled=true;e.Effects=DragDropEffects.None;EndOver();
        if(!CanTake)return;
        bool program=false;
        try {
            // Resolve the drop exactly once, including for delayed OLE data.
            string path=Vault.FromDrop(e.Data);
            program=AppDrop.IsProgram(path);
            var effect=DropEffect(path,e.AllowedEffects);
            if(effect==DragDropEffects.None)return;
            AcceptPath(path);e.Effects=effect;
        } catch(Exception ex){if(program)AppError(ex);else Error(ex);}
    }
    internal void Accept(IDataObject data){AcceptPath(Vault.FromDrop(data));}
    void AcceptPath(string path) {
        if(!CanTake)throw new IOException("请先完成当前操作。");
        if(AppDrop.IsProgram(path)){SelectApp(AppTarget.FromFile(path));return;}
        var ticket=Store.Hold(path);
        Face.QuickReopen=false;
        shown=ticket;
        Face.Count++;Face.DocName=ticket.Name;
        Animate(0,3.4,2.65,"cut");
    }
    internal void Configure(int theme,FireMode mode) {
        if(InApp||running||confirming||Face.Committed)return;
        options.Save(theme,mode);
        Face.Theme=theme;Face.Mode=mode;
        delay.Stop();clear.Stop();Face.Info="";Reload();
    }
    internal void Wear(int skin) {
        if(InApp||running||confirming||Face.Committed||skin==options.Theme)return;
        options.Save(skin,options.Mode);
        Face.Theme=skin;
        Face.InvalidateVisual();
    }
    void PickSkin(){
        if(running||confirming||Face.Committed)return;
        var picker=new SkinPicker(this,Face);
        bool accept=false;
        confirming=true;
        try{accept=picker.ShowDialog()==true;}
        finally{confirming=false;Face.Theme=options.Theme;Face.InvalidateVisual();}
        if(accept)try{Wear(picker.Choice);}catch(Exception ex){Error(ex);}
    }
    internal void Fire() {
        if(running||confirming||Face.Committed)return;
        if(InApp){
            if(Face.Stage==AppStage.Waiting)Menu(true);
            else ExitApp();
            return;
        }
        if(Face.Time!=3.4||Face.Count==0||shown==null){Tip(Face.Count==0?"先拖入文件或程序":"文件还在，点后悔取回");return;}
        var mode=Face.Mode;
        if(mode!=FireMode.Preview) {
            var current=shown;
            confirming=true;
            try {
#if HARNESS
                if(!Decision(current,mode))return;
#else
                if(new ConfirmFire(this,current,mode).ShowDialog()!=true)return;
#endif
                Store.Commit(current,mode);
                Face.Committed=true;shown=null;Face.Count--;
            } catch(Exception ex) {
                Reload();
#if HARNESS
                throw new IOException("fire failed",ex);
#else
                Error(ex);return;
#endif
            } finally {confirming=false;}
        }
        Animate(3.4,5.8,2.25,"fire");
    }
    internal void Undo(Ticket ticket) {
        if(confirming||Face.Committed||Face.Reverse)return;
        if(InApp){if(ticket==null)UndoApp();return;}
        try {
            var all=Store.List();
            if(all.Count==0){
                if(ticket==null&&Face.QuickReopen&&lastClosed!=null)ReopenLast();
                else Tip("暂存区是空的");
                return;
            }
            Face.QuickReopen=false;
            var t=ticket??all[0];
            Store.Restore(t);Face.DocName=t.Name;Face.Count=all.Count-1;
            var start=Face.Time>0?Face.Time:3.4;
            Animate(start,0,Math.Max(.48,start*.532),"reverse");
        } catch(Exception ex) {
#if HARNESS
            throw new IOException("test restore",ex);
#else
            Error(ex);
#endif
        }
    }
    void Animate(double a,double b,double d,string effect) {
        Face.AfterAction=false;Face.ReverseFrom=b==0?a:0;
        clear.Stop();delay.Stop();Face.Info="";Face.Time=from=a;to=b;seconds=d;
        Face.Over=false; Face.Reverse=b==0;Face.Returned=false;running=true;
        watch.Restart();ticks.Start();Face.InvalidateVisual();
#if !HARNESS
        if(fx)try {
            sound.Stop();
            sound.Stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(effect);sound.Play();
        } catch {}
#endif
    }
    internal void Finish(){
        if(!running)return;
        ticks.Stop();running=false;Face.Time=to;
        if(InApp){AppFinished();return;}
        if(to==0){Face.Reverse=false;Face.Returned=true;ReturnSoon();}
        else if(!Face.Committed && Face.Mode==FireMode.Preview && Face.Info.Length==0){
            Face.AfterAction=true;clear.Stop();clear.Start();
        }
        if(Face.Committed)ReturnSoon();
        Face.InvalidateVisual();
    }
    MenuItem Item(ContextMenu m,string title,Action f){
        var a=new MenuItem{Header=title,Padding=new Thickness(10,6,15,6)};
        a.Click+=delegate{f();};m.Items.Add(a);return a;
    }
    void Menu(bool history){
        var m=new ContextMenu{Placement=PlacementMode.MousePoint,PlacementTarget=Face,FontSize=14};
        if(InApp){if(!HasAppMenu)return;AppMenu(m);}else if(history){
            var l=Store.List();
            if(lastClosed!=null){
                var receipt=lastClosed;
                string label=receipt.Name;
                if(label.Length>32)label=label.Substring(0,29)+"…";
                Item(m,"↶  重新打开  "+label.Replace("_","__"),delegate{if(receipt==lastClosed)ReopenLast();});
                m.Items.Add(new Separator());
            }
            Item(m,l.Count>0?"选择要放回的文件  ·  "+l.Count+" 件":"暂存区是空的",delegate{}).IsEnabled=false;
            foreach(var t in l) {
                var entry=t;
                string n=t.Name;
                if(n.Length>34)n=n.Substring(0,19)+"…"+n.Substring(n.Length-13);
                var line=Item(m,"↶  "+n.Replace("_","__"),delegate{if(!running)Undo(entry);});
                line.ToolTip=t.Original;
            }
            m.Items.Add(new Separator());
            Item(m,"打开暂存目录",delegate{Process.Start("explorer.exe","\""+Store.Root+"\"");});
        } else {
            Item(m,"鼓捣星球  /  后悔牌碎纸机",delegate{}).IsEnabled=false;
            Submenu(m,"点火模式",Options.Modes,(int)Face.Mode,delegate(int i){Configure(Face.Theme,(FireMode)i);});
            Item(m,"更换皮肤    "+Options.Caps[Face.Theme]+"  …",PickSkin);
            Item(m,"打开系统回收站",delegate{Process.Start("explorer.exe","shell:RecycleBinFolder");});
            m.Items.Add(new Separator());
            Item(m,"总在最前",delegate{Topmost=!Topmost;}).IsChecked=Topmost;
            Item(m,"音效",delegate{fx=!fx;if(!fx)sound.Stop();}).IsChecked=fx;
            foreach(var pair in new[]{Tuple.Create("小号",256),Tuple.Create("标准",344),Tuple.Create("大号",448)}) {
                var p=pair;Item(m,p.Item1,delegate{Resize(p.Item2);}).IsChecked=Width==p.Item2;
            }
            m.Items.Add(new Separator());
            Item(m,"用法和文件去向",delegate{MessageBox.Show(this,"抓程序\n拖入正在运行的程序图标，或按住左上角小抓手拖到应用窗口上。点火优先选择应用自己的退出命令。已缩到托盘的程序也可以试着拖入图标。若未退出，按中间按钮查看退出选项。先处理保存提示，必要时核对程序，长按 2 秒强制结束。可能丢失未保存内容或中断下载。\n\n退出前按「后悔」放手，已经发出的退出请求不会撤销。烧完后会自动归位。空仓时按「后悔」重开刚退出的程序。有暂存文件时「后悔」先还原文件，点「记录」可重开程序。重开不带参数，也无法恢复未保存的工作。不会移动程序或快捷方式。\n\n暂存文件\n拖入一个与暂存区同盘的本地文件，按「后悔」放回原位置。「记录」中能选择旧文件。\n\n点火只作用于当前显示的一件。默认保留文件，点火后仍可按「后悔」还原，移入回收站后从系统还原，永久删除需在确认框长按 2 秒，无法撤回。\n\n暂存位置\n"+Store.Root,"后悔牌碎纸机");});
            Item(m,"退出",Close);
        }
        m.IsOpen=true;
    }
    void Submenu(ContextMenu m,string label,string[] values,int selected,Action<int> select){
        var group=Item(m,label+"    "+values[selected],delegate{});
        for(int index=0;index<values.Length;index++){
            int n=index;
            var child=new MenuItem{Header=values[n],IsChecked=n==selected,Padding=new Thickness(10,6,15,6)};
            child.Click+=delegate{try{select(n);}catch(Exception ex){Error(ex);}};
            group.Items.Add(child);
        }
    }
#if !HARNESS
    [STAThread] static void Main(){
        bool first;
        using(var single=new Mutex(true,@"Local\GudaoRewind01",out first)){
            if(!first){MessageBox.Show("碎纸机已经打开，在任务栏切回就行。","鼓捣星球");return;}
            try{
                var app=new Application();
                app.Run(new Gadget(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GudaoRewind","Vault")));
            }catch(Exception e){MessageBox.Show(e.Message,"鼓捣星球");}
        }
    }
#endif
}
}
