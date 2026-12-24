namespace DoomSNESed {
 // Private wide-plane span boundary. R13=context from AutomapWidePlaneCode,
 // R8=remaining width1..72, R12=0 for >=0 BSP or1 for >0 leaf-wall comparison.
 // Returns first classification change t>=1 capped at width in R9, initial
 // classification in R10. Delta must fit signed32; strict side-1 must fit48.
 // R0..R7/R9/R10/flags/cache scratch. R8/R11..R14 and banks preserved.
 // Only context34..35 return scratch written; plane inputs remain unchanged.
 public static class AutomapWideBoundaryCode {
  public const int Divide=176,Size=Divide+AutomapWideBoundedDivideCode.Size;
  static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Wide sector boundary crosses program bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Emit(2);Pointer(c,0,34);c.Emit(0xbb,0x30);
   Pointer(c,0,12);c.Emit(0x13,0x40,0xd0,0xd0,0x12,0x40,0xd0,0xd0,0x11,0x40);
   c.Emit(0xbc,0xcc);c.If(9,"sideReady");c.Word(4,1);c.Emit(0x23,0x64);c.Word(4,0);c.Emit(0x22,0x3d,0x64,0x21,0x3d,0x64);c.Mark("sideReady");
   Pointer(c,0,18);c.Emit(0x16,0x40,0xd0,0xd0,0x15,0x40);c.Word(7,1);
   c.Emit(0xb1,0xc1);c.If(11,"negative");c.Emit(0xb5,0xc5);c.If(10,"cap");
   c.Emit(0x25,0x4f,0x26,0x4f,0x26,0x3e,0x51);c.Word(4,0);c.Emit(0x25,0x3d,0x54);c.Jump("divide");
   c.Mark("negative");c.Word(7,0);c.Emit(0xb5,0xc5);c.If(11,"cap");c.Emit(0xb5,0xc6);c.If(9,"cap");
   c.Emit(0x21,0x4f,0x22,0x4f,0x23,0x4f);
   c.Mark("divide");c.Call("division","divisionReturn");c.Emit(0xb9,0x3f,0x68);c.If(13,"return");c.Emit(0xd9);c.Jump("return");
   c.Mark("cap");c.Emit(0x29,0xb8);
   c.Mark("return");c.Emit(0x2a,0xb7);Pointer(c,0,34);c.Emit(0x1b,0x40,0x9b,1);
   Bin.Require(c.Bytes.Count<=Divide,"Wide sector boundary exceeds divider offset.");while(c.Bytes.Count<Divide)c.Emit(1);c.Mark("division");c.Emit(AutomapWideBoundedDivideCode.Build(address+Divide));c.Finish();return c.Bytes.ToArray();
  }
 }
}

