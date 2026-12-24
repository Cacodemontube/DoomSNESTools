using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Explicit-reservation integration foundation. Automatic packing, frame
 // authoring and the complete graphics-consumer migration are still pending.
 internal static class SpriteCatalogHooks {
  internal const int Lookup=0x46cc,ImageBank=0x547b;
  internal static EngineBlob Blob(byte[] rom,SpriteCatalogDirectory directory){int address=directory.Address-48;return new EngineBlob{Kind=SpriteCatalogFormat.Kind,InitialAddress=address,RequiredBank=-1,Data=Bin.Slice(rom,address,directory.Length+48),Pointers=new[]{Lookup+7,Lookup+12,ImageBank+1}};}
  internal static void Point(byte[] rom,SpriteCatalogDirectory directory){Buffer.BlockCopy(SpriteCatalogBindings.Producer(SpriteCatalogBindings.NativeLookup,directory),0,rom,Lookup,20);rom[ImageBank+1]=directory.Bank;}
  internal static byte[] NormalizeRendererConsumers(byte[] rom){if(FindDirectory(rom)==null)return rom;var copy=(byte[])rom.Clone();Buffer.BlockCopy(SpriteCatalogBindings.NativeLookup,0,copy,Lookup,20);copy[ImageBank+1]=0x5a;return copy;}
  internal static SpriteCatalogDirectory FindDirectory(byte[] rom){
   if(rom==null||rom.Length<0x200000||RomLayout.SourceBuilt(rom))return null;
   int bank=rom[Lookup+3],root=Bin.U16(rom,Lookup+7),data=Bin.U16(rom,Lookup+12);
   if(bank==0x5a&&root==0x8000&&data==0x81d0)return null;
   Bin.Require(bank>=0x40&&bank<=0x5f&&root>=48,"Unknown sprite directory pointer.");int address=(bank-0x40)*65536+root-48;
   Bin.Require(address<=rom.Length-48,"Sprite ownership exceeds ROM.");int length=16+Bin.U16(rom,address+10);Bin.Require(length>=48&&address<=rom.Length-length,"Truncated sprite ownership.");
   var directory=SpriteCatalogFormat.Read(Bin.Slice(rom,address,length),address);
   Bin.Require(directory.DataAddress==(bank-0x40)*65536+data&&Bin.Matches(rom,Lookup,SpriteCatalogBindings.Producer(SpriteCatalogBindings.NativeLookup,directory)),"Sprite lookup does not match owned directory.");
   Bin.Require(Bin.Matches(rom,ImageBank,new byte[]{0xa0,directory.Bank,0x3f,0xdf}),"Sprite column pass bank differs from owned directory.");return directory;
  }
  internal static SpriteCatalogDirectory Install(byte[] rom,int address,byte[][] headers,IEnumerable<Section> reserved){
   Bin.Require(FindDirectory(rom)==null,"A sprite directory is already installed.");
   Bin.Require(rom!=null&&rom.Length>=0x200000&&!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,Lookup,SpriteCatalogBindings.NativeLookup)&&Bin.Matches(rom,ImageBank,new byte[]{0xa0,0x5a,0x3f,0xdf}),"Native sprite lookup/image bank differs from the supported layout.");return Write(rom,address,headers,reserved,null);
  }
  internal static SpriteCatalogDirectory Relocate(byte[] rom,int address,IEnumerable<Section> reserved){
   var old=FindDirectory(rom);Bin.Require(old!=null,"No owned sprite directory to relocate.");if(address==old.Address-48)return old;return Write(rom,address,old.Headers,reserved,old);
  }
  static SpriteCatalogDirectory Write(byte[] rom,int address,byte[][] headers,IEnumerable<Section> reserved,SpriteCatalogDirectory previous){
   byte[] data=SpriteCatalogFormat.Build(address,headers);Bin.Require(rom!=null&&address<=rom.Length-data.Length&&reserved!=null&&reserved.Any(s=>s.Start<=address&&s.Size>=data.Length&&address-s.Start<=s.Size-data.Length),"Sprite directory destination is not explicitly reserved.");
   Bin.Require(Bin.Slice(rom,address,data.Length).All(b=>b==255),"Sprite directory destination is not empty reserved storage.");
   Bin.Require(!EngineStorage.Owned(rom).Any(b=>address<b.InitialAddress+b.Data.Length&&b.InitialAddress<address+data.Length),"Sprite directory overlaps an owned engine allocation.");
   var renderer=RendererAllocation.Find(rom);var directory=SpriteCatalogFormat.Read(data,address);var staged=(byte[])rom.Clone();Buffer.BlockCopy(data,0,staged,address,data.Length);
   Point(staged,directory);
   if(previous!=null){int start=previous.Address-48,size=previous.Length+48;Bin.Require(address+data.Length<=start||start+size<=address,"Sprite directory destinations overlap.");for(int p=start;p<start+size;p++)staged[p]=255;}
   RendererAllocation.RetargetSprites(staged,renderer);var result=FindDirectory(staged);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
 }
}
