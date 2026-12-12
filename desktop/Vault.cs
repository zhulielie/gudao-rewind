using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Windows;

namespace Gudao {
internal sealed class Ticket {
    public string Dir, Original;
    public string Data { get { return Path.Combine(Dir,"content.bin"); } }
    public string Note { get { return Path.Combine(Dir,"原位置.txt"); } }
    public string Name { get { return Path.GetFileName(Original); } }
}
internal sealed class Vault {
    public readonly string Root;
    static readonly StringComparison Ignore = StringComparison.OrdinalIgnoreCase;
    public Vault(string root) {
        Root=Path.GetFullPath(root);
        Directory.CreateDirectory(Root);
        CheckRoot();
    }
    void CheckRoot() {
        for(var d=new DirectoryInfo(Root);d!=null;d=d.Parent) NoLink(d.FullName);
    }
    static void NoLink(string path) {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint)!=0)
            throw new IOException("请先把文件放到普通本地目录。");
    }
    public List<Ticket> List() {
        CheckRoot();
        var files = new List<Ticket>();
        foreach (var d in Directory.GetDirectories(Root).OrderByDescending(x=>Path.GetFileName(x))) {
            var t=new Ticket{Dir=d};
            try {
                NoLink(d);
                if (!File.Exists(t.Data) || !File.Exists(t.Note)) continue;
                NoLink(t.Note);
                t.Original=File.ReadAllText(t.Note,Encoding.UTF8);
                if (!Path.IsPathRooted(t.Original) || !String.Equals(Path.GetFullPath(t.Original), t.Original, Ignore)) continue;
                files.Add(t);
            } catch (Exception) { /* Also expose the raw storage folder for manual recovery. */ }
        }
        return files;
    }
    public static string FromDrop(IDataObject data) {
        var files=data.GetData(DataFormats.FileDrop,false) as string[];
        if(files==null||files.Length!=1)throw new IOException("每次请拖进一个本地文件。");
        return files[0];
    }
    public Ticket Hold(string path) {
        string full=Path.GetFullPath(path);
        if(AppDrop.IsProgram(path)||AppDrop.IsProgram(full))throw new IOException("程序和快捷方式不能作为文件暂存。");
        if (!Path.IsPathRooted(path) || full.StartsWith(@"\\") || full.IndexOf(':',2)>=0 ||
            !String.Equals(Path.GetPathRoot(full),Path.GetPathRoot(Root),Ignore) ||
            new DriveInfo(Path.GetPathRoot(full)).DriveType!=DriveType.Fixed)
            throw new IOException("只接收 "+Path.GetPathRoot(Root)+" 盘的本地文件。");
        if (full.StartsWith(Root+Path.DirectorySeparatorChar,Ignore) ||
            String.Equals(full,Assembly.GetExecutingAssembly().Location,Ignore))
            throw new IOException("无法暂存程序自身或暂存区里的文件。");
        if(!File.Exists(full)) throw new IOException("请拖一个普通文件，暂不支持文件夹。");
        if((File.GetAttributes(full)&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Offline))!=0)
            throw new IOException("系统文件、链接和云端占位文件不参与暂存。");
        for(var parent=Directory.GetParent(full); parent!=null;parent=parent.Parent) NoLink(parent.FullName);
        CheckRoot();
        var item=new Ticket{Original=full,Dir=Path.Combine(Root,DateTime.UtcNow.ToString("yyyyMMddHHmmssfffffff")+"-"+Guid.NewGuid().ToString("N"))};
        Directory.CreateDirectory(item.Dir);
        // Write and flush the recovery path BEFORE a same-volume rename. No data is overwritten.
        using(var stream=new FileStream(item.Note,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
            var raw=Encoding.UTF8.GetBytes(full); stream.Write(raw,0,raw.Length); stream.Flush(true);
        }
        try { File.Move(full,item.Data); }
        catch { CleanEmptyTicket(item); throw; }
        return item;
    }
    static void CleanEmptyTicket(Ticket item) {
        try {
            if (File.Exists(item.Data)) return;
            File.Delete(item.Note);
            Directory.Delete(item.Dir,false);
        } catch { /* Never remove a nonempty directory. */ }
    }
    void Verify(Ticket item) {
        CheckRoot();
        if(item==null||!String.Equals(Path.GetDirectoryName(Path.GetFullPath(item.Dir)),Root,Ignore))
            throw new IOException("暂存记录无效。");
        NoLink(item.Dir); NoLink(item.Data); NoLink(item.Note);
        if(!File.Exists(item.Data)||File.ReadAllText(item.Note,Encoding.UTF8)!=item.Original)
            throw new IOException("文件记录已变动，请重新查看记录。");
    }
    public void Commit(Ticket item, FireMode mode) {
        Verify(item);
        if(mode==FireMode.Permanent) {
            // Only the payload of the confirmed ticket, never its original path.
            File.Delete(item.Data);
            CleanEmptyTicket(item);
        } else if(mode==FireMode.RecycleBin) {
            // Restore first so the shell records the user's real name and path.
            Restore(item);
            try { Recycle.Send(item.Original); }
            catch(Exception ex) {
                throw new IOException("未能确认回收结果，请检查原文件夹和回收站。不会改用永久删除。\n"+ex.Message,ex);
            }
        } else throw new IOException("当前模式不能删除。");
    }
    public void Restore(Ticket item) {
        Verify(item);
        string path=item.Original;
        if (!String.Equals(Path.GetPathRoot(Root),Path.GetPathRoot(path),Ignore) ||
            path.StartsWith(Root+Path.DirectorySeparatorChar,Ignore) || path.IndexOf(':',2)>=0)
            throw new IOException("原路径无效，请到暂存目录手动取回。");
        if(!Directory.Exists(Path.GetDirectoryName(path)))
            throw new IOException("原文件夹已不在。请先重建文件夹，或到暂存目录取回。");
        for(var p=Directory.GetParent(path); p!=null;p=p.Parent) NoLink(p.FullName);
        if(File.Exists(path)||Directory.Exists(path))
            throw new IOException("原位置已有同名文件。请先移走或改名，暂存的文件会保留。");
        File.Move(item.Data,path);
        CleanEmptyTicket(item);
    }
}
}
