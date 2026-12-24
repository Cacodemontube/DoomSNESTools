namespace DoomSNESed {
 // Coarse boundary candidates only; exact BSP/wall lookup still authorizes fill.
 // 144 row masks and nine bit values use context3040..3345, within native floors.
 internal static class AutomapLiveBoundaryMaskCode {
 internal const int MarkSize=176,InitSize=64,WorkspaceSize=3346;
 static void Load(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
 static void Store(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
 static void Range(int address,int size,int context){Bin.Require(address>=0&&address+size<=65536&&context>=0&&context+WorkspaceSize<=65536&&WorkspaceSize<=AutomapSectorWorkspace.FloorRecord*AutomapSectorWorkspace.FloorCapacity,"Boundary mask exceeds native program/floor workspace.");}
 internal static byte[] BuildInit(int address,int context){Range(address,InitSize,context);
  var c=new AutomapSectorPolygonCode.Code(address,context);c.Word(1,context+3040);c.Word(2,0);c.Word(3,144);
  c.Mark("clear");c.Emit(0xb2,0x31,0xd1,0xd1,0xe3);c.If(8,"clear");c.Word(1,context+3328);c.Word(2,1);c.Word(3,9);
  c.Mark("table");c.Emit(0xb2,0x31,0xd1,0xd1,0x22,0x52,0xe3);c.If(8,"table");c.Emit(0x9b,1);
  Bin.Require(c.Bytes.Count<=InitSize,"Mask initializer too large");while(c.Bytes.Count<InitSize)c.Emit(1);c.Finish();return c.Bytes.ToArray();
 }
 internal static byte[] BuildMark(int address,int context){Range(address,MarkSize,context);
  var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);Store(c,11,254);Store(c,12,252);Load(c,12,2444);Load(c,2,2446);Store(c,2,236);c.Emit(0xbc,0x3f,0x62);c.If(6,"done");
  c.Mark("row");c.Word(2,0);Store(c,2,240);
  c.Mark("candidate");Load(c,2,240);c.Emit(0xbc,0x11,0x5c,0x21,0x51,0x22,0x52,0xb1,0x11,0x52);c.Word(0,context+2464);c.Emit(0x21,0x50,0x11,0x41);
  Load(c,2,240);c.Emit(0xb2,0xc2);c.If(8,"right");c.Emit(0xe1);c.Mark("right");c.Emit(0xb1,0xc1);c.If(11,"next");c.Word(0,72);c.Emit(0xb1,0x3f,0x60);c.If(13,"next");
  c.Emit(0x21,0x03,0x21,0x03,0x21,0x03,0x21,0x51);c.Word(0,context+3328);c.Emit(0x21,0x50,0x12,0x41,0x10,0xbc,0x5c);c.Word(1,context+3040);c.Emit(0x21,0x50,0x13,0x41,0x23,0xc2,0xb3,0x31);
  c.Mark("next");Load(c,2,240);c.Emit(0xb2,0xc2);c.If(8,"nextRow");c.Word(2,1);Store(c,2,240);c.Jump("candidate");
  c.Mark("nextRow");c.Emit(0xdc);Load(c,2,236);c.Emit(0xbc,0x3f,0x62);c.If(7,"row");
  c.Mark("done");Load(c,12,252);Load(c,11,254);c.Word(10,0);c.Emit(0x9b,1);
  Bin.Require(c.Bytes.Count<=MarkSize,"Mask marker too large");while(c.Bytes.Count<MarkSize)c.Emit(1);c.Finish();return c.Bytes.ToArray();
 }
 }
}
