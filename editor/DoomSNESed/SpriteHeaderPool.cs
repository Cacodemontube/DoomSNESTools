using System;using System.Linq;
namespace DoomSNESed {
 // The source-backed native table/header extent becomes dead after both
 // renderer consumers follow an owned directory. Never infer it from FF runs.
 internal static class SpriteHeaderPool {
  internal static Section Read(byte[] bytes){
   if(bytes==null||bytes.Length<0x200000||RomLayout.SourceBuilt(bytes)||SpriteCatalogHooks.FindDirectory(bytes)!=null)return null;
   if(!Bin.Matches(bytes,SpriteCatalogHooks.Lookup,SpriteCatalogBindings.NativeLookup)||!Bin.Matches(bytes,SpriteCatalogHooks.ImageBank,new byte[]{0xa0,0x5a,0x3f,0xdf}))return null;
   const int root=0x1a8000;var world=GraphicsAssets.World(bytes,true);var sprites=world.Where(g=>g.Sprite).OrderBy(g=>g.Header).ToArray();if(sprites.Length!=232)return null;int end=root+464;
   foreach(var image in sprites){if(image.Header!=end||image.Width<1||image.Width>255||image.Header+2+image.Width*3>0x1b0000)return null;end+=2+image.Width*3;}
   foreach(var image in world)for(int x=0;x<image.Width;x++){int start=GraphicsAssets.Address(bytes,image.Header+2+x*3),last=!image.Sprite&&image.Id<4?start+128:GraphicStorage.End(bytes,image,start);if(start<end&&last>root)return null;}
   if(EngineStorage.Owned(bytes).Any(b=>b.InitialAddress<end&&root<b.InitialAddress+b.Data.Length))return null;
   return new Section{Start=root,Size=end-root};
  }
 }
}
