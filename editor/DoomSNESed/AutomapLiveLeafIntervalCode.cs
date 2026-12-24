namespace DoomSNESed {
 // Private leaf containment/span query. Map ROMB, R9=area pointer, R8=width,
 // R13=context(88 bytes), Q8 coordinates/steps at0..11. Reads native area
 // count/segment offset/sector and every wall. Returns R8=min wall interval,
 // R9=sector or FFFF outside, R10=valid status. Empty/invalid sectors or wall
 // deltas return invalid status; callers must not paint such a result.
 // R11/R12/R13 and banks preserved; R14 scratch. Context12..39/54..87 scratch.
 // BSP ancestry and global bounds are separate; no production hook installed.
 public static class AutomapLiveLeafIntervalCode {
  public const int Wall=272,Size=Wall+AutomapLiveWallIntervalCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,1,offset);c.Emit((byte)(0xb0+r),0x31);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Live leaf interval crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);Store(c,11,74);Store(c,12,76);Store(c,8,78);
   c.Emit(0x2e,0xb9,0x12,0xef,0xde);Store(c,2,80);c.Emit(0xb2,0xc2);c.If(9,"invalid");
   c.Emit(0x19,0xef,0xde,0x29,0x3d,0xef,0xde);Store(c,9,86);c.Emit(0x19,0xef);Store(c,9,84);
   c.Word(0,205);c.Emit(0xb9,0x3f,0x60);c.If(13,"invalid");c.Word(2,1);Store(c,2,82);
   Load(c,9,86);c.Emit(0x3d,0xa0,0x44,0x1e,0x59);c.Word(0,11);c.Emit(0x2e,0x50);
   c.Mark("wall");Load(c,8,78);c.Call("wallInterval","wallReturn");c.Emit(0xb6,0xc6);c.If(9,"invalid");Store(c,9,78);
   c.Emit(0xba,0xca);c.If(9,"keepInside");c.Word(2,0);Store(c,2,82);c.Mark("keepInside");
   Load(c,2,80);c.Emit(0xe2);Store(c,2,80);c.Emit(0xb2,0xc2);c.If(8,"wall");
   Load(c,9,84);Load(c,2,82);c.Emit(0xb2,0xc2);c.If(8,"valid");c.Word(9,65535);
   c.Mark("valid");c.Word(10,1);c.Jump("return");
   c.Mark("invalid");c.Word(9,65535);c.Word(10,0);
   c.Mark("return");Load(c,8,78);Load(c,12,76);Load(c,11,74);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Wall,"Live leaf wrapper exceeds wall offset.");while(c.Bytes.Count<Wall)c.Emit(1);c.Mark("wallInterval");c.Emit(AutomapLiveWallIntervalCode.Build(address+Wall));c.Finish();return c.Bytes.ToArray();
  }
 }
}

