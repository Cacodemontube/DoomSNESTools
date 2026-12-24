namespace DoomSNESed {
 // Private combined native wall decode/strict-plane interval query. Inputs
 // map ROMB:R14 segment, R13=context(74 bytes), R8 remaining width1..72.
 // R9 distance/R10 outside-plane classification(side>0), R6 valid status.
 // Width/return/R12/R13/banks preserved; R14 advances11. Invalid endpoint
 // deltas return status0/distance=width; caller must not paint such a result.
 // Context scratch12..39/54..73 only; coordinates/steps remain untouched.
 public static class AutomapLiveWallIntervalCode {
  public const int Wall=80,Interval=Wall+AutomapLiveWallPlaneCode.Size,Size=Interval+AutomapLivePlaneIntervalCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,1,offset);c.Emit((byte)(0xb0+r),0x31);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Live wall interval crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);Store(c,11,70);Store(c,12,72);c.Call("wall","wallReturn");
   c.Emit(0xba,0xca);c.If(9,"invalid");c.Word(12,1);c.Call("interval","intervalReturn");c.Word(6,1);c.Jump("return");
   c.Mark("invalid");c.Emit(0x29,0xb8);c.Word(10,0);c.Word(6,0);
   c.Mark("return");Load(c,12,72);Load(c,11,70);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Wall,"Live wall interval wrapper exceeds wall offset.");while(c.Bytes.Count<Wall)c.Emit(1);
   c.Mark("wall");c.Emit(AutomapLiveWallPlaneCode.Build(address+Wall));c.Mark("interval");c.Emit(AutomapLivePlaneIntervalCode.BuildFromContext(address+Interval));c.Finish();return c.Bytes.ToArray();
  }
 }
}

