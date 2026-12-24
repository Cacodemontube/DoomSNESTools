namespace DoomSNESed {
 // Private per-strip decoded-wall cache, populated only during edge cleanup.
 // Exact native decoder on misses; hits reuse all four unchanged plane words.
 internal static class AutomapLiveWallCacheCode {
  internal const int InitSize=32,Size=288;
  static void L(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
  static void S(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Store(c,r,n);}
  internal static byte[] Build(int address,int context,int decoder){
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);c.Word(1,context+512);c.Word(2,0);c.Word(3,64);c.Word(0,10);c.Mark("clear");c.Emit(0xb2,0x31,0x21,0x50,0xe3);c.If(8,"clear");c.Emit(0x9b,1);while(c.Bytes.Count<InitSize)c.Emit(1);
   c.Emit(2);S(c,11,318);S(c,14,322);c.Word(4,63);c.Emit(0x22,0xbe,0x22,0x74,0x23,0xb2,0x23,0x52,0x22,0x52,0x22,0x52,0x22,0x52,0x22,0x53);c.Word(0,context+512);c.Emit(0x22,0x50);S(c,2,320);c.Emit(0x13,0x42,0xbe,0xce);c.If(9,"miss");c.Emit(0xbe,0x3f,0x63);c.If(8,"miss");
   for(int n=0;n<8;n+=2){c.Emit(0xd2,0xd2,0x13,0x42);S(c,3,24+n);}
   c.Word(0,11);c.Emit(0x2e,0x50);c.Word(10,1);c.Jump("return");
   c.Mark("miss");c.Call("decode","decoded");c.Emit(0xba,0xca);c.If(9,"return");L(c,2,320);L(c,3,322);c.Emit(0xb3,0x32);
   for(int n=0;n<8;n+=2){c.Emit(0xd2,0xd2);L(c,3,24+n);c.Emit(0xb3,0x32);}
   c.Mark("return");L(c,11,318);c.Emit(0x9b,1);c.Mark("decode");c.Word(15,decoder);c.Emit(1);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Wall cache exceeds allocation: "+c.Bytes.Count);while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}



