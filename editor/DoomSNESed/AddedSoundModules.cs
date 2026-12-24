using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Prepare uploads from final music blocks, then append sound tables LAST.
 // The future ROM installer must store/deduplicate these blocks and establish
 // ownership. This class writes neither ROM bytes nor source/project objects.
 internal sealed class AddedSoundModule {
  internal int Id;internal ApuBlock[] Uploads;internal byte[] BeforeSounds,FinalRam;
 }
 internal static class AddedSoundModules {
  static ApuBlock Copy(ApuBlock b){Bin.Require(b!=null&&b.Data!=null&&b.Data.Length>0&&b.Address>=0x1ee0&&b.Address<=65536-b.Data.Length,"Invalid final audio upload block.");return new ApuBlock{Address=b.Address,Chunk=b.Chunk,Data=(byte[])b.Data.Clone()};}
  internal static void Upload(byte[] ram,IEnumerable<ApuBlock> blocks){Bin.Require(ram!=null&&ram.Length==65536&&blocks!=null,"Choose complete SPC RAM and uploads.");var checkedBlocks=blocks.Select(Copy).ToArray();foreach(var b in checkedBlocks)Buffer.BlockCopy(b.Data,0,ram,b.Address,b.Data.Length);}
  internal static AddedSoundModule[] Prepare(Rom rom,IEnumerable<AddedSoundDraft> sounds,IDictionary<int,List<ApuBlock>> finalMusic=null){
   Bin.Require(rom!=null&&sounds!=null&&(finalMusic==null||finalMusic.Keys.All(k=>k>=0&&k<48)),"Invalid sound module preparation.");var entries=sounds.ToArray();var original=new ApuBlock[48][];for(int module=0;module<48;module++){List<ApuBlock> replacement;var blocks=finalMusic!=null&&finalMusic.TryGetValue(module,out replacement)?replacement:AudioRom.Blocks(rom.Bytes,module);Bin.Require(blocks!=null,"Final music upload list is missing.");original[module]=blocks.Select(Copy).ToArray();}
   var common=new byte[65536];Upload(common,original[0]);var baseline=new ApuBlock{Address=MusicTransitions.Start,Data=Bin.Slice(common,MusicTransitions.Start,MusicTransitions.Length)};var result=new AddedSoundModule[48];
   for(int module=0;module<48;module++){var uploads=new List<ApuBlock>();if(module!=0)uploads.Add(Copy(baseline));uploads.AddRange(original[module].Select(Copy));var nominal=module==0?new byte[65536]:(byte[])common.Clone();Upload(nominal,uploads);var plan=AddedSoundPlan.Build(rom,nominal,entries);uploads.AddRange(plan.Uploads(nominal));result[module]=new AddedSoundModule{Id=module,Uploads=uploads.ToArray(),BeforeSounds=nominal,FinalRam=plan.Apply(nominal)};}
   return result;
  }
 }
}
