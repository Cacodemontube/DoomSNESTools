using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Development aggregate. Callers must reserve real ROM space before any
 // production installation; this class does not infer free bytes from fill.
 public static class PlayerCrouchProgramCode {
  public const int Eye=0,Clearance=1024,Ceiling=2048,Crusher=3072,Size=5120;
  public static readonly int[] PointerSites={PlayerCrouchEyeCode.Hook+1,PlayerCrouchClearanceCode.Hook+3,PlayerCrouchCeilingBridge.Hook+3,PlayerCrouchCrusherBridge.Hook+3};
  static void Range(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Crouch program must fit wholly in GSU bank5E.");}
  public static byte[] Build(int p){return Build(p,ActorObjectTables.NativeObjects);}
  public static byte[] Build(int p,int objects){Range(p);var data=new byte[Size];byte[][] parts={PlayerCrouchEyeCode.Build(p+Eye),PlayerCrouchClearanceCode.Build(p+Clearance),PlayerCrouchCeilingHeightCode.BuildFarHook(p+Ceiling,objects),PlayerCrouchCrusherCode.BuildFarHook(p+Crusher)};int[] offsets={Eye,Clearance,Ceiling,Crusher};for(int i=0;i<parts.Length;i++)Buffer.BlockCopy(parts[i],0,data,offsets[i],parts[i].Length);return data;}
  public static SortedDictionary<int,byte[]> Hooks(int p){Range(p);return new SortedDictionary<int,byte[]>{{PlayerCrouchEyeCode.Hook,PlayerCrouchEyeCode.Bridge(p+Eye)},{PlayerCrouchEyeCode.Eye,new byte[]{0x21,0xb7}},{PlayerCrouchClearanceCode.Hook,PlayerCrouchClearanceCode.Bridge(p+Clearance)},{PlayerCrouchCeilingBridge.Hook,PlayerCrouchCeilingBridge.Build(p+Ceiling)},{PlayerCrouchCrusherBridge.Hook,PlayerCrouchCrusherBridge.Build(p+Crusher)}};}
  public static void VerifyBaseline(byte[] b,bool movement=true){
   VerifyBaselineForObjects(b,movement,ActorObjectTables.DefinitionBase(b));
  }
  internal static void VerifyBaselineForObjects(byte[] b,bool movement,int objects){
   Bin.Require(b!=null&&b.Length>=0x200000&&!RomLayout.SourceBuilt(b),"Unsupported crouch source ROM.");if(movement)PlayerMovement.Verify(b);PickupMagnetPoolCode.ValidateLayout(b);
   Bin.Require(Bin.Matches(b,PlayerCrouchEyeCode.Hook,PlayerCrouchEyeCode.Native)&&PlayerSurfaceEyeAllocation.MatchesEyeTarget(b,false)&&Bin.Matches(b,PlayerCrouchEyeCode.Hook+8,new byte[]{0x3d,0xa0,4,0x3d,0x9f})&&Bin.Matches(b,PlayerCrouchClearanceCode.Hook,PlayerCrouchClearanceCode.Native)&&Bin.Matches(b,PlayerCrouchCeilingBridge.Hook,PlayerCrouchCeilingBridge.NativeForObjects(objects))&&Bin.Matches(b,PlayerCrouchCrusherBridge.Hook,PlayerCrouchCrusherBridge.Native),"Unsupported crouch hook instructions.");
  }
  static void Write(byte[] b,int p,bool run){var water=PlayerSurfaceEyeAllocation.Find(b);byte[] data=Build(p,ActorCrouchLink.ObjectBase(b));Buffer.BlockCopy(data,0,b,p,data.Length);foreach(var h in Hooks(p))if(water==null||h.Key!=PlayerCrouchEyeCode.Eye)Buffer.BlockCopy(h.Value,0,b,h.Key,h.Value.Length);if(water!=null)PlayerSurfaceEyeAllocation.RewriteStance(b,water.Address,true);b[0x1c097c]=(byte)(run?9:0x29);Bin.W16(b,0x1c097d,run?32768:0);b[0x3b1]=(byte)(run?0xc1:0x71);Bin.W16(b,0x3af,run?32768:0);}
  public static void VerifyPayload(byte[] b,int p){Range(p);Bin.Require(b!=null&&b.Length>=p+Size&&Bin.Matches(b,p,Build(p,ActorCrouchLink.ObjectBase(b))),"Invalid owned crouch payload.");}
  public static void VerifyInstalled(byte[] b,int p,bool run){VerifyInstalledForObjects(b,p,run,ActorCrouchLink.ObjectBase(b));}
  internal static void VerifyInstalledForObjects(byte[] b,int p,bool run,int objects){Range(p);Bin.Require(b!=null&&b.Length>=p+Size&&Bin.Matches(b,p,Build(p,objects))&&Hooks(p).All(h=>h.Key==PlayerCrouchEyeCode.Eye?PlayerSurfaceEyeAllocation.MatchesEyeTarget(b,true):Bin.Matches(b,h.Key,h.Value))&&b[0x1c097c]==(run?9:0x29)&&Bin.U16(b,0x1c097d)==(run?32768:0)&&b[0x3b1]==(run?0xc1:0x71)&&Bin.U16(b,0x3af)==(run?32768:0),"Crouch program, input routing or hook ownership is invalid.");}
  public static void InstallPrototype(byte[] b,int p,bool run){VerifyBaseline(b);Range(p);var staged=(byte[])b.Clone();Write(staged,p,run);VerifyInstalled(staged,p,run);Buffer.BlockCopy(staged,0,b,0,b.Length);}
  public static void RelocatePrototype(byte[] b,int oldAddress,int newAddress,bool run){VerifyInstalled(b,oldAddress,run);Range(newAddress);var staged=(byte[])b.Clone();for(int i=0;i<Size;i++)staged[oldAddress+i]=255;Write(staged,newAddress,run);VerifyInstalled(staged,newAddress,run);Buffer.BlockCopy(staged,0,b,0,b.Length);}
 }
}
