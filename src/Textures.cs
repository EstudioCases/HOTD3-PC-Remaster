// Deterministic reconstruction from the player's DDS files. No images, models or network.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace Cases.Patch
{
    internal static class Textures
    {
        const int BC1 = 0x31545844, BC2 = 0x33545844;
        static readonly uint[] crcTable = Enumerable.Range(0,256).Select(i => {
            uint v=(uint)i;
            for(int j=0;j<8;j++) v=(v>>1)^((v&1)==0?0:0xedb88320u);
            return v;
        }).ToArray();
        static uint Crc(byte[] bytes)
        {
            uint c=~0u;
            for(int i=0;i<bytes.Length;i++) c=(c>>8)^crcTable[(c^bytes[i])&255];
            return ~c;
        }
        sealed class Record
        {
            public int Type, Start, Packed, Raw, Method, Bank, Locator, Mode, W, H, Limit;
            public uint Hash;
            public string File, Key;
            public Record(string text)
            {
                var f=text.Split('\t');
                Type=int.Parse(f[0]); File=f[1]; Start=int.Parse(f[2]); Packed=int.Parse(f[3]);
                Raw=int.Parse(f[4]); Method=int.Parse(f[5]); Hash=uint.Parse(f[6]);
                Bank=int.Parse(f[7]); Locator=int.Parse(f[8]); Key=f[9]; Mode=int.Parse(f[10]);
                W=int.Parse(f[11]); H=int.Parse(f[12]); Limit=int.Parse(f[13]);
                if(f.Length!=14 || Limit<1 || Limit>15 || W<1 || H<1 || W>1024 || H>1024 || Raw<128 || Raw>16777216 ||
                  Start<0 || Packed<1 || Packed>16777216 || (Method!=0 && Method!=8) || Type<0 || Type>2)
                    throw new InvalidDataException("DDS recipe");
            }
        }
        static int U(byte[] b,int at) { return BitConverter.ToInt32(b,at); }
        static void Set(byte[] b,int at,int v)
        {
            b[at]=(byte)v;b[at+1]=(byte)(v>>8);b[at+2]=(byte)(v>>16);b[at+3]=(byte)(v>>24);
        }
        static int Pack(int r,int g,int b,int a=255) { return b|(g<<8)|(r<<16)|(a<<24); }
        static int Expand(int p)
        {
            int r=p>>11,g=(p>>5)&63,b=p&31;
            return Pack(r*8+r/4,g*4+g/16,b*8+b/4);
        }
        static int To565(int p)
        {
            return (((((p>>16)&255)*31+127)/255)<<11)|(((((p>>8)&255)*63+127)/255)<<5)|(((p&255)*31+127)/255);
        }
        static int Blend(int a,int b,int wa,int wb)
        {
            int s=wa+wb;
            return Pack((((a>>16)&255)*wa+((b>>16)&255)*wb)/s,(((a>>8)&255)*wa+((b>>8)&255)*wb)/s,
                ((a&255)*wa+(b&255)*wb)/s);
        }
        static int[] Decode(byte[] b,int w,int h,int format)
        {
            int[] p=new int[w*h];
            if(format==0)
            {
                if(U(b,88)!=32 || U(b,92)!=0xff0000 || U(b,96)!=0xff00 || U(b,100)!=255)
                    throw new InvalidDataException("BGRA");
                Buffer.BlockCopy(b,128,p,0,p.Length*4);
                if(U(b,104)==0)for(int j=0;j<p.Length;j++) p[j]|=unchecked((int)0xff000000);
                return p;
            }
            if(format!=BC1 && format!=BC2)throw new InvalidDataException("DXT");
            int[] pal=new int[4];
            int pos=128;
            for(int y=0;y<h;y+=4)
            for(int x=0;x<w;x+=4)
            {
                ulong alpha=ulong.MaxValue;
                if(format==BC2){alpha=BitConverter.ToUInt64(b,pos);pos+=8;}
                int c0=BitConverter.ToUInt16(b,pos),c1=BitConverter.ToUInt16(b,pos+2);
                pal[0]=Expand(c0);pal[1]=Expand(c1);
                bool three=c0<=c1 && format==BC1;
                pal[2]=Blend(pal[0],pal[1],three?1:2,1);
                pal[3]=three?0:Blend(pal[0],pal[1],1,2);
                int bits=U(b,pos+4);pos+=8;
                for(int v=0;v<4;v++)
                for(int u=0;u<4;u++)
                {
                    int color=pal[bits&3];bits>>=2;
                    if(format==BC2)color=(color&0xffffff)|((int)(alpha&15)*17<<24);
                    alpha>>=4;
                    if(x+u<w && y+v<h)p[(y+v)*w+x+u]=color;
                }
            }
            return p;
        }
        // Catmull-Rom at 1/4 of a texel. Clamp ringing to the central pair.
        static int Cubic(int a,int b,int c,int d)
        {
            int v=(-9*a+111*b+29*c-3*d+64)>>7;
            return b<c ? (v<b?b:v>c?c:v) : (v<c?c:v>b?b:v);
        }
        static int Filter(int a,int b,int c,int d)
        {
            if(b==c)return b;
            int x=(int)((uint)b>>24),y=(int)((uint)c>>24);
            if((x&y)!=255)
            {
                // Coverage-weighted color avoids black outlines on a transparent texel.
                int den=3*x+y;
                if(den==0)return 0;
                int half=den>>1;
                return Pack((3*x*((b>>16)&255)+y*((c>>16)&255)+half)/den,
                    (3*x*((b>>8)&255)+y*((c>>8)&255)+half)/den,
                    (3*x*(b&255)+y*(c&255)+half)/den,(den+2)>>2);
            }
            if((uint)a<0xff000000u)a=b;
            if((uint)d<0xff000000u)d=c;
            return Pack(Cubic((a>>16)&255,(b>>16)&255,(c>>16)&255,(d>>16)&255),
                Cubic((a>>8)&255,(b>>8)&255,(c>>8)&255,(d>>8)&255),
                Cubic(a&255,b&255,c&255,d&255));
        }
        static int[] DoubleSize(int[] p,int w,int h,bool wrap)
        {
            int[] tmp=new int[2*w*h],dst=new int[4*w*h];
            for(int y=0;y<h;y++)
            {
                int row=y*w;
                for(int x=0;x<w;x++){
                    int i=row+x,a=p[x>1?i-2:row+(wrap?(x+2*w-2)%w:0)],b=p[x>0?i-1:row+(wrap?w-1:0)],c=p[i];
                    int d=p[x+1<w?i+1:row+(wrap?0:w-1)],e=p[x+2<w?i+2:row+(wrap?(x+2)%w:w-1)];
                    tmp[2*i]=Filter(d,c,b,a);
                    tmp[2*i+1]=Filter(b,c,d,e);
                }
            }
            int stride=2*w;
            for(int y=0;y<h;y++)
            {
                int row=y*stride,prev2=(y>1?y-2:wrap?(y+2*h-2)%h:0)*stride;
                int prev=(y>0?y-1:wrap?h-1:0)*stride;
                int next=(y+1<h?y+1:wrap?0:h-1)*stride;
                int next2=(y+2<h?y+2:wrap?(y+2)%h:h-1)*stride;
                for(int x=0;x<stride;x++){
                    int a=tmp[prev2+x],b=tmp[prev+x],c=tmp[row+x],d=tmp[next+x],e=tmp[next2+x];
                    dst[2*row+x]=Filter(d,c,b,a);
                    dst[2*row+x+stride]=Filter(b,c,d,e);
                }
            }
            return dst;
        }
        static int[] HalfSize(int[] p,int w,int h)
        {
            int nw=Math.Max(1,w>>1),nh=Math.Max(1,h>>1);
            int[] dst=new int[nw*nh];
            for(int y=0;y<nh;y++)for(int x=0;x<nw;x++){
                int a=0,r=0,g=0,b=0;
                for(int j=0;j<2;j++)for(int i=0;i<2;i++){
                    int c=p[Math.Min(2*y+j,h-1)*w+Math.Min(2*x+i,w-1)];
                    int v=(int)((uint)c>>24);
                    a+=v;r+=((c>>16)&255)*v;g+=((c>>8)&255)*v;b+=(c&255)*v;
                }
                if(a>0)dst[y*nw+x]=Pack((r+a/2)/a,(g+a/2)/a,(b+a/2)/a,(a+2)/4);
            }
            return dst;
        }
        static int Bytes(int w,int h,int format)
        {
            return format==0 ? 4*w*h : ((w+3)/4)*((h+3)/4)*(format==BC1?8:16);
        }
        static void Compress(int[] p,int w,int h,int format,byte[] dest,int offset)
        {
            int[] pixels=new int[16];
            for(int y=0;y<h;y+=4)
            for(int x=0;x<w;x+=4){
                int r0=255,g0=255,b0=255,r1=0,g1=0,b1=0;
                ulong alpha=0;
                int sumR=0,sumG=0,sumB=0;
                bool transparent=false;
                for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                    int k=4*j+i,px=p[Math.Min(h-1,y+j)*w+Math.Min(w-1,x+i)];
                    pixels[k]=px;
                    int a=(int)((uint)px>>24);
                    if(format==BC1 && a<128){transparent=true;continue;}
                    alpha|=(ulong)((a+8)/17)<<(k*4);
                    int r=(px>>16)&255,g=(px>>8)&255,b=px&255;
                    sumR+=r;sumG+=g;sumB+=b;
                    r0=Math.Min(r0,r);g0=Math.Min(g0,g);b0=Math.Min(b0,b);
                    r1=Math.Max(r1,r);g1=Math.Max(g1,g);b1=Math.Max(b1,b);
                }
                if(format==BC2){Set(dest,offset,(int)alpha);Set(dest,offset+4,(int)(alpha>>32));offset+=8;}
                // Choose the color-box diagonal using channel covariance.
                int rr=0,gg=0,bb=0;
                int dominant=r1-r0>=g1-g0 && r1-r0>=b1-b0?16:g1-g0>=b1-b0?8:0;
                int baseSum=dominant==16?sumR:dominant==8?sumG:sumB;
                for(int k=0;k<16;k++){
                    int px=pixels[k],t=16*((px>>dominant)&255)-baseSum;
                    rr+=t*((px>>16)&255);gg+=t*((px>>8)&255);bb+=t*(px&255);
                }
                int high=To565(Pack(rr>=0?r1:r0,gg>=0?g1:g0,bb>=0?b1:b0));
                int low=To565(Pack(rr>=0?r0:r1,gg>=0?g0:g1,bb>=0?b0:b1));
                if(transparent?high>low:high<low){int swap=high;high=low;low=swap;}
                int first=Expand(high),last=Expand(low),bits=0;
                int red=(last>>16)&255,green=(last>>8)&255,blue=last&255;
                int dr=((first>>16)&255)-red,dg=((first>>8)&255)-green,db=(first&255)-blue;
                int len=dr*dr+dg*dg+db*db;
                if(high!=low || transparent)for(int k=15;k>=0;k--){
                    int px=pixels[k],t=(((px>>16)&255)-red)*dr+(((px>>8)&255)-green)*dg+((px&255)-blue)*db;
                    int ix=transparent ? ((uint)px<0x80000000u?3:t*4<len?1:t*4>=3*len?0:2):
                        (6*t<len?1:6*t>=5*len?0:2*t<len?3:2);
                    bits=(bits<<2)|ix;
                }
                Set(dest,offset,high|(low<<16));Set(dest,offset+4,bits);offset+=8;
            }
        }
        static byte[] Build(Record r,string root,byte[] model,out int levels)
        {
            byte[] raw=new byte[r.Raw];
            using(Stream src=r.File=="fs/MDL.AFS"? (Stream)new MemoryStream(model,false):
                new FileStream(SafePath.FileAt(root,r.File),FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                src.Position=r.Start;
                if(r.Method==8){
                    using(var unzip=new DeflateStream(src,CompressionMode.Decompress,true)){
                        Read(unzip,raw);
                        if(unzip.ReadByte()!=-1)throw new InvalidDataException("DDS length");
                    }
                } else Read(src,raw);
            }
            if(Crc(raw)!=r.Hash || U(raw,0)!=0x20534444 || U(raw,12)!=r.H || U(raw,16)!=r.W)
                throw new InvalidDataException("DDS "+r.File+" @"+r.Start);
            bool originalAlpha=(r.Mode&512)!=0;
            int format=U(raw,84),type=r.Type==0&&!originalAlpha ? format:0;
            int scale=originalAlpha?1:r.Type==2?8:4;
            int w=r.W*scale,h=r.H*scale,bytes=128;
            levels=0;
            for(int x=w,y=h;;x=Math.Max(1,x/2),y=Math.Max(1,y/2)){
                bytes+=Bytes(x,y,type);levels++;if(x==1 && y==1)break;
            }
            if(bytes>16777216)throw new InvalidDataException("DDS extent");
            byte[] dst=new byte[bytes];
            Set(dst,0,0x20534444);Set(dst,4,124);Set(dst,8,type==0?0x2100f:0xa1007);
            Set(dst,12,h);Set(dst,16,w);Set(dst,20,type==0?w*4:Bytes(w,h,type));Set(dst,28,levels);
            Set(dst,76,32);Set(dst,80,type==0?0x41:4);Set(dst,84,type);
            if(type==0){
                Set(dst,88,32);Set(dst,92,0xff0000);Set(dst,96,0xff00);Set(dst,100,255);Set(dst,104,unchecked((int)0xff000000));
            }
            Set(dst,108,0x401008);
            int[] p=Decode(raw,r.W,r.H,format);
            int begin=128;
            for(int n=1;n<scale;n*=2)begin+=Bytes(r.W*n*2,r.H*n*2,type);
            int pos=begin,rawPos=128;
            int nativeLevels=Math.Max(1,U(raw,28));
            for(int x=r.W,y=r.H,m=0;;x=Math.Max(1,x/2),y=Math.Max(1,y/2),m++){
                int length=Bytes(x,y,type);
                if(type==0)Buffer.BlockCopy(p,0,dst,pos,length);
                else if(m<nativeLevels && rawPos+length<=raw.Length)
                    Buffer.BlockCopy(raw,rawPos,dst,pos,length);
                else Compress(p,x,y,type,dst,pos);
                pos+=length;rawPos+=length;
                if(x==1 && y==1)break;
                if(type==0 || nativeLevels<levels)p=HalfSize(p,x,y);
            }
            if(pos!=dst.Length)throw new InvalidDataException("Mip chain");
            if(scale>1){
                p=Decode(raw,r.W,r.H,format);pos=begin;
                for(int n=1;n<scale;n*=2){
                    int x=r.W*n,y=r.H*n;
                    p=DoubleSize(p,x,y,r.Type==0);
                    pos-=Bytes(2*x,2*y,type);
                    if(type==0)Buffer.BlockCopy(p,0,dst,pos,16*x*y);
                    else Compress(p,2*x,2*y,type,dst,pos);
                }
                if(pos!=128)throw new InvalidDataException("DDS header");
            }
            return dst;
        }
        static void Read(Stream s,byte[] buf)
        {
            for(int p=0;p<buf.Length;){
                int n=s.Read(buf,p,buf.Length-p);
                if(n<=0)throw new EndOfStreamException();
                p+=n;
            }
        }
        static void WriteFile(string root,string relative,byte[] data)
        {
            var name=SafePath.FileAt(root,relative);
            Directory.CreateDirectory(Path.GetDirectoryName(name));
            using(var f=new FileStream(name,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                f.Write(data,0,data.Length);
        }
        internal static void Generate(string root,string info,CancellationToken cancel,Action<int,int> update)
        {
            var rows=info.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Select(l=>new Record(l.TrimEnd('\r'))).ToList();
            int scenery=rows.TakeWhile(r=>r.Type==0).Count();
            if(scenery!=1527 || rows.Count!=1784 || rows.Count(r=>r.Type==1)!=228)
                throw new InvalidDataException("Recipe");
            byte[] mdl=File.ReadAllBytes(SafePath.FileAt(root,"fs/MDL.AFS"));
            byte[] index=new byte[scenery*32];
            var po=new ParallelOptions { CancellationToken=cancel, MaxDegreeOfParallelism=Math.Min(4,Math.Max(1,Environment.ProcessorCount-1)) };
            using(var hdt=new FileStream(SafePath.FileAt(root,"scenery.hdt"),FileMode.CreateNew,FileAccess.Write,FileShare.None,262144,FileOptions.SequentialScan)){
                for(int start=0;start<rows.Count;){
                    cancel.ThrowIfCancellationRequested();
                    int count=Math.Min(start<scenery?12:4,rows.Count-start);
                    if(start<scenery)count=Math.Min(count,scenery-start);
                    var items=new byte[count][];
                    int[] mips=new int[count];
                    uint[] checks=new uint[count];
                    Parallel.For(0,count,po,j=>{
                        var r=rows[start+j];
                        var d=Build(r,root,mdl,out mips[j]);
                        if(r.Type==0){items[j]=d;checks[j]=Crc(d);}
                        else WriteFile(root,r.Key,d);
                    });
                    for(int j=0;j<count && start+j<scenery;j++){
                        var r=rows[start+j];
                        int pos=32*(start+j);
                        var d=items[j];
                        Set(index,pos,r.Bank);Set(index,pos+4,r.Locator);Set(index,pos+8,r.Packed);
                        Set(index,pos+12,(int)uint.Parse(r.Key,CultureInfo.InvariantCulture));
                        Set(index,pos+16,checked((int)hdt.Position));Set(index,pos+20,d.Length);
                        Set(index,pos+24,(int)checks[j]);Set(index,pos+28,r.Mode|Math.Min(mips[j],r.Limit));
                        hdt.Write(d,0,d.Length);
                    }
                    start+=count;update(start,rows.Count);
                }
                var footer=new byte[16];Set(footer,0,0x33544448);Set(footer,4,scenery);
                Set(footer,8,checked((int)hdt.Position));Set(footer,12,(int)Crc(index));
                hdt.Write(index,0,index.Length);hdt.Write(footer,0,16);
            }
        }
    }
}
