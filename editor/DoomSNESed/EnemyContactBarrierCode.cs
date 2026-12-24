using System;
namespace DoomSNESed {
 // Movement-end barrier query over the engine's existing MoveLines list.
 // Runs only AFTER native movement, before native line triggers. The caller
 // owns the listed movement scratch words at that phase; live MVMLPtr,
 // MVIPercent, MVRObj, original XY, trigger masks and return remain untouched.
 // Input points contains player/enemy centers, Bottom/Top their common Z range.
 // R0=clear line of contact. All registers scratch except restored R11.
 // No broad distance check can authorize a kill without this barrier check.
 internal static class EnemyContactBarrierCode {
  internal const int Size=768,Lines=0x7180,Points=0x12a,SegmentScratch=0x140,Bottom=0x148,Top=0x14c,Cursor=0x124,Return=0x150;
  static void Read(AutomapSectorPolygonCode.Code c,int at,int register){c.Word(1,at);c.Emit((byte)(0x10+register),0x41);}
  static void Store(AutomapSectorPolygonCode.Code c,int at,int register){c.Word(1,at);c.Emit((byte)(0xb0+register),0x31);}
  static void Field(AutomapSectorPolygonCode.Code c,int offset,int register){c.Word(0,offset);c.Emit(0xbe,0x50,(byte)(0x10+register),0x40);}
  internal static byte[] Build(int p,int segment){return BuildCore(p,segment,false);}
  internal static byte[] BuildCompact(int p,int segment){return BuildCore(p,segment,true);}
  static byte[] BuildCore(int p,int segment,bool compact){Bin.Require(p>=0&&p+(compact?1:Size)<=65536&&segment>=0&&segment<65536,"Contact barrier graph exceeds native bank.");var c=new AutomapSectorPolygonCode.Code(p,p);Store(c,Return,11);c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"EMNUMLINES"));c.Word(1,1119);c.Emit(0x3f,0x61);c.If(13,"blocked");c.Word(1,0);c.Emit(0x3f,0x61);c.If(9,"blocked");c.Word(14,Lines);
   c.Mark("line");c.Emit(0x20,0xbe,0x40);c.Word(1,65535);c.Emit(0x3f,0x61);c.If(9,"clear");c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"EMNUMLINES"));c.Emit(0x3f,0x61);c.If(12,"world");c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0x3f,0x61);c.If(12,"blocked");c.Word(1,PickupMagnetPoolCode.FixedEnd);c.Emit(0x3f,0x61);c.If(13,"blocked");c.Jump("next");
   c.Mark("world");c.Word(1,0xffeb);c.Emit(0xbe,0x3f,0x61);c.If(13,"blocked");Field(c,10,0);c.Word(1,9);c.Emit(0x71);c.If(8,"test");Field(c,16,2);Field(c,18,3);c.Emit(0xb2,0x3f,0x63);c.If(6,"test");Read(c,Top,4);c.Emit(0xb2,0x3f,0x64);c.If(6,"test");Read(c,Bottom,4);c.Emit(0xb4,0x3f,0x63);c.If(6,"test");c.Jump("next");
   c.Mark("test");foreach(int offset in new[]{2,4,12,14}){Field(c,offset,0);Store(c,Points+8+(offset<6?offset-2:offset-8),0);}Store(c,Cursor,14);c.Word(13,Points);c.WordLabel(11,"tested");c.Word(15,segment);c.Emit(1);c.Mark("tested");Read(c,Cursor,14);c.Word(1,0);c.Emit(0x3f,0x61);c.If(8,"blocked");
   c.Mark("next");c.Word(1,22);c.Emit(0x2e,0x51);c.If(13,"blocked");c.Jump("line");c.Mark("clear");c.Word(0,1);c.Jump("return");c.Mark("blocked");c.Word(0,0);c.Mark("return");c.Emit(0x22,0xb0);Read(c,Return,11);c.Emit(0x20,0xb2,0x9b,1);
   Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(p+used<=65536&&used<=Size,"Contact barrier helper exceeds reservation ("+used+").");if(!compact){Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;}return b;
  }
 }
}
