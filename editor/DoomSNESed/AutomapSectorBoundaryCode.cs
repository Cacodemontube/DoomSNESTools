namespace DoomSNESed {
 // Private exact scanline crossing primitive; not installed in a ROM hook.
 // Signed32 side R1:R2, signed32 per-pixel step R5:R6, remaining width R8
 // (1..72) -> R9=min(first t>=1 where side changes its >=0 classification,width).
 // The caller must bound the row so side+t*step stays in signed32 range.
 // Strict >0 halfplanes use side-1 as input, after checking subtraction range.
 // R0..R6/R9/R10/R14/flags/cache scratch. R7/R8/R11/R12/R13, all RAM/banks preserved.
 public static class AutomapSectorBoundaryCode {
  public const int Divide=96,Size=Divide+AutomapSectorBoundedDivideCode.Size;
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Sector boundary code crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(0x2e,0xbb,0xb1,0xc1);c.If(11,"negative");
   c.Emit(0xb5,0xc5);c.If(10,"cap");
   // Nonnegative side decreasing: floor(side/abs(step))+1.
   c.Emit(0x25,0x4f,0x26,0x4f,0x26,0x3e,0x51,0xa0,0,0x25,0x3d,0x50);c.Jump("divide");
   c.Mark("negative");c.Emit(0xb5,0xc5);c.If(11,"cap");c.Emit(0xb5,0xc6);c.If(9,"cap");
   // Negative side increasing: floor((abs(side)-1)/step)+1.
   c.Emit(0x21,0x4f,0x22,0x4f);
   c.Mark("divide");c.Call("division","divisionReturn");
   c.Emit(0xb9,0x3f,0x68);c.If(13,"return");c.Emit(0xd9);c.Jump("return");
   c.Mark("cap");c.Emit(0x29,0xb8);
   c.Mark("return");c.Emit(0x2b,0xbe,0x9b,1);
   Bin.Require(c.Bytes.Count<=Divide,"Sector boundary wrapper exceeds allocation.");
   while(c.Bytes.Count<Divide)c.Emit(1);c.Mark("division");c.Emit(AutomapSectorBoundedDivideCode.Build(address+Divide,7));c.Finish();return c.Bytes.ToArray();
  }
 }
}

