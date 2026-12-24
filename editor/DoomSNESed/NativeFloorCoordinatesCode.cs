using System;
namespace DoomSNESed {
 // 3D floor/ceiling projection foundation, not a registered renderer yet.
 // Source mkrlpixscale.c/rle.i: focalY128, horizontal aspect1.25, far7168.
 // Input R0=abs(planeHeight-ViewZ), R1=source Y inverse slope (0..32767),
 // R2=RLSin,R3=RLCos (-32768..32767), R4=ViewX,R5=ViewY,
 // R6=global physical X-108. Return R0/R1=wrapped U/V in unsigned6.8;
 // R2/R3=signed8.8 step per physical pixel. R11 is the return address.
 // Other registers/flags scratch; no RAM writes or bank/POR changes.
 public static class NativeFloorCoordinatesCode {
  public const int Size=512,FarDistance=7168,PhaseMask=0x3fff;
  static void Move(AutomapSectorPolygonCode.Code c,int destination,int source){c.Emit((byte)(0x20+destination),(byte)(0xb0+source));}
  static void Shift(AutomapSectorPolygonCode.Code c,int register,int count,bool right){for(int i=0;i<count;i++)c.Emit((byte)(0x20+register),(byte)(right?3:0x50+register));}
  static void Forward(AutomapSectorPolygonCode.Code c,int trig,int camera){
   Move(c,6,trig);Move(c,0,14);c.Emit(0x3d,0x9f); // full signed product, R4 low
   c.Word(1,31);c.Emit(0x20,0x71);Shift(c,0,9,false);Shift(c,4,7,true);c.Emit(0x20,0xc4);
   Move(c,4,camera);Shift(c,4,8,false);c.Emit(0x24,0x50);Move(c,camera,4);
   Move(c,0,5);c.Emit(0x9f,0x20,4); // frac*trig >>15, source FMULT/ROL carry
   c.Emit((byte)(0x20+camera),0x50);
  }
  public static byte[] Build(int address){
   Bin.Require(address>=0x1e0000&&address+Size<=0x1f0000,"Floor-coordinate helper must fit GSU bank5e.");
   var c=new AutomapSectorPolygonCode.Code(address&65535,address&65535);
   Move(c,8,4);Move(c,9,5);Move(c,10,2);Move(c,12,3);Move(c,7,6);
   Move(c,6,1);c.Emit(0x3d,0x9f);c.Word(1,FarDistance/128);c.Emit(0x20,0x3f,0x61);c.If(13,"far");
   Move(c,5,4);c.Emit(0x25,3,0x25,0x9e);Shift(c,0,7,false);Shift(c,4,9,true);c.Emit(0x20,0xc4);Move(c,14,0);c.Jump("distance");
   c.Mark("far");c.Word(14,FarDistance);c.Word(5,0);c.Mark("distance");
   // floor((depth8.8*5)/512): stay within16-bit unsigned intermediates.
   Move(c,4,14);Shift(c,4,2,false);c.Emit(0x24,0x5e);Move(c,1,4);c.Word(6,1);c.Emit(0x21,0x76,0x21,0x4d,0x24,3);
   Move(c,0,5);Shift(c,0,2,false);c.Emit(0x20,0x55,0x20,0x51);Shift(c,0,9,true);c.Emit(0x24,0x50);Move(c,13,4);
   Forward(c,10,8);Forward(c,12,9);
   Move(c,6,12);Move(c,0,13);c.Emit(0x9f,0x20,4);Move(c,2,0);
   // The retail table really contains -32768. Its positive negation cannot
   // fit a signed GSU word; -(-1)*step is exactly step instead of FMULT.
   Move(c,6,10);c.Word(1,0x8000);c.Emit(0xb6,0x3f,0x61);c.If(9,"negativeUnitSin");
   c.Emit(0x26,0x4f,0xd6);Move(c,0,13);c.Emit(0x9f,0x20,4);Move(c,3,0);c.Jump("vStepDone");
   c.Mark("negativeUnitSin");Move(c,3,13);c.Mark("vStepDone");
   Move(c,6,2);Move(c,0,7);c.Emit(0x3d,0x9f,0x28,0x54);c.Word(1,PhaseMask);c.Emit(0x28,0x71);
   Move(c,6,3);Move(c,0,7);c.Emit(0x3d,0x9f,0x29,0x54,0x29,0x71);
   Move(c,0,8);Move(c,1,9);c.Emit(0x9b,1);Func<int,int> map;var code=c.FinishCompacted(out map);int used=code.Length;Bin.Require(used<=Size,"Floor-coordinate program exceeds its fixed layout.");Array.Resize(ref code,Size);for(int i=used;i<Size;i++)code[i]=1;return code;
  }
 }
}
