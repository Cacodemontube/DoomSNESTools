using System;
namespace DoomSNESed {
 // The existing enemy-birth queue can instantiate the native barrel burst at
 // its parent's position. Its own animation queues the original radius damage.
 // No player weapon callback or near jump is substituted into actor scripts.
 public static class ActorBarrelBlast {
  public const int Definition=0xdbc8;
  public static void Verify(byte[] source){
   Bin.Require(!RomLayout.SourceBuilt(source)&&Bin.Matches(source,0x1f0000+Definition,new byte[]{0,0,0,0,0x26,0xe0,0x28,0xe0,0,0,0,0,0})&&Bin.Matches(source,0x1f0000+Definition+15,new byte[]{0x2e,0xd8,0,0,0,0,0,0,0,0,0xc0,0x45})&&Bin.Matches(source,0x1fe026,new byte[]{0xc0,0x8e,8,0xb9,8,0xba,8,0xbb,0x81,0xca,0x90,1,0xbb}),"Native barrel explosion definition or radius-damage animation differs from the supported layout.");
   NativeBlastSettings.ValidateDamage(Bin.U16(source,0x1f0000+Definition+13));
  }
 }
}
