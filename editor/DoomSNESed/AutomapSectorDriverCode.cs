namespace DoomSNESed {
 // Development ROM-stream -> native transform -> polygon raster driver.
 // R0=GSU ROM bank,R14=stream offset,R11=return. Stream records are count,
 // sector, then signed16-bit worldX/Y pairs; zero count terminates. At most512
 // records, counts3..32, sectors0..204. Caller guarantees one-bank stream.
 // Uses16 context bytes,32 polygon scratch bytes,128 vertex bytes,576 spans.
 // All registers/cache/ROMB scratch except R11; PBR/RAMB/POR retained.
 // Caller selects a workspace whose world-drawing lifetime has ended.
 public static class AutomapSectorDriverCode {
  public const int Transform=512,Polygon=Transform+AutomapSectorTransformCode.Size,Size=Polygon+AutomapSectorFastPolygonCode.Size;
  public static byte[] Build(int address,int context,int scratch,int vertices,int spans){
   int[] starts={context,scratch,vertices,spans},sizes={16,32,128,576};Bin.Require(address>=0&&address+Size<=65536,"Sector driver exceeds program bank.");
   for(int i=0;i<4;i++){Bin.Require(starts[i]>=0&&starts[i]+sizes[i]<=65536,"Sector driver RAM exceeds bank.");for(int j=0;j<i;j++)Bin.Require(starts[i]+sizes[i]<=starts[j]||starts[j]+sizes[j]<=starts[i],"Sector driver RAM buffers overlap.");}
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(1,context+2);c.Emit(0xb0,0x31,0x3f,0xdf,0x2e,0x1e);c.Word(1,context);c.Emit(0xbb,0x31);c.Word(1,context+10);c.Word(0,512);c.Emit(0x31);
   c.Mark("record");c.Word(1,context+10);c.Emit(0x41,0x20,0xb0);c.If(9,"return");c.Emit(0xe0,0xb0,0x31,0xef,0xde,0x20,0xb0);c.If(9,"return");c.Word(4,3);c.Emit(0xb0,0x3f,0x64);c.If(12,"return");c.Word(4,33);c.Emit(0xb0,0x3f,0x64);c.If(13,"return");
   c.Word(1,context+4);c.Emit(0xb0,0x31,0xef,0xde);c.Word(4,205);c.Emit(0xb0,0x3f,0x64);c.If(13,"return");c.Emit(0xa6,14,0xb0,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x21,0x50,0x3d,0x41);c.Word(1,context+6);c.Emit(0xb0,0x31);
   c.Word(1,context+4);c.Emit(0x1c,0x41);c.Word(10,vertices);
   c.Mark("vertex");c.Emit(0x12,0xef,0xde,0x22,0x3d,0xef,0xde,0x13,0xef,0xde,0x23,0x3d,0xef,0xde);c.Call("transformCode","vertexReturn");c.Emit(0xb2,0x3a,0xda,0xda,0xb3,0x3a,0xda,0xda,0xec);c.If(8,"vertex");
   c.Word(1,context+8);c.Emit(0xbe,0x31);c.Word(1,context+4);c.Emit(0x1e,0x41,0xd1,0xd1,0x41);c.Word(13,vertices);c.Call("polygonCode","polygonReturn");
   c.Word(1,context+8);c.Emit(0x1e,0x41);c.Jump("record");c.Mark("return");c.Word(1,context);c.Emit(0x1b,0x41,0x9b,1);
   Bin.Require(c.Bytes.Count<=Transform,"Sector driver entry exceeds transform offset.");while(c.Bytes.Count<Transform)c.Emit(1);c.Mark("transformCode");c.Emit(AutomapSectorTransformCode.Build());c.Mark("polygonCode");c.Emit(AutomapSectorFastPolygonCode.Build(address+Polygon,scratch,spans));c.Finish();return c.Bytes.ToArray();
  }
 }
}
