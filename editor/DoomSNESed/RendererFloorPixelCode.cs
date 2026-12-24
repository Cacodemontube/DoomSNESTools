namespace DoomSNESed {
 // One physical pixel per iteration, unlike native _DFL5400's pixel pairs.
 // Input R0/R4=two 8-bit dither colours, R1/R2=X/Y, R12=positive span length.
 // Caller handles zero/terminator and parity; R4/R13 and flags are scratch.
 // Isolated primitive, not yet wired into an exportable floor drawer.
 public static class RendererFloorPixelCode {
  public const int Size=18;
  public static byte[] Build(int pc,int continuation){
   Bin.Require(pc>=0&&pc+Size<=65536&&continuation>=0&&continuation<=65535,"Invalid single-pixel floor loop placement.");
   byte[] code={0x24,0x4d,0x20,0xc4,0xfd,0,0,0x20,0x4e,0x4c,0x20,0x4d,0x3c,0x01,0xff,0,0,0x01};Bin.W16(code,5,pc+7);Bin.W16(code,15,continuation);return code;
  }
 }
}
