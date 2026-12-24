using System;using System.Collections.Generic;using System.Drawing;using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class LineTextScene:UserControl {
  readonly NativeTextPreview preview=new NativeTextPreview{Dock=DockStyle.Fill,BackColor=Color.Black,IntegerScale=false};readonly Label status=new Label{BackColor=Theme.Panel,ForeColor=Theme.Text,Dock=DockStyle.Bottom,Height=36};
  Bitmap background,overlay;LineTextLayout layout;readonly Timer revealTimer=new Timer{Interval=33};readonly System.Diagnostics.Stopwatch revealClock=new System.Diagnostics.Stopwatch();int visibleCharacters=-1;bool closed;readonly Button replay=Theme.Button("Replay text reveal");
  MovementSceneContext scene;Rom source;IEnumerable<GraphicReplacement> graphics;public string Error{get;private set;}public event EventHandler Refreshed;
  public LineTextScene(){Dock=DockStyle.Fill;BackColor=Theme.Panel;ForeColor=Theme.Text;Controls.Add(preview);Controls.Add(status);replay.Dock=DockStyle.Bottom;replay.Height=30;replay.Name="ReplayLineTextReveal";Controls.Add(replay);replay.Click+=delegate{RestartReveal();};revealTimer.Tick+=delegate{if(CanAnimate)DrawReveal();else UpdateAnimation();};}
  public void LoadSubject(Rom rom,EngineSettings settings,IEnumerable<GraphicReplacement> changes){
   if(scene!=null){scene.Dispose();scene=null;}source=rom;graphics=changes;
   // Use the built-in room shared with the movement preview.
   scene=new MovementSceneContext(rom,settings,changes,1);
  }
  public void ShowText(string text,LineTextStyle style){
   revealTimer.Stop();revealClock.Stop();if(background!=null){background.Dispose();background=null;}if(overlay!=null){overlay.Dispose();overlay=null;}layout=null;
   try{Bin.Require(scene!=null,"Load a ROM to simulate linedef text.");layout=LineTextLayout.Create(text,style);background=scene.Render();overlay=LineTextPreview.Render(source,layout,graphics);Error=null;status.Text="Live text preview in the game font";RestartReveal();}
   catch(Exception ex){Error=ex.Message;status.Text=Error;replay.Enabled=false;SetImage(null);}
  }
  void RestartReveal(){if(layout==null||background==null||overlay==null)return;revealClock.Reset();visibleCharacters=-1;replay.Enabled=layout.Style==LineTextStyle.StoryOverlay&&layout.CharacterCount>0;DrawReveal();UpdateAnimation();}
  void DrawReveal(){if(closed||layout==null||background==null||overlay==null)return;int visible=LineTextReveal.VisibleCharacters(layout,(int)(revealClock.Elapsed.TotalSeconds*60));if(visible==visibleCharacters)return;visibleCharacters=visible;var image=new Bitmap(background);using(var g=Graphics.FromImage(image)){foreach(var glyph in layout.Glyphs)if(glyph.RevealIndex<=visible){var box=new Rectangle(glyph.X,glyph.Y,8,8);g.DrawImage(overlay,box,box,GraphicsUnit.Pixel);}}SetImage(image);if(visible>=layout.CharacterCount){revealTimer.Stop();revealClock.Stop();}}
  bool CanAnimate{get{var form=FindForm();return !closed&&Visible&&form!=null&&form.Visible&&!form.IsDisposed;}}
  void UpdateAnimation(){if(closed||revealTimer==null)return;bool run=CanAnimate&&layout!=null&&layout.Style==LineTextStyle.StoryOverlay&&visibleCharacters<layout.CharacterCount;revealTimer.Enabled=run;if(run)revealClock.Start();else revealClock.Stop();}
  protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);UpdateAnimation();}
  protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);UpdateAnimation();}
  void SetImage(Bitmap image){var old=preview.Image;preview.Image=image;if(old!=null)old.Dispose();if(Refreshed!=null)Refreshed(this,EventArgs.Empty);}
  public Bitmap CopyImage(){return preview.Image==null?null:new Bitmap(preview.Image);}
  protected override void Dispose(bool disposing){if(disposing){closed=true;revealClock.Stop();revealTimer.Dispose();if(background!=null)background.Dispose();if(overlay!=null)overlay.Dispose();if(scene!=null)scene.Dispose();if(preview.Image!=null){preview.Image.Dispose();preview.Image=null;}}base.Dispose(disposing);}
 }
}

