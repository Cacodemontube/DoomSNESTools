namespace DoomSNESed {
 // Private player-launch counterpart to the enemy allocator retirement hook.
 // Called only for a newly allocated player projectile, before sector linking.
 // Clears recognized previous-lifetime launch records, then follows either the
 // existing player boost tagger or the untouched native sector-link routine.
 // R12 is the new object. No object fields, flags or extra RAM are borrowed.
 internal static class ActorProjectilePlayerBirthCode {
  internal const int Retire=256,Size=Retire+ActorProjectileOwnerRetireCode.Size;
  internal static readonly byte[] Native={0x94,0xff,0x3d,0x8d,1,0xa0,0,0x3f};
  internal static void RestoreHooks(byte[] image,int boost){
   byte[] call=boost==0?Native:PlayerBoostProjectileTagCode.Bridge(boost+PlayerBoostProgramCode.Projectile),resume=boost==0?new byte[8]:PlayerBoostProjectileTagCode.ReturnBridge();
   System.Buffer.BlockCopy(call,0,image,PlayerBoostProjectileTagCode.Hook,call.Length);System.Buffer.BlockCopy(resume,0,image,PlayerBoostProjectileTagCode.ReturnHook,resume.Length);
  }
  internal static byte[] Build(int address,int boostTag=0){
   Bin.Require(address>=0x1e0010&&address<=0x1f0000-Size,"Player projectile retirement exceeds bank5E.");
   Bin.Require(boostTag==0||boostTag>=0x1e0010&&boostTag<=0x1f0000-PlayerBoostProjectileTagCode.Size,"Player boost tag link exceeds bank5E.");
   Bin.Require(boostTag==0||address+Size<=boostTag||address>=boostTag+PlayerBoostProjectileTagCode.Size,"Player projectile retirement overlaps boost tagger.");
   var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x3f,0x61);c.If(12,"resume");
   c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"resume");
   c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0xbc,0x12,0x61);c.Word(7,0xa000);c.Word(1,38);
   c.Mark("slot");c.Emit(0x22,0xb2);c.If(9,"retire");c.Emit(0x22,0x61);c.If(12,"resume");c.Emit(0xd7);c.Jump("slot");
   c.Mark("retire");c.Call("retireCode","retired");
   c.Mark("resume");
   if(boostTag!=0){c.Word(8,boostTag);c.Emit(0x98,1);}
   else{c.Word(11,0x8c01);c.Word(0,0x8d3d);c.Word(8,0);c.Emit(0x3d,0x98,1);}
   Bin.Require(c.Bytes.Count<=Retire,"Player projectile router exceeds allocation.");while(c.Bytes.Count<Retire)c.Emit(1);
   c.Mark("retireCode");c.Emit(ActorProjectileOwnerRetireCode.Build((address&65535)+Retire));c.Finish();
   Bin.Require(c.Bytes.Count==Size,"Player projectile retirement size differs.");return c.Bytes.ToArray();
  }
 }
}
