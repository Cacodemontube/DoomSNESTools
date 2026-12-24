using System;using System.Linq;
namespace DoomSNESed {
 // Private general departure helper. Same native step contract as the
 // original-species helper; permission includes added enemy types70..255.
 // No ROMBR/RAM writes. R0/R6/R11 scratch; R4 adjusted only when moving away.
 public static class ActorLedgeDepartureCode {
  public static byte[] Near(int payload){ActorLedgeCliffCode.Near(payload);return new byte[]{0xf0,(byte)payload,(byte)(payload>>8),0xab,(byte)(0x40+(payload>>16)),0x3d,0x9b,1,0xb4,0x61,0xa6,25,0xff,0x96,0xa7,1};}
  public static byte[] Build(int payload,int[] types){Near(payload);Bin.Require(types!=null&&types.SequenceEqual(types.Distinct().OrderBy(t=>t))&&types.All(t=>t>=6&&t<15||t>=70&&t<=255),"Choose ordered unique enemy types for departure permission.");var c=new AutomapSectorPolygonCode.Code(payload&65535);
   c.Emit(0xb4,0x61,0xa6,25,0x3f,0x66);c.If(7,"native");c.Emit(0x3d,0xa0,0x8e,0x3e,0x55,0x16,0x3d,0x40);
   foreach(int type in types){c.Word(0,type);c.Emit(0xb6,0x3f,0x60);c.If(9,"direction");}c.Jump("native");
   c.Mark("direction");c.Emit(0x24,0xb1,0xba,0x11,0x68,0x26,0xb5,0x21,0x9f,0xb9,0x67,0x26,0xb3,0x9f,0x51);c.If(10,"restore");c.Emit(0x21,0xb4);c.Jump("return");c.Mark("restore");c.Emit(0x21,0xb4,0x14,0x42);c.Mark("native");c.Mark("return");c.Word(0,0x9b8f+EnemyLedgeDepartureCode.Return);c.Emit(0xab,0,0x3d,0x9b,1);c.Finish();Bin.Require((payload&65535)+c.Bytes.Count<=65536,"Actor departure code crosses native bank.");return c.Bytes.ToArray();
  }
 }
}
