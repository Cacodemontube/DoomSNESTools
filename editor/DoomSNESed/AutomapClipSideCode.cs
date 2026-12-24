namespace DoomSNESed {
 // Private polygon-only side evaluator. Same ABI/context as WidePlane side.
 // Axis-aligned planes divide both endpoint sides by the SAME positive
 // coefficient magnitude, preserving sign/zero and exact Q16 crossing ratios.
 // Other planes use the original exact48-bit evaluator. No row-delta callers.
 public static class AutomapClipSideCode {
  public const int Fallback=204,Size=Fallback+AutomapWidePlaneCode.SideSize,FixedFallback=184,FixedSize=FixedFallback+AutomapWidePlaneCode.FixedSideSize;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  public static int EntryBytes {get;private set;}
  public static byte[] Build(int address,int fixedContext=-1){
   int fallback=fixedContext>=0?FixedFallback:Fallback,size=fixedContext>=0?FixedSize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Clipping side crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Load(c,4,26);Load(c,6,30);c.Emit(0xb4,0xc4);c.If(9,"xAxis");c.Emit(0xb6,0xc6);c.If(8,"fallback");
   c.Word(10,0);c.Emit(0xb4,0xc4);c.If(10,"ySignReady");c.Word(10,1);c.Mark("ySignReady");Pointer(c,6,4);Load(c,4,24);c.Jump("difference");
   c.Mark("xAxis");c.Word(10,0);c.Emit(0xb6,0xc6);c.If(9,"zero");c.If(11,"xSignReady");c.Word(10,1);c.Mark("xSignReady");Pointer(c,6,0);Load(c,4,28);
   c.Mark("difference");c.Emit(0x12,0x46,0xd6,0xd6,0x11,0x46,0x13,0xb4,0xc0,0x23,0x95,0x24,0x4d);c.Word(5,0xff00);c.Emit(0x24,0x75,0x22,0x64,0x21,0x3d,0x63,0x29,0xb2,0x28,0xb1);
   c.Word(7,0);c.Emit(0xb8,0xc8);c.If(10,"extended");c.Word(7,65535);c.Mark("extended");c.Emit(0xba,0xca);c.If(9,"store");
   c.Emit(0x27,0x4f,0x28,0x4f,0x29,0x4f,0x29,0x3e,0x51);c.Word(0,0);c.Emit(0x28,0x3d,0x50,0x27,0x3d,0x50);c.Jump("store");
   c.Mark("zero");c.Word(7,0);c.Word(8,0);c.Word(9,0);
   c.Mark("store");Pointer(c,1,12);c.Emit(0xb9,0x31,0xd1,0xd1,0xb8,0x31,0xd1,0xd1,0xb7,0x31,0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=fallback,"Clipping side exceeds fallback offset.");while(c.Bytes.Count<fallback)c.Emit(1);c.Mark("fallback");c.Emit(AutomapWidePlaneCode.BuildSideFromContext(address+fallback,fixedContext));c.Finish();return c.Bytes.ToArray();
  }
 }
}




