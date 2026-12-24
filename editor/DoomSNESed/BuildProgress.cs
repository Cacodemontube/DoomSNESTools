using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Windows.Forms;
namespace DoomSNESed {
 // Conversion disables editing controls. Standard disabled labels lose their
 // themed foreground; status messages must stay readable while work runs.
 public sealed class ProgressStatusLabel:Label {
  public ProgressStatusLabel(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
  protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Theme.Panel);var box=ClientRectangle;box.X+=Padding.Left;box.Y+=Padding.Top;box.Width-=Padding.Horizontal;box.Height-=Padding.Vertical;TextRenderer.DrawText(e.Graphics,Text,Font,box,Theme.Text,Theme.Panel,TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);}
 }
 public sealed class BuildStep {
  public readonly int Percent;public readonly string Stage,Detail;
  public BuildStep(int percent,string stage,string detail){Percent=Math.Max(0,Math.Min(100,percent));Stage=stage??"Processing";Detail=detail??"";}
 }
 // Bound to the synchronous worker thread for one build; never shared between jobs.
 public static class BuildProgress {
  [ThreadStatic]static Action<BuildStep> callback;
  public static IDisposable Listen(Action<BuildStep> action){var prior=callback;callback=action;return new Scope(()=>callback=prior);}
  sealed class Scope:IDisposable{Action restore;public Scope(Action value){restore=value;}public void Dispose(){if(restore!=null){restore();restore=null;}}}
  public static void Step(int percent,string stage,string detail=""){var action=callback;if(action!=null)action(new BuildStep(percent,stage,detail));}
 }
 public sealed class ThemedProgressBar:Control {
  readonly Timer timer=new Timer{Interval=45};int value,phase;bool marquee;
  public int Value{get{return value;}set{this.value=Math.Max(0,Math.Min(100,value));Invalidate();}}
  public bool Marquee{get{return marquee;}set{marquee=value;timer.Enabled=value&&Visible;Invalidate();}}
  public ThemedProgressBar(){Height=22;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);AccessibleRole=AccessibleRole.ProgressBar;timer.Tick+=delegate{phase=(phase+3)%140;Invalidate();};VisibleChanged+=delegate{timer.Enabled=marquee&&Visible;};}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;if(MacAppearance.Enabled){MacAppearance.Progress(g,new Rectangle(0,0,Math.Max(1,Width-1),Math.Max(1,Height-1)),value,marquee,phase);AccessibleDescription=value+" percent";return;}int mode=ThemePreferences.Mode;bool retro=mode==3||mode==7||mode==8;Color face=mode==3?Color.FromArgb(192,192,192):mode==4?Color.FromArgb(255,255,255):mode==7?Color.FromArgb(0,85,170):mode==8?Color.FromArgb(170,170,170):Theme.Raised;g.Clear(face);var r=new Rectangle(0,0,Math.Max(1,Width-1),Math.Max(1,Height-1));
   if(mode==7){using(var black=new Pen(Color.Black))g.DrawRectangle(black,r);using(var white=new Pen(Color.White))g.DrawRectangle(white,Rectangle.Inflate(r,-1,-1));}
   else if(retro){using(var dark=new Pen(mode==8?Color.Black:Color.FromArgb(90,90,90)))using(var light=new Pen(Color.White)){g.DrawLine(dark,0,0,r.Right,0);g.DrawLine(dark,0,0,0,r.Bottom);g.DrawLine(light,0,r.Bottom,r.Right,r.Bottom);g.DrawLine(light,r.Right,0,r.Right,r.Bottom);}}
   else using(var p=new Pen(mode==4?Color.FromArgb(127,157,185):Theme.Border))g.DrawRectangle(p,r);
   var inside=Rectangle.Inflate(r,-3,-3);if(inside.Width<1||inside.Height<1)return;int width=marquee?Math.Max(8,inside.Width/4):inside.Width*value/100;int left=marquee?inside.Left+(phase-30)*inside.Width/110:inside.Left;var fill=new Rectangle(left,inside.Top,width,inside.Height);var saved=g.Save();g.SetClip(inside);
   Color color=mode==3?Color.Navy:mode==4?Color.FromArgb(55,180,35):mode==5||mode==6?Color.FromArgb(25,190,57):mode==7?Color.FromArgb(255,136,0):Theme.Accent;
   if(mode==3||mode==4){for(int x=fill.Left;x<fill.Right;x+=mode==3?11:9)using(var b=new SolidBrush(color))g.FillRectangle(b,x,fill.Top,Math.Min(mode==3?9:7,fill.Right-x),fill.Height);}
   else if(mode==5||mode==6){if(width>0)using(var b=new LinearGradientBrush(new Rectangle(fill.Left,fill.Top,Math.Max(1,fill.Width),fill.Height),Color.FromArgb(170,244,183),color,90f))g.FillRectangle(b,fill);using(var p=new Pen(Color.FromArgb(190,255,255,255)))g.DrawLine(p,fill.Left,fill.Top,fill.Right,fill.Top);}
   else using(var b=new SolidBrush(color))g.FillRectangle(b,fill);g.Restore(saved);AccessibleDescription=value+" percent";
  }
  protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
 }
 public sealed partial class ConverterForm {
  readonly ThemedProgressBar buildProgressBar=new ThemedProgressBar{Dock=DockStyle.Bottom,Name="BuildProgressBar",Visible=false};
  readonly Label buildProgressLabel=new ProgressStatusLabel{Dock=DockStyle.Bottom,Height=46,Name="BuildProgressStatus",Visible=false,AutoEllipsis=true,Padding=new Padding(6)};
  readonly System.Text.StringBuilder buildStageLog=new System.Text.StringBuilder();int buildProgressGeneration,buildPercent;DateTime buildStarted;
  void AddBuildProgress(Control parent){parent.Controls.Add(buildProgressLabel);parent.Controls.Add(buildProgressBar);}
  IProgress<BuildStep> StartBuildProgress(){int generation=++buildProgressGeneration;buildPercent=0;buildStageLog.Length=0;buildStarted=DateTime.Now;buildProgressBar.Visible=buildProgressLabel.Visible=true;buildProgressBar.Value=0;buildProgressLabel.Text="Preparing build...";return new Progress<BuildStep>(step=>{if(IsDisposed||generation!=buildProgressGeneration)return;buildPercent=Math.Max(buildPercent,step.Percent);buildProgressBar.Value=buildPercent;buildProgressLabel.Text=buildPercent+"%  |  "+step.Stage+"\n"+step.Detail;string message="\r\n["+(DateTime.Now-buildStarted).TotalSeconds.ToString("0.0")+"s] "+step.Stage+(step.Detail.Length>0?": "+step.Detail:"");buildStageLog.Append(message);report.AppendText(message);});}
  void FinishBuildProgress(bool success){buildProgressGeneration++;buildProgressBar.Value=success?100:buildPercent;buildProgressLabel.Text=success?"100%  |  Completed":"Stopped  |  See the report for the error";}
 }
}
