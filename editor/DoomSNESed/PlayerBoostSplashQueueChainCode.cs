namespace DoomSNESed {
 // Private composition adapter. Keep the existing producer byte layout and
 // branch offsets, but route every native exit through completed-queue enemy
 // ownership handling. The original Build/ownership format stays unchanged.
 public static class PlayerBoostSplashQueueChainCode {
  public static byte[] Build(int p,int continuation) {
   EnemyBlastExplosionProgramCode.Bridge(continuation);
   byte[] code=PlayerBoostSplashQueueCode.Build(p);
   byte[] exit={0x24,0xb8,0xf0,0xa6,0x8d,0xa8,0,0x3d,0x98,1};int count=0;
   for(int i=0;i<=code.Length-exit.Length;i++)if(Bin.Matches(code,i,exit)) {
    code[i+3]=(byte)continuation;code[i+4]=(byte)(continuation>>8);code[i+6]=0x5e;count++;i+=exit.Length-1;
   }
   Bin.Require(count>0,"Boost producer has no recognized continuation exits.");return code;
  }
 }
}
