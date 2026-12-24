namespace DoomSNESed {
 // Development next-format identity: invalid type ff, inactive fixed flags,
 // with original enemy type6..14 cached in the low nibble. Native all-object
 // traversal still uses eight-byte fixed stride and skips these records.
 public static class EnemyBlastOwnerIdentityCode {
  internal static void RequireActorType(AutomapSectorPolygonCode.Code c,int pointer,string next){c.Emit((byte)(0x40+pointer));c.Word(1,ActorBlastIdentity.Mask);c.Emit(0x20,0x71);c.Word(1,ActorBlastIdentity.Marker);c.Emit(0x3f,0x61);c.If(8,next);ActorBlastIdentity.Decode(c,pointer,0,1);c.Word(1,6);c.Emit(0x3f,0x61);c.If(12,next);c.Word(1,15);c.Emit(0x3f,0x61);string valid="identityActor"+c.Bytes.Count;c.If(12,valid);c.Word(1,70);c.Emit(0x3f,0x61);c.If(12,next);c.Mark(valid);}
  internal static void Require(AutomapSectorPolygonCode.Code c,int pointer,string next){
   c.Emit((byte)(0x40+pointer));c.Word(1,0xfff0);c.Emit(0x20,0x71);c.Word(1,EnemyBlastOwnerLookupCode.Marker);c.Emit(0x3f,0x61);c.If(8,next);
   c.Emit((byte)(0x40+pointer));c.Word(1,15);c.Emit(0x20,0x71);c.Word(1,6);c.Emit(0x3f,0x61);c.If(12,next);c.Word(1,15);c.Emit(0x3f,0x61);c.If(13,next);
  }
 }
}

