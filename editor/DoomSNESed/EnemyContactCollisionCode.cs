using System;
namespace DoomSNESed {
 // Capture the engine's accepted blocking-object result. Native movement can
 // reject the whole next step, so current centers alone can remain separated.
 // No widened proximity radius is used. Height and barrier checks still run.
 internal static class EnemyContactCollisionCode {
  internal const int Proof=0x14a,InitHook=0x2282,InitNear=0x2ad6,PlayerHook=0x25bd,EnemyHook=0x2858,InitSize=64,PlayerSize=64,EnemySize=32;
  internal static readonly byte[] InitNative={0xa0,0xff,0x38,0x3d,0xaf,0xa8,1},PlayerNative={0x90,0x3e,0xa3,0xa0,0x3e,0xa5,0xa1,0x05},EnemyNative={0x3d,0xac,0x8e,0x60,0x3e,0xa0,0x9f,0x3d,0xaf,0x8d,1};
  static byte[] Finish(AutomapSectorPolygonCode.Code c,int maximum,bool compact){Func<int,int> map;var b=c.FinishCompacted(out map);int n=b.Length;Bin.Require(n<=maximum,"Contact collision capture exceeds reservation.");if(!compact){Array.Resize(ref b,maximum);for(int i=n;i<maximum;i++)b[i]=1;}return b;}
  static void Capture(AutomapSectorPolygonCode.Code c,bool active){if(active)c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"MVMLPtr"));if(active){c.Emit(0x40);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"MVIMLPtr"));}}
  internal static byte[] Init(int p,bool active,bool compact=true){var c=new AutomapSectorPolygonCode.Code(p,p);if(active){c.Word(0,65535);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"MVIMLPtr"));}c.Emit(0x28,0xb2,0xa0,0xff,0x38);c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"MVCode"));c.Emit(0xa8,0,0x3d,0x98,1);return Finish(c,InitSize,compact);}
  internal static byte[] Player(int p,bool active,bool compact=true){var c=new AutomapSectorPolygonCode.Code(p,p);Capture(c,active);c.Word(0,0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"MVIPercent"));c.Emit(EngineRamLayout.Retail.WordInstruction(true,3,"MVIPUX"));c.Emit(EngineRamLayout.Retail.WordInstruction(true,5,"MVIPUY"));c.Word(0,0x8000+0x25df);c.Emit(0xab,0,0x3d,0x9b,1);return Finish(c,PlayerSize,compact);}
  internal static byte[] Enemy(int p,int router,bool active,bool compact=true){var c=new AutomapSectorPolygonCode.Code(p,p);Capture(c,active);c.Word(0,0);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"MVIPercent"));c.Word(15,router);c.Emit(1);return Finish(c,EnemySize,compact);}
  internal static byte[] Far(int p){Bin.Require(p>=0x1e0010&&p<0x1f0000,"Contact capture must fit native bank5e.");return new byte[]{0xf0,(byte)p,(byte)(p>>8),0xab,0x5e,0x3d,0x9b,1};}
 }
}
