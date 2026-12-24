namespace DoomSNESed {
 // Private exact unsigned48/48 Q16 ratio for runtime polygon clipping.
 // Numerator R1:R2:R3, denominator R4:R5:R6 -> R7=min(floor(n*65536/d),65535).
 // Zero denominator returns0. Caller handles exact intersection endpoints.
 // R0..R3/R7/R8/flags/cache scratch; R4..R6/R9..R14, RAM/banks preserved.
 public static class AutomapWideRatioCode {
  public const int Size=160;
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Wide polygon ratio crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);c.Word(7,0);c.Emit(0xb4,0xc5,0x20,0xc6);c.If(9,"return");
   c.Emit(0xb1,0x3f,0x64);c.If(12,"start");c.If(8,"cap");c.Emit(0xb2,0x3f,0x65);c.If(12,"start");c.If(8,"cap");c.Emit(0xb3,0x3f,0x66);c.If(13,"cap");
   c.Mark("start");c.Word(8,16);
   c.Mark("bit");c.Emit(0x27,0x57,0x23,0x53,0x22,0x3d,0x52,0x21,0x3d,0x51);c.If(13,"subtract");
   c.Emit(0xb1,0x3f,0x64);c.If(12,"next");c.If(8,"subtract");c.Emit(0xb2,0x3f,0x65);c.If(12,"next");c.If(8,"subtract");c.Emit(0xb3,0x3f,0x66);c.If(12,"next");
   c.Mark("subtract");c.Emit(0x23,0x66,0x22,0x3d,0x65,0x21,0x3d,0x64,0xd7);
   c.Mark("next");c.Emit(0xe8);c.If(8,"bit");c.Jump("return");
   c.Mark("cap");c.Word(7,65535);
   c.Mark("return");c.Emit(0x9b,1);EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=Size,"Wide polygon ratio exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}


