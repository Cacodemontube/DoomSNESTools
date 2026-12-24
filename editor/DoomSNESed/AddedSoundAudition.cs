using System;
using System.Linq;
using System.Threading;
namespace DoomSNESed {
 internal static class AddedSoundAudition {
  internal static byte[] Ram(byte[] source,string resources,AddedSoundDraft entry){
   AddedSoundValidation.Entries(new[]{entry});
   var slot=AudioRom.Sounds(source,resources).FirstOrDefault(s=>s.Effects.Contains(entry.TemplateEffect));
   Bin.Require(slot!=null,"This sound template has no previewable waveform.");
   var ram=AudioRom.Module(source,0);
   // A new sample may exceed a resident template's original allocation. Keep
   // its preview in the streamed buffer rather than overwriting resident data.
   Buffer.BlockCopy(entry.Data,0,ram,AudioRom.BlastStart,entry.Data.Length);
   Bin.W16(ram,0x1f00+slot.Wave*4,AudioRom.BlastStart+3);
   Bin.W16(ram,0x1f02+slot.Wave*4,AudioRom.BlastStart+3);
   return ram;
  }
  internal static byte[] Wave(byte[] source,string resources,AddedSoundDraft entry){int rate;return NativeAudio.Wave(NativeAudio.Render(source,Ram(source,resources,entry),1,entry.TemplateEffect,1,out rate));}
  internal static SoundReplacement Import(Rom source,string path,int template,bool fit,bool preservePitch,CancellationToken cancel=default(CancellationToken)){cancel.ThrowIfCancellationRequested();
   Bin.Require(source!=null&&template>=0&&template<107,"Choose a native sound template.");
   int rate=11025;
   if(preservePitch){
    var slot=AudioRom.Sounds(source.Bytes,source.Resources).FirstOrDefault(s=>s.Effects.Contains(template));
    Bin.Require(slot!=null,"This sound template has no measurable waveform.");
    NativeAudio.Render(source.Bytes,NativeAudio.SoundRam(source.Bytes,slot,template,null),1,template,.15,out rate);
    Bin.Require(rate>=1000&&rate<=128000,"The template did not provide a usable playback rate. Disable pitch preservation to encode at 11025 Hz.");
   }
   var result=WavImport.Convert(path,new NativeSound{Turbo=true,Bytes=3321},true,true,fit,false,rate,cancel);
   result.Report+=preservePitch?" Pitch compensated for native template "+template+" at "+rate+" Hz.":" Native template pitch retained; encoded at 11025 Hz.";
   return result;
  }
 }
}
