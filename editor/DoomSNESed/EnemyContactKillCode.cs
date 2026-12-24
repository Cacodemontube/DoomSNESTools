using System;
namespace DoomSNESed {
 // Native instant-contact death: subtract exactly the player's current health
 // through the original health/face/dead-state routine, after native immunity
 // and alive-player guards. Armor and difficulty do not weaken instant death.
 // Native player processing subsequently drops the gun and plays pldeth.
 // Movement-end registers are scratch. The caller resumes at continuation.
 internal static class EnemyContactKillCode {
  internal const int Size=128,SubHealth=0x682e,Relay=0x137f;
  internal static void ValidateLayout(byte[] rom){Bin.Require(Bin.Matches(rom,SubHealth,new byte[]{0xa0,0x20,0x3d,0xa1,0xc6,0x51,0x40,0x64,0x0a,2,1,0x60,0x90}),"Native contact health/death routine differs.");}
  internal static byte[] RelayBytes(int continuation){Bin.Require(continuation>=0x1e0010&&continuation<0x1f0000,"Contact death continuation must fit native bank5e.");return new byte[]{0xf0,(byte)continuation,(byte)(continuation>>8),0xa8,0x5e,0x3d,0x98,1};}
  internal static byte[] Build(int p,int continuation){return BuildCore(p,continuation,false);}
  internal static byte[] BuildCompact(int p,int continuation){return BuildCore(p,continuation,true);}
  static byte[] BuildCore(int p,int continuation,bool compact){RelayBytes(continuation);Bin.Require(p>=0&&p+(compact?1:Size)<=65536,"Contact death helper exceeds native bank.");var c=new AutomapSectorPolygonCode.Code(p,p);
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"MPPlayerObject"));c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0x3f,0x61);c.If(8,"done");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"PlayerDead"));c.Word(1,0);c.Emit(0x3f,0x61);c.If(8,"done");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"InvulnerableCount"));c.Emit(0xe0);c.If(10,"done");
   c.Word(0,32);c.Emit(EngineRamLayout.Retail.WordInstruction(false,1,"MPPlayerObject"));c.Emit(0x51,0x14,0x40);c.Word(1,0);c.Emit(0xb4,0x3f,0x61);c.If(9,"done");c.Word(11,0x8000+Relay);c.Word(0,0x8000+SubHealth);c.Emit(0xa8,0,0x3d,0x98,1);
   c.Mark("done");c.Word(15,continuation);c.Emit(1);Func<int,int> map;var b=c.FinishCompacted(out map);int used=b.Length;Bin.Require(p+used<=65536&&used<=Size,"Contact death helper exceeds reservation ("+used+").");if(!compact){Array.Resize(ref b,Size);for(int i=used;i<Size;i++)b[i]=1;}return b;
  }
 }
}
