namespace DoomSNESed {
 // Uninstalled joint Rocket/BFG radius policy. Known permitted Rocket targets
 // still pass the original radius test; unowned player/barrel blasts retain
 // native rules. Known enemy BFGs can hit selected enemies or the player when
 // hostile. Native LOS acquisition has already run at this boundary.
 internal static class ActorProjectileRadiusCode {
  internal const int Hook=0x1d7d,Classifier=256;
  internal static readonly byte[] Native={0xb4,0xc0,0xd0,0x4d,0x0a,0x0c,0xbd,0x3e,0x55,0x3d};
  internal static byte[] Bridge(int address){Bin.Require(address>=0x1e0010&&address<=0x1f0000-Classifier,"Projectile radius helper must fit bank5E.");return new byte[]{0x29,0xb8,0xf0,(byte)address,(byte)(address>>8),0xa8,0x5e,0x3d,0x98,1};}
  static void Return(AutomapSectorPolygonCode.Code c,int pc,byte delay=1){c.Emit(0x27,0xbc,0x28,0xb9);c.Word(0,pc);c.Word(12,0);c.Emit(0x3d,0x9c,delay);}
  internal static byte[] Build(int address,ActorBehaviorState state){
   Bridge(address);var c=new AutomapSectorPolygonCode.Code(address&65535);c.Emit(0x28,0xb9,0x2c,0xb7);c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"ENRadiusPtr"));
   c.Word(14,PlayerBoostSplashQueueCode.Queue+6);c.Emit(0x12,0x6e);c.If(12,"native");c.Word(14,EnemyBlastTargetCode.PendingCount*6);c.Emit(0xb2,0x3f,0x6e);c.If(13,"native");c.Word(7,EnemyBlastTargetCode.PendingKey);c.Word(14,6);
   c.Mark("queue");c.Emit(0x22,0xb2);c.If(9,"classify");c.Emit(0x22,0x6e);c.If(12,"native");c.Emit(0xd7);c.Jump("queue");
   c.Mark("classify");c.Call("classifier","classified");c.Word(14,2);c.Emit(0x3f,0x6e);c.If(9,"skip");c.Word(14,1);c.Emit(0x3f,0x6e);c.If(9,"allowed");
   c.Mark("native");c.Word(6,0);c.Jump("type");c.Mark("allowed");c.Word(6,1);
   c.Mark("type");c.Emit(0xb4,0xc0,0xd0,0x4d);c.If(10,"rocket");c.Emit(0x26,0xb6);c.If(8,"hit");c.Word(14,5);c.Emit(0xbd,0x10,0x5e,0x3d,0x40,0xe0);c.If(11,"skip");
   c.Mark("hit");Return(c,0x9da6);c.Mark("skip");Return(c,0x9de0);
   // The retail branch enters HIB at9D8F with FROM R13 in its delay slot.
   // Preserve that exact prefix/continuation, including its radius arithmetic.
   c.Mark("rocket");Return(c,0x9d8f,0xbd);
   Bin.Require(c.Bytes.Count<=Classifier,"Projectile radius router overlaps classifier.");while(c.Bytes.Count<Classifier)c.Emit(1);c.Mark("classifier");c.Emit(ActorBlastTargetCode.Build((address&65535)+Classifier,state));c.Finish();Bin.Require(address+c.Bytes.Count<=0x1f0000,"Projectile radius policy exceeds bank5E.");return c.Bytes.ToArray();
  }
 }
}
