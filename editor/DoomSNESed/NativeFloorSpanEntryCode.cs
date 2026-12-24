using System;
namespace DoomSNESed {
 // Normal six-byte native floor span -> projected texture drawer. Sky dispatch
 // stays with the caller. Tables are144 little-endian inverse-Y words and256
 // texture records (offset16,ROMBR8,reserved8). Native low-detail strip bounds
 // are logical columns: multiply RLMinPixX as well as local X by scale.
 // Caller owns32 disjoint scratch bytes,opaque8bpp POR and valid sector pointers.
 public static class NativeFloorSpanEntryCode {
  public const int EntrySize=768,Projected=EntrySize,Size=Projected+NativeFloorProjectedSpanCode.Size;
  static void Store(AutomapSectorPolygonCode.Code c,int arguments,int offset,int register){c.Word(7,arguments+offset);c.Emit((byte)(0xb0+register),0x37);}
  static void Bank(AutomapSectorPolygonCode.Code c,int address){c.Word(0,0x40+(address>>16));c.Emit(0x3f,0xdf);}
  static void TableRange(int address,int bytes){Bin.Require(address>=0&&address+bytes<=0x200000&&(address&65535)+bytes<=65536,"Floor table crosses its native ROM bank.");}
  public static byte[] Build(int address,int arguments,int scale,EngineRamLayout symbols,int textures,int slopes,int colourBank,int continuationPC,int continuationBank){
   Bin.Require(address>=0x1e0000&&address+Size<=0x1f0000&&symbols!=null&&arguments>=0&&(arguments&1)==0&&arguments+32<=65536&&(scale==1||scale==2)&&colourBank>=0x40&&colourBank<0x80&&continuationPC>=0&&continuationPC<=65535&&continuationBank>=0x40&&continuationBank<0x80,"Invalid native floor entry layout.");TableRange(textures,1024);TableRange(slopes,288);
   var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Emit(0x20,0xbb);c.Word(6,6);c.Emit(0x20,0x56);Store(c,arguments,30,0);
   c.Emit(0x4b,0x1c,0x9e);Store(c,arguments,18,12);c.Word(6,0xff00);c.Emit(0x20,0x76);Store(c,arguments,20,0);
   c.Emit(0xdb,0xdb,0x4b,0x12,0xc0,0x9e,0x21,0xb0);if(scale==2)c.Emit(0x21,0x51);Store(c,arguments,14,1);Store(c,arguments,16,2);
   c.Word(6,144);c.Emit(0xb2,0x3f,0x66);c.If(13,"finish");
   c.Emit(0xdb,0xdb,0x15,0x4b); // sector floor/ceiling colour pointer
   c.Emit(0x20,0xb5,0x14,0x3d,0x40); // byte colour index into texture descriptors
   c.Emit(0x24,0x54,0x24,0x54);c.Word(6,textures&65535);c.Emit(0x2e,0xb4,0x2e,0x56);Bank(c,textures);
   c.Emit(0x18,0xef,0xde,0x19,0xef,0x29,0x4d,0x28,0xc9,0xde,0x19,0xef);Store(c,arguments,22,8);Store(c,arguments,24,9);
   c.Word(0,colourBank);Store(c,arguments,26,0);
   c.Word(6,1);c.Emit(0x24,0xb5,0x24,0x76,0x24,0x54);c.Word(6,0xfffe);c.Emit(0x25,0x76);c.Word(6,6);c.Emit(0x25,0x66,0x25,0x54,0x45);c.Emit(symbols.WordInstruction(false,6,"ViewZ"));c.Emit(0x20,0x66);c.If(10,"height");c.Emit(0x20,0x4f,0xd0);c.Mark("height");Store(c,arguments,0,0);
   foreach(var pair in new[]{Tuple.Create("RLSin",4),Tuple.Create("RLCos",6),Tuple.Create("ViewX",8),Tuple.Create("ViewY",10)}){c.Emit(symbols.WordInstruction(false,0,pair.Item1));Store(c,arguments,pair.Item2,0);}
   c.Emit(symbols.WordInstruction(false,0,"RLMinPixX"));if(scale==2)c.Emit(0x20,0x50);c.Emit(0x20,0x51);c.Word(6,108);c.Emit(0x20,0x66);Store(c,arguments,12,0);
   c.Emit(0x2e,0xb2,0x2e,0x5e);c.Word(6,slopes&65535);c.Emit(0x2e,0x56);Bank(c,slopes);c.Emit(0xef,0xde,0x14,0xef,0x24,0x4d,0x20,0xc4);Store(c,arguments,2,0);
   c.Call("projected","drawn");
   c.Mark("finish");c.Word(0,arguments+30);c.Emit(0x1b,0x40);if(scale==2)c.Emit(0x2a,0xbb);c.Word(8,colourBank);c.Word(0,colourBank);c.Emit(0x3f,0xdf);c.Word(0,continuationPC);c.Word(9,continuationBank);c.Emit(0x3d,0x99,1);
   Bin.Require(c.Bytes.Count<=EntrySize,"Native floor span entry exceeds its fixed layout.");while(c.Bytes.Count<Projected)c.Emit(1);c.Mark("projected");c.Emit(NativeFloorProjectedSpanCode.Build(address+Projected,arguments,scale));c.Finish();return c.Bytes.ToArray();
  }
 }
}
