using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal static class SpriteProjectExport {
  internal static void ValidateProject(Rom rom){rom.CustomSpriteColumnsPending=false;var draft=rom.Project.CustomSprites;if(draft!=null){draft.Validate();Bin.Require(!RomLayout.SourceBuilt(rom.Bytes),"New sprite directories are not mapped for this relocated DoomFX engine.");Bin.Require((rom.Project.Graphics??new List<GraphicReplacement>()).All(g=>g!=null&&(g.Screen!=0||!g.Sprite||g.Id>=0&&g.Id<draft.Count)),"Staged sprite artwork references a frame outside this project.");}if(rom.Project.ActorDraft!=null)rom.Project.ActorDraft.SpriteCount=draft==null?0:draft.Count;}
  static int BlankColumn(byte[] bytes,NativeGraphic[] sprites){foreach(var image in sprites.Take(232)){var pixels=GraphicsAssets.Decode(bytes,image);for(int x=0;x<image.Width;x++)if(Enumerable.Range(0,image.Height).All(y=>pixels[y*image.Width+x]==0))return GraphicsAssets.Address(bytes,image.Header+2+x*3);}throw new System.IO.InvalidDataException("No native transparent sprite strip is available.");}
  static byte[] BlankHeader(int width,int height,int pointer){var header=new byte[2+width*3];header[0]=(byte)height;header[1]=(byte)width;for(int x=0;x<width;x++){Bin.W16(header,2+x*3,pointer);header[4+x*3]=(byte)(0x40+(pointer>>16));}return header;}
  internal static void Before(Rom rom,byte[] target,List<Section> free){
   var draft=rom.Project.CustomSprites;bool resize=(rom.Project.Graphics??new List<GraphicReplacement>()).Any(g=>g.Screen==0&&g.Sprite&&g.Id<232&&(g.Width!=GraphicsAssets.Describe(rom.Bytes,true,g.Id).Width||g.Height!=GraphicsAssets.Describe(rom.Bytes,true,g.Id).Height));if(draft==null&&!resize)return;Bin.Require(!RomLayout.SourceBuilt(rom.Bytes),"Resized sprite headers are not mapped for this relocated DoomFX engine.");var sprites=GraphicsAssets.World(target).Where(g=>g.Sprite).ToArray();if(draft==null)draft=SpriteProjectDraft.Capture(rom);rom.CustomSpriteColumnsPending=true;if(!resize&&draft.Count==232&&sprites.Length==232&&SpriteCatalogHooks.FindDirectory(target)==null)return;
   int count=Math.Max(sprites.Length,draft.Count),blank=BlankColumn(target,sprites);var headers=new byte[count][];
   for(int id=0;id<count;id++){if(id<232)headers[id]=Bin.Slice(target,sprites[id].Header,2+sprites[id].Width*3);else if(id<draft.Count){var frame=draft.Frames[id-232];headers[id]=id<sprites.Length&&sprites[id].Width==frame.Width&&sprites[id].Height==frame.Height?Bin.Slice(target,sprites[id].Header,2+frame.Width*3):BlankHeader(frame.Width,frame.Height,blank);}else headers[id]=BlankHeader(sprites[id].Width,sprites[id].Height,blank);}
   var pool=SpriteHeaderPool.Read(target);if(pool!=null){free.Add(pool);rom.Budget.Capacity+=pool.Size;if(48+SpriteCatalogDirectory.Build(0,headers).Length>pool.Size)Replace(rom,target,free,headers.Take(232).ToArray());}
   Replace(rom,target,free,headers);
  }
  internal static void After(Rom rom,byte[] target,List<Section> free){rom.CustomSpriteColumnsPending=false;var draft=rom.Project.CustomSprites;if(draft==null)return;var directory=SpriteCatalogHooks.FindDirectory(target);if(directory!=null&&directory.Count!=draft.Count)Replace(rom,target,free,directory.Headers.Take(draft.Count).ToArray());}
  static void Replace(Rom rom,byte[] target,List<Section> free,byte[][] headers){
   var old=SpriteCatalogHooks.FindDirectory(target);if(old!=null&&old.Headers.Select(Convert.ToBase64String).SequenceEqual(headers.Select(Convert.ToBase64String)))return;
   int size=48+SpriteCatalogDirectory.Build(0,headers).Length,address,capacity;
   if(old!=null&&size<=old.Length+48){address=old.Address-48;capacity=old.Length+48;}else{
    Func<Section,bool> fits=s=>s.Start>=0&&s.Start<0x200000&&s.Size>=size&&(s.Start&65535)+size<=65536;
    if(!free.Any(fits)){bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{size},new[]{-1}),"Custom sprite directory does not fit. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}}
    var span=free.Where(fits).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Custom sprite directory reservation is missing.");address=span.Start;capacity=size;span.Start+=size;span.Size-=size;old=SpriteCatalogHooks.FindDirectory(target);
   }
   var renderer=RendererAllocation.Find(target);byte[] data=SpriteCatalogFormat.Build(address,headers);var directory=SpriteCatalogFormat.Read(data,address);var staged=(byte[])target.Clone();
   if(old!=null)for(int p=old.Address-48;p<old.Address+old.Length;p++)staged[p]=255;for(int p=address;p<address+capacity;p++)staged[p]=255;Buffer.BlockCopy(data,0,staged,address,data.Length);SpriteCatalogHooks.Point(staged,directory);RendererAllocation.RetargetSprites(staged,renderer);Bin.Require(SpriteCatalogHooks.FindDirectory(staged)!=null,"Custom sprite directory did not validate.");
   // Lowering the count is allowed only after actor export has removed all
   // old references. This read validates every owned animation against it.
   ActorModule.Find(staged);Buffer.BlockCopy(staged,0,target,0,target.Length);if(old!=null&&address!=old.Address-48)free.Add(new Section{Start=old.Address-48,Size=old.Length+48});if(data.Length<capacity)free.Add(new Section{Start=address+data.Length,Size=capacity-data.Length});
   rom.EngineBlocks.RemoveAll(b=>b.Kind==SpriteCatalogFormat.Kind);rom.EngineBlocks.Add(SpriteCatalogHooks.Blob(target,directory));EngineStorage.AccountRetained(rom,target);
  }
 }
}


