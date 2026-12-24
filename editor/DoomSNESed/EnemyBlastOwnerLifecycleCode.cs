namespace DoomSNESed {
 // Development only. R7=old key, R8=new key (ignored for release).
 // Returns R0=changed record or zero, preserving R7..R13 and banks.
 // Retagging keeps the shooter; release clears all eight bytes. Neither
 // operation writes until a full scan rules out ambiguity/key collisions.
 public static class EnemyBlastOwnerLifecycleCode {
  public const int Size=384;
  public static byte[] Build(int address,bool release) {
   return Build(address,release,false);
  }
  public static byte[] BuildWithSpecies(int address,bool release) {
   return Build(address,release,true);
  }
  private static byte[] Build(int address,bool release,bool species) {
   Bin.Require(address>=0&&address+Size<=65536,"Enemy blast lifecycle helper exceeds its bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(6,0);
   foreach(int register in release?new[]{7}:new[]{7,8}) {
    c.Word(1,0xf000);c.Emit((byte)(0xb0+register),0x71);c.Word(1,EnemyBlastOwnerLookupCode.KeyPrefix);c.Emit(0x3f,0x61);c.If(8,"fail");
   }
   c.Word(2,PickupMagnetPoolCode.FixedStart);c.Word(3,180);
   c.Mark("scan");c.Emit(0x42,0x20,0xb0);c.If(8,"next");
   c.Emit(0xa1,4,0xb2,0x14,0x51);
   if(species)EnemyBlastOwnerIdentityCode.Require(c,4,"next");
   else {c.Emit(0x44);c.Word(1,EnemyBlastOwnerLookupCode.Marker);c.Emit(0x3f,0x61);c.If(8,"next");}
   c.Emit(0xe4,0xe4,0x44,0x3f,0x67);c.If(8,"other");
   c.Emit(0x20,0xb6);c.If(8,"fail");c.Emit(0x26,0xb2);c.Jump("next");
   c.Mark("other");if(!release){c.Emit(0x44,0x3f,0x68);c.If(9,"fail");}
   c.Mark("next");c.Emit(0xa1,8,0x22,0x51,0xe3);c.If(8,"scan");
   c.Emit(0x20,0xb6);c.If(9,"return");
   c.Emit(0x22,0xb6);
   if(release){c.Word(0,0);c.Emit(0x32,0xd2,0xd2,0x32,0xd2,0xd2,0x32,0xd2,0xd2,0x32);}
   else c.Emit(0xd2,0xd2,0xb8,0x32);
   c.Jump("return");c.Mark("fail");c.Word(6,0);
   c.Mark("return");c.Emit(0x20,0xb6,0x9b,1);c.Finish();
   Bin.Require(c.Bytes.Count<=Size,"Enemy blast lifecycle helper exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
