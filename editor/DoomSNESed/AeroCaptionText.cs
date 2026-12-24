using System;using System.Drawing;using System.Drawing.Imaging;using System.Drawing.Text;using System.Runtime.InteropServices;
namespace DoomSNESed {
 // Modern Windows themes accept DTT_GLOWSIZE without rendering the old Aero
 // halo. Keep the original text metrics, with a cached soft white alpha halo.
 internal sealed class AeroCaptionText:IDisposable {
  Bitmap image;string text;int width,height;bool opaque;internal int Builds{get;private set;}
  internal void Draw(Graphics target,Rectangle bounds,string value,bool solid){if(image==null||text!=value||width!=bounds.Width||height!=bounds.Height||opaque!=solid){Dispose();text=value;width=bounds.Width;height=bounds.Height;opaque=solid;image=Render(value,width,height,solid);Builds++;}target.DrawImageUnscaled(image,bounds.X-10,bounds.Y-10);}
  static Bitmap Render(string value,int width,int height,bool solid){const int pad=10;int w=width+pad*2,h=height+pad*2;var result=new Bitmap(w,h,PixelFormat.Format32bppPArgb);try{using(var font=new Font("Segoe UI",9))using(var format=new StringFormat{FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter,LineAlignment=StringAlignment.Center})using(var glyph=new Bitmap(w,h,PixelFormat.Format32bppPArgb)){
    using(var g=Graphics.FromImage(glyph)){g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;g.DrawString(value,font,solid?Brushes.White:Brushes.Black,new RectangleF(pad,pad,width,height),format);}
    if(!solid){var rect=new Rectangle(0,0,w,h);var data=glyph.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);var bytes=new byte[w*h*4];try{for(int y=0;y<h;y++)Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),bytes,y*w*4,w*4);}finally{glyph.UnlockBits(data);}var mask=new float[w*h];var horizontal=new float[mask.Length];var blurred=new float[mask.Length];
     // A small spread gives the dark glyph a white backing; a separable
     // Gaussian supplies the gradual falloff instead of repeated text copies.
     for(int y=0;y<h;y++)for(int x=0;x<w;x++){int peak=0;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){int xx=x+dx,yy=y+dy;if(xx>=0&&xx<w&&yy>=0&&yy<h)peak=Math.Max(peak,bytes[(yy*w+xx)*4+3]);}mask[y*w+x]=peak;}
     const int radius=8;var kernel=new float[radius*2+1];float sum=0;for(int i=-radius;i<=radius;i++){float k=(float)Math.Exp(-i*i/(2*2.7*2.7));kernel[i+radius]=k;sum+=k;}for(int i=0;i<kernel.Length;i++)kernel[i]/=sum;
     for(int y=0;y<h;y++)for(int x=0;x<w;x++){float v=0;for(int i=-radius;i<=radius;i++)if(x+i>=0&&x+i<w)v+=mask[y*w+x+i]*kernel[i+radius];horizontal[y*w+x]=v;}
     for(int y=0;y<h;y++)for(int x=0;x<w;x++){float v=0;for(int i=-radius;i<=radius;i++)if(y+i>=0&&y+i<h)v+=horizontal[(y+i)*w+x]*kernel[i+radius];blurred[y*w+x]=v;}
     for(int i=0;i<mask.Length;i++){byte alpha=(byte)Math.Min(200,Math.Round(blurred[i]*1.4));bytes[i*4]=bytes[i*4+1]=bytes[i*4+2]=bytes[i*4+3]=alpha;}data=result.LockBits(rect,ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);try{for(int y=0;y<h;y++)Marshal.Copy(bytes,y*w*4,IntPtr.Add(data.Scan0,y*data.Stride),w*4);}finally{result.UnlockBits(data);}
    }
    using(var g=Graphics.FromImage(result))g.DrawImageUnscaled(glyph,0,0);
   }return result;}catch{result.Dispose();throw;}}
  public void Dispose(){if(image!=null){image.Dispose();image=null;}}
 }
}

