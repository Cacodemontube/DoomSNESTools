using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace DoomSNESed {
 public sealed class NativeFaceAnimationEditor:UserControl {
  readonly ComboBox animation=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
  readonly DataGridView steps=new DataGridView{Dock=DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=false};
  readonly PictureBox preview=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(48,48,48)};
  readonly Timer timer=new Timer{Interval=16};readonly Label caption=new Label{Dock=DockStyle.Bottom,Height=48};
  EngineSettings settings;Rom rom;Bitmap[] faces;bool loading;int playStep;long lastTime;double remaining;public event EventHandler Changed;
  public NativeFaceAnimationEditor(){
   Dock=DockStyle.Fill;BackColor=Theme.Panel;ForeColor=Theme.Text;caption.BackColor=Theme.Panel;caption.ForeColor=Theme.Text;var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,Height=520,SplitterDistance=300};Controls.Add(split);split.Panel1.Controls.Add(steps);split.Panel1.Controls.Add(animation);split.Panel2.Controls.Add(preview);split.Panel2.Controls.Add(caption);
   steps.Columns.Add(new DataGridViewTextBoxColumn{Name="Step",ReadOnly=true,FillWeight=40});var images=new DataGridViewComboBoxColumn{Name="Face",FillWeight=150};for(int i=0;i<32;i++)images.Items.Add(i+" — "+NativeFaceAnimations.FaceName(i));steps.Columns.Add(images);steps.Columns.Add(new DataGridViewTextBoxColumn{Name="Ticks",FillWeight=60});
   var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=42,BackColor=Theme.Panel,ForeColor=Theme.Text};split.Panel1.Controls.Add(buttons);foreach(string label in new[]{"Move up","Move down","Replay"}){var button=Theme.Button(label);buttons.Controls.Add(button);button.Click+=delegate{try{if(label=="Replay"){Restart();return;}int row=steps.CurrentCell==null?0:steps.CurrentCell.RowIndex,next=row+(label=="Move up"?-1:1);if(next<0||next>=steps.Rows.Count)return;NativeFaceAnimations.Swap(settings,rom.Bytes,animation.SelectedIndex,row,next);LoadSteps();steps.CurrentCell=steps.Rows[next].Cells[1];Notify();}catch(Exception e){caption.Text=e.Message;}};}
   animation.Items.AddRange(NativeFaceAnimations.Names.Cast<object>().ToArray());animation.SelectedIndexChanged+=delegate{LoadSteps();};
   steps.CurrentCellDirtyStateChanged+=delegate{if(steps.IsCurrentCellDirty)steps.CommitEdit(DataGridViewDataErrorContexts.Commit);};
   steps.CellValueChanged+=delegate(object sender,DataGridViewCellEventArgs e){if(loading||rom==null||e.RowIndex<0||e.ColumnIndex<1)return;try{var value=steps.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;int number=e.ColumnIndex==1?Int32.Parse(Convert.ToString(value).Split(' ')[0]):Convert.ToInt32(value);NativeFaceAnimations.Set(settings,rom.Bytes,animation.SelectedIndex,e.RowIndex,e.ColumnIndex==2,number);Restart();Notify();}catch(Exception ex){LoadSteps();caption.Text=ex.Message;}};
   steps.DataError+=delegate(object sender,DataGridViewDataErrorEventArgs e){e.ThrowException=false;caption.Text="Choose a face image or enter a hold of 1..255 native ticks.";};
   timer.Tick+=delegate{if(rom==null||!Visible)return;long now=System.Diagnostics.Stopwatch.GetTimestamp();remaining-=(now-lastTime)*60.0/System.Diagnostics.Stopwatch.Frequency;lastTime=now;if(remaining<=0){playStep=(playStep+1)%NativeFaceAnimations.Count(animation.SelectedIndex);remaining=NativeFaceAnimations.Get(settings,rom.Bytes,animation.SelectedIndex,playStep,true);ShowFrame();}};
   VisibleChanged+=delegate{if(Visible&&rom!=null)Restart();else timer.Stop();};
  }
  public void Bind(EngineSettings changes,Rom source,GraphicReplacement staged){NativeFaceAnimations.Validate(source.Bytes);timer.Stop();preview.Image=null;if(faces!=null)foreach(var image in faces)image.Dispose();faces=new Bitmap[32];using(var atlas=HudAssets.Preview(source,9,staged))for(int face=0;face<32;face++)faces[face]=atlas.Clone(new Rectangle(face%8*24,face/8*32,24,32),System.Drawing.Imaging.PixelFormat.Format32bppArgb);settings=changes;rom=source;if(animation.SelectedIndex<0)animation.SelectedIndex=0;else LoadSteps();}
  void Notify(){if(Changed!=null)Changed(this,EventArgs.Empty);}
  void LoadSteps(){if(rom==null||animation.SelectedIndex<0)return;loading=true;try{steps.Rows.Clear();int list=animation.SelectedIndex;for(int i=0;i<NativeFaceAnimations.Count(list);i++){int face=NativeFaceAnimations.Get(settings,rom.Bytes,list,i,false);steps.Rows.Add(i+1,face+" — "+NativeFaceAnimations.FaceName(face),NativeFaceAnimations.Get(settings,rom.Bytes,list,i,true));}}finally{loading=false;}Restart();}
  void Restart(){if(rom==null||animation.SelectedIndex<0)return;playStep=0;remaining=NativeFaceAnimations.Get(settings,rom.Bytes,animation.SelectedIndex,0,true);lastTime=System.Diagnostics.Stopwatch.GetTimestamp();ShowFrame();if(Visible)timer.Start();}
  void ShowFrame(){int list=animation.SelectedIndex,face=NativeFaceAnimations.Get(settings,rom.Bytes,list,playStep,false);preview.Image=faces[face];caption.Text="Step "+(playStep+1)+" / "+NativeFaceAnimations.Count(list)+" · "+NativeFaceAnimations.FaceName(face)+"\r\nPreview repeats this list at 60 ticks/second. Enable gameplay triggers under Status face events.";}
  protected override void Dispose(bool disposing){if(disposing){timer.Dispose();preview.Image=null;if(faces!=null){foreach(var image in faces)image.Dispose();faces=null;}}base.Dispose(disposing);}
 }
}
