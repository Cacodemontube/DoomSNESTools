using System;
using System.Linq;
namespace DoomSNESed {
 // Private prototype sharing the native producer boundary with boost tagging.
 // Only R0..R4 are scratch. R5..R14, native damage/X/Y and removal stay live.
 // A known custom blast with ambiguous ownership is neutralized, never routed
 // through a conflicting shooter's pending key. Unowned player BFG is native.
 public static class EnemyBlastExplosionProgramCode {
  public const int Size=1024;
  static void Owned(AutomapSectorPolygonCode.Code c,string next,bool species,bool actorTypes=false) {
   c.Emit(0x41,0x20,0xb0);c.If(8,next);
   c.Emit(0xa0,4,0xb1,0x50,0x3d,0x40);
   if(actorTypes){string low="lowActor"+c.Bytes.Count,valid="validPackedActor"+c.Bytes.Count;c.Emit(3,3,3,3,3,3);c.If(8,next);c.Emit(0xa0,5,0xb1,0x50,0x3d,0x40,0xd0,0xd0,0xd0,0xd0,0x9e,0x3e,0x64);c.If(13,next);c.Emit(0xd0,0xd0,0xd0,0xd0,0x3e,0x62);c.If(13,valid);c.Emit(0xd0,0xd0);c.If(9,low);c.Emit(0xa0,4,0xb1,0x50,0x3d,0x40,0x3e,0x66);c.If(12,next);c.Jump(valid);c.Mark(low);c.Emit(0xa0,4,0xb1,0x50,0x3d,0x40,0x3e,0x66);c.If(12,next);c.Emit(0x3e,0x69);c.If(13,next);c.Mark(valid);}
   else {
    if(species){c.Emit(0x3e,0x66);c.If(12,next);c.Emit(0x3e,0x69);c.If(13,next);}
    else{c.Emit(0x20,0xb0);c.If(8,next);}
    c.Emit(0xa0,5,0xb1,0x50,0x3d,0x40,0xd0,0x9e);c.If(8,next);
   }
   c.Emit(0xa0,2,0xb1,0x50,0x40);
  }
  static void Advance(AutomapSectorPolygonCode.Code c,string loop) {
   c.Emit(0x21,0x3e,0x58);c.Word(0,PickupMagnetPoolCode.FixedEnd);c.Emit(0x3f,0x61);c.If(8,loop);
  }
  public static byte[] Bridge(int p){Range(p);return PlayerBoostSplashQueueCode.Bridge(p);}
  static void Range(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Enemy blast explosion prototype must fit bank5e.");}
  public static byte[] Build(int p){return Build(p,false);}
  public static byte[] BuildAfterQueue(int p){return Build(p,true);}
  public static byte[] BuildWithSpecies(int p,bool queueCompleted=false){return Build(p,queueCompleted,true);}
  public static byte[] BuildWithActorTypes(int p,bool queueCompleted=false){return Build(p,queueCompleted,true,true);}
  internal static byte[] BuildWithProjectiles(int p,bool queueCompleted=false){return Build(p,queueCompleted,true,true,true);}
  static byte[] Build(int p,bool queueCompleted) {return Build(p,queueCompleted,false);}
  static byte[] Build(int p,bool queueCompleted,bool species,bool actorTypes=false,bool projectiles=false) {
   Range(p);var c=new AutomapSectorPolygonCode.Code(p&65535);
   c.Emit(0x28,0xb4);
   if(!queueCompleted)c.Emit(0xd7,0xd7,0xbc,0x3e,0x58,0x40,0x37,0xd7,0xd7,0xbc,0x3e,0x5c,0x40,0x37,0x22,0x1e,0xd7,0xd7);
   c.Emit(0xa0,30,0xbc,0x50,0x40);if(projectiles){c.Word(1,0xdb77);c.Emit(0x3f,0x61);c.If(9,"ownedDefinition");}c.Word(1,0xdb92);c.Emit(0x3f,0x61);c.If(8,"native");if(projectiles)c.Mark("ownedDefinition");
   c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x3f,0x61);c.If(12,"native");
   c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"native");
   c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0xbc,0x12,0x61);c.Word(3,0xa000);c.Word(1,38);
   c.Mark("slot");c.Emit(0x20,0xb2);c.If(9,"queue");c.Emit(0x22,0x61);c.If(12,"native");c.Emit(0xd3);c.Jump("slot");
   c.Mark("queue");c.Emit(0x22,0xb3);c.Word(1,PlayerBoostSplashQueueCode.Queue+6);c.Emit(0xb7,0x3f,0x61);c.If(12,"native");
   c.Word(1,PlayerBoostSplashQueueCode.Queue+14*6+1);c.Emit(0xb7,0x3f,0x61);c.If(13,"native");
   c.Word(1,PlayerBoostSplashQueueCode.Queue+6);c.Emit(0xb7,0x10,0x61);c.Word(3,EnemyBlastTargetCode.PendingKey);c.Word(1,6);
   c.Mark("queueIndex");c.Emit(0x20,0xb0);c.If(9,"find");c.Emit(0x20,0x61);c.If(12,"native");c.Emit(0xd3);c.Jump("queueIndex");
   c.Mark("find");c.Word(4,0);c.Word(1,PickupMagnetPoolCode.FixedStart);
   c.Mark("sourceScan");Owned(c,"sourceNext",species,actorTypes);c.Emit(0x3f,0x62);c.If(8,"sourceNext");c.Emit(0x20,0xb4);c.If(8,"neutralize");c.Emit(0x24,0xb1);
   c.Mark("sourceNext");Advance(c,"sourceScan");c.Emit(0x20,0xb4);c.If(9,"native");
   c.Word(1,PickupMagnetPoolCode.FixedStart);
   c.Mark("destScan");Owned(c,"destNext",species,actorTypes);c.Emit(0x3f,0x63);c.If(9,"neutralize");
   c.Mark("destNext");Advance(c,"destScan");
   c.Emit(0xa0,2,0xb4,0x11,0x50,0xb3,0x31);c.Jump("native");
   c.Mark("neutralize");c.Word(1,6);c.Emit(0xb7,0x11,0x61);c.Word(0,0);c.Emit(0x31);
   c.Mark("native");c.Emit(0x24,0xb8);c.Word(0,0x8da6);c.Word(8,0);c.Emit(0x3d,0x98,1);c.Finish();
   Bin.Require(c.Bytes.Count<=Size,"Enemy blast explosion helper exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
  public static void InstallPrototype(byte[] rom,int p) {
   Range(p);PlayerBoostSplashQueueCode.ValidateLayout(rom);
   var code=Build(p);Bin.Require(rom.Length>=p+Size&&Enumerable.Range(p,Size).All(i=>rom[i]==255),"Explosion prototype destination must be explicitly freed ROM space.");
   Buffer.BlockCopy(code,0,rom,p,code.Length);var bridge=Bridge(p);Buffer.BlockCopy(bridge,0,rom,PlayerBoostSplashQueueCode.Hook,bridge.Length);
   var ret=PlayerBoostSplashQueueCode.ReturnBridge();Buffer.BlockCopy(ret,0,rom,PlayerBoostSplashQueueCode.ReturnHook,ret.Length);
  }
 }
}

