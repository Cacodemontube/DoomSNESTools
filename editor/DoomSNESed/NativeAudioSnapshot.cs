using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal sealed class NativeAudioSnapshotResult {internal byte[] Image;internal Section[] Allocations,Remaining;internal int StoredBytes;}
 // Materialize recovered music with the original 107-effect tables. This is the
 // editable intermediate graph; new audio edits must precede catalog re-sealing.
 internal static class NativeAudioSnapshot {
  static void Word(List<byte> b,int v){b.Add((byte)v);b.Add((byte)(v>>8));}
  static void Pointer(byte[] b,int p,int address){Bin.W16(b,p,address);b[p+2]=GraphicsAssets.CpuBank(address);}
  static IEnumerable<ApuBlock> WithoutSoundWorkspace(ApuBlock block){
   if(block.Address>=AddedSoundPlan.End||block.Address+block.Data.Length<=AddedSoundPlan.Start){yield return block;yield break;}
   Bin.Require(block.Address==MusicTransitions.Start&&block.Data.Length==MusicTransitions.Length&&block.Data.Skip(AddedSoundPlan.Start-block.Address).Take(AddedSoundPlan.End-AddedSoundPlan.Start).All(b=>b==0),"Recovered music occupies the added-sound workspace.");
   // The transition reset includes unused zero padding. Split around the sound
   // workspace so a later catalog install does not treat it as live music data.
   yield return new ApuBlock{Address=block.Address,Data=block.Data.Take(AddedSoundPlan.Start-block.Address).ToArray()};
   yield return new ApuBlock{Address=AddedSoundPlan.End,Data=block.Data.Skip(AddedSoundPlan.End-block.Address).ToArray()};
  }
  internal static NativeAudioSnapshotResult Build(Rom source,IEnumerable<AddedSoundModule> prepared,IEnumerable<Section> reserved){
   Bin.Require(source!=null&&(source.Bytes.Length==0x200000||source.Bytes.Length==0x400000)&&prepared!=null&&reserved!=null,"Choose native audio source, complete modules and reserved space.");Bin.Require(AddedSoundCatalog.Find(source.Bytes)==null,"Normalize added sounds before restoring editable music.");
   var modules=prepared.ToArray();Bin.Require(modules.Length==48&&modules.All(m=>m!=null&&m.BeforeSounds!=null&&m.BeforeSounds.Length==65536&&m.Uploads!=null&&m.Uploads.Length>=3&&m.Uploads[m.Uploads.Length-3].Address==AddedSoundPlan.Start&&m.Uploads[m.Uploads.Length-2].Address==0x1ee2&&m.Uploads[m.Uploads.Length-1].Address==0x1eee),"Recover all48 sound modules before restoring music.");
   return Materialize(source,modules.Select(m=>new AddedSoundModule{Id=m.Id,BeforeSounds=m.BeforeSounds,Uploads=m.Uploads.Take(m.Uploads.Length-3).ToArray()}).ToArray(),reserved);
  }
  internal static NativeAudioSnapshotResult BuildNative(Rom source,IEnumerable<Section> reserved){
   Bin.Require(source!=null&&(source.Bytes.Length==0x200000||source.Bytes.Length==0x400000)&&reserved!=null,"Choose native audio source and reserved space.");Bin.Require(AddedSoundCatalog.Find(source.Bytes)==null,"Normalize added sounds before restoring editable music.");
   var modules=Enumerable.Range(0,48).Select(id=>new AddedSoundModule{Id=id,BeforeSounds=AudioRom.Module(source.Bytes,id),Uploads=AudioRom.Blocks(source.Bytes,id).ToArray()}).ToArray();return Materialize(source,modules,reserved);
  }
  static NativeAudioSnapshotResult Materialize(Rom source,AddedSoundModule[] modules,IEnumerable<Section> reserved){
   var plain=modules.Select(m=>new AddedSoundModule{Id=m.Id,Uploads=m.Uploads.SelectMany(WithoutSoundWorkspace).ToArray()}).ToArray();var uploads=AddedSoundUploads.Build(source,plain);
   var free=reserved.Select(s=>{Bin.Require(s!=null&&s.Start>=0&&s.Size>0&&s.Start<=source.Bytes.Length-s.Size&&(s.Start&65535)+s.Size<=65536,"Editable audio reservation crosses its ROM bank.");return new Section{Start=s.Start,Size=s.Size};}).OrderBy(s=>s.Start).ToList();for(int i=1;i<free.Count;i++)Bin.Require(free[i-1].Start+free[i-1].Size<=free[i].Start,"Editable audio reservations overlap.");
   var target=(byte[])source.Bytes.Clone();var allocations=new List<Section>();var shared=new Dictionary<string,int>();int used=0;Func<byte[],int> store=data=>{int address;string key=Convert.ToBase64String(data);if(shared.TryGetValue(key,out address))return address;address=GraphicsAssets.Store(target,data,free,ref used);shared.Add(key,address);allocations.Add(new Section{Start=address,Size=data.Length});return address;};
   int oldCount=AudioRom.ChunkCount(source.Bytes);var chunks=new byte[(oldCount+uploads.NewChunks.Length)*5];Buffer.BlockCopy(source.Bytes,AudioRom.ChunkAddress(source.Bytes),chunks,0,oldCount*5);foreach(var chunk in uploads.NewChunks){Pointer(chunks,chunk.Id*5,store(chunk.StoredData));Bin.W16(chunks,chunk.Id*5+3,chunk.SizeWord);}
   var lists=new List<byte>();var copies=new Dictionary<string,int>();for(int module=0;module<48;module++){var row=new List<byte>();int end=-1;foreach(var block in uploads.Modules[module]){if(block.Address!=end){if(end>=0)Word(row,65535);Word(row,block.Address);}Word(row,block.Chunk);end=block.Address+block.Data.Length;}if(end>=0)Word(row,65535);Word(row,0);string key=Convert.ToBase64String(row.ToArray());int offset;if(!copies.TryGetValue(key,out offset)){offset=lists.Count;Bin.Require(offset+row.Count<=65536,"Editable audio lists exceed one bank.");copies.Add(key,offset);lists.AddRange(row);}Bin.W16(target,RomLayout.At(target,AudioRom.Index)+module*2,offset);}
   int listAddress=store(lists.ToArray()),chunkAddress=store(chunks),oldLists=AudioRom.ListAddress(source.Bytes),oldChunks=AudioRom.ChunkAddress(source.Bytes);var roots=new Dictionary<int,int>{{oldLists,listAddress},{oldChunks,chunkAddress},{oldChunks+2,chunkAddress+2},{oldChunks+3,chunkAddress+3}};var found=new HashSet<int>();for(int p=RomLayout.At(source.Bytes,0xefdc0);p<RomLayout.At(source.Bytes,0xefe30);p++){if(source.Bytes[p]!=0xbf)continue;int old=GraphicsAssets.Address(source.Bytes,p+1),address;if(roots.TryGetValue(old,out address)){Pointer(target,p+1,address);found.Add(old);}}Bin.Require(found.Count==roots.Count,"Editable audio table operands differ.");
   WadConverter.Checksum(target);for(int module=0;module<48;module++)Bin.Require(AudioRom.Module(target,module).SequenceEqual(modules.Single(m=>m.Id==module).BeforeSounds),"Editable music snapshot changed module "+module);
   return new NativeAudioSnapshotResult{Image=target,Allocations=allocations.ToArray(),Remaining=free.ToArray(),StoredBytes=used};
  }
 }
}
