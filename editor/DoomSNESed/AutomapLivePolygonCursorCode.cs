namespace DoomSNESed {
 // Private bounded DFS iterator, not a production hook. Context2304B:
 // scratch0..125/146..195, pending stack256..1535, polygon buffers1536/1792/2048.
 // Reset word164=0 and put viewport polygon into buffer1536; first R8=count.
 // Native map pointers7C/7E/80/82 supply BSP/bank/root/area bias.
 // Returns R10=1 leaf,0 exhausted,2 invalid; R8=count,R9=area,R6=buffer1536.
 // Resume next call with same context. Caller may alter all three polygon buffers
 // after a yield; pending siblings are separate. R11/R12/R13 preserved.
 // Max128 internal levels/16384 visited nodes/1280B stack; invalid result never paints.
 public static class AutomapLivePolygonCursorCode {
  public const int Split=944,Size=Split+AutomapLiveBspPolygonSplitCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Pointer(c,r,offset);}
  static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Load(c,r,offset);}
  static void Store(AutomapSectorPolygonCode.Code c,int r,int offset){AutomapContextCode.Store(c,r,offset);}
  static void Copy(AutomapSectorPolygonCode.Code c,string label){ // R1 dest,R2 source,R3 vertex count
   for(int i=0;i<2;i++)c.Emit(0x23,0x53);
   c.Mark(label);c.Emit(0x14,0x42,0xb4,0x31,0xd1,0xd1,0xd2,0xd2,0xe3,0xb3,0xc3);c.If(8,label);
  }
  public const int SharedSize=Split+4,FixedSplit=696,FixedSharedSize=FixedSplit+4;
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address){return BuildCore(address,-1);}
  public static byte[] BuildShared(int address,int splitAddress,int fixedContext=-1,int visibilityAddress=-1){Bin.Require(splitAddress>=0&&splitAddress+(fixedContext>=0?AutomapLiveBspPolygonSplitCode.FixedSharedSize:AutomapLiveBspPolygonSplitCode.SharedSize)<=65536,"Shared split address invalid.");return BuildCore(address,splitAddress,fixedContext,visibilityAddress);}
  static byte[] BuildCore(int address,int splitAddress,int fixedContext=-1,int visibilityAddress=-1){
   int split=(fixedContext>=0?FixedSplit:Split)+(visibilityAddress>=0?32:0),size=splitAddress<0?Size:split+4;
   Bin.Require(fixedContext<0||splitAddress>=0,"Fixed cursor needs a shared split kernel.");
   Bin.Require(address>=0&&address+size<=65536,"Polygon cursor crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address,fixedContext);c.Emit(2);Store(c,11,176);Store(c,12,178);
   c.Word(0,0x7e);c.Emit(0x3d,0x40,0x3f,0xdf);Load(c,2,164);c.Emit(0xb2,0xc2);c.If(9,"initialize");
   c.Word(0,4);c.Emit(0xb2,0x3f,0x60);c.If(9,"pop");c.Word(0,2);c.Emit(0xb2,0x3f,0x60);c.If(9,"exhausted");c.Jump("invalid");
   c.Mark("initialize");c.Word(0,33);c.Emit(0xb8,0x3f,0x60);c.If(13,"invalid");c.Word(0,3);c.Emit(0xb8,0x3f,0x60);c.If(12,"exhausted");Store(c,8,174);
   c.Word(2,0);Store(c,2,166);Store(c,2,170);Store(c,2,190);c.Emit(0x3d,0xa2,0x40);Store(c,2,168);
   c.Mark("node");Load(c,2,190);c.Word(0,16384);c.Emit(0xb2,0x3f,0x60);c.If(13,"invalid");c.Emit(0xd2);Store(c,2,190);
   Load(c,9,168);if(visibilityAddress>=0){c.Call("visibility","visibilityDone");c.Emit(0xba,0xca);c.If(9,"pop");}c.Emit(0xb9,0xc9);c.If(11,"leaf");Load(c,2,170);c.Word(0,128);c.Emit(0xb2,0x3f,0x60);c.If(13,"invalid");c.Emit(0xd2);Store(c,2,170);
   c.Emit(0x3d,0xa0,0x3e,0x1e,0x59);Load(c,8,174);Pointer(c,9,1536);Pointer(c,6,1792);Pointer(c,7,2048);c.Call("split","splitDone");c.Emit(0xba,0xca);c.If(9,"invalid");Store(c,6,180);Store(c,7,182);Store(c,8,184);Store(c,9,186);
   c.Word(0,3);c.Emit(0xb6,0x3f,0x60);c.If(12,"rightOnly");c.Emit(0xb7,0x3f,0x60);c.If(12,"leftOnly");
   Load(c,2,166);Load(c,3,182);for(int i=0;i<3;i++)c.Emit(0x23,0x53);c.Emit(0x15,0xb2,0x53);c.Word(0,6);c.Emit(0x25,0x50);Store(c,5,192);
   c.Word(0,1281);c.Emit(0xb5,0x3f,0x60);c.If(13,"invalid");Pointer(c,1,256);c.Emit(0x21,0x52);Pointer(c,2,2048);Load(c,3,182);Copy(c,"pushCopy");
   Load(c,4,186);c.Emit(0xb4,0x31,0xd1,0xd1);Load(c,4,170);c.Emit(0xb4,0x31,0xd1,0xd1);Load(c,4,182);c.Emit(0xb4,0x31);Load(c,2,192);Store(c,2,166);
   c.Mark("leftOnly");Load(c,2,184);Store(c,2,168);Load(c,3,180);Store(c,3,174);Pointer(c,1,1536);Pointer(c,2,1792);Copy(c,"leftCopy");c.Jump("node");
   c.Mark("rightOnly");Load(c,3,182);c.Word(0,3);c.Emit(0xb3,0x3f,0x60);c.If(12,"pop");Load(c,2,186);Store(c,2,168);Store(c,3,174);Pointer(c,1,1536);Pointer(c,2,2048);Copy(c,"rightCopy");c.Jump("node");
   c.Mark("pop");Load(c,2,166);c.Word(0,1281);c.Emit(0xb2,0x3f,0x60);c.If(13,"invalid");c.Emit(0xb2,0xc2);c.If(9,"exhausted");c.Word(0,6);c.Emit(0xb2,0x3f,0x60);c.If(12,"invalid");c.Emit(0x22,0x60);Store(c,2,192);Pointer(c,1,256);c.Emit(0x21,0x52);
   c.Emit(0x14,0x41,0xd1,0xd1,0x15,0x41,0xd1,0xd1,0x16,0x41);Store(c,4,168);Store(c,5,170);Store(c,6,174);
   c.Word(0,3);c.Emit(0xb6,0x3f,0x60);c.If(12,"invalid");c.Word(0,33);c.Emit(0xb6,0x3f,0x60);c.If(13,"invalid");c.Word(0,129);c.Emit(0xb5,0x3f,0x60);c.If(13,"invalid");
   c.Emit(0x23,0xb6);for(int i=0;i<3;i++)c.Emit(0x23,0x53);Load(c,2,192);c.Emit(0xb2,0x3f,0x63);c.If(12,"invalid");c.Emit(0x22,0x63);Store(c,2,166);Pointer(c,1,256);c.Emit(0x22,0x51);Pointer(c,1,1536);Load(c,3,174);Copy(c,"popCopy");c.Jump("node");
   c.Mark("leaf");c.Emit(0x3d,0xa0,0x41,0x29,0x50);Load(c,8,174);c.Word(2,4);Store(c,2,164);c.Word(10,1);c.Jump("return");
   c.Mark("exhausted");c.Word(2,2);Store(c,2,164);c.Word(8,0);c.Word(9,65535);c.Word(10,0);c.Jump("return");
   c.Mark("invalid");c.Word(2,3);Store(c,2,164);c.Word(8,0);c.Word(9,65535);c.Word(10,2);
   c.Mark("return");Pointer(c,6,1536);Load(c,12,178);Load(c,11,176);c.Emit(0x9b,1);
   if(visibilityAddress>=0){c.Mark("visibility");c.Word(15,visibilityAddress);c.Emit(1);}
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=split,"Polygon cursor wrapper exceeds split offset.");while(c.Bytes.Count<split)c.Emit(1);c.Mark("split");if(splitAddress<0)c.Emit(AutomapLiveBspPolygonSplitCode.Build(address+split));else {c.Word(15,splitAddress);c.Emit(1);}c.Finish();return c.Bytes.ToArray();
  }
 }
}





