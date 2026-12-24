namespace DoomSNESed {
 // R14 points at a native BSP area's sector byte (header+3). Visibility is
 // derived from that area's mapped lines, not its shared sector render stamp.
 // Computer map reveals every valid area. R9/R11..R14/banks are preserved.
 internal static class AutomapLiveAreaDiscoveryCode {
  internal const int Size=184;
  static void L(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
  static void S(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
  internal static byte[] Build(int address,int context){
   var c=new AutomapSectorPolygonCode.Code(address,context);S(c,14,70);S(c,8,72);c.Emit(0x12,0xef);c.Word(0,205);c.Emit(0xb2,0x3f,0x60);c.If(13,"hidden");
   L(c,2,70);L(c,3,226);c.Emit(0xb2,0x3f,0x63);c.If(9,"visible");c.Word(0,0x46);c.Emit(0x11,0x3d,0x40,0xb1,0xc1);c.If(8,"visible");
   c.Word(0,3);c.Emit(0x2e,0x60,0x18,0xef,0xde,0xb8,0xc8);c.If(9,"hidden");c.Emit(0x15,0xef,0xde,0x25,0x3d,0xef);c.Emit(0x3d,0xa0,0x44,0x1e,0x55);c.Word(0,20);c.Emit(0x2e,0x50);c.Emit(0x3d,0xa4,0x48);c.Word(0,1119);c.Emit(0xb4,0x3f,0x60);c.If(13,"hidden");
   c.Mark("line");c.Emit(0x12,0xef,0xde,0x22,0x3d,0xef,0xde,0xb2,0x3f,0x64);c.If(13,"hidden");c.Word(1,0x4d74);c.Emit(0x21,0x52,0x13,0x3d,0x41);c.Word(2,2);c.Emit(0xb3,0x72);c.If(8,"visible");c.Emit(0xe8);c.If(9,"hidden");c.Word(0,9);c.Emit(0x2e,0x50);c.Jump("line");
   c.Mark("hidden");c.Word(10,0);c.Jump("return");c.Mark("visible");c.Word(10,1);c.Mark("return");L(c,14,70);L(c,8,72);c.Emit(0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Area discovery exceeds allocation: "+c.Bytes.Count);while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}






