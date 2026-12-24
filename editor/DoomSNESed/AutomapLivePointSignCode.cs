namespace DoomSNESed {
 // Experimental sign-only point-query predicate. Axis planes compare exact Q8
 // coordinates; other planes tail-call the canonical48-bit side evaluator.
 // R7=sign extension,R8=0,R9=nonzero; preserves R11..R14/banks/POR.
 // Unlike polygon clipping, point queries need neither a magnitude nor ratios.
 internal static class AutomapLivePointSignCode {
  internal const int Size=256;
  static void L(AutomapSectorPolygonCode.Code c,int r,int n){AutomapContextCode.Load(c,r,n);}
  internal static byte[] Build(int address,int context,int fallback){
   Bin.Require(address>=0&&address+Size<=65536&&fallback>=0&&fallback<65536&&context>=0&&context+34<=65536,"Point sign predicate exceeds bank/workspace.");
   var c=new AutomapSectorPolygonCode.Code(address,context);c.Emit(2);L(c,4,26);L(c,6,30);c.Emit(0xb4,0xc4);c.If(9,"xAxis");c.Emit(0xb6,0xc6);c.If(8,"fallback");
   c.Word(10,0);c.Emit(0xb4,0xc4);c.If(10,"yReady");c.Word(10,1);c.Mark("yReady");c.Word(6,context+4);L(c,4,24);c.Jump("compare");
   c.Mark("xAxis");c.Word(10,0);c.Emit(0xb6,0xc6);c.If(9,"zero");c.If(11,"xReady");c.Word(10,1);c.Mark("xReady");c.Word(6,context);L(c,4,28);
   c.Mark("compare");c.Emit(0x12,0x46,0xd6,0xd6,0x11,0x46,0x13,0xb4,0xc0,0x23,0x95,0x24,0x4d);c.Word(5,0xff00);c.Emit(0x24,0x75,0xb1,0x3f,0x63);c.If(9,"low");c.If(7,"less");c.Jump("greater");
   c.Mark("low");c.Emit(0xb2,0x3f,0x64);c.If(9,"zero");c.If(12,"less");
   c.Mark("greater");c.Emit(0xba,0xca);c.If(8,"negative");c.Jump("positive");
   c.Mark("less");c.Emit(0xba,0xca);c.If(9,"negative");
   c.Mark("positive");c.Word(7,0);c.Word(8,0);c.Word(9,1);c.Emit(0x9b,1);
   c.Mark("negative");c.Word(7,65535);c.Word(8,0);c.Word(9,1);c.Emit(0x9b,1);
   c.Mark("zero");c.Word(7,0);c.Word(8,0);c.Word(9,0);c.Emit(0x9b,1);
   c.Mark("fallback");c.Word(15,fallback);c.Emit(1);
   Bin.Require(c.Bytes.Count<=Size,"Point sign predicate exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
