using System;
using System.Linq;
namespace DoomSNESed {
 // Private pre-initialization prototype. R10=parent,R12=new movable,R13=MData.
 // Capture only BFG births. If ownership cannot be reserved, choose Plasma
 // before native initialization so all states/type/data agree with fallback.
 public static class EnemyBlastBirthProgramCode {
  public const int Hook=0x1a8b,Claim=256,Size=Claim+EnemyBlastOwnerClaimCode.Size;
  public static readonly byte[] Native={0xa0,0x5f,0x3f,0xdf,0xbd,0x1e,0x3e,0x54,0xa4,0x1e};
  static void Range(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Enemy blast birth prototype must fit bank5e.");}
  public static byte[] Bridge(int p){Range(p);return new byte[]{0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1,1,1};}
  public static byte[] Build(int p) {
   return Build(p,false);
  }
  public static byte[] BuildWithSpecies(int p) {return Build(p,true);}
  public static byte[] BuildWithActorTypes(int p){return Build(p,true,true);}
  private static byte[] Build(int p,bool species,bool actorTypes=false) {
   Range(p);var c=new AutomapSectorPolygonCode.Code(p&65535);
   c.Word(1,0xdb92);c.Emit(0xbd,0x3f,0x61);c.If(8,"native");
   c.Emit(0x29,0xbb); // R9 preserves the native birth callback across claim.
   c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x3f,0x61);c.If(12,"fallback");
   c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"fallback");
   c.Word(1,PickupMagnetPoolCode.MovableStart);c.Emit(0xbc,0x12,0x61);c.Word(7,0xa000);c.Word(1,38);
   c.Mark("divide");c.Emit(0x20,0xb2);c.If(9,"claim");c.Emit(0x22,0x61);c.If(12,"fallback");c.Emit(0xd7);c.Jump("divide");
   c.Mark("claim");c.Emit(0x28,0xba);c.Call("claimCode","claimed");c.Emit(0x20,0xb0);c.If(9,"fallback");c.Jump("restore");
   c.Mark("fallback");c.Word(13,0xdbad);
   c.Mark("restore");c.Emit(0x2b,0xb9);
   c.Mark("native");c.Emit(Native);c.Word(2,0x9a95);c.Word(8,0);c.Emit(0xb2,0x3d,0x98,1);
   Bin.Require(c.Bytes.Count<=Claim,"Enemy blast birth dispatch exceeds claim offset.");while(c.Bytes.Count<Claim)c.Emit(1);
   c.Mark("claimCode");c.Emit(actorTypes?EnemyBlastOwnerClaimCode.BuildWithActorTypes((p&65535)+Claim):species?EnemyBlastOwnerClaimCode.BuildWithSpecies((p&65535)+Claim):EnemyBlastOwnerClaimCode.Build((p&65535)+Claim));c.Finish();return c.Bytes.ToArray();
  }
  public static void InstallPrototype(byte[] rom,int p) {
   Range(p);PickupMagnetPoolCode.ValidateLayout(rom);
   Bin.Require(Bin.Matches(rom,Hook,Native)&&Bin.Matches(rom,0x1a83,new byte[]{0xbc,0x31,0xdc,0x3d,0xa0,0xba,0xd0,0x90}),"Unmapped native projectile pre-initialization hook.");
   var code=Build(p);Bin.Require(rom.Length>=p+Size&&Enumerable.Range(p,Size).All(i=>rom[i]==255),"Birth prototype destination must be explicitly freed ROM space.");
   Buffer.BlockCopy(code,0,rom,p,code.Length);var bridge=Bridge(p);Buffer.BlockCopy(bridge,0,rom,Hook,bridge.Length);
  }
 }
}
