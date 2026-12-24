using System;
namespace DoomSNESed {
 // Private frame-entry primitive. The CPU publishes only a pending horizon;
 // the GSU owns the matching horizon/slope window for the complete draw.
 public static class NativeLookFrameLatchCode {
  public const int Pending=MouseSharedRamLayout.Yaw+2;
  // Read an existing CPU-loader ROM table, then restore the drawing graph's
  // ROM bank before returning. The caller must own and relocate that table.
  // Keep the restore even for equal banks so relocation cannot change size.
  public static byte[] BuildShared(int pc,int table,int tableBank,int drawingBank,int continuation){
   Bin.Require(drawingBank>=0x40&&drawingBank<=0x5f,"Invalid shared-look drawing bank.");var original=Build(pc,table,tableBank,continuation);int tail=continuation<0?2:4;var result=new byte[original.Length+4];Buffer.BlockCopy(original,0,result,0,original.Length-tail);int at=original.Length-tail;result[at]=0xa0;result[at+1]=(byte)drawingBank;result[at+2]=0x3f;result[at+3]=0xdf;Buffer.BlockCopy(original,at,result,at+4,tail);Bin.Require(result.Length<=256,"Shared look latch exceeds its code reservation.");return result;
  }
  public static byte[] Build(int pc,int table,int bank,int continuation){
   Bin.Require(pc>=0&&pc<=65536-256&&table>=0&&table+456<=65536&&bank>=0x40&&bank<=0x5f&&continuation>=-1&&continuation<=65535,"Invalid native look frame latch layout.");
   Bin.Require(Pending+2<=MouseSharedRamLayout.PaddingEnd,"Pending view exceeds native character padding.");
   var c=new AutomapSectorPolygonCode.Code(pc);c.Word(1,Pending);c.Emit(0x41);c.Word(4,29);c.Emit(0xb0,0x3f,0x64);c.If(12,"default");c.Word(4,114);c.Emit(0xb0,0x3f,0x64);c.If(13,"default");c.Jump("valid");c.Mark("default");c.Word(0,71);c.Mark("valid");c.Emit(0x3e,0xa0,0xfd);
   c.Word(2,113);c.Emit(0xb2,0x60,0x50,0x22,0xb0);c.Word(0,bank);c.Emit(0x3f,0xdf);c.Word(1,table);c.Emit(0xb1,0x1e,0x52);c.Word(1,0x200);c.Word(12,144);c.WordLabel(13,"copy");c.Mark("copy");c.Emit(0xef,0xde,0x3d,0xef,0xde,0x31,0xd1,0xd1,0x3c,1);if(continuation<0)c.Emit(0x9b,1);else{c.Word(15,continuation);c.Emit(1);}c.Finish();Bin.Require(c.Bytes.Count<=256,"Native look latch exceeds its code reservation.");return c.Bytes.ToArray();
  }
 }
}
