namespace DoomSNESed {
 // Development incremental convex polygon rasterizer. Same vertex ABI as
 // AutomapSectorPolygonCode; requires32 scratch bytes and576 row-span bytes,
 // disjoint from vertex data/bitmap. All registers/cache scratch except R11.
 // Banks/POR and RAM outside those buffers/bitmap remain unchanged.
 public static class AutomapSectorFastPolygonCode {
  public const int Edge=1024,Span=Edge+AutomapSectorEdgeWalkCode.Size,Size=Span+AutomapSectorSpanCode.Size;
  public const int CompactEdge=656,CompactSize=CompactEdge+AutomapSectorEdgeWalkCode.CompactSize;
  public const int RecordedCompactEdge=688,RecordedCompactSize=RecordedCompactEdge+AutomapSectorEdgeWalkCode.CompactSize;
  public static int EntryBytes {get;private set;}
  public static byte[] Build(int address,int scratch,int spans){return BuildCore(address,scratch,spans,false);}
  public static byte[] BuildCompact(int address,int scratch,int spans){return BuildCore(address,scratch,spans,true);}
  public static byte[] BuildCompactRecorded(int address,int scratch,int spans){return BuildCore(address,scratch,spans,true,true);}
  static byte[] BuildCore(int address,int scratch,int spans,bool compact,bool record=false){
   int edge=compact?(record?RecordedCompactEdge:CompactEdge):Edge,size=compact?(record?RecordedCompactSize:CompactSize):Size;
   Bin.Require(address>=0&&address+size<=65536&&scratch>=0&&scratch+32<=65536&&spans>=0&&spans+576<=65536&&(scratch+32<=spans||spans+576<=scratch),"Sector fast polygon memory ranges overlap or exceed a bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(1,scratch+2);c.Emit(0xb0,0x31);c.Word(1,scratch);c.Emit(0xbb,0x31);c.Word(1,scratch+4);c.Emit(0xbd,0x31,0xd1,0xd1,0xbe,0x31,0xd1,0xd1,0xbd,0x31,0xd1,0xd1,0xbe,0x31);
   if(record){c.Word(1,scratch+12);c.Word(0,0);c.Emit(0x31,0xd1,0xd1,0x31);}
   c.Word(4,3);c.Emit(0xbe,0x3f,0x64);c.If(12,"return");c.Word(4,33);c.Emit(0xbe,0x3f,0x64);c.If(13,"return");
   c.Emit(0x21,0xbd,0x22,0xbe);c.Word(7,32767);c.Word(8,32768);c.Word(9,32767);c.Word(10,32768);
   c.Mark("bounds");c.Emit(2,0x41,0x3f,0x69);c.If(6,"notMinX");c.Emit(0x29,0xb0);c.Mark("notMinX");c.Emit(0xb0,0x3f,0x6a);c.If(7,"notMaxX");c.Emit(0x2a,0xb0);c.Mark("notMaxX");
   c.Emit(0xd1,0xd1,0x41,0x3f,0x67);c.If(6,"notMinY");c.Emit(0x27,0xb0);c.Mark("notMinY");c.Emit(0xb0,0x3f,0x68);c.If(7,"notMaxY");c.Emit(0x28,0xb0);c.Mark("notMaxY");c.Emit(0xd1,0xd1,0xe2);c.If(8,"bounds");
   c.Word(4,0);c.Emit(0xba,0x3f,0x64);c.If(7,"return");c.If(9,"return");c.Word(4,72);c.Emit(0xb9,0x3f,0x64);c.If(6,"return");c.Word(4,0);c.Emit(0xb8,0x3f,0x64);c.If(7,"return");c.If(9,"return");c.Word(4,144);c.Emit(0xb7,0x3f,0x64);c.If(6,"return");
   // With an integer one-row Y extent, crossings lie exactly on lower
   // endpoints of non-horizontal edges. Avoid row-buffer/edge divisions.
   c.Emit(0xb8,0x10,0x67);c.Word(4,1);c.Emit(0xb0,0x3f,0x64);c.If(9,"singleRow");c.Word(4,144);
   c.Emit(0x2c,0xb7);c.If(10,"startY");c.Word(12,0);c.Mark("startY");c.Emit(0xb8,0x3f,0x64);c.If(7,"endY");c.Emit(0x28,0xb4);c.Mark("endY");c.Word(1,scratch+12);c.Emit(0xbc,0x31,0xd1,0xd1,0xb8,0x31);
   c.Emit(0xbc,0x11,0x5c,0x21,0x51);c.Word(4,spans);c.Emit(0x21,0x54,0xb8,0x12,0x6c);c.If(9,"return");c.Word(7,32767);c.Word(8,32768);
   c.Mark("initialize");c.Emit(2,0xb7,0x31,0xd1,0xd1,0xb8,0x31,0xd1,0xd1,0xe2);c.If(8,"initialize");
   c.Mark("vertex");c.Word(4,scratch+8);c.Emit(0x11,0x44,0xd4,0xd4,0x12,0x44,0x17,0x41,0xd1,0xd1,0x18,0x41,0xd1,0xd1);c.Word(4,1);c.Emit(0xb2,0x3f,0x64);c.If(8,"nextVertex");c.Word(4,scratch+4);c.Emit(0x11,0x44);c.Mark("nextVertex");c.Emit(0x19,0x41,0xd1,0xd1,0x1a,0x41,0xe1,0xe1);c.Word(4,scratch+8);c.Emit(0xb1,0x34,0xd4,0xd4,0xe2,0xb2,0x34);c.Call("edgeCode","edgeReturn");
   c.Word(4,scratch+10);c.Emit(0x44,0x20,0xb0);c.If(8,"vertex");
   c.Word(4,scratch+12);c.Emit(0x1c,0x44,0xd4,0xd4,0x1e,0x44,0xbc,0x1d,0x5c,0x2d,0x5d);c.Word(4,spans);c.Emit(0x2d,0x54);
   c.Mark("row");c.Emit(2,0x24,0xbd,0x11,0x44,0xdd,0xdd,0x24,0xbd,0x13,0x44,0xdd,0xdd);c.Word(4,scratch+2);c.Emit(0x10,0x44,0x22,0xbc);c.Call("spanCode","spanReturn");c.Emit(0xdc,0xbc,0x3f,0x6e);c.If(7,"row");c.Jump("return");
   c.Mark("singleRow");c.Emit(0x2c,0xb7,0x21,0xbd,0x22,0xbe,0x20,0xbe,0xe0,0x20,0x50,0x20,0x50,0x14,0x5d,0x19,0x44,0xd4,0xd4,0x1a,0x44);c.Word(3,32767);c.Word(4,32768);
   c.Mark("singleScan");c.Emit(2,0x18,0x41,0xd1,0xd1,0x41,0xd1,0xd1,0x3f,0x6a);c.If(9,"singleNext");c.Emit(0xb0,0x3f,0x67);c.If(9,"singleCurrent");c.Emit(0x26,0xb9);c.Jump("singleCrossing");c.Mark("singleCurrent");c.Emit(0x26,0xb8);c.Mark("singleCrossing");c.Emit(0xb6,0x3f,0x63);c.If(6,"singleKeepMin");c.Emit(0x23,0xb6);c.Mark("singleKeepMin");c.Emit(0xb6,0x3f,0x64);c.If(7,"singleNext");c.Emit(0x24,0xb6);c.Mark("singleNext");c.Emit(0x29,0xb8,0x2a,0xb0,0xe2);c.If(8,"singleScan");
   if(record){
    c.Word(1,scratch+12);c.Emit(0xbc,0x31,0xd1,0xd1,0xbc,0x3e,0x51,0x31);
    c.Emit(0xbc,0x11,0x5c,0x21,0x51);c.Word(0,spans);c.Emit(0x21,0x50,0xb3,0x31,0xd1,0xd1,0xb4,0x31);
   }
   c.Emit(0x21,0xb3,0x23,0xb4,0x22,0xbc);c.Word(4,scratch+2);c.Emit(0x10,0x44);c.Call("spanCode","singleReturn");
   c.Mark("return");c.Word(4,scratch);c.Emit(0x1b,0x44,0x9b,1);
   c.Mark("spanCode");c.Emit(AutomapSectorSpanCode.Build(false));EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=edge,"Sector fast polygon entry exceeds edge offset.");while(c.Bytes.Count<edge)c.Emit(1);c.Mark("edgeCode");c.Emit(compact?AutomapSectorEdgeWalkCode.BuildCompact(address+edge,scratch+16,spans):AutomapSectorEdgeWalkCode.Build(address+edge,scratch+16,spans));while(c.Bytes.Count<size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}

