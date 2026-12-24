using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal static class AddedSoundProtection {
  internal static Section[] Ranges(byte[] source){var catalog=AddedSoundCatalog.Find(source);if(catalog==null)return new Section[0];var ranges=new List<Section>();Action<int,int> add=(p,n)=>{Bin.Require(p>=0&&n>0&&p<=source.Length-n,"Added sound backing allocation exceeds the ROM.");ranges.Add(new Section{Start=p,Size=n});};foreach(var e in catalog.Extents)add(e.Address,e.Length);int anchor=AudioRom.TurboAddress(source)-AddedSoundCatalog.Prefix,manifest=Bin.U16(source,anchor+12)|(Bin.U16(source,anchor+14)<<16),length=Bin.U16(source,anchor+16)|(Bin.U16(source,anchor+18)<<16);add(manifest,length);
   // Original tables/payloads remain reachable through catalog restore patches.
   // Preserve them too, so reopening/reexport can normalize the audio safely.
   var original=catalog.RestorePointers(source);int lists=AudioRom.ListAddress(original),chunks=AudioRom.ChunkAddress(original),count=AudioRom.ChunkCount(original),turbo=AudioRom.TurboAddress(original);add(lists,AudioRom.ListEnd(original)-lists);add(chunks,count*5);add(turbo,NativeCompression.EncodedSize(original,turbo));for(int id=0;id<count;id++){int entry=chunks+id*5,size=Bin.U16(original,entry+3),bytes=(size&0x8000)!=0?(size&32767)+2:size;if(bytes>0)add(GraphicsAssets.Address(original,entry),bytes);}var table=NativeCompression.Decode(original,turbo);for(int effect=0;effect<107;effect++)if(table[effect*6]!=0)add(GraphicsAssets.Address(table,effect*6+1),Bin.U16(table,effect*6+4));return ranges.GroupBy(e=>e.Start+":"+e.Size).Select(g=>g.First()).OrderBy(e=>e.Start).ToArray();
  }
  internal static void Protect(byte[] source,IEnumerable<Section> sections){var ranges=Ranges(source);foreach(var s in sections){Bin.Require(s!=null&&s.Start>=0&&s.Size>=0&&s.Start<=source.Length-s.Size,"Invalid mutable map allocation.");int limit=s.Start+s.Size;foreach(var e in ranges)if(s.Start<e.Start+e.Size&&e.Start<limit)limit=Math.Min(limit,Math.Max(s.Start,e.Start));s.Size=limit-s.Start;}}
 }
}
