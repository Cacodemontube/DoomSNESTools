using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Private friendly/specific-species target selector. No UI or export hook yet.
 // R12=caller; returns first eligible living non-player enemy in R0 (or0).
 // Clobbers R1/R2 and flags; R3..R14, ROM/RAM banks and all RAM are preserved.
 public static class EnemyTargetSelectCode {
  public const int Size=256,Settings=240;
  static readonly byte[] Magic=Encoding.ASCII.GetBytes("DSTTGT01");
  static void Range(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Target selector must fit GSU bank5F.");}
  static byte[] Finish(byte[] code,int eligible){Bin.Require(code.Length<=Settings,"Target selector overlaps metadata.");var b=Enumerable.Repeat((byte)1,Size).ToArray();Buffer.BlockCopy(code,0,b,0,code.Length);Buffer.BlockCopy(Magic,0,b,Settings,8);Bin.W16(b,Settings+8,eligible);b[Settings+10]=1;return b;}
  public static byte[] Build(int p,int eligible){
   Bin.Require(eligible>=0&&eligible<=511,"Target species mask must be0..511.");return BuildCore(p,eligible);
  }
  // Dynamic entry reads the nine-bit eligible-species mask from preserved R3.
  public static byte[] BuildDynamic(int p){return BuildCore(p,-1);}
  static byte[] BuildCore(int p,int eligible){
   Range(p);if(eligible==0)return Finish(new byte[]{0xa0,0,0x9b,1},0);var c=new AutomapSectorPolygonCode.Code(p&65535);if(eligible<0){c.Emit(0x23,0xb3);c.If(9,"empty");}c.Word(2,PickupMagnetPoolCode.MovableStart+PickupMagnetPoolCode.Stride);
   c.Mark("candidate");c.Emit(0xb2,0x3f,0x6c);c.If(9,"next"); // exclude self
   c.Emit(0x42,0xd0);c.If(9,"next"); // free slots have Next=ffff
   c.Emit(0xa0,32,0x52,0x40,0x20,0xb0);c.If(9,"next");c.If(11,"next"); // strictly positive health
   c.Emit(0xa0,5,0x52,0x3d,0x40,0xa1,6,0x61);c.If(11,"next");c.Emit(0xa1,9,0x3f,0x61);c.If(6,"next");
   c.Emit(0x21,0xb0);if(eligible<0)c.Emit(0x20,0xb3);else c.Word(0,eligible);
   c.Mark("shift");c.Emit(0x21,0xb1);c.If(9,"bit");c.Emit(3,0xe1);c.Jump("shift");
   c.Mark("bit");c.Emit(0x3e,0x71);c.If(9,"next");c.Emit(0x20,0xb2,0x9b,1);
   c.Mark("next");c.Emit(0xa1,PickupMagnetPoolCode.Stride,0x22,0x51);c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xb2,0x3f,0x61);c.If(7,"candidate");c.Mark("empty");c.Emit(0xa0,0,0x9b,1);c.Finish();
   return Finish(c.Bytes.ToArray(),eligible);
  }
  public static int ReadPayload(byte[] b,int p){Range(p);Bin.Require(b!=null&&b.Length==Size&&Bin.Matches(b,Settings,Magic),"Unknown target-selector metadata.");int eligible=Bin.U16(b,Settings+8);Bin.Require((eligible<=511||eligible==65535)&&b.SequenceEqual(eligible==65535?BuildDynamic(p):Build(p,eligible)),"Target selector differs from its owned format.");return eligible==65535?-1:eligible;}
  public static int Read(byte[] b,int p){Range(p);return ReadPayload(Bin.Slice(b,p,Size),p);}
  public static byte[] Rebase(byte[] b,int oldAddress,int newAddress){int eligible=ReadPayload(b,oldAddress);return eligible<0?BuildDynamic(newAddress):Build(newAddress,eligible);}
 }
}
