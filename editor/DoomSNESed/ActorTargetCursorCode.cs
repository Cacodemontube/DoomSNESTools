using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // General added-actor selector foundation. R2 preferred pool slot, R3 pointer
 // to a 128-byte-aligned 256-type bitmap in current ROMBR, R12 caller,R11 return.
 // Result R0; scratch R1/R2/R14/flags. Preserves R3..R13 except R2,RAM and banks.
 // Visits each of the 99 non-player pool slots at most once. Not installed yet.
 public static class ActorTargetCursorCode {
  public const int Size=320,Settings=304;
  public static byte[] Build(int address){
   Bin.Require((address>>16)==31&&(address&65535)>=16&&(address&65535)+Size<=65536,"Added actor selector must fit bank5F.");
   var c=new AutomapSectorPolygonCode.Code(address&65535);int first=PickupMagnetPoolCode.MovableStart+PickupMagnetPoolCode.Stride,end=PickupMagnetPoolCode.MovableEnd,stride=PickupMagnetPoolCode.Stride;
   c.Word(1,first);c.Emit(0xb2,0x3f,0x61);c.If(12,"reset");c.Word(1,end);c.Emit(0xb2,0x3f,0x61);c.If(13,"reset");
   c.Word(1,first);c.Emit(0xb2,0x61);c.Word(1,stride);c.Mark("align");c.Emit(0xb0,0x3f,0x61);c.If(12,"aligned");c.Emit(0x61);c.Jump("align");c.Mark("aligned");c.Emit(0x20,0xb0);c.If(8,"reset");c.Jump("start");c.Mark("reset");c.Word(2,first);
   c.Mark("start");c.Word(1,99);c.Emit(0x23,0xc1);c.Mark("candidate");c.Emit(0xb2,0x3f,0x6c);c.If(9,"next");c.Emit(0x42,0xd0);c.If(9,"next");c.Emit(0xa0,32,0x52,0x40,0x20,0xb0);c.If(9,"next");c.If(11,"next");
   c.Emit(0xa0,5,0x52,0x3d,0x40,0x20,0x11);c.Word(14,0xff80);c.Emit(0xb3,0x7e,0x20,0x1e,0xb1,3,3,3,0xb0,0x1e,0x5e,0xef,0x21,0x3e,0x77);
   c.Mark("shift");c.Emit(0x21,0xb1);c.If(9,"bit");c.Emit(0xb0,3,0xe1);c.Jump("shift");c.Mark("bit");c.Emit(0xb0,0x3e,0x71);c.If(9,"next");c.Word(1,0xff80);c.Emit(0xb3,0x71,0x23,0xb0,0x20,0xb2,0x9b,1);
   c.Mark("next");c.Emit(0xa1,(byte)stride,0x22,0x51);c.Word(1,end);c.Emit(0xb2,0x3f,0x61);c.If(12,"count");c.Word(2,first);c.Mark("count");c.Emit(0xe3);c.Word(1,127);c.Emit(0xb3,0x71);c.If(8,"candidate");c.Word(1,0xff80);c.Emit(0xb3,0x71,0x23,0xb0,0xa0,0,0x9b,1);
   c.Finish();Bin.Require(c.Bytes.Count<=Settings,"Added actor selector overlaps metadata.");var bytes=Enumerable.Repeat((byte)1,Size).ToArray();Buffer.BlockCopy(c.Bytes.ToArray(),0,bytes,0,c.Bytes.Count);Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTATG01"),0,bytes,Settings,8);Bin.W16(bytes,Settings+8,1);Bin.W16(bytes,Settings+10,c.Bytes.Count);return bytes;
  }
 }
}



