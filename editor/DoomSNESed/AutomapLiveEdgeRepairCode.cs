namespace DoomSNESed {
 // Private per-polygon edge correction. Reads recorded raster row bounds/spans,
 // tests only first-1 and last, and paints only if the exact Q8 native sector
 // has this polygon's live floor color. No neighbor-color/closing heuristic.
 // Reuses existing3040B context; no additional geometry or bitmap-sized buffer.
 public static class AutomapLiveEdgeRepairCode {
  public const int Size=392;
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  static void Advance(AutomapSectorPolygonCode.Code c,int coordinate,int step){
   Load(c,6,step);Load(c,9,238);c.Emit(0x15,0xb9,0x3d,0x9f);Load(c,2,coordinate);Load(c,1,coordinate+2);
   c.Emit(0x22,0x54,0x21,0x3d,0x55);Store(c,2,coordinate);Store(c,1,coordinate+2);
  }
  public static int EntryBytes {get;private set;}
  public static byte[] Build(int address,int context,int originAddress,int pointAddress){
   Bin.Require(address>=0&&address+Size<=65536&&context>=0&&context+3040<=65536&&originAddress>=0&&originAddress+AutomapInverseRowCode.CompactSize<=65536&&pointAddress>=0&&pointAddress+AutomapLivePolygonPointCode.Size<=65536,"Edge repair exceeds bank/workspace.");
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);Store(c,11,254);Store(c,12,252);
   Load(c,12,2444);Load(c,2,2446);Store(c,2,236);c.Emit(0xbc,0x3f,0x62);c.If(6,"done");
   c.Mark("row");c.Word(2,0);Store(c,2,240);
   c.Mark("candidate");Load(c,2,240);c.Emit(0xbc,0x11,0x5c,0x21,0x51,0x22,0x52,0xb1,0x11,0x52);c.Word(0,context+2464);c.Emit(0x21,0x50,0x11,0x41);
   Load(c,2,240);c.Emit(0xb2,0xc2);c.If(8,"right");c.Emit(0xe1);c.Mark("right");
   c.Emit(0xb1,0xc1);c.If(11,"next");c.Word(0,72);c.Emit(0xb1,0x3f,0x60);c.If(13,"next");Store(c,1,238);
   c.Emit(0x22,0xbc,0x3d,0x4c,0x24,0xb0);Load(c,3,220);c.Emit(0xb4,0x3f,0x63);c.If(9,"next");
   Load(c,7,8);Load(c,8,10);c.Emit(0x29,0xbc);c.Call("origin","originDone");Store(c,2,0);Store(c,1,2);Store(c,4,4);Store(c,3,6);Advance(c,0,8);Advance(c,4,10);
   c.Call("point","pointDone");c.Emit(0xba,0xca);c.If(9,"next");c.Word(0,65535);c.Emit(0xb9,0x3f,0x60);c.If(9,"next");
   c.Emit(0xa6,14,0x10,0xb9,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x20,0x51,0x3d,0x40,0x24,0xb0);Load(c,3,220);c.Emit(0xb4,0x3f,0x63);c.If(8,"next");
   Load(c,1,238);c.Emit(0x22,0xbc,0xb3,0x4e,0x4c);
   c.Mark("next");Load(c,2,240);c.Emit(0xb2,0xc2);c.If(8,"nextRow");c.Word(2,1);Store(c,2,240);c.Jump("candidate");
   c.Mark("nextRow");c.Emit(0xdc);Load(c,2,236);c.Emit(0xbc,0x3f,0x62);c.If(7,"row");
   c.Mark("done");c.Word(1,0);c.Word(2,0);c.Emit(0x3d,0x4c);Load(c,12,252);Load(c,11,254);c.Word(10,0);c.Emit(0x9b,1);
   c.Mark("origin");c.Word(15,originAddress);c.Emit(1);c.Mark("point");c.Word(15,pointAddress);c.Emit(1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=Size,"Edge repair exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
