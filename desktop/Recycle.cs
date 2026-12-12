using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Gudao {
// Keep the operation scoped to one shell item. Refuse a non-recycling PreDelete.
// No recursive deletion and no fallback to File.Delete on failure.
internal static class Recycle {
    [ComImport,Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Operation {
        void Advise(IntPtr s,out uint cookie);
        void Unadvise(uint cookie);
        void SetOperationFlags(uint flags);
        void SetProgressMessage(IntPtr text);
        void SetProgressDialog(IntPtr dlg);
        void SetProperties(IntPtr props);
        void SetOwnerWindow(IntPtr hwnd);
        void ApplyPropertiesToItem(IntPtr item);
        void ApplyPropertiesToItems(IntPtr items);
        void RenameItem(IntPtr item,IntPtr name,IntPtr sink);
        void RenameItems(IntPtr items,IntPtr name);
        void MoveItem(IntPtr item,IntPtr folder,IntPtr name,IntPtr sink);
        void MoveItems(IntPtr items,IntPtr folder);
        void CopyItem(IntPtr item,IntPtr folder,IntPtr name,IntPtr sink);
        void CopyItems(IntPtr items,IntPtr folder);
        void DeleteItem(IntPtr item,[MarshalAs(UnmanagedType.Interface)] IEvents sink);
        void DeleteItems(IntPtr items);
        void NewItem(IntPtr folder,uint flags,IntPtr name,IntPtr template,IntPtr sink);
        void PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool aborted);
    }

    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
    static extern void SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid iid,out IntPtr item);
    public static void Send(string path) {
        Guid iid=new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
        var op=(Operation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09")));
        IntPtr item=IntPtr.Zero;
        try {
            SHCreateItemFromParsingName(path,IntPtr.Zero,ref iid,out item);
            // FOFX_RECYCLEONDELETE, FOFX_EARLYFAILURE, NOERRORUI, SILENT, NOCONFIRMATION
            op.SetOperationFlags(0x00080000|0x00100000|0x400|4|0x10);
            var guard=new RecycleGuard();
            op.DeleteItem(item,guard);
            op.PerformOperations();
            bool aborted;op.GetAnyOperationsAborted(out aborted);
            GC.KeepAlive(guard);
            if(aborted || !guard.Success || File.Exists(path))
                throw new IOException("未完成回收，请检查原位置和系统回收站。");
        } finally {
            if(item!=IntPtr.Zero)Marshal.Release(item);
            Marshal.FinalReleaseComObject(op);
        }
    }
}

[ComVisible(true),Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IEvents {
    void StartOperations();
    void FinishOperations(int hr);
    void PreRenameItem(uint f,IntPtr i,IntPtr n);
    void PostRenameItem(uint f,IntPtr i,IntPtr n,int hr,IntPtr result);
    void PreMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n);
    void PostMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n,int hr,IntPtr result);
    void PreCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n);
    void PostCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n,int hr,IntPtr result);
    [PreserveSig]int PreDeleteItem(uint f,IntPtr i);
    void PostDeleteItem(uint f,IntPtr i,int hr,IntPtr result);
    void PreNewItem(uint f,IntPtr d,IntPtr n);
    void PostNewItem(uint f,IntPtr d,IntPtr n,IntPtr template,uint attr,int hr,IntPtr result);
    void UpdateProgress(uint maximum,uint current);
    void ResetTimer();
    void PauseTimer();
    void ResumeTimer();
}
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public sealed class RecycleGuard : IEvents {
    public bool Success;
    public int PreDeleteItem(uint flags,IntPtr item) {
        const uint recycleIfPossible=0x80;
        return (flags&recycleIfPossible)!=0 ? 0 : unchecked((int)0x80004004);
    }
    public void PostDeleteItem(uint flags,IntPtr item,int hr,IntPtr result){
        Success=hr>=0;
#if HARNESS
        Console.WriteLine("Recycle HRESULT 0x{0:X8} flags 0x{1:X}",hr,flags);
#endif
    }
    public void StartOperations(){}
    public void FinishOperations(int hr){}
    public void PreRenameItem(uint f,IntPtr i,IntPtr n){}
    public void PostRenameItem(uint f,IntPtr i,IntPtr n,int hr,IntPtr result){}
    public void PreMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n){}
    public void PostMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n,int hr,IntPtr result){}
    public void PreCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n){}
    public void PostCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n,int hr,IntPtr result){}
    public void PreNewItem(uint f,IntPtr d,IntPtr n){}
    public void PostNewItem(uint f,IntPtr d,IntPtr n,IntPtr template,uint attr,int hr,IntPtr result){}
    public void UpdateProgress(uint maximum,uint current){}
    public void ResetTimer(){}
    public void PauseTimer(){}
    public void ResumeTimer(){}
}
}
