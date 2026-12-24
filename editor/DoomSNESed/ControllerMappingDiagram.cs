using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class ControllerMappingDiagram:Control {
  SnesBinding selected;string action="Select an action in the list";
  public ControllerMappingDiagram(){Dock=DockStyle.Fill;DoubleBuffered=true;ResizeRedraw=true;AccessibleName="SNES controller button diagram";}
  public void SelectBinding(GridItem item){selected=item!=null&&item.Value is SnesBinding?(SnesBinding)item.Value:SnesBinding.Disabled;action=item!=null&&item.PropertyDescriptor!=null?item.PropertyDescriptor.DisplayName:"Select an action in the list";Invalidate();}
  public void ShowLook(SnesBinding run,bool enabled){selected=run;action=enabled?"Hold Run: Up/Down look, Left/Right turn":"Enable Run-held look to use this button";Invalidate();}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.Clear(Theme.Panel);g.SmoothingMode=SmoothingMode.AntiAlias;float scale=Math.Min(ClientSize.Width/400f,ClientSize.Height/270f);if(scale<=0)return;g.TranslateTransform((ClientSize.Width-400*scale)/2,(ClientSize.Height-270*scale)/2);g.ScaleTransform(scale,scale);using(var shell=new SolidBrush(Color.FromArgb(188,188,196)))using(var edge=new Pen(Color.FromArgb(90,90,104),2))using(var font=new Font("Segoe UI",10,FontStyle.Bold))using(var small=new Font("Segoe UI",9))using(var text=new SolidBrush(Theme.Text))using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
   var body=new RectangleF(38,60,324,113);g.FillRectangle(shell,body);g.FillEllipse(shell,24,64,126,126);g.FillEllipse(shell,250,64,126,126);g.DrawArc(edge,24,64,126,126,70,220);g.DrawArc(edge,250,64,126,126,-110,220);g.DrawLine(edge,87,60,313,60);
   Action<SnesBinding,string,RectangleF,Color> button=(id,label,r,color)=>{bool active=selected==id;using(var fill=new SolidBrush(active?Color.FromArgb(255,214,92):color))using(var outline=new Pen(active?Color.FromArgb(140,90,0):Color.FromArgb(75,75,90),active?3:1))using(var ink=new SolidBrush(Color.FromArgb(20,20,28))){g.FillEllipse(fill,r);g.DrawEllipse(outline,r);g.DrawString(label,font,ink,r,center);}};
   Color grey=Color.FromArgb(225,225,230),purple=Color.FromArgb(169,158,198);
   button(SnesBinding.Up,"↑",new RectangleF(70,80,30,30),grey);button(SnesBinding.Down,"↓",new RectangleF(70,140,30,30),grey);button(SnesBinding.Left,"←",new RectangleF(40,110,30,30),grey);button(SnesBinding.Right,"→",new RectangleF(100,110,30,30),grey);
   button(SnesBinding.Y,"Y",new RectangleF(260,105,34,34),purple);button(SnesBinding.X,"X",new RectangleF(296,76,34,34),purple);button(SnesBinding.B,"B",new RectangleF(296,140,34,34),purple);button(SnesBinding.A,"A",new RectangleF(332,105,34,34),purple);
   button(SnesBinding.Select,"Select",new RectangleF(145,121,52,25),grey);button(SnesBinding.Start,"Start",new RectangleF(202,121,48,25),grey);button(SnesBinding.L,"L",new RectangleF(48,40,82,24),grey);button(SnesBinding.R,"R",new RectangleF(270,40,82,24),grey);
   g.DrawString(action,font,text,new RectangleF(15,205,370,28),center);g.DrawString(selected==SnesBinding.Disabled?"No physical button assigned":("Physical button: "+selected),small,text,new RectangleF(15,234,370,24),center);
  }}
 }
}
