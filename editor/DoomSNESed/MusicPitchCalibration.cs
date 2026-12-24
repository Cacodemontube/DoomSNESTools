using System;using System.Linq;using System.Collections.Generic;using System.Runtime.InteropServices;
namespace DoomSNESed {
 public static class MusicPitchCalibration {
  [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr DoomAudioOpen(byte[] driver,int length,byte[] ram,int song);
  [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAudioRead(IntPtr session,int frames,[Out]short[] pcm,[Out]int[] levels,int capacity);
  [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern int DoomAudioState(IntPtr session,[Out]byte[] ram,[Out]byte[] dsp,[Out]int[] registers);
  [DllImport("DoomSNESAudio.dll",CallingConvention=CallingConvention.Cdecl)]static extern void DoomAudioClose(IntPtr session);
  public static string Id(int patch,int key){return patch+":"+key;}
  public static int NoteKey(MusicNote note,int patch,int transpose){var raw=new MusicNote{Channel=note.Channel,Program=note.Program,Key=note.UnbentKey>=0?note.UnbentKey:note.Key};return Math.Max(0,Math.Min(127,NativeVoicing.Pitch(raw,patch)+transpose));}
  public static void Prepare(byte[] rom,ImportedMusic input,MusicSettings settings){
   settings.BendPitches=new Dictionary<string,int>();if(input.PitchBends==null||input.PitchBends.Count==0)return;var channels=new HashSet<int>(input.PitchBends.Select(b=>b.Channel));byte[] driver=NativeMusicGate.Driver(rom);
   foreach(var note in input.Notes.Where(n=>channels.Contains(n.Channel)&&!MusicBank.Muted(settings,n))){
    var assignment=settings.Assignments.FirstOrDefault(a=>a.Channel==note.Channel&&a.Program==note.Program&&(a.Key<0||a.Key==note.Key));int patch=assignment!=null?assignment.Patch:note.Channel==9?(note.Key==35||note.Key==36?46:note.Key==38||note.Key==40?42:note.Key==42||note.Key==44||note.Key==46?47:41):note.Program>=32&&note.Program<40?45:44;
    int key=NoteKey(note,patch,assignment==null?0:assignment.Transpose);Bin.Require(settings.PatchAliases==null||assignment!=null,"Assign every source part before mixing bank-local samples.");if(assignment!=null)patch=MusicVariantPacking.Patch(settings,assignment);string id=Id(patch,key);if(settings.BendPitches.ContainsKey(id))continue;
    int p=settings.Origin+3;byte[] sequence={1,(byte)p,(byte)(p>>8),0xe9,0xf8,0xf3,0x80,0xe6,0xed,0xff,0xfa,255,0xf5,(byte)patch,0xf2,64,0xef,(byte)key,100,0xe8,0xf0};var music=new MusicReplacement{Settings=settings,Sequence=sequence};IntPtr session=DoomAudioOpen(driver,driver.Length,MusicBank.PreviewRam(rom,music),settings.Song);Bin.Require(session!=IntPtr.Zero,"Could not calibrate native pitch for sample "+patch+".");
    try{int pitch=0;for(int attempt=0;attempt<10&&pitch==0;attempt++){var pcm=new short[3200];Bin.Require(DoomAudioRead(session,1600,pcm,null,0)==1600,"Native pitch calibration render failed.");var ram=new byte[65536];var dsp=new byte[128];var registers=new int[4];Bin.Require(DoomAudioState(session,ram,dsp,registers)==1,"Native pitch calibration snapshot failed.");int owner=ram[0x627];if(owner<128)pitch=Bin.U16(dsp,(owner&7)*16+2)&16383;}Bin.Require(pitch>0,"Sample "+patch+" note "+key+" has no usable native pitch.");settings.BendPitches.Add(id,pitch);}finally{DoomAudioClose(session);}
   }
  }
 }
}

