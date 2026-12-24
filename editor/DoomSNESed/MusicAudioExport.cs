using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
namespace DoomSNESed {
    public sealed class NativeMusicClip {
        public byte[] Driver,Ram;public int Song;public string Name;public double SuggestedSeconds;
        public static NativeMusicClip Create(Rom rom,string map,MusicReplacement change){var clip=new NativeMusicClip{Driver=NativeMusicGate.Driver(rom.Bytes),Name=map};if(change==null){int entry=MusicTargets.Read(rom.Bytes,map);clip.Ram=AudioRom.Module(rom.Bytes,entry>>8);clip.Song=entry&255;clip.SuggestedSeconds=120;}else{clip.Ram=MusicBank.PreviewRam(rom.Bytes,change);clip.Song=change.Stock==null?(change.Settings??new MusicSettings()).Song:MusicTargets.Read(rom.Bytes,change.Stock.SourceMap)&255;clip.Name=change.Name;clip.SuggestedSeconds=Math.Max(.1,change.Seconds);}return clip;}
    }
    public static class MusicAudioExport {
        [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr DoomAudioOpen(byte[] driver,int length,byte[] ram,int song);
        [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAudioRead(IntPtr h,int frames,[Out]short[] pcm,[Out]int[] levels,int capacity);
        [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern void DoomAudioClose(IntPtr h);
#if TOOLS_UNIX
        [DllImport("DoomSNESMp3.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]
#else
        [DllImport("DoomSNESMp3.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)]
#endif
        static extern int DoomMp3Open(string path,int rate,int bitrate,out IntPtr session);
        [DllImport("DoomSNESMp3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomMp3Write(IntPtr session,short[] pcm,int frames);
        [DllImport("DoomSNESMp3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomMp3Finish(IntPtr session);
        [DllImport("DoomSNESMp3.dll",CallingConvention=CallingConvention.Cdecl)]static extern void DoomMp3Abort(IntPtr session);
#if TOOLS_UNIX
        static void Check(int hr){
            if(hr<0)throw new InvalidOperationException(hr==-1?"MP3 export requires the LAME shared library. WAV export remains available.":"MP3 export failed. Check output access and available storage.");
        }
#else
        static void Check(int hr){if(hr<0)throw new InvalidOperationException("Windows MP3 encoding failed (0x"+unchecked((uint)hr).ToString("X8")+"). "+Marshal.GetExceptionForHR(hr).Message);}
#endif
        [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAudioCommand(IntPtr h,int command,int parameter);
        // Call synchronously on one worker thread; the MP3 COM session is local
        // to that thread. The UI never waits for a song-sized allocation.
        public static void Write(NativeMusicClip clip,string path,double seconds,bool mp3,CancellationToken cancel,Action<double> progress){Write(clip,path,MusicExportPlan.Custom(seconds),mp3,cancel,progress);}
        public static void Write(NativeMusicClip clip,string path,MusicExportPlan plan,bool mp3,CancellationToken cancel,Action<double> progress){
            if(clip==null||clip.Driver==null||clip.Driver.Length!=6112||clip.Ram==null||clip.Ram.Length!=65536||clip.Song<0||clip.Song>106)throw new ArgumentException("Choose a native music track.");
            if(plan==null||plan.Frames<1||plan.Frames>32000L*3600||plan.PassFrames<1||plan.TotalPlays<1||plan.TotalPlays>4)throw new ArgumentException("Invalid music export plan.");
            string full=Path.GetFullPath(path);if(!string.Equals(Path.GetExtension(full),mp3?".mp3":".wav",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Choose a "+(mp3?".mp3":".wav")+" filename.");
            string temporary=Path.Combine(Path.GetDirectoryName(full),"."+Path.GetFileNameWithoutExtension(full)+"-"+Guid.NewGuid().ToString("N")+(mp3?".mp3":".wav"));
            IntPtr engine=IntPtr.Zero,encoder=IntPtr.Zero;FileStream file=null;BinaryWriter writer=null;bool committed=false;
            try{
                cancel.ThrowIfCancellationRequested();engine=DoomAudioOpen(clip.Driver,clip.Driver.Length,clip.Ram,clip.Song);Bin.Require(engine!=IntPtr.Zero,"Native SPC export could not start.");
                long frames=plan.Frames;
                if(mp3)Check(DoomMp3Open(temporary,32000,192000,out encoder));else{file=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None);writer=new BinaryWriter(file);writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write((uint)36);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((ushort)1);writer.Write((ushort)2);writer.Write(32000);writer.Write(128000);writer.Write((ushort)4);writer.Write((ushort)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write((uint)0);}
                var pcm=new short[3200*2];var raw=new byte[3200*4];long done=0,outputFrames=0;
                Action<int> write=delegate(int count){if(mp3)Check(DoomMp3Write(encoder,pcm,count));else{Buffer.BlockCopy(pcm,0,raw,0,count*4);writer.Write(raw,0,count*4);}outputFrames+=count;};
                while(done<frames){cancel.ThrowIfCancellationRequested();if(plan.RestartEachPlay&&done>0&&done%plan.PassFrames==0){DoomAudioClose(engine);engine=IntPtr.Zero;engine=DoomAudioOpen(clip.Driver,clip.Driver.Length,clip.Ram,clip.Song);Bin.Require(engine!=IntPtr.Zero,"Native song replay could not start.");}long remaining=frames-done;if(plan.RestartEachPlay)remaining=Math.Min(remaining,plan.PassFrames-done%plan.PassFrames);int count=(int)Math.Min(3200,remaining);Bin.Require(DoomAudioRead(engine,count,pcm,null,0)==count,"Native music export stopped.");write(count);done+=count;if(progress!=null)progress((double)done/frames*(plan.ReleaseTail?.98:1));}
                if(plan.ReleaseTail){Bin.Require(DoomAudioCommand(engine,26,0)==1,"Native song release failed.");int quiet=0;for(int tail=0;tail<300;tail++){cancel.ThrowIfCancellationRequested();const int count=320;Bin.Require(DoomAudioRead(engine,count,pcm,null,0)==count,"Native music release stopped.");write(count);int peak=0;for(int i=0;i<count*2;i++)peak=Math.Max(peak,Math.Abs((int)pcm[i]));quiet=peak<=2?quiet+1:0;if(quiet>=20)break;}}
                cancel.ThrowIfCancellationRequested();if(mp3){var finish=encoder;encoder=IntPtr.Zero;Check(DoomMp3Finish(finish));}else{writer.Flush();file.Position=4;writer.Write((uint)(36+outputFrames*4));file.Position=40;writer.Write((uint)(outputFrames*4));writer.Flush();file.Flush(true);writer.Dispose();writer=null;file=null;}
                if(progress!=null)progress(1);cancel.ThrowIfCancellationRequested();if(File.Exists(full))File.Replace(temporary,full,null);else File.Move(temporary,full);committed=true;
            }finally{if(encoder!=IntPtr.Zero)DoomMp3Abort(encoder);if(engine!=IntPtr.Zero)DoomAudioClose(engine);if(writer!=null)writer.Dispose();else if(file!=null)file.Dispose();if(!committed&&File.Exists(temporary))File.Delete(temporary);}
        }
    }
}
