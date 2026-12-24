// Standalone release smoke harness. Compile into a private copy of the tools
// with /main:ReleaseChecks. Never distribute this test entry point.
using System;
using System.IO;
using System.Linq;
using System.Threading;
using DoomSNESed;
class ReleaseChecks {
    static void Check(bool ok,string detail) {if(!ok)throw new Exception(detail);}
    [MTAThread] public static int Main(string[] args) {
        try {
            var root=AppDomain.CurrentDomain.BaseDirectory;
            var resources=Path.Combine(root,"editor-data");
            var rom=new Rom(args[0],resources);
            string dest=Path.GetFullPath(args[1]);
            Directory.CreateDirectory(dest);
            Console.WriteLine("Pointer bits "+IntPtr.Size*8);
            var clip=NativeMusicClip.Create(rom,"E1M1",null);
            int pitch;
            var pcm=NativeAudio.Render(rom.Bytes,clip.Ram,0,clip.Song,1.0,out pitch);
            Check(pcm.Length==64000 && pcm.Max()>100 && pitch>0,"incorrect SPC playback");
            Console.WriteLine("PCM "+pcm.Length+" peak "+pcm.Max()+" pitch "+pitch);
            string wave=Path.Combine(dest,"sound export.wav"),mp3=Path.Combine(dest,"music export.mp3");
            MusicAudioExport.Write(clip,wave,1,false,CancellationToken.None,null);
            Check(new FileInfo(wave).Length==128044,"invalid WAV length");
            MusicAudioExport.Write(clip,mp3,1,true,CancellationToken.None,null);
            Check(new FileInfo(mp3).Length>20000,"empty MP3");
            Console.WriteLine("MP3 "+new FileInfo(mp3).Length+" WAV "+new FileInfo(wave).Length);
#if TOOLS_UNIX
            if(Environment.GetEnvironmentVariable("SDL_AUDIODRIVER")!="dummy")throw new Exception("Test requires a dummy audio device");
            using(var player=new SoundPlayer(new MemoryStream(File.ReadAllBytes(wave)))){
                player.Play();Thread.Sleep(130);player.Stop();
                player.PlayLooping();Thread.Sleep(250);player.Stop();
            }
            Console.WriteLine("Sample playback OK");
            for(int i=0;i<3;i++)using(var spc=new SpcPreviewPlayer(true)){
                var play=spc.Play(clip.Driver,clip.Ram,clip.Song,0.64,null);
                if(i==1){Thread.Sleep(120);spc.Stop();try{play.Wait();}catch(AggregateException x){if(!(x.GetBaseException() is OperationCanceledException))throw;}}
                else Check(play.Wait(20000) && spc.Levels.Max()>0,"streaming audio test timed out or silent");
            }
            Console.WriteLine("Stream play, cancel and restart OK");
            var file=MusicImport.Read(args[2]);
            using(var midi=new MidiPreview()){
                bool began=false;
                Check(midi.Play(file,0.6,null,delegate{began=true;}).Wait(30000)&&began,"MIDI audition");
            }
            Console.WriteLine("MIDI audition OK");
#endif
            var opts=DoomWadMapExport.Defaults(rom);
            foreach(var m in opts.Maps)m.Include=m.Slot==0;
            var wad=DoomWadExport.Build(rom,opts,null);
            DoomWadExport.Validate(wad.Data,new[]{"E1M1"});
            File.WriteAllBytes(Path.Combine(dest,"rebuilt.wad"),wad.Data);
            Console.WriteLine("PWAD re-export OK "+wad.Data.Length);
            // Exercise the same project document from both program entry points.
            // A fourth argument optionally supplies a project from another host.
            var path=Path.Combine(dest,"release-check.sntproj");
            var document=new ToolsProject{BaseRomSha256=rom.SourceHash,BaseRomPath=rom.PathName};
            document.CaptureNative(rom);
            document.EmbedWad(Path.Combine(dest,"rebuilt.wad"));
            document.Save(path);
            var imported=ToolsProject.Read(args.Length>3?args[3]:path);
            var native=imported.OpenNative(args[0],resources);
            Check(native.Project.Maps.Count()==rom.Project.Maps.Count(),"native map count changed");
            var resolved=imported.ResolveWad(Path.Combine(dest,"cache"));
            DoomWadExport.Validate(File.ReadAllBytes(resolved),new[]{"E1M1"});
            imported.CaptureNative(native);
            imported.SelectedSlot=1;
            imported.Save(path);
            var reopened=ToolsProject.Read(path);
            Check(reopened.SelectedSlot==1 && reopened.MatchesRom(args[0]),"shared project round trip");
            Console.WriteLine("Shared project OK "+new FileInfo(path).Length);
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
