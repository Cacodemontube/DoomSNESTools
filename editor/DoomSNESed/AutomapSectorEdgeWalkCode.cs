namespace DoomSNESed {
 // Development exact incremental edge walker. Inputs signed endpoints in
 // R7=x1,R8=y1,R9=x2,R10=y2,R11=return. Updates144 signed min/max X pairs.
 // Caller supplies disjoint12-byte scratch and576-byte row buffer. All
 // registers/flags/cache scratch except R11; banks/POR and other RAM retained.
 public static class AutomapSectorEdgeWalkCode {
  public const int Divide=512,Size=Divide+AutomapSectorDivideCode.Size;
  public const int CompactDivide=400,CompactSize=CompactDivide+AutomapSectorDivideCode.CompactSize;
  public static int EntryBytes {get;private set;}
  public static byte[] Build(int address,int scratch,int spans){return BuildCore(address,scratch,spans,false);}
  public static byte[] BuildCompact(int address,int scratch,int spans){return BuildCore(address,scratch,spans,true);}
  static byte[] BuildCore(int address,int scratch,int spans,bool compact){
   int divide=compact?CompactDivide:Divide,size=compact?CompactSize:Size;
   Bin.Require(address>=0&&address+size<=65536&&scratch>=0&&scratch+12<=65536&&spans>=0&&spans+576<=65536&&(scratch+12<=spans||spans+576<=scratch),"Sector edge walker memory ranges overlap or exceed a bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(4,scratch);c.Emit(0xbb,0x34);
   c.Emit(0xb8,0x3f,0x6a);c.If(9,"return");c.If(7,"sorted");c.Emit(0x20,0xb8,0x28,0xba,0x2a,0xb0,0x20,0xb7,0x27,0xb9,0x29,0xb0);
   c.Mark("sorted");c.Word(4,0);c.Emit(0xba,0x3f,0x64);c.If(7,"return");c.If(9,"return");c.Word(4,144);c.Emit(0xb8,0x3f,0x64);c.If(6,"return");
   c.Emit(0x2c,0xb8);c.If(10,"startY");c.Word(12,0);c.Mark("startY");c.Emit(0x2e,0xba,0xba,0x3f,0x64);c.If(7,"endY");c.Emit(0x2e,0xb4);c.Mark("endY");
   c.Emit(0xba,0x15,0x68,0x2d,0xb7,0xa1,0,0xb9,0x3f,0x67);c.If(6,"positive");c.Emit(0xa1,1,0xb7,0x13,0x69);c.Jump("magnitude");c.Mark("positive");c.Emit(0xb9,0x13,0x67);c.Mark("magnitude");
   // Most automap edges need no general slope division: steep/vertical,
   // unit slopes, single-row denominators and single visible rows are exact.
   c.Emit(0xa6,0,0x27,0xb3,0xb3,0x3f,0x65);c.If(12,"slopeReady");c.If(9,"slopeUnit");c.Word(4,1);c.Emit(0xb5,0x3f,0x64);c.If(9,"slopeWhole");c.Emit(0xbe,0x14,0x6c,0xa0,1,0xb4,0x3f,0x60);c.If(9,"slopeOneRow");
   c.Emit(0x24,0xb3,0xa7,0);c.Call("divide","slopeReturn");c.Jump("slopeReady");c.Mark("slopeUnit");c.Emit(0xa6,1,0xa7,0);c.Jump("slopeReady");c.Mark("slopeWhole");c.Emit(0x26,0xb3,0xa7,0);c.Jump("slopeReady");c.Mark("slopeOneRow");c.Emit(0xa6,0,0xa7,0);
   c.Mark("slopeReady");c.Word(4,scratch+6);c.Emit(0xb6,0x34,0xd4,0xd4,0xb7,0x34);
   // An unclipped edge starts exactly at its first vertex with zero phase.
   c.Emit(0xbc,0x16,0x68);c.If(8,"clippedStart");c.Emit(0xa6,0,0xa7,0);c.Jump("startReady");c.Mark("clippedStart");c.Emit(0xb3,0x3d,0x9f,0x27,0xb0,0x20,0xb3);c.If(10,"positiveMagnitude");c.Emit(0x27,0x56);c.Mark("positiveMagnitude");c.Emit(0x20,0xb6);c.If(10,"positiveSkip");c.Emit(0x27,0x53);c.Mark("positiveSkip");c.Call("divide","startReturn");c.Mark("startReady");
   c.Emit(0x20,0xb1);c.If(9,"startAdd");c.Emit(0x2d,0x66);c.Jump("startDone");c.Mark("startAdd");c.Emit(0x2d,0x56);c.Mark("startDone");
   c.Word(4,scratch+6);c.Emit(0x19,0x44,0xd4,0xd4,0x1a,0x44,0xbc,0x12,0x5c,0x22,0x52);c.Word(4,spans);c.Emit(0x22,0x54);
   c.Mark("row");c.Emit(2,0x42,0xbd,0x3f,0x60);c.If(6,"keepMin");c.Emit(0xbd,0x32);c.Mark("keepMin");c.Emit(0xd2,0xd2,0x42,0xbd,0x3f,0x60);c.If(7,"keepMax");c.Emit(0xbd,0x32);c.Mark("keepMax");c.Emit(0xd2,0xd2,0x26,0xb9,0x27,0x5a);c.If(13,"carry");c.Emit(0xb7,0x3f,0x65);c.If(12,"phaseDone");c.Mark("carry");c.Emit(0x27,0x65,0xd6);c.Mark("phaseDone");
   c.Emit(0x20,0xb1);c.If(9,"add");c.Emit(0x2d,0x66);c.Jump("advanced");c.Mark("add");c.Emit(0x2d,0x56);c.Mark("advanced");c.Emit(0xdc,0xbc,0x3f,0x6e);c.If(7,"row");
   c.Mark("return");c.Word(4,scratch);c.Emit(0x1b,0x44,0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=divide,"Sector edge walker exceeds divider offset.");while(c.Bytes.Count<divide)c.Emit(1);c.Mark("divide");c.Emit(compact?AutomapSectorDivideCode.BuildCompact():AutomapSectorDivideCode.Build());c.Finish();return c.Bytes.ToArray();
  }
 }
}

