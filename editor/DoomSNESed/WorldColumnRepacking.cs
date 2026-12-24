using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Immutable native wall/sprite streams can move with their far pointers.
 // Skies use a fixed native bank/address calculation and stay in place.
 internal static class WorldColumnRepacking {
  internal sealed class Column {internal int Address,Length,Pointer;internal byte[] Data;}
  internal static IEnumerable<NativeGraphic> Assets(byte[] bytes){bool catalog=SpriteCatalogHooks.FindDirectory(bytes)!=null;return GraphicsAssets.World(bytes).Where(a=>!a.Sprite||!catalog);}
  internal static Column[] Build(byte[] bytes){return Build(bytes,false);}
  internal static Column[] Build(byte[] bytes,bool reencode){var result=new List<Column>();foreach(var asset in Assets(bytes)){
   Bin.Require(asset.Header>=0&&asset.Header+2+asset.Width*3<=0x200000,"World-column metadata exceeds native ROM.");
   GraphicReplacement decoded=reencode?new GraphicReplacement{Sprite=asset.Sprite,Width=asset.Width,Height=asset.Height,Pixels=GraphicsAssets.Decode(bytes,asset)}:null;
   for(int x=0;x<asset.Width;x++){int pointer=asset.Header+2+x*3,p=GraphicsAssets.Address(bytes,pointer),end=GraphicStorage.End(bytes,asset,p);if(p>=ExpandedLevelSpace.First&&end<=ExpandedLevelSpace.Limit&&bytes.Length==0x400000)continue;Bin.Require(p>=0&&end>p&&end<=0x200000&&(p>>16)==((end-1)>>16),"World-column data exceeds its native bank.");byte[] data=Bin.Slice(bytes,p,end-p);if(reencode){byte[] packed=NativeColumnCodec.Encode(NativeColumnCodec.Pixels(decoded,x),asset.Sprite);if(packed.Length<data.Length)data=packed;}result.Add(new Column{Address=p,Length=end-p,Pointer=pointer,Data=data});}
  }return result.ToArray();}
  internal static void Verify(byte[] before,byte[] after){foreach(var asset in Assets(before)){var changed=GraphicsAssets.Describe(after,asset.Sprite,asset.Id);Bin.Require(changed.Width==asset.Width&&changed.Height==asset.Height&&GraphicsAssets.Decode(before,asset).SequenceEqual(GraphicsAssets.Decode(after,changed)),"World-column repacking changed "+asset+".");}}
 }
}
