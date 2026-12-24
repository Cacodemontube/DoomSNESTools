namespace DoomSNESed {
 // Private fixed-point polygon edge intersection. R13=context(40B): signed32
 // Q8 A(x/y) at0/4, B at8/12, signed48 plane sides at16/22; opposite signs or
 // zero required. Outputs X/Y at28/32, saved link36 and Q16 fraction38 scratch.
 // Coordinate differences must fit signed32. Zero sides copy exact endpoints.
 // Otherwise A+floor((B-A)*floor(abs(sideA)*65536/(absA+absB))/65536).
 // Inputs/R11/R12/R13 and RAM/banks outside28..39 preserved; other regs scratch.
 public static class AutomapClipIntersectionCode {
  public const int Ratio=448,Scale=Ratio+AutomapWideRatioCode.Size,Size=Scale+AutomapQ16ScaleCode.Size;
  public const int FixedRatio=312,FixedSize=FixedRatio+AutomapWideRatioCode.Size+AutomapQ16ScaleCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int offset){AutomapContextCode.Pointer(c,0,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  static void Absolute(AutomapSectorPolygonCode.Code c,int high,int mid,int low,string label){
   c.Emit((byte)(0xb0+high),(byte)(0xc0+high));c.If(10,label);
   c.Emit((byte)(0x20+high),0x4f,(byte)(0x20+mid),0x4f,(byte)(0x20+low),0x4f,(byte)(0x20+low),0x3e,0x51);c.Word(0,0);
   c.Emit((byte)(0x20+mid),0x3d,0x50,(byte)(0x20+high),0x3d,0x50);c.Mark(label);
  }
  static void Coordinate(AutomapSectorPolygonCode.Code c,int offset,int output,string label){
   Load(c,2,8+offset);Load(c,1,10+offset);Load(c,4,offset);Load(c,5,offset+2);c.Emit(0x22,0x64,0x21,0x3d,0x65);Load(c,6,38);c.Call("scale",label);
   Load(c,2,offset);Load(c,1,offset+2);c.Emit(0x28,0x52,0x27,0x3d,0x51);Store(c,8,output);Store(c,7,output+2);
  }
  static void Copy(AutomapSectorPolygonCode.Code c,int offset){for(int i=0;i<8;i+=2){Load(c,2,offset+i);Store(c,2,28+i);}}
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address,int fixedContext=-1){
   int ratio=fixedContext>=0?FixedRatio:Ratio,scale=ratio+AutomapWideRatioCode.Size,size=fixedContext>=0?FixedSize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Polygon intersection crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,36);
   Load(c,3,16);Load(c,2,18);Load(c,1,20);Load(c,6,22);Load(c,5,24);Load(c,4,26);
   c.Emit(0xb1,0xc2,0x20,0xc3);c.If(9,"endpointA");c.Emit(0xb4,0xc5,0x20,0xc6);c.If(9,"endpointB");
   Absolute(c,1,2,3,"aPositive");Absolute(c,4,5,6,"bPositive");c.Emit(0x26,0x53,0x25,0x3d,0x52,0x24,0x3d,0x51);c.Call("ratio","ratioReturn");Store(c,7,38);
   Coordinate(c,0,28,"xScaled");Coordinate(c,4,32,"yScaled");c.Jump("return");
   c.Mark("endpointA");Copy(c,0);c.Jump("return");c.Mark("endpointB");Copy(c,8);
   c.Mark("return");Load(c,11,36);c.Emit(0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=ratio,"Polygon intersection exceeds ratio offset.");while(c.Bytes.Count<ratio)c.Emit(1);
   c.Mark("ratio");c.Emit(AutomapWideRatioCode.Build(address+ratio));c.Mark("scale");c.Emit(AutomapQ16ScaleCode.Build(address+scale));c.Finish();return c.Bytes.ToArray();
  }
 }
}




