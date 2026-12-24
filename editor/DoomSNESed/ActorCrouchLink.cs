using System;using System.Linq;using System.Text;using System.Collections.Generic;
namespace DoomSNESed {
 internal sealed class ActorCrouchReservation {internal int Payload;internal bool Active;}
 // Exact ownership of the ceiling instruction borrowed from ObjData by crouch.
 // Explicit bases allow intermediate graph regeneration without recursive
 // ActorModule/EngineStorage lookups; final ownership still validates the ROM.
 internal static class ActorCrouchLink {
  static readonly byte[] Header=Encoding.ASCII.GetBytes("DSTENG01");
  internal static void ValidateObjectBase(int objects){Bin.Require(objects==ActorObjectTables.NativeObjects||objects>=0x1f0000&&objects<=0x200000-ActorObjectTables.NativeCount*5,"Crouch object table exceeds its supported bank.");}
  internal static int ObjectBase(byte[] rom){Bin.Require(rom!=null&&rom.Length>=0x200000&&rom[0x1f3a8b]==0xbf,"Unsupported crouch object-table operand.");int objects=GraphicsAssets.Address(rom,0x1f3a8c);ValidateObjectBase(objects);return objects;}
  static void VerifyOwner(byte[] rom,int payload,int objects){
   Bin.Require(payload>=0x1e0010&&payload<=0x1f0000-PlayerCrouchProgramCode.Size,"Crouch owner exceeds bank5E.");
   byte[] expected=EngineStorage.Wrap(PlayerCrouchProgramCode.Build(payload,objects),EngineStorage.CrouchKind,30);Bin.Require(Bin.Matches(rom,payload-16,expected),"Crouch ceiling consumer does not have exact owned code.");
  }
  internal static int VerifyActive(byte[] rom,int objects){
   int payload=0x1e0000+Bin.U16(rom,PlayerCrouchCeilingBridge.Hook+3)-PlayerCrouchProgramCode.Ceiling;VerifyOwner(rom,payload,objects);PlayerCrouchProgramCode.VerifyInstalledForObjects(rom,payload,rom[0x1c097c]==9,objects);return payload;
  }
  internal static List<ActorCrouchReservation> Reservations(byte[] rom,int objects){
   var result=new List<ActorCrouchReservation>();for(int p=0x1e0000;p+16<=0x1f0000;p++){
    if(rom[p]!='D'||!Bin.Matches(rom,p,Header)||Bin.U16(rom,p+8)!=EngineStorage.CrouchKind)continue;int payload=p+16;VerifyOwner(rom,payload,objects);bool active=Bin.Matches(rom,PlayerCrouchEyeCode.Hook,PlayerCrouchEyeCode.Bridge(payload));
    if(active)PlayerCrouchProgramCode.VerifyInstalledForObjects(rom,payload,rom[0x1c097c]==9,objects);else PlayerCrouchProgramCode.VerifyBaselineForObjects(rom,false,objects);result.Add(new ActorCrouchReservation{Payload=payload,Active=active});p+=16+PlayerCrouchProgramCode.Size-1;
   }Bin.Require(result.Count<=1,"Multiple crouch reservations cannot own one ceiling consumer.");return result;
  }
  internal static void Retarget(byte[] rom,List<ActorCrouchReservation> reservations,int objects){foreach(var owner in reservations){byte[] data=PlayerCrouchProgramCode.Build(owner.Payload,objects);Buffer.BlockCopy(data,0,rom,owner.Payload,data.Length);if(owner.Active)PlayerCrouchProgramCode.VerifyInstalledForObjects(rom,owner.Payload,rom[0x1c097c]==9,objects);else PlayerCrouchProgramCode.VerifyBaselineForObjects(rom,false,objects);}}
 }
}
