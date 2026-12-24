namespace DoomSNESed {
 // Private full72x144 table-free automap strip. Caller establishes native8bpp
 // bitmap/POR, ViewX/Y, strip minX, sin/cos/scale and map globals. R13=context
 // (934B). Returns R10 status. R11/R12/R13/RAMB/PBR/POR preserved; ROMB scratch.
 // Context0..89/106..933 scratch,90..105 initialized bounds. No game hook yet.
 public static class AutomapLiveStripCode {
  public const int Step=512,Bounds=Step+AutomapInverseStepCode.Size,Origin=Bounds+AutomapLiveBoundsCode.Size,Row=Origin+AutomapInverseRowCode.Size,Size=Row+AutomapLiveRowCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int offset){c.Word(0,offset);c.Emit(0xbd,0x50);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,offset);c.Emit((byte)(0xb0+r),0x30);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,offset);c.Emit((byte)(0x10+r),0x40);}
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Live automap strip crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);Store(c,11,928);Store(c,12,930);
   c.Call("step","stepReturn");c.Emit(0xb9,0xc9);c.If(9,"invalid");Store(c,7,8);Store(c,8,10);
   c.Call("bounds","boundsReturn");c.Emit(0xba,0xca);c.If(9,"invalid");c.Word(9,0);Store(c,9,932);
   c.Mark("drawRow");Load(c,7,8);Load(c,8,10);Load(c,9,932);c.Call("origin","originReturn");
   Store(c,2,0);Store(c,1,2);Store(c,4,4);Store(c,3,6);Load(c,9,932);c.Call("row","rowReturn");c.Emit(0xba,0xca);c.If(9,"invalid");
   Load(c,9,932);c.Emit(0xd9);Store(c,9,932);c.Word(0,144);c.Emit(0xb9,0x3f,0x60);c.If(12,"drawRow");c.Word(10,1);c.Jump("return");
   c.Mark("invalid");c.Word(10,0);
   c.Mark("return");Load(c,12,930);Load(c,11,928);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Step,"Live strip wrapper exceeds step offset.");while(c.Bytes.Count<Step)c.Emit(1);
   c.Mark("step");c.Emit(AutomapInverseStepCode.Build(address+Step));c.Mark("bounds");c.Emit(AutomapLiveBoundsCode.Build(address+Bounds));
   c.Mark("origin");c.Emit(AutomapInverseRowCode.Build());c.Mark("row");c.Emit(AutomapLiveRowCode.Build(address+Row));c.Finish();return c.Bytes.ToArray();
  }
 }
}
