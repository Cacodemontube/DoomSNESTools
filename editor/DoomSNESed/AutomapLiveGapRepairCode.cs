namespace DoomSNESed {
 // Private correctness baseline: horizontal one-pixel discontinuities only.
 // Neighbor agreement is merely a prefilter; EXACT Q8 BSP+all-wall lookup and
 // live sector palette must agree before PLOT. Never duplicates geometry.
 // Uses original-row rolling colors, preventing morphological propagation.
 // Context3040B, steps8/10 from viewport; R11/R12/R13/POR/banks preserved
 // except ROMB=map bank. R10=0 complete. Existing wall/side/origin code shared.
 public static class AutomapLiveGapRepairCode {
  public const int Size=512;
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,0,offset);c.Emit((byte)(0xb0+r),0x30);}
  static void Advance(AutomapSectorPolygonCode.Code c,int coordinate,int step){
   Load(c,6,step);Load(c,9,238);c.Emit(0x15,0xb9,0x3d,0x9f);Load(c,2,coordinate);Load(c,1,coordinate+2);
   c.Emit(0x22,0x54,0x21,0x3d,0x55);Store(c,2,coordinate);Store(c,1,coordinate+2);
  }
  public static int EntryBytes {get;private set;}
  public static byte[] Build(int address,int context,int originAddress,int pointAddress){
   Bin.Require(address>=0&&address+Size<=65536&&context>=0&&context+3040<=65536&&originAddress>=0&&originAddress+AutomapInverseRowCode.CompactSize<=65536&&pointAddress>=0&&pointAddress+AutomapLivePolygonPointCode.Size<=65536,"Gap repair exceeds bank/workspace.");
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);Store(c,11,254);Store(c,12,252);
   c.Word(12,0);
   c.Mark("row");c.Word(1,0);c.Emit(0x22,0xbc,0x17,0x3d,0x4c,0xd1,0x18,0x3d,0x4c,0xd1);
   c.Mark("pixel");c.Emit(0x19,0x3d,0x4c,0xb7,0x3f,0x69);c.If(8,"roll");c.Emit(0xb7,0x3f,0x68);c.If(9,"roll");
   c.Emit(0xe1);Store(c,1,238);Store(c,8,236);Store(c,9,240);Store(c,7,250);
   Load(c,7,8);Load(c,8,10);c.Emit(0x29,0xbc);c.Call("origin","originDone");Store(c,2,0);Store(c,1,2);Store(c,4,4);Store(c,3,6);Advance(c,0,8);Advance(c,4,10);
   c.Call("point","pointDone");c.Emit(0xba,0xca);c.If(9,"noPlot");c.Word(0,65535);c.Emit(0xb9,0x3f,0x60);c.If(9,"noPlot");
   c.Emit(0xa6,14,0x10,0xb9,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x20,0x51,0x3d,0x40,0x24,0xb0);Load(c,3,250);c.Emit(0xb4,0x3f,0x63);c.If(8,"noPlot");c.Word(7,1);c.Jump("restore");
   c.Mark("noPlot");c.Word(7,0);
   c.Mark("restore");Load(c,1,238);Load(c,8,236);Load(c,9,240);c.Emit(0x22,0xbc,0xb7,0xc7);c.If(9,"noWrite");Load(c,0,250);c.Emit(0xb0,0x4e,0x4c);c.Jump("roll");c.Mark("noWrite");c.Emit(0xd1);
   c.Mark("roll");c.Emit(0x27,0xb8,0x28,0xb9,0xd1);c.Word(0,72);c.Emit(0xb1,0x3f,0x60);c.If(12,"pixel");c.Emit(0xdc);c.Word(0,144);c.Emit(0xbc,0x3f,0x60);c.If(12,"row");
   c.Word(1,0);c.Word(2,0);c.Emit(0x3d,0x4c);Load(c,12,252);Load(c,11,254);c.Word(10,0);c.Emit(0x9b,1);
   c.Mark("origin");c.Word(15,originAddress);c.Emit(1);c.Mark("point");c.Word(15,pointAddress);c.Emit(1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=Size,"Gap repair exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}





