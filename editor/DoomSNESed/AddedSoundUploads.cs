using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal sealed class AddedSoundChunk {internal int Id,SizeWord;internal byte[] Data,StoredData;}
 // Assign chunk IDs before allocating any ROM bytes. Existing music/sample
 // chunks are reused; identical new overlays need only one ROM allocation.
 internal sealed class AddedSoundUploads {
  internal AddedSoundChunk[] NewChunks;internal ApuBlock[][] Modules;
  internal int NewBytes{get{return NewChunks.Sum(c=>c.Data.Length);}}
  internal int StoredBytes{get{return NewChunks.Sum(c=>c.StoredData.Length);}}
  static AddedSoundChunk Chunk(int id,byte[] data){var raw=(byte[])data.Clone();var encoded=NativeCompression.Encode(raw);var packed=new byte[encoded.Length-4];Buffer.BlockCopy(encoded,2,packed,0,2);Buffer.BlockCopy(encoded,6,packed,2,encoded.Length-6);bool compressed=packed.Length<raw.Length;var stored=compressed?packed:(byte[])raw.Clone();int size=compressed?0x8000|(packed.Length-2):raw.Length;Bin.Require(NativeCompression.DecodeMusicChunk(stored,0,size).SequenceEqual(raw),"Additional sound chunk compression changed upload bytes.");return new AddedSoundChunk{Id=id,Data=raw,StoredData=stored,SizeWord=size};}
  internal static readonly int[] OverlayCuts={AddedSoundPlan.Start,0x2300,0x2400,0x244e,0x24c8,0x2500,AddedSoundPlan.End};
  static IEnumerable<ApuBlock> Blocks(AddedSoundModule module,bool compact){for(int i=0;i<module.Uploads.Length;i++){var block=module.Uploads[i];if(compact&&i==module.Uploads.Length-3&&block.Address==AddedSoundPlan.Start&&block.Data.Length==AddedSoundPlan.End-AddedSoundPlan.Start){for(int part=0;part<OverlayCuts.Length-1;part++)yield return new ApuBlock{Address=OverlayCuts[part],Data=Bin.Slice(block.Data,OverlayCuts[part]-AddedSoundPlan.Start,OverlayCuts[part+1]-OverlayCuts[part])};}else yield return block;}}
  internal static AddedSoundUploads Build(Rom rom,AddedSoundModule[] prepared,bool compactTables=false){
   Bin.Require(rom!=null&&prepared!=null&&prepared.Length==48&&prepared.Select(m=>m==null?-1:m.Id).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,48)),"Prepare all48 distinct final sound modules.");
   int next=AudioRom.ChunkCount(rom.Bytes);var chunks=new Dictionary<string,int>();foreach(int module in Enumerable.Range(0,48))foreach(var block in AudioRom.Blocks(rom.Bytes,module)){string key=Convert.ToBase64String(block.Data);if(!chunks.ContainsKey(key))chunks[key]=block.Chunk;}
   var added=new List<AddedSoundChunk>();var modules=new ApuBlock[48][];foreach(var module in prepared){Bin.Require(module.Uploads!=null&&module.Uploads.All(b=>b!=null&&b.Data!=null&&b.Data.Length>0&&b.Data.Length<32768&&b.Address>=0x1ee0&&b.Address<=65536-b.Data.Length),"Invalid prepared sound upload.");var uploads=new List<ApuBlock>();foreach(var block in Blocks(module,compactTables)){string key=Convert.ToBase64String(block.Data);int id;if(!chunks.TryGetValue(key,out id)){Bin.Require(next<512,"Additional sound tables exceed the native512chunk limit. Reduce imported music or sound variations.");id=next++;chunks.Add(key,id);added.Add(Chunk(id,block.Data));}uploads.Add(new ApuBlock{Address=block.Address,Chunk=id,Data=(byte[])block.Data.Clone()});}modules[module.Id]=uploads.ToArray();}
   return new AddedSoundUploads{NewChunks=added.ToArray(),Modules=modules};
  }
 }
}
