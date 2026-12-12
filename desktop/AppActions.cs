using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Gudao {
internal sealed partial class Gadget {
    AppTarget selected;
    AppTarget.Receipt lastClosed;
    readonly DispatcherTimer poll=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
    readonly Stopwatch closing=new Stopwatch();
    bool reopening;
#if HARNESS
    internal Func<bool> ForceDecision=delegate{return false;};
#endif
    bool InApp {get{return Face.Stage!=AppStage.None;}}
    bool HasAppMenu {get{return selected!=null&&!running&&!confirming&&
        (Face.Stage==AppStage.Ready||Face.Stage==AppStage.Closed||Face.Stage==AppStage.Gone||Face.Stage==AppStage.Waiting);}}
    bool CanTake {get{return !running&&!confirming&&!Face.Committed&&selected==null&&
        (Face.Stage==AppStage.None||Face.Stage==AppStage.Over);}}
    void AppState(AppStage next) {
        Face.Stage=next;
        Face.InvalidateVisual();
    }
    void ClearHint() {
        Face.Info="";clear.Stop();Face.AfterAction=false;
    }
    void StopTarget() {
        poll.Stop();closing.Reset();reopening=false;
        if(selected!=null){selected.Dispose();selected=null;}
        Face.AppLabel="";Face.AppIcon=null;Face.BackgroundApp=false;Face.GrabHover=false;
        Face.Stage=AppStage.None;
    }
    void ResetTarget(){
        bool justClosed=Face.Stage==AppStage.Closed;
        delay.Stop();ClearHint();StopTarget();Reload();
        Face.QuickReopen=justClosed&&lastClosed!=null&&Face.Count==0;
        Face.InvalidateVisual();
    }
    void CancelPick(){
        if(Face.Stage!=AppStage.Picking)return;
        AppState(AppStage.None);
        Face.GrabHover=false;Cursor=Cursors.Arrow;
        if(IsMouseCaptured)ReleaseMouseCapture();
    }
    void PickStart(){
        if(!CanTake||InApp||!CaptureMouse())return;
        ClearHint();Face.GrabHover=false;
        AppState(AppStage.Picking);Cursor=Cursors.Cross;
    }
    void PickEnd(){
        IntPtr w=AppTarget.UnderPointer();
        CancelPick();
        try{GrabWindow(w);}
        catch(Exception ex){AppError(ex);}
    }
    void AppError(Exception ex){
        string s=ex is IOException?ex.Message:"暂时无法操作这个程序。";
        if(s.Length>16)s="程序不可用，请用抓手重试";
        Tip(s.TrimEnd('。'));
    }
    internal void GrabWindow(IntPtr w) {
        if(!CanTake||InApp)throw new IOException("请先放开当前程序。");
        SelectApp(new AppTarget(w,null));
    }
    void SelectApp(AppTarget app){
        selected=app;Face.BackgroundApp=false;
        Face.QuickReopen=false;
        Face.AppLabel=app.Name;Face.AppIcon=app.Icon;
        Face.GrabHover=false;Face.Over=false;
        AppState(AppStage.Feeding);
        Animate(0,3.4,2.4,"cut");
        poll.Start();
    }
    void CheckTarget(){
        if(selected==null||confirming||running)return;
        var stage=Face.Stage;
        if(stage==AppStage.Ready){
            if(selected.Exited){poll.Stop();AppState(AppStage.Gone);}
            return;
        }
        if(stage!=AppStage.Closing&&stage!=AppStage.Waiting)return;
        if(selected.Exited) {
            lastClosed=new AppTarget.Receipt(selected);
            poll.Stop();closing.Reset();AppState(AppStage.Burning);
            Animate(3.4,5.8,2.15,"fire");
        } else if(closing.ElapsedMilliseconds>=2100){
            bool bg=selected.BackgroundOnly;
            if(stage!=AppStage.Waiting||Face.BackgroundApp!=bg){
                Face.BackgroundApp=bg;AppState(AppStage.Waiting);
            }
        }
    }
    void ExitApp(){
        if(selected==null||running||confirming||
            (Face.Stage!=AppStage.Ready&&Face.Stage!=AppStage.Waiting))return;
        CheckTarget();
        if(selected==null||running||Face.Stage==AppStage.Gone)return;
        try{
            selected.RequestExit();
            ClearHint();closing.Restart();AppState(AppStage.Closing);
        } catch(Exception){Tip("请先查看应用窗口");}
    }
    internal void ForceApp(){
        if(selected==null||Face.Stage!=AppStage.Waiting||closing.ElapsedMilliseconds<2100||confirming||running)return;
        var target=selected;
        confirming=true;
        try {
            if(!target.CanForce){Tip("请先处理保存提示或其他窗口");return;}
#if HARNESS
            if(!ForceDecision())return;
#else
            if(new ConfirmFire(this,target.Name,target.PathName,target.Id).ShowDialog()!=true)return;
#endif
            if(target!=selected||target.Exited||Face.Stage!=AppStage.Waiting)return;
            target.ConfirmedExit();
            ClearHint();closing.Restart();AppState(AppStage.Closing);
        } catch(Exception){Tip("请在应用中退出");}
        finally{confirming=false;CheckTarget();}
    }
    internal void ReopenLast(){
        if(lastClosed==null||running||confirming||Face.Committed||Face.Over||
            (Face.Stage!=AppStage.None&&Face.Stage!=AppStage.Closed))return;
        var receipt=lastClosed;
        try{receipt.Reopen();}
        catch(Exception){
            lastClosed=null;Face.QuickReopen=false;
            if(Face.Stage==AppStage.Closed)ResetTarget();
            Tip("无法重开，请手动打开");return;
        }
        lastClosed=null;Face.QuickReopen=false;
        reopening=true;Face.AppLabel=receipt.Name;Face.AppIcon=receipt.Icon;
        AppState(AppStage.Reversing);
        Animate(5.8,0,2.9,"reverse");
    }
    void UndoApp(){
        if(selected==null||confirming||Face.Reverse)return;
        var stage=Face.Stage;
        if(stage!=AppStage.Ready&&stage!=AppStage.Feeding&&stage!=AppStage.Closed&&
            stage!=AppStage.Waiting&&stage!=AppStage.Gone)return;
        if(stage==AppStage.Waiting&&selected.Exited){CheckTarget();return;}
        if(stage==AppStage.Closed){ReopenLast();return;}
        reopening=false;
        poll.Stop();
        double start=Math.Max(.01,Face.Time);
        AppState(AppStage.Reversing);
        Animate(start,0,Math.Max(.48,start*.5),"reverse");
    }
    void AppFinished(){
        switch(Face.Stage){
            case AppStage.Feeding:
                AppState(AppStage.Ready);CheckTarget();break;
            case AppStage.Burning:
                AppState(AppStage.Closed);ReturnSoon(800);break;
            case AppStage.Reversing:
                Face.Reverse=false;Face.Returned=true;
                AppState(reopening?AppStage.Reopened:AppStage.Released);
                ReturnSoon();break;
        }
    }
    void AppMenu(ContextMenu m) {
        var app=selected;
        if(app==null)return;
        var stage=Face.Stage;
        var title=Item(m,app.Name.Replace("_","__"),delegate{});
        title.FontWeight=FontWeights.Bold;
        title.Focusable=false;
        m.Items.Add(new Separator());
        if(stage==AppStage.Waiting){
            Item(m,app.BackgroundOnly?"仍在运行，等待退出":"请查看应用窗口",delegate{}).IsEnabled=false;
            if(app.WindowReady)Item(m,"再次请求退出",delegate{if(selected==app&&Face.Stage==stage)ExitApp();});
            if(app.CanForce)Item(m,"强制结束…",delegate{if(selected==app&&Face.Stage==stage)ForceApp();});
        }
        if(stage==AppStage.Closed){
            var receipt=lastClosed;
            Item(m,"重新打开程序",delegate{if(receipt==lastClosed)ReopenLast();});
            Item(m,"放下",delegate{if(selected==app&&Face.Stage==stage)ResetTarget();});
        }else if(stage==AppStage.Ready||stage==AppStage.Gone||stage==AppStage.Waiting)
            Item(m,"放手",delegate{if(selected==app&&Face.Stage==stage)UndoApp();});
        AppMenuStyle.Apply(m,Face.Theme);
    }
}
}
