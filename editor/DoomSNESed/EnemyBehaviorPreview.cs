using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace DoomSNESed {
    public enum BehaviorPreviewStage {Automatic,Idle,Alert,Walking,Attack,Pain,Death,Melee}
    // Native frames and sound cues in a staged scene; not a combat emulator.
    public sealed class EnemyBehaviorPreview:UserControl {
        sealed class Scene:Control {
            internal EnemyBehaviorPreview Owner;
            internal Scene(){DoubleBuffered=true;Dock=DockStyle.Fill;}
            protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Owner.DrawScene(e.Graphics,ClientRectangle);}
        }
        readonly Scene scene=new Scene();
        readonly ComboBox stages=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=164,AccessibleName="Behavior preview stage"};
        readonly CheckBox sounds=new CheckBox{Text="Sound simulation",Checked=true,AutoSize=true};
        readonly Button pause=Theme.Button("Pause");
        readonly Label caption=new Label{Dock=DockStyle.Bottom,Height=66,Padding=new Padding(8),ForeColor=Theme.Muted,AutoEllipsis=true};
        readonly Timer timer=new Timer{Interval=33};readonly Stopwatch clock=new Stopwatch();
        readonly Dictionary<int,Bitmap> images=new Dictionary<int,Bitmap>();
        readonly Dictionary<EnemyPose,List<EnemyAnimationFrame>> frames=new Dictionary<EnemyPose,List<EnemyAnimationFrame>>();
        readonly Dictionary<EnemyPose,List<EnemyAnimationFrame>> playerFrames=new Dictionary<EnemyPose,List<EnemyAnimationFrame>>();
        Rom rom;EnemyDefinition enemy;EnemyProperties properties;List<GraphicReplacement> graphics;Form previewOwner;
        void BindOwner(){var owner=FindForm();if(previewOwner==owner)return;if(previewOwner!=null){previewOwner.Resize-=OwnerStateChanged;previewOwner.VisibleChanged-=OwnerStateChanged;}previewOwner=owner;if(previewOwner!=null){previewOwner.Resize+=OwnerStateChanged;previewOwner.VisibleChanged+=OwnerStateChanged;}}
        void OwnerStateChanged(object sender,EventArgs e){if(previewOwner==null||!previewOwner.Visible||previewOwner.WindowState==FormWindowState.Minimized)Suspend();else if(Visible&&!paused)Resume();}
        protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);BindOwner();}
        protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);BindOwner();}
        BehaviorPreviewStage current;int generation;bool paused,disposed;double stageStart;
        public Func<int,Task<byte[]>> RenderSound;public Func<int,Task<byte[]>> RenderEffect;
        readonly Dictionary<int,Task<byte[]>> stepWaves=new Dictionary<int,Task<byte[]>>();int lastStepTick;
        public Func<Task<byte[]>> RenderPlayerSound;
        readonly List<EnemyAnimationFrame> projectileFrames=new List<EnemyAnimationFrame>();
        bool configuring;BehaviorPreviewStage[] cycle=Cycle;double[] durations=Durations;
        public bool HasMelee{get{return properties!=null&&(properties.PrimaryAttack==EnemyAttack.Melee||properties.SecondaryAttack==EnemyAttack.Melee);}}
        EnemyAttack RangedAttack{get{return properties.PrimaryAttack!=EnemyAttack.Melee&&properties.PrimaryAttack!=EnemyAttack.NotAvailable?properties.PrimaryAttack:properties.SecondaryAttack!=EnemyAttack.NotAvailable?properties.SecondaryAttack:properties.PrimaryAttack;}}
        public int CurrentProjectileSprite{get;private set;}
        public double ProjectileProgress{get;private set;}
        public Action<byte[]> PlaySound;
        public Action StopSound;
        public BehaviorPreviewStage SelectedStage{get{return (BehaviorPreviewStage)stages.SelectedItem;}set{stages.SelectedItem=value;}}
        public BehaviorPreviewStage CurrentStage{get{return current;}}
        public bool Playing{get{return timer.Enabled;}}
        public bool SoundEnabled{get{return sounds.Checked;}set{sounds.Checked=value;}}
        public int CurrentEnemySprite{get;private set;}
        public int CurrentPlayerSprite{get;private set;}
        public EnemyBehaviorPreview(){Dock=DockStyle.Fill;MinimumSize=new Size(220,200);BackColor=Theme.Panel;scene.Owner=this;
            stages.Items.AddRange(Enum.GetValues(typeof(BehaviorPreviewStage)).Cast<object>().ToArray());stages.SelectedIndex=0;
            var options=new TableLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(6),ColumnCount=1,RowCount=2};options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));options.RowStyles.Add(new RowStyle(SizeType.AutoSize));options.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var choiceRow=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false,Margin=Padding.Empty};choiceRow.Controls.Add(new Label{Text="Watch stage",AutoSize=true,ForeColor=Theme.Text,Margin=new Padding(3,8,3,3)});choiceRow.Controls.Add(stages);
            var audioRow=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false,Margin=Padding.Empty};audioRow.Controls.Add(pause);sounds.Margin=new Padding(8,12,3,3);audioRow.Controls.Add(sounds);options.Controls.Add(choiceRow,0,0);options.Controls.Add(audioRow,0,1);
            Controls.Add(scene);Controls.Add(caption);Controls.Add(options);
            stages.SelectedIndexChanged+=delegate{if(!configuring)Restart();};sounds.CheckedChanged+=delegate{InvalidateSound();if(sounds.Checked&&Playing)Cue();};
            pause.Click+=delegate{paused=!paused;pause.Text=paused?"Resume":"Pause";if(paused)Suspend();else Resume();};
            timer.Tick+=delegate{var host=FindForm();if(!Visible||host==null||host.WindowState==FormWindowState.Minimized){Suspend();return;}TickScene();};
            VisibleChanged+=delegate{if(Visible&&!paused)Resume();else Suspend();};
        }
        public void LoadEnemy(Rom source,EnemyDefinition definition,List<GraphicReplacement> changes,EngineSettings settings,AddedSoundProject added=null){
            Suspend();ClearImages();stepWaves.Clear();rom=source;enemy=definition;graphics=changes??new List<GraphicReplacement>();properties=new EnemyProperties(settings,source.Bytes,definition,added);
            var previous=SelectedStage;configuring=true;stages.Items.Clear();stages.Items.AddRange(Enum.GetValues(typeof(BehaviorPreviewStage)).Cast<BehaviorPreviewStage>().Where(s=>s!=BehaviorPreviewStage.Melee||HasMelee).Cast<object>().ToArray());stages.SelectedItem=stages.Items.Contains(previous)?previous:BehaviorPreviewStage.Automatic;configuring=false;
            bool both=HasMelee&&RangedAttack!=EnemyAttack.Melee;cycle=both?new[]{BehaviorPreviewStage.Idle,BehaviorPreviewStage.Alert,BehaviorPreviewStage.Walking,BehaviorPreviewStage.Attack,BehaviorPreviewStage.Melee,BehaviorPreviewStage.Pain,BehaviorPreviewStage.Death}:Cycle;durations=both?new[]{1.6,1.2,3.2,2.2,2.2,1.3,2.5}:Durations;
            projectileFrames.Clear();int projectile=EnemyAttacks.Definition((int)RangedAttack);if(projectile!=0){ProjectileEngine.Verify(source.Bytes,(WeaponProjectile)projectile);int p=0x1f0000+Bin.U16(source.Bytes,0x1f0000+projectile+6);for(int guard=0;guard<32;guard++){Bin.Require(p>=0x1fd000&&p+2<0x1ff000,"Projectile preview script exceeds its bank.");int ticks=source.Bytes[p++];if(ticks==0x80)break;Bin.Require(ticks>0&&ticks<128,"Unsupported projectile preview command.");int sprite=source.Bytes[p++];projectileFrames.Add(new EnemyAnimationFrame{Sprite=sprite,Ticks=ticks});ImageFor(sprite);}Bin.Require(projectileFrames.Count>0,"Projectile preview has no frames.");}
            frames.Clear();playerFrames.Clear();foreach(EnemyPose pose in Enum.GetValues(typeof(EnemyPose))){frames[pose]=EnemyAnimationTiming.Read(settings,source.Bytes,definition,pose);playerFrames[pose]=EnemyAnimation.Read(source.Bytes,EnemyEngine.Enemies[0],pose).Select(f=>new EnemyAnimationFrame{Sprite=MarineActorTemplate.Frame(f.Sprite),Ticks=f.Ticks}).ToList();}
            // Cache all native-sized images once; every frame uses a stable pixel scale.
            foreach(int id in frames.Values.Concat(playerFrames.Values).SelectMany(f=>f).Select(f=>f.Sprite).Distinct())ImageFor(id);
            paused=false;pause.Text="Pause";Restart();
        }
        void ClearImages(){foreach(var image in images.Values)image.Dispose();images.Clear();}
        Bitmap ImageFor(int id){Bitmap image;if(images.TryGetValue(id,out image))return image;var asset=GraphicsAssets.Describe(rom.Bytes,true,id);var change=graphics.LastOrDefault(g=>g.Screen==0&&g.Sprite&&g.Id==id);image=GraphicsAssets.Preview(rom,GraphicsAssets.Effective(asset,change),change==null?GraphicsAssets.Decode(rom.Bytes,asset):change.Pixels);images.Add(id,image);return image;}
        void Restart(){Suspend();clock.Reset();stageStart=0;current=BehaviorPreviewStage.Automatic;if(rom!=null){TickScene();if(!paused&&Visible)Resume();}}
        public void Resume(){if(rom==null||paused||!Visible||disposed||previewOwner!=null&&previewOwner.WindowState==FormWindowState.Minimized)return;clock.Start();timer.Start();}
        public void Deactivate(){Suspend();}
        public void Stop(){paused=true;pause.Text="Resume";Suspend();}
        void Suspend(){timer.Stop();clock.Stop();InvalidateSound();}
        void InvalidateSound(){generation++;if(StopSound!=null)StopSound();}
        static readonly BehaviorPreviewStage[] Cycle={BehaviorPreviewStage.Idle,BehaviorPreviewStage.Alert,BehaviorPreviewStage.Walking,BehaviorPreviewStage.Attack,BehaviorPreviewStage.Pain,BehaviorPreviewStage.Death};
        static readonly double[] Durations={1.6,1.2,3.2,2.2,1.3,2.5};
        void TickScene(){if(rom==null)return;double elapsed=clock.Elapsed.TotalSeconds;var next=SelectedStage;double local=elapsed;
            if(next==BehaviorPreviewStage.Automatic){double total=durations.Sum();local=elapsed%total;int index=0;while(index<durations.Length-1&&local>=durations[index]){local-=durations[index];index++;}next=cycle[index];if((next==BehaviorPreviewStage.Attack||next==BehaviorPreviewStage.Melee)&&(properties.Behavior==EnemyBehaviorMode.Docile||properties.Behavior==EnemyBehaviorMode.Friendly&&properties.TargetSpecies==EnemyTargetSelection.None))next=BehaviorPreviewStage.Walking;}
            if(next!=current){InvalidateSound();current=next;stageStart=elapsed-local;lastStepTick=0;Cue();}
            if(current==BehaviorPreviewStage.Walking&&properties.SteppedMovement){int ticks=(int)Math.Min(int.MaxValue,Math.Max(0,(elapsed-stageStart)*60)),pauseTicks=properties.StepPause,period=pauseTicks+properties.StepBurst;Func<int,int> count=t=>t<=pauseTicks?0:1+(t-1-pauseTicks)/period;if(count(ticks)>count(lastStepTick))StepCue();lastStepTick=ticks;}
            var pose=Pose(current);var list=frames[pose];CurrentEnemySprite=FrameAt(list,elapsed-stageStart,current==BehaviorPreviewStage.Death);
            CurrentProjectileSprite=-1;ProjectileProgress=0;if(current==BehaviorPreviewStage.Attack&&projectileFrames.Count>0&&properties.Behavior!=EnemyBehaviorMode.Docile&&!(properties.Behavior==EnemyBehaviorMode.Friendly&&properties.TargetSpecies==EnemyTargetSelection.None)){double flight=Math.Max(0,elapsed-stageStart-.25);ProjectileProgress=Math.Min(1,flight/1.5);if(elapsed-stageStart>=.25&&ProjectileProgress<1)CurrentProjectileSprite=FrameAt(projectileFrames,flight,false);}
            // Player uses the native marine front-facing artwork, animated separately.
            bool passive=properties.Behavior==EnemyBehaviorMode.Docile||properties.Behavior==EnemyBehaviorMode.Friendly&&properties.TargetSpecies==EnemyTargetSelection.None;var playerPose=current==BehaviorPreviewStage.Pain?EnemyPose.Attack:(current==BehaviorPreviewStage.Attack||current==BehaviorPreviewStage.Melee)&&!passive?EnemyPose.Pain:EnemyPose.Walk;
            CurrentPlayerSprite=FrameAt(playerFrames[playerPose],elapsed,false);
            caption.Text=enemy.Name+" / "+current+" / "+properties.Behavior+"\nStaged sprites and native cues. Scene movement is illustrative; no collision or combat emulation. "+(properties.SteppedMovement?"Stepped pursuit with the selected movement-start cue.":"Native walking has no added footsteps.");scene.Invalidate();
        }
        async void StepCue(){int effect=(int)properties.StepSound;if(effect<0||!SoundEnabled||!Visible||paused||RenderEffect==null)return;int request=++generation;try{Task<byte[]> task;if(!stepWaves.TryGetValue(effect,out task)){task=RenderEffect(effect);stepWaves[effect]=task;}var wave=await task;if(!disposed&&request==generation&&Visible&&SoundEnabled&&!paused&&current==BehaviorPreviewStage.Walking&&PlaySound!=null)PlaySound(wave);}catch(Exception ex){stepWaves.Remove(effect);if(!disposed&&request==generation)caption.Text="Movement sound preview: "+ex.Message;}}
        static double MovingTime(double seconds,int pause,int moving){double ticks=Math.Max(0,seconds*60),cycles=Math.Floor(ticks/(pause+moving)),remainder=ticks-cycles*(pause+moving);return (cycles*moving+Math.Max(0,remainder-pause))/60;}
        static EnemyPose Pose(BehaviorPreviewStage stage){return stage==BehaviorPreviewStage.Walking?EnemyPose.Walk:stage==BehaviorPreviewStage.Attack||stage==BehaviorPreviewStage.Melee?EnemyPose.Attack:stage==BehaviorPreviewStage.Pain?EnemyPose.Pain:stage==BehaviorPreviewStage.Death?EnemyPose.Death:EnemyPose.Idle;}
        static int FrameAt(List<EnemyAnimationFrame> list,double seconds,bool hold){int total=Math.Max(1,list.Sum(f=>f.Ticks));int tick=hold?Math.Min(total-1,(int)(seconds*60)):(int)(seconds*60)%total;foreach(var f in list){if(tick<f.Ticks)return f.Sprite;tick-=f.Ticks;}return list.Last().Sprite;}
        async void Cue(){if(!SoundEnabled||!Visible||paused)return;int program=0;Func<Task<byte[]>> renderPlayer=current==BehaviorPreviewStage.Pain?RenderPlayerSound:null;
            if(current==BehaviorPreviewStage.Alert)program=(int)properties.WakeSound;
            else if(current==BehaviorPreviewStage.Pain)program=(int)properties.PainSound;
            else if(current==BehaviorPreviewStage.Death)program=(int)properties.DeathSound;
            else if((current==BehaviorPreviewStage.Attack||current==BehaviorPreviewStage.Melee)&&properties.Behavior!=EnemyBehaviorMode.Docile&&!(properties.Behavior==EnemyBehaviorMode.Friendly&&properties.TargetSpecies==EnemyTargetSelection.None)){var attack=current==BehaviorPreviewStage.Melee?EnemyAttack.Melee:RangedAttack;int projectile=EnemyAttacks.Definition((int)attack);program=projectile==0?(int)(attack==EnemyAttack.Melee?properties.CloseSound:properties.FarSound):Bin.U16(rom.Bytes,0x1f0000+projectile+15);}
            if(renderPlayer==null&&(!(EnemySounds.IsProgram(program)||program>=0xfe00&&program<0xfe78)||RenderSound==null))return;int request=++generation;var render=RenderSound;
            try{byte[] wave;if(renderPlayer!=null&&(EnemySounds.IsProgram(program)||program>=0xfe00&&program<0xfe78)&&render!=null){var cues=await Task.WhenAll(renderPlayer(),render(program));wave=MixSoundCues(cues[0],cues[1]);}else wave=renderPlayer!=null?await renderPlayer():await render(program);if(!disposed&&request==generation&&Visible&&SoundEnabled&&!paused&&PlaySound!=null)PlaySound(wave);}catch(Exception ex){if(!disposed&&request==generation)caption.Text="Sound simulation: "+ex.Message;}
        }
        static byte[] MixSoundCues(byte[] a,byte[] b){foreach(var wave in new[]{a,b})Bin.Require(wave!=null&&wave.Length>=44&&BitConverter.ToInt32(wave,24)==32000&&BitConverter.ToInt16(wave,22)==2&&BitConverter.ToInt16(wave,34)==16,"Native sound cue has an unsupported PCM format.");var samples=new short[(Math.Max(a.Length,b.Length)-44)/2];for(int i=0;i<samples.Length;i++){int p=44+i*2,left=p+1<a.Length?BitConverter.ToInt16(a,p):0,right=p+1<b.Length?BitConverter.ToInt16(b,p):0;samples[i]=(short)((left+right)*.5);}return NativeAudio.Wave(samples);}
        void DrawSprite(Graphics g,int id,PointF feet,float scale){var image=ImageFor(id);g.DrawImage(image,new RectangleF(feet.X-image.Width*scale/2,feet.Y-image.Height*scale,image.Width*scale,image.Height*scale),new RectangleF(0,0,image.Width,image.Height),GraphicsUnit.Pixel);}
        float HoverHeight{get{if(properties==null||!properties.Flying)return 0;if(current!=BehaviorPreviewStage.Death||!properties.FallWhenKilled)return 32;var death=frames[EnemyPose.Death];int beforeFall=death.Take(Math.Max(0,death.Count-1)).Sum(f=>f.Ticks);return (float)Math.Max(0,32-8*Math.Max(0,(clock.Elapsed.TotalSeconds-stageStart)*60-beforeFall));}}
        void DrawScene(Graphics g,Rectangle bounds){g.Clear(Theme.Background);if(rom==null||bounds.Width<20||bounds.Height<20)return;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
            int floor=bounds.Height*3/4;using(var pen=new Pen(Theme.Grid)){for(int y=floor;y<bounds.Height;y+=16)g.DrawLine(pen,0,y,bounds.Width,y);for(int gridX=0;gridX<bounds.Width;gridX+=24)g.DrawLine(pen,gridX,floor,gridX,bounds.Height);}
            float scale=Math.Min(1f,Math.Min(bounds.Width*.38f/images.Values.Max(i=>i.Width),bounds.Height*.55f/(images.Values.Max(i=>i.Height)+(properties.Flying?32:0))));double seconds=clock.Elapsed.TotalSeconds,walkSeconds=properties.SteppedMovement?MovingTime(seconds-stageStart,properties.StepPause,properties.StepBurst):seconds-stageStart;float approach=current==BehaviorPreviewStage.Walking?(float)Math.Min(1,Math.Max(0,walkSeconds/3.2*Math.Max(0,properties.Speed)/8.0)):current==BehaviorPreviewStage.Idle||current==BehaviorPreviewStage.Alert?0:1;
            bool friendly=properties.Behavior==EnemyBehaviorMode.Friendly;bool docile=properties.Behavior==EnemyBehaviorMode.Docile;
            float x=bounds.Width*(docile?.25f+(float)Math.Sin(current==BehaviorPreviewStage.Walking?walkSeconds*Math.Max(0,properties.Speed)/8:0)*.08f:.22f+approach*.23f);
            var actor=new PointF(x,floor+8-HoverHeight*scale);var player=new PointF(bounds.Width*.8f,floor+8);
            if(current==BehaviorPreviewStage.Melee&&!docile)actor.X=player.X-48*scale;
            if(!docile&&!(friendly&&properties.TargetSpecies==EnemyTargetSelection.None)&&current!=BehaviorPreviewStage.Death)using(var pen=new Pen(Theme.Accent)){pen.DashStyle=DashStyle.Dot;g.DrawLine(pen,actor, friendly?new PointF(bounds.Width*.65f,floor-30):player);}
            DrawSprite(g,CurrentPlayerSprite,player,scale);DrawSprite(g,CurrentEnemySprite,actor,scale);
            if(CurrentProjectileSprite>=0){var target=friendly?new PointF(bounds.Width*.65f,floor-30):player;DrawSprite(g,CurrentProjectileSprite,new PointF(actor.X+(target.X-actor.X)*(float)ProjectileProgress,floor-24*scale),scale);}
            using(var brush=new SolidBrush(Theme.Text)){g.DrawString("Player",Font,brush,player.X-20,player.Y+5);g.DrawString(enemy.Name,Font,brush,Math.Max(4,x-26),actor.Y+5);if(friendly)g.DrawString(properties.TargetSpecies==EnemyTargetSelection.None?"No enemy targets":"Enemy target: "+properties.TargetSpecies,Font,brush,8,8);}
        }
        protected override void Dispose(bool disposing){if(disposing){disposed=true;if(previewOwner!=null){previewOwner.Resize-=OwnerStateChanged;previewOwner.VisibleChanged-=OwnerStateChanged;previewOwner=null;}Suspend();timer.Dispose();ClearImages();}base.Dispose(disposing);}
    }
}
