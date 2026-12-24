namespace DoomSNESed {
 // Private exact Q8 point query reusing the renderer's wall/side kernels.
 // Context0..7=input, returns R9=sector orFFFF outside,R10=1 valid/0 invalid.
 // Preserves R11/R12/R13 and RAM outside12..17/24..33/54..69/234..235/242..249.
 // Bounded128 internal nodes; invalid wall/count/sector never paints.
 public static class AutomapLivePolygonPointCode {
  public const int Size=352;
  public const int ColorSize=376;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  static void Read(AutomapSectorPolygonCode.Code c,int r){c.Emit((byte)(0x10+r),0xef,0xde,(byte)(0x20+r),0x3d,0xef,0xde);}
  internal static int PlayerEntry;public static int EntryBytes {get;private set;}
  public static byte[] Build(int address,int context,int wallAddress,int sideAddress,int desiredColor=-1,int discoveryAddress=-1,bool playerArea=false){
   int size=(desiredColor<0?Size:ColorSize)+(discoveryAddress>=0?32:0);
   Bin.Require(address>=0&&address+size<=65536&&context>=0&&context+250<=65536&&wallAddress>=0&&wallAddress+AutomapLiveWallPlaneCode.FixedSize<=65536&&sideAddress>=0&&sideAddress+AutomapClipSideCode.FixedSize<=65536&&(desiredColor<0||desiredColor<250),"Point query exceeds program/workspace bank.");
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);Store(c,11,234);c.Word(2,128);Store(c,2,248);c.Word(0,0x7e);c.Emit(0x3d,0x40,0x3f,0xdf,0x3d,0xa9,0x40);
   c.Mark("node");c.Emit(0xb9,0xc9);c.If(11,"leaf");Load(c,2,248);c.Emit(0xb2,0xc2);c.If(9,"invalid");c.Emit(0xe2);Store(c,2,248);
   c.Emit(0x3d,0xa0,0x3e,0x1e,0x59);for(int i=0;i<8;i+=2){Read(c,2);Store(c,2,24+i);}Store(c,14,246);c.Call("side","nodeSide");Load(c,14,246);
   c.Emit(0xb7,0xc7);c.If(11,"rightChild");c.Word(0,8);c.Jump("child");c.Mark("rightChild");c.Word(0,18);c.Mark("child");c.Emit(0x2e,0x50);Read(c,9);c.Jump("node");
   c.Mark("leaf");c.Emit(0x3d,0xa0,0x41,0x1e,0x59);if(playerArea){Load(c,2,228);c.Emit(0xb2,0xc2);c.If(9,"ordinaryLeaf");c.Word(0,3);c.Emit(0x2e,0x50);Store(c,14,226);c.Word(10,1);c.Jump("return");c.Mark("ordinaryLeaf");}c.Emit(0x12,0xef,0xde);Store(c,2,244);c.Emit(0xb2,0xc2);c.If(9,"invalid");Read(c,9);Store(c,9,246);c.Emit(0x19,0xef);Store(c,9,242);c.Word(0,205);c.Emit(0xb9,0x3f,0x60);c.If(13,"invalid");
   // The edge caller only wants one floor color. A different BSP leaf color
   // cannot be painted, so avoid decoding/testing all of its walls.
   if(desiredColor>=0){c.Emit(0xa6,14,0x10,0xb9,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x20,0x51,0x3d,0x40,0x24,0xb0);Load(c,3,desiredColor);c.Emit(0xb4,0x3f,0x63);c.If(8,"outside");}
   if(discoveryAddress>=0){c.Call("discovery","discoveryDone");c.Emit(0xba,0xca);c.If(9,"outside");}
   Load(c,9,246);c.Emit(0x3d,0xa0,0x44,0x1e,0x59);c.Word(0,11);c.Emit(0x2e,0x50);Store(c,14,246);
   c.Mark("wallLoop");Load(c,14,246);c.Call("wall","decoded");c.Emit(0xba,0xca);c.If(9,"invalid");Store(c,14,246);c.Call("side","wallSide");c.Emit(0xb7,0xc7);c.If(11,"insideWall");c.Emit(0xb7,0xc8,0x20,0xc9);c.If(8,"outside");
   c.Mark("insideWall");Load(c,2,244);c.Emit(0xe2);Store(c,2,244);c.Emit(0xb2,0xc2);c.If(8,"wallLoop");Load(c,9,242);c.Word(10,1);c.Jump("return");
   c.Mark("outside");c.Word(9,65535);c.Word(10,1);c.Jump("return");c.Mark("invalid");c.Word(9,65535);c.Word(10,0);
   c.Mark("return");if(playerArea){c.Word(2,0);Store(c,2,228);}Load(c,11,234);c.Emit(0x9b,1);
   c.Mark("wall");c.Word(15,wallAddress);c.Emit(1);c.Mark("side");c.Word(15,sideAddress);c.Emit(1);
   if(discoveryAddress>=0){c.Mark("discovery");c.Word(15,discoveryAddress);c.Emit(1);}
   PlayerEntry=-1;if(playerArea){PlayerEntry=address+c.Bytes.Count;Store(c,8,228);c.Word(15,address);c.Emit(1);}EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=size,"Point query exceeds allocation.");while(c.Bytes.Count<size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}




