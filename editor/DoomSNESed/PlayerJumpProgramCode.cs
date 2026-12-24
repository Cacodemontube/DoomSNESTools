using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Exact ownership and relocation for the shared jump/gravity helper.
 public static class PlayerJumpProgramCode {
  public const int Size=PlayerJumpGravityCode.Size;
  public static readonly byte[] Native={0xa6,16,0xb3,0x3d,0x9f,0x9e,0x4d,0x24,0xc0,0x16,0xc4};
  static void Range(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Jump program must fit wholly in GSU bank5F.");}
  public static byte[] Build(int p){return Build(p,16);}
  public static byte[] Build(int p,int gravity){Range(p);return PlayerJumpGravityFormat.Build(p,gravity);}
  public static byte[] Build(int p,int gravity,bool enabled){Range(p);return PlayerJumpGravityFormat.Build(p,gravity,enabled);}
  public static int Gravity(byte[] b,int p){return PlayerJumpGravityFormat.Read(b,p);}
  public static bool Enabled(byte[] b,int p){return PlayerJumpGravityFormat.Enabled(b,p);}
  public static SortedDictionary<int,byte[]> Hooks(int p){Range(p);return new SortedDictionary<int,byte[]>{{PlayerGravityCode.Hook,PlayerGravityCode.Bridge(p)}};}
  static void Context(byte[] b){Bin.Require(b!=null&&b.Length>=0x200000&&!RomLayout.SourceBuilt(b),"Unsupported jump source ROM.");PickupMagnetPoolCode.ValidateLayout(b);Bin.Require(Bin.Matches(b,0x12b8,new byte[]{0xef,0x3e,0x74,8,0x15})&&Bin.Matches(b,0x12c8,new byte[]{0xb1,0x66,0x3f,0x62,6,2,0x20,0xb2,0x90,0x9b,1}),"Native jump gravity context differs from mapped source.");}
  public static void VerifyBaseline(byte[] b){Context(b);if(Bin.Matches(b,PlayerGravityCode.Hook,Native))return;try{PlayerGravity.ReadStandalone(b);return;}catch(System.IO.InvalidDataException){}int p=0x1f0000+Bin.U16(b,PlayerGravityCode.Hook+3);Range(p);int h=p-16;Bin.Require(Bin.Matches(b,h,System.Text.Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(b,h+8)==EngineStorage.JumpKind&&Bin.U16(b,h+10)==Size&&Bin.U16(b,h+12)==31&&Bin.U16(b,h+14)==1,"Unsupported shared gravity ownership.");VerifyInstalled(b,p);Bin.Require(!Enabled(b,p),"The gravity hook already runs jumping.");}
  public static void VerifyPayload(byte[] b,int p){Gravity(b,p);}
  public static void VerifyInstalled(byte[] b,int p){Context(b);VerifyPayload(b,p);Bin.Require(Hooks(p).All(h=>Bin.Matches(b,h.Key,h.Value)),"Jump hook does not own this payload.");}
  public static byte[] Rebase(byte[] data,int oldAddress,int newAddress){return PlayerJumpGravityFormat.Rebase(data,oldAddress,newAddress);}
  static void Write(byte[] b,int p){Buffer.BlockCopy(PlayerJumpGravityFormat.Build(p,16,true,ActorModule.Find(b)!=null),0,b,p,Size);foreach(var h in Hooks(p))Buffer.BlockCopy(h.Value,0,b,h.Key,h.Value.Length);}
  public static void InstallPrototype(byte[] b,int p){VerifyBaseline(b);Range(p);var staged=(byte[])b.Clone();Write(staged,p);VerifyInstalled(staged,p);Buffer.BlockCopy(staged,0,b,0,b.Length);}
  public static void RelocatePrototype(byte[] b,int oldAddress,int newAddress){VerifyInstalled(b,oldAddress);Range(newAddress);byte[] payload=PlayerJumpGravityFormat.Rebase(Bin.Slice(b,oldAddress,Size),oldAddress,newAddress);var staged=(byte[])b.Clone();for(int i=0;i<Size;i++)staged[oldAddress+i]=255;Buffer.BlockCopy(payload,0,staged,newAddress,Size);foreach(var h in Hooks(newAddress))Buffer.BlockCopy(h.Value,0,staged,h.Key,h.Value.Length);VerifyInstalled(staged,newAddress);Buffer.BlockCopy(staged,0,b,0,b.Length);}
 }
}
