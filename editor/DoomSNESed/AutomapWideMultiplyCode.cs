namespace DoomSNESed {
 // Private signed32 R1:R2 * signed16 R6 -> signed48 R7:R8:R9.
 // R0/R3/R4/R5/R7/R8/R9/R10/flags/cache scratch. Inputs, R11..R14, RAM/banks preserved.
 // Q8 world coordinates times native plane coefficients need more than32 bits.
 public static class AutomapWideMultiplyCode {
  public const int Size=64;
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Wide map multiply crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2,0x15,0xb2,0x3d,0x9f,0x29,0xb4,0x28,0xb5);c.Word(7,0);
   c.Emit(0xb5,0xc5);c.If(10,"lowExtended");c.Word(7,65535);c.Mark("lowExtended");
   c.Emit(0x15,0xb1,0x3d,0x9f,0x28,0x54,0x27,0x3d,0x55);
   c.Emit(0xb2,0xc2);c.If(10,"return");c.Word(10,0);c.Emit(0xb6,0xc6);c.If(10,"coefficientExtended");c.Word(10,65535);c.Mark("coefficientExtended");
   c.Emit(0x28,0x56,0x27,0x3d,0x5a);
   c.Mark("return");c.Emit(0x9b,1);Bin.Require(c.Bytes.Count<=Size,"Wide map multiply exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}

