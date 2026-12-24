namespace DoomSNESed {
 // Run only AFTER all radius entries have been consumed. Clear pending keys
 // and launch records whose movable slot is free, inactive or no longer BFG.
 // R0=number cleared; scratch R0..R6/R14, preserves R7..R13/banks/RAM outside
 // removed eight-byte records. Unknown/corrupt records are left untouched.
 public static class EnemyBlastOwnerCleanupCode {
  public const int Size=512;
  public static byte[] Build(int address,bool nativeHandoff=false) {
   return Build(address,nativeHandoff,false);
  }
  public static byte[] BuildWithSpecies(int address,bool nativeHandoff=false) {
   return Build(address,nativeHandoff,true);
  }
  public static byte[] BuildWithActorTypes(int address,bool nativeHandoff=false){return Build(address,nativeHandoff,true,true);}
  internal static byte[] BuildWithProjectiles(int address,bool nativeHandoff=false){return Build(address,nativeHandoff,true,true,true);}
  private static byte[] Build(int address,bool nativeHandoff,bool species,bool actorTypes=false,bool projectiles=false) {
   Bin.Require(address>=0&&address+Size<=65536,"Enemy blast cleanup exceeds its bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(1,PickupMagnetPoolCode.FixedStart);c.Word(2,180);c.Word(5,0);
   c.Mark("scan");c.Emit(0x41,0x20,0xb0);c.If(8,"next");
   c.Word(14,4);c.Emit(0xb1,0x10,0x5e);
   if(species){
    // R1 is the live pool cursor; identity validation must preserve it.
    c.Emit(0x26,0xb0,0x46);c.Word(14,actorTypes?ActorBlastIdentity.Mask:0xfff0);c.Emit(0x20,0x7e);c.Word(14,actorTypes?ActorBlastIdentity.Marker:EnemyBlastOwnerLookupCode.Marker);c.Emit(0x3f,0x6e);c.If(8,"next");
    if(actorTypes)ActorBlastIdentity.Decode(c,6,0,14);else{c.Emit(0x46);c.Word(14,15);c.Emit(0x20,0x7e);}c.Word(14,6);c.Emit(0x3f,0x6e);c.If(12,"next");c.Word(14,15);c.Emit(0x3f,0x6e);if(actorTypes){c.If(12,"validActor");c.Word(14,70);c.Emit(0x3f,0x6e);c.If(12,"next");c.Mark("validActor");}else c.If(13,"next");
   }else {c.Emit(0x40);c.Word(14,actorTypes?ActorBlastIdentity.Marker:EnemyBlastOwnerLookupCode.Marker);c.Emit(0x3f,0x6e);c.If(8,"next");}
   c.Word(14,2);c.Emit(0xb1,0x10,0x5e,0x13,0x40);
   c.Word(14,EnemyBlastTargetCode.PendingKey);c.Emit(0xb3,0x3f,0x6e);c.If(12,"launch");
   c.Word(14,EnemyBlastTargetCode.PendingKey+14);c.Emit(0xb3,0x3f,0x6e);c.If(12,"clear");
   c.Mark("launch");c.Word(14,0xa001);c.Emit(0xb3,0x3f,0x6e);c.If(12,"next");
   c.Word(14,0xa064);c.Emit(0xb3,0x3f,0x6e);c.If(13,"next");
   c.Word(14,0xa000);c.Emit(0xb3,0x14,0x6e);c.Word(14,38);c.Emit(0xb4,0x14,0x3d,0x8e);c.Word(14,PickupMagnetPoolCode.MovableStart);c.Emit(0x24,0x5e);
   c.Emit(0x44,0xd0);c.If(9,"clear");
   c.Word(14,30);c.Emit(0xb4,0x10,0x5e,0x40);
   if(projectiles){for(int i=0;i<EnemyProjectileQueueCode.Projectiles.Length;i++){c.Word(14,EnemyProjectileQueueCode.Projectiles[i]);c.Emit(0x3f,0x6e);c.If(9,"definition"+i);}c.Jump("clear");for(int i=0;i<EnemyProjectileQueueCode.Projectiles.Length;i++){c.Mark("definition"+i);c.Word(3,new[]{64,65,66,67,66,68}[i]);c.Jump("checkType");}c.Mark("checkType");c.Emit(0xa0,5,0xb4,0x50,0x3d,0x40,0x3f,0x63);c.If(8,"clear");}
   else{c.Word(14,0xdb92);c.Emit(0x3f,0x6e);c.If(8,"clear");}
   c.Word(14,4);c.Emit(0xb4,0x10,0x5e,0x3d,0x40);c.Word(14,0xc0);c.Emit(0x20,0x7e,0x3f,0x6e);c.If(9,"next");
   c.Mark("clear");c.Word(0,0);c.Emit(0x31,0xd1,0xd1,0x31,0xd1,0xd1,0x31,0xd1,0xd1,0x31,0xe1,0xe1,0xe1,0xe1,0xe1,0xe1,0xd5);
   c.Mark("next");c.Emit(0x21,0x3e,0x58,0xe2);c.If(8,"scan");
   if(nativeHandoff){c.Word(0,0x97fe);c.Word(8,0);c.Emit(0x3d,0x98,1);}
   else c.Emit(0x20,0xb5,0x9b,1);
   c.Finish();Bin.Require(c.Bytes.Count<=Size,"Enemy blast cleanup exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}

