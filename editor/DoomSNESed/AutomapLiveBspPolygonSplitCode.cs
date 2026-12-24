namespace DoomSNESed {
 // Private BSP polygon split. ROMB:R14=node, R8=count,R9=input,
 // R6=left output,R7=right output; all three32-vertex buffers disjoint.
 // R13=context164B. Returns R6/R7=left/right counts,R8/R9=child refs,
 // R10=valid. Input unchanged; output invalid on failure, never paint it.
 // Left retains side>=0, right side<=0; boundary-only polygons may duplicate.
 // Context0..125/146..163 scratch; R11/R12/R13 and banks preserved.
 public static class AutomapLiveBspPolygonSplitCode {
  public const int Clip=320,Size=Clip+AutomapLivePolygonClipCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  static void Read(AutomapSectorPolygonCode.Code c){c.Emit(0x12,0xef,0xde,0x22,0x3d,0xef,0xde);}
  public const int SharedSize=Clip+4,FixedClip=216,FixedSharedSize=FixedClip+4;
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address){return BuildCore(address,-1);}
  public static byte[] BuildShared(int address,int clipAddress,int fixedContext=-1){Bin.Require(clipAddress>=0&&clipAddress+(fixedContext>=0?AutomapLivePolygonClipCode.FixedSize:AutomapLivePolygonClipCode.Size)<=65536,"Shared polygon clip address invalid.");return BuildCore(address,clipAddress,fixedContext);}
  static byte[] BuildCore(int address,int clipAddress,int fixedContext=-1){
   int clip=fixedContext>=0?FixedClip:Clip,size=clipAddress<0?clip+(fixedContext>=0?AutomapLivePolygonClipCode.FixedSize:AutomapLivePolygonClipCode.Size):clip+4;
   Bin.Require(address>=0&&address+size<=65536,"BSP polygon split crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,146);Store(c,12,162);Store(c,9,148);Store(c,6,150);Store(c,7,152);Store(c,8,154);
   for(int i=0;i<8;i+=2){Read(c);Store(c,2,24+i);}
   c.Word(0,8);c.Emit(0x2e,0x50);Read(c);Store(c,2,158);c.Word(0,8);c.Emit(0x2e,0x50);Read(c);Store(c,2,160);
   Load(c,8,154);Load(c,9,148);Load(c,10,150);c.Word(12,0);c.Call("clip","leftDone");c.Emit(0xb9,0xc9);c.If(9,"invalid");Store(c,8,156);
   Load(c,8,154);Load(c,9,148);Load(c,10,152);c.Word(12,1);c.Call("clip","rightDone");c.Emit(0xb9,0xc9);c.If(9,"invalid");c.Emit(0x27,0xb8);Load(c,6,156);Load(c,8,158);Load(c,9,160);c.Word(10,1);c.Jump("return");
   c.Mark("invalid");c.Word(6,0);c.Word(7,0);c.Word(8,65535);c.Word(9,65535);c.Word(10,0);
   c.Mark("return");Load(c,12,162);Load(c,11,146);c.Emit(0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=clip,"BSP split wrapper exceeds clip offset.");while(c.Bytes.Count<clip)c.Emit(1);c.Mark("clip");if(clipAddress<0)c.Emit(AutomapLivePolygonClipCode.Build(address+clip,fixedContext));else {c.Word(15,clipAddress);c.Emit(1);}c.Finish();return c.Bytes.ToArray();
  }
 }
}




