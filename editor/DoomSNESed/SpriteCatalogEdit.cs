using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Reserve header growth before writing any new columns. This lets the media
 // packer see a complete old graph, and keeps shared header edits per frame.
 internal sealed class SpriteCatalogEdit {
  internal readonly byte[][] Headers;int address;readonly int capacity;readonly bool inPlace;
  SpriteCatalogEdit(byte[][] headers,int destination,int bytes,bool same=false){Headers=headers;address=destination;capacity=bytes;inPlace=same;}
  static void Resize(byte[][] headers,IEnumerable<GraphicReplacement> changes){foreach(var change in changes.Where(a=>a.Screen==0&&a.Sprite)){var old=headers[change.Id];if(old[0]==(byte)change.Height&&old[1]==change.Width)continue;var resized=new byte[2+change.Width*3];resized[0]=(byte)change.Height;resized[1]=(byte)change.Width;for(int x=0;x<change.Width;x++)Buffer.BlockCopy(old,2+Math.Min(x,old[1]-1)*3,resized,2+x*3,3);headers[change.Id]=resized;}}
  internal int PendingSize {get{return inPlace?0:capacity;}}
  internal void ReleaseReservation(List<Section> free){if(!inPlace)free.Add(new Section{Start=address,Size=capacity});}
  internal void RebaseReservation(byte[] target,List<Section> free){if(inPlace){address=SpriteCatalogHooks.FindDirectory(target).Address-48;return;}var span=free.Where(s=>s.Start>=0&&s.Start<0x200000&&s.Size>=capacity&&(s.Start&65535)+capacity<=65536).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Packed sprite header reservation is missing.");address=span.Start;span.Start+=capacity;span.Size-=capacity;}
  internal static SpriteCatalogEdit Prepare(Rom rom,byte[] target,List<Section> free,IEnumerable<GraphicReplacement> changes){
   var current=SpriteCatalogHooks.FindDirectory(target);if(current==null||!changes.Any(a=>a.Screen==0&&a.Sprite))return null;
   var headers=current.Headers;Resize(headers,changes);var edited=new HashSet<int>(changes.Where(a=>a.Screen==0&&a.Sprite).Select(a=>a.Id));
   int size=48+current.Count*2+headers.Where((h,i)=>!edited.Contains(i)).GroupBy(h=>Convert.ToBase64String(h)).Sum(g=>g.First().Length)+edited.Sum(i=>headers[i].Length);
   if(size<=current.Length+48)return new SpriteCatalogEdit(headers,current.Address-48,current.Length+48,true);
   Func<Section,bool> fits=s=>s.Start>=0&&s.Start<0x200000&&s.Size>=size&&(s.Start&65535)+size<=65536;
   if(!free.Any(fits)){bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{size},new[]{-1}),"Sprite header edits need "+size+" bytes in a native ROM bank. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}}
   var span=free.Where(fits).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Sprite header edits do not fit a native ROM bank.");int destination=span.Start;span.Start+=size;span.Size-=size;
   current=SpriteCatalogHooks.FindDirectory(target);headers=current.Headers;Resize(headers,changes);return new SpriteCatalogEdit(headers,destination,size);
  }
  internal void Commit(Rom rom,byte[] target,List<Section> free){
   var previous=SpriteCatalogHooks.FindDirectory(target);Bin.Require(previous!=null,"Sprite directory disappeared during artwork editing.");byte[] data;try{data=SpriteCatalogFormat.Build(address,Headers);}catch(System.IO.InvalidDataException ex){throw new System.IO.InvalidDataException(ex.Message+" Edit reservation "+address.ToString("X6")+"+"+capacity+", current "+(previous.Address-48).ToString("X6")+"+"+(previous.Length+48)+", in-place="+inPlace+".",ex);}Bin.Require(data.Length<=capacity,"Sprite header edit exceeds its reservation.");var next=SpriteCatalogFormat.Read(data,address);var renderer=RendererAllocation.Find(target);var staged=(byte[])target.Clone();int oldAddress=previous.Address-48,oldSize=previous.Length+48;
   Bin.Require(address==oldAddress&&capacity==oldSize||address+capacity<=oldAddress||oldAddress+oldSize<=address,"Sprite edit reservation overlaps the live directory.");
   for(int p=oldAddress;p<oldAddress+oldSize;p++)staged[p]=255;for(int p=address;p<address+capacity;p++)staged[p]=255;Buffer.BlockCopy(data,0,staged,address,data.Length);SpriteCatalogHooks.Point(staged,next);RendererAllocation.RetargetSprites(staged,renderer);Bin.Require(SpriteCatalogHooks.FindDirectory(staged)!=null,"Edited sprite directory did not validate.");
   Buffer.BlockCopy(staged,0,target,0,target.Length);if(address!=oldAddress)free.Add(new Section{Start=oldAddress,Size=oldSize});if(data.Length<capacity)free.Add(new Section{Start=address+data.Length,Size=capacity-data.Length});
   rom.EngineBlocks.RemoveAll(b=>b.Kind==SpriteCatalogFormat.Kind);rom.EngineBlocks.Add(SpriteCatalogHooks.Blob(target,next));EngineStorage.AccountRetained(rom,target);
  }
 }
}



