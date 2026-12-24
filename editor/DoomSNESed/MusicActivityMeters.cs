using System;using System.Drawing;using System.Diagnostics;using System.Linq;using System.Windows.Forms;
namespace DoomSNESed {
    public sealed class MusicActivityMeters:Control {
        readonly Timer timer=new Timer{Interval=33};readonly Stopwatch clock=new Stopwatch();ImportedMusic source;MusicSettings settings;int[] peaks;double duration;Func<double> playbackTime;SpcVoiceWaveforms waves;
        readonly short[] left=new short[128],right=new short[128];readonly PointF[] points=new PointF[128];
        public bool ShowWaveforms{get;set;}public int MeterRangeDb=60;
        public MusicActivityMeters(){Dock=DockStyle.Bottom;Height=172;DoubleBuffered=true;BackColor=Theme.Background;ForeColor=Theme.Text;timer.Tick+=delegate{if((playbackTime==null?clock.Elapsed.TotalSeconds:playbackTime())>=duration)Stop();else Invalidate();};}
        public void StartSource(ImportedMusic input,MusicSettings mapping,double seconds){waves=null;playbackTime=null;source=input;settings=mapping;peaks=null;duration=seconds;clock.Restart();timer.Start();Invalidate();}
        public void StartSpc(int[] values,double seconds){waves=null;playbackTime=null;source=null;peaks=values;duration=seconds;clock.Restart();timer.Start();Invalidate();}
        public void StartStream(SpcPreviewPlayer player){StartSpc(player.Levels,player.Seconds);waves=player.Waveforms;playbackTime=()=>player.PlayedSeconds;}
        public void Stop(){waves=null;playbackTime=null;clock.Reset();timer.Stop();source=null;peaks=null;Invalidate();}
        public static double MeterFraction(int peak,int rangeDb){if(peak<=0)return 0;return Math.Max(0,Math.Min(1,1+20*Math.Log10(peak/32768.0)/Math.Max(12,rangeDb)));}
        protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);bool spc=peaks!=null;double time=playbackTime==null?clock.Elapsed.TotalSeconds:playbackTime();
            if(ShowWaveforms){DrawWaves(e.Graphics,time);return;}
            int count=spc?8:16;int[] values=new int[count];string[] notes=Enumerable.Repeat("",count).ToArray();if(spc){int at=(int)(time*50)*8;for(int c=0;c<8;c++)if(at+c<peaks.Length)values[c]=peaks[at+c];}else if(source!=null){foreach(var n in source.Notes)if(n.Start<=time&&n.End>time&&(settings==null||!MusicBank.Muted(settings,n))){values[n.Channel]=Math.Max(values[n.Channel],n.Velocity);string[] names={"C","C#","D","D#","E","F","F#","G","G#","A","A#","B"};string name=names[n.Key%12]+(n.Key/12-1);if(notes[n.Channel].Length<14)notes[n.Channel]+=(notes[n.Channel].Length==0?"":" ")+name;}}
            TextRenderer.DrawText(e.Graphics,spc?"SPC voice peaks / "+MeterRangeDb+" dB display range":"MIDI channel note activity",Font,new Rectangle(8,4,Math.Max(1,Width-16),22),ForeColor,TextFormatFlags.EndEllipsis);
            int width=Math.Max(4,(Width-16)/count),height=Math.Max(24,Height-72);for(int c=0;c<count;c++){int x=8+c*width;using(var bg=new SolidBrush(Theme.Raised))e.Graphics.FillRectangle(bg,x,28,Math.Max(1,width-5),height);int fill=(int)(height*(spc?MeterFraction(values[c],MeterRangeDb):Math.Pow(values[c]/127.0,.7)));using(var brush=new SolidBrush(values[c]>(spc?30000:112)?Color.Orange:Theme.Mint))e.Graphics.FillRectangle(brush,x,28+height-fill,Math.Max(1,width-5),fill);TextRenderer.DrawText(e.Graphics,(c+1).ToString(),Font,new Rectangle(x,29+height,width,20),ForeColor);if(!spc&&notes[c].Length>0)using(var small=new Font(Font.FontFamily,8))TextRenderer.DrawText(e.Graphics,notes[c],small,new Rectangle(x,49+height,width-3,20),ForeColor,TextFormatFlags.EndEllipsis);}
        }
        void DrawWaves(Graphics g,double seconds){TextRenderer.DrawText(g,"SPC voices / dry stereo waveform (L + R); 2x display gain",Font,new Rectangle(8,4,Math.Max(1,Width-16),22),ForeColor,TextFormatFlags.EndEllipsis);
            if(waves==null){TextRenderer.DrawText(g,"Play converted (SPC) to view actual voice samples. Source MIDI shows note activity in Level meters.",Font,new Rectangle(12,36,Math.Max(1,Width-24),Math.Max(1,Height-44)),Theme.Muted,TextFormatFlags.WordBreak);return;}
            int columns=Width>=720||Height<240?4:2,rows=8/columns;float width=(Width-20f)/columns,height=(Height-34f)/rows;
            using(var border=new Pen(Theme.Border))using(var axis=new Pen(Theme.Grid))using(var lpen=new Pen(Theme.Mint))using(var rpen=new Pen(Theme.Accent))for(int voice=0;voice<8;voice++){
                var box=new RectangleF(8+(voice%columns)*width,30+(voice/columns)*height,Math.Max(10,width-5),Math.Max(12,height-5));g.DrawRectangle(border,box.X,box.Y,box.Width,box.Height);TextRenderer.DrawText(g,(voice+1).ToString(),Font,new Rectangle((int)box.X+3,(int)box.Y+1,24,20),ForeColor);float start=box.X+27,span=Math.Max(1,box.Width-31),middle=box.Y+box.Height/2,amplitude=Math.Max(2,box.Height/2-5);g.DrawLine(axis,start,middle,box.Right-3,middle);waves.Copy(voice,seconds,left,right);
                for(int side=0;side<2;side++){var samples=side==0?left:right;for(int i=0;i<points.Length;i++)points[i]=new PointF(start+i*span/(points.Length-1),middle-Math.Max(-1,Math.Min(1,samples[i]/16384.0f))*amplitude);g.DrawLines(side==0?lpen:rpen,points);}
            }
        }
    }
}
