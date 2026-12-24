using System;
using System.Linq;
namespace DoomSNESed {
 // Private prototype only: hook the BFG-only branch after the native damage
 // type test. Rocket/barrel radius checks and all LOS/damage rolls stay native.
 // R9/R12 are dead BSP traversal scratch here and retain R8/R7 across dispatch.
 public static class EnemyBlastRadiusProgramCode {
  public const int Hook=0x1d84,Classifier=256,Size=Classifier+EnemyBlastTargetCode.Size,PolicySize=Classifier+EnemyBlastTargetCode.PolicySize;
  public static readonly byte[] Native={0x3e,0x55,0x3d,0x40,0xe0,0x0b,0x55,1,5,0x18};
  static void Range(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Enemy blast radius prototype must fit bank5e.");}
  public static byte[] Bridge(int p){Range(p);return new byte[]{0x29,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};}
  public static byte[] Build(int p) {
   return Build(p,false);
  }
  public static byte[] BuildWithSpecies(int p){return Build(p,true);}
  public static byte[] BuildWithActorPolicy(int p,ActorBehaviorState state){return BuildCore(p,ActorBlastTargetCode.Build((p&65535)+Classifier,state));}
  public static byte[] BuildWithPolicy(int p,int docile,int friends,int[] targets){
   Bin.Require(p>=0x1e0010&&p+PolicySize<=0x1f0000,"Enemy blast policy radius program must fit bank5e.");
   return BuildCore(p,EnemyBlastTargetCode.BuildWithPolicy((p&65535)+Classifier,docile,friends,targets));
  }
  private static byte[] Build(int p,bool species) {
   return BuildCore(p,species?EnemyBlastTargetCode.BuildWithSpecies((p&65535)+Classifier):EnemyBlastTargetCode.Build((p&65535)+Classifier));
  }
  private static byte[] BuildCore(int p,byte[] classifier) {
   Bin.Require(p>=0x1e0010&&p+Classifier+classifier.Length<=0x1f0000,"Enemy blast radius classifier exceeds bank5e.");var c=new AutomapSectorPolygonCode.Code(p&65535);
   c.Emit(0x28,0xb9,0x2c,0xb7);
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"ENRadiusPtr"));
   c.Word(14,PlayerBoostSplashQueueCode.Queue+6);c.Emit(0x12,0x6e);c.If(12,"native");
   c.Word(14,EnemyBlastTargetCode.PendingCount*6);c.Emit(0xb2,0x3f,0x6e);c.If(13,"native");
   c.Word(7,EnemyBlastTargetCode.PendingKey);c.Word(14,6);
   c.Mark("divide");c.Emit(0x20,0xb2);c.If(9,"classify");c.Emit(0x22,0x6e);c.If(12,"native");c.Emit(0xd7);c.Jump("divide");
   c.Mark("classify");c.Call("classifier","classified");
   c.Word(14,1);c.Emit(0x3f,0x6e);c.If(9,"hit");c.Word(14,2);c.Emit(0x3f,0x6e);c.If(9,"skip");
   c.Mark("native");c.Word(14,5);c.Emit(0xbd,0x10,0x5e,0x3d,0x40,0xe0);c.If(11,"skip");
   c.Mark("hit");c.Emit(0x27,0xbc,0x28,0xb9);c.Word(0,0x9da6);c.Word(12,0);c.Emit(0x3d,0x9c,1);
   c.Mark("skip");c.Emit(0x27,0xbc,0x28,0xb9);c.Word(0,0x9de0);c.Word(12,0);c.Emit(0x3d,0x9c,1);
   Bin.Require(c.Bytes.Count<=Classifier,"Enemy blast radius dispatch exceeds classifier offset.");while(c.Bytes.Count<Classifier)c.Emit(1);
   c.Mark("classifier");c.Emit(classifier);c.Finish();return c.Bytes.ToArray();
  }
  public static void InstallPrototype(byte[] rom,int p) {
   Range(p);PickupMagnetPoolCode.ValidateLayout(rom);
   Bin.Require(Bin.Matches(rom,Hook,Native)&&Bin.Matches(rom,0x1d7d,new byte[]{0xb4,0xc0,0xd0,0x4d,0x0a,0x0c,0xbd})&&Bin.Matches(rom,0x1da6,new byte[]{0xbd,0x3e,0x54,0x3d,0x40})&&Bin.Matches(rom,0x1de0,new byte[]{0x3d,0xaa,0xbc}),"Unmapped native BFG radius branch.");
   var code=Build(p);Bin.Require(rom.Length>=p+Size&&Enumerable.Range(p,Size).All(i=>rom[i]==255),"Prototype destination must be explicitly freed ROM space.");
   Buffer.BlockCopy(code,0,rom,p,code.Length);var bridge=Bridge(p);Buffer.BlockCopy(bridge,0,rom,Hook,bridge.Length);
  }
 }
}
