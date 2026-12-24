namespace DoomSNESed {
 // Input-routing foundation; gameplay jump/crouch helpers and UI are separate.
 // Leave the physical Run bit in JOY/PlayerJoy for the replacement action.
 public static class RunButtonMovementCode {
  public static void Patch(byte[] bytes,bool replaced,bool alwaysRun){
   PlayerMovement.Verify(bytes);int mask=replaced&&!alwaysRun?0:32768;
   bytes[0x1c097c]=(byte)(alwaysRun?9:0x29);Bin.W16(bytes,0x1c097d,mask);
   bytes[0x3b1]=(byte)(alwaysRun?0xc1:0x71);Bin.W16(bytes,0x3af,mask);
  }
 }
}
