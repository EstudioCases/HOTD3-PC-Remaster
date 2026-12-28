using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Cases.Patch
{
    internal sealed class Request
    {
        public string Source,Target;
        public bool Spanish,Classic,DownloadDx,CheckOnly;
        public string T(string es,string en){return Spanish?es:en;}
    }
    internal sealed class Install
    {
        sealed class Record
        {
            public string Relative,Source,Sum,Patch;
            public int Size;
        }
        readonly Request op;
        readonly CancellationToken token;
        readonly Action<int,string> progress;
        const string OriginalCover="3957874a4b09b6ea00b46e90a92b191f372531aa0ac0fd23d0a74630ef40d77b";
        static readonly string[] Roots={"","_remaster_backup/original/","_remaster_backup/texture_fix_originals/","RemasterAssets/TexturasSD_Clean/"};
        public int Restored{get;private set;}
        public Install(Request request,Action<int,string> report,CancellationToken cancel)
        {
            op=request;progress=report;token=cancel;
        }
        string T(string es,string en){return op.T(es,en);}
        void Progress(int n,string message)
        {
            token.ThrowIfCancellationRequested();
            progress(n,message);
        }
        public static string DefaultPC()
        {
            string common=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            foreach(string parent in new[]{common,Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)}){
                foreach(string product in new[]{"THE HOUSE OF THE DEAD3_EU","THE HOUSE OF THE DEAD3","THE HOUSE OF THE DEAD 3"}){
                    var dir=Path.Combine(parent,"SEGA",product);
                    if(File.Exists(Path.Combine(dir,"exe","hod3pc.exe")))return dir;
                }
            }
            return "";
        }
        public static string NewTarget(string parent)
        {
            var root=Path.Combine(parent,"HOTD3 Remaster x64");
            for(int i=1;i<1000;i++){
                string test=i==1?root:root+" ("+i+")";
                if(!File.Exists(test)&&!Directory.Exists(test))return test;
            }
            return root;
        }
        public static string DefaultTarget(){return NewTarget(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));}
        static bool Plain(string path)
        {
            for(string p=path;!string.IsNullOrEmpty(p);p=Path.GetDirectoryName(p))
                if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return false;
            return true;
        }
        string Full(string raw)
        {
            var text=(raw??"").Trim().Trim('"').Replace('/','\\');
            if(text.Length<3 || text[1]!=':' || text[2]!='\\'||text.IndexOf(':',2)>=0 ||
                text.Split('\\').Skip(1).Any(x=>x.Trim()!=x || x.EndsWith(".") || x.IndexOfAny(Path.GetInvalidFileNameChars())!=-1))
                throw new IOException(T("Indica una carpeta local con ruta completa.","Choose a full local folder path."));
            string value=Path.GetFullPath(text);
            if(value.Length>3)value=value.TrimEnd('\\');
            if(value.Length>158)throw new IOException(T("Usa una ruta más corta (máximo 158 caracteres).","Use a shorter path (up to 158 characters)."));
            return value;
        }
        static bool Below(string child,string parent)
        {
            return (child.TrimEnd('\\')+"\\").StartsWith(parent.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
        }
        public string CheckSource()
        {
            string root=Full(op.Source);
            if(!Directory.Exists(root) || !Plain(root))
                throw new IOException(T("Elige la carpeta de la edición original de PC, sin enlaces.","Choose the original PC installation folder, not a link."));
            if(root.EndsWith("\\exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(Path.Combine(root,"hod3pc.exe")))
                root=Path.GetDirectoryName(root);
            string exe=SafePath.FileAt(root,"exe/hod3pc.exe");
            if(!File.Exists(exe)||!Plain(exe))throw new IOException(T(
                "No encuentro exe\\hod3pc.exe. Elige la carpeta que contiene exe, fs, fs2, media y mvi.",
                "Missing exe\\hod3pc.exe. Select the folder containing exe, fs, fs2, media and mvi."));
            using(var f=new BinaryReader(File.OpenRead(exe))){
                bool ok=f.BaseStream.Length>=1048576 && f.BaseStream.Length<=67108864 && f.ReadUInt16()==0x5a4d;
                f.BaseStream.Position=60;
                int off=f.ReadInt32();
                ok=ok&&off>=64&&off<f.BaseStream.Length-26;
                if(ok){
                    f.BaseStream.Position=off;
                    ok=f.ReadInt32()==0x4550&&f.ReadUInt16()==0x14c;
                    f.BaseStream.Position=off+24;
                    ok=ok&&f.ReadUInt16()==0x10b;
                }
                if(!ok)throw new IOException(T("No se reconoce el ejecutable de PC.","Unrecognized PC executable."));
            }
            return root;
        }
        void CheckTarget(string root,string target,long size)
        {
            if(target.Length<=3||Below(target,root)||Below(root,target))
                throw new IOException(T("Elige otro destino fuera de la carpeta original.","Choose a destination outside the original game folder."));
            if(File.Exists(target)||Directory.Exists(target))
                throw new IOException(T("El destino ya existe. Indica una carpeta nueva. No se sobrescribirá nada.",
                    "Destination already exists. Choose a new folder. Nothing will be overwritten."));
            string parent=Path.GetDirectoryName(target);
            if(!Directory.Exists(parent)||!Plain(parent))
                throw new IOException(T("Selecciona una carpeta superior existente sin enlaces.","Choose an existing parent folder without links."));
            SafePath.FileAt(parent,Path.GetFileName(target));
            var drive=new DriveInfo(Path.GetPathRoot(parent));
            if(drive.DriveType==DriveType.Network || drive.DriveType==DriveType.CDRom)
                throw new IOException(T("Elige un disco local de escritura.","Choose a writable local drive."));
            if(drive.AvailableFreeSpace<size+100*1024*1024)
                throw new IOException(T("Espacio insuficiente. Libera al menos ","Not enough space. Allow at least ")+
                    Math.Ceiling((size+100*1024*1024)/1048576.0).ToString("0")+" MiB.");
            if(!LegacyDx.Installed&&!op.DownloadDx)
                throw new IOException(T("Falta DirectX 9 auxiliar (x64). Autoriza la descarga de Microsoft o instala DirectX y vuelve a intentarlo.",
                    "DirectX 9 helpers (x64) missing. Allow the Microsoft download or install DirectX and try again."));
        }
        List<Record> Validate(string root,Payload pack)
        {
            var rows=pack.Rows("pc.tsv").ToList();
            var valid=new List<Record>();
            var problems=new List<string>();
            var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if(rows.Count!=624)throw new InvalidDataException("EU PC index");
            for(int i=0;i<rows.Count;i++){
                var a=rows[i];string file=a[0];
                if(!paths.Add(file)||!(file.StartsWith("fs/")||file.StartsWith("fs2/")||file.StartsWith("mvi/")||file.StartsWith("media/")))
                    throw new InvalidDataException("EU PC index");
                if(i%10==0)Progress(2+(op.CheckOnly?95:19)*i/rows.Count,T("Comprobando ","Checking ")+(i+1)+" / "+rows.Count+"  ·  "+file);
                int final=int.Parse(a[1]),initial=int.Parse(a[3]);
                Record found=null;
                foreach(string rel in Roots){
                    if(rel.Length!=0 && !file.StartsWith("fs2/") && !file.StartsWith("fs/"))break;
                    string path=SafePath.FileAt(root,rel+file);
                    if(!File.Exists(path)||!Plain(path))continue;
                    long size=new FileInfo(path).Length;
                    if(size!=final&&size!=initial)continue;
                    string hash=SafePath.HashFile(path);
                    bool changed=size==final&&hash==a[2];
                    if(!changed && (size!=initial || hash!=a[4] || a.Length!=6))continue;
                    found=new Record{Relative=file,Source=path,Size=final,Sum=a[2],Patch=changed?null:a[5]};
                    if(rel.Length!=0)Restored++;
                    break;
                }
                if(found==null)problems.Add(file);else valid.Add(found);
            }
            if(problems.Any())throw new InvalidDataException(T("Archivos ausentes o distintos: ","Missing or changed files: ")+problems.Count+
                ". "+string.Join(", ",problems.Take(4))+(problems.Count>4?"…":"")+
                T(". Usa una copia limpia de la edición europea de PC.",". Use a clean European PC installation."));
            return valid;
        }
        static void Write(string file,byte[] buf)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                output.Write(buf,0,buf.Length);
        }
        static void Check(string file,long size,string hash)
        {
            if(new FileInfo(file).Length!=size||SafePath.HashFile(file)!=hash)
                throw new InvalidDataException("SHA-256: "+Path.GetFileName(file));
        }
        void CopyPc(string folder,List<Record> records,Payload pack)
        {
            int n=0;
            foreach(var r in records){
                token.ThrowIfCancellationRequested();
                if(n%12==0||r.Patch!=null)Progress(22+14*n/records.Count,T("Preparando ","Preparing ")+r.Relative);
                string dest=SafePath.FileAt(folder,r.Relative);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if(r.Patch==null){
                    using(var input=new FileStream(r.Source,FileMode.Open,FileAccess.Read,FileShare.Read))
                    using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None))input.CopyTo(output);
                }else Write(dest,Payload.Apply(r.Source,pack.Read(r.Patch),r.Size,token));
                Check(dest,r.Size,r.Sum);n++;
            }
            foreach(var row in pack.Rows("visual.tsv")){
                int size=int.Parse(row[2]);
                string input=SafePath.FileAt(folder,row[0]),outFile=SafePath.FileAt(folder,row[1]);
                Write(outFile,Payload.Apply(input,pack.Read(row[4]),size,token));Check(outFile,size,row[3]);
            }
        }
        void Extract(string stage,Payload pack,string root)
        {
            foreach(var f in pack.Keys.Where(k=>k.StartsWith("mod/",StringComparison.Ordinal))){
                token.ThrowIfCancellationRequested();
                var rel=f.Substring(4);
                if(rel.Equals("settings.ini",StringComparison.OrdinalIgnoreCase)||rel.StartsWith("profile/",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Forbidden / Prohibido: "+rel);
                var dest=SafePath.FileAt(stage,rel);
                Write(dest,pack.Read(f));Check(dest,pack.Size(f),pack.Digest(f));
            }
            string cover=Path.Combine(root,"bk.BMP");
            if(File.Exists(cover)&&Plain(cover)&&new FileInfo(cover).Length==921656 && SafePath.HashFile(cover)==OriginalCover){
                var dest=SafePath.FileAt(stage,"remaster/pc_cover.bmp");
                Write(dest,File.ReadAllBytes(cover));Check(dest,921656,OriginalCover);
            }
            string ini=pack.Text("config").Replace("\r\n","\n");
            if(!op.Spanish)ini=ini.Replace("language=spanish","language=english");
            if(op.Classic)ini=ini.Replace("weapon_hd=1","weapon_hd=0").Replace("scenery_quality=2","scenery_quality=0")
                .Replace("remaster_ui=1","remaster_ui=0").Replace("msaa=2","msaa=0").Replace("smaa=high","smaa=off")
                .Replace("anisotropic=16","anisotropic=4");
            Write(Path.Combine(stage,"settings.ini"),Encoding.UTF8.GetBytes(ini.Replace("\n","\r\n")));
            var game=Path.Combine(stage,"HOTD3Native64.exe");
            string alias=Path.Combine(stage,"HOTD3Native64_Remaster.exe");
            File.Copy(game,alias,false);
            Check(alias,pack.Size("mod/HOTD3Native64.exe"),pack.Digest("mod/HOTD3Native64.exe"));
        }
        // Never follow a junction, even during cancellation. Only this invocation's fresh stage is ours.
        static void ClearStage(string folder,string prefix)
        {
            string path=Path.GetFullPath(folder);
            if(!Below(path,prefix)||!Plain(path))throw new IOException("Stage / Temporal");
            foreach(string item in Directory.EnumerateFileSystemEntries(path)){
                var attrs=File.GetAttributes(item);
                if((attrs&FileAttributes.ReparsePoint)!=0)throw new IOException("Link / Enlace");
                if((attrs&FileAttributes.Directory)!=0)ClearStage(item,prefix);
                else File.Delete(item);
            }
            Directory.Delete(path,false);
        }
        [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool CreateDirectoryW(string name,IntPtr security);
        public void Run()
        {
            Progress(1,T("Verificando instalador…","Checking installer…"));
            using(var pack=new Payload()){
                string root=CheckSource();
                long bytes=pack.Rows("pc.tsv").Sum(row=>long.Parse(row[1]))+pack.Keys.Where(k=>k.StartsWith("mod/")).Sum(k=>pack.Size(k))
                    +pack.Size("mod/HOTD3Native64.exe")+17000000;
                if(!op.Classic)bytes+=pack.Rows("output.tsv").Sum(row=>long.Parse(row[1]));
                string dest=null,parent=null;
                if(!op.CheckOnly){
                    dest=Full(op.Target);CheckTarget(root,dest,bytes);
                    parent=Path.GetDirectoryName(dest);
                }
                var pc=Validate(root,pack);
                if(op.CheckOnly){
                    Progress(100,T("Copia compatible. 624 archivos verificados.","Compatible installation. 624 files verified."));
                    return;
                }
                string id=".ec296-"+Guid.NewGuid().ToString("N");
                var stage=Path.Combine(parent,id);
                if(stage.Length>179)throw new IOException(T("Usa una ruta de destino más corta.","Choose a shorter destination path."));
                if(!CreateDirectoryW(stage,IntPtr.Zero))
                    throw new IOException(T("No se pudo crear la carpeta temporal. Elige un destino con permiso de escritura.",
                        "Cannot create the temporary folder. Choose a writable destination."));
                bool completed=false;
                try{
                    CopyPc(stage,pc,pack);
                    Progress(37,T("Instalando el motor x64 y EC Play…","Installing the x64 engine and EC Play…"));
                    Extract(stage,pack,root);
                    if(op.DownloadDx){
                        Progress(39,T("Descargando DirectX desde Microsoft NuGet…","Downloading DirectX from Microsoft NuGet…"));
                        LegacyDx.Download(stage,token);
                    }
                    if(!op.Classic){
                        Textures.Generate(stage,pack.Text("hd.tsv"),token,(count,total)=>{
                            var title=count<=1527?T("Escenarios","Scenery"):count<=1755?T("Interfaz","Interface"):T("Escopeta","Shotgun");
                            Progress(40+50*count/total,title+"   ·   "+count+" / "+total);
                        });
                        int i=0;
                        foreach(var row in pack.Rows("output.tsv")){
                            if(i%8==0)Progress(91+7*i/258,T("Verificando texturas…","Verifying textures…"));
                            Check(SafePath.FileAt(stage,row[0]),long.Parse(row[1]),row[2]);i++;
                        }
                    }
                    Progress(99,T("Finalizando…","Finishing…"));
                    if(!Plain(stage)||!Plain(parent))throw new IOException("Stage / Temporal");
                    Directory.Move(stage,dest);
                    completed=true;
                    op.Target=dest;
                }catch(Exception ex){
                    if(token.IsCancellationRequested)throw new OperationCanceledException("Cancelled",ex,token);
                    throw;
                }finally{
                    if(!completed && Directory.Exists(stage) && string.Equals(Path.GetDirectoryName(stage),parent,StringComparison.OrdinalIgnoreCase)
                        && Path.GetFileName(stage)==id){
                        try{ClearStage(stage,stage);}
                        catch(Exception ex){throw new IOException(T("No se pudo limpiar la carpeta temporal: ","Could not remove temporary folder: ")+stage,ex);}
                    }
                }
                progress(100,T("Instalación completada. El original sigue intacto.","Installation complete. The original is unchanged."));
            }
        }
    }
}
