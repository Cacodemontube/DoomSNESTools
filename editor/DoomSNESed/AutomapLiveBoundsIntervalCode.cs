namespace DoomSNESed {
 // Private Q8 map-rectangle interval query. R13=context(114B), input coordinates
 // and steps0..11, initialized minX/maxX/minY/maxY90..105, widthR8(1..72).
 // Returns R8 safe width/R10 inside flag. An outside halfplane permits early
 // return: the whole rectangle stays outside until that plane changes side.
 // Coordinate-minus-bound must fit signed32 throughout the queried row.
 // Only context110..113 written. R11/R12/R13 and banks preserved; R14 scratch.
 public static class AutomapLiveBoundsIntervalCode {
  public const int Boundary=768,Size=Boundary+AutomapSectorBoundaryCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,1,offset);c.Emit((byte)(0xb0+r),0x31);}
  static void Plane(AutomapSectorPolygonCode.Code c,int coordinate,int bound,int step,bool upper,string label){
   Load(c,2,coordinate);Load(c,1,coordinate+2);Load(c,4,bound);Load(c,3,bound+2);
   if(upper)c.Emit(0x12,0xb4,0x62,0x11,0xb3,0x3d,0x61);else c.Emit(0x22,0x64,0x21,0x3d,0x63);
   Load(c,6,step);c.Word(5,0);c.Emit(0xb6,0xc6);c.If(10,label+"Extended");c.Word(5,65535);c.Mark(label+"Extended");
   if(upper){c.Emit(0x25,0x4f,0x26,0x4f,0x26,0x3e,0x51);c.Word(4,0);c.Emit(0x25,0x3d,0x54);}
   c.Word(7,1);c.Emit(0xb1,0xc1);c.If(10,label+"Classified");c.Word(7,0);c.Mark(label+"Classified");
   Load(c,8,112);c.Call("boundary",label+"Boundary");Store(c,9,112);c.Emit(0xb7,0xc7);c.If(9,"outside");
  }
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Map bounds interval crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);Store(c,11,110);Store(c,8,112);
   Plane(c,0,90,8,false,"minX");Plane(c,0,94,8,true,"maxX");Plane(c,4,98,10,false,"minY");Plane(c,4,102,10,true,"maxY");
   c.Word(10,1);c.Jump("return");c.Mark("outside");c.Word(10,0);
   c.Mark("return");Load(c,8,112);Load(c,11,110);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Boundary,"Map bounds wrapper exceeds boundary offset.");while(c.Bytes.Count<Boundary)c.Emit(1);c.Mark("boundary");c.Emit(AutomapSectorBoundaryCode.Build(address+Boundary));c.Finish();return c.Bytes.ToArray();
  }
 }
}
