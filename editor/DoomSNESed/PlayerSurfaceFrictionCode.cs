namespace DoomSNESed {
 // Called only after the native grounded friction gate. R6 contains the
 // global moving/coasting coefficient. R0/R1 are dead native scratch; all
 // other caller registers, banks and RAM remain untouched.
 public static class PlayerSurfaceFrictionCode {
  public static byte[] Build(int address,int[] coefficients,int continuation=-1){
   var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"MPPlayerObject"));c.Word(0,0x5a8e);c.Emit(0xb1,0x3f,0x60);c.If(8,"return");
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"EMNUMSECTORS"));c.Emit(0x20,0xb1);c.If(9,"return");c.Word(0,206);c.Emit(0xb1,0x3f,0x60);c.If(13,"return");
   c.Word(1,0x5aa4);c.Emit(0x3d,0x41);
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"EMNUMSECTORS"));c.Emit(0x3f,0x61);c.If(13,"return");
   c.Emit(0x3f,0x8e);c.Word(1,PlayerSurfaceLookupCode.SectorData+8);c.Emit(0x11,0x51,0x3d,0x41);
   // The selector's own return goes directly to our caller's R11.
   c.Emit(SurfaceFrictionRulesCode.Build(address+c.Bytes.Count,coefficients,continuation));
   c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{Bin.Require(continuation<=65535,"Invalid player surface continuation.");c.Word(15,continuation);c.Emit(1);}c.Finish();
   Bin.Require(address>=0&&address+c.Bytes.Count<=65536,"Player surface friction exceeds its code bank.");return c.Bytes.ToArray();
  }
 }
}
