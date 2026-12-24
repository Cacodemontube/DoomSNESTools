using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Private circular selector: R2=start/preferred actor, R3=eligible mask0..511,
 // R12=caller, R11=return. R0=result; R1/R2/flags scratch; R3..R14 and RAM/banks
 // preserved. Exactly99 candidate visits maximum; invalid starts reset to first.
 public static class EnemyTargetCursorCode {
  public const int Size=512,Settings=496;
  static void Range(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Cursor selector must fit bank5F.");}
  public static byte[] Build(int p){
   return BuildCore(p,false);
  }
  public static byte[] BuildCompact(int p){return BuildCore(p,true);}
  static byte[] BuildCore(int p,bool compact){
   int size=compact?256:Size,settings=compact?240:Settings;Bin.Require(((p>>16)==31||compact&&(p>>16)==30)&&(p&65535)>=16&&(p&65535)+size<=65536,"Cursor selector must fit its GSU bank.");var c=new AutomapSectorPolygonCode.Code(p&65535);int first=PickupMagnetPoolCode.MovableStart+PickupMagnetPoolCode.Stride,end=PickupMagnetPoolCode.MovableEnd;
   c.Emit(0x23,0xb3);c.If(9,"empty");c.Word(1,first);c.Emit(0xb2,0x3f,0x61);c.If(12,"reset");c.Word(1,end);c.Emit(0xb2,0x3f,0x61);c.If(13,"reset");
   c.Word(1,first);c.Emit(0xb2,0x61);c.Word(1,PickupMagnetPoolCode.Stride);
   c.Mark("align");c.Emit(0xb0,0x3f,0x61);c.If(12,"aligned");c.Emit(0x61);c.Jump("align");c.Mark("aligned");c.Emit(0x20,0xb0);c.If(8,"reset");c.Jump("start");c.Mark("reset");c.Word(2,first);
   // Low9 bits hold the immutable mask, high7 bits the remaining visit count.
   // Unsigned comparisons are required while the counter has its sign bit set.
   c.Mark("start");c.Word(1,99<<9);c.Emit(0x23,0xc1);
   int candidateOffset=c.Bytes.Count;c.Mark("candidate");c.Emit(0xb2,0x3f,0x6c);c.If(9,"next");c.Emit(0x42,0xd0);c.If(9,"next");c.Emit(0xa0,32,0x52,0x40,0x20,0xb0);c.If(9,"next");c.If(11,"next");
   c.Emit(0xa0,5,0x52,0x3d,0x40,0xa1,6,0x61);c.If(11,"next");c.Emit(0xa1,9,0x3f,0x61);c.If(6,"next");c.Emit(0x21,0xb0,0x20,0xb3);
   c.Mark("shift");c.Emit(0x21,0xb1);c.If(9,"bit");c.Emit(3,0xe1);c.Jump("shift");c.Mark("bit");c.Emit(0x3e,0x71);c.If(9,"next");
   c.Word(1,511);c.Emit(0xb3,0x71,0x23,0xb0,0x20,0xb2,0x9b,1);
   c.Mark("next");c.Emit(0xa1,PickupMagnetPoolCode.Stride,0x22,0x51);c.Word(1,end);c.Emit(0xb2,0x3f,0x61);c.If(12,"count");c.Word(2,first);
   c.Mark("count");c.Word(1,512);c.Emit(0x23,0x61,0xb3,0x3f,0x61);c.If(13,"candidate");
   c.Mark("empty");c.Word(1,511);c.Emit(0xb3,0x71,0x23,0xb0,0xa0,0,0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=settings,"Cursor selector overlaps metadata.");var b=Enumerable.Repeat((byte)1,size).ToArray();Buffer.BlockCopy(c.Bytes.ToArray(),0,b,0,c.Bytes.Count);Buffer.BlockCopy(Encoding.ASCII.GetBytes(compact?"DSTCUR02":"DSTCUR01"),0,b,settings,8);Bin.W16(b,settings+8,1);Bin.W16(b,settings+10,candidateOffset);Bin.W16(b,settings+12,c.Bytes.Count);return b;
  }
  public static void VerifyPayload(byte[] b,int p){Range(p);Bin.Require(b!=null&&b.Length==Size&&b.SequenceEqual(Build(p)),"Cursor selector differs from its exact format.");}
  public static byte[] Rebase(byte[] b,int oldAddress,int newAddress){VerifyPayload(b,oldAddress);return Build(newAddress);}
 }
}
