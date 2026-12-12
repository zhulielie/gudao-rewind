using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Gudao {
internal sealed class SkinPicker : Window {
    public int Choice { get; private set; }
    internal readonly UniformGrid Tiles = new UniformGrid{Columns=3,Rows=3};
    static Brush Ink(string hex) {return (Brush)new BrushConverter().ConvertFromString(hex);}
    public SkinPicker(Window owner,Machine machine) {
        Owner=owner;Title="鼓捣星球   ·   更换皮肤";Topmost=true;
        ShowInTaskbar=false;ResizeMode=ResizeMode.NoResize;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        FontFamily=new FontFamily("Microsoft YaHei UI");Background=Ink("#111926");Foreground=Brushes.White;
        double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Height-60)/684,(SystemParameters.WorkArea.Width-20)/630));
        Width=630*scale+12;Height=684*scale+36;
        int saved=machine.Theme;Choice=saved;
        var root=new StackPanel{Width=630,Height=684,Background=Background};
        var line=new Grid{Margin=new Thickness(23,16,23,8)};
        line.Children.Add(new TextBlock{Text="选择皮肤",FontSize=21,FontWeight=FontWeights.Bold});
        line.Children.Add(new TextBlock{Text="点火模式  ·  "+Options.Modes[(int)machine.Mode],FontSize=14,Foreground=Ink("#bed2e7"),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center});
        root.Children.Add(line);
        Tiles.Margin=new Thickness(13,1,13,2);Tiles.Height=584;
        root.Children.Add(Tiles);
        Action<int> preview=delegate(int i){machine.Theme=i;machine.InvalidateVisual();};
        for(int j=0;j<Options.Caps.Length;j++){
            int n=j;
            Brush edge=Ink(n==saved?"#78efd4":"#38485d");
            var content=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            var img=new Image{Source=machine.Preview(n),Width=158,Height=137,Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
            content.Children.Add(img);
            content.Children.Add(new TextBlock{Text=(n==saved?"✓  ":"")+Options.Caps[n],FontSize=15,FontWeight=FontWeights.SemiBold,
                HorizontalAlignment=HorizontalAlignment.Center,Foreground=Ink(n==saved?"#8efae0":"#f6f9ff"),Margin=new Thickness(0,3,0,2)});
            var card=new Border{Child=content,CornerRadius=new CornerRadius(13),BorderBrush=edge,BorderThickness=new Thickness(2),
                Background=Ink(n==saved?"#173637":"#1c2839")};
            var b=new Button{Content=card,Cursor=Cursors.Hand,Margin=new Thickness(6),ToolTip=Options.Caps[n]};
            System.Windows.Automation.AutomationProperties.SetName(b,Options.Caps[n]);
            b.Template=new ControlTemplate(typeof(Button)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))};
            b.MouseEnter+=delegate{card.BorderBrush=Ink("#89ffe3");preview(n);};
            b.MouseLeave+=delegate{card.BorderBrush=edge;preview(saved);};
            b.GotKeyboardFocus+=delegate{card.BorderBrush=Ink("#89ffe3");preview(n);};
            b.LostKeyboardFocus+=delegate{card.BorderBrush=edge;preview(saved);};
            b.Click+=delegate{Choice=n;DialogResult=true;};
            Tiles.Children.Add(b);
        }
        root.Children.Add(new TextBlock{Text="悬停预览      ·      点击换肤      ·      Esc 取消",Foreground=Ink("#b4c6da"),FontSize=14,Margin=new Thickness(0,7,0,0),HorizontalAlignment=HorizontalAlignment.Center});
        Content=new Viewbox{Child=root};
        KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape)DialogResult=false;};
        Closed+=delegate{preview(saved);};
    }
}
}
