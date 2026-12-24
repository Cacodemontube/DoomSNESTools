namespace DoomSNESed {
 // Private prerequisite for table-free scanline intervals, not a production hook.
 // Unsigned32 numerator R1:R2 / denominator R5:R6, capped at R8 -> R9.
 // Zero denominator returns the cap (a parallel plane has no finite crossing).
 // R8 must be1..65535. R0..R4/R9/R10/flags/cache scratch; other registers,
 // all RAM and program/ROM/RAM banks preserved. No per-map ROM data.
 public static class AutomapSectorBoundedDivideCode {
  public const int Size=192;
  public static byte[] Build(int address){return Build(address,16);}
  // Only quotient bits can affect a bounded span. Seed the remainder with the
  // discarded numerator prefix and reject overflow before the restoring loop.
  // The caller guarantees R8 < 2^bits; scanline widths use seven bits.
  public static byte[] Build(int address,int bits){
   Bin.Require(address>=0&&address+Size<=65536,"Bounded division crosses program bank.");
   Bin.Require(bits>=1&&bits<=16,"Invalid bounded quotient width.");
   var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(2);c.Word(9,0);c.Word(10,bits);
   c.Emit(0xb5,0xc6);c.If(9,"cap");
   if(bits==16){c.Word(3,0);c.Emit(0x24,0xb1);}
   else {
    c.Emit(0x20,0xb2);
    for(int i=0;i<bits;i++)c.Emit(0x21,0x03,0x22,0x97);
    c.Emit(0x23,0xb1,0x24,0xb2,0x22,0xb0);
    for(int i=0;i<16-bits;i++)c.Emit(0x22,0x52);
   }
   c.Emit(0xb3,0x3f,0x65);c.If(12,"bit");c.If(8,"cap");
   c.Emit(0xb4,0x3f,0x66);c.If(13,"cap");
   c.Mark("bit");
   c.Emit(0x29,0x59,0x22,0x52,0x24,0x3d,0x54,0x23,0x3d,0x53);
   c.If(13,"subtract");
   c.Emit(0xb3,0x3f,0x65);c.If(12,"next");c.If(8,"subtract");
   c.Emit(0xb4,0x3f,0x66);c.If(12,"next");
   c.Mark("subtract");c.Emit(0x24,0x66,0x23,0x3d,0x65,0xd9);
   c.Mark("next");c.Emit(0xb9,0x3f,0x68);c.If(13,"cap");c.Emit(0xea);c.If(8,"bit");c.Jump("return");
   c.Mark("cap");c.Emit(0x29,0xb8);
   c.Mark("return");c.Emit(0x9b,1);
   Bin.Require(c.Bytes.Count<=Size,"Bounded division exceeds allocation.");
   while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}

