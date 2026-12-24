using System;using System.Linq;
namespace DoomSNESed {
 // Private integrated prototype. Both normal turn and completed strafe enter
 // the far wrapper; normal accelerated MouseX and strafe velocity stay native.
 // R3 is dead movement scratch at this boundary and carries saved R8. R7..R13
 // remain live and are preserved, including the original R11 continuation.
 public static class CircleStrafeProgramCode {
  public const int Hook=0x228,Restore=0x234,Forward=0x8246,Helper=128,Cleanup=400,Size=512;
  static void Range(int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Circle-strafe program must fit native GSU bank5F.");}
  public static byte[] Bridge(int p){Range(p);return new byte[]{0x23,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5f,0x3d,0x98,1};}
  public static byte[] RestoreCode(){return new byte[]{0x28,0xb3,0xff,0x46,0x82,1};}
  public static byte[] Build(int p,int normal,int running,bool alwaysRun=false,bool runEnabled=true,bool enabled=true,bool mirrored=false){
   Range(p);int pc=p&65535;var c=new AutomapSectorPolygonCode.Code(pc);
   c.Word(1,0x30);c.Emit(0xb9,0x71,0x20,0xb0);c.If(8,enabled?"circle":"finish");
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,6,"PlayerMouseX"));c.Emit(0x26,0xb6);c.If(9,"finish");c.Emit(CircleStrafeTurnCode.NativeRotation(mirrored));c.Jump("finish");
   c.Mark("circle");c.Word(15,pc+Helper);c.Emit(1);
   c.Mark("finish");c.Word(15,pc+Cleanup);c.Emit(1);
   Bin.Require(c.Bytes.Count<=Helper,"Circle-strafe dispatch overlaps turn helper.");while(c.Bytes.Count<Helper)c.Emit(1);
   c.Emit(CircleStrafeTurnCode.BuildWithContinuation(pc+Helper,pc+Cleanup,normal,running,alwaysRun,runEnabled,mirrored));
   while(c.Bytes.Count<Cleanup)c.Emit(1);c.Word(0,0x8000+Restore);c.Word(8,0);c.Emit(0x3d,0x98,1);c.Finish();
   Bin.Require(c.Bytes.Count<=Size,"Circle-strafe program exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
  public static void InstallPrototype(byte[] rom,int p,int normal,int running,bool alwaysRun=false,bool runEnabled=true){
   Range(p);CircleStrafeTurnCode.VerifyRetail(rom);
   Bin.Require(Bin.Matches(rom,0x225,new byte[]{5,0x1f,0x90})&&Bin.Matches(rom,Hook,new byte[]{0x3d,0xa6,0xf9,0x26,0xb6,9,0x17,1}),"Unsupported native strafe/rotation entry.");
   Bin.Require(Enumerable.Range(p,Size).All(i=>rom[i]==255)&&!EngineStorage.Owned(rom).Any(b=>p<b.InitialAddress+b.Data.Length&&p+Size>b.InitialAddress),"Circle-strafe prototype needs explicitly freed ROM space.");
   var staged=(byte[])rom.Clone();var code=Build(p,normal,running,alwaysRun,runEnabled,true,MirrorMode.Active(rom));Buffer.BlockCopy(code,0,staged,p,Size);var bridge=Bridge(p);Buffer.BlockCopy(bridge,0,staged,Hook,bridge.Length);var restore=RestoreCode();Buffer.BlockCopy(restore,0,staged,Restore,restore.Length);
   staged[0x226]=1;Bin.W16(staged,CircleStrafeTurnCode.ControllerMask,0xf3ff);Buffer.BlockCopy(staged,0,rom,0,rom.Length);
  }
 }
}
