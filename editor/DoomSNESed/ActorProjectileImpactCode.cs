using System;
namespace DoomSNESed {
 // Uninstalled retail direct-contact filter. Ownership is supplied by the
 // coordinated birth/lifetime graph; unknown unowned shots retain native damage.
 // A blocked friendly impact still enters the native burst state. Collision,
 // wall/height handling and splash policy are separate stages.
 internal static class ActorProjectileImpactCode {
  internal const int Hook=0x1d1a,Classifier=256;
  internal static readonly byte[] Native={0xa4,13,0x94,0xff,0xc8,0x91,1};
  internal static void ValidateLayout(byte[] rom){Bin.Require(Bin.Matches(rom,Hook,Native)&&Bin.Matches(rom,Hook+Native.Length,EngineRamLayout.Retail.WordInstruction(false,12,"MVRObj")),"Unmapped native projectile damage/return boundary.");}
  internal static byte[] Bridge(int address){Bin.Require(address>=0x1e0010&&address<=0x1f0000-Classifier,"Projectile impact helper must fit bank5E.");return new byte[]{0xf0,(byte)address,(byte)(address>>8),0xa8,0x5e,0x3d,0x98};}
  internal static byte[] Build(int address,ActorBehaviorState state){
   Bridge(address);var c=new AutomapSectorPolygonCode.Code(address&65535);
   // The unchanged ALT1 at9D21 executes in the bridge's delay slot. Complete
   // that LMS here, retaining the entire original return instruction at9D21.
   // Player projectile boost dispatch identifies that exact return address.
   byte[] load=EngineRamLayout.Retail.WordInstruction(false,12,"MVRObj");c.Emit(load[1],load[2]);
   c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x3f,0x61);c.If(12,"damage");c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"damage");
   c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0xbc,0x12,0x61);c.Word(7,0xa000);c.Word(1,38);
   c.Mark("slot");c.Emit(0x22,0xb2);c.If(9,"classify");c.Emit(0x22,0x61);c.If(12,"damage");c.Emit(0xd7);c.Jump("slot");
   c.Mark("classify");c.Call("classifier","classified");c.Word(1,2);c.Emit(0x3f,0x61);c.If(9,"skip");
   c.Mark("damage");c.Word(4,13);c.Word(11,0x9d21);c.Word(0,0x91c8);c.Word(8,0);c.Emit(0x3d,0x98,1);
   c.Mark("skip");c.Word(0,0x9d21);c.Word(8,0);c.Emit(0x3d,0x98,1);
   Bin.Require(c.Bytes.Count<=Classifier,"Projectile impact router overlaps classifier.");while(c.Bytes.Count<Classifier)c.Emit(1);c.Mark("classifier");c.Emit(ActorBlastTargetCode.BuildForProjectile((address&65535)+Classifier,state));c.Finish();Bin.Require(address+c.Bytes.Count<=0x1f0000,"Projectile impact policy exceeds bank5E.");return c.Bytes.ToArray();
  }
 }
}
