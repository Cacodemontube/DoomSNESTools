namespace DoomSNESed {
 // Live-player eye transition primitive, not installed by itself. Unsigned
 // R0=current height, R6=maximum step, R7=stance/surface target. Returns R0
 // approaching target without overshoot, including zero step. Scratch R1;
 // preserves R2..R14, banks and RAM. Caller handles native death animation.
 public static class PlayerEyeApproachCode {
  public static byte[] Build(int address,int continuation=-1){
   var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(0x3f,0x67);c.If(9,"return");c.If(12,"raise");
   // current > target: compare unsigned distance against the step.
   c.Emit(0x11,0x67,0xb1,0x3f,0x66);c.If(12,"target");c.If(9,"target");c.Emit(0xb0,0x66);c.Jump("return");
   c.Mark("raise");c.Emit(0xb7,0x11,0x60,0xb1,0x3f,0x66);c.If(12,"target");c.If(9,"target");c.Emit(0xb0,0x56);c.Jump("return");
   c.Mark("target");c.Emit(0x20,0xb7);c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{Bin.Require(continuation<=65535,"Invalid eye transition continuation.");c.Word(15,continuation);c.Emit(1);}c.Finish();
   Bin.Require(address>=0&&address+c.Bytes.Count<=65536,"Eye transition exceeds code bank.");return c.Bytes.ToArray();
  }
 }
}
