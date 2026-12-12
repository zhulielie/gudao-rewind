using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Gudao {
internal static class AppDrop {
    const string Unsupported="请拖入本机程序或用抓手。";
    const string BadLink="快捷方式不可用，请用抓手。";
    static readonly StringComparison Ignore=StringComparison.OrdinalIgnoreCase;
    static readonly char[] Invalid=Path.GetInvalidFileNameChars();

    // Route before selecting the drop effect. A rejected program never becomes a file move.
    internal static bool IsProgram(string path) {
        if(String.IsNullOrEmpty(path))return false;
        string leaf=path.Substring(Math.Max(path.LastIndexOf('\\'),path.LastIndexOf('/'))+1);
        if(leaf.IndexOf(':')>=0)return true; // drive-relative or alternate stream
        leaf=leaf.TrimEnd(' ','.');
        int dot=leaf.LastIndexOf('.');
        if(dot<0)return false;
        switch(leaf.Substring(dot).ToLowerInvariant()){
            case ".exe":case ".lnk":case ".url":case ".appref-ms":case ".com":case ".msc":
            case ".bat":case ".cmd":case ".pif":case ".scr":case ".msi":case ".msix":
                return true;
            default:return false;
        }
    }
    internal static string Resolve(string path) {
        try {
            if(path!=null && path.EndsWith(".lnk",Ignore))path=LocalTarget(CheckLocal(path));
            if(path==null || !path.EndsWith(".exe",Ignore))throw new InvalidDataException(Unsupported);
            return CheckLocal(path);
        } catch(InvalidDataException ex) {throw new IOException(ex.Message,ex);}
          catch(IOException ex) {
            throw new IOException("找不到本地程序，请用抓手选窗口。",ex);
        } catch(System.Security.SecurityException ex) {throw new IOException(Unsupported,ex);}
          catch(UnauthorizedAccessException ex) {throw new IOException(Unsupported,ex);}
          catch(ArgumentException ex) {throw new IOException(BadLink,ex);}
          catch(NotSupportedException ex) {throw new IOException(Unsupported,ex);}
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern uint QueryDosDevice(string name,StringBuilder target,int capacity);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern uint GetFileAttributes(string path);

    static string CheckLocal(string path) {
        if(path.Length<4 || path.Length>=260 || path[1]!=':' || path[2]!='\\' ||
           !((path[0]>='A' && path[0]<='Z') || (path[0]>='a' && path[0]<='z')))
            throw new InvalidDataException(Unsupported);
        // Reject mapped drives and DOS aliases without touching a remote root.
        var device=new StringBuilder(1024);
        if(QueryDosDevice(path.Substring(0,2),device,device.Capacity)==0 ||
           !device.ToString().StartsWith(@"\Device\HarddiskVolume",Ignore) ||
           new DriveInfo(path.Substring(0,3)).DriveType!=DriveType.Fixed)
            throw new InvalidDataException(Unsupported);
        // Walk from the drive down, before opening the link or expanding short names.
        string current=path.Substring(0,2);
        foreach(var part in path.Substring(3).Split('\\')) {
            if(part.Length==0 || part.EndsWith(".",StringComparison.Ordinal) || part.EndsWith(" ",StringComparison.Ordinal) ||
               part.IndexOfAny(Invalid)>=0)throw new InvalidDataException(Unsupported);
            string stem=part.Split('.')[0].TrimEnd(' ').ToUpperInvariant();
            if(stem=="CON"||stem=="NUL"||stem=="AUX"||stem=="PRN"||stem=="CONIN$"||stem=="CONOUT$"||
               (stem.Length==4 && (stem.StartsWith("LPT")||stem.StartsWith("COM")) && "0123456789¹²³".IndexOf(stem[3])>=0))
                throw new InvalidDataException(Unsupported);
            current+="\\"+part;
            uint raw=GetFileAttributes(current);
            if(raw==UInt32.MaxValue)throw new FileNotFoundException();
            var attrs=(FileAttributes)raw;
            if((attrs&(FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.Device))!=0 ||
               ((attrs&FileAttributes.Directory)!=0)!=(current.Length<path.Length))
                throw new InvalidDataException(Unsupported);
        }
        return Path.GetFullPath(path);
    }

    // MS-SHLLINK. Use only local LinkInfo, never Shell resolution, a network alias,
    // an environment expansion, the icon, working directory or command line.
    static string LocalTarget(string path) {
        using(var r=new BinaryReader(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read))) {
            var s=r.BaseStream;
            if(s.Length<80 || s.Length>1024*1024 || r.ReadUInt32()!=0x4C ||
               new Guid(r.ReadBytes(16))!=new Guid("00021401-0000-0000-C000-000000000046"))
                throw new InvalidDataException(BadLink);
            int flags=r.ReadInt32();
            const int ignoreLocal=0x100,hasEnvironment=0x200,installer=0x1000,preferEnvironment=0x02000000;
            if((flags&2)==0 || (flags&(ignoreLocal|hasEnvironment|installer|preferEnvironment))!=0)throw new InvalidDataException(BadLink);
            s.Position=76;
            if((flags&1)!=0) {
                int list=r.ReadUInt16();
                if(list<2 || list>s.Length-s.Position)throw new InvalidDataException(BadLink);
                s.Position+=list-2;
                if(r.ReadUInt16()!=0)throw new InvalidDataException(BadLink);
            }
            long start=s.Position;
            int size=r.ReadInt32();
            if(size<28 || size>65536 || size>s.Length-start)throw new InvalidDataException(BadLink);
            s.Position=start;
            var info=r.ReadBytes(size);
            int header=BitConverter.ToInt32(info,4),kind=BitConverter.ToInt32(info,8);
            int volume=BitConverter.ToInt32(info,12);
            if((header!=28 && header!=36) || (kind!=1 && kind!=3) ||
               volume<header || volume>size-16 || BitConverter.ToInt32(info,volume+4)!=3)
                throw new InvalidDataException(BadLink);
            int volumeSize=BitConverter.ToInt32(info,volume);
            bool wide=header==36;
            int prefix=BitConverter.ToInt32(info,wide?28:16);
            int suffix=BitConverter.ToInt32(info,wide?32:24);
            if(volumeSize<16 || volumeSize>size-volume || prefix<volume+volumeSize || suffix<=prefix || suffix>=size)
                throw new InvalidDataException(BadLink);
            string local=ReadPath(info,prefix,suffix,wide),tail=ReadPath(info,suffix,size,wide);
            // Some local shortcuts have a split path and also an unused network alias.
            if(tail.Length>0 && (!local.EndsWith("\\",StringComparison.Ordinal) || tail[0]=='\\'))
                throw new InvalidDataException(BadLink);
            for(int bit=4;bit<=64;bit<<=1)if((flags&bit)!=0) {
                int count=r.ReadUInt16()*((flags&128)!=0?2:1);
                if(count>s.Length-s.Position)throw new InvalidDataException(BadLink);
                s.Position+=count;
            }
            int block;
            while((block=r.ReadInt32())!=0) {
                if(block<8 || block-4>s.Length-s.Position)throw new InvalidDataException(BadLink);
                s.Position+=block-4;
            }
            if(s.Position!=s.Length)throw new InvalidDataException(BadLink);
            return local+tail;
        }
    }
    static string ReadPath(byte[] bytes,int from,int end,bool wide) {
        int step=wide?2:1;
        for(int i=from;i<=end-step;i+=step) {
            if(bytes[i]!=0 || (wide && bytes[i+1]!=0))continue;
            Encoding codec=wide?new UnicodeEncoding(false,false,true):
                Encoding.GetEncoding(Encoding.Default.CodePage,EncoderFallback.ExceptionFallback,DecoderFallback.ExceptionFallback);
            return codec.GetString(bytes,from,i-from);
        }
        throw new InvalidDataException(BadLink);
    }
}
}
