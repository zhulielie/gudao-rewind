using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace Gudao {
// One explicit Fire gesture, one normal application command. No global keys,
// cursor moves, shell enumeration by caption, or action based only on a PID.
internal static class TrayExit {
    const string ArkeHost="ArkeTray";
    [StructLayout(LayoutKind.Sequential)]
    struct ThreadInfo {
        internal int size,flags;
        internal IntPtr active,focus,capture,menuOwner,moving,caret;
        internal Box rect;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct MenuInfo {
        internal int size;
        internal Box rect;
        internal IntPtr menu,window;
        internal int state;
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowExW(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll")]static extern bool GetGUIThreadInfo(int thread,ref ThreadInfo info);
    [DllImport("user32.dll")]static extern bool GetMenuBarInfo(IntPtr w,int kind,int index,ref MenuInfo info);
    const string ChromiumHost="Chrome_StatusTrayWindow";
    const string ElectronHost="Electron_NotifyIconHostWindow";
    [StructLayout(LayoutKind.Sequential)]
    struct Identifier {internal int size; internal IntPtr host; internal int id; internal Guid guid;}
    [StructLayout(LayoutKind.Sequential)]
    struct Box {internal int left,top,right,bottom;}
    delegate bool Visit(IntPtr w,IntPtr arg);
    [DllImport("shell32.dll")]static extern int Shell_NotifyIconGetRect(ref Identifier icon,out Box rect);
    [DllImport("user32.dll")]static extern bool EnumWindows(Visit callback,IntPtr arg);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr w,int cmd);
    [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr w);
    [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr w,out int process);
    [DllImport("user32.dll")]static extern int GetWindowLongW(IntPtr w,int index);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassNameW(IntPtr w,StringBuilder text,int length);
    [DllImport("user32.dll")]static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")]static extern bool PostMessageW(IntPtr w,uint msg,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")]static extern IntPtr GetMenu(IntPtr w);
    [DllImport("user32.dll")]static extern IntPtr GetSubMenu(IntPtr menu,int index);
    [DllImport("user32.dll")]static extern int GetMenuItemCount(IntPtr menu);
    [DllImport("user32.dll")]static extern uint GetMenuItemID(IntPtr menu,int index);
    [DllImport("user32.dll")]static extern uint GetMenuState(IntPtr menu,int index,uint byPosition);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetMenuStringW(IntPtr menu,int index,StringBuilder text,int length,uint byPosition);
#if HARNESS
    // Only the private test desktop substitutes the absent taskbar.
    internal static Func<IntPtr,int,bool> TestIcon=null;
    internal static Func<IntPtr,bool> TestTaskbar=null;
#endif
    static bool Registered(IntPtr host,int id){
#if HARNESS
        if(TestIcon!=null)return TestIcon(host,id);
#endif
        var icon=new Identifier{size=Marshal.SizeOf(typeof(Identifier)),host=host,id=id};
        Box rect;
        int hr=Shell_NotifyIconGetRect(ref icon,out rect);
        return (hr==0||hr==1)&&rect.right>rect.left&&rect.bottom>rect.top;
    }
    // Different Chromium generations use different encodings of the same
    // context-menu request. Switch formats only on an explicit user retry.
    static bool Coordinates(IntPtr host,int id,out IntPtr packed){
        packed=IntPtr.Zero;
#if HARNESS
        if(TestIcon!=null)return TestIcon(host,id);
#endif
        var icon=new Identifier{size=Marshal.SizeOf(typeof(Identifier)),host=host,id=id};
        Box rect;
        int hr=Shell_NotifyIconGetRect(ref icon,out rect);
        if((hr!=0&&hr!=1)||rect.right<=rect.left||rect.bottom<=rect.top)return false;
        int x=rect.left+(rect.right-rect.left)/2,y=rect.top+(rect.bottom-rect.top)/2;
        if(x<short.MinValue||x>short.MaxValue||y<short.MinValue||y>short.MaxValue)return false;
        packed=new IntPtr((y<<16)|(x&0xffff));
        return true;
    }
    static bool Own(IntPtr w,int pid){
        int owner;
        return w!=IntPtr.Zero&&GetWindowThreadProcessId(w,out owner)!=0&&owner==pid;
    }
    static string ClassName(IntPtr w){
        var s=new StringBuilder(128);
        return GetClassNameW(w,s,s.Capacity)>0?s.ToString():"";
    }
    static string Plain(string input){
        if(String.IsNullOrEmpty(input)||input.Length>160)return "";
        int tab=input.IndexOf('\t');
        string s=(tab<0?input:input.Substring(0,tab)).Trim();
        int n=s.Length;
        if(n>=4 && s[n-4]=='('&&s[n-3]=='&'&&Char.IsLetter(s[n-2])&&s[n-1]==')')s=s.Substring(0,n-4).TrimEnd();
        return s.Replace("&","").Trim().ToLowerInvariant();
    }
    internal static bool IsQuit(string input,string name){
        string s=Plain(input),app=(name??"").ToLowerInvariant();
        switch(s.Replace(" ","")){
            case "退出登录":case "退出登入":case "退出账号":case "退出账户":case "退出帐号":
            case "退出全屏":case "退出会议":case "退出房间":case "exitfullscreen":case "exitmeeting":
            case "quitmeeting":case "exitaccount":case "exitlogin":return false;
        }
        return s=="quit"||s=="exit"||s=="退出"||s=="退出程序"||s=="退出应用"||
            (app.Length>0&&(s=="quit "+app||s=="exit "+app||s=="退出 "+app||s=="退出"+app));
    }
    static string Caption(IntPtr menu,int index) {
        var b=new StringBuilder(180);
        int n=GetMenuStringW(menu,index,b,b.Capacity,0x400);
        return n<=0||n>=b.Capacity-1?"":b.ToString();
    }
    // Restrict a classic menu to its top-level File submenu and a single
    // enabled, ordinary command. Do not walk documents or arbitrary submenus.
    static int NativeQuit(IntPtr root,string name){
        IntPtr bar=GetMenu(root);
        if(bar==IntPtr.Zero)return 0;
        int found=0,groups=GetMenuItemCount(bar);
        if(groups<1||groups>40)return 0;
        for(int g=0;g<groups;g++){
            string title=Plain(Caption(bar,g));
            if(title!="文件"&&title!="file"&&title!=name.ToLowerInvariant())continue;
            if((GetMenuState(bar,g,0x400)&3)!=0)continue;
            IntPtr menu=GetSubMenu(bar,g);
            int count=GetMenuItemCount(menu);
            if(menu==IntPtr.Zero||count>100)continue;
            for(int j=0;j<count;j++){
                if(!IsQuit(Caption(menu,j),name))continue;
                uint id=GetMenuItemID(menu,j);
                if(found!=0||id==0||id>65535||GetSubMenu(menu,j)!=IntPtr.Zero||
                    (GetMenuState(menu,j,0x400)&0x903)!=0)return 0;
                found=(int)id;
            }
        }
        return found;
    }
    // Match the notification protocol, never the name of the selected application.
    internal static bool Candidate(IntPtr w){
        if(IsWindowVisible(w)||GetWindow(w,4)!=IntPtr.Zero||!IsWindowEnabled(w))return false;
        string kind=ClassName(w);
        return kind==ElectronHost||kind==ChromiumHost;
    }
    static IntPtr Host(int pid){
        IntPtr result=IntPtr.Zero;
        bool multiple=false;
        bool ok=EnumWindows(delegate(IntPtr w,IntPtr p){
            if(!Own(w,pid)||!Candidate(w))return true;
            if(result!=IntPtr.Zero)multiple=true;
            result=w;return true;
        },IntPtr.Zero);
        return ok&&!multiple?result:IntPtr.Zero;
    }
    static int IconId(IntPtr host){
        if(host==IntPtr.Zero)return 0;
        // These implementations allocate small numeric IDs, starting at 2.
        int chosen=0;
        for(int id=2;id<=32;id++)if(Registered(host,id)){
            if(chosen!=0)return 0;
            chosen=id;
        }
        return chosen;
    }
    // The Windows input indicator attaches two passive overlays to some
    // applications. They survive even after the last document window hides.
    internal static bool InputOverlay(IntPtr w){
        if((GetWindowLongW(w,-20)&0x08000000)==0)return false;
        string type=ClassName(w);
        return type=="UAC_InputIndicatorOverlayWnd"||type=="UAC Input Indicator";
    }
    // Some Chromium overlays are owned by Explorer's taskbar, not the application.
    internal static bool TaskbarWidget(IntPtr w){
        const int passive=0x08000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
        if((GetWindowLongW(w,-20)&passive)!=passive||ClassName(w)!="Chrome_WidgetWin_1")return false;
        IntPtr owner=GetWindow(w,4);
        if(owner==IntPtr.Zero)return false;
#if HARNESS
        if(TestTaskbar!=null)return TestTaskbar(owner);
#endif
        int shell;
        string kind=ClassName(owner);
        return (kind=="Shell_TrayWnd"||kind=="Shell_SecondaryTrayWnd")&&
            GetWindowThreadProcessId(GetShellWindow(),out shell)!=0&&shell>0&&Own(owner,shell);
    }
    internal static bool Auxiliary(IntPtr w){
        return InputOverlay(w)||TaskbarWidget(w);
    }
    static bool Popup(IntPtr main,int pid,out IntPtr menu){
        IntPtr first=IntPtr.Zero;
        bool ambiguous=false;
        bool ok=EnumWindows(delegate(IntPtr w,IntPtr p){
            if(w==main||!IsWindowVisible(w)||!Own(w,pid)||Auxiliary(w))return true;
            if(first!=IntPtr.Zero||(GetWindowLongW(w,-16)&unchecked((int)0x80000000))==0)ambiguous=true;
            first=w;return true;
        },IntPtr.Zero);
        menu=first;
        return ok&&!ambiguous;
    }
    // The tray host is a stable anchor even if all visible windows were
    // destroyed. Never send WM_CLOSE to this handle or to an arbitrary widget.
    internal static bool SingleTray(IntPtr host,int pid){
        IntPtr old;
        return host!=IntPtr.Zero&&Own(host,pid)&&Candidate(host)&&Host(pid)==host&&
            Popup(host,pid,out old)&&old==IntPtr.Zero&&IconId(host)!=0;
    }
    internal static IntPtr BackgroundHost(int pid){
        IntPtr w=Host(pid);
        return SingleTray(w,pid)?w:IntPtr.Zero;
    }
    internal static bool QuitLabel(string text,string name,string product){
        if(IsQuit(text,name))return true;
        if(String.IsNullOrEmpty(product)||product.Length>64)return false;
        if(IsQuit(text,product))return true;
        // Keep the previously verified localized aliases scoped to their product.
        if(product!="SodaMusic"||!String.Equals(name,product,StringComparison.OrdinalIgnoreCase))return false;
        string label=Plain(text);
        return label=="退出汽水音乐"||label=="退出 汽水音乐"||label=="quit soda music"||label=="exit soda music";
    }
    // Arke has its own message-only notification window. Its menu runs
    // TrackPopupMenu(TPM_RETURNCMD), so a WM_COMMAND would be ignored.
    static IntPtr ArkeWindow(int pid){
        IntPtr found=IntPtr.Zero,w=IntPtr.Zero;
        for(int i=0;i<32;i++){
            w=FindWindowExW(new IntPtr(-3),w,ArkeHost,"Arke");
            if(w==IntPtr.Zero)return found;
            if(!Own(w,pid))continue;
            if(found!=IntPtr.Zero||IsWindowVisible(w)||ClassName(w)!=ArkeHost)return IntPtr.Zero;
            found=w;
        }
        return IntPtr.Zero;
    }
    internal static bool ArkeQuit(string label){
        switch(label){
            case "Quit Arke":case "退出 Arke":case "結束 Arke":case "Arke beenden":
            case "Salir de Arke":case "Sair do Arke":case "Arke を終了":
            case "Выйти из Arke":case "Quitter Arke":case "Arke 종료":return true;
            default:return false;
        }
    }
    static bool ArkeMenu(IntPtr w,IntPtr host,int pid,out string expected){
        expected=null;
        int a,b;
        int thread=GetWindowThreadProcessId(w,out a);
        var info=new ThreadInfo{size=Marshal.SizeOf(typeof(ThreadInfo))};
        var bar=new MenuInfo{size=Marshal.SizeOf(typeof(MenuInfo))};
        if(thread==0||a!=pid||ClassName(w)!="#32768"||GetWindowThreadProcessId(host,out b)!=thread||b!=pid||
            !GetGUIThreadInfo(thread,ref info)||info.menuOwner!=host||
            !GetMenuBarInfo(w,-4,0,ref bar)||bar.menu==IntPtr.Zero)return false;
        int count=GetMenuItemCount(bar.menu);
        if(count!=4&&count!=6)return false;
        int last=count-1;
        string quit=Caption(bar.menu,last);
        if(!ArkeQuit(quit)||GetMenuItemID(bar.menu,last)!=2||
            GetSubMenu(bar.menu,last)!=IntPtr.Zero||(GetMenuState(bar.menu,last,0x400)&0x903)!=0)return false;
        // Only a unique implicit mnemonic can safely pick an item in this menu.
        // Validate the surrounding commands and reject custom accelerators.
        for(int i=0;i<last;i++){
            uint id=GetMenuItemID(bar.menu,i);
            uint state=GetMenuState(bar.menu,i,0x400);
            if(i==last-1||i==last-4){
                if(state==0xffffffff||(state&0x800)==0)return false;
                continue;
            }
            uint expectedId=i==last-3?1u:i==last-2?3u:4u;
            string other=Caption(bar.menu,i).Trim();
            if(id!=expectedId||(state&0x900)!=0||GetSubMenu(bar.menu,i)!=IntPtr.Zero||
                other.Length==0||other.IndexOf('&')>=0||ArkeQuit(other)||IsQuit(other,"Arke")||
                Char.ToUpperInvariant(other[0])==Char.ToUpperInvariant(quit[0]))return false;
        }
        expected=quit;
        return true;
    }
    // A localized product label can differ from both EXE and version info.
    // Infer it only from matching first/last commands in a single tray menu.
    internal static string PairedTitle(string top,string bottom){
        string open=Plain(top),exit=Plain(bottom);
        if(!open.StartsWith("打开",StringComparison.Ordinal)||!exit.StartsWith("退出",StringComparison.Ordinal))return null;
        string app=open.Substring(2).Trim();
        if(app.Length<2||app.Length>16||exit.Substring(2).Trim()!=app)return null;
        bool localized=false;
        foreach(char ch in app){
            if(!Char.IsLetterOrDigit(ch))return null;
            if(ch>='\u4e00'&&ch<='\u9fff')localized=true;
        }
        if(!localized)return null;
        foreach(string word in new[]{"登录","登陆","登入","账户","账号","帐号","用户","个人","全屏","屏幕","会议",
            "房间","频道","通话","直播","聊天","会话","群组","空间","团队","组织","工作区","项目","文档","游戏",
            "播放","模式","预览","演示","下载","上传","同步","设备","服务","连接","清空","删除","注销","更新","重启"})
            if(app.Contains(word))return null;
        return app;
    }
    static string MenuPair(AutomationElementCollection items,int pid){
        if(items.Count<3)return null;
        var start=items[0];
        var end=items[items.Count-1];
        string title=PairedTitle(start.Current.Name,end.Current.Name);
        if(title==null)return null;
        var walker=TreeWalker.ControlViewWalker;
        var parent=walker.GetParent(start);
        if(parent==null||parent.Current.ProcessId!=pid||parent.Current.ControlType!=ControlType.Menu||
            !Automation.Compare(parent,walker.GetParent(end)))return null;
        foreach(var item in new[]{start,end}){
            if(item.Current.ProcessId!=pid||!item.Current.IsEnabled||item.Current.IsOffscreen||
                (bool)item.GetCurrentPropertyValue(AutomationElement.IsExpandCollapsePatternAvailableProperty))return null;
        }
        for(int i=1;i<items.Count-1;i++){
            string label=Plain(items[i].Current.Name).Replace(" ","");
            if(label=="打开"+title||label=="退出"+title)return null;
        }
        return title;
    }
    static AutomationElement FindQuit(IntPtr w,int pid,string name,string product){
        var root=AutomationElement.FromHandle(w);
        if(root==null||root.Current.ProcessId!=pid)return null;
        var opts=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.MenuItem));
        if(opts.Count==0||opts.Count>48)return null;
        string pair=MenuPair(opts,pid);
        AutomationElement chosen=null;
        foreach(AutomationElement item in opts){
            if(item.Current.ProcessId!=pid)continue;
            string label=item.Current.Name;
            if(!QuitLabel(label,name,product)&&(pair==null||Plain(label).Replace(" ","")!="退出"+pair))continue;
            if(chosen!=null||!item.Current.IsEnabled||item.Current.IsOffscreen)return null;
            // A Quit command must belong to a visible menu, not a document,
            // unrelated dialog, tool button or nested account submenu.
            bool menu=false;
            var node=TreeWalker.ControlViewWalker.GetParent(item);
            for(int depth=0;depth<7&&node!=null;depth++){
                if(node.Current.ProcessId!=pid||node.Current.ControlType==ControlType.MenuItem)return null;
                if(node.Current.ControlType==ControlType.Menu)menu=true;
                if(Automation.Compare(node,root))break;
                node=TreeWalker.ControlViewWalker.GetParent(node);
            }
            if(!menu||node==null||!Automation.Compare(node,root))return null;
            chosen=item;
        }
        return chosen;
    }
    static void InvokePopup(IntPtr main,IntPtr host,int icon,int pid,string name,Func<bool> valid,Stopwatch elapsed,bool arke,string product){
        // UI Automation may block. No dispatcher waits on a foreign provider.
        try {
            while(elapsed.ElapsedMilliseconds<1550&&valid()){
                Thread.Sleep(55);
                IntPtr w;
                if(!Popup(main,pid,out w))return;
                if(w==IntPtr.Zero)continue;
                IntPtr check;
                if(arke){
                    string label,confirmed;
                    if(!ArkeMenu(w,host,pid,out label))continue;
                    if(ArkeWindow(pid)!=host||!Popup(main,pid,out check)||check!=w||!IsWindowEnabled(w)||
                        !valid()||!ArkeMenu(w,host,pid,out confirmed)||confirmed!=label||elapsed.ElapsedMilliseconds>=1550)return;
                    // Win32's UI Automation provider can synthesize global
                    // keyboard input. Address only the verified popup itself.
                    PostMessageW(w,0x0102,new IntPtr(label[0]),new IntPtr(1));
                    return;
                }
                if(ClassName(w)=="#32768")return;
                var item=FindQuit(w,pid,name,product);
                if(item==null)continue;
                object action;
                if(!item.TryGetCurrentPattern(InvokePattern.Pattern,out action))return;
                var checkedItem=FindQuit(w,pid,name,product);
                if(checkedItem==null||!Automation.Compare(item,checkedItem))return;
                if(!Own(host,pid)||!Candidate(host)||Host(pid)!=host||IconId(host)!=icon||!Own(main,pid)||
                    !Popup(main,pid,out check)||check!=w||!IsWindowEnabled(w)||ClassName(w)=="#32768"||
                    item.Current.ProcessId!=pid||!item.Current.IsEnabled||item.Current.IsOffscreen||
                    !valid()||elapsed.ElapsedMilliseconds>=1550)return;
                ((InvokePattern)action).Invoke();
                return;
            }
        } catch(Exception) { /* No other command is issued after a popup request. */ }
    }
    internal static bool TrySend(IntPtr main,int pid,string name,Func<bool> valid,bool arke,string product,bool alternate){
        IntPtr old;
        if(!valid()||!Own(main,pid)||!Popup(main,pid,out old)||old!=IntPtr.Zero)return false;
        IntPtr host=arke?ArkeWindow(pid):Host(pid);
        int id=arke?1:IconId(host);
        string hostClass=arke?ArkeHost:ClassName(host);
        if(!arke&&host!=IntPtr.Zero&&hostClass!=ChromiumHost&&hostClass!=ElectronHost)return false;
        if(id!=0&&Own(host,pid)&&ClassName(host)==hostClass&&Registered(host,id)&&valid()){
            // Only allow the selected process to foreground its own menu.
            // Arke handles right button up. Electron and legacy Chromium handle WM_CONTEXTMENU.
            var param=new IntPtr(id);
            int action=arke?0x0205:0x007b;
            if(alternate&&hostClass==ChromiumHost){
                if(!Coordinates(host,id,out param))return false;
                action|=id<<16;
            }
            AllowSetForegroundWindow(pid);
            if(!valid()||!Own(host,pid)||ClassName(host)!=hostClass||
                !Popup(main,pid,out old)||old!=IntPtr.Zero)return false;
            if(!PostMessageW(host,0x8001,param,new IntPtr(action)))return false;
            var clock=Stopwatch.StartNew();
            ThreadPool.QueueUserWorkItem(delegate { InvokePopup(main,host,id,pid,name,valid,clock,arke,product); });
            return true;
        }
        if(!IsWindowVisible(main))return false;
        int command=NativeQuit(main,name);
        if(command==0||NativeQuit(main,name)!=command||!valid()||!Own(main,pid))return false;
        return PostMessageW(main,0x0111,new IntPtr(command),IntPtr.Zero);
    }
}
}
