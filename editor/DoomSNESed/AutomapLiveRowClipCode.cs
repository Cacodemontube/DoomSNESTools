namespace DoomSNESed {
 // Private exact rectangle clipping performed once per72-pixel row. Context
 // coordinates/steps0..11 and bounds90..105; R13=context(132B). Returns R7=lo,
 // R8=hi exclusive, R10=1 iff lo<hi; an empty row needs no BSP/wall queries.
 // Only context126..131 written. R11/R12/R13 and banks preserved; R14 scratch.
 // All coordinate-minus-bound values over the row must fit signed32.
 public static class AutomapLiveRowClipCode {
  public const int Boundary=704,Size=Boundary+AutomapSectorBoundaryCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){Pointer(c,1,offset);c.Emit((byte)(0xb0+r),0x31);}
  static void Plane(AutomapSectorPolygonCode.Code c,int coordinate,int bound,int step,bool upper,string label){
   Load(c,2,coordinate);Load(c,1,coordinate+2);Load(c,4,bound);Load(c,3,bound+2);
   if(upper)c.Emit(0x12,0xb4,0x62,0x11,0xb3,0x3d,0x61);else c.Emit(0x22,0x64,0x21,0x3d,0x63);
   Load(c,6,step);c.Word(5,0);c.Emit(0xb6,0xc6);c.If(10,label+"Extended");c.Word(5,65535);c.Mark(label+"Extended");
   if(upper){c.Emit(0x25,0x4f,0x26,0x4f,0x26,0x3e,0x51);c.Word(4,0);c.Emit(0x25,0x3d,0x54);}
   c.Word(7,1);c.Emit(0xb1,0xc1);c.If(10,label+"Classified");c.Word(7,0);c.Mark(label+"Classified");
   c.Word(8,72);c.Call("boundary",label+"Boundary");c.Emit(0xb7,0xc7);c.If(9,label+"Entering");
   Load(c,2,130);c.Emit(0xb9,0x3f,0x62);c.If(13,label+"Done");Store(c,9,130);c.Jump(label+"Done");
   c.Mark(label+"Entering");Load(c,2,128);c.Emit(0xb9,0x3f,0x62);c.If(12,label+"Done");Store(c,9,128);c.Mark(label+"Done");
  }
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Row rectangle clip crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);Store(c,11,126);c.Word(2,0);Store(c,2,128);c.Word(2,72);Store(c,2,130);
   Plane(c,0,90,8,false,"minX");Plane(c,0,94,8,true,"maxX");Plane(c,4,98,10,false,"minY");Plane(c,4,102,10,true,"maxY");
   Load(c,7,128);Load(c,8,130);c.Word(10,0);c.Emit(0xb7,0x3f,0x68);c.If(13,"return");c.Word(10,1);
   c.Mark("return");Load(c,11,126);c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Boundary,"Row clip wrapper exceeds boundary offset.");while(c.Bytes.Count<Boundary)c.Emit(1);c.Mark("boundary");c.Emit(AutomapSectorBoundaryCode.Build(address+Boundary));c.Finish();return c.Bytes.ToArray();
  }
 }
}

