namespace DoomSNESed {
 // Development-only ownership lookup. Not installed or exposed as a BFG option.
 // Inactive, unlinked fixed-object records reserve +2 for a tagged key,
 // +4 for the inactive/invalid-type marker, and +6 for the shooter pointer.
 // R7=exact tagged key. Returns R0=unique matching record or zero; duplicates
 // fail closed. Read-only, preserves R7..R13 and banks, returns through R11.
 public static class EnemyBlastOwnerLookupCode {
  public const int Size=256,Marker=0xff00,KeyPrefix=0xa000;
  public static byte[] Build(int address){return Build(address,false);}
  public static byte[] BuildWithSpecies(int address){return Build(address,true);}
  public static byte[] BuildWithActorTypes(int address){return Build(address,true,true);}
  static byte[] Build(int address,bool species,bool actorTypes=false) {
   Bin.Require(address>=0&&address+Size<=65536,"Enemy blast lookup exceeds its code bank.");
   var c=new AutomapSectorPolygonCode.Code(address);
   c.Word(6,0);c.Word(1,0xf000);c.Emit(0xb7,0x71);c.Word(1,KeyPrefix);c.Emit(0x3f,0x61);c.If(8,"return");
   c.Word(2,PickupMagnetPoolCode.FixedStart);c.Word(3,180);
   c.Mark("scan");
   // Allocated unlinked records have Next=0. Free records have Next=ffff.
   c.Emit(0x42,0x20,0xb0);c.If(8,"next");
   c.Emit(0xa1,2,0xb2,0x14,0x51,0x44,0x3f,0x67);c.If(8,"next");
   c.Emit(0xd4,0xd4);if(actorTypes)EnemyBlastOwnerIdentityCode.RequireActorType(c,4,"next");else if(species)EnemyBlastOwnerIdentityCode.Require(c,4,"next");else{c.Emit(0x44);c.Word(1,Marker);c.Emit(0x3f,0x61);c.If(8,"next");}
   c.Emit(0x20,0xb6);c.If(8,"duplicate");c.Emit(0x26,0xb2);
   c.Mark("next");c.Emit(0xa1,8,0x22,0x51,0xe3);c.If(8,"scan");c.Jump("return");
   c.Mark("duplicate");c.Word(6,0);
   c.Mark("return");c.Emit(0x20,0xb6,0x9b,1);c.Finish();
   Bin.Require(c.Bytes.Count<=Size,"Enemy blast lookup exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);
   return c.Bytes.ToArray();
  }
 }
}
