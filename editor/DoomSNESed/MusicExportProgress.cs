using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace DoomSNESed {
    public sealed class MusicExportProgress:Form {
        readonly CancellationTokenSource cancel=new CancellationTokenSource();readonly ThemedProgressBar bar=new ThemedProgressBar{Dock=DockStyle.Top,Height=24};
        readonly Label status=new ProgressStatusLabel{Dock=DockStyle.Fill,Padding=new Padding(8),AutoEllipsis=true};readonly Button stop=Theme.Button("Cancel");bool running=true;
        public bool Succeeded{get;private set;}public string Error{get;private set;}
        public MusicExportProgress(Func<NativeMusicClip> prepare,string path,double seconds,bool mp3,int playbackMode=4){Text="Export "+(mp3?"MP3":"WAV");Size=new Size(540,230);MinimumSize=new Size(440,230);StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",10);BackColor=Theme.Panel;ForeColor=Theme.Text;
            var bottom=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48};bottom.Controls.Add(stop);Controls.Add(status);Controls.Add(bar);Controls.Add(bottom);status.Text="Preparing native music...\n"+Path.GetFileName(path);stop.Click+=delegate{if(running){cancel.Cancel();stop.Enabled=false;status.Text="Cancelling export...";}else Close();};FormClosing+=delegate(object sender,FormClosingEventArgs e){if(running){cancel.Cancel();stop.Enabled=false;status.Text="Cancelling export...";e.Cancel=true;}};
            Shown+=async delegate{int last=-1;var progress=new Progress<int>(value=>{if(IsDisposed)return;bar.Marquee=false;bar.Value=value;status.Text="Exporting "+Path.GetFileName(path)+" / "+value+"%\n"+(playbackMode<4?"Full native song: "+(playbackMode+1)+" play(s), plus final release tail":seconds.ToString("0.##")+" seconds of native SPC playback");});
                try{await Task.Run(delegate{var clip=prepare();MusicExportPlan plan;if(playbackMode<4){((IProgress<int>)progress).Report(0);var measureClock=System.Diagnostics.Stopwatch.StartNew();plan=MusicExportPlan.FullSong(clip,playbackMode,cancel.Token,elapsed=>{if(IsDisposed||measureClock.ElapsedMilliseconds<100)return;measureClock.Restart();BeginInvoke((Action)delegate{if(IsDisposed)return;bar.Marquee=true;status.Text="Finding the native song boundary...\n"+elapsed.ToString("0.0")+" seconds inspected";});});}else plan=MusicExportPlan.Custom(seconds);MusicAudioExport.Write(clip,path,plan,mp3,cancel.Token,value=>{int percent=(int)(value*100);if(percent!=last){last=percent;((IProgress<int>)progress).Report(percent);}});});Succeeded=true;}
                catch(OperationCanceledException){Error="Export cancelled. Existing files were kept.";}
#if TOOLS_UNIX
                catch(DllNotFoundException){Error="The portable audio libraries could not load. Check the installation and the audio requirements in START-HERE.txt.";}
#else
                catch(DllNotFoundException){Error=mp3?"The MP3 encoder could not load. Keep DoomSNESMp3.dll beside the tool and install Windows Media Feature Pack if this Windows edition omits Media Foundation. WAV export remains available.":"The audio renderer could not load. Keep DoomSNESAudio.dll beside the tool.";}
#endif
                catch(Exception ex){Error=ex.Message;}
                finally{running=false;cancel.Dispose();}
                if(IsDisposed)return;if(Succeeded||Error=="Export cancelled. Existing files were kept."){DialogResult=Succeeded?DialogResult.OK:DialogResult.Cancel;Close();}else{status.Text="Export stopped: "+Error;stop.Text="Close";stop.Enabled=true;}
            };ThemePreferences.Style(this);
        }
    }
}
