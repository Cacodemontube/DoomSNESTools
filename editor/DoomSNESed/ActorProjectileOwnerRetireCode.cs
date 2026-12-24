namespace DoomSNESed {
 // Only at a proven new movable-slot lifetime, before it joins a sector list.
 // Enemy births call before initialization; player births call just after it.
 // The allocator proves matching launch records belong to the previous
 // lifetime. Retire all recognized copies, including duplicates, before reuse.
 // R7=launch key,R11=return; R0=count; scratch R0..R6/R14, banks preserved.
 internal static class ActorProjectileOwnerRetireCode {
  internal const int Size=256;
  internal static byte[] Build(int address){
   Bin.Require(address>=0&&address<=65536-Size,"Projectile owner retirement exceeds its bank.");var c=new AutomapSectorPolygonCode.Code(address);c.Word(5,0);c.Word(1,0xa001);c.Emit(0xb7,0x3f,0x61);c.If(12,"return");c.Word(1,0xa064);c.Emit(0xb7,0x3f,0x61);c.If(13,"return");c.Word(2,PickupMagnetPoolCode.FixedStart);c.Word(3,180);
   c.Mark("scan");c.Emit(0x42,0x20,0xb0);c.If(8,"next");c.Emit(0xa1,2,0xb2,0x14,0x51,0x44,0x3f,0x67);c.If(8,"next");c.Emit(0xd4,0xd4);EnemyBlastOwnerIdentityCode.RequireActorType(c,4,"next");
   c.Emit(0x22,0x14);c.Word(0,0);c.Emit(0x34,0xd4,0xd4,0x34,0xd4,0xd4,0x34,0xd4,0xd4,0x34,0xd5);
   c.Mark("next");c.Emit(0xa1,8,0x22,0x51,0xe3);c.If(8,"scan");c.Mark("return");c.Emit(0x25,0x10,0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Projectile owner retirement exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
