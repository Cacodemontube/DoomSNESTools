using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace DoomSNESed {
    public sealed class AboutMusicClip {
        public readonly byte[] Wave;public readonly short[] Samples;public readonly int Rate,Channels;
        public double Seconds{get{return (double)Samples.Length/(Rate*Channels);}}
        AboutMusicClip(byte[] wave,short[] samples,int rate,int channels){Wave=wave;Samples=samples;Rate=rate;Channels=channels;}
        public static AboutMusicClip Read(){
            using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("DoomSNESTools.AboutMusic")){
                Bin.Require(resource!=null,"The Music.s3m rendition is missing from this build.");
                using(var zip=new GZipStream(resource,CompressionMode.Decompress))using(var stream=new MemoryStream()){
                    zip.CopyTo(stream);byte[] wave=stream.ToArray();Bin.Require(wave.Length>44&&System.Text.Encoding.ASCII.GetString(wave,0,4)=="RIFF","Invalid About music resource.");
                    int rate=0,channels=0,bits=0,format=0;for(int p=12;p+8<=wave.Length;){string name=System.Text.Encoding.ASCII.GetString(wave,p,4);int size=BitConverter.ToInt32(wave,p+4),start=p+8;Bin.Require(size>=0&&size<=wave.Length-start,"About music chunk exceeds its resource.");if(name=="fmt "){Bin.Require(size>=16,"Invalid About music format.");format=BitConverter.ToUInt16(wave,start);channels=BitConverter.ToUInt16(wave,start+2);rate=BitConverter.ToInt32(wave,start+4);bits=BitConverter.ToUInt16(wave,start+14);}else if(name=="data"){Bin.Require(format==1&&bits==16&&channels==2&&rate>0&&size>0&&size%4==0,"About music requires stereo 16-bit PCM.");var samples=new short[size/2];Buffer.BlockCopy(wave,start,samples,0,size);return new AboutMusicClip(wave,samples,rate,channels);}p=start+size+(size&1);}
                    throw new InvalidDataException("About music has no audio data.");
                }
            }
        }
    }
    public sealed class AboutDialog:Form {
        sealed class Backdrop:Control {
            internal AboutDialog Owner;internal Backdrop(){DoubleBuffered=true;Dock=DockStyle.Fill;}
            protected override void OnPaint(PaintEventArgs e){Owner.DrawAbout(e.Graphics,ClientRectangle);}
        }
        readonly Backdrop backdrop=new Backdrop();readonly Timer timer=new Timer{Interval=40};readonly Stopwatch clock=new Stopwatch();
        readonly CheckBox music=new CheckBox{Text="Play music",AutoSize=true,Checked=true};readonly Label status=new Label{AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(8,12,8,3)};
        readonly Bitmap plasma=new Bitmap(96,64,PixelFormat.Format32bppArgb);readonly int[] plasmaPixels=new int[96*64];
        readonly string product;readonly Image logo;AboutMusicClip clip;SoundPlayer player;MemoryStream audio;bool closed,loading;
        double easedBeat,lastLogoTime=-1;
        readonly Stopwatch visualClock=new Stopwatch();readonly List<PointF[]> logoTrail=new List<PointF[]>();double lastTrailTime=-1;readonly AboutScroller scroller;
        public string ScrollingText{get{return AboutMessages.ForProduct(product);}}public bool AnimationRunning{get{return timer.Enabled&&visualClock.IsRunning;}}
        public bool MusicReady{get{return clip!=null;}}
        public bool PlaybackRunning{get{return player!=null&&clock.IsRunning;}}
        public double MusicPosition{get{return clip==null?0:clock.Elapsed.TotalSeconds%clip.Seconds;}}
        public AboutDialog(string product,Image logo,bool autoPlay=true){this.product=product;this.logo=logo;scroller=new AboutScroller(product);Text="About "+product;Font=new Font("Segoe UI",10);Size=new Size(760,560);MinimumSize=new Size(620,500);StartPosition=FormStartPosition.CenterParent;BackColor=Theme.Panel;ForeColor=Theme.Text;
            backdrop.Owner=this;backdrop.AccessibleName=product+" "+BuildVersion.Label;backdrop.AccessibleDescription="Author: Lars de Wilde (Cacodemontube). AI assistance was used for programming, design and testing. Music: aryx by k. koch (1995).";var controls=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=54,Padding=new Padding(8)};music.Margin=new Padding(8,12,12,3);controls.Controls.Add(music);var close=Theme.Button("Close");close.DialogResult=DialogResult.Cancel;controls.Controls.Add(close);controls.Controls.Add(status);Controls.Add(backdrop);Controls.Add(controls);CancelButton=close;
            music.Checked=autoPlay;music.CheckedChanged+=delegate{SyncPlayback();};
            timer.Tick+=delegate{if(!Visible||WindowState==FormWindowState.Minimized){SyncPlayback();return;}backdrop.Invalidate();};
            VisibleChanged+=delegate{SyncPlayback();};Resize+=delegate{SyncPlayback();};
            Shown+=async delegate{SyncPlayback();await LoadMusic();};FormClosed+=delegate{closed=true;StopMusic();timer.Stop();visualClock.Stop();};ThemePreferences.Style(this);
        }
        async Task LoadMusic(){if(loading||clip!=null)return;loading=true;status.Text="Loading module rendition...";
            try{var value=await Task.Run(()=>AboutMusicClip.Read());if(closed||IsDisposed)return;clip=value;status.Text="aryx - k. koch (1995)";SyncPlayback();backdrop.Invalidate();}catch(Exception ex){if(!closed&&!IsDisposed){status.Text="Music unavailable: "+ex.Message;music.Enabled=false;}}finally{loading=false;}
        }
        void SyncPlayback(){if(closed||IsDisposed||!Visible||WindowState==FormWindowState.Minimized){StopMusic();timer.Stop();visualClock.Stop();return;}visualClock.Start();timer.Start();if(!music.Checked){StopMusic();return;}if(clip!=null&&!PlaybackRunning)StartMusic();}
        void StartMusic(){StopMusic();if(clip==null||closed||!Visible)return;try{audio=new MemoryStream(clip.Wave,false);player=new SoundPlayer(audio);player.Load();player.PlayLooping();clock.Restart();timer.Start();}catch(Exception ex){StopMusic();status.Text="Music playback: "+ex.Message;}}
        void StopMusic(){clock.Stop();if(player!=null){player.Stop();player.Dispose();player=null;}if(audio!=null){audio.Dispose();audio=null;}backdrop.Invalidate();}
        double[] Spectrum(){var bands=new double[24];if(clip==null||!PlaybackRunning)return bands;int start=(int)(MusicPosition*clip.Rate)*2;for(int column=0;column<bands.Length;column++){double real=0,imag=0;int bin=1+column*2;const int window=256;for(int n=0;n<window;n++){int at=(start+n*2)%clip.Samples.Length;double value=(clip.Samples[at]+clip.Samples[(at+1)%clip.Samples.Length])/65536.0;double angle=2*Math.PI*bin*n/window,taper=.5-.5*Math.Cos(2*Math.PI*n/(window-1));real+=value*taper*Math.Cos(angle);imag-=value*taper*Math.Sin(angle);}bands[column]=Math.Min(1,Math.Sqrt(real*real+imag*imag)/18);}return bands;}
        void DrawDemoscene(Graphics g,Rectangle bounds,double time,double beat){Color a=Theme.Background,b=Theme.Accent,c=Theme.Mint;for(int y=0;y<64;y++)for(int x=0;x<96;x++){double dx=x-48,dy=y-32;double value=(Math.Sin(x*.13+time)+Math.Sin(y*.17-time*.7)+Math.Sin(Math.Sqrt(dx*dx+dy*dy)*.17-time*1.6)+Math.Cos((dx+dy)*.08+time*.4))/8+.5;double v=Math.Max(0,Math.Min(1,value+beat*.12));Color colour=v<.5?Theme.Blend(a,b,(float)(v*2)):Theme.Blend(b,c,(float)((v-.5)*2));plasmaPixels[y*96+x]=colour.ToArgb();}var data=plasma.LockBits(new Rectangle(0,0,96,64),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);try{Marshal.Copy(plasmaPixels,0,data.Scan0,plasmaPixels.Length);}finally{plasma.UnlockBits(data);}g.InterpolationMode=InterpolationMode.Bilinear;g.DrawImage(plasma,bounds);g.SmoothingMode=SmoothingMode.AntiAlias;for(int ribbon=0;ribbon<7;ribbon++){var points=new PointF[48];for(int i=0;i<points.Length;i++){double angle=i*.15+time*.35+ribbon*.5,radius=18+i*(2.5+beat*1.8);points[i]=new PointF(bounds.Width*.5f+(float)(Math.Cos(angle)*radius),bounds.Height*.5f+(float)(Math.Sin(angle)*radius*.6));}using(var pen=new Pen(Color.FromArgb(70,Theme.Blend(Theme.Mint,Theme.Text,ribbon/7f)),1+(float)beat))g.DrawCurve(pen,points);}}
        static Color SpectrumAccent(Color accent){int r=255-accent.R,g=255-accent.G,b=255-accent.B;double gain=246.0/Math.Max(1,Math.Max(r,Math.Max(g,b)));return Color.FromArgb((int)(r*gain),(int)(g*gain),(int)(b*gain));}
        void DrawLogo(Graphics g,double seconds,double beat){if(logo==null)return;float depth=(float)(.22+.78*(.5+.5*Math.Cos(seconds*.65))),scale=Math.Min(94f/logo.Width,94f/logo.Height)*depth*(1+(float)beat*.12f),width=logo.Width*scale,height=logo.Height*scale;double angle=seconds*.8;float shear=(float)Math.Sin(seconds*.4)*4,cx=98,cy=112+(float)Math.Sin(seconds*.35)*8;Func<float,float,PointF> turn=(x,y)=>new PointF(cx+(float)(x*Math.Cos(angle)-y*Math.Sin(angle)),cy+(float)(x*Math.Sin(angle)+y*Math.Cos(angle)));var points=new[]{turn(-width/2+shear,-height/2),turn(width/2+shear,-height/2),turn(-width/2-shear,height/2)};if(lastTrailTime<0||seconds<lastTrailTime){logoTrail.Clear();lastTrailTime=-1;}if(lastTrailTime<0||seconds-lastTrailTime>=.035){logoTrail.Add(points);if(logoTrail.Count>11)logoTrail.RemoveAt(0);lastTrailTime=seconds;}var state=g.Save();g.SetClip(new Rectangle(18,30,164,204),CombineMode.Intersect);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;for(int i=0;i<logoTrail.Count-1;i++)using(var attributes=new ImageAttributes()){var matrix=new ColorMatrix();matrix.Matrix33=.025f+.2f*(i+1)/logoTrail.Count;attributes.SetColorMatrix(matrix);g.DrawImage(logo,logoTrail[i],new RectangleF(0,0,logo.Width,logo.Height),GraphicsUnit.Pixel,attributes);}g.DrawImage(logo,points,new RectangleF(0,0,logo.Width,logo.Height),GraphicsUnit.Pixel);g.Restore(state);}
        void DrawAbout(Graphics g,Rectangle bounds){if(bounds.Width<20||bounds.Height<20)return;var bands=Spectrum();double targetBeat=Math.Min(1,(bands[0]+bands[1]+bands[2])*1.8);double time=visualClock.Elapsed.TotalSeconds;if(lastLogoTime<0||time<lastLogoTime){easedBeat=0;lastLogoTime=time;}double delta=Math.Max(0,Math.Min(.1,time-lastLogoTime));easedBeat+=(targetBeat-easedBeat)*(1-Math.Exp(-delta/.22));lastLogoTime=time;double beat=easedBeat;DrawDemoscene(g,bounds,time,beat);
            var area=new Rectangle(16,18,bounds.Width-32,232);using(var panel=new SolidBrush(Color.FromArgb(204,Theme.Panel)))g.FillRectangle(panel,area);using(var pen=new Pen(Theme.Border))g.DrawRectangle(pen,area);
            DrawLogo(g,time,beat);
            int x=184,w=Math.Max(1,bounds.Width-x-32);using(var title=new Font(ClassicAppearance.Enabled&&!ClassicAppearance.Aero?"Microsoft Sans Serif":"Segoe UI",18,FontStyle.Bold))TextRenderer.DrawText(g,product+" "+BuildVersion.Label,title,new Rectangle(x,36,w,36),Theme.Text,TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g,"Author: Lars de Wilde (Cacodemontube)",Font,new Rectangle(x,82,w,30),Theme.Text,TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g,"Reality Engine editing and conversion tools",Font,new Rectangle(x,116,w,30),Theme.Mint,TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g,"AI disclosure: These tools were developed with AI assistance for programming, design and testing. AI-generated code can contain errors; review and testing remain necessary.",Font,new Rectangle(x,154,w,86),Theme.Text,TextFormatFlags.WordBreak);
            // Genuine short-time spectral energy from the module's rendered PCM.
            Color tickerColor=SpectrumAccent(Theme.Accent);scroller.Draw(g,new Rectangle(16,260,bounds.Width-32,64),time,tickerColor);
            int top=342,height=Math.Max(20,bounds.Height-top-18),columns=24;
            Color spectrumColor=SpectrumAccent(Theme.Accent);using(var panel=new SolidBrush(Color.FromArgb(238,8,12,20)))g.FillRectangle(panel,10,top-4,bounds.Width-20,height+8);using(var border=new Pen(Color.FromArgb(160,spectrumColor)))g.DrawRectangle(border,10,top-4,bounds.Width-20,height+8);
            for(int column=0;column<columns;column++){int bar=(int)(height*Math.Pow(bands[column],.55));int left=16+column*(bounds.Width-32)/columns,width=Math.Max(1,(bounds.Width-32)/columns-3);
                using(var brush=new SolidBrush(Theme.Blend(spectrumColor,Color.White,column/(float)columns*.45f)))for(int y=0;y<bar;y+=6)g.FillRectangle(brush,left,top+height-y-4,width,4);
            }
        }
        protected override void Dispose(bool disposing){if(disposing){closed=true;StopMusic();timer.Stop();visualClock.Stop();timer.Dispose();plasma.Dispose();scroller.Dispose();logoTrail.Clear();if(logo!=null)logo.Dispose();clip=null;}base.Dispose(disposing);}
    }
}



