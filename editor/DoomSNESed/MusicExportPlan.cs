using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
namespace DoomSNESed {
    public sealed class MusicExportPlan {
        public long Frames,PassFrames;public int TotalPlays=1;public bool RestartEachPlay,ReleaseTail;
        public double Seconds{get{return Frames/32000.0;}}
        public static MusicExportPlan Custom(double seconds){if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<=0||seconds>3600)throw new ArgumentOutOfRangeException("seconds","Export duration must be greater than zero and at most one hour.");long frames=Math.Max(1,(long)Math.Round(seconds*32000));return new MusicExportPlan{Frames=frames,PassFrames=frames};}
        [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr DoomAudioOpen(byte[] driver,int length,byte[] ram,int song);
        [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAudioReadSong(IntPtr h,int frames,[Out]short[] pcm,[Out]int[] events,int capacity,out int count);
        [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAudioState(IntPtr h,[Out]byte[] ram,[Out]byte[] dsp,[Out]int[] registers);
        [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern void DoomAudioClose(IntPtr h);
        // Full passes are measured by executing the actual retail sequence,
        // including subroutines, tempo changes and native scheduling. Original
        // songs may contain >8 sequence tracks sharing eight physical voices.
        public static MusicExportPlan FullSong(NativeMusicClip clip,int additionalLoops,CancellationToken cancel,Action<double> measuring){
            if(clip==null||clip.Ram==null||clip.Ram.Length!=65536||clip.Driver==null||clip.Driver.Length!=6112||clip.Song<0||clip.Song>106)throw new ArgumentException("Choose a native music track.");if(additionalLoops<0||additionalLoops>3)throw new ArgumentOutOfRangeException("additionalLoops");
            Bin.Require(Bin.U16(clip.Driver,0x1c57-0x700)==0x1a4d&&Bin.U16(clip.Driver,0x1c69-0x700)==0x1bb3&&Bin.U16(clip.Driver,0x1c63-0x700)==0x1ae7,"Full-song measurement requires the supported native sequence driver. Use Custom duration.");
            int table=Bin.U16(clip.Ram,0x1efa);Bin.Require(table+clip.Song*2+2<=clip.Ram.Length,"Invalid song directory.");int origin=Bin.U16(clip.Ram,table+clip.Song*2),tracks=clip.Ram[origin];Bin.Require(tracks>=1&&tracks<=20&&origin+1+tracks*2<=65536,"This song has no supported native track list. Use Custom duration.");
            IntPtr engine=IntPtr.Zero;try{cancel.ThrowIfCancellationRequested();engine=DoomAudioOpen(clip.Driver,clip.Driver.Length,clip.Ram,clip.Song);Bin.Require(engine!=IntPtr.Zero,"Native song measurement could not start.");
                var ram=new byte[65536];Bin.Require(DoomAudioState(engine,ram,new byte[128],new int[4])==1,"Could not inspect native song state.");
                var counts=new int[tracks];var first=new long[tracks];var kind=new int[tracks];var target=new long[tracks];for(int i=0;i<tracks;i++){first[i]=-1;target[i]=-1;}
                var pcm=new short[6400];var events=new int[512*4];int rendered=0,longest=-1;long pass=0;
                while(rendered<32000*3600){cancel.ThrowIfCancellationRequested();int n;Bin.Require(DoomAudioReadSong(engine,3200,pcm,events,512,out n)==3200&&n>=0,"The native sequence cannot be measured safely. Use Custom duration.");rendered+=3200;
                    for(int e=0;e<n;e++){int track=events[e*4+1];if(track<0||track>=tracks)continue;counts[track]++;if(first[track]<0){first[track]=events[e*4];kind[track]=events[e*4+2];}if(counts[track]==additionalLoops+1)target[track]=events[e*4];
                    }
                    if(longest<0&&first.All(t=>t>=0)){pass=first.Max();Bin.Require(pass>0,"This song has no timed music. Use Custom duration.");longest=Array.IndexOf(first,pass);if(additionalLoops==0||kind[longest]==0xf0){long total=pass*(additionalLoops+1);Bin.Require(total<=32000L*3600,"Requested loops exceed the one-hour export limit.");return new MusicExportPlan{Frames=total,PassFrames=pass,TotalPlays=additionalLoops+1,RestartEachPlay=additionalLoops>0,ReleaseTail=true};}}
                    if(longest>=0&&target[longest]>=0){long total=target[longest];Bin.Require(total>0&&total<=32000L*3600,"Requested loops exceed the one-hour export limit.");return new MusicExportPlan{Frames=total,PassFrames=pass,TotalPlays=additionalLoops+1,ReleaseTail=true};}
                    if(measuring!=null)measuring(rendered/32000.0);
                }throw new InvalidOperationException("No complete song boundary was found within one hour. Use Custom duration or shorten the source score.");
            }finally{if(engine!=IntPtr.Zero)DoomAudioClose(engine);}
        }
    }
}
