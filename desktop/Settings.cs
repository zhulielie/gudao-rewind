using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Gudao {
internal enum FireMode { Preview, RecycleBin, Permanent }
internal sealed class Options {
    public int Theme;
    public FireMode Mode;
    public static readonly string[] Modes={"保留文件","移入回收站","永久删除"};
    // 保持 v1.1 的设置文件兼容。界面只使用 Modes。
    static readonly string[] ModeKeys={"只放特效","移入回收站","永久删除"};
    public static readonly string[] Caps={"深空蓝","珍珠白","松石绿","樱花汽水","午夜霓虹","胡桃木","极地冰川","熊猫团子","重工黄"};
    readonly string file;
    public Options(string root) {
        file=Path.Combine(Directory.GetParent(root).FullName,"preferences-v1.txt");
        // Invalid options must always fall back to preview.
        try {
            if(!File.Exists(file))return;
            var data=File.ReadAllLines(file);
            if(data.Length!=2)return;
            int n=Array.IndexOf(Caps,data[0]),m=Array.IndexOf(ModeKeys,data[1]);
            if(n>=0&&m>=0){Theme=n;Mode=(FireMode)m;}
        } catch(IOException){} catch(UnauthorizedAccessException){}
    }
    public void Save(int theme,FireMode mode) {
        string next=file+Guid.NewGuid().ToString("N");
        File.WriteAllLines(next,new[]{Caps[theme],ModeKeys[(int)mode]});
        if(File.Exists(file)) File.Replace(next,file,null); else File.Move(next,file);
        Mode=mode;Theme=theme;
    }
}
internal sealed class ConfirmFire : Window {
    readonly Stopwatch hold=new Stopwatch();
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly Button action=new Button();
    readonly ProgressBar bar=new ProgressBar();
    static Brush ColorOf(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
    public ConfirmFire(Window parent,Ticket item,FireMode mode) : this(parent,item.Name,item.Original,mode==FireMode.Permanent,0){}
    public ConfirmFire(Window parent,string name,string location,int pid) : this(parent,name,location,true,pid){}
    ConfirmFire(Window parent,string name,string location,bool permanent,int pid) {
        bool app=pid>0;
        Owner=parent;Width=440;SizeToContent=SizeToContent.Height;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        ShowInTaskbar=false;ResizeMode=ResizeMode.NoResize;Topmost=true;Background=ColorOf("#172234");Foreground=Brushes.White;
        Title="鼓捣星球 · 点火确认";FontFamily=new FontFamily("Microsoft YaHei UI");
        var panel=new StackPanel{Margin=new Thickness(24)};Content=panel;
        panel.Children.Add(new TextBlock{Text=app?"强制结束这一个进程？":permanent?"永久删除这一个文件？":"把这个文件移到回收站？",FontSize=21,FontWeight=FontWeights.Bold});
        var path=new StackPanel();
        path.Children.Add(new TextBlock{Text=app?name+"  ·  PID "+pid:name,TextWrapping=TextWrapping.Wrap,FontSize=17,FontWeight=FontWeights.Bold,Foreground=ColorOf("#ffcf73")});
        path.Children.Add(new TextBlock{Text=location,TextWrapping=TextWrapping.Wrap,FontSize=13,Margin=new Thickness(0,6,0,0),Foreground=ColorOf("#c6d5e2")});
        panel.Children.Add(new Border{Child=path,Margin=new Thickness(0,16,0,14),Padding=new Thickness(12),CornerRadius=new CornerRadius(8),Background=ColorOf("#0e1724")});
        panel.Children.Add(new TextBlock{Text=app?"可能中断下载或丢失未保存的内容。「后悔」只能重开程序。长按满 2 秒立即结束，提前松手可取消。":permanent?"将跳过回收站，无法用「后悔」找回。长按时松开即可取消。":"文件将离开本机暂存区。之后请到 Windows 回收站还原。",FontSize=14,TextWrapping=TextWrapping.Wrap});
        bar.Height=5;bar.Margin=new Thickness(0,16,0,12);bar.Maximum=2000;bar.Foreground=ColorOf("#ff855a");bar.Background=ColorOf("#263850");bar.BorderThickness=new Thickness(0);
        panel.Children.Add(bar);
        var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        var cancel=new Button{Content="取消",Height=43,IsCancel=true,IsDefault=true,Margin=new Thickness(0,0,8,0),FontSize=15};
        cancel.Click+=delegate{DialogResult=false;}; row.Children.Add(cancel);
        action.Content=app?"长按 2 秒强制结束":permanent?"长按 2 秒永久删除":"移入回收站";action.Height=43;action.FontSize=15;
        action.Background=ColorOf(permanent?"#ff815f":"#80efd4");action.Foreground=ColorOf("#10212c");
        row.Children.Add(action);panel.Children.Add(row);
        Loaded+=delegate{cancel.Focus();};
        if(!permanent){action.Click+=delegate{DialogResult=true;};return;}
        timer.Interval=TimeSpan.FromMilliseconds(30);
        action.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
            e.Handled=true;if(!action.CaptureMouse())return;
            hold.Restart();timer.Start();
        };
        action.PreviewMouseLeftButtonUp+=delegate{Reset();};
        action.LostMouseCapture+=delegate{Reset();};
        action.MouseLeave+=delegate{Reset();};
        Deactivated+=delegate{Reset();};
        Closed+=delegate{Reset();};
        timer.Tick+=delegate{
            if(!IsActive||!action.IsMouseCaptured||!action.IsMouseOver||Mouse.LeftButton!=MouseButtonState.Pressed){Reset();return;}
            bar.Value=hold.ElapsedMilliseconds;
            if(hold.ElapsedMilliseconds>=2000){Reset();DialogResult=true;}
        };
    }
    void Reset(){
        timer.Stop();hold.Reset();bar.Value=0;
        if(action.IsMouseCaptured)action.ReleaseMouseCapture();
    }
}
}
