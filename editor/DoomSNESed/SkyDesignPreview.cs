using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace DoomSNESed {
    // Native geometry/artwork in an editing renderer; not a running-game capture.
    public sealed class SkyDesignPreview:UserControl {
        sealed class Scene:Control {
            internal SkyDesignPreview Owner;
            internal Scene(){DoubleBuffered=true;Dock=DockStyle.Fill;}
            protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Owner.PaintScene(e.Graphics,ClientRectangle);}
        }
        TableLayoutPanel options;Label help;bool optionsDetached;readonly Scene scene=new Scene();readonly TrackBar pan=new TrackBar(),horizon=new TrackBar();
        readonly Label position=new Label();readonly Button animate=Theme.Button("Pan automatically");
        readonly Timer timer=new Timer{Interval=80};readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();Bitmap panorama,rendered;SkySceneContext context;string contextMessage;int origin,cachedOffset=-1,cachedHorizon=-1;
        public SkySceneContext Context{get{return context;}}
        public int PanoramaOffset{get{return pan.Value;}set{pan.Value=Math.Max(pan.Minimum,Math.Min(pan.Maximum,value));}}
        public int HorizonPercent{get{return horizon.Value;}set{horizon.Value=Math.Max(horizon.Minimum,Math.Min(horizon.Maximum,value));}}
        public bool Animating{get{return timer.Enabled;}}
        public SkyDesignPreview(){Dock=DockStyle.Fill;BackColor=Theme.Panel;MinimumSize=new Size(220,120);scene.Owner=this;
            options=new TableLayoutPanel{Dock=DockStyle.Bottom,Height=76,ColumnCount=4,RowCount=2,Padding=new Padding(8,4,8,4)};
            options.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,42));options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));options.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,74));options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            options.RowStyles.Add(new RowStyle(SizeType.Absolute,34));options.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            pan.Minimum=0;pan.Maximum=127;pan.TickStyle=TickStyle.None;pan.Dock=DockStyle.Fill;pan.AccessibleName="Sky panorama offset";
            horizon.Minimum=35;horizon.Maximum=85;horizon.Value=50;horizon.TickStyle=TickStyle.None;horizon.Dock=DockStyle.Fill;horizon.AccessibleName="Sample horizon height";
            options.Controls.Add(new Label{Text="Pan",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Theme.Muted},0,0);options.Controls.Add(pan,1,0);
            options.Controls.Add(new Label{Text="Horizon",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Theme.Muted},2,0);options.Controls.Add(horizon,3,0);
            var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};actions.Controls.Add(animate);var reset=Theme.Button("Reset view");actions.Controls.Add(reset);options.Controls.Add(actions,0,1);options.SetColumnSpan(actions,4);
            position.Dock=DockStyle.Top;position.Height=24;position.Padding=new Padding(10,8,0,0);position.ForeColor=Theme.Accent;
            help=new Label{Dock=DockStyle.Bottom,Height=40,Padding=new Padding(10,4,10,4),Font=new Font("Segoe UI",8.5f),ForeColor=Theme.Muted,Text="Native ROM and staged artwork in an editor-rendered scene, not a running-game capture. Changed or missing maps use canonical E1M1 / E2M1 geometry cached from your reference ROM. These controls do not edit the ROM."};
            Controls.Add(scene);Controls.Add(help);Controls.Add(options);Controls.Add(position);
            pan.ValueChanged+=delegate{UpdateView();};pan.Scroll+=delegate{Stop();};horizon.ValueChanged+=delegate{UpdateView();};
            animate.Click+=delegate{if(timer.Enabled)Stop();else if(panorama!=null){origin=pan.Value;clock.Restart();timer.Start();animate.Text="Pause pan";}};
            reset.Click+=delegate{Stop();PanoramaOffset=0;HorizonPercent=50;};
            timer.Tick+=delegate{var form=FindForm();if(!Visible||form==null||form.WindowState==FormWindowState.Minimized){Stop();return;}pan.Value=(origin+(int)(clock.Elapsed.TotalSeconds*12))%(pan.Maximum+1);if(clock.Elapsed.TotalSeconds>=12)Stop();};
            VisibleChanged+=delegate{if(!Visible)Stop();if(optionsDetached)options.Enabled=Visible;};Resize+=delegate{bool compact=ClientSize.Height<440;position.Height=24;help.Visible=!optionsDetached&&!compact;options.Visible=optionsDetached||ClientSize.Height>=200;options.Height=76;};UpdateView();
        }
        public Control TakeControls(){optionsDetached=true;position.Visible=help.Visible=false;Controls.Remove(options);options.Dock=DockStyle.None;options.Size=new Size(282,76);options.Margin=Padding.Empty;options.Enabled=Visible;animate.Text="Auto pan";foreach(var flow in options.Controls.OfType<FlowLayoutPanel>())flow.Margin=Padding.Empty;foreach(var flow in options.Controls.OfType<FlowLayoutPanel>())foreach(var button in flow.Controls.OfType<Button>()){button.AutoSizeMode=AutoSizeMode.GrowAndShrink;button.Font=new Font(Font.FontFamily,8.5f);button.Padding=new Padding(8,0,8,0);button.MinimumSize=new Size(65,30);button.Margin=new Padding(2);}return options;}
        void ClearFrame(){if(rendered!=null){rendered.Dispose();rendered=null;}cachedOffset=cachedHorizon=-1;}
        public void SetContext(Rom rom,int skyId,System.Collections.Generic.IEnumerable<GraphicReplacement> staged){Stop();bool changed=context==null||context.SkyId!=skyId;context=null;contextMessage=null;ClearFrame();if(rom!=null)try{context=new SkySceneContext(rom,skyId,staged);}catch(SkySceneReferenceRequiredException ex){contextMessage=ex.Message;}if(changed){PanoramaOffset=0;HorizonPercent=50;}animate.Enabled=panorama!=null&&contextMessage==null;pan.Enabled=horizon.Enabled=contextMessage==null;UpdateView();}
        public void SetPanorama(Image source){Stop();var next=source==null?null:new Bitmap(source);var old=panorama;panorama=next;if(old!=null)old.Dispose();ClearFrame();if(source==null){context=null;contextMessage=null;}pan.Maximum=Math.Max(0,panorama==null?127:panorama.Width-1);pan.Value=Math.Min(pan.Value,pan.Maximum);animate.Enabled=panorama!=null;UpdateView();}        public void Stop(){timer.Stop();clock.Stop();animate.Text=optionsDetached?"Auto pan":"Pan automatically";}
        void UpdateView(){position.AutoEllipsis=true;position.Text=panorama==null?"Load a sky to preview.":contextMessage!=null?"REFERENCE ROM NEEDED / full sky available":context==null?"PANORAMA / "+panorama.Width+" x "+panorama.Height:context.Description;scene.Invalidate();}        internal void PaintScene(Graphics g,Rectangle bounds){g.Clear(Theme.Background);if(panorama==null||bounds.Width<20||bounds.Height<20)return;
            if(contextMessage!=null){int size=Math.Max(1,Math.Min(128,bounds.Height/2));g.InterpolationMode=InterpolationMode.NearestNeighbor;g.DrawImage(panorama,new Rectangle((bounds.Width-size)/2,4,size,size));TextRenderer.DrawText(g,contextMessage,Font,new Rectangle(10,size+12,Math.Max(1,bounds.Width-20),Math.Max(1,bounds.Height-size-16)),Theme.Text,TextFormatFlags.WordBreak);return;}
            if(context!=null){
                var view=Rectangle.Inflate(bounds,-8,-8);int band=Math.Min(140,Math.Max(42,view.Height/4));int size=Math.Max(1,Math.Min(128,band-8));
                var native=new Rectangle(view.Left+(view.Width-size)/2,view.Top+4,size,size);g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;g.DrawImage(panorama,native);using(var pen=new Pen(Theme.Border))g.DrawRectangle(pen,native);
                string sky="FULL SKY"+(context.SkyId==0?"1":"2")+"\n128 x 128";
                string source=(context.CanonicalFallback?"Reference ":"ROM ")+context.Map.Name;
                bool compact=band<3*Font.Height+8;
                var textBounds=new Rectangle(view.Left,view.Top,Math.Max(1,(view.Width-size)/2-6),band);
                TextRenderer.DrawText(g,compact?sky:sky+"\n"+source,Font,textBounds,Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
                if(compact){textBounds.X=native.Right+6;TextRenderer.DrawText(g,source,Font,textBounds,Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);}
                var area=new Rectangle(view.Left,view.Top+band+4,view.Width,Math.Max(1,view.Height-band-4));if(area.Height<2)return;double scale=Math.Min(area.Width/324.0,area.Height/216.0);var target=new Rectangle(area.Left+(area.Width-(int)(324*scale))/2,area.Top+(area.Height-(int)(216*scale))/2,Math.Max(1,(int)(324*scale)),Math.Max(1,(int)(216*scale)));
                if(rendered==null||cachedOffset!=pan.Value||cachedHorizon!=horizon.Value){ClearFrame();rendered=context.Render(324,216,pan.Value,horizon.Value);cachedOffset=pan.Value;cachedHorizon=horizon.Value;}
                g.DrawImage(rendered,target);using(var pen=new Pen(Theme.Border))g.DrawRectangle(pen,target);return;
            }
            var sample=Rectangle.Inflate(bounds,-10,-10);int groundY=sample.Top+sample.Height*horizon.Value/100;
            var saved=g.Save();g.SetClip(sample);g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
            int tileWidth=Math.Max(1,sample.Width*256/216),tileHeight=Math.Max(groundY-sample.Top,tileWidth*panorama.Height/(panorama.Width*2));
            int start=sample.Left-pan.Value*tileWidth/panorama.Width;
            for(int x=start;x<sample.Right;x+=tileWidth)g.DrawImage(panorama,new Rectangle(x,sample.Top,tileWidth,tileHeight),0,0,panorama.Width,panorama.Height,GraphicsUnit.Pixel);
            using(var floor=new LinearGradientBrush(new Rectangle(sample.Left,groundY,sample.Width,Math.Max(1,sample.Bottom-groundY)),Theme.Blend(Theme.Panel,Theme.Border,.5f),Theme.Background,90f))g.FillRectangle(floor,sample.Left,groundY,sample.Width,sample.Bottom-groundY);
            // Deliberately neutral foreground silhouettes keep the sky editable in context.
            using(var wall=new SolidBrush(Theme.Raised)){g.FillRectangle(wall,sample.Left,groundY-sample.Height/6,sample.Width/7,sample.Bottom-groundY+sample.Height/6);g.FillRectangle(wall,sample.Right-sample.Width/6,groundY-sample.Height/4,sample.Width/6,sample.Bottom-groundY+sample.Height/4);}
            using(var line=new Pen(Theme.Border))g.DrawRectangle(line,sample.Left,sample.Top,sample.Width-1,sample.Height-1);g.Restore(saved);
        }
        protected override void Dispose(bool disposing){if(disposing){timer.Stop();timer.Dispose();ClearFrame();context=null;if(panorama!=null){panorama.Dispose();panorama=null;}}base.Dispose(disposing);}
    }
}
