namespace DoomSNESed {
 // Private unsigned48 R1:R2:R3 / unsigned32 R5:R6, capped at R8(1..127)
 // -> R9. Zero denominator returns cap. Only seven quotient bits are needed.
 // R0..R4/R9/R10/flags/cache scratch. R5..R8/R11..R14, RAM/banks preserved.
 public static class AutomapWideBoundedDivideCode {
  public const int Size=208;
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Wide bounded division crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);c.Word(9,0);
   c.Emit(0xb5,0xc6);c.If(9,"cap");c.Word(4,128);c.Emit(0xb1,0x3f,0x64);c.If(13,"cap");
   c.Emit(0x20,0xb3);
   for(int i=0;i<7;i++)c.Emit(0x21,0x03,0x22,0x97,0x23,0x97);
   c.Emit(0x24,0xb3,0x23,0xb2,0x22,0xb0);
   for(int i=0;i<9;i++)c.Emit(0x22,0x52);
   c.Emit(0xb3,0x3f,0x65);c.If(12,"start");c.If(8,"cap");c.Emit(0xb4,0x3f,0x66);c.If(13,"cap");
   c.Mark("start");c.Word(10,7);
   c.Mark("bit");c.Emit(0x29,0x59,0x22,0x52,0x24,0x3d,0x54,0x23,0x3d,0x53);c.If(13,"subtract");
   c.Emit(0xb3,0x3f,0x65);c.If(12,"next");c.If(8,"subtract");c.Emit(0xb4,0x3f,0x66);c.If(12,"next");
   c.Mark("subtract");c.Emit(0x24,0x66,0x23,0x3d,0x65,0xd9);
   c.Mark("next");c.Emit(0xb9,0x3f,0x68);c.If(13,"cap");c.Emit(0xea);c.If(8,"bit");c.Jump("return");
   c.Mark("cap");c.Emit(0x29,0xb8);
   c.Mark("return");c.Emit(0x9b,1);Bin.Require(c.Bytes.Count<=Size,"Wide bounded division exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}

