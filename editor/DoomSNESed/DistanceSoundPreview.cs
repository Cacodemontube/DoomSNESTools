using System;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DoomSNESed {
    internal sealed class DistanceSoundPreview : UserControl {
        readonly ComboBox events=new ComboBox{Name="DistanceEvent",AccessibleName="Sound event",DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill};
        readonly Button play=Theme.Button("Listen"),restore=Theme.Button("Reset event");
        readonly Label result=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
        readonly RangeDisplay ranges=new RangeDisplay();
        internal Action<byte[]> Play;
        internal Action Stop;
        internal Action<bool> RefreshGrid;
        internal int Pointer{get{return DistanceSound.Programs[Math.Max(0,events.SelectedIndex)];}}
        DistanceSoundProperties subject;
        AudioProject audio;
        int generation;

        internal DistanceSoundPreview(){
            Name="DistanceSoundPreview";Dock=DockStyle.Fill;Padding=new Padding(8);Visible=false;
            var panel=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=5,ColumnCount=1,Margin=Padding.Empty};
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,21));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,52));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
            panel.Controls.Add(new Label{Dock=DockStyle.Fill,Text="Sound event",TextAlign=ContentAlignment.MiddleLeft},0,0);
            events.Items.AddRange(DistanceSound.Programs.Select(p=>(object)Regex.Replace(((EnemySound)p).ToString(),"([a-z])([A-Z])","$1 $2")).ToArray());
            events.SelectedIndex=0;
            panel.Controls.Add(events,0,1);panel.Controls.Add(ranges,0,2);panel.Controls.Add(result,0,3);
            var buttons=new TableLayoutPanel{ColumnCount=2,RowCount=1,Dock=DockStyle.Fill,Margin=Padding.Empty};
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,43));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,57));
            play.Name="ListenAtDistance";restore.Name="ResetDistanceEvent";
            foreach(var button in new[]{play,restore}){button.Dock=DockStyle.Fill;button.AutoSize=false;button.Padding=Padding.Empty;buttons.Controls.Add(button);}
            panel.Controls.Add(buttons,0,4);Controls.Add(panel);
            events.SelectedIndexChanged+=delegate{
                if(subject==null)return;
                try{
                    DistanceSound.Validate(subject.Source.Bytes,Pointer,SoundChoiceCatalog.For(subject.Source.Bytes).Count);
                    subject.Pointer=Pointer;UpdateSelection();RefreshGrid(false);
                }catch(Exception ex){result.Text=ex.Message;}
            };
            restore.Click+=delegate{if(subject!=null){subject.Restore();UpdateSelection();RefreshGrid(true);}};
            play.Click+=delegate{Listen();};
            ranges.Changed=delegate(bool listen){UpdateSelection();if(listen&&play.Enabled)Listen();};
        }
        internal void Bind(DistanceSoundProperties current,AudioProject staged){
            subject=current;audio=staged;
            result.ForeColor=Theme.Text;
            UpdateSelection();
        }
        void UpdateSelection(){
            generation++;
            if(Stop!=null)Stop();
            if(subject==null)return;
            ranges.UpdateRules(subject);
            int volume=ranges.Volume,effect=ranges.Effect;
            play.Enabled=volume>0;
            result.Text=volume<0?"Outside the hearing range.":(volume==0?"Silent":"Volume "+volume+" / 255")+
                "  -  "+ranges.BandName+"\r\n"+subject.Label(effect);
        }
        internal static byte[] Render(Rom rom,AudioProject staged,int effect,int volume){
            var wave=WeaponSounds.Preview(rom,effect,staged,1.25);
            // Preview the engine's volume byte on the rendered native sample.
            // These are private, uncompressed stereo PCM buffers.
            Bin.Require(wave.Length>=44&&Bin.U16(wave,34)==16,"The sample preview is not 16-bit audio.");
            for(int i=44;i+1<wave.Length;i+=2)Bin.W16(wave,i,(short)Bin.U16(wave,i)*volume/255);
            return wave;
        }
        async void Listen(){
            if(subject==null||!play.Enabled)return;
            int request=++generation;
            try{
                if(Stop!=null)Stop();
                play.Enabled=false;
                int effect=ranges.Effect,volume=ranges.Volume;
                var rom=subject.Source;
                var snapshot=new AudioProject{Added=audio.Added==null?null:audio.Added.Copy()};
                foreach(var sound in audio.Sounds)snapshot.Sounds.Add(new SoundReplacement{Wave=sound.Wave,Data=sound.Data==null?null:(byte[])sound.Data.Clone()});
                var wave=await Task.Run(()=>Render(rom,snapshot,effect,volume));
                if(!IsDisposed&&Visible&&request==generation&&Play!=null)Play(wave);
            }catch(Exception ex){if(!IsDisposed&&request==generation)result.Text=ex.Message;}
            finally{if(!IsDisposed&&request==generation)play.Enabled=ranges.Volume>0;}
        }
        protected override void OnVisibleChanged(EventArgs e){
            base.OnVisibleChanged(e);
            if(!Visible){generation++;if(Stop!=null)Stop();}
        }

        sealed class RangeDisplay : Control {
            internal Action<bool> Changed;
            readonly int[] ends=new int[3];
            static readonly string[] labels={"Near","Middle","Far"};
            static readonly Color[] colors={Color.FromArgb(48,180,128),Color.FromArgb(54,149,225),Color.FromArgb(227,151,46)};
            int distance=160,band;
            internal int Volume,Effect;
            internal string BandName{get{return labels[band];}}
            internal RangeDisplay(){
                Name="SoundListener";AccessibleName="Listener distance";AccessibleRole=AccessibleRole.Slider;
                SetStyle(ControlStyles.Selectable|ControlStyles.ResizeRedraw|ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
                Dock=DockStyle.Fill;TabStop=true;Cursor=Cursors.Hand;
            }
            internal void UpdateRules(DistanceSoundProperties subject){
                int max=subject.Cutoff,gain=subject.Gain,high=subject.MidMax,low=subject.FarMax;
                var rom=subject.Source.Bytes;
                Volume=DistanceSound.Volume(rom,distance,max,gain);
                band=Volume<=low?2:Volume<=high?1:0;
                Effect=subject.Get(5-2*band);
                int p=0;
                for(int i=0;i<3;i++){
                    int threshold=i==0?high:i==1?low:-1;
                    while(p<max&&DistanceSound.Volume(rom,p,max,gain)>threshold)p++;
                    ends[i]=p;
                }
                AccessibleDescription=distance+" map units. "+(Volume<0?"Outside range":BandName+" volume "+Volume);
                Invalidate();
            }
            int X(int d){return 9+Math.Max(1,Width-19)*d/1024;}
            void MoveListener(int value,bool listen){distance=Math.Min(1024,Math.Max(0,value));if(Changed!=null)Changed(listen);}
            int At(int x){return (x-9)*1024/Math.Max(1,Width-19);}
            protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;MoveListener(At(e.X),false);}}
            protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)MoveListener(At(e.X),false);}
            protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left){Capture=false;MoveListener(At(e.X),true);}}
            protected override bool IsInputKey(Keys key){return key==Keys.Left||key==Keys.Right||base.IsInputKey(key);}
            protected override void OnKeyDown(KeyEventArgs e){
                if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)MoveListener(distance+(e.KeyCode==Keys.Left?-1:1)*(e.Control?32:1),false);
                else if(e.KeyCode==Keys.Home||e.KeyCode==Keys.End)MoveListener(e.KeyCode==Keys.Home?0:1024,false);
                else if(e.KeyCode==Keys.Space)MoveListener(distance,true);else{base.OnKeyDown(e);return;}
                e.SuppressKeyPress=true;
            }
            protected override void OnPaint(PaintEventArgs e){
                var g=e.Graphics;g.Clear(Theme.Background);
                int width=Width-18;
                if(width<1||Height<1)return;
                int pad=Math.Max(0,(Height-174)/2),y=pad+32;
                Action<string,int,int,int> text=(s,x,top,w)=>TextRenderer.DrawText(g,s,Font,new Rectangle(x,top,w,21),Theme.Text,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
                text("Listener   "+distance+" map units",9,pad+2,width);
                using(var brush=new SolidBrush(Theme.Border))g.FillRectangle(brush,9,y,width,15);
                for(int i=0,start=0;i<3;i++){
                    int pos=y+31+i*22;
                    using(var brush=new SolidBrush(colors[i])){
                        g.FillRectangle(brush,X(start),y,X(ends[i])-X(start),15);
                        g.FillRectangle(brush,9,pos+5,11,11);
                    }
                    text(labels[i],27,pos,Math.Min(90,width/3));
                    text(ends[i]==start?"Out of range":start+" - "+(ends[i]-1),Math.Min(120,width/2),pos,width/2);
                    start=ends[i];
                }
                int x0=X(distance);
                using(var p=new Pen(Theme.Background,6))g.DrawLine(p,x0,y-4,x0,y+19);
                using(var p=new Pen(Theme.Text,3))g.DrawLine(p,x0,y-5,x0,y+20);
                if(Height>=162)text("Drag and release to listen",9,y+103,width);
                if(Focused)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-1,-1),Theme.Text,Theme.Background);
            }
        }
    }
}
