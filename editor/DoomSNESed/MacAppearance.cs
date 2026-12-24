using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Windows.Forms;
namespace DoomSNESed {
 // Original vector artwork, informed by Apple's Platinum and early Aqua HIGs.
 // Existing theme IDs are retained so saved appearance preferences still work.
 internal static class MacAppearance {
  internal static bool Enabled{get{return ThemePreferences.Mode==9||ThemePreferences.Mode==10;}}
  internal static bool Aqua{get{return ThemePreferences.Mode==10;}}
  static readonly Font PlatinumFont=new Font("Tahoma",8.25f),AquaFont=new Font("Lucida Sans Unicode",8.5f);
  internal static Font Font{get{return Aqua?AquaFont:PlatinumFont;}}
  internal static void Stripes(Graphics g,Rectangle r){using(var fill=new SolidBrush(Color.FromArgb(245,245,245)))g.FillRectangle(fill,r);using(var p=new Pen(Color.FromArgb(233,233,233)))for(int y=r.Top;y<r.Bottom;y+=3)g.DrawLine(p,r.Left,y,r.Right,y);}
  internal static void Button(Graphics g,Rectangle r,bool down,bool hot,bool focused,bool enabled){
   if(r.Width<2||r.Height<2)return;
   if(Aqua){var appearanceState=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;using(var path=RetroDrawing.Rounded(r,Math.Min(16,r.Height/2)))using(var fill=new LinearGradientBrush(r,down?Color.FromArgb(84,150,225):focused?Color.FromArgb(186,221,255):Color.White,down?Color.FromArgb(166,205,247):focused?Color.FromArgb(58,143,232):Color.FromArgb(206,211,217),90f))using(var outline=new Pen(enabled?focused?Color.FromArgb(31,96,171):Color.FromArgb(133,138,145):Color.FromArgb(180,180,180))){g.FillPath(fill,path);g.DrawPath(outline,path);var saved=g.Save();g.SetClip(path);using(var shine=new LinearGradientBrush(r,Color.FromArgb(160,Color.White),Color.FromArgb(0,Color.White),90f))g.FillRectangle(shine,r.Left+1,r.Top+1,r.Width-2,Math.Max(1,r.Height/2-1));g.Restore(saved);}g.Restore(appearanceState);}
   else{using(var fill=new SolidBrush(down?Color.FromArgb(181,181,181):Color.FromArgb(221,221,221)))g.FillRectangle(fill,r);using(var edge=new Pen(Color.Black))g.DrawRectangle(edge,r);RetroDrawing.Edge(g,Rectangle.Inflate(r,-1,-1),down?Color.FromArgb(100,100,100):Color.White,down?Color.White:Color.FromArgb(100,100,100));if(focused&&r.Width>8&&r.Height>8)using(var pen=new Pen(Color.Black))g.DrawRectangle(pen,Rectangle.Inflate(r,-3,-3));}
  }
  internal static void Frame(Graphics g,Rectangle r){using(var pen=new Pen(Color.FromArgb(104,104,104)))g.DrawRectangle(pen,0,0,r.Width-1,r.Height-1);if(!Aqua)RetroDrawing.Edge(g,Rectangle.Inflate(r,-1,-1),Color.White,Color.FromArgb(103,103,103));}
  internal static void Choice(Graphics g,Rectangle r,bool radio,bool selected,bool enabled){
   using(var fill=new LinearGradientBrush(r,selected&&enabled?Color.FromArgb(186,221,255):Color.White,selected&&enabled?Color.FromArgb(58,143,232):Color.FromArgb(217,220,224),90f))using(var border=new Pen(enabled?Color.FromArgb(109,120,139):Color.FromArgb(174,174,174))){if(radio){g.FillEllipse(fill,r);g.DrawEllipse(border,r);}else{g.FillRectangle(fill,r);g.DrawRectangle(border,r);}}
   if(selected){if(radio){using(var dot=new SolidBrush(enabled?Color.FromArgb(18,58,118):Color.Gray))g.FillEllipse(dot,Rectangle.Inflate(r,-4,-4));}else using(var p=new Pen(enabled?Color.White:Color.Gray,2))g.DrawLines(p,new[]{new System.Drawing.Point(r.Left+3,r.Top+6),new System.Drawing.Point(r.Left+5,r.Top+9),new System.Drawing.Point(r.Right-3,r.Top+3)});}
  }
  internal static void Caption(Graphics g,Rectangle r,string title,bool active){
   if(Aqua){Stripes(g,r);using(var line=new Pen(Color.FromArgb(166,166,166)))g.DrawLine(line,r.Left,r.Bottom-1,r.Right,r.Bottom-1);}
   else{using(var brush=new SolidBrush(Color.FromArgb(204,204,204)))g.FillRectangle(brush,r);using(var dark=new Pen(Color.FromArgb(145,145,145)))using(var light=new Pen(Color.White)){g.DrawLine(light,0,0,r.Right,0);if(active)for(int y=4;y<r.Height-3;y+=3){g.DrawLine(dark,24,y,r.Right-48,y);g.DrawLine(light,24,y+1,r.Right-48,y+1);}}}
   var text=new Rectangle(Aqua?78:26,1,Math.Max(1,r.Width-(Aqua?90:78)),r.Height-3);int measured=Math.Min(text.Width,TextRenderer.MeasureText(title,Font).Width+10);var label=new Rectangle(text.Left+(text.Width-measured)/2,text.Top,measured,text.Height);
   if(!Aqua)using(var fill=new SolidBrush(Color.FromArgb(204,204,204)))g.FillRectangle(fill,label);
   TextRenderer.DrawText(g,title,Font,label,active?Color.Black:Color.FromArgb(110,110,110),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  }
  internal static void CaptionButton(Graphics g,Rectangle r,CaptionButton kind,bool down,bool hot,bool active,bool enabled){
   if(!Aqua){Button(g,r,down,false,false,enabled);using(var p=new Pen(enabled&&active?Color.Black:Color.Gray)){var inner=Rectangle.Inflate(r,-4,-4);if(kind==System.Windows.Forms.CaptionButton.Close){if(hot)g.DrawRectangle(p,inner);}else if(kind==System.Windows.Forms.CaptionButton.Minimize){g.DrawRectangle(p,inner.X,inner.Y+2,inner.Width,Math.Max(2,inner.Height-4));}else{g.DrawRectangle(p,inner);g.DrawLine(p,inner.Left,inner.Top+2,inner.Right,inner.Top+2);}}return;}
   var circle=new Rectangle((r.Width-13)/2,(r.Height-13)/2,13,13);Color color=kind==System.Windows.Forms.CaptionButton.Close?Color.FromArgb(229,75,66):kind==System.Windows.Forms.CaptionButton.Minimize?Color.FromArgb(233,182,45):Color.FromArgb(77,186,67);if(!active||!enabled)color=Color.FromArgb(185,185,185);if(down)color=ControlPaint.Dark(color);
   var saved=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;using(var fill=new LinearGradientBrush(circle,ControlPaint.LightLight(color),color,90f))using(var line=new Pen(ControlPaint.Dark(color))){g.FillEllipse(fill,circle);g.DrawEllipse(line,circle);}using(var light=new SolidBrush(Color.FromArgb(170,Color.White)))g.FillEllipse(light,circle.Left+3,circle.Top+2,7,4);
   if(hot&&enabled)using(var ink=new Pen(Color.FromArgb(85,55,35))){int x=circle.Left+4,y=circle.Top+4;if(kind==System.Windows.Forms.CaptionButton.Close){g.DrawLine(ink,x,y,x+5,y+5);g.DrawLine(ink,x+5,y,x,y+5);}else{g.DrawLine(ink,x,y+3,x+5,y+3);if(kind!=System.Windows.Forms.CaptionButton.Minimize)g.DrawLine(ink,x+3,y,x+3,y+5);}}g.SmoothingMode=saved;
  }
  internal static void Progress(Graphics g,Rectangle r,int value,bool marquee,int phase){
   if(r.Width<7||r.Height<7)return;using(var fill=new SolidBrush(Color.FromArgb(236,236,236)))g.FillRectangle(fill,r);using(var p=new Pen(Color.FromArgb(106,106,106)))g.DrawRectangle(p,r);var inner=Rectangle.Inflate(r,-2,-2);var saved=g.Save();g.SetClip(inner);int width=marquee?Math.Max(12,inner.Width/4):inner.Width*value/100;int left=marquee?inner.Left+(phase-30)*inner.Width/110:inner.Left;
   if(width>0){var bar=new Rectangle(left,inner.Top,width,inner.Height);using(var fill=new LinearGradientBrush(bar,Aqua?Color.FromArgb(164,218,255):Color.FromArgb(115,134,205),Aqua?Color.FromArgb(42,123,230):Color.FromArgb(60,77,160),90f))g.FillRectangle(fill,bar);using(var highlight=new Pen(Color.FromArgb(160,Color.White))){g.DrawLine(highlight,bar.Left,bar.Top+2,bar.Right,bar.Top+2);if(Aqua)for(int x=bar.Left+phase%10;x<bar.Right;x+=10)g.DrawLine(highlight,x,bar.Top,x-6,bar.Bottom);}}
   g.Restore(saved);
  }
 }
}
