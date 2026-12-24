using System;
namespace DoomSNESed {
 // Private inline allocator: no LINK/return-register changes. Preserves
 // R5/R7/R9..R14 and banks; returns R8=state or0 at explicit continuation.
 public static class PlayerJumpStorageCode {
  public const int Size=512;
  public static readonly int[] Signature={0x5344,0x4a54,0x3030,0x2131};
  static void Address(AutomapSectorPolygonCode.Code c,int offset){c.Emit(0xa1,(byte)offset,0xb8,0x11,0x51);}
  static void Store(AutomapSectorPolygonCode.Code c,int offset,int value){Address(c,offset);c.Word(0,value);c.Emit(0x31);}
  public static byte[] Build(int address,int continuation){
   Bin.Require(address>=0&&address<=65536-Size&&continuation>=0&&continuation<=65535,"Jump storage crosses code bank.");var c=new AutomapSectorPolygonCode.Code(address);
   c.Word(1,0x172);c.Emit(0x13,0x41,0xa1,1,0xb3,0x3f,0x61);c.If(12,"fail");c.Emit(0xa1,100,0xb3,0x3f,0x61);c.If(13,"fail");
   c.Emit(0xa4,0,0xa6,0,0xa2,99);c.Word(8,0x5ab4);c.Mark("scan");c.Emit(0x48);c.Word(1,65535);c.Emit(0x3f,0x61);c.If(9,"free");c.Emit(0x20,0xb0);c.If(8,"next");
   int[] offsets={2,4,14,16,18,20},values={0,0x40,Signature[0],Signature[1],Signature[2],Signature[3]};
   for(int i=0;i<offsets.Length;i++){Address(c,offsets[i]);c.Emit(0x41);c.Word(1,values[i]);c.Emit(0x3f,0x61);c.If(8,"next");}
   c.Emit(0x26,0xb6);c.If(8,"fail");c.Emit(0x26,0xb8);c.Jump("next");
   c.Mark("free");c.Emit(0x24,0xb4);c.If(8,"next");c.Emit(0x24,0xb8);
   c.Mark("next");c.Emit(0xa1,38,0x28,0x51,0xe2);c.If(8,"scan");c.Emit(0x26,0xb6);c.If(9,"create");c.Emit(0xa1,2,0xb3,0x3f,0x61);c.If(12,"fail");c.Emit(0x28,0xb6);c.Jump("return");
   c.Mark("create");c.Emit(0xa1,99,0xb3,0x3f,0x61);c.If(13,"fail");c.Emit(0x24,0xb4);c.If(9,"fail");c.Emit(0x28,0xb4,0x21,0xb8,0xa2,19,0xa0,0);
   c.Mark("clear");c.Emit(0x31,0xd1,0xd1,0xe2);c.If(8,"clear");Store(c,4,0x40);for(int i=0;i<4;i++)Store(c,14+i*2,Signature[i]);
   c.Emit(0xd3);c.Word(1,0x172);c.Emit(0xb3,0x31);c.Jump("return");
   c.Mark("fail");c.Emit(0xa8,0);c.Mark("return");c.Word(15,continuation);c.Emit(1);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Jump storage exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
