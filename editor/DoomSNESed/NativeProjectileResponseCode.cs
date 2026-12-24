namespace DoomSNESed {
 // Inline bounded reader for a custom projectile's self-owned response trailer.
 // Scratch R0..R3/R14/flags; restores native RAM-read ROMB40; preserves damageR4 and R5..R13.
 // On success R1=strength,R2=stun ticks. No SRAM writes or baked catalog address.
 internal static class NativeProjectileResponseCode {
  static void Word(AutomapSectorPolygonCode.Code c,int register){c.Emit(0xef,0xde,(byte)(0x10+register),0x3d,0xef,0xde);}
  internal static void Emit(AutomapSectorPolygonCode.Code c,string success,string fail){
   string failed="customResponseFailed"+c.Bytes.Count; c.Emit(0xa0,30,0xbc,0x50,0x13,0x40,0xa0,0x5f,0x3f,0xdf);c.Word(1,2);c.Emit(0xb3,0x1e,0x51);Word(c,0);c.Word(1,1);c.Emit(0x3f,0x61);c.If(12,failed);c.Word(1,0xfff3);c.Emit(0x3f,0x61);c.If(13,failed);c.Emit(0x2e,0xb0,1);
   for(int i=0;i<8;i+=2){Word(c,0);c.Word(1,NativeProjectileProgram.ResponseTag[i]|NativeProjectileProgram.ResponseTag[i+1]<<8);c.Emit(0x3f,0x61);c.If(8,failed);}
   Word(c,1);Word(c,2);Word(c,0);c.Word(3,1);c.Emit(0x3f,0x63);c.If(8,failed);c.Word(3,128);c.Emit(0xb1,0x3f,0x63);c.If(13,failed);c.Word(3,18001);c.Emit(0xb2,0x3f,0x63);c.If(13,failed);c.Word(3,0x40);c.Emit(0xb3,0x3f,0xdf);c.Jump(success);c.Mark(failed);c.Word(3,0x40);c.Emit(0xb3,0x3f,0xdf);c.Jump(fail);
  }
 }
}
