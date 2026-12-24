namespace DoomSNESed {
 // Per-actor phase bank. Up to five lazily allocated, inactive native records
 // hold 24 phase bytes each, excluding record links, flags and identity.
 // Input R12 actor pointer, R7 create (0/1). Output R8 phase-byte address or0.
 // R0..R6/R8 scratch; R7/R9..R14, banks and active actor data preserved.
 // Native map reset invalidates records through pool links. Mapped enemy
 // types are created by the level loader; later native births are projectiles.
 // Supporting a future mid-map enemy-spawn action would also require phase
 // retirement/reset when it reuses an existing actor slot.
 public static class SteppedMovementStateCode {
  public const int Allocator=256,Size=Allocator+512;
  static void Slot(AutomapSectorPolygonCode.Code c,string prefix){
   c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x3f,0x61);c.If(12,"absent");
   c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"absent");
   c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0xbc,0x10,0x61,0x22,0xb0);c.Word(6,1725);c.Emit(0x9f,0x23,0xb0);c.Word(6,38);c.Emit(0x3d,0x86,0x3f,0x62);c.If(8,"absent");
   c.Emit(0x20,0xb3,0xe0);c.Word(5,0);c.Word(1,24);c.Mark(prefix+"bucket");c.Emit(0xb0,0x3f,0x61);c.If(12,prefix+"slot");c.Emit(0x20,0x61,0xd5);c.Jump(prefix+"bucket");c.Mark(prefix+"slot");
  }
  public static byte[] BuildCompact(int address,int continuation=-1){Bin.Require(continuation>=-1&&continuation<=65535,"Stepped movement continuation exceeds code bank.");
   Bin.Require(address>=0&&address+Size<=65536,"Stepped phase bank exceeds code bank.");var c=new AutomapSectorPolygonCode.Code(address);Slot(c,"before");c.WordLabel(15,"allocator");c.Emit(1);
   int after=address+c.Bytes.Count;c.Emit(0x28,0xb8);c.If(9,"return");Slot(c,"after");c.Word(1,8);c.Emit(0xb0,0x3f,0x61);c.If(12,"first");c.Word(1,14);c.Jump("offset");c.Mark("first");c.Word(1,6);c.Mark("offset");c.Emit(0x20,0x51,0x28,0x50);c.Jump("return");c.Mark("absent");c.Word(8,0);c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{c.Word(15,continuation);c.Emit(1);}c.Mark("allocator");c.Emit(PlayerBoostStorageCode.BuildCompactWithSignature(new[]{0x5344,0x5054,0x3030,0},0,0,after,5));c.Finish();return c.Bytes.ToArray();
  }

  public static byte[] Build(int address,int continuation=-1){Bin.Require(continuation>=-1&&continuation<=65535,"Stepped movement continuation exceeds code bank.");
   Bin.Require(address>=0&&address+Size<=65536,"Stepped phase bank exceeds code bank.");var c=new AutomapSectorPolygonCode.Code(address);Slot(c,"before");c.Word(15,address+Allocator);c.Emit(1);
   int after=address+c.Bytes.Count;c.Emit(0x28,0xb8);c.If(9,"return");Slot(c,"after");c.Word(1,8);c.Emit(0xb0,0x3f,0x61);c.If(12,"first");c.Word(1,14);c.Jump("offset");c.Mark("first");c.Word(1,6);c.Mark("offset");c.Emit(0x20,0x51,0x28,0x50);c.Jump("return");c.Mark("absent");c.Word(8,0);c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{c.Word(15,continuation);c.Emit(1);}c.Finish();Bin.Require(c.Bytes.Count<=Allocator,"Phase index adapter overlaps allocator.");while(c.Bytes.Count<Allocator)c.Emit(1);c.Emit(PlayerBoostStorageCode.BuildWithSignature(new[]{0x5344,0x5054,0x3030,0},0,0,after,5));return c.Bytes.ToArray();
  }
 }
}
