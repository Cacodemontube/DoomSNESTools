using System;using System.Linq;
namespace DoomSNESed {
 // Exact native ownership for the selector, shared by allocation and import.
 // Private prototype installers additionally require explicitly freed bytes.
 public static class EnemyProjectileQueueProgramCode {
  public const int Size=EnemyProjectileQueueCode.Size,Hook=EnemyProjectileQueueCode.Hook;
  internal static void Context(byte[] b){
   Bin.Require(b!=null&&b.Length>=0x200000&&!RomLayout.SourceBuilt(b),"Unsupported enemy projectile source ROM.");PickupMagnetPoolCode.ValidateLayout(b);
   Bin.Require(Bin.Matches(b,0x1a0a,new byte[]{0xf0,0x26,0xdb,0xf1,3,0x9b})&&Bin.Matches(b,0x1a41,new byte[]{0xf6,0x80,0x26,0x46,0x2d,0xb0,9,0xf0,0xd6,0xd6,0x1a,0x46,0xd6,0xd6,0x1b,0x46,0xd6,0xd6})&&Bin.Matches(b,0x1b03,new byte[]{0x2a,0x13,0xa0,0x22,0x5a,0x15,0x40,0xa0,0x14,0x5a,0x94,0xff,0xa5,0xb9,0x40,0x14,0x50}),"Native enemy projectile queue/birth context differs from mapped source.");
  }
  public static void VerifyBaseline(byte[] b){Context(b);Bin.Require(Bin.Matches(b,Hook,EnemyProjectileQueueCode.Native),"Enemy projectile queue hook is already modified.");}
  public static int[,] VerifyInstalled(byte[] b,int p){Context(b);var choices=EnemyProjectileQueueCode.Read(b,p);Bin.Require(Bin.Matches(b,Hook,EnemyProjectileQueueCode.Bridge(p)),"Enemy projectile queue hook does not own this payload.");return choices;}
  public static byte[] Rebase(byte[] data,int oldAddress,int newAddress){
   EnemyProjectileQueueCode.Bridge(oldAddress);EnemyProjectileQueueCode.Bridge(newAddress);Bin.Require(data!=null&&data.Length==Size,"Invalid enemy projectile selector size.");
   var choices=new int[9,4];for(int e=0;e<9;e++)for(int c=0;c<4;c++)choices[e,c]=Bin.U16(data,EnemyProjectileQueueCode.Table+(e*4+c)*2);
   Bin.Require(data.SequenceEqual(EnemyProjectileQueueCode.Build(oldAddress,choices)),"Invalid enemy projectile selector to relocate.");return EnemyProjectileQueueCode.Build(newAddress,choices);
  }
  static void Write(byte[] b,int p,int[,] choices){Buffer.BlockCopy(EnemyProjectileQueueCode.Build(p,choices),0,b,p,Size);byte[] bridge=EnemyProjectileQueueCode.Bridge(p);Buffer.BlockCopy(bridge,0,b,Hook,bridge.Length);}
  public static void InstallPrototype(byte[] b,int p,int[,] choices){VerifyBaseline(b);byte[] payload=EnemyProjectileQueueCode.Build(p,choices);Bin.Require(b.Length>=p+Size&&Enumerable.Range(p,Size).All(i=>b[i]==255),"Private enemy selector destination must be explicitly freed ROM space.");var staged=(byte[])b.Clone();Buffer.BlockCopy(payload,0,staged,p,Size);byte[] bridge=EnemyProjectileQueueCode.Bridge(p);Buffer.BlockCopy(bridge,0,staged,Hook,bridge.Length);VerifyInstalled(staged,p);Buffer.BlockCopy(staged,0,b,0,b.Length);}
  public static void RelocatePrototype(byte[] b,int oldAddress,int newAddress){
   var choices=VerifyInstalled(b,oldAddress);EnemyProjectileQueueCode.Bridge(newAddress);Bin.Require(b.Length>=newAddress+Size&&Enumerable.Range(newAddress,Size).All(i=>i>=oldAddress&&i<oldAddress+Size||b[i]==255),"Enemy selector relocation would overwrite occupied ROM space.");
   var staged=(byte[])b.Clone();for(int i=0;i<Size;i++)staged[oldAddress+i]=255;Write(staged,newAddress,choices);VerifyInstalled(staged,newAddress);Buffer.BlockCopy(staged,0,b,0,b.Length);
  }
 }
}
