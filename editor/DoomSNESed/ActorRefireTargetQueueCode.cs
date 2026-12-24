using System;
namespace DoomSNESed {
 // Animation runs after state-list termination and before native targeting.
 // Request a native LOS/target refresh before the queued attack is processed.
 // R12=already eligible actor;R11=return;R0=success;R1..R3 scratch.
 // R4..R14/banks preserved;only an appended actor+FF80 terminator may be written.
 public static class ActorRefireTargetQueueCode {
  public const int Start=0x1780,Capacity=24,End=Start+Capacity*2,Terminator=0xff80;
  public static void Verify(byte[] source){Bin.Require(!RomLayout.SourceBuilt(source)&&Bin.Matches(source,0xeb3,new byte[]{0xf7,0x80,0x17,0xf8,0x80,0x1c})&&Bin.Matches(source,0xf25,new byte[]{0xf0,0xb0,0x17,0x67,9,7,0xbc,0x37,0x60,0xd7,0xd7}),"Native enemy targeting queue layout differs.");}
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address<65536,"Refire queue helper exceeds bank.");var c=new AutomapSectorPolygonCode.Code(address);
   Action<string> aligned=label=>{c.Word(3,PickupMagnetPoolCode.MovableStart+38);c.Emit(0x20,0x63);c.If(12,"no");c.Word(3,PickupMagnetPoolCode.MovableEnd-PickupMagnetPoolCode.MovableStart-38);c.Emit(0xb0,0x3f,0x63);c.If(13,"no");c.Word(3,38);c.Mark(label);c.Emit(0x20,0xb0);c.If(9,label+"ok");c.Emit(0x20,0x63);c.If(12,"no");c.Jump(label);c.Mark(label+"ok");};
   c.Emit(0x2c,0x10);aligned("source");c.Word(1,Start);c.Word(2,0);
   c.Mark("scan");c.Emit(0x41);c.Word(3,Terminator);c.Emit(0xb0,0x3f,0x63);c.If(9,"terminated");c.Word(3,End);c.Emit(0xb1,0x3f,0x63);c.If(13,"no");c.Emit(0xb0,0x3f,0x6c);c.If(9,"duplicate");aligned("entry");c.Jump("next");c.Mark("duplicate");c.Word(2,1);
   c.Mark("next");c.Emit(0xd1,0xd1);c.Jump("scan");c.Mark("terminated");c.Emit(0x22,0xb2);c.If(8,"yes");c.Word(3,End);c.Emit(0xb1,0x3f,0x63);c.If(13,"no");c.Emit(0xbc,0x31,0xd1,0xd1);c.Word(0,Terminator);c.Emit(0x31);
   c.Mark("yes");c.Word(0,1);c.Jump("return");c.Mark("no");c.Word(0,0);c.Mark("return");c.Emit(0x9b,1);Bin.Require(address+c.Bytes.Count<=65536,"Refire queue helper crosses bank.");c.Finish();return c.Bytes.ToArray();
  }
 }
}
