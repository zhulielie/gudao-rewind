using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Gudao {
// Local templates keep the application menu independent of file history and settings.
// WPF still owns MenuItem access keys, navigation, focus, activation and dismissal.
internal static class AppMenuStyle {
    static readonly string[] accents={
        "#83F4D1","#CEE8FF","#73F5DF","#FFB7CF","#C5ADFF",
        "#FFD09A","#A2DDFF","#FFD48F","#FFDA53"
    };
    static Brush Ink(string value) {
        var b=(Brush)new BrushConverter().ConvertFromString(value);
        b.Freeze();return b;
    }
    static FrameworkElementFactory Panel(string fill,double radius,Thickness padding) {
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty,Ink(fill));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));
        border.SetValue(Border.PaddingProperty,padding);
        return border;
    }
    static FrameworkElementFactory Glyph(string path,Brush color) {
        var icon=new FrameworkElementFactory(typeof(Path));
        icon.SetValue(Path.DataProperty,Geometry.Parse(path));
        icon.SetValue(Path.StrokeProperty,color);
        icon.SetValue(Path.StrokeThicknessProperty,1.6);
        icon.SetValue(Path.StrokeLineJoinProperty,PenLineJoin.Round);
        icon.SetValue(Path.StrokeStartLineCapProperty,PenLineCap.Round);
        icon.SetValue(Path.StrokeEndLineCapProperty,PenLineCap.Round);
        icon.SetValue(FrameworkElement.WidthProperty,18.0);
        icon.SetValue(FrameworkElement.HeightProperty,18.0);
        icon.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,10,0));
        icon.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        return icon;
    }
    static void Row(MenuItem item,bool title,Brush accent) {
        var text=item.Header as string??"";
        bool note=!title&&!item.IsEnabled;
        bool warn=!title&&!note&&text.Contains("强制");
        var color=title?accent:Ink(note?"#B0C0CF":warn?"#FFA38A":"#F1F6F9");
        var row=Panel("#00000000",7,new Thickness(11,note?5:8,11,note?6:8));
        row.Name="surface";
        var line=new FrameworkElementFactory(typeof(DockPanel));
        if(!note) {
            string glyph=title?"M2,3 H16 V15 H2 Z M2,7 H16":
                warn?"M9,2 L17,16 H1 Z M9,7 V10 M9,13 V13.3":
                text.Contains("放手")||text.Contains("放下")?"M7,4 L2,9 7,14 M2,9 H12 Q16,9 16,14":
                "M3,3 V8 H8 M3,8 A6.5,6.5 0 1 1 5,14";
            line.AppendChild(Glyph(glyph,color));
        }
        if(title||note){
            var label=new FrameworkElementFactory(typeof(TextBlock));
            label.SetValue(TextBlock.TextProperty,text.Replace("__","_"));
            label.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);
            label.SetValue(TextBlock.ForegroundProperty,color);
            line.AppendChild(label);
        }else{
            var label=new FrameworkElementFactory(typeof(ContentPresenter));
            label.SetValue(ContentPresenter.ContentSourceProperty,"Header");
            label.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);
            line.AppendChild(label);
        }
        row.AppendChild(line);
        var template=new ControlTemplate(typeof(MenuItem)){VisualTree=row};
        if(!title&&!note){
            var active=new Trigger{Property=MenuItem.IsHighlightedProperty,Value=true};
            active.Setters.Add(new Setter(Border.BackgroundProperty,Ink(warn?"#532E30":"#304355"),"surface"));
            template.Triggers.Add(active);
        }
        item.OverridesDefaultStyle=true;
        item.FontSize=title?15:note?13:14;
        item.Foreground=color;
        item.MinHeight=note?29:38;
        item.Template=template;
    }
    internal static void Apply(ContextMenu menu,int theme) {
        var accent=Ink(accents[theme>=0&&theme<accents.Length?theme:0]);
        menu.OverridesDefaultStyle=true;
        menu.UseLayoutRounding=true;
        menu.FontFamily=new FontFamily("Microsoft YaHei UI");
        menu.SnapsToDevicePixels=true;
        menu.MinWidth=210;menu.MaxWidth=310;
        var shell=Panel("#14202C",12,new Thickness(6));
        shell.SetValue(Border.BorderBrushProperty,Ink("#45596B"));
        shell.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        var scroll=new FrameworkElementFactory(typeof(ScrollViewer));
        scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);
        scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Auto);
        scroll.SetValue(UIElement.FocusableProperty,false);
        scroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
        shell.AppendChild(scroll);
        menu.Template=new ControlTemplate(typeof(ContextMenu)){VisualTree=shell};
        for(int i=0;i<menu.Items.Count;i++) {
            var item=menu.Items[i] as MenuItem;
            if(item!=null){Row(item,i==0,accent);continue;}
            var sep=menu.Items[i] as Separator;
            if(sep==null)continue;
            sep.OverridesDefaultStyle=true;
            sep.Margin=new Thickness(11,2,11,2);
            sep.Height=1;
            sep.Template=new ControlTemplate(typeof(Separator)){
                VisualTree=Panel("#344655",0,new Thickness(0))
            };
        }
    }
}
}
