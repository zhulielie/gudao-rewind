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

[assembly: AssemblyFileVersion("1.1.2.0")]
[assembly: AssemblyInformationalVersion("1.1.2")]

namespace Gudao {
internal sealed class Gadget : Window {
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
        Face.ToolTip="把文件拖到机身即可暂存，按「后悔」还原。\n拖动机身可移动，右键可换肤或设置点火模式。";
        ToolTipService.SetInitialShowDelay(Face,1650);
        MouseEnter+=delegate{Face.Controls=true;Face.InvalidateVisual();};
        MouseLeave+=delegate{Face.Controls=false;Face.Hover=-1;Face.InvalidateVisual();};
        MouseMove+=delegate(object o,MouseEventArgs e){
            var p=e.GetPosition(Face); int zone=Machine.Zone(p,true);
            if(Face.Hover!=zone){Face.Hover=zone;Face.InvalidateVisual();}
            Cursor=zone>=0?Cursors.Hand:Cursors.SizeAll;
        };
        MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
            int zone=Machine.Zone(e.GetPosition(Face),true);
            if(zone==3){Close();return;}
            if(zone==-1){DragMove();return;}
            if(Face.Committed||confirming)return;
            if(running&&!(zone==2&&!Face.Reverse)){Tip("等一下，机器正在转");return;}
            if(zone==0) Menu(true);
            if(zone==1) Fire();
            if(zone==2) Undo(null);
        };
        MouseRightButtonUp+=delegate{if(!running&&!confirming&&!Face.Committed)Menu(false);};
        KeyDown+=delegate(object o,KeyEventArgs e) {
            if(e.Key==Key.Escape)Close();
            if(e.Key==Key.Z && Keyboard.Modifiers==ModifierKeys.Control&&!Face.Reverse&&!e.IsRepeat&&!confirming&&!Face.Committed)Undo(null);
        };
        PreviewDragEnter+=Drag;PreviewDragOver+=Drag;
        PreviewDragLeave+=delegate{Face.Over=false;Face.InvalidateVisual();};
        PreviewDrop+=Receive;
        ticks.Interval=TimeSpan.FromMilliseconds(1000.0/60);
        ticks.Tick+=delegate{
            double k=Math.Min(1,watch.Elapsed.TotalSeconds/seconds);
            Face.Time=k==1?to:from+(to-from)*k;
            Face.InvalidateVisual();
            if(k>=1)Finish();
        };
        clear.Interval=TimeSpan.FromSeconds(2.3);
        clear.Tick+=delegate {clear.Stop();Face.Info="";Face.InvalidateVisual();};
        delay.Interval=TimeSpan.FromSeconds(1.65);
        delay.Tick+=delegate {delay.Stop();Reload();};
        Closed+=delegate{delay.Stop();ticks.Stop();clear.Stop();sound.Stop();sound.Dispose();};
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
        var l=Store.List();Face.Count=l.Count;
        shown=l.Count==0?null:l[0];Face.Committed=false;
        Face.DocName=l.Count==0?"":l[0].Name;
        Face.Time=l.Count>0?3.4:0;Face.Returned=false;Face.Reverse=false;Face.InvalidateVisual();
    }
    void Tip(string s) {
        Face.Info=s;clear.Stop();clear.Start();Face.InvalidateVisual();
    }
    void Error(Exception e) {
        MessageBox.Show(this,e.Message,"鼓捣星球 · 操作未完成",MessageBoxButton.OK,MessageBoxImage.Information);
    }
    void Drag(object o,DragEventArgs e) {
        e.Handled=true;
        bool ok=false;
        if(!running&&!confirming&&!Face.Committed&&(e.AllowedEffects&DragDropEffects.Move)!=0) {
            try{Vault.FromDrop(e.Data);ok=true;}catch{}
        }
        e.Effects=ok?DragDropEffects.Move:DragDropEffects.None;
        if(Face.Over!=ok){Face.Over=ok;Face.InvalidateVisual();}
    }
    void Receive(object o,DragEventArgs e) {
        e.Handled=true;e.Effects=DragDropEffects.None;Face.Over=false;Face.InvalidateVisual();
        if(running||confirming||Face.Committed||(e.AllowedEffects&DragDropEffects.Move)==0)return;
        try { Accept(e.Data);e.Effects=DragDropEffects.Move; }
        catch(Exception ex){Error(ex);}
    }
    internal void Accept(IDataObject data) {
        if(running||confirming||Face.Committed)throw new IOException("请等待本次动画完成。");
        var ticket=Store.Hold(Vault.FromDrop(data));
        shown=ticket;
        Face.Count++;Face.DocName=ticket.Name;
        Animate(0,3.4,2.65,"cut");
    }
    internal void Configure(int theme,FireMode mode) {
        if(running||confirming||Face.Committed)return;
        options.Save(theme,mode);
        Face.Theme=theme;Face.Mode=mode;
        delay.Stop();clear.Stop();Face.Info="";Reload();
    }
    internal void Wear(int skin) {
        if(running||confirming||Face.Committed||skin==options.Theme)return;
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
        if(Face.Time!=3.4||Face.Count==0||shown==null){Tip(Face.Count==0?"先拖进一个文件":"文件还在，点后悔取回");return;}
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
        try {
            var all=Store.List();
            if(all.Count==0){Tip("暂存区是空的");return;}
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
        ticks.Stop();running=false;Face.Time=to;
        if(to==0){Face.Reverse=false;Face.Returned=true;delay.Start();}
        if(Face.Committed)delay.Start();
        Face.InvalidateVisual();
    }
    MenuItem Item(ContextMenu m,string title,Action f){
        var a=new MenuItem{Header=title,Padding=new Thickness(10,6,15,6)};
        a.Click+=delegate{f();};m.Items.Add(a);return a;
    }
    void Menu(bool history){
        var m=new ContextMenu{Placement=PlacementMode.MousePoint,PlacementTarget=Face,FontSize=14};
        if(history){
            var l=Store.List();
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
            Item(m,"用法和文件去向",delegate{MessageBox.Show(this,"拖入一个与暂存区同盘的本地文件，按「后悔」放回原位置。「记录」中能选择旧文件。\n\n点火只作用于当前显示的一件。默认保留文件，点火后仍可按「后悔」还原，移入回收站后从系统还原，永久删除需在确认框长按 2 秒，无法撤回。\n\n暂存位置\n"+Store.Root,"后悔牌碎纸机");});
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
