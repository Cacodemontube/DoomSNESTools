namespace DoomSNESed {
 // Private leaf polygon clip. R14=native area, R8=count, R9=input,
 // R10=alternate 32-vertex buffer, R13=context146B, ROMB=map bank.
 // Returns R8=count,R9=sector,R10=valid,R6=result buffer,R7=alternate.
 // Input polygon must already be clipped by viewport/BSP ancestry.
 // Both buffers may change; invalid/overflow results must never paint.
 // Context0..125/128..145 scratch; R11/R12/R13 and banks preserved.
 public static class AutomapLiveLeafPolygonCode {
  public const int Wall=364,Clip=Wall+AutomapLiveWallPlaneCode.Size,Size=Clip+AutomapLivePolygonClipCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  public const int SharedSize=Clip+4,FixedWall=248,FixedSharedSize=FixedWall+AutomapLiveWallPlaneCode.FixedSize+4;
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address){return BuildCore(address,-1);}
  public static byte[] BuildShared(int address,int clipAddress,int fixedContext=-1,int discoveryAddress=-1){Bin.Require(clipAddress>=0&&clipAddress+(fixedContext>=0?AutomapLivePolygonClipCode.FixedSize:AutomapLivePolygonClipCode.Size)<=65536,"Shared polygon clip address invalid.");return BuildCore(address,clipAddress,fixedContext,discoveryAddress);}
  static byte[] BuildCore(int address,int clipAddress,int fixedContext=-1,int discoveryAddress=-1){
   int extra=discoveryAddress>=0?32:0;
   int wall=extra+(fixedContext>=0?FixedWall:Wall),clip=wall+(fixedContext>=0?AutomapLiveWallPlaneCode.FixedSize:AutomapLiveWallPlaneCode.Size),size=clipAddress<0?clip+(fixedContext>=0?AutomapLivePolygonClipCode.FixedSize:AutomapLivePolygonClipCode.Size):clip+4;
   Bin.Require(address>=0&&address+size<=65536,"Live leaf polygon crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,128);Store(c,12,144);Store(c,9,138);Store(c,10,140);Store(c,8,142);
   c.Word(0,33);c.Emit(0xb8,0x3f,0x60);c.If(13,"invalid");
   c.Emit(0x12,0xef,0xde);Store(c,2,132);c.Emit(0xb2,0xc2);c.If(9,"invalid");
   c.Emit(0x19,0xef,0xde,0x29,0x3d,0xef,0xde);Store(c,9,136);c.Emit(0x19,0xef);Store(c,9,134);
   c.Word(0,205);c.Emit(0xb9,0x3f,0x60);c.If(13,"invalid");
   if(discoveryAddress>=0){c.Call("discovery","discoveryDone");c.Emit(0xba,0xca);c.If(8,"seen");c.Word(2,0);Store(c,2,142);c.Jump("valid");c.Mark("seen");}
   Load(c,9,136);c.Emit(0x3d,0xa0,0x44,0x1e,0x59);c.Word(0,11);c.Emit(0x2e,0x50);Store(c,14,136);
   c.Mark("nextWall");Load(c,8,142);c.Emit(0xb8,0xc8);c.If(9,"valid");
   Load(c,14,136);c.Call("wall","wallReturned");c.Emit(0xba,0xca);c.If(9,"invalid");Store(c,14,136);
   Load(c,8,142);Load(c,9,138);Load(c,10,140);c.Word(12,1);c.Call("clip","clipReturned");c.Emit(0xb9,0xc9);c.If(9,"invalid");Store(c,8,142);
   Load(c,2,138);Load(c,3,140);Store(c,3,138);Store(c,2,140);
   Load(c,2,132);c.Emit(0xe2);Store(c,2,132);c.Emit(0xb2,0xc2);c.If(8,"nextWall");
   c.Mark("valid");Load(c,8,142);Load(c,9,134);c.Word(10,1);c.Jump("return");
   c.Mark("invalid");c.Word(8,0);c.Word(9,65535);c.Word(10,0);
   c.Mark("return");Load(c,6,138);Load(c,7,140);Load(c,12,144);Load(c,11,128);c.Emit(0x9b,1);
   if(discoveryAddress>=0){c.Mark("discovery");c.Word(15,discoveryAddress);c.Emit(1);}
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=wall,"Leaf polygon wrapper exceeds wall offset.");while(c.Bytes.Count<wall)c.Emit(1);
   c.Mark("wall");c.Emit(AutomapLiveWallPlaneCode.Build(address+wall,fixedContext));c.Mark("clip");if(clipAddress<0)c.Emit(AutomapLivePolygonClipCode.Build(address+clip,fixedContext));else {c.Word(15,clipAddress);c.Emit(1);}c.Finish();return c.Bytes.ToArray();
  }
 }
}





