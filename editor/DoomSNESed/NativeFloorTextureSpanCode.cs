using System;
namespace DoomSNESed {
 // Standalone native textured-floor span. Not installed until complete draw
 // dispatch, data ownership and live renderer compatibility are validated.
 // R1/R2=local strip X/Y; R3/R4=wrapped6.8 U/V; R5/R6=signed8.8 step;
 // R7=aligned colour-map row,R8=64x64 byte texture offset,R9=texture ROMBR,
 // R10=palette ROMBR,R11=return,R12=sample count. POR must be opaque8bpp.
 // Scale1 plots one physical pixel/sample; scale2 preserves native pixel pairs.
 // R5..R11,bank/POR/SCBR stay; ROMBR returns palette bank. R0/R13/R14 scratch.
 public static class NativeFloorTextureSpanCode {
  public const int Size=512;
  static void Move(AutomapSectorPolygonCode.Code c,int destination,int source){c.Emit((byte)(0x20+destination),(byte)(0xb0+source));}
  static void Bank(AutomapSectorPolygonCode.Code c,int register){c.Emit((byte)(0xb0+register),0x3f,0xdf);}
  static void GuardMaximum(AutomapSectorPolygonCode.Code c,int register,int exclusive){c.Word(13,exclusive);c.Emit((byte)(0x20+register),0x3f,0x6d);c.If(13,"return");}
  public static byte[] Build(int address,int scale){
   Bin.Require(address>=0x1e0000&&address+Size<=0x1f0000&&(scale==1||scale==2),"Invalid floor texture span placement/scale.");var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);
   Move(c,0,12);c.If(9,"return");GuardMaximum(c,12,72/scale+1);GuardMaximum(c,1,72);GuardMaximum(c,2,144);Move(c,0,12);if(scale==2)c.Emit(0x20,0x50);c.Emit(0x20,0x51);c.Word(13,73);c.Emit(0x20,0x3f,0x6d);c.If(13,"return");
   GuardMaximum(c,8,0xf001);GuardMaximum(c,7,0xff00);c.Word(13,255);c.Emit(0xb7,0x7d);c.If(8,"return");
   foreach(int r in new[]{9,10}){c.Word(13,0x40);c.Emit((byte)(0x20+r),0x3f,0x6d);c.If(12,"return");GuardMaximum(c,r,0x80);}
   c.Word(13,0x3fff);c.Emit(0x23,0x7d,0x24,0x7d);
   c.Mark("sample");Bank(c,9);c.Word(13,63);c.Emit(0xb4,0xc0,0x20,0x7d);for(int i=0;i<6;i++)c.Emit(0x20,0x50);Move(c,14,0);c.Emit(0xb3,0xc0,0x20,0x7d,0x2e,0x50,0x2e,0x58,0xef);
   Bank(c,10);c.Emit(0x20,0x57);Move(c,14,0);
   c.Emit(0xb1,0x3d,0xc2,0x20,3);c.If(13,"odd");
   c.Emit(0xdf,0x4c);if(scale==2){c.Word(0,256);c.Emit(0x2e,0x50,0xdf,0x4c);}c.Jump("advance");
   c.Mark("odd");c.Word(0,256);c.Emit(0x2e,0x50,0xdf,0x4c);if(scale==2){c.Word(0,256);c.Emit(0x2e,0x60,0xdf,0x4c);}
   c.Mark("advance");for(int i=0;i<scale;i++)c.Emit(0x23,0x55,0x24,0x56);c.Word(13,0x3fff);c.Emit(0x23,0x7d,0x24,0x7d,0xec);c.If(8,"sample");
   c.Mark("return");c.Emit(0x9b,1);Func<int,int> map;var code=c.FinishCompacted(out map);int used=code.Length;Bin.Require(used<=Size,"Floor texture span exceeds its fixed layout.");Array.Resize(ref code,Size);for(int i=used;i<Size;i++)code[i]=1;return code;
  }
 }
}
