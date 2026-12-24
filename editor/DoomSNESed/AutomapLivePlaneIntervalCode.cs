namespace DoomSNESed {
 // Private combined native-plane read and exact interval query, no ROM tables.
 // WidePlane context grows to40 bytes: saved outer return36, saved width38.
 // ROMB:R14 plane; R8 remaining width; R12 strict comparison; R13 context.
 // R9 distance/R10 classification; R8/R11..R14/banks preserved except R14+=8.
 // Writes only context12..39, with input coordinate/steps0..11 untouched.
 public static class AutomapLivePlaneIntervalCode {
  public const int Plane=48,Boundary=Plane+AutomapWidePlaneCode.Size,Size=Boundary+AutomapWideBoundaryCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int offset){c.Word(0,offset);c.Emit(0xbd,0x50);}
  public static byte[] Build(int address){return Build(address,false);}
  public static byte[] BuildFromContext(int address){return Build(address,true);}
  static byte[] Build(int address,bool planeInContext){
   Bin.Require(address>=0&&address+Size<=65536,"Live map interval crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);Pointer(c,36);c.Emit(0xbb,0x30);Pointer(c,38);c.Emit(0xb8,0x30);
   c.Call("plane","planeReturn");Pointer(c,38);c.Emit(0x18,0x40);c.Call("boundary","boundaryReturn");Pointer(c,36);c.Emit(0x1b,0x40,0x9b,1);
   Bin.Require(c.Bytes.Count<=Plane,"Live map interval wrapper exceeds plane offset.");while(c.Bytes.Count<Plane)c.Emit(1);
   c.Mark("plane");c.Emit(planeInContext?AutomapWidePlaneCode.BuildFromContext(address+Plane):AutomapWidePlaneCode.Build(address+Plane));c.Mark("boundary");c.Emit(AutomapWideBoundaryCode.Build(address+Boundary));c.Finish();return c.Bytes.ToArray();
  }
 }
}

