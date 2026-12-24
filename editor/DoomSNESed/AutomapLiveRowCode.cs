namespace DoomSNESed {
 // Private complete72-pixel native automap row. R13=context(928B), rowR9,
 // Q8 row-origin/steps0..11 and initialized map bounds90..105. Draws live
 // sector floor colors from native RAM3088+sector*14 with the caller's8bpp
 // bitmap/POR state. Outside spans leave pixels unchanged. R10=valid status.
 // Clips once to the map rectangle, queries regions only inside that interval.
 // Uses an ordered BSP cursor with a bounded128-entry pending-branch stack.
 // Updates Q8 coordinates0..7 to the end of row; scratch12..89/110..927.
 // R11/R12/R13/RAMB/PBR/POR preserved; ROMB/R14/other registers scratch.
 public static class AutomapLiveRowCode {
  public const int Clip=576,Region=Clip+AutomapLiveRowClipCode.Size,Span=Region+AutomapLiveRegionIntervalCode.CursorSize,Size=Span+AutomapSectorSpanCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int offset){c.Word(0,offset);c.Emit(0xbd,0x50);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,offset);c.Emit((byte)(0xb0+r),0x30);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,offset);c.Emit((byte)(0x10+r),0x40);}
  static void Advance(AutomapSectorPolygonCode.Code c,int coordinate,int step){
   Load(c,6,step);Load(c,9,122);c.Emit(0x15,0xb9,0x3d,0x9f);Load(c,2,coordinate);Load(c,1,coordinate+2);
   c.Emit(0x22,0x54,0x21,0x3d,0x55);Store(c,2,coordinate);Store(c,1,coordinate+2);
  }
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Live automap row crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);Store(c,11,116);Store(c,9,120);c.Word(2,0);Store(c,2,118);
   c.Word(0,144);c.Emit(0xb9,0x3f,0x60);c.If(13,"invalid");
   c.Word(2,0);Store(c,2,134);
   c.Call("clip","clipReturn");Store(c,8,132);c.Emit(0xba,0xca);c.If(9,"finish");Store(c,7,118);Store(c,7,122);Advance(c,0,8);Advance(c,4,10);
   c.Mark("run");Load(c,2,118);Load(c,8,132);c.Emit(0x28,0x62);c.Call("region","regionReturn");
   c.Emit(0xba,0xca);c.If(9,"invalid");Store(c,8,122);Load(c,2,118);c.Emit(0x22,0x58);Store(c,2,124);
   c.Word(0,65535);c.Emit(0xb9,0x3f,0x60);c.If(9,"advance");
   c.Emit(0xa6,14,0x10,0xb9,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x20,0x51,0x3d,0x40,0x27,0xb0);
   Load(c,1,118);Load(c,2,120);Load(c,3,124);c.Emit(0x20,0xb7);c.Call("span","spanReturn");
   c.Mark("advance");Advance(c,0,8);Advance(c,4,10);Load(c,2,124);Store(c,2,118);Load(c,3,132);c.Emit(0xb2,0x3f,0x63);c.If(12,"run");
   c.Mark("finish");Load(c,2,118);c.Word(9,72);c.Emit(0x29,0x62);Store(c,9,122);Advance(c,0,8);Advance(c,4,10);
   c.Word(10,1);c.Jump("return");c.Mark("invalid");c.Word(10,0);
   c.Mark("return");Load(c,11,116);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Clip,"Live row wrapper exceeds clip offset.");while(c.Bytes.Count<Clip)c.Emit(1);
   c.Mark("clip");c.Emit(AutomapLiveRowClipCode.Build(address+Clip));c.Mark("region");c.Emit(AutomapLiveRegionIntervalCode.BuildWithCursor(address+Region));c.Mark("span");c.Emit(AutomapSectorSpanCode.Build(true));c.Finish();return c.Bytes.ToArray();
  }
 }
}

