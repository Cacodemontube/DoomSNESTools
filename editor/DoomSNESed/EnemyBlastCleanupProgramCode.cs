using System;
using System.Linq;
namespace DoomSNESed {
 // Private end-of-radius stage hook, including the empty-queue path.
 public static class EnemyBlastCleanupProgramCode {
  public const int Hook=0x1d4e,Size=EnemyBlastOwnerCleanupCode.Size;
  public static readonly byte[] Native={0xf0,0xfe,0x97,0xa8,0,0x3d,0x98,1};
  static void Range(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Enemy blast cleanup prototype must fit bank5e.");}
  public static byte[] Bridge(int p){Range(p);return new byte[]{0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};}
  public static byte[] Build(int p){Range(p);return EnemyBlastOwnerCleanupCode.Build(p&65535,true);}
  public static byte[] BuildWithSpecies(int p){Range(p);return EnemyBlastOwnerCleanupCode.BuildWithSpecies(p&65535,true);}
  public static byte[] BuildWithActorTypes(int p){Range(p);return EnemyBlastOwnerCleanupCode.BuildWithActorTypes(p&65535,true);}
  public static void InstallPrototype(byte[] rom,int p){
   Range(p);PickupMagnetPoolCode.ValidateLayout(rom);Bin.Require(Bin.Matches(rom,Hook,Native),"Unmapped end-of-radius handoff.");
   var code=Build(p);Bin.Require(rom.Length>=p+Size&&Enumerable.Range(p,Size).All(i=>rom[i]==255),"Cleanup prototype destination must be explicitly freed ROM space.");
   Buffer.BlockCopy(code,0,rom,p,code.Length);var bridge=Bridge(p);Buffer.BlockCopy(bridge,0,rom,Hook,bridge.Length);
  }
 }
}
