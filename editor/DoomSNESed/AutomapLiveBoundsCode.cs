namespace DoomSNESed {
 // Private live map bounds initializer; no per-map ROM geometry table.
 // Native EMVERTEXES/EMNUMVERTEXES, map bank EMBSP+2; R13 context(110B).
 // Writes signed32 Q8 minX/maxX/minY/maxY at90/94/98/102, with one world-unit
 // margin matching the polygon builder. No signed16 margin overflow.
 // R10=valid status, count must be1..1056. Only context90..109 written;
 // R11/R12/R13 and RAMB/PBR preserved; ROMB becomes map bank, R14 scratch.
 public static class AutomapLiveBoundsCode {
  public const int Size=512;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,1,offset);c.Emit((byte)(0xb0+r),0x31);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  static void Bound(AutomapSectorPolygonCode.Code c,int source,int offset,bool lower){
   c.Emit(0x13,(byte)(0xb0+source),0xc0,0x23,0x95,0x14,(byte)(0xb0+source),0x4d);c.Word(5,0xff00);c.Emit(0x24,0x75);c.Word(5,256);
   c.Emit(0x24,(byte)(lower?0x65:0x55));c.Word(5,0);c.Emit(0x23,0x3d,(byte)(lower?0x65:0x55));
   Pointer(c,1,offset);c.Emit(0xb4,0x31,0xd1,0xd1,0xb3,0x31);
  }
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Live map bounds cross program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);Store(c,11,106);Store(c,12,108);
   c.Word(0,0x7e);c.Emit(0x3d,0x40,0x3f,0xdf,0x3d,0xac,0x47,0xbc,0xcc);c.If(9,"invalid");
   c.Word(0,1057);c.Emit(0xbc,0x3f,0x60);c.If(13,"invalid");
   c.Emit(0x3d,0xa0,0x42);c.Word(1,Rom.VertexRam);c.Emit(0x1e,0x51);
   c.Word(7,32767);c.Word(8,32768);c.Word(9,32767);c.Word(10,32768);
   c.Mark("vertex");c.Emit(0x11,0xef,0xde,0x21,0x3d,0xef,0xde,0x12,0xef,0xde,0x22,0x3d,0xef,0xde);
   c.Emit(0xb1,0x3f,0x67);c.If(6,"keepMinX");c.Emit(0x27,0xb1);c.Mark("keepMinX");
   c.Emit(0xb1,0x3f,0x68);c.If(7,"keepMaxX");c.Emit(0x28,0xb1);c.Mark("keepMaxX");
   c.Emit(0xb2,0x3f,0x69);c.If(6,"keepMinY");c.Emit(0x29,0xb2);c.Mark("keepMinY");
   c.Emit(0xb2,0x3f,0x6a);c.If(7,"keepMaxY");c.Emit(0x2a,0xb2);c.Mark("keepMaxY");c.Emit(0xec);c.If(8,"vertex");
   Bound(c,7,90,true);Bound(c,8,94,false);Bound(c,9,98,true);Bound(c,10,102,false);c.Word(10,1);c.Jump("return");
   c.Mark("invalid");c.Word(10,0);
   c.Mark("return");Load(c,12,108);Load(c,11,106);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Size,"Live map bounds exceed allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
