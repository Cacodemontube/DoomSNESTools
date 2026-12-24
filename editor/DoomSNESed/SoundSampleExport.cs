using System;using System.IO;using System.Linq;
namespace DoomSNESed {
 public static class SoundSampleExport {
  static short[] DecodeSample(byte[] data){Bin.Require(data!=null&&data.Length>=12,"This slot has no exportable waveform.");for(int p=3;p+9<=data.Length;p+=9)if((data[p]&1)!=0)return WavImport.Decode(Bin.Slice(data,0,p+9));throw new InvalidDataException("The sample has no complete BRR end block.");}
  public static byte[] Wave(byte[] source,NativeSound slot,int effect,SoundReplacement replacement){
   Bin.Require(source!=null&&slot!=null,"Select a sound sample first.");byte[] data=replacement==null?AudioRom.Sample(source,slot):replacement.Data;int rate=replacement!=null&&replacement.Rate>0?replacement.Rate:slot.Rate;
   if(effect>=0){int measured;NativeAudio.Render(source,NativeAudio.SoundRam(source,slot,effect,data),1,effect,.15,out measured);if(measured>0)rate=measured;}
   Bin.Require(rate>=1000&&rate<=128000,"The sample has no supported playback rate.");return WavImport.WaveFile(DecodeSample(data),rate);
  }
  internal static byte[] AddedWave(byte[] source,string resources,AddedSoundDraft entry){int rate;NativeAudio.Render(source,AddedSoundAudition.Ram(source,resources,entry),1,entry.TemplateEffect,.15,out rate);Bin.Require(rate>=1000&&rate<=128000,"The sample has no supported playback rate.");return WavImport.WaveFile(DecodeSample(entry.Data),rate);}
  public static void Write(string path,byte[] wave){Bin.Require(string.Equals(Path.GetExtension(path),".wav",StringComparison.OrdinalIgnoreCase),"Choose a .wav filename.");Bin.Require(wave!=null&&wave.Length>=44,"The selected sample is empty.");Bin.Atomic(path,wave);}
 }
}
