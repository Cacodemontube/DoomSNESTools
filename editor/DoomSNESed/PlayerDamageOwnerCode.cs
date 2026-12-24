using System;
namespace DoomSNESed {
 // Read-only bridge to the coordinated projectile graph's existing launch
 // records. R12=projectile; R0=validated shooter or0. Scratch R0..R8/R14;
 // R9..R13 and banks preserved. No new ownership/lifetime convention.
 // Requires the coordinated birth/retire/cleanup graph when installed.
 public static class PlayerDamageOwnerCode {
  public const int Lookup=512,Size=Lookup+EnemyBlastOwnerLookupCode.Size;
  static void Address(AutomapSectorPolygonCode.Code c,int obj,int offset,int result){c.Emit(0xa0,(byte)offset,(byte)(0xb0+obj),(byte)(0x10+result),0x50);}
  public static byte[] Build(int p){Bin.Require(p>=0&&p+Size<=65536,"Damage shooter lookup exceeds native bank.");var c=new AutomapSectorPolygonCode.Code(p,p);c.Emit(0x28,0xbb);
   c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x12,0x61);c.If(12,"fail");c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"fail");c.Word(7,0xa001);c.Word(1,38);
   c.Mark("slot");c.Emit(0x20,0xb2);c.If(9,"slotValid");c.Emit(0x22,0x61);c.If(12,"fail");c.Emit(0xd7);c.Jump("slot");c.Mark("slotValid");c.Emit(0x22,0xbc,0x42,0xd0);c.If(9,"fail");Address(c,12,4,0);c.Emit(0x3d,0x40);c.Word(1,0x40);c.Emit(0x71);c.If(9,"fail");
   c.Call("lookup","lookedUp");c.Emit(0x20,0xb0);c.If(9,"fail");c.Emit(0x26,0xb0);Address(c,6,6,0);c.Emit(0x15,0x40);c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xb5,0x12,0x61);c.If(12,"fail");c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xb5,0x3f,0x61);c.If(13,"fail");c.Word(1,38);
   c.Mark("parentSlot");c.Emit(0x20,0xb2);c.If(9,"parentValid");c.Emit(0x22,0x61);c.If(12,"fail");c.Jump("parentSlot");c.Mark("parentValid");c.Emit(0x22,0xb5,0x42,0xd0);c.If(9,"fail");Address(c,5,4,0);c.Emit(0x3d,0x40);c.Word(1,0x40);c.Emit(0x71);c.If(9,"fail");
   ActorBlastIdentity.Decode(c,6,4,1);c.Emit(0x24,0xb0);Address(c,5,5,0);c.Emit(0x3d,0x40,0x3f,0x64);c.If(8,"fail");c.Emit(0x20,0xb5);c.Jump("return");c.Mark("fail");c.Word(0,0);c.Mark("return");c.Emit(0x2b,0xb8,0x9b,1);
   Bin.Require(c.Bytes.Count<=Lookup,"Damage owner router overlaps lookup.");while(c.Bytes.Count<Lookup)c.Emit(1);c.Mark("lookup");c.Emit(EnemyBlastOwnerLookupCode.BuildWithActorTypes(p+Lookup));c.Finish();Bin.Require(c.Bytes.Count==Size,"Damage owner graph sizing differs.");return c.Bytes.ToArray();
  }
 }
}
