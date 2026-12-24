namespace DoomSNESed {
 // Private polygon interpolation scale. Signed32 R1:R2 * unsigned16 R6 /
 // 65536, rounded down -> signed32 R7:R8. No coordinate narrowing.
 // R0/R3/R4/R5/R7/R8/R9/R10/R14/flags/cache scratch. Inputs,R11..R13,
 // RAM/banks preserved. Caller handles exact endpoint fraction1 separately.
 public static class AutomapQ16ScaleCode {
  public const int Multiply=32,Size=Multiply+AutomapWideMultiplyCode.Size;
  public static int EntryBytes { get; private set; }
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Q16 polygon scale crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(0x2e,0xbb);c.Call("multiply","multiplied");
   c.Emit(0xb6,0xc6);c.If(10,"return");c.Emit(0x28,0x52,0x27,0x3d,0x51);
   c.Mark("return");c.Emit(0x2b,0xbe,0x9b,1);
   EntryBytes=c.Bytes.Count;Bin.Require(c.Bytes.Count<=Multiply,"Q16 polygon scale exceeds multiply offset.");while(c.Bytes.Count<Multiply)c.Emit(1);c.Mark("multiply");c.Emit(AutomapWideMultiplyCode.Build(address+Multiply));c.Finish();return c.Bytes.ToArray();
  }
 }
}


