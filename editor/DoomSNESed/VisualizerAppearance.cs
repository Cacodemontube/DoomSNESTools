using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace DoomSNESed {
 // The DoomSNESRecomp launcher uses a small, filtered CPU plasma/tunnel image
 // (launcher_imgui.cpp, draw_crt_background). Keep this tools version independent
 // of the launcher, audio devices and game runtime.
 internal static class VisualizerAppearance {
  internal const int Mode=11;
  internal static bool Enabled{get{return ThemePreferences.Mode==Mode;}}
  internal const int Width=128,Height=80;
  static readonly Timer fallback=new Timer{Interval=45};
  static readonly List<WeakReference> targets=new List<WeakReference>();
  static readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
  static readonly byte[] fallbackPixels=new byte[Width*Height*4];
  const int WaveSize=16384;
  const double Tau=2*Math.PI;
  static readonly double[] waves=BuildWaves();
  static Bitmap frame;
  internal static int FramesRendered{get;private set;}

  // Older builds of the optional helper and systems without composition keep
  // an animated header and preview. No popup windows are used in either path.
  static VisualizerAppearance(){fallback.Tick+=delegate{
    targets.RemoveAll(w=>{var c=w.Target as Control;return c==null||c.IsDisposed;});
    if(!Enabled||targets.Count==0){fallback.Stop();return;}
    bool drew=false;
    foreach(var entry in targets){
     var control=entry.Target as Control;
     if(control==null||control.IsDisposed||!control.Visible)continue;
     var form=control.FindForm();
     if(form==null||form.WindowState==FormWindowState.Minimized||VisualizerComposition.Present(form))continue;
     if(!drew){
      Fill(fallbackPixels,clock.Elapsed.TotalSeconds,ThemePreferences.VisualizerColor);
      if(frame==null)frame=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
      CopyFrame(frame,fallbackPixels);
      FramesRendered++;drew=true;
     }
     control.Invalidate();
    }
  };}
  static IEnumerable<Control> Previews(Control parent){
   foreach(Control c in parent.Controls){
    if(c is EditorBanner||c is VisualizerThemePreview)yield return c;
    else if(c.HasChildren)foreach(var next in Previews(c))yield return next;
   }
  }
  internal static void EnableFallback(Form owner){
   foreach(var c in Previews(owner))
    if(!targets.Any(w=>ReferenceEquals(w.Target,c)))targets.Add(new WeakReference(c));
   if(Enabled&&targets.Count!=0)fallback.Start();
  }
  internal static void ThemeChanged(){
   if(frame!=null){frame.Dispose();frame=null;}
   if(Enabled&&targets.Count!=0)fallback.Start();else fallback.Stop();
  }
  internal static Bitmap Render(double seconds,Color color){
   var pixels=new byte[Width*Height*4];
   Fill(pixels,seconds,color);return BitmapFor(pixels);
  }
  internal static Bitmap BitmapFor(byte[] pixels){
   var image=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
   CopyFrame(image,pixels);
   return image;
  }
  static void CopyFrame(Bitmap image,byte[] pixels){
   var data=image.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
   try{Marshal.Copy(pixels,0,data.Scan0,pixels.Length);}finally{image.UnlockBits(data);}
  }
  // Six sine evaluations per texel dominated CPU time. Linear interpolation
  // bounds the error of each sine to less than 2e-8 without changing the flow.
  static double[] BuildWaves(){
   var table=new double[WaveSize+1];
   for(int i=0;i<WaveSize;i++)table[i]=Math.Sin(i*(Tau/WaveSize));
   return table;
  }
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
  static double Wave(double angle){
   double pos=angle*(WaveSize/Tau);
   int slot=(int)pos;
   if(pos<slot)--slot;
   int i=slot&(WaveSize-1);
   return waves[i]+(waves[i+1]-waves[i])*(pos-slot);
  }
  internal static void Fill(byte[] pixels,double seconds,Color color){
   const int width=Width,height=Height;
   double time=seconds*.42,cs=Math.Cos(time*.23),sn=Math.Sin(time*.23),driftX=.16*Math.Sin(time*.47),driftY=.12*Math.Cos(time*.39);
   // Reduce each phase once, keeping the table indices small even after weeks.
   double warp=time*.7%Tau,depth=time*2.2%Tau,twist=time*.41%Tau,shift=time*.63%Tau,highlight=time*1.25%Tau;
   for(int y=0;y<height;y++)for(int x=0;x<width;x++){
    double dx=((x+.5)/width*2-1)*1.32-driftX,dy=((y+.5)/height*2-1)-driftY;
    double radius=Math.Sqrt(dx*dx+dy*dy+.018),angle=Math.Atan2(dy,dx),spiral=angle+.68*Wave(radius*3.1-warp);
    double tunnel=.5+.5*Wave(radius*15-depth+2.3*Wave(spiral*3+twist));
    double flow=.5+.5*Wave((dx*cs-dy*sn)*5.2+2*Wave((dy*cs+dx*sn)*4+shift));
    double ridge=.5+.5*Wave(spiral*4-radius*7+highlight);ridge*=ridge;ridge*=ridge;
    double energy=.52*tunnel+.48*flow,vignette=1/(1+.32*(dx*dx+dy*dy)),light=(.04+.23*energy+.12*ridge)*vignette;
    int p=(y*width+x)*4;pixels[p]=(byte)(3+color.B*light);pixels[p+1]=(byte)(3+color.G*light);pixels[p+2]=(byte)(3+color.R*light);pixels[p+3]=255;
   }
  }
  internal static void Background(Graphics g,Control c){
   if(frame==null||VisualizerComposition.Present(c.FindForm())){g.Clear(Theme.Panel);return;}
   var saved=g.Save();g.InterpolationMode=InterpolationMode.Bilinear;g.PixelOffsetMode=PixelOffsetMode.Half;
   g.DrawImage(frame,c.ClientRectangle);g.Restore(saved);
  }
  internal static void Button(Graphics g,Rectangle bounds,bool down,bool hot,bool focused,bool enabled){
   if(bounds.Width<3||bounds.Height<3)return;var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var path=RetroDrawing.Rounded(bounds,7))using(var fill=new LinearGradientBrush(bounds,Color.FromArgb(down?205:hot?175:135,down?Theme.Selected:hot?Theme.Blend(Theme.Raised,Theme.Accent,.16f):Theme.Raised),Color.FromArgb(155,Theme.Panel),90f))using(var outline=new Pen(enabled&&(hot||focused)?Theme.Accent:Theme.Border,focused?2:1)){g.FillPath(fill,path);g.DrawPath(outline,path);}
   g.Restore(state);
  }
 }
 internal sealed class VisualizerThemePreview:Control {
  internal const string Caption="Animated plasma / tunnel";
  internal VisualizerThemePreview(){Name="VisualizerPreview";Height=64;Dock=DockStyle.Bottom;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
  protected override void OnPaint(PaintEventArgs e){if(VisualizerAppearance.Enabled)VisualizerAppearance.Background(e.Graphics,this);else e.Graphics.Clear(Theme.Background);TextRenderer.DrawText(e.Graphics,Caption,Font,ClientRectangle,Theme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
 }
}
