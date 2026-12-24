namespace DoomSNESed {
 // Development helper: R9 contains full controller bits, R11 is return PC.
 // Uses native signed FPS scaling/angle writeback. No persistent scratch RAM.
 // Turning while strafing uses the configured turn limit immediately; ordinary
 // non-strafe turning remains the original accelerated controller path.
 public static class CircleStrafeTurnCode {
  public const int Size=256,ControllerMask=0x1c0920;
  static readonly byte[] rotation={0x3d,0xa0,4,0x3d,0x9f,0x9e,0x4d,0x24,0xc0,0x16,0xc4,0xa0,0x14,0x3d,0xa1,0xc6,0x51,0x40,0x56,0x3f,0x71,0x90};
  public static void VerifyRetail(byte[] rom){
   Bin.Require(!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,0x230,NativeRotation(MirrorMode.Active(rom)))&&Bin.Matches(rom,ControllerMask-4,new byte[]{0xad,0xb1,6,0x29,0xff,0xf0,0x8d,0xf4,6}),"Unsupported circle-strafe controller/rotation source.");
  }
  public static byte[] Build(int address,int normal,int running,bool alwaysRun=false,bool runEnabled=true){
   return BuildCore(address,normal,running,alwaysRun,runEnabled,-1);
  }
  public static byte[] BuildWithContinuation(int address,int continuation,int normal,int running,bool alwaysRun=false,bool runEnabled=true,bool mirrored=false){
   Bin.Require(continuation>=0&&continuation<=65535,"Invalid circle-turn continuation.");return BuildCore(address,normal,running,alwaysRun,runEnabled,continuation,mirrored);
  }
  internal static byte[] NativeRotation(bool mirrored=false){var result=(byte[])rotation.Clone();if(mirrored)result[18]=0x66;return result;}
  private static byte[] BuildCore(int address,int normal,int running,bool alwaysRun,bool runEnabled,int continuation,bool mirrored=false){
   Bin.Require(address>=0&&address+Size<=65536&&normal>=1&&normal<=8192&&running>=1&&running<=8192,"Invalid circle-strafe helper parameters.");
   var c=new AutomapSectorPolygonCode.Code(address);
   c.Word(1,0x30);c.Emit(0xb9,0x71,0x20,0xb0);c.If(9,"return");
   c.Word(1,0x300);c.Emit(0xb9,0x71);c.Word(1,0x200);c.Emit(0x3f,0x61);c.If(9,"left");c.Word(1,0x100);c.Emit(0x3f,0x61);c.If(8,"return");
   c.Word(2,65535);c.Jump("speed");c.Mark("left");c.Word(2,1);
   c.Mark("speed");c.Word(6,alwaysRun?running:normal);
   if(!alwaysRun&&runEnabled){c.Word(1,0x8000);c.Emit(0xb9,0x71,0x20,0xb0);c.If(9,"sign");c.Word(6,running);}
   c.Mark("sign");c.Emit(0x20,0xb2);c.If(10,"rotate");c.Word(0,0);c.Emit(0x16,0x66);
   c.Mark("rotate");c.Emit(NativeRotation(mirrored));
   c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{c.Word(15,continuation);c.Emit(1);}c.Finish();Bin.Require(c.Bytes.Count<=Size,"Circle-strafe helper exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
