using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32.SafeHandles;
using System.Diagnostics;

namespace Gudao {
// A short-lived ticket for one user-selected window. Keep the original process
// handle until release. Never match a replacement process by name on exit.
internal sealed class AppTarget : IDisposable {
    const uint Query=0x1000, Sync=0x100000, Terminate=1;
    const uint CloseWindow=0x0010;
    static readonly StringComparison Ignore=StringComparison.OrdinalIgnoreCase;
    static readonly int self,session;
    static AppTarget(){
        using(var current=Process.GetCurrentProcess()){
            self=current.Id;session=current.SessionId;
        }
    }
    [StructLayout(LayoutKind.Sequential)] struct Pt { public int x,y; }
    [StructLayout(LayoutKind.Sequential)] struct FileIdentity {
        public uint attributes,ctimeLo,ctimeHi,accessLo,accessHi,writeLo,writeHi,volume,sizeHi,sizeLo,links,indexHi,indexLo;
        public bool Same(FileIdentity b) {
            return b.volume==volume && b.indexHi==indexHi && b.indexLo==indexLo &&
                b.ctimeHi==ctimeHi && b.ctimeLo==ctimeLo && b.writeHi==writeHi && b.writeLo==writeLo &&
                b.sizeHi==sizeHi && b.sizeLo==sizeLo;
        }
    }
    delegate bool Visit(IntPtr window,IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit,IntPtr arg);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Pt point);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Pt point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,uint cmd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr window,int index);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr window,out int process);
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr window,uint message,IntPtr w,IntPtr l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint PrivateExtractIconsW(string path,int index,int width,int height,out IntPtr icon,out uint id,uint count,uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window,uint attr,out int cloaked,int bytes);
    [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint rights,bool inherit,int id);
    [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(int id,out int value);
    [DllImport("kernel32.dll")] static extern bool IsProcessCritical(SafeProcessHandle handle,out bool critical);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(SafeProcessHandle handle,uint ms);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(SafeProcessHandle proc,uint flags,StringBuilder path,ref int size);
    [DllImport("kernel32.dll")] static extern bool GetFileInformationByHandle(SafeFileHandle handle,out FileIdentity info);
    [DllImport("advapi32.dll")] static extern bool OpenProcessToken(SafeProcessHandle proc,uint flags,out IntPtr token);
    [DllImport("advapi32.dll")] static extern bool GetTokenInformation(IntPtr token,int kind,out int value,int size,out int used);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(SafeProcessHandle handle,uint code);

    readonly SafeProcessHandle process;
    readonly int pid,thread;
    readonly IntPtr window;
    readonly FileIdentity original;
    readonly bool arke,trayOnly;
    readonly string product;
    internal readonly string PathName;
    internal readonly ImageSource Icon;
    internal string Name {get{return arke?"Arke":Path.GetFileNameWithoutExtension(PathName);}}
    internal int Id {get{return pid;}}
    bool sent;
    internal bool Exited { get {return WaitForSingleObject(process,0)==0;} }
    internal bool WindowReady {get{
        if(disposed||Exited)return false;
        if(!trayOnly&&SameWindow()&&Usable(window))return IsWindowEnabled(window);
        return trayOnly?SameWindow()&&TrayExit.SingleTray(window,pid):
            BackgroundOnly&&TrayExit.BackgroundHost(pid)!=IntPtr.Zero;
    }}
    public void Dispose(){disposed=true;process.Dispose();}
    static bool Usable(IntPtr w){
        if(w==IntPtr.Zero||!IsWindowVisible(w)||GetWindow(w,4)!=IntPtr.Zero ||
            (GetWindowLongW(w,-20)&0x08000080)!=0)return false; // no owned popups, tools or passive overlays
        int hidden;
        return DwmGetWindowAttribute(w,14,out hidden,4)!=0||hidden==0;
    }
    static string ImagePath(SafeProcessHandle handle){
        int size=1024;
        var name=new StringBuilder(size);
        return !handle.IsInvalid && QueryFullProcessImageNameW(handle,0,name,ref size)?name.ToString():null;
    }
    static bool Ordinary(SafeProcessHandle handle,int id) {
        int desktop;
        bool critical;
        IntPtr token;
        if(id<=0||id==self||handle.IsInvalid||!ProcessIdToSessionId(id,out desktop)||desktop!=session||
            !IsProcessCritical(handle,out critical)||critical||!OpenProcessToken(handle,8,out token))return false;
        try {
            int elevated,size;
            if(!GetTokenInformation(token,20,out elevated,4,out size)||elevated!=0)return false;
            using(var owner=new WindowsIdentity(token))
            using(var me=WindowsIdentity.GetCurrent()) {
                return me.User!=null && me.User.Equals(owner.User) &&
                    !new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator);
            }
        } finally { CloseHandle(token); }
    }
    static bool Allowed(string path){
        if(String.IsNullOrEmpty(path))return false;
        string name=Path.GetFileName(path).ToLowerInvariant();
        string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\')+"\\";
        if(path.StartsWith(windows,Ignore)&&name!="notepad.exe"&&name!="mspaint.exe")return false;
        switch(name){
            case "explorer.exe": case "taskmgr.exe": case "runtimebroker.exe": case "cmd.exe":
            case "conhost.exe": case "applicationframehost.exe": case "shellexperiencehost.exe":
            case "startmenuexperiencehost.exe": case "searchhost.exe": case "windowsterminal.exe":
            case "powershell.exe": case "pwsh.exe": case "wscript.exe": case "cscript.exe":
            case "mshta.exe": case "rundll32.exe": case "dllhost.exe": case "svchost.exe":
            case "securityhealthsystray.exe": case "sechealthui.exe": case "后悔牌碎纸机.exe":return false;
        }
        return name.EndsWith(".exe",Ignore);
    }
    static FileIdentity Identity(FileStream file){
        FileIdentity info;
        if(!GetFileInformationByHandle(file.SafeFileHandle,out info))throw new IOException("无法核对程序文件。");
        return info;
    }
    static ImageSource Artwork(string path){
        IntPtr h=IntPtr.Zero; uint id;
        try {
            if(PrivateExtractIconsW(path,0,128,128,out h,out id,1,0)!=1||h==IntPtr.Zero)return null;
            var bmp=Imaging.CreateBitmapSourceFromHIcon(h,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            bmp.Freeze();return bmp;
        } catch(Exception) {return null;}
        finally {if(h!=IntPtr.Zero)DestroyIcon(h);}
    }
    internal static IntPtr UnderPointer(){
        Pt pt;
        return GetCursorPos(out pt)?GetAncestor(WindowFromPoint(pt),2):IntPtr.Zero;
    }
    internal static AppTarget FromFile(string source) {
        string path=AppDrop.Resolve(source);
        IntPtr main=IntPtr.Zero,tray=IntPtr.Zero;
        int mainPid=0,trayPid=0;
        bool multiple=false;
        // A registered tray host represents one instance, even when Chromium
        // has several hidden widgets. Do not infer a target from a process name.
        if(!EnumWindows(delegate(IntPtr w,IntPtr arg){
            int id;
            bool visible=Usable(w);
            if((!visible&&!TrayExit.Candidate(w))||GetWindowThreadProcessId(w,out id)==0||id==self)return true;
            using(var handle=OpenProcess(Query,false,id)) {
                if(!String.Equals(path,ImagePath(handle),Ignore))return true;
            }
            if(visible){
                if(main!=IntPtr.Zero)multiple=true;
                main=w;mainPid=id;
            }else if(TrayExit.SingleTray(w,id)){
                if(tray!=IntPtr.Zero)multiple=true;
                tray=w;trayPid=id;
            }
            return true;
        },IntPtr.Zero))throw new IOException("无法确认应用窗口。");
        if(multiple||(mainPid!=0&&trayPid!=0&&mainPid!=trayPid))
            throw new IOException("有多个窗口，请用抓手选一个。");
        if(main!=IntPtr.Zero)return new AppTarget(main,path);
        if(tray!=IntPtr.Zero)return new AppTarget(tray,path,true);
        throw new IOException("没找到窗口，请先打开程序。");
    }
    internal AppTarget(IntPtr w,string expected) : this(w,expected,false) {}
    AppTarget(IntPtr w,string expected,bool hidden) {
        trayOnly=hidden;
        if(!(hidden?TrayExit.Candidate(w):Usable(w))||!IsWindowEnabled(w)||GetAncestor(w,2)!=w)
            throw new IOException("请抓一个可操作的应用主窗口。");
        window=w;
        thread=GetWindowThreadProcessId(w,out pid);
        if(thread==0||pid==self)throw new IOException("请抓另一个程序的窗口。");
        process=OpenProcess(Query|Sync,false,pid);
        try {
            string path=ImagePath(process);
            if(!Allowed(path)||!Ordinary(process,pid))
                throw new IOException("请选普通桌面应用。");
            PathName=AppDrop.Resolve(path);
            if(!String.Equals(path,PathName,Ignore)||(expected!=null&&!String.Equals(path,expected,Ignore)))
                throw new IOException("程序路径已变，请重新选择。");
            using(var file=File.Open(PathName,FileMode.Open,FileAccess.Read,FileShare.Read)){
                original=Identity(file);
                try{
                    var info=FileVersionInfo.GetVersionInfo(PathName);
                    arke=String.Equals(info.ProductName,"Arke",Ignore)&&String.Equals(info.OriginalFilename,"arke.exe",Ignore);
                    string label=(info.ProductName??"").Trim();
                    if(label.Length>0&&label.Length<=64&&label.IndexOfAny(new[]{'\r','\n','\t','&'})<0)
                        product=label;
                }catch(Exception){ /* No product-specific command without metadata. */ }
                Icon=Artwork(PathName);
            }
            if(!WindowReady)throw new IOException("窗口已变，请重新选择。");
        } catch {process.Dispose();throw;}
    }
    bool SameWindow(){
        int owner;
        return !Exited && GetWindowThreadProcessId(window,out owner)==thread && owner==pid;
    }
    volatile bool disposed;
    int version;
    internal bool BackgroundOnly { get {
        if(Exited)return false;
        bool visible=false;
        return EnumWindows(delegate(IntPtr h,IntPtr arg) {
            int owner;
            if(IsWindowVisible(h)&&GetWindowThreadProcessId(h,out owner)!=0&&owner==pid&&!TrayExit.Auxiliary(h))visible=true;
            return true;
        },IntPtr.Zero)&&!visible&&!Exited;
    }}
    internal void RequestExit(){
        int serial=System.Threading.Interlocked.Increment(ref version);
        if(!WindowReady)throw new IOException("请先查看应用窗口。");
        bool background=trayOnly||!SameWindow()||!Usable(window);
        IntPtr anchor=background&&!trayOnly?TrayExit.BackgroundHost(pid):window;
        int owner;
        int origin=GetWindowThreadProcessId(anchor,out owner);
        if(origin==0||owner!=pid)throw new IOException("无法确认程序。");
        Func<bool> valid=delegate {
            int current;
            if(disposed||System.Threading.Volatile.Read(ref version)!=serial||Exited||
                GetWindowThreadProcessId(anchor,out current)!=origin||current!=pid||
                !IsWindowEnabled(anchor)||!Ordinary(process,pid)||!String.Equals(ImagePath(process),PathName,Ignore))return false;
            return background?TrayExit.Candidate(anchor):SameWindow()&&Usable(anchor);
        };
        if(!valid())throw new IOException("请先查看应用窗口。");
        if(!TrayExit.TrySend(anchor,pid,Name,valid,arke,product,sent&&(serial%2)==0)&&
            (background||!valid()||!PostMessageW(anchor,CloseWindow,IntPtr.Zero,IntPtr.Zero)))
            throw new IOException("窗口已变化，请查看程序。");
        sent=true;
    }
    // Available only after a normal close request and a separate, explicit confirmation.
    // Refuse if a save dialog or any other window in the same process is visible.
    internal bool CanForce {
        get {
            if(disposed||!sent||Exited||!Ordinary(process,pid)||!String.Equals(ImagePath(process),PathName,Ignore))return false;
            if(trayOnly&&(!SameWindow()||!TrayExit.SingleTray(window,pid)))return false;
            bool other=false;
            return EnumWindows(delegate(IntPtr h,IntPtr arg) {
                int owner;
                if(GetWindowThreadProcessId(h,out owner)!=0&&owner==pid&&IsWindowVisible(h)
                    && !TrayExit.Auxiliary(h) && (trayOnly||h!=window||!IsWindowEnabled(h)))other=true;
                return true;
            },IntPtr.Zero)&&!other&&!Exited;
        }
    }
    internal void ConfirmedExit(){
        if(!CanForce)throw new IOException("先处理其他窗口或保存提示。");
        using(var exact=OpenProcess(Query|Terminate,false,pid)){
            // The first handle must still be alive after opening the second one.
            if(exact.IsInvalid||!String.Equals(ImagePath(exact),PathName,Ignore)||!CanForce||
                !TerminateProcess(exact,1))throw new IOException("进程未结束，请在应用中退出。");
        }
    }
    // Keep only restart information in memory. No live process or window handle survives reset.
    internal sealed class Receipt {
        readonly FileIdentity original;
        readonly string PathName;
        internal readonly ImageSource Icon;
        internal readonly string Name;
        internal Receipt(AppTarget app) {
            if(!app.sent||!app.Exited)throw new IOException("程序尚未退出。");
            original=app.original;PathName=app.PathName;Icon=app.Icon;Name=app.Name;
        }
        internal void Reopen(){
            string path=AppDrop.Resolve(PathName);
            if(!String.Equals(path,PathName,Ignore))throw new IOException("程序位置已改变。");
            using(var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                if(!original.Same(Identity(file)))throw new IOException("程序文件已更换，请手动打开。");
                // No shortcut invocation, arguments, working directory from drop data or shell handlers.
                using(var next=Process.Start(new ProcessStartInfo(path) {
                    UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)
                })) {
                    if(next==null)throw new IOException("未能启动，请手动打开。");
                }
            }
        }
    }
}
}
