using System;using System.Linq;
namespace DoomSNESed {
 // Uninstalled coordinated projectile-ownership foundation. Uses the existing
 // pre-initialization hook. No projectile flag bits or live actor fields are
 // borrowed: player damage boosts already own projectile flag bits1..2.
 internal static class ActorProjectileBirthCode {
  internal const int Modes=512,Claim=768,Retire=Claim+EnemyBlastOwnerClaimCode.Size,Size=Retire+ActorProjectileOwnerRetireCode.Size;
  internal static byte[] Bridge(int address){Range(address);return EnemyBlastBirthProgramCode.Bridge(address);}
  static void Range(int address){Bin.Require(address>=0x1e0010&&address<=0x1f0000-Size,"Projectile birth ownership must fit bank5E.");}
  internal static byte[] Build(int address,ActorBehaviorState state,bool trackAll=false){
   Range(address);state.Validate();var c=new AutomapSectorPolygonCode.Code(address&65535);
   // R8 keeps the newly allocated processing-list entry across the claim.
   // Its high bit marks a selective launch locally; it is never stored in RAM.
   c.Emit(0x21,0x18);
   foreach(int definition in EnemyProjectileQueueCode.Projectiles){c.Word(1,definition);c.Emit(0xbd,0x3f,0x61);c.If(9,"candidate");}c.Jump("native");
   c.Mark("candidate");c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xba,0x3f,0x61);c.If(12,"normal");c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xba,0x3f,0x61);c.If(13,"normal");
   c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0xba,0x12,0x61);c.Word(1,38);
   c.Mark("parentAlign");c.Emit(0x22,0xb2);c.If(9,"mode");c.Emit(0x22,0x61);c.If(12,"normal");c.Jump("parentAlign");
   // ROMB does not refresh the ROM read buffer. Set the bank before writing
   // R14, so GETB fetches this mode table rather than the previous ROM bank.
   c.Mark("mode");c.Emit(0xa1,5,0xba,0x10,0x51,0x3d,0x40,0x20,0x12,0xa0,0x5e,0x3f,0xdf);c.Word(1,address+Modes);c.Emit(0xb2,0x1e,0x51,0xef,0x20,0xb0);c.If(9,"normal");c.Word(1,0x8000);c.Emit(0xb8,0xc1,0x20,0x18);c.Jump("track");
   // Normal BFGs retain the existing owned-radius behavior and Plasma fallback.
   // Other normal launches do not consume additional fixed-object records.
   c.Mark("normal");
   c.Mark("track");c.Emit(0x2b,0x19);c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x3f,0x61);c.If(12,"failed");c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"failed");
   c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0xbc,0x12,0x61);c.Word(7,0xa000);c.Word(1,38);
   c.Mark("slot");c.Emit(0x22,0xb2);c.If(9,"retire");c.Emit(0x22,0x61);c.If(12,"failed");c.Emit(0xd7);c.Jump("slot");
   // Normal enemy launches must not inherit a previous friendly shooter.
   // At this boundary the native allocator has proved the new slot was free.
   c.Mark("retire");c.Call("retireCode","retired");c.Emit(0x28,0xb8);c.If(11,"claim");if(trackAll)c.Jump("claim");c.Word(1,0xdb92);c.Emit(0xbd,0x3f,0x61);c.If(8,"restore");
   c.Mark("claim");c.Call("claimCode","claimed");c.Emit(0x20,0xb0);c.If(9,"failed");c.Jump("restore");
   c.Mark("failed");c.Emit(0x28,0xb8);c.If(11,"cancel");c.Word(1,0xdb92);c.Emit(0xbd,0x3f,0x61);c.If(8,"restore");c.Word(13,0xdbad);
   c.Mark("restore");c.Emit(0x29,0x1b);
   c.Mark("native");c.Emit(EnemyBlastBirthProgramCode.Native);c.Word(2,0x9a95);c.Word(8,0);c.Emit(0xb2,0x3d,0x98,1);
   // Claim failures for selective attacks abort this queued birth, rather than
   // spawning an unprotected fallback. The allocator has not touched the free
   // object's fields yet; undo only its new processing entry and both counts.
   c.Mark("cancel");c.Word(1,0x7fff);c.Emit(0xb8,0x11,0x71);c.Word(0,65535);c.Emit(0x31);
   foreach(string counter in new[]{"RLNumMObjs","RLNumPMObjs"}){c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,counter));c.Emit(0xe0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,counter));}
   // Native9A45 starts with MOVES R13,R0, after its queued-definition load.
   // Fetch that word in the transfer delay slot, as the original loop does.
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,6,"ENEnemy"));c.Word(0,0x9a45);c.Word(8,0);c.Emit(0x3d,0x98,0x46);
   Bin.Require(c.Bytes.Count<=Modes,"Projectile birth router overlaps mode table.");while(c.Bytes.Count<Modes)c.Emit(1);c.Emit(state.Modes);c.Mark("claimCode");c.Emit(EnemyBlastOwnerClaimCode.BuildWithActorParent10((address&65535)+Claim));c.Mark("retireCode");c.Emit(ActorProjectileOwnerRetireCode.Build((address&65535)+Retire));c.Finish();Bin.Require(c.Bytes.Count==Size,"Projectile birth helper size differs.");return c.Bytes.ToArray();
  }
 }
}
