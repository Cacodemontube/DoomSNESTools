using System;
namespace DoomSNESed {
 internal static class MusicAudition {
  internal static byte[] Render(byte[] rom,int module,int channel,int program,int key,int patch,int transpose){
   return Render(rom,module,channel,program,key,patch,transpose,0);
  }
  internal static byte[] Render(byte[] rom,int module,int channel,int program,int key,int patch,int transpose,int sourceBank){
   var bank=MusicBank.Read(rom,module);var settings=new MusicSettings{Bank=bank.Module,Origin=bank.Origin,Song=bank.Song};
   settings.Assignments.Add(new MusicAssignment{Channel=channel,Program=program,Key=channel==9?key:-1,Patch=patch,Transpose=transpose,SourceBank=sourceBank});
   var input=new ImportedMusic{Name="Instrument audition",Seconds=1,Report=""};input.Notes.Add(new MusicNote{Start=0,End=.8,Channel=channel,Program=program,Key=channel==9?key:60,Velocity=100});
   MusicLibrary.Prepare(rom,settings);var music=MusicImport.Convert(input,"E1M1",1,0,false,settings);int rate;
   return NativeAudio.Wave(NativeAudio.Render(rom,MusicBank.PreviewRam(rom,music),0,settings.Song,1,out rate));
  }
 }
}
