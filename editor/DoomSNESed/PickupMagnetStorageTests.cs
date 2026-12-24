using System;using System.IO;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class PickupMagnetStorageTests {
  static void Check(bool value,string message){Bin.Require(value,"Attraction storage: "+message);}
  public static void Run(string path,string output){Directory.CreateDirectory(output);var rom=new Rom(path,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"editor-data"));rom.Budget=new StorageSummary();byte[] target=(byte[])rom.Bytes.Clone();int[] pointers={PickupMagnetFrameCode.Hook+1,PickupMagnetCollectCode.Hook+1};
   EngineStorage.Allocate(rom,target,new List<Section>{new Section{Start=0x1e6000,Size=4624}},PickupMagnetProgramCode.Build(0x1e0010,256,8,8,0x3fffff),EngineStorage.PickupMagnetKind,30,pointers);
   var owned=EngineStorage.Owned(target).Single(b=>b.Kind==EngineStorage.PickupMagnetKind);Check(owned.InitialAddress==0x1e6000&&owned.RequiredBank==30&&owned.Data.Length==4624&&owned.Pointers.SequenceEqual(pointers)&&rom.Budget.EngineAllocated==4624,"header/bank/pointers and exact meter bytes");var config=PickupMagnetProgramCode.Read(target,owned.InitialAddress+16);Check(config.Radius==256&&config.Types==0x3fffff,"allocated settings");byte saved=target[owned.InitialAddress+16];owned.Data[16]^=128;Check(target[owned.InitialAddress+16]==saved,"owned data is an independent copy");
   foreach(int at in new[]{0x1e6000+8,0x1e6000+10,0x1e6000+12,0x1e6000+14,0x1e6000+16+3}){var bad=(byte[])target.Clone();bad[at]^=128;Check(!EngineStorage.Owned(bad).Any(b=>b.Kind==EngineStorage.PickupMagnetKind),"bad header/code not claimed");}
   var stale=(byte[])target.Clone();stale[PickupMagnetCollectCode.Hook+1]^=1;Check(EngineStorage.Owned(stale).Single(b=>b.Kind==EngineStorage.PickupMagnetKind).Pointers.Length==0,"partially stale hooks are not live");
   // Storage-only reimport simulation: ROM validation/export acceptance is tested
   // separately. Mutating this private source snapshot avoids claiming that the
   // current application already accepts the newly introduced executable hooks.
   Buffer.BlockCopy(target,0,rom.Bytes,0,target.Length);rom.EngineBlocks.Clear();rom.Budget=new StorageSummary();byte[] edited=(byte[])target.Clone();EngineStorage.Allocate(rom,edited,new List<Section>(),PickupMagnetProgramCode.Build(0x1e0010,128,2,10,1),EngineStorage.PickupMagnetKind,30,pointers);
   var blob=rom.EngineBlocks.Single();Check(blob.InitialAddress==0x1e6000&&rom.Budget.EngineAllocated==4624,"existing allocation reused without free space");Check(PickupMagnetProgramCode.Read(edited,0x1e6010).Speed==2,"edited program rebuilt at existing address");byte[] data=blob.Data;byte[] relocated=(byte[])edited.Clone();for(int i=0;i<4624;i++)relocated[0x1e6000+i]=255;blob.Relocate(rom,relocated,0x1e8000);Check(Object.ReferenceEquals(data,blob.Data),"relocation preserves compactor data reference");var moved=EngineStorage.Owned(relocated).Single(b=>b.Kind==EngineStorage.PickupMagnetKind);Check(moved.InitialAddress==0x1e8000&&moved.Pointers.Length==2&&PickupMagnetProgramCode.Read(relocated,0x1e8010).Types==1,"all internal and external references relocated");File.WriteAllBytes(Path.Combine(output,"magnet-owned-private-runtime-only.sfc"),relocated);
   File.WriteAllText(Path.Combine(output,"storage-results.txt"),"PASS4624-byte owned allocation/meter, bank30, code/header refusal, stale-hook detection, no-space edit reuse and reference-preserving relocation of both native hooks and internal program. Storage-only private fixture; application ROM/DSE acceptance remains pending.\r\n");
  }
 }
}
