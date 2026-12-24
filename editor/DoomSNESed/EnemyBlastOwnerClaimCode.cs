namespace DoomSNESed {
 // Development only. R7=tagged key, R8=aligned non-player shooter pointer.
 // Returns R0=record or zero; preserves R7..R13 and banks. Writes only one
 // eight-byte record, after a complete scan rules out duplicate ownership.
 // Retail fixed slots are reset through Flags/Type, not the movable Next=-1
 // convention. Only wholly zero Flags/Type words count as unused here.
 public static class EnemyBlastOwnerClaimCode {
  public const int Size=512;
  public static byte[] Build(int address){return Build(address,false);}
  public static byte[] BuildWithSpecies(int address){return Build(address,true);}
  public static byte[] BuildWithActorTypes(int address){return Build(address,true,true);}
  internal static byte[] BuildWithActorParent10(int address){return Build(address,true,true,10);}
  static byte[] Build(int address,bool species,bool actorTypes=false,int parent=8) {
   Bin.Require(address>=0&&address+Size<=65536,"Enemy blast owner claim exceeds its bank.");
   var c=new AutomapSectorPolygonCode.Code(address);
   c.Word(6,0);c.Word(5,0);
   c.Word(1,0xf000);c.Emit(0xb7,0x71);c.Word(1,EnemyBlastOwnerLookupCode.KeyPrefix);c.Emit(0x3f,0x61);c.If(8,"fail");
   c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit((byte)(0xb0+parent),0x14,0x61);c.If(12,"fail");
   c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit((byte)(0xb0+parent),0x3f,0x61);c.If(13,"fail");
   c.Word(1,38);c.Mark("align");c.Emit(0x20,0xb4);c.If(9,"aligned");c.Emit(0x24,0x61);c.If(12,"fail");c.Jump("align");
   c.Mark("aligned");
   if(species){c.Word(1,5);c.Emit((byte)(0xb0+parent),0x10,0x51,0x3d,0x40);c.Word(1,6);c.Emit(0x3f,0x61);c.If(12,"fail");c.Word(1,15);c.Emit(0x3f,0x61);if(actorTypes){c.If(12,"validActor");c.Word(1,70);c.Emit(0x3f,0x61);c.If(12,"fail");c.Mark("validActor");}else c.If(13,"fail");if(actorTypes)ActorBlastIdentity.Encode(c);else{c.Word(14,EnemyBlastOwnerLookupCode.Marker);c.Emit(0x2e,0x50);}}
   c.Word(2,PickupMagnetPoolCode.FixedStart);c.Word(3,180);
   c.Mark("scan");c.Emit(0xa1,4,0xb2,0x14,0x51,0x44,0x20,0xb0);c.If(8,"occupied");
   c.Emit(0x20,0xb5);c.If(8,"next");c.Emit(0x25,0xb2);c.Jump("next");
   c.Mark("occupied");if(actorTypes)EnemyBlastOwnerIdentityCode.RequireActorType(c,4,"next");else if(species)EnemyBlastOwnerIdentityCode.Require(c,4,"next");else{c.Word(1,EnemyBlastOwnerLookupCode.Marker);c.Emit(0x3f,0x61);c.If(8,"next");}
   c.Emit(0x42,0x20,0xb0);c.If(8,"next");
   c.Emit(0xa1,2,0xb2,0x14,0x51,0x44,0x3f,0x67);c.If(8,"next");
   c.Emit(0x20,0xb6);c.If(8,"fail");c.Emit(0x26,0xb2);
   c.Mark("next");c.Emit(0xa1,8,0x22,0x51,0xe3);c.If(8,"scan");
   c.Emit(0x20,0xb6);c.If(8,"write");c.Emit(0x26,0xb5,0x20,0xb6);c.If(9,"fail");
   c.Mark("write");c.Emit(0x22,0xb6);c.Word(0,0);c.Emit(0x32,0xd2,0xd2,0xb7,0x32,0xd2,0xd2);if(species)c.Emit(0x20,0xbe);else c.Word(0,EnemyBlastOwnerLookupCode.Marker);c.Emit(0x32,0xd2,0xd2,(byte)(0xb0+parent),0x32);c.Jump("return");
   c.Mark("fail");c.Word(6,0);
   c.Mark("return");c.Emit(0x20,0xb6,0x9b,1);c.Finish();
   Bin.Require(c.Bytes.Count<=Size,"Enemy blast claim exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);
   return c.Bytes.ToArray();
  }
 }
}

