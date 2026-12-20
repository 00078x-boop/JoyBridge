using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

sealed class Cover {
 public static int Find(string[] list){
    return Array.FindIndex(list,x=>string.Equals(Path.GetFileNameWithoutExtension(x),"Shadow of the Colossus",StringComparison.OrdinalIgnoreCase));
 }
 public static string Art(string game){
    string basename=Path.Combine(Path.GetDirectoryName(game),"images",Path.GetFileNameWithoutExtension(game));
    return new[]{"-cover.png","-cover.jpg","-image.png","-marquee.png"}.Select(s=>basename+s).FirstOrDefault(File.Exists);
 }
 public static byte[] Signature(Bitmap source,Rectangle region){
    region.Inflate(-region.Width/9,-region.Height/9);
    using(var b=new Bitmap(12,10)){
       using(var g=Graphics.FromImage(b)){
          g.InterpolationMode=InterpolationMode.HighQualityBilinear;
          g.DrawImage(source,new Rectangle(0,0,12,10),region,GraphicsUnit.Pixel);
       }
       var bytes=new byte[360];int i=0;
       for(int y=0;y<10;y++)for(int x=0;x<12;x++){
          var c=b.GetPixel(x,y);bytes[i++]=c.R;bytes[i++]=c.G;bytes[i++]=c.B;
       }
       return bytes;
    }
 }
 public static Bitmap Capture(Rectangle r){
    if(r.Width<1||r.Height<1||!SystemInformation.VirtualScreen.Contains(r))return null;
    var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppRgb);
    try{using(var g=Graphics.FromImage(b))g.CopyFromScreen(r.Location,Point.Empty,r.Size);return b;}
    catch(System.ComponentModel.Win32Exception){b.Dispose();return null;}
 }
 

 public static Rectangle At(Rectangle r,int x,int y,int w,int h){
    return Rectangle.FromLTRB(r.X+(int)Math.Round(x*r.Width/880d),r.Y+(int)Math.Round(y*r.Height/550d),
     r.X+(int)Math.Round((x+w)*r.Width/880d),r.Y+(int)Math.Round((y+h)*r.Height/550d));
 }
 public static Rectangle Hero(Rectangle r){return At(r,113,87,650,281);}
 public static Rectangle Tile(Rectangle r){return At(r,127,368,206,73);}
 public static Rectangle Caption(Rectangle r){return At(r,648,516,218,23);}
 public static bool Near(Pose p){
    return p!=null&&Math.Abs(p.v[0]+2352.19)<4&&Math.Abs(p.v[1]+5527.52)<4&&Math.Abs(p.v[2]-7)<3;
 }
 static void Crop(Graphics g,Image image,Rectangle target,float focus){
    float scale=Math.Max((float)target.Width/image.Width,(float)target.Height/image.Height);
    float w=target.Width/scale,h=target.Height/scale;
    g.DrawImage(image,target,(image.Width-w)/2,(image.Height-h)*focus,w,h,GraphicsUnit.Pixel);
 }
 static void Label(Graphics g,string label,Rectangle box,float size,Color fg,bool bold){
   using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
   using(var b=new SolidBrush(fg))g.DrawString(label,f,b,box);
 }
 static void Art(Graphics g,Image logo,Rectangle box){
    if(logo==null)return;
    float scale=Math.Min((float)box.Width/logo.Width,(float)box.Height/logo.Height);
    float w=scale*logo.Width,h=scale*logo.Height;
    g.DrawImage(logo,box.X+(box.Width-w)/2,box.Y+(box.Height-h)/2,w,h);
 }
 public static Bitmap Render(Image art,Image logo,bool big,bool hover,string error){
    int w=big?1950:618,h=big?843:219;
    var b=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
    using(var g=Graphics.FromImage(b)){
      g.Clear(Color.FromArgb(21,43,43));g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
      g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
      var rect=new Rectangle(0,0,w,h);
      if(art!=null)Crop(g,art,rect,big?.23f:.34f);
      using(var shade=new LinearGradientBrush(rect,Color.FromArgb(big?232:170,4,11,15),Color.FromArgb(5,1,7,9),0f)){
        shade.Blend=new Blend{Positions=new float[]{0,.32f,.62f,1},Factors=new float[]{0,.18f,.95f,1}};g.FillRectangle(shade,rect);
      }
      using(var tint=new SolidBrush(Color.FromArgb(55,4,10,14)))g.FillRectangle(tint,rect);
      if(big){
         using(var fade=new LinearGradientBrush(rect,Color.FromArgb(235,3,7,13),Color.FromArgb(190,3,8,12),90f)){
            fade.InterpolationColors=new ColorBlend{Positions=new float[]{0,.20f,.68f,1},Colors=new[]{Color.FromArgb(212,3,7,13),Color.Transparent,Color.Transparent,Color.FromArgb(190,3,8,12)}};g.FillRectangle(fade,rect);
         }
         Color white=Color.FromArgb(218,222,221);
         using(var brush=new LinearGradientBrush(new Rectangle(107,1,124,80),Color.FromArgb(95,210,215,221),Color.Transparent,90f))g.FillRectangle(brush,107,1,124,80);
         string[] labels={"Games","Videos","Downloads","Friends"};int[] pos={121,256,393,582};
         for(int i=0;i<4;i++)Label(g,labels[i],new Rectangle(pos[i],39,184,47),26,i==0?white:Color.FromArgb(154,165,170),i==0);
         using(var f=new Font("Segoe MDL2 Assets",32,GraphicsUnit.Pixel))
         using(var br=new SolidBrush(Color.FromArgb(172,187,190))){
             g.DrawString("\uE80F",f,br,39,39);
             string[] icons={"\uE719","\uE721","\uEA8F","\uE7FC","\uE713","\uE899"};
             for(int i=0;i<6;i++)g.DrawString(icons[i],f,br,1432+86*i,39);
         }
         Art(g,logo,new Rectangle(42,150,737,345));
         if(logo==null){
            using(var f=new Font("Georgia",88,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var br=new SolidBrush(Color.FromArgb(230,225,199)))
                g.DrawString("SHADOW\n   of the\nCOLOSSUS",f,br,new RectangleF(45,133,710,385));
         }
         Label(g,"Shadow of the Colossus",new Rectangle(45,566,800,48),27,white,true);
         Label(g,"Atravesse uma terra proibida e enfrente dezesseis colossos para trazer uma jovem de volta à vida.",new Rectangle(45,619,646,102),22,Color.FromArgb(185,196,197),false);
         Label(g,error.Length>0?error:"1 jogador",new Rectangle(45,723,840,74),24,error.Length>0?Color.Gold:white,false);
      }else{
         Art(g,logo,new Rectangle(12,9,425,200));
         if(logo==null)using(var f=new Font("Georgia",53,GraphicsUnit.Pixel))
            g.DrawString("SHADOW\nof the COLOSSUS",f,Brushes.Ivory,15,37);
         if(hover)using(var pen=new Pen(Color.FromArgb(224,225,230,226),4))g.DrawRectangle(pen,2,2,w-5,h-5);
      }
    }
    return b;
 }
}
