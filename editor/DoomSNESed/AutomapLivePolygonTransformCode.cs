namespace DoomSNESed {
 // Private batch native-forward transform baseline. Q8 coordinates are rounded
 // to nearest native signed16 world vertices (ties toward positive) BEFORE the exact retail transform.
 // Integer source vertices still match retail wrapping/FMULT/ROL exactly;
 // fractional clipping-edge alignment still requires full raster validation.
 // R8=count0..32,R6=input Q8 vertices,R10=output signed16 XY (4B each),
 // R13=context216B. Writes context202..215 and output only. Disjoint buffers.
 // Returns R8=count,R6=original output,R10=valid; preserves R11/R12/R13/banks.
 public static class AutomapLivePolygonTransformCode {
  public const int Transform=272,Size=Transform+AutomapSectorTransformCode.Size;
  public const int FixedTransform=192,FixedSize=FixedTransform+AutomapSectorTransformCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  static void ReadFloor(AutomapSectorPolygonCode.Code c,int target){c.Emit(0xd1,(byte)(0x10+target),0x3d,0x41,0xd1,0x14,0x3d,0x41,0x24,0x4d,(byte)(0x20+target),0xc4);}
  static void Round(AutomapSectorPolygonCode.Code c,int target,string label){c.Word(4,128);c.Emit(0xb5,0x74);c.If(9,label);c.Emit((byte)(0xd0+target));c.Mark(label);}
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address,int fixedContext=-1){
   int transform=fixedContext>=0?FixedTransform:Transform,size=fixedContext>=0?FixedSize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Polygon transform crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,202);Store(c,12,204);Store(c,6,206);Store(c,10,208);Store(c,10,214);Store(c,8,210);Store(c,8,212);
   c.Word(0,33);c.Emit(0xb8,0x3f,0x60);c.If(13,"invalid");c.Emit(0xb8,0xc8);c.If(9,"valid");
   c.Mark("vertex");Load(c,1,206);c.Emit(0x15,0x3d,0x41);ReadFloor(c,2);Round(c,2,"xRounded");c.Emit(0xd1,0xd1,0x15,0x3d,0x41);ReadFloor(c,3);Round(c,3,"yRounded");c.Emit(0xd1,0xd1);Store(c,1,206);
   c.Call("transform","transformed");Load(c,1,208);c.Emit(0xb2,0x31,0xd1,0xd1,0xb3,0x31,0xd1,0xd1);Store(c,1,208);
   Load(c,2,212);c.Emit(0xe2);Store(c,2,212);c.Emit(0xb2,0xc2);c.If(8,"vertex");
   c.Mark("valid");Load(c,8,210);c.Word(10,1);c.Jump("return");c.Mark("invalid");c.Word(8,0);c.Word(10,0);
   c.Mark("return");Load(c,6,214);Load(c,12,204);Load(c,11,202);c.Emit(0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=transform,"Batch transform exceeds transform offset.");while(c.Bytes.Count<transform)c.Emit(1);c.Mark("transform");c.Emit(AutomapSectorTransformCode.Build());c.Finish();return c.Bytes.ToArray();
  }
 }
}






