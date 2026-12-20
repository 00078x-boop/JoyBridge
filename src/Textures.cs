using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Generates local-only replacements. The source pool is opened read-only.
// RDS5/ETPF layout and RDNA2 D64K element coordinates; see SOURCES.md.
static class Textures {
 public const string Pool=@"data\ttdb\ui\ttdb_ui.ttpf";
 public static readonly ulong[] IDs={0x608bf472bbebdf5aUL,0x50b4807ac9c04456UL,0x28fccff5c16fee70UL};
 public static string FileFor(ulong id){return "JoyBridge-"+id.ToString("X16")+".dgtex";}
 const int Bytes=4194304;
 static void Require(bool ok){if(!ok)throw new InvalidDataException("A versão das texturas do JoySystem é incompatível.");}
 static int U(byte[] data,int at){return BitConverter.ToInt32(data,at);}
 static byte[] Original(BinaryReader r,ulong key,out byte[] desc){
    Stream s=r.BaseStream;s.Position=0; Require(r.ReadUInt32()==0x35534452);
    int n=r.ReadInt32(); Require(n>1&&n<100000);
    int idx=(16+8*n+255)&~255; s.Position=idx;
    Require(r.ReadUInt32()==0x46505445); r.ReadInt32();int count=r.ReadInt32();Require(count>0&&count<100000);
    s.Position=idx+16+16*count; int i=0;
    for(;i<count;i++)if(r.ReadUInt64()==key)break;
    Require(i<count); s.Position=idx+16+i*16;desc=r.ReadBytes(16);
    Require(desc.Length==16&&U(desc,0)==(2047|(2047<<14))&&((U(desc,4)>>3)&127)==98&&((U(desc,4)>>24)&15)==0);
    long start=(U(desc,8)&0x1fffff)*4096L;
    s.Position=24;long addr=0;int len=0;
    for(int q=0;q<n-2;q++){
      uint a=r.ReadUInt32(),b=r.ReadUInt32();
      if((b&0xfffff)*16384L+(a>>30)*4096L!=start)continue;
      Require(((a>>26)&15)==8);
      uint c=r.ReadUInt32(),d=r.ReadUInt32();
      Require((d&0xfffff)*16384L+(c>>30)*4096L-start==Bytes);
      addr=(a&0x3ffffff)*256L;len=checked((int)((c&0x3ffffff)*256L-addr-(b>>20)));break;
    }
    Require(addr>idx&&len>6&&len<Bytes*2&&addr+len<=s.Length);
    s.Position=addr;var z=r.ReadBytes(len);Require(z.Length==len&&z[0]==120);
    byte[] data=new byte[Bytes];
    using(var ms=new MemoryStream(z,2,len-6,false))
    using(var def=new DeflateStream(ms,CompressionMode.Decompress)){
      int pos=0;while(pos<Bytes){int got=def.Read(data,pos,Bytes-pos);Require(got>0);pos+=got;}
      Require(def.ReadByte()==-1);
    }
    uint lo=1,hi=0;foreach(byte v in data){lo=(lo+v)%65521;hi=(hi+lo)%65521;}
    Require((hi<<16|lo)==((uint)z[len-4]<<24|(uint)z[len-3]<<16|(uint)z[len-2]<<8|z[len-1]));
    return data;
 }
 public static int Address(int x,int y){
    int tile=(y>>6)*8+(x>>6);
    int p=(x&1)|((y&1)<<1)|((x&2)<<1)|((y&2)<<2);
    for(int bit=2;bit<6;bit++)p|=((y>>bit)&1)<<(2*bit)|((x>>bit)&1)<<(2*bit+1);
    return tile*65536+p*16;
 }
 // Opaque BC7 mode 6. Endpoints share their low bit with alpha.
 static void Put(byte[] dst,int offset,ref int bit,int v,int size){
    int i=offset+(bit>>3),shift=bit&7;
    dst[i]|=(byte)(v<<shift);if(shift+size>8)dst[i+1]|=(byte)(v>>(8-shift));bit+=size;
 }
 static void Block(int[] pix,int start,int stride,byte[] dst,int offset,int[] rgb,int[] index){
    int near=0,far=0;
    for(int i=0;i<16;i++){
       int c=pix[start+(i>>2)*stride+i%4];rgb[i*3]=(c>>16)&255;rgb[i*3+1]=(c>>8)&255;rgb[i*3+2]=c&255;
    }
    for(int it=0;it<2;it++){
       int best=-1;near=far;
       for(int i=0;i<48;i+=3){
         int x=rgb[i]-rgb[near],y=rgb[i+1]-rgb[near+1],z=rgb[i+2]-rgb[near+2];
         int dist=x*x+2*y*y+z*z;if(dist>best){far=i;best=dist;}
       }
    }
    int dr=rgb[far]-rgb[near],dg=rgb[far+1]-rgb[near+1],db=rgb[far+2]-rgb[near+2];
    int scale=Math.Max(1,dr*dr+2*dg*dg+db*db);
    for(int i=0;i<16;i++){
       int dot=(rgb[3*i]-rgb[near])*dr+2*(rgb[3*i+1]-rgb[near+1])*dg+(rgb[3*i+2]-rgb[near+2])*db;
       index[i]=Math.Max(0,Math.Min(15,(15*dot+scale/2)/scale));
    }
    if(index[0]>7){int x=far;far=near;near=x;for(int i=0;i<16;i++)index[i]=15-index[i];}
    Array.Clear(dst,offset,16);int bit=0;Put(dst,offset,ref bit,64,7);
    for(int c=0;c<3;c++){Put(dst,offset,ref bit,rgb[near+c]>>1,7);Put(dst,offset,ref bit,rgb[far+c]>>1,7);}
    Put(dst,offset,ref bit,255,8);Put(dst,offset,ref bit,255,8);
    for(int i=0;i<16;i++)Put(dst,offset,ref bit,index[i],i==0?3:4);
 }
 static void Paint(byte[] data,Image art,Rectangle r){
   int[] pix=new int[r.Width*r.Height],rgb=new int[48],ix=new int[16];
   using(var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb)){
      using(var g=Graphics.FromImage(b)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(art,new Rectangle(0,0,r.Width,r.Height));}
      var m=b.LockBits(new Rectangle(0,0,r.Width,r.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
      try{Marshal.Copy(m.Scan0,pix,0,pix.Length);}finally{b.UnlockBits(m);}
   }
   for(int y=0;y<r.Height;y+=4)for(int x=0;x<r.Width;x+=4)Block(pix,y*r.Width+x,r.Width,data,Address((x+r.X)/4,(y+r.Y)/4),rgb,ix);
 }
 public static void Build(string source,string output,string art,string logo){
    Directory.CreateDirectory(output);
    using(var file=new BinaryReader(File.Open(source,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)))
    using(var bg=Image.FromFile(art))
    using(var word=File.Exists(logo)?Image.FromFile(logo):null)
    using(var hero=Cover.Render(bg,word,true,false,""))
    using(var tile=Cover.Render(bg,word,false,false,"")){
       foreach(ulong key in IDs){
          byte[] desc;byte[] data=Original(file,key,out desc);
          if(key==IDs[0])Paint(data,hero,new Rectangle(0,0,2048,1584));
          Paint(data,tile,new Rectangle(36,1596,640,396));
          Array.Copy(BitConverter.GetBytes(U(desc,8)&~0x1fffff),0,desc,8,4);
          using(var w=new BinaryWriter(File.Open(Path.Combine(output,FileFor(key)),FileMode.CreateNew,FileAccess.Write))){
            w.Write(Encoding.ASCII.GetBytes("DGTX"));w.Write(2);w.Write(1);w.Write(65536);w.Write(key);w.Write(desc);
            w.Write(Bytes);w.Write(1);w.Write(Bytes);w.BaseStream.Position=176;
            w.Write((ushort)Pool.Length);w.Write(Encoding.ASCII.GetBytes(Pool));w.BaseStream.Position=512;w.Write(data);
          }
       }
    }
 }
}
