using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace DoomSNESed {
    public sealed class EnemyPreview:UserControl {
        sealed class Canvas:Control {
            public Bitmap Image;public int ReferenceWidth=1,ReferenceHeight=1;public int PixelScale{get{return Math.Max(1,Math.Min((Width-24)/ReferenceWidth,(Height-24)/ReferenceHeight));}}
            public Canvas(){DoubleBuffered=true;Dock=DockStyle.Fill;BackColor=Theme.Background;}
            protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(Image==null)return;int scale=PixelScale;int w=Image.Width*scale,h=Image.Height*scale;e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;e.Graphics.DrawImage(Image,new Rectangle((Width-w)/2,Height-h-12,w,h),0,0,Image.Width,Image.Height,GraphicsUnit.Pixel);}
        }
        readonly Canvas canvas=new Canvas();readonly ComboBox poses=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=100};readonly CheckBox loop=new CheckBox{Text="Loop",Checked=true,AutoSize=true};
        readonly Label info=new Label{Dock=DockStyle.Bottom,Height=100,Padding=new Padding(8),ForeColor=Theme.Mint};readonly Timer timer=new Timer{Interval=16};readonly Stopwatch clock=new Stopwatch();
        sealed class CachedFrame {public Bitmap Image;public GraphicReplacement Change;public byte[] Pixels;}
        readonly Dictionary<int,CachedFrame> images=new Dictionary<int,CachedFrame>();
        Rom rom;EnemyDefinition enemy;EngineSettings settings;List<GraphicReplacement> changes;List<EnemyAnimationFrame> frames;int last=-1,lastTicks=-1,lastFrame=-1,totalTicks,displayedFrame,manualTick=-1;
        public int CurrentSprite{get;private set;}
        Form previewOwner;bool ownerSuspended,resumeOwner;
        void BindOwner(){var owner=FindForm();if(previewOwner==owner)return;if(previewOwner!=null)previewOwner.Resize-=OwnerStateChanged;previewOwner=owner;if(previewOwner!=null)previewOwner.Resize+=OwnerStateChanged;}
        void OwnerStateChanged(object sender,EventArgs e){if(previewOwner.WindowState==FormWindowState.Minimized){if(!ownerSuspended)resumeOwner=Playing;ownerSuspended=true;Stop();}else if(ownerSuspended){ownerSuspended=false;if(resumeOwner)Resume();resumeOwner=false;}}
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);BindOwner();}
        protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);BindOwner();}
        public bool Playing{get{return timer.Enabled;}}
        public EnemyPreview(){Dock=DockStyle.Fill;BackColor=Theme.Panel;ForeColor=Theme.Text;var controls=new FlowLayoutPanel{Dock=DockStyle.Top,Height=95,Padding=new Padding(8)};poses.Items.AddRange(Enum.GetValues(typeof(EnemyPose)).Cast<object>().ToArray());poses.SelectedIndex=0;var play=Theme.Button("Play");var stop=Theme.Button("Stop");var previous=Theme.Button("Previous frame");var next=Theme.Button("Next frame");controls.Controls.Add(poses);controls.Controls.Add(loop);controls.Controls.Add(play);controls.Controls.Add(stop);controls.Controls.Add(previous);controls.Controls.Add(next);Controls.Add(canvas);Controls.Add(info);Controls.Add(controls);VisibleChanged+=delegate{if(!Visible)Stop();else Resume();};poses.SelectedIndexChanged+=delegate{Restart();};play.Click+=delegate{Restart();};stop.Click+=delegate{Stop();};previous.Click+=delegate{StepFrame(-1);};next.Click+=delegate{StepFrame(1);};timer.Tick+=delegate{try{UpdateFrame();}catch(Exception ex){Stop();info.Text=ex.Message;}};}
        public void LoadEnemy(Rom rom,EnemyDefinition enemy,List<GraphicReplacement> changes,EngineSettings settings=null){Stop();ClearImages();this.rom=rom;this.enemy=enemy;this.settings=settings??new EngineSettings();this.changes=changes??new List<GraphicReplacement>();var assets=Enum.GetValues(typeof(EnemyPose)).Cast<EnemyPose>().SelectMany(p=>EnemyAnimation.Read(rom.Bytes,enemy,p)).Select(f=>f.Sprite).Distinct().Select(id=>GraphicsAssets.Effective(GraphicsAssets.Describe(rom.Bytes,true,id),this.changes.LastOrDefault(g=>g.Screen==0&&g.Sprite&&g.Id==id))).ToArray();canvas.ReferenceWidth=assets.Max(i=>i.Width);canvas.ReferenceHeight=assets.Max(i=>i.Height);last=-1;Restart();}
        public void SetPose(EnemyPose pose){poses.SelectedItem=pose;Restart();}
        void Restart(){if(rom==null||enemy==null)return;try{frames=EnemyAnimationTiming.Read(settings,rom.Bytes,enemy,(EnemyPose)poses.SelectedItem);totalTicks=frames.Sum(f=>f.Ticks);clock.Restart();manualTick=-1;last=-1;if(Visible)Resume();UpdateFrame();}catch(Exception ex){Stop();info.Text=ex.Message;}}
        Bitmap FrameImage(int sprite,GraphicReplacement change,byte[] pixels){CachedFrame cached;if(images.TryGetValue(sprite,out cached)&&cached.Change==change&&(pixels==null?cached.Pixels==null:cached.Pixels!=null&&pixels.SequenceEqual(cached.Pixels)))return cached.Image;
            var asset=GraphicsAssets.Describe(rom.Bytes,true,sprite);var image=GraphicsAssets.Preview(rom,GraphicsAssets.Effective(asset,change),pixels??GraphicsAssets.Decode(rom.Bytes,asset));images[sprite]=new CachedFrame{Image=image,Change=change,Pixels=pixels==null?null:(byte[])pixels.Clone()};if(cached!=null)cached.Image.Dispose();return image;
        }
        void ClearImages(){canvas.Image=null;foreach(var image in images.Values)image.Image.Dispose();images.Clear();canvas.Invalidate();}
        void UpdateFrame(){if(frames==null||frames.Count==0)return;int tick=manualTick>=0?manualTick:(int)(clock.Elapsed.TotalSeconds*60);if(!loop.Checked&&tick>=totalTicks){tick=totalTicks-1;Stop();}else tick%=totalTicks;var selected=frames[frames.Count-1];foreach(var f in frames){if(tick<f.Ticks){selected=f;break;}tick-=f.Ticks;}displayedFrame=frames.IndexOf(selected);CurrentSprite=selected.Sprite;var change=changes.FirstOrDefault(g=>g.Sprite&&g.Screen==0&&g.Id==selected.Sprite);byte[] pixels=change==null?null:change.Pixels;
            var image=FrameImage(selected.Sprite,change,pixels);if(!Object.ReferenceEquals(canvas.Image,image)){canvas.Image=image;canvas.Invalidate();}
            if(last!=selected.Sprite||lastTicks!=selected.Ticks||lastFrame!=displayedFrame){info.Text="Frame "+(displayedFrame+1)+" / "+frames.Count+" | Frontal sprite "+selected.Sprite+" | "+selected.Ticks+" native ticks\nStaged native animation timing (USA 60 Hz). Staged sprite replacements are shown. Animation preview; AI and collision run in the game.";last=selected.Sprite;lastTicks=selected.Ticks;lastFrame=displayedFrame;}
        }
        public void StepFrame(int direction){if(frames==null||frames.Count==0)return;Stop();int index=displayedFrame+Math.Sign(direction);index=loop.Checked?(index+frames.Count)%frames.Count:Math.Max(0,Math.Min(frames.Count-1,index));manualTick=frames.Take(index).Sum(f=>f.Ticks);UpdateFrame();}
        public void Resume(){if(rom!=null&&frames!=null&&Visible){if(previewOwner!=null&&previewOwner.WindowState==FormWindowState.Minimized){ownerSuspended=resumeOwner=true;clock.Stop();return;}clock.Start();timer.Start();}}
        public void Stop(){timer.Stop();clock.Stop();}
        protected override void Dispose(bool disposing){if(disposing){if(previewOwner!=null){previewOwner.Resize-=OwnerStateChanged;previewOwner=null;}Stop();timer.Dispose();ClearImages();}base.Dispose(disposing);}
    }
}


namespace DoomSNESed {
 internal static class ItemArtwork {
  internal static int[] Types(object subject){
   var reward=subject as RewardPickup;if(reward!=null)return new[]{reward.Type};
   var power=subject as PowerupDefinition;if(power!=null){int index=Array.IndexOf(new[]{"berserk","radiation","invisibility","invulnerability","goggles"},power.Key);return index<0?new int[0]:new[]{new[]{44,46,45,43,48}[index]};}
   var pickup=subject as PickupDefinition;if(pickup==null)return new int[0];
   switch(pickup.Name){case "Bullets":return new[]{28,29};case "Shells":return new[]{30,31};case "Rockets":return new[]{32,33};case "Cells":return new[]{34,35};case "Backpack":return new[]{27};case "Stimpack and medikit":return new[]{36,37};case "Health bonus":return new[]{38};case "Soul sphere":return new[]{42};case "Armor bonus":return new[]{39};case "Green armor":return new[]{40};case "Blue armor":return new[]{41};default:return new int[0];}
  }
  internal static Bitmap Render(Rom source,int[] types,List<GraphicReplacement> changes){
   var result=new Bitmap(384,256);try{using(var g=Graphics.FromImage(result)){g.Clear(Theme.Background);g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;for(int n=0;n<types.Length;n++){int type=types[n],address=ActorObjectTables.DefinitionAddress(source.Bytes,type),id=source.Bytes[address+4];var asset=GraphicsAssets.Describe(source.Bytes,true,id);var change=changes.LastOrDefault(c=>c.Screen==0&&c.Sprite&&c.Id==id);using(var image=GraphicsAssets.Preview(source,GraphicsAssets.Effective(asset,change),change==null?GraphicsAssets.Decode(source.Bytes,asset):change.Pixels)){int cell=384/types.Length;float scale=Math.Min(4f,Math.Min((cell-24f)/image.Width,184f/image.Height));int width=(int)(image.Width*scale),height=(int)(image.Height*scale);g.DrawImage(image,new Rectangle(n*cell+(cell-width)/2,202-height,width,height),0,0,image.Width,image.Height,GraphicsUnit.Pixel);using(var brush=new SolidBrush(Theme.Text))using(var format=new StringFormat{Alignment=StringAlignment.Center})g.DrawString(source.ObjectName(type),SystemFonts.MessageBoxFont,brush,new RectangleF(n*cell,214,cell,40),format);}}}return result;}catch{result.Dispose();throw;}
  }
 }
}
