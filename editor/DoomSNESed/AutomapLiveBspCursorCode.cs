namespace DoomSNESed {
 // Private ordered BSP scanline cursor. R7=current screen X, R8=remaining
 // row width, R13=context(928B), Q8 current point/steps0..11. Reset word134
 // tozero for each new row. Calls must advance X by1..previous returned width.
 // Returns areaR9, constant-leaf widthR8, validR10. Uses bounded pending-branch
 // stack128x6B at160; nodes/endX/depth. No repeated root search within a row.
 // Writes only context12..39/134..927. R11/R12/R13/RAMB/PBR preserved;
 // ROMB becomes map bank. Failure clears init flag and returns FFFF/status0.
 public static class AutomapLiveBspCursorCode {
  public const int Interval=624,Size=Interval+AutomapLivePlaneIntervalCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,1,offset);c.Emit((byte)(0xb0+r),0x31);}
  static void Read(AutomapSectorPolygonCode.Code c,int r){c.Emit((byte)(0x10+r),0xef,0xde,(byte)(0x20+r),0x3d,0xef,0xde);}
  static void StackPointer(AutomapSectorPolygonCode.Code c){
   c.Emit(0xa6,6,0x10,0xb2,0x3d,0x86);c.Word(1,160);c.Emit(0x20,0x51,0x20,0x5d,0x21,0xb0);
  }
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Live BSP cursor crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);Store(c,11,146);Store(c,12,148);Store(c,7,152);c.Word(12,0);
   c.Word(0,0x7e);c.Emit(0x3d,0x40,0x3f,0xdf);Load(c,2,134);c.Emit(0xb2,0xc2);c.If(9,"initialize");
   Load(c,4,138);Load(c,2,152);c.Emit(0xb2,0x3f,0x64);c.If(12,"cached");
   Load(c,2,140);c.Emit(0xb2,0xc2);c.If(9,"failure");c.Emit(0xe2);Store(c,2,140);StackPointer(c);
   c.Emit(0x19,0x41,0xd1,0xd1,0x14,0x41,0xd1,0xd1,0x15,0x41);Store(c,9,142);Store(c,4,144);Store(c,5,150);c.Jump("node");
   c.Mark("initialize");c.Word(2,1);Store(c,2,134);c.Word(2,0);Store(c,2,140);Store(c,2,150);
   c.Emit(0x3d,0xa9,0x40);Store(c,9,142);Load(c,2,152);c.Emit(0x14,0xb8,0x52);Store(c,4,144);
   c.Mark("node");Load(c,9,142);c.Emit(0xb9,0xc9);c.If(11,"leaf");
   Load(c,2,150);c.Word(0,128);c.Emit(0xb2,0x3f,0x60);c.If(13,"failure");c.Emit(0xd2);Store(c,2,150);
   c.Emit(0x3d,0xa0,0x3e,0x1e,0x59);Load(c,8,144);Load(c,2,152);c.Emit(0x28,0x62);c.Call("interval","intervalReturn");Store(c,9,156);
   c.Word(0,8);c.Emit(0x2e,0x50);Read(c,4);c.Word(0,8);c.Emit(0x2e,0x50);Read(c,5);
   c.Emit(0xba,0xca);c.If(9,"negative");Store(c,4,142);Store(c,5,158);c.Jump("selected");
   c.Mark("negative");Store(c,5,142);Store(c,4,158);
   c.Mark("selected");Load(c,9,156);Load(c,8,144);Load(c,2,152);c.Emit(0x28,0x62,0xb9,0x3f,0x68);c.If(13,"node");
   Load(c,2,140);c.Word(0,128);c.Emit(0xb2,0x3f,0x60);c.If(13,"failure");
   Load(c,9,158);Load(c,4,144);Load(c,5,150);StackPointer(c);c.Emit(0xb9,0x31,0xd1,0xd1,0xb4,0x31,0xd1,0xd1,0xb5,0x31);
   c.Emit(0xd2);Store(c,2,140);Load(c,9,156);Load(c,2,152);c.Emit(0x29,0x52);Store(c,9,144);c.Jump("node");
   c.Mark("leaf");c.Emit(0x3d,0xa0,0x41,0x29,0x50);Store(c,9,136);Load(c,4,144);Store(c,4,138);
   c.Mark("cached");Load(c,9,136);Load(c,8,138);Load(c,2,152);c.Emit(0x28,0x62);c.Word(10,1);c.Jump("return");
   c.Mark("failure");c.Word(2,0);Store(c,2,134);c.Word(9,65535);c.Word(10,0);
   c.Mark("return");Load(c,12,148);Load(c,11,146);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Interval,"Live BSP cursor exceeds interval offset.");while(c.Bytes.Count<Interval)c.Emit(1);c.Mark("interval");c.Emit(AutomapLivePlaneIntervalCode.Build(address+Interval));c.Finish();return c.Bytes.ToArray();
  }
 }
}

