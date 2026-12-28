using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

namespace Cases.Patch
{
    // One embedded, checksummed package. No self-extracting shell, external command or DLL loader.
    internal sealed class Payload : IDisposable
    {
        sealed class Item
        {
            public int Size, Packed;
            public long Position;
            public string Digest;
        }
        readonly Dictionary<string,Item> table=new Dictionary<string,Item>(StringComparer.OrdinalIgnoreCase);
        readonly Stream src;
        public IEnumerable<string> Keys { get {return table.Keys.OrderBy(x=>x,StringComparer.Ordinal);} }
        public string Digest(string key){return table[key].Digest;}
        public long Size(string key){return table[key].Size;}
        static byte[] Block(Stream s,int size)
        {
            var b=new byte[size];
            for(int pos=0;pos<size;){
                int got=s.Read(b,pos,size-pos);
                if(got<=0)throw new InvalidDataException("Package / Paquete");
                pos+=got;
            }
            return b;
        }
        public Payload()
        {
            src=Assembly.GetExecutingAssembly().GetManifestResourceStream("EC.payload");
            if(src==null || src.Length>134217728 || SafePath.Hash(src)!=BuildInfo.Digest)
                throw new InvalidDataException("Installer damaged. Download it again. / Instalador dañado. Descárgalo de nuevo.");
            src.Position=0;
            if(Encoding.ASCII.GetString(Block(src,8))!="ECPC296\n")throw new InvalidDataException("ECPC296");
            int n=BitConverter.ToInt32(Block(src,4),0);
            if(n<100||n>131072)throw new InvalidDataException("Index / Índice");
            var lines=Encoding.UTF8.GetString(Block(src,n)).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries);
            long start=src.Position;
            foreach(string l in lines){
                var r=l.Split('\t');
                int raw=int.Parse(r[1],CultureInfo.InvariantCulture),packed=int.Parse(r[2],CultureInfo.InvariantCulture);
                if(r.Length!=4||raw<1||raw>41943040||packed<1||packed>41943040||start+packed>src.Length||r[3].Length!=64)
                    throw new InvalidDataException("Entry / Entrada");
                table.Add(r[0],new Item{Size=raw,Packed=packed,Position=start,Digest=r[3]});
                start+=packed;
            }
            if(start!=src.Length)throw new InvalidDataException("Incomplete / Incompleto");
        }
        public byte[] Read(string key)
        {
            Item entry=table[key];
            src.Position=entry.Position;
            using(var buf=new MemoryStream(Block(src,entry.Packed),false))
            using(var deflate=new DeflateStream(buf,CompressionMode.Decompress)){
                var result=Block(deflate,entry.Size);
                if(deflate.ReadByte()!=-1 || SafePath.Hash(new MemoryStream(result,false))!=entry.Digest)
                    throw new InvalidDataException(key);
                return result;
            }
        }
        public string Text(string key){return Encoding.UTF8.GetString(Read(key));}
        public IEnumerable<string[]> Rows(string key)
        {
            return Text(key).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Select(l=>l.TrimEnd('\r').Split('\t'));
        }
        public static byte[] Apply(string origin,byte[] instructions,int expected,CancellationToken cancel)
        {
            byte[] original=File.ReadAllBytes(origin),result=new byte[expected];
            int pos=0;
            for(int i=0;i<instructions.Length;){
                cancel.ThrowIfCancellationRequested();
                int start=BitConverter.ToInt32(instructions,i),len=BitConverter.ToInt32(instructions,i+4);
                i+=8;
                if(start<0 || start>=original.Length || len<=0 || len>expected-pos || len>instructions.Length-i)
                    throw new InvalidDataException("Delta");
                for(int end=i+len;i<end;i++){
                    result[pos++]=(byte)(instructions[i]+original[start++]);
                    if(start==original.Length)start=0;
                }
            }
            if(pos!=expected)throw new InvalidDataException("Delta size / Tamaño del parche");
            return result;
        }
        public void Dispose(){src.Dispose();}
    }
}
