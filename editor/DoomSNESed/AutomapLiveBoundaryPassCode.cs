namespace DoomSNESed {
 // After polygon fill, snapshot rows in dead cursor scratch and check only
 // recorded boundary buckets. Neighbors select candidates, never authorize paint.
 // Original rows prevent propagation; full exact Q8 geometry guards every PLOT.
 internal static class AutomapLiveBoundaryPassCode {
 internal const int Size=576;
 static void Load(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
 static void Store(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
 static void Advance(AutomapSectorPolygonCode.Code c,int coordinate,int step){
  Load(c,6,step);Load(c,9,238);c.Emit(0x15,0xb9,0x3d,0x9f);Load(c,2,coordinate);Load(c,1,coordinate+2);c.Emit(0x22,0x54,0x21,0x3d,0x55);Store(c,2,coordinate);Store(c,1,coordinate+2);
 }
 static void IsFloor(AutomapSectorPolygonCode.Code c,string next){c.Emit(0xb4,0xc4);c.If(9,next);c.Word(0,129);c.Emit(0xb4,0x3f,0x60);c.If(8,"candidate");}
 static void RowPointer(AutomapSectorPolygonCode.Code c,int offset,int delta){Load(c,3,offset);c.Emit(0x10,0xb1,0x51,0x23,0x50);if(delta!=0){c.Word(0,delta);c.Emit(0x23,0x50);}}
 internal static byte[] Build(int address,int context,int origin,int point,bool skipEmpty=false,int rowSnapshot=-1){
  int size=Size+(skipEmpty?64:0);
  Bin.Require(address>=0&&address+size<=65536&&context>=0&&context+AutomapLiveBoundaryMaskCode.WorkspaceSize<=65536&&origin>=0&&origin+AutomapInverseRowCode.CompactSize<=65536&&point>=0&&point+AutomapLivePolygonPointCode.Size<=65536,"Boundary pass exceeds native program/workspace.");
  var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);Store(c,11,254);Store(c,12,252);if(skipEmpty){Load(c,2,224);c.Emit(0xb2,0xc2);c.If(9,"done");}c.Word(12,0);c.Word(3,context+256);Store(c,3,236);c.Word(3,context+400);Store(c,3,240);
  c.Mark("row");if(skipEmpty){c.Emit(0x20,0xbc,0x20,0x50);c.Word(1,context+3040);c.Emit(0x21,0x50,0x12,0x41,0xd1,0xd1,0x13,0x41,0xb2,0xc3);c.If(9,"finishRow");}c.Word(1,0);c.Emit(0x22,0xbc);Load(c,3,236);
  if(rowSnapshot>=0)c.Call("packedRow","snapshotted");else {c.Mark("snapshot");c.Emit(0x14,0x3d,0x4c,0xb4,0x33,0xd3,0xd3,0xd1);c.Word(0,72);c.Emit(0xb1,0x3f,0x60);c.If(12,"snapshot");}c.Word(1,0);
  {c.Emit(0x10,0xbc,0x5c);c.Word(3,context+3040);c.Emit(0x23,0x50,0x12,0x43);Store(c,2,222);c.Word(2,1);Store(c,2,220);
   c.Mark("block");Load(c,2,222);Load(c,3,220);c.Emit(0xb2,0x73);c.If(8,"pixel");c.Word(0,8);c.Emit(0x21,0x50);c.Jump("blockDone");}
  c.Mark("pixel");RowPointer(c,236,0);c.Emit(0x14,0x43,0xb4,0xc4);c.If(9,"neighbors");c.Word(0,129);c.Emit(0xb4,0x3f,0x60);c.If(8,"next");
  c.Mark("neighbors");c.Emit(0xb1,0xc1);c.If(9,"right");RowPointer(c,236,-2);c.Emit(0x14,0x43);IsFloor(c,"right");
  c.Mark("right");c.Word(0,71);c.Emit(0xb1,0x3f,0x60);c.If(9,"up");RowPointer(c,236,2);c.Emit(0x14,0x43);IsFloor(c,"up");
  c.Mark("up");c.Emit(0xbc,0xcc);c.If(9,"down");RowPointer(c,240,0);c.Emit(0x14,0x43);IsFloor(c,"down");
  c.Mark("down");c.Word(0,143);c.Emit(0xbc,0x3f,0x60);c.If(9,"next");c.Emit(0x22,0xbc,0xd2,0x14,0x3d,0x4c);IsFloor(c,"next");c.Jump("next");
  c.Mark("candidate");Store(c,1,238);Load(c,7,8);Load(c,8,10);c.Emit(0x29,0xbc);c.Call("origin","originDone");Store(c,2,0);Store(c,1,2);Store(c,4,4);Store(c,3,6);Advance(c,0,8);Advance(c,4,10);
  c.Call("point","pointDone");c.Emit(0xba,0xca);c.If(9,"restore");c.Word(0,65535);c.Emit(0xb9,0x3f,0x60);c.If(9,"restore");
  c.Emit(0xa6,14,0x10,0xb9,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x20,0x51,0x3d,0x40,0xb0,0x4e);Load(c,1,238);c.Emit(0x22,0xbc,0x4c);
  c.Mark("restore");Load(c,1,238);
  c.Mark("next");c.Emit(0xd1);
  {c.Word(3,7);c.Emit(0xb1,0x73);c.If(8,"pixel");c.Mark("blockDone");Load(c,2,220);c.Emit(0x22,0x52);Store(c,2,220);}
  c.Word(0,72);c.Emit(0xb1,0x3f,0x60);c.If(12,"block");c.Mark("finishRow");Load(c,2,236);Load(c,3,240);Store(c,3,236);Store(c,2,240);c.Emit(0xdc);c.Word(0,144);c.Emit(0xbc,0x3f,0x60);c.If(12,"row");
  c.Mark("done");c.Word(1,0);c.Word(2,0);c.Emit(0x3d,0x4c);Load(c,12,252);Load(c,11,254);c.Word(10,0);c.Emit(0x9b,1);
  c.Mark("origin");c.Word(15,origin);c.Emit(1);c.Mark("point");c.Word(15,point);c.Emit(1);
  if(rowSnapshot>=0){c.Mark("packedRow");c.Word(15,rowSnapshot);c.Emit(1);}
  Bin.Require(c.Bytes.Count<=size,"Boundary pass too large");while(c.Bytes.Count<size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
 }
 }
}
