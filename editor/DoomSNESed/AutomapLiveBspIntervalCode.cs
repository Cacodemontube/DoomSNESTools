namespace DoomSNESed {
 // Private live BSP query. Q8 coordinates/steps in context0..11 at R13,
 // remaining width R8(1..72). Native EMBSP/EMBSPR/EMAREAS RAM symbols used.
 // R9=area ROM pointer, R8=constant-leaf span width, R10=1 on success;
 // cyclic/deep trees return FFFF/status0. No wall containment test yet.
 // Context scratch12..53 only. R11/R12/R13 and RAMB/PBR preserved; ROMB
 // becomes the native map bank; other registers/flags/cache scratch.
 public static class AutomapLiveBspIntervalCode {
  public const int Interval=512,Size=Interval+AutomapLivePlaneIntervalCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,1,offset);c.Emit((byte)(0xb0+r),0x31);}
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Live BSP query crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);Store(c,11,40);Store(c,8,42);Store(c,12,52);c.Word(12,0);
   c.Word(0,0x7e);c.Emit(0x3d,0x40,0x3f,0xdf,0x3d,0xa9,0x40);Store(c,9,44);c.Word(2,128);Store(c,2,46);
   c.Mark("node");Load(c,9,44);c.Emit(0xb9,0xc9);c.If(11,"leaf");
   Load(c,2,46);c.Emit(0xb2,0xc2);c.If(9,"failure");c.Emit(0xe2);Store(c,2,46);
   c.Emit(0x3d,0xa0,0x3e,0x1e,0x59);Load(c,8,42);c.Call("interval","intervalReturn");Store(c,9,42);
   c.Emit(0xba,0xca);c.If(9,"right");c.Word(0,8);c.Jump("child");c.Mark("right");c.Word(0,18);
   c.Mark("child");c.Emit(0x2e,0x50,0x19,0xef,0xde,0x29,0x3d,0xef);Store(c,9,44);
   c.Jump("node");
   c.Mark("leaf");c.Emit(0x3d,0xa0,0x41,0x29,0x50);c.Word(10,1);c.Jump("return");
   c.Mark("failure");c.Word(9,65535);c.Word(10,0);
   c.Mark("return");Load(c,8,42);Load(c,12,52);Load(c,11,40);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Interval,"Live BSP wrapper exceeds interval offset.");while(c.Bytes.Count<Interval)c.Emit(1);c.Mark("interval");c.Emit(AutomapLivePlaneIntervalCode.Build(address+Interval));c.Finish();return c.Bytes.ToArray();
  }
 }
}
