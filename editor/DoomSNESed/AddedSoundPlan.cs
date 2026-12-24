using System;using System.Linq;using System.Collections.Generic;using System.Security.Cryptography;
namespace DoomSNESed {
 // Authoring/export foundation, not installed until the ROM owner and module
 // transition paths can preserve these tables. Never infer free RAM from FFs.
 public class AddedSoundDraft {public string Name;public int TemplateEffect=25;public byte[] Data;}
 internal sealed class AddedSoundPlan {
  internal const int FirstEffect=107,FirstWave=243,FirstInstrument=100,Maximum=13,Start=0x22cc,End=0x25c4;
  readonly byte[] expected,overlay,turbo;readonly AddedSoundDraft[] sounds;
  internal int Count{get{return sounds.Length;}}
  internal int TableBytes{get{return End-Start+4;}}
  internal int SampleBytes{get{return sounds.Sum(s=>s.Data.Length);}}
  internal byte[][] Samples{get{return sounds.Select(s=>(byte[])s.Data.Clone()).ToArray();}}
  static byte[] Hash(byte[] bytes){using(var sha=SHA256.Create())return sha.ComputeHash(bytes);}
  internal static AddedSoundPlan Build(Rom rom,byte[] module,IEnumerable<AddedSoundDraft> entries){
   Bin.Require(rom!=null&&!RomLayout.SourceBuilt(rom.Bytes)&&module!=null&&module.Length==65536&&entries!=null,"Choose a supported retail-layout ROM and complete SPC module.");
   var input=entries.ToArray();AddedSoundValidation.Entries(input);
   // This candidate has no ownership marker yet: refuse any uploaded data in
   // its extent. A future exporter must additionally establish runtime ownership.
   foreach(int bank in Enumerable.Range(0,48))foreach(var b in AudioRom.Blocks(rom.Bytes,bank))Bin.Require(b.Address>=End||b.Address+b.Data.Length<=Start,"Sound extension tables overlap an uploaded source module.");
   Bin.Require(module.Skip(Start).Take(End-Start).All(b=>b==0),"Final music module already occupies the additional sound table area.");
   var originalTurbo=NativeCompression.Decode(rom.Bytes,AudioRom.TurboAddress(rom.Bytes));Bin.Require(originalTurbo.Length==FirstEffect*6,"Additional sound plan requires the original107-entry turbo table.");
   int effects=Bin.U16(module,0x1eee),instruments=Bin.U16(module,0x1ee2);Bin.Require(effects>=0x1ee0&&effects+214<=Start&&instruments>=0x1ee0&&instruments+256<=Start,"Sound/instrument source directories are not in the supported lower table area.");
   var data=new byte[End-Start];Buffer.BlockCopy(module,effects,data,0x2300-Start,214);Buffer.BlockCopy(module,instruments,data,0x2400-Start,256);
   for(int i=0;i<input.Length;i++){var s=input[i];int script=Bin.U16(module,effects+s.TemplateEffect*2);Bin.Require(script>=0x2908&&script+9<=AudioRom.BlastStart&&module[script]==1&&module[script+1]<100&&module[script+8]==255,"Choose a native single-note sound template.");int patch=Bin.U16(module,instruments+module[script+1]*2);Bin.Require(patch>=0x2908&&patch+6<=AudioRom.BlastStart,"Sound template instrument escapes its native data bank.");int targetScript=0x2500+i*9,targetPatch=0x2575+i*6;Buffer.BlockCopy(module,script,data,targetScript-Start,9);data[targetScript+1-Start]=(byte)(FirstInstrument+i);Buffer.BlockCopy(module,patch,data,targetPatch-Start,6);data[targetPatch+2-Start]=(byte)(FirstWave+i);Bin.W16(data,0x2300+(FirstEffect+i)*2-Start,targetScript);Bin.W16(data,0x2400+(FirstInstrument+i)*2-Start,targetPatch);Bin.W16(data,0x1f00+(FirstWave+i)*4-Start,AudioRom.BlastStart+3);Bin.W16(data,0x1f02+(FirstWave+i)*4-Start,AudioRom.BlastStart+3);}
   return new AddedSoundPlan(module,data,originalTurbo,input);
  }
  AddedSoundPlan(byte[] module,byte[] data,byte[] originalTurbo,AddedSoundDraft[] input){expected=Hash(module);overlay=data;turbo=(byte[])originalTurbo.Clone();sounds=input.Select(s=>new AddedSoundDraft{Name=s.Name,TemplateEffect=s.TemplateEffect,Data=(byte[])s.Data.Clone()}).ToArray();}
  internal byte[] Apply(byte[] finalModule){Bin.Require(finalModule!=null&&finalModule.Length==65536&&Hash(finalModule).SequenceEqual(expected),"Sound tables were prepared for a different music module. Rebuild the per-module overlay after music imports.");var ram=(byte[])finalModule.Clone();Buffer.BlockCopy(overlay,0,ram,Start,overlay.Length);Bin.W16(ram,0x1eee,0x2300);Bin.W16(ram,0x1ee2,0x2400);return ram;}
  internal ApuBlock[] Uploads(byte[] finalModule){var ram=Apply(finalModule);return new[]{new ApuBlock{Address=Start,Data=(byte[])overlay.Clone()},new ApuBlock{Address=0x1ee2,Data=Bin.Slice(ram,0x1ee2,2)},new ApuBlock{Address=0x1eee,Data=Bin.Slice(ram,0x1eee,2)}};}
  internal byte[] Preview(byte[] finalModule,int index){Bin.Require(index>=0&&index<Count,"Choose an additional sound slot.");var ram=Apply(finalModule);Buffer.BlockCopy(sounds[index].Data,0,ram,AudioRom.BlastStart,sounds[index].Data.Length);return ram;}
  internal byte[] TurboTable(int[] romAddresses){Bin.Require(romAddresses!=null&&romAddresses.Length==Count&&romAddresses.All(p=>p>=0&&p<0x200000),"Reserve one native ROM sample extent per added sound.");var result=new byte[(FirstEffect+Count)*6];Buffer.BlockCopy(turbo,0,result,0,turbo.Length);for(int i=0;i<Count;i++){int p=(FirstEffect+i)*6,address=romAddresses[i];Bin.Require(address<=0x200000-sounds[i].Data.Length&&(address&65535)+sounds[i].Data.Length<=65536,"Added sample crosses its ROM bank.");result[p]=(byte)(FirstWave+i);Bin.W16(result,p+1,address);result[p+3]=GraphicsAssets.CpuBank(address);Bin.W16(result,p+4,sounds[i].Data.Length);}return result;}
 }
}
