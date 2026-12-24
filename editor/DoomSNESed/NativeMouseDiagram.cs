using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class NativeMouseDiagram:Control {
  bool active;int lookFlags;int[] actions=MouseActionCode.Default;int selected=-1;public bool Active{get{return active;}set{active=value;Invalidate();}}
  public NativeMouseDiagram(){Dock=DockStyle.Fill;DoubleBuffered=true;ResizeRedraw=true;AccessibleName="SNES mouse in port 2: assigned buttons and gestures";}
  public void SetProfile(int[] profile,int selectedField){MouseActionCode.Validate(profile);actions=(int[])profile.Clone();selected=selectedField;AccessibleDescription="Left: "+NativeMouseActionConverter.Name(actions[0])+"; right: "+NativeMouseActionConverter.Name(actions[1])+"; both: "+NativeMouseActionConverter.Name(actions[2])+"; right with backward motion: "+NativeMouseActionConverter.Name(actions[3]);Invalidate();}
  public void SetLook(int flags){lookFlags=flags;Invalidate();}
  public int SelectedField{get{return selected;}}
  public void SelectProperty(GridItem item){string name=item==null||item.PropertyDescriptor==null?"":item.PropertyDescriptor.Name;selected=name=="LeftButton"?0:name=="RightButton"?1:name=="BothButtons"?2:name=="RightBackward"?3:-1;Invalidate();}
  static string Short(int value){return new[]{"-","Fire","Use","Run","Weapon","Pause","Map","Str L","Str R","Fwd","Back","Turn L","Turn R"}[value];}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.Clear(Theme.Panel);float scale=Math.Min(ClientSize.Width/340f,ClientSize.Height/160f);if(scale<=0)return;g.TranslateTransform((ClientSize.Width-340*scale)/2,(ClientSize.Height-160*scale)/2);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var text=new SolidBrush(Theme.Text))using(var muted=new SolidBrush(Theme.Muted))using(var fill=new SolidBrush(Theme.Raised))using(var edge=new Pen(active?Theme.Accent:Theme.Border,2))using(var heading=new Font(Font.FontFamily,11,FontStyle.Bold))using(var body=new Font(Font.FontFamily,9))using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
    g.DrawString((lookFlags&1)!=0?"Continuous mouse look":(lookFlags&2)!=0?"Mouse look while Run is held":"Controller + mouse",heading,text,new RectangleF(4,0,332,24),center);g.DrawString("Port 1: controller     Port 2: mouse",body,muted,new RectangleF(4,23,332,22),center);
    g.DrawBezier(edge,new PointF(77,51),new PointF(77,41),new PointF(125,43),new PointF(115,59));g.FillEllipse(fill,32,51,90,100);g.DrawEllipse(edge,32,51,90,100);g.DrawLine(edge,77,52,77,94);g.DrawLine(edge,35,94,119,94);
    using(var accent=new SolidBrush(Theme.Accent)){bool left=selected==0||selected==2,right=selected==1||selected==2||selected==3;g.DrawString("Left",body,left?accent:text,new RectangleF(34,58,42,18),center);g.DrawString(Short(actions[0]),body,left?accent:text,new RectangleF(34,75,42,18),center);g.DrawString("Right",body,right?accent:text,new RectangleF(78,58,42,18),center);g.DrawString(Short(actions[1]),body,right?accent:text,new RectangleF(78,75,42,18),center);}
    g.DrawString(active?"Enabled":"Disabled",body,active?text:muted,new RectangleF(38,109,78,25),center);
    if((lookFlags&3)!=0)g.DrawString((lookFlags&4)!=0?"Inverted Y":"Vertical look",body,muted,new RectangleF(28,132,100,18),center);
    string[] labels={"Left: ","Right: ","Both: ","Right+back: "};using(var accent=new SolidBrush(Theme.Accent))for(int i=0;i<labels.Length;i++)g.DrawString(labels[i]+NativeMouseActionConverter.Name(actions[i]),body,selected==i?accent:text,new RectangleF(129,51+i*25,207,24),center);
   }
  }
 }
}
