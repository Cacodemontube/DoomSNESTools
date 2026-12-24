using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace DoomSNESed {
    // A small live mock controller for the real tile layout. It never writes
    // audio settings, map order, or project data, or launches the game.
    internal sealed class TitleMenuPreview : UserControl {
        sealed class Display : PictureBox {
            internal Rectangle BoundsInView {
                get {
                    float scale=Math.Min(ClientSize.Width/256f,ClientSize.Height/224f);
                    int w=(int)(256*scale),h=(int)(224*scale);
                    return new Rectangle((ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);
                }
            }
            internal Display(){
                Dock=DockStyle.Fill;
                SetStyle(ControlStyles.Selectable|ControlStyles.ResizeRedraw,true);
                TabStop=true;
                AccessibleName="Title menu sample";
            }
            protected override void OnPaint(PaintEventArgs e){
                e.Graphics.Clear(Theme.Background);
                var rect=BoundsInView;
                if(Image!=null&&rect.Width>0&&rect.Height>0){
                    e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;
                    e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
                    e.Graphics.DrawImage(Image,rect,0,0,256,224,GraphicsUnit.Pixel);
                }
            }
            protected override bool IsInputKey(Keys key){
                switch(key&Keys.KeyCode){
                    case Keys.Up:case Keys.Down:case Keys.Left:case Keys.Right:return true;
                }
                return base.IsInputKey(key);
            }
        }

        readonly Display screen=new Display{Name="TitleMenuSample"};
        readonly Label guide=new Label{Dock=DockStyle.Bottom,Height=55,Padding=new Padding(8,5,8,2),
            TextAlign=ContentAlignment.TopLeft,ForeColor=Theme.Text,AutoEllipsis=true};
        readonly Button open=Theme.Button("Start"),spin=Theme.Button("Spin");
        readonly Timer roll=new Timer{Interval=38};
        TitleMenuPanel.Sample sample;
        int choice,map,steps;
        bool shown,enabled,music,effects,estimated;
        readonly Timer animate=new Timer{Interval=265};
        XbandListSample list;
        int started,zoom,left;
        bool Countdown{get{return shown&&list!=null&&list.Duration>0&&!roll.Enabled;}}
        void Animate(object sender,EventArgs e){
            if(!Visible||!shown||list==null||roll.Enabled){animate.Stop();return;}
            int frames=(int)(unchecked((uint)(Environment.TickCount-started))*60L/1000);
            zoom=Math.Min(list.Scale,32+frames*2);
            animate.Interval=zoom<list.Scale?32:266;
            if(Countdown){
                left=Math.Max(0,list.Duration-Math.Max(0,frames-(list.Scale-32)/2)/60);
                if(left==0){
                    animate.Stop();
                    if(list.Slots.Length>1)Spin(false);
                    else{Draw();guide.Text="Selected "+list.Names[map]+". Use Back and Start to replay.";}
                    return;
                }
            }
            Render();
        }
        void StartList(bool zoomIn){
            animate.Stop();
            if(list==null||!shown)return;
            zoom=zoomIn?32:list.Scale;left=list.Duration;
            started=unchecked(Environment.TickCount-(zoom-32)*1000/120);
            animate.Interval=zoomIn?32:266;
            if(Visible)animate.Start();
        }
        void Render(){
            if(sample==null)return;
            Replace(list!=null&&shown?list.Frame(map,zoom,left,(int)((uint)Environment.TickCount/17)):
                sample.Frame(shown,choice,0,music,effects,false));
        }

        internal TitleMenuPreview(){
            animate.Tick+=Animate;
            Name="TitleMenuPreview";
            BackColor=Theme.Panel;
            Dock=DockStyle.Fill;
            var buttons=new TableLayoutPanel{Dock=DockStyle.Bottom,Height=44,ColumnCount=2,RowCount=1,Padding=new Padding(3,0,3,0)};
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            open.AutoSize=spin.AutoSize=false;
            open.Name="TitlePreviewStart";spin.Name="TitlePreviewSpin";
            open.Dock=spin.Dock=DockStyle.Fill;
            open.Padding=spin.Padding=Padding.Empty;
            buttons.Controls.Add(open,0,0);buttons.Controls.Add(spin,1,0);
            Controls.Add(screen);Controls.Add(buttons);Controls.Add(guide);
            open.Click+=delegate{Toggle();};
            spin.Click+=delegate{Spin();};
            screen.MouseDown+=ClickScreen;
            screen.KeyDown+=Key;
            roll.Tick+=delegate{
                if(!Visible||list==null){roll.Stop();return;}
                if(--steps<=0)roll.Stop();
                else{
                    map=(map+1)%list.Slots.Length;
                    if((steps&15)==15)roll.Interval=Math.Min(266,roll.Interval*2);
                }
                Draw();
            };
        }

        internal void Bind(Rom rom,EngineSettings settings,IList<GraphicReplacement> graphics,int selectedMaps,TextReplacement names=null,string[] sources=null,
                Dictionary<string,int> destinations=null,Dictionary<string,string> titles=null){
            roll.Stop();animate.Stop();list=null;
            try{
                enabled=TitleMenuSettings.Get(settings,rom.Bytes);
                bool roulette=XbandRoulette.Get(settings,rom.Bytes);
                int[] slots=roulette?XbandRoulette.Slots(rom):new int[0];
                estimated=roulette&&selectedMaps>=0;
                if(estimated){
                    int n=Math.Min(27,Math.Max(1,selectedMaps));
                    if(sources!=null&&sources.Length>0){
                        sources=CampaignPlacement.Order(sources,destinations).Take(n).ToArray();
                        var targets=CampaignPlacement.Targets(sources,destinations);
                        slots=sources.Select(s=>targets[s]).ToArray();
                    }else slots=slots.Concat(Enumerable.Range(0,27).Except(slots)).Take(n).ToArray();
                }
                if(roulette){
                    int clock=XbandRoulette.Clock(settings,rom.Bytes);
                    list=new XbandListSample(rom,graphics,slots,clock>=128?0:clock,names,sources,titles);
                }
                int start=roulette?NativeStartupFlow.Get(settings,rom.Bytes,2):0;
                int visibility=enabled?MenuVisibility.Get(settings,rom.Bytes):0;
                sample=new TitleMenuPanel.Sample(rom,graphics,visibility,new int[0]);
                enabled|=roulette;
                choice=0;map=Math.Max(0,Array.IndexOf(slots,start));
                music=effects=true;
                shown=enabled;StartList(false);
                screen.Cursor=enabled?Cursors.Hand:Cursors.Default;
                open.Visible=enabled;
                bool canSpin=roulette&&slots.Length>1&&list.Duration>0;
                spin.Visible=canSpin;
                ((TableLayoutPanel)open.Parent).SetColumnSpan(open,canSpin?1:2);
                open.Parent.Visible=enabled;
                Draw();
            }catch(Exception error){
                sample=null;list=null;animate.Stop();
                Replace(null);open.Parent.Visible=false;
                guide.Height=78;guide.Text="Title preview unavailable. "+error.Message;
            }
        }
        void Replace(Bitmap frame){
            var old=screen.Image;
            screen.Image=frame;
            if(old!=null)old.Dispose();
        }
        void Draw(){
            if(sample==null)return;
            Render();
            open.Text=shown?"Back":"Start";
            spin.Text=roll.Enabled?"Stop":"Spin";
            guide.Height=Width<320?74:55;
            if(list!=null&&shown){
                guide.Text=(roll.Enabled?"Spinning":left==0&&list.Duration>0?"Selected":"Up / Down or click")+" - "+list.Names[map]+"\r\n"+
                    (estimated?"PWAD preview. Final slots are assigned at build time.":list.Duration>0?
                    "Start or A confirms in game. Select spins early.":"Manual selection. Start or A confirms in game.");
                return;
            }
            guide.Text=!enabled?"Enable Title-screen menu or XBAND level select to try the controls here.":
                !shown?"Click Start to open the menu. This preview leaves the project unchanged.":
                "Click a row or use arrows. Changes here only affect this preview.";
        }
        void Toggle(){
            if(!enabled||sample==null)return;
            roll.Stop();shown=!shown;choice=0;StartList(true);Draw();screen.Focus();
        }
        void Spin(bool focus=true){
            if(list==null||list.Slots.Length<2||list.Duration==0)return;
            animate.Stop();zoom=list.Scale;left=0;
            if(roll.Enabled)roll.Stop();
            else{
                shown=true;steps=2*list.Slots.Length+(int)((uint)Environment.TickCount%(uint)list.Slots.Length);
                roll.Interval=33;roll.Start();
            }
            Draw();if(focus)screen.Focus();
        }
        void Choose(int direction){
            if(roll.Enabled){Spin();return;}
            if(list!=null){
                zoom=list.Scale;
                if(direction==0){animate.Stop();Draw();guide.Text="Selected "+list.Names[map]+". Use Back and Start to replay.";return;}
                map=(map+direction+list.Slots.Length)%list.Slots.Length;Draw();return;
            }
            switch(sample.Actions[choice]){
                case 1:if(direction==0){Toggle();return;}break;
                case 2:music=!music;break;
                case 3:effects=!effects;break;
            }
            Draw();
        }
        void ClickScreen(object sender,MouseEventArgs e){
            if(!enabled||sample==null)return;
            screen.Focus();
            if(e.Button==MouseButtons.Right){if(shown)Toggle();return;}
            if(e.Button!=MouseButtons.Left)return;
            if(!shown){Toggle();return;}
            if(roll.Enabled){Spin();return;}
            var rect=screen.BoundsInView;
            if(!rect.Contains(e.Location))return;
            int x=(e.X-rect.X)*256/rect.Width;
            int y=(e.Y-rect.Y)*224/rect.Height-sample.FirstRow;
            if(list!=null){
                int hit=list.Hit(y+sample.FirstRow);
                if(hit>=0){map=hit;zoom=list.Scale;Draw();}
                return;
            }
            if(x<TitleMenuPanel.Sample.PanelLeft||x>=TitleMenuPanel.Sample.PanelLeft+TitleMenuPanel.Sample.PanelWidth)return;
            if(y>=28&&y<28+16*sample.Actions.Length){
                choice=(y-28)/16;
                Choose(0);
            }
        }
        void Key(object sender,KeyEventArgs e){
            if(!enabled||sample==null||e.Modifiers!=Keys.None)return;
            if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.B){if(shown||e.KeyCode==Keys.Enter)Toggle();}
            else if(e.KeyCode==Keys.Space)Spin();
            else if(!shown)return;
            else if(e.KeyCode==Keys.A)Choose(0);
            else if(roll.Enabled)return;
            else if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Left)Choose(e.KeyCode==Keys.Right?1:-1);
            else if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){
                if(list!=null)Choose(e.KeyCode==Keys.Up?-1:1);
                else{
                    int n=sample.Actions.Length;
                    choice=(choice+n+(e.KeyCode==Keys.Up?-1:1))%n;
                    Draw();
                }
            }else return;
            e.Handled=e.SuppressKeyPress=true;
        }
        protected override void OnVisibleChanged(EventArgs e){
            base.OnVisibleChanged(e);
            if(!Visible){animate.Stop();if(roll.Enabled){roll.Stop();Draw();}}
            else if(list!=null&&shown)StartList(false);
        }
        protected override void Dispose(bool disposing){
            if(disposing){animate.Dispose();roll.Dispose();Replace(null);}
            base.Dispose(disposing);
        }
    }
}
