using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Private owned-directory format. No hooks are installed and no existing
 // graphic/engine allocations are reclaimed by this serializer.
 internal static class SpriteCatalogFormat {
  internal const int Kind=46,Prefix=32,DirectoryOffset=48;
  static readonly byte[] Magic=Encoding.ASCII.GetBytes("DSTSPR01");
  static void Seal(byte[] payload){uint hash=ActorObjectTables.Hash(payload,0,16);for(int i=20;i<payload.Length;i++)hash=unchecked((hash^payload[i])*16777619u);for(int i=0;i<4;i++)payload[16+i]=(byte)(hash>>(i*8));}
  internal static byte[] Build(int address,byte[][] headers){
   Bin.Require(address>=0&&address<0x200000,"Sprite ownership exceeds the Super FX ROM window.");var directory=SpriteCatalogDirectory.Build(address+DirectoryOffset,headers);
   Bin.Require((address&65535)+DirectoryOffset+directory.Length<=65536,"Sprite ownership crosses a native ROM bank.");
   foreach(var header in directory.Headers)for(int x=0;x<header[1];x++){int pointer=GraphicsAssets.Address(header,2+x*3);Bin.Require(pointer<address||pointer>=address+DirectoryOffset+directory.Length,"Sprite strip "+pointer.ToString("X6")+" points into directory ownership "+address.ToString("X6")+".."+(address+DirectoryOffset+directory.Length).ToString("X6")+".");}
   var payload=new byte[Prefix+directory.Length];Buffer.BlockCopy(Magic,0,payload,0,8);Bin.W16(payload,8,1);Bin.W16(payload,10,directory.Count);Bin.W16(payload,12,Prefix);Bin.W16(payload,14,directory.Length);Buffer.BlockCopy(directory.Bytes,0,payload,Prefix,directory.Length);Seal(payload);return EngineStorage.Wrap(payload,Kind,address>>16);
  }
  internal static SpriteCatalogDirectory Read(byte[] data,int address){
   Bin.Require(data!=null&&data.Length>=DirectoryOffset&&address>=0&&address<0x200000&&(address&65535)+data.Length<=65536&&address<=0x200000-data.Length,"Sprite ownership extent differs.");
   Bin.Require(Bin.Matches(data,0,Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(data,8)==Kind&&Bin.U16(data,10)==data.Length-16&&Bin.U16(data,12)==address>>16&&Bin.U16(data,14)==1,"Sprite ownership header differs.");
   Bin.Require(Bin.Matches(data,16,Magic)&&Bin.U16(data,24)==1&&Bin.U16(data,28)==Prefix&&Bin.U16(data,30)==data.Length-DirectoryOffset&&data.Skip(36).Take(12).All(b=>b==0),"Sprite directory format differs.");
   var directory=SpriteCatalogDirectory.Read(Bin.Slice(data,DirectoryOffset,data.Length-DirectoryOffset),address+DirectoryOffset,Bin.U16(data,26));
   Bin.Require(Build(address,directory.Headers).SequenceEqual(data),"Sprite directory ownership checksum or canonical encoding differs.");return directory;
  }
  internal static byte[] Relocate(byte[] data,int oldAddress,int address){return Build(address,Read(data,oldAddress).Headers);}
 }
}

