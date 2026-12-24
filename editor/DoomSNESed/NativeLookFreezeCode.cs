using System;
namespace DoomSNESed {
 // Shared rlmove.a velocity read, after coordinates/diameter are loaded.
 // Applies to the live player only. Every native/boost XY sweep passes here.
 // R1/R2 and R7/R8 are live coordinates; R3 and R13 are assigned later in the
 // native blockmap pass and are scratch here. R11/R12 remain the caller/object.
 public static class NativeLookFreezeCode {
  public const int Hook=0x1ff3,Continuation=0x9ffb,Size=128;
  public static readonly byte[] Native={0x3e,0x54,0x19,0x40,0xd0,0xd0,0x1a,0x40};
  static void Range(int p){Bin.Require(p>=0&&p<=0x200000-Size&&(p&65535)<=65536-Size,"Native look movement helper crosses its ROM bank.");}
  public static void VerifyContext(byte[] rom){Bin.Require(!RomLayout.SourceBuilt(rom)&&EngineRamLayout.Retail.Address("MPPlayerObject")==0x18c&&EngineRamLayout.Retail.Address("PlayerJoy")==0x1f0&&EngineRamLayout.Retail.Address("PlayerDead")==0x2c&&Bin.Matches(rom,Hook+Native.Length,EngineRamLayout.Retail.WordInstruction(false,0,"RLLineCount"))&&Bin.Matches(rom,Hook+Native.Length+3,new byte[]{0xd0,0x90}),"Native look movement context differs from the supported layout.");}
  public static void VerifyRetail(byte[] rom){VerifyContext(rom);Bin.Require(Bin.Matches(rom,Hook,Native),"The shared velocity read is already modified by an unknown routine.");}
  public static byte[] Bridge(int p){Range(p);return new byte[]{0xf0,(byte)p,(byte)(p>>8),0xa9,(byte)(0x40+(p>>16)),0x3d,0x99,1};}
  public static byte[] Build(int p,bool enabled=true){
   Range(p);var c=new AutomapSectorPolygonCode.Code(p&65535);
   if(enabled){
    c.Emit(EngineRamLayout.Retail.WordInstruction(false,3,"MPPlayerObject"));c.Emit(0xbc,0x3f,0x63);c.If(8,"read");
    c.Emit(EngineRamLayout.Retail.WordInstruction(false,3,"PlayerDead"));c.Emit(0x23,0xb3);c.If(8,"read");
    c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"PlayerJoy"));c.Word(3,0x8000);c.Emit(0x73);c.If(9,"read");
    // Clear the stored fixed-point velocities, not only their integer parts.
    c.Emit(0x20,0xbc,0xa3,16,0x53,0x23,0xb0,0xa0,0,0x33,0xd3,0xd3,0x33);
   }
   c.Mark("read");c.Emit(0x20,0xbc,0xa3,16,0x53,0x19,0x40,0xd0,0xd0,0x1a,0x40);
   // Select R3 as LJMP's source so R0 retains the native address of VY.
   c.Word(3,Continuation);c.Emit(0xad,0,0xb3,0x3d,0x9d,1);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Native look movement helper exceeds its reservation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
