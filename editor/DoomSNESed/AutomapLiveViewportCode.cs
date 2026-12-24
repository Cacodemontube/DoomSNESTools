namespace DoomSNESed {
 // Private Q8 viewport initializer. Native heading/scale/view/strip globals
 // produce four world-space corners in context1536..1567. Context0..11 and
 // 226..229 scratch. R8=4,R10=1 valid; invalidscale R8=0,R10=0.
 // R11/R12/R13 and banks preserved. No raster or production hook.
 public static class AutomapLiveViewportCode {
  public const int Step=480,Origin=Step+AutomapInverseStepCode.CompactSize,Size=Origin+AutomapInverseRowCode.CompactSize;
  public const int FixedStep=288,FixedSize=FixedStep+AutomapInverseStepCode.CompactSize+AutomapInverseRowCode.CompactSize;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  static void Right(AutomapSectorPolygonCode.Code c,int coordinate,int step,int output){
   Load(c,6,step);c.Word(0,72);c.Emit(0x15,0x3d,0x9f);Load(c,2,coordinate);Load(c,1,coordinate+2);
   c.Emit(0x22,0x54,0x21,0x3d,0x55);Store(c,2,output);Store(c,1,output+2);
  }
  static void Row(AutomapSectorPolygonCode.Code c,int row,int left,int right,string name){
   Load(c,7,8);Load(c,8,10);c.Word(9,row);c.Call("origin",name);
   Store(c,2,0);Store(c,1,2);Store(c,4,4);Store(c,3,6);
   Store(c,2,left);Store(c,1,left+2);Store(c,4,left+4);Store(c,3,left+6);
   Right(c,0,8,right);Right(c,4,10,right+4);
  }
  public static int EntryBytes {get;private set;}
  public static byte[] Build(int address,int fixedContext=-1){
   int step=fixedContext>=0?FixedStep:Step,origin=step+AutomapInverseStepCode.CompactSize,size=fixedContext>=0?FixedSize:Size;
   Bin.Require(address>=0&&address+size<=65536,"Viewport initializer crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,226);Store(c,12,228);
   c.Call("step","stepped");c.Emit(0xb9,0xc9);c.If(9,"invalid");Store(c,7,8);Store(c,8,10);
   Row(c,0,1536,1544,"topOrigin");Row(c,144,1560,1552,"bottomOrigin");c.Word(8,4);c.Word(10,1);c.Jump("return");
   c.Mark("invalid");c.Word(8,0);c.Word(10,0);
   c.Mark("return");Load(c,12,228);Load(c,11,226);c.Emit(0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=step,"Viewport initializer exceeds step offset.");while(c.Bytes.Count<step)c.Emit(1);
   c.Mark("step");c.Emit(AutomapInverseStepCode.BuildCompact(address+step));c.Mark("origin");c.Emit(AutomapInverseRowCode.BuildCompact());c.Finish();return c.Bytes.ToArray();
  }
 }
}


