namespace DoomSNESed {
 // Development indexed geometry reader with a per-strip256-entry transformed
 // vertex cache. Records: count/sector; uint16 ROM vertex indices, or FFFF plus
 // literal worldX/Y. Reads original vertex bank/base/count from native RAM.
 // Same input ABI as the literal driver. Context32, polygon scratch32,
 // vertices128, spans576, cache2048 bytes must be disjoint. Not installed yet.
 public static class AutomapSectorIndexedDriverCode {
  public const int Transform=1024,Polygon=Transform+AutomapSectorTransformCode.Size,Size=Polygon+AutomapSectorFastPolygonCode.Size;
  static void Point(AutomapSectorPolygonCode.Code c){c.Emit(0x12,0xef,0xde,0x22,0x3d,0xef,0xde,0x13,0xef,0xde,0x23,0x3d,0xef,0xde);}
  public static byte[] Build(int address,int context,int scratch,int vertices,int spans,int cache){
   int[] starts={context,scratch,vertices,spans,cache},sizes={32,32,128,576,2048};Bin.Require(address>=0&&address+Size<=65536,"Indexed sector driver exceeds program bank.");for(int i=0;i<starts.Length;i++){Bin.Require(starts[i]>=0&&starts[i]+sizes[i]<=65536,"Indexed sector RAM exceeds bank.");for(int j=0;j<i;j++)Bin.Require(starts[i]+sizes[i]<=starts[j]||starts[j]+sizes[j]<=starts[i],"Indexed sector RAM buffers overlap.");}
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(1,context+2);c.Emit(0xb0,0x31,0x3f,0xdf,0x2e,0x1e);c.Word(1,context);c.Emit(0xbb,0x31);c.Word(1,context+10);c.Word(0,512);c.Emit(0x31);
   c.Word(1,0x7e);c.Emit(0x3d,0x41);c.Word(1,context+16);c.Emit(0xb0,0x31,0x3d,0xa0,0x42);c.Word(4,Rom.VertexRam);c.Emit(0x54);c.Word(1,context+18);c.Emit(0xb0,0x31,0x3d,0xa0,0x47);c.Word(1,context+20);c.Emit(0xb0,0x31);
   c.Word(1,cache);c.Word(2,256);c.Word(4,8);c.Word(0,65535);c.Mark("clearCache");c.Emit(2,0xb0,0x31,0x21,0x54,0xe2);c.If(8,"clearCache");
   c.Mark("record");c.Word(1,context+10);c.Emit(0x41,0x20,0xb0);c.If(9,"return");c.Emit(0xe0,0xb0,0x31,0xef,0xde,0x20,0xb0);c.If(9,"return");c.Word(4,3);c.Emit(0xb0,0x3f,0x64);c.If(12,"return");c.Word(4,33);c.Emit(0xb0,0x3f,0x64);c.If(13,"return");c.Word(1,context+4);c.Emit(0xb0,0x31,0xef,0xde);c.Word(4,205);c.Emit(0xb0,0x3f,0x64);c.If(13,"return");c.Emit(0xa6,14,0xb0,0x3d,0x86);c.Word(1,0x3088);c.Emit(0x21,0x50,0x3d,0x41);c.Word(1,context+6);c.Emit(0xb0,0x31);c.Word(1,context+4);c.Emit(0x1c,0x41);c.Word(10,vertices);
   c.Mark("vertex");c.Emit(2,0x17,0xef,0xde,0x27,0x3d,0xef,0xde);c.Word(4,65535);c.Emit(0xb7,0x3f,0x64);c.If(9,"literal");c.Word(1,context+20);c.Emit(0x41,0xb7,0x3f,0x60);c.If(13,"return");
   c.Emit(0xb7,0x9e,0x20,0x50,0x20,0x50,0x20,0x50);c.Word(4,cache);c.Emit(0x1d,0x54,0x21,0xbd,0x41,0x3f,0x67);c.If(9,"cacheHit");
   c.Word(1,context+26);c.Emit(0xbe,0x31);c.Word(1,context+16);c.Emit(0x41,0x3f,0xdf,0xb7,0x10,0x57,0x20,0x50);c.Word(1,context+18);c.Emit(0x14,0x41,0x1e,0x54);Point(c);
   c.Word(1,context+2);c.Emit(0x41,0x3f,0xdf);c.Word(1,context+26);c.Emit(0x1e,0x41);c.Jump("transform");
   c.Mark("literal");c.Word(13,0);Point(c);c.Mark("transform");c.Call("transformCode","transformReturn");c.Emit(0x20,0xbd);c.If(9,"writeVertex");c.Emit(0x21,0xbd,0xb7,0x31,0xd1,0xd1,0xb2,0x31,0xd1,0xd1,0xb3,0x31);c.Jump("writeVertex");
   c.Mark("cacheHit");c.Emit(0x21,0xbd,0xd1,0xd1,0x12,0x41,0xd1,0xd1,0x13,0x41);
   c.Mark("writeVertex");c.Emit(0xb2,0x3a,0xda,0xda,0xb3,0x3a,0xda,0xda,0xec);c.If(8,"vertex");c.Word(1,context+8);c.Emit(0xbe,0x31);c.Word(1,context+4);c.Emit(0x1e,0x41,0xd1,0xd1,0x41);c.Word(13,vertices);c.Call("polygonCode","polygonReturn");c.Word(1,context+8);c.Emit(0x1e,0x41);c.Jump("record");
   c.Mark("return");c.Word(1,context);c.Emit(0x1b,0x41,0x9b,1);Bin.Require(c.Bytes.Count<=Transform,"Indexed sector reader exceeds transform offset.");while(c.Bytes.Count<Transform)c.Emit(1);c.Mark("transformCode");c.Emit(AutomapSectorTransformCode.Build());c.Mark("polygonCode");c.Emit(AutomapSectorFastPolygonCode.Build(address+Polygon,scratch,spans));c.Finish();return c.Bytes.ToArray();
  }
 }
}
