using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

namespace DK2TextureConverter {
    internal sealed class Dds {
        public const uint AstcFormat = 162; // historical DDS ASTC extension, not a modern official DXGI format
        public byte[] Header;
        public int Width, Height, Mips, HeaderSize;
        public uint Format;
        public static uint U(byte[] a, int o) { return BitConverter.ToUInt32(a, o); }
        public static void Put(byte[] a, int o, uint v) { Buffer.BlockCopy(BitConverter.GetBytes(v), 0, a, o, 4); }
        public static int Dim(uint v) { if (v == 0 || v > 32768) throw new InvalidDataException("Unsupported texture dimension: " + v); return (int)v; }
        public static int FullMips(int w,int h) { int n=1; while(w>1 || h>1){w=Math.Max(1,w/2);h=Math.Max(1,h/2);n++;} return n; }
        public static int LevelSize(int w, int h) { return checked(((w+7)/8)*((h+7)/8)*16); }
        public static long PayloadSize(int w,int h,int m) { long n=0; for(int i=0;i<m;i++){n+=LevelSize(w,h);w=Math.Max(1,w/2);h=Math.Max(1,h/2);} return n; }
        public static Dds Read(string path) {
            using(var f=File.OpenRead(path)) using(var r=new BinaryReader(f)) {
                byte[] a=r.ReadBytes(128);
                if(a.Length!=128 || U(a,0)!=0x20534444 || U(a,4)!=124 || U(a,76)!=32) throw new InvalidDataException("Invalid DDS header.");
                var d=new Dds(); d.Header=a;d.HeaderSize=128;d.Width=Dim(U(a,16));d.Height=Dim(U(a,12));
                uint m=U(a,28); if(m>(uint)FullMips(d.Width,d.Height)) throw new InvalidDataException("Invalid mip count."); d.Mips=Math.Max(1,(int)m);
                if((U(a,112)&0x0020FE00)!=0 || U(a,24)>1) throw new InvalidDataException("Cubemap and volume DDS are not supported.");
                if(U(a,84)==0x30315844) {
                    byte[] extra=r.ReadBytes(20);if(extra.Length!=20)throw new InvalidDataException("Truncated DX10 header.");
                    Array.Resize(ref a,148);Buffer.BlockCopy(extra,0,a,128,20);d.Header=a;d.HeaderSize=148;d.Format=U(a,128);
                    if(U(a,132)!=3 || U(a,140)!=1 || (U(a,136)&4)!=0) throw new InvalidDataException("Only single-layer 2D DDS textures are supported.");
                }
                return d;
            }
        }
        public bool IsAstc { get { return HeaderSize==148 && Format==AstcFormat; } }
        public bool IsOtherAstc { get { return HeaderSize==148 && Format>=133 && Format<=187 && (Format-133)%4<=2; } }
        public void ValidateAstc(string path) {
            if(!IsAstc)throw new InvalidDataException("Expected ASTC 8x8 UNORM DDS (format 162).");
            long expected=HeaderSize+PayloadSize(Width,Height,Mips);
            if(new FileInfo(path).Length!=expected)throw new InvalidDataException("DDS length does not match tightly packed ASTC mip levels. Expected "+expected+" bytes.");
        }
        public static byte[] MakeHeader(int w,int h,int m,byte[] template) {
            byte[] a=template==null?new byte[148]:(byte[])template.Clone();
            if(a.Length!=148)throw new InvalidDataException("Expected a 148-byte template header.");
            Put(a,0,0x20534444);Put(a,4,124);
            uint flags=template==null?0x00081007u:U(a,8);
            flags=(flags|0x1007u)&~(0x800000u|0x20000u); // no volume or stale mip flag
            // Preserve the reference's pitch/linear-size convention, if explicit.
            bool pitch=(flags&8)!=0 && (flags&0x80000)==0;
            if(template==null || (flags&0x80008)==0) flags|=0x80000;
            if(m>1)flags|=0x20000;
            Put(a,8,flags);Put(a,12,(uint)h);Put(a,16,(uint)w);
            uint size=(uint)(pitch?((w+7)/8)*16:LevelSize(w,h));
            // Preserve zero pitch/size if the original intentionally uses zero.
            if(template!=null && U(template,20)==0)size=0;
            Put(a,20,size);Put(a,24,0);Put(a,28,(uint)(m==1 && template!=null && U(template,28)==0?0:m));
            Put(a,76,32);Put(a,80,4);Put(a,84,0x30315844);
            uint caps=template==null?0x1000u:U(a,108);
            caps=(caps|0x1000u)&~(0x400000u|8u);if(m>1)caps|=0x400008;
            Put(a,108,caps);Put(a,112,0);Put(a,128,AstcFormat);Put(a,132,3);Put(a,136,0);Put(a,140,1);
            return a;
        }
    }
    internal static class Astc {
        static void Put24(byte[] a,int o,int v){a[o]=(byte)v;a[o+1]=(byte)(v>>8);a[o+2]=(byte)(v>>16);}
        static int Get24(byte[] a,int o){return a[o]|a[o+1]<<8|a[o+2]<<16;}
        public static byte[] Header(int w,int h){var a=new byte[16];Dds.Put(a,0,0x5CA1AB13);a[4]=8;a[5]=8;a[6]=1;Put24(a,7,w);Put24(a,10,h);Put24(a,13,1);return a;}
        public static void CopyExact(Stream input,Stream output,int count){byte[] b=new byte[65536];while(count>0){int n=input.Read(b,0,Math.Min(b.Length,count));if(n==0)throw new EndOfStreamException();output.Write(b,0,n);count-=n;}}
        public static void AppendPayload(string path,Stream dest,int w,int h){using(var f=File.OpenRead(path))using(var r=new BinaryReader(f)){byte[] a=r.ReadBytes(16);if(a.Length!=16||Dds.U(a,0)!=0x5CA1AB13||a[4]!=8||a[5]!=8||a[6]!=1||Get24(a,7)!=w||Get24(a,10)!=h||Get24(a,13)!=1||f.Length!=16L+Dds.LevelSize(w,h))throw new InvalidDataException("Unexpected ASTC output header or length.");CopyExact(f,dest,Dds.LevelSize(w,h));}}
        public static void ExtractBase(string path,Dds d,string target){d.ValidateAstc(path);using(var f=File.OpenRead(path))using(var o=File.Create(target)){f.Position=d.HeaderSize;byte[] a=Header(d.Width,d.Height);o.Write(a,0,a.Length);CopyExact(f,o,Dds.LevelSize(d.Width,d.Height));}}
    }
    internal sealed class Options {
        public string Encoder, Texconv, Output, Quality;
        public int Threads, MipMode; // 0 preserve count, 1 base, 2 full chain
        public bool Decode, Overwrite;
        public byte[] Template;
    }
    internal static class Converter {
        public static string Quote(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
        public static void Run(string exe,string args,string dir,CancellationToken token){
            token.ThrowIfCancellationRequested(); if(!File.Exists(exe))throw new FileNotFoundException("Required tool not found: "+exe);
            var info=new ProcessStartInfo(exe,args){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            var output=new StringBuilder();using(var p=new Process()){p.StartInfo=info;DataReceivedEventHandler handler=(s,e)=>{if(e.Data!=null)lock(output){if(output.Length<16000)output.AppendLine(e.Data);}};p.OutputDataReceived+=handler;p.ErrorDataReceived+=handler;
                if(!p.Start())throw new IOException("Could not start tool.");p.BeginOutputReadLine();p.BeginErrorReadLine();
                while(!p.WaitForExit(100)){if(token.IsCancellationRequested){try{p.Kill();}catch{}p.WaitForExit();token.ThrowIfCancellationRequested();}}
                p.WaitForExit();token.ThrowIfCancellationRequested();if(p.ExitCode!=0)throw new IOException(Path.GetFileName(exe)+" failed (exit "+p.ExitCode+").\r\n"+output.ToString());
            }
        }
        static string ThreadArg(Options o){return o.Threads>0?" -j "+o.Threads:"";}
        static void DecodeAstc(string input,Dds d,string png,string tmp,Options o,CancellationToken t){string a=Path.Combine(tmp,"input.astc");Astc.ExtractBase(input,d,a);Run(o.Encoder,"-dl "+Quote(a)+" "+Quote(png)+ThreadArg(o),tmp,t);if(!File.Exists(png))throw new IOException("Encoder did not produce a PNG.");}
        static void DecodePc(string input,string png,string tmp,Options o,CancellationToken t){if(String.IsNullOrWhiteSpace(o.Texconv)||!File.Exists(o.Texconv))throw new IOException("PC DDS conversion requires Microsoft texconv.exe. Select it in Tool paths.");string source=Path.Combine(tmp,"source.dds");File.Copy(input,source);Run(o.Texconv,"-ft png -m 1 -y -o "+Quote(tmp)+" "+Quote(source),tmp,t);string p=Path.Combine(tmp,"source.png");if(!File.Exists(p))throw new IOException("texconv did not produce a PNG.");File.Move(p,png);}
        static void Resize(string source,string dest,int w,int h){using(var img=Image.FromFile(source))using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){using(var g=Graphics.FromImage(b)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;using(var attrs=new ImageAttributes()){attrs.SetWrapMode(WrapMode.TileFlipXY);g.DrawImage(img,new Rectangle(0,0,w,h),0,0,img.Width,img.Height,GraphicsUnit.Pixel,attrs);}}b.Save(dest,ImageFormat.Png);}}
        static void Encode(string input,string target,string tmp,Options o,CancellationToken t,Action<string> status){
            string ext=Path.GetExtension(input).ToLowerInvariant();Dds d=null;string png=Path.Combine(tmp,"base.png");int w,h;
            if(ext==".dds") { d=Dds.Read(input); if(d.IsAstc)DecodeAstc(input,d,png,tmp,o,t);else if(d.IsOtherAstc)throw new InvalidDataException("Other ASTC DDS formats are not supported.");else DecodePc(input,png,tmp,o,t); }
            else if(ext==".tga") { // astcenc can read TGA; convert to a temporary PNG only if mip levels need resizing.
                string source=Path.Combine(tmp,"source.tga");File.Copy(input,source);string a=Path.Combine(tmp,"base.astc");
                Run(o.Encoder,"-cl "+Quote(source)+" "+Quote(a)+" 8x8 -"+o.Quality+ThreadArg(o),tmp,t);
                using(var f=File.OpenRead(a))using(var r=new BinaryReader(f)){byte[] head=r.ReadBytes(16);if(head.Length!=16)throw new InvalidDataException("Invalid ASTC output.");w=Dds.Dim((uint)(head[7]|head[8]<<8|head[9]<<16));h=Dds.Dim((uint)(head[10]|head[11]<<8|head[12]<<16));}
                int count=o.MipMode==2?Dds.FullMips(w,h):1;
                if(count>1){ // use texconv for lossless source-to-PNG before generating mips; base stays original TGA encode.
                    if(String.IsNullOrWhiteSpace(o.Texconv)||!File.Exists(o.Texconv))throw new IOException("TGA full mip chain requires texconv.exe (to avoid recompressing the decoded base).");
                    Run(o.Texconv,"-ft png -m 1 -y -o "+Quote(tmp)+" "+Quote(source),tmp,t);File.Move(Path.Combine(tmp,"source.png"),png);
                }
                WriteLevels(target,tmp,o,t,status,png,w,h,count,a);return;
            } else { // PNG, BMP, JPG: preserve original PNG bytes; normalize other raster formats.
                if(ext==".png")File.Copy(input,png);else using(var im=Image.FromFile(input))im.Save(png,ImageFormat.Png);
            }
            using(var img=Image.FromFile(png)){w=Dds.Dim((uint)img.Width);h=Dds.Dim((uint)img.Height);}
            if(d!=null && (d.Width!=w||d.Height!=h))throw new InvalidDataException("Decoded DDS dimensions changed unexpectedly.");
            int m=o.MipMode==2?Dds.FullMips(w,h):o.MipMode==0&&d!=null?d.Mips:1;
            WriteLevels(target,tmp,o,t,status,png,w,h,m,null);
        }
        static void WriteLevels(string target,string tmp,Options o,CancellationToken t,Action<string> status,string png,int w,int h,int m,string baseAstc){
            using(var f=File.Create(target)){byte[] head=Dds.MakeHeader(w,h,m,o.Template);f.Write(head,0,head.Length);int x=w,y=h;string previous=png;
                for(int i=0;i<m;i++){t.ThrowIfCancellationRequested();status("Encoding mip "+(i+1)+" / "+m);string astc=Path.Combine(tmp,"mip"+i+".astc");string image=png;
                    if(i>0){image=Path.Combine(tmp,"mip"+i+".png");Resize(previous,image,x,y);previous=image;}
                    if(i==0 && baseAstc!=null)astc=baseAstc;else Run(o.Encoder,"-cl "+Quote(image)+" "+Quote(astc)+" 8x8 -"+o.Quality+ThreadArg(o),tmp,t);
                    Astc.AppendPayload(astc,f,x,y);x=Math.Max(1,x/2);y=Math.Max(1,y/2);
                }
            }
            Dds.Read(target).ValidateAstc(target);
        }
        public static void ConvertFile(string input,string output,Options o,CancellationToken t,Action<string> status){
            if(String.Equals(Path.GetFullPath(input),Path.GetFullPath(output),StringComparison.OrdinalIgnoreCase))throw new IOException("Refusing to overwrite the input file. Choose another output folder.");
            if(File.Exists(output)&&!o.Overwrite)throw new IOException("Output exists (overwrite disabled).");
            string tmp=Path.Combine(Path.GetTempPath(),"DK2Texture_"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);
            string partial=null;
            try{string result=Path.Combine(tmp,o.Decode?"result.png":"result.dds");status(o.Decode?"Decoding":"Preparing");
                if(o.Decode){if(!String.Equals(Path.GetExtension(input),".dds",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Decode mode accepts ASTC 8x8 UNORM DDS only.");var d=Dds.Read(input);DecodeAstc(input,d,result,tmp,o,t);}else Encode(input,result,tmp,o,t,status);
                t.ThrowIfCancellationRequested();Directory.CreateDirectory(Path.GetDirectoryName(output));partial=output+"."+Guid.NewGuid().ToString("N")+".tmp";File.Copy(result,partial);t.ThrowIfCancellationRequested();
                if(File.Exists(output)){if(!o.Overwrite)throw new IOException("Output already exists.");File.Replace(partial,output,null);}else File.Move(partial,output);
            }finally{if(partial!=null)try{File.Delete(partial);}catch{}try{Directory.Delete(tmp,true);}catch{}}
        }
    }
}
