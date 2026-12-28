using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Threading;
using System.Linq;

namespace Cases.Patch
{
    internal static class LegacyDx
    {
        public const string Link="https://www.nuget.org/packages/Microsoft.DXSDK.D3DX/9.29.952.8";
        const string Package="https://api.nuget.org/v3-flatcontainer/microsoft.dxsdk.d3dx/9.29.952.8/microsoft.dxsdk.d3dx.9.29.952.8.nupkg";
        const string Expected="ead0906ae8a26c18a7525da7490127a2110f7c58f18293738283e30e97c6ea4b";
        static readonly string[] Names={"D3DX9_43.dll","D3DCompiler_43.dll"};
        static readonly string[] Hashes={"36b84dfa0ef9d3ff3549a7ad54d2a8032bd22c879219ee1a959137c4ef8786c4","ffedb064adc25328b24dcf145b04045a867a5574c931516d7845babf2a08937f"};
        public static bool Installed {
            get {
                return Names.All(n=>File.Exists(Path.Combine(Environment.SystemDirectory,n)));
            }
        }
        public static void Download(string root,CancellationToken cancel)
        {
            // No system-wide installer or elevation. An explicit opt-in permits one fixed URL.
            ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
            var req=(HttpWebRequest)WebRequest.Create(Package);
            req.AllowAutoRedirect=false;
            req.Timeout=30000; req.ReadWriteTimeout=30000;
            req.UserAgent="EC-PC-Setup/296";
            using(var reg=cancel.Register(()=>req.Abort()))
            using(var web=req.GetResponse())
            using(var input=web.GetResponseStream())
            using(var buf=new MemoryStream()){
                byte[] tmp=new byte[65536];
                int n;
                while((n=input.Read(tmp,0,tmp.Length))>0){
                    cancel.ThrowIfCancellationRequested();
                    if(buf.Length+n>9833468)throw new InvalidDataException("NuGet");
                    buf.Write(tmp,0,n);
                }
                buf.Position=0;
                if(buf.Length!=9833468 || SafePath.Hash(buf)!=Expected)throw new InvalidDataException("Microsoft DXSDK: SHA-256");
                buf.Position=0;
                using(var zip=new ZipArchive(buf,ZipArchiveMode.Read)){
                    Directory.CreateDirectory(Path.Combine(root,"runtime"));
                    for(int i=0;i<Names.Length;i++){
                        var entry=zip.GetEntry("build/native/release/bin/x64/"+Names[i]);
                        string path=SafePath.FileAt(root,"runtime/"+Names[i].ToLowerInvariant());
                        using(var dst=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        using(var stream=entry.Open())stream.CopyTo(dst);
                        if(SafePath.HashFile(path)!=Hashes[i])throw new InvalidDataException(Names[i]+": SHA-256");
                    }
                    using(var dst=new FileStream(SafePath.FileAt(root,"runtime/LICENSE-Microsoft.txt"),FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    using(var stream=zip.GetEntry("LICENSE.txt").Open())stream.CopyTo(dst);
                }
            }
        }
    }
}
