using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Project adapter for the original Run-button crouch option.
 public static class PlayerCrouchSettings {
  public const string Key="player.controls.crouchOnRun";
  public static EngineBlob Blob(byte[] bytes){return EngineStorage.Owned(bytes).SingleOrDefault(b=>b.Kind==EngineStorage.CrouchKind&&b.Pointers.Length>0);}
  public static bool Original(byte[] bytes){if(Blob(bytes)!=null)return true;PlayerCrouchProgramCode.VerifyBaseline(bytes);return false;}
  public static bool Get(EngineSettings settings,byte[] bytes){int value;if(settings.Values!=null&&settings.Values.TryGetValue(Key,out value)){Bin.Require(value==0||value==1,"Invalid crouch setting.");return value!=0;}return Original(bytes);}
  public static void Set(EngineSettings settings,byte[] bytes,bool enabled){bool original=Original(bytes);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(enabled==original)settings.Values.Remove(Key);else settings.Values[Key]=enabled?1:0;}
  static void Write(Rom rom,byte[] target,int address,byte[] data){for(int i=0;i<data.Length;i++){if(target[address+i]!=data[i])rom.Budget.EnginePatched++;target[address+i]=data[i];}}
  static void RefreshWater(Rom rom,byte[] target){var water=PlayerSurfaceEyeAllocation.Find(target);if(water==null)return;rom.EngineBlocks.RemoveAll(b=>b.Kind==PlayerSurfaceEyeAllocation.Kind);rom.EngineBlocks.Add(water.Blob());}
  static void RewriteWater(Rom rom,byte[] target,PlayerSurfaceEyeAllocation water,bool crouch){if(water==null)return;PlayerSurfaceEyeAllocation.RewriteStance(target,water.Address,crouch);RefreshWater(rom,target);}
  static void Route(Rom rom,byte[] target,bool crouch,bool run){bool jump=rom.Project.Engine!=null&&rom.Project.Engine.Values!=null&&rom.Project.Engine.Values.ContainsKey(PlayerJumpSettings.Key)?PlayerJumpSettings.Get(rom.Project.Engine,rom.Bytes):PlayerJumpSettings.Blob(rom.Bytes)!=null;int mask=(crouch||jump)&&!run?0:32768;Write(rom,target,0x1c097c,new byte[]{(byte)(run?9:0x29),(byte)mask,(byte)(mask>>8)});Write(rom,target,0x3af,new byte[]{(byte)mask,(byte)(mask>>8),(byte)(run?0xc1:0x71)});}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   var water=PlayerSurfaceEyeAllocation.Find(target);
   var reserved=EngineStorage.Owned(rom.Bytes).SingleOrDefault(b=>b.Kind==EngineStorage.CrouchKind);var prior=reserved!=null&&reserved.Pointers.Length>0?reserved:null;int value=0;bool changed=rom.Project.Engine!=null&&rom.Project.Engine.Values!=null&&rom.Project.Engine.Values.TryGetValue(Key,out value);
   if(!changed&&reserved==null)return;int objects=ActorObjectTables.DefinitionBase(target);
   Bin.Require(!changed||value==0||value==1,"Invalid crouch setting.");bool enabled=changed?value!=0:prior!=null;bool run=PlayerMovement.Get(rom.Project.Engine,rom.Bytes,true)!=0;if(reserved!=null){var current=EngineStorage.Owned(target).SingleOrDefault(b=>b.Kind==EngineStorage.CrouchKind);Bin.Require(current!=null,"An earlier engine change invalidated the crouch allocation.");reserved=current;prior=current.Pointers.Length>0?current:null;}
   if(!enabled){
    if(prior==null){if(reserved!=null){rom.Budget.EngineAllocated+=reserved.Data.Length;rom.Budget.Capacity+=reserved.Data.Length;}return;}
    Write(rom,target,PlayerCrouchEyeCode.Hook,PlayerCrouchEyeCode.Native);Write(rom,target,PlayerCrouchEyeCode.Eye,new byte[]{0xa1,42});Write(rom,target,PlayerCrouchClearanceCode.Hook,PlayerCrouchClearanceCode.Native);Write(rom,target,PlayerCrouchCeilingBridge.Hook,PlayerCrouchCeilingBridge.NativeForObjects(objects));Write(rom,target,PlayerCrouchCrusherBridge.Hook,PlayerCrouchCrusherBridge.Native);RewriteWater(rom,target,water,false);Route(rom,target,false,run);
    rom.Budget.EngineAllocated+=prior.Data.Length;rom.Budget.Capacity+=prior.Data.Length;rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.CrouchKind);rom.EngineBlocks.Add(new EngineBlob{InitialAddress=prior.InitialAddress,RequiredBank=30,Kind=EngineStorage.CrouchKind,Data=(byte[])prior.Data.Clone(),Pointers=new int[0]});return;
   }
   if(prior!=null){Route(rom,target,true,run);PlayerCrouchProgramCode.VerifyInstalled(target,prior.InitialAddress+16,run);rom.Budget.EngineAllocated+=prior.Data.Length;rom.Budget.Capacity+=prior.Data.Length;return;}
   if(reserved!=null){foreach(var hook in PlayerCrouchProgramCode.Hooks(reserved.InitialAddress+16))Write(rom,target,hook.Key,hook.Value);RewriteWater(rom,target,water,true);Route(rom,target,true,run);rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.CrouchKind);rom.EngineBlocks.Add(new EngineBlob{InitialAddress=reserved.InitialAddress,RequiredBank=30,Kind=EngineStorage.CrouchKind,Data=(byte[])reserved.Data.Clone(),Pointers=PlayerCrouchProgramCode.PointerSites});rom.Budget.EngineAllocated+=reserved.Data.Length;rom.Budget.Capacity+=reserved.Data.Length;return;}
   if(water!=null){int size=16+PlayerCrouchProgramCode.Size;Func<Section,bool> fits=s=>(s.Start>>16)==30&&s.Size>=size;if(!free.Any(fits)){EngineBankReservation.TryPack(rom,target,free,new[]{size},new[]{30});water=PlayerSurfaceEyeAllocation.Find(target);}Bin.Require(free.Any(fits),"Crouching with surface depth needs "+size+" contiguous bytes in ROM bank1E. Free campaign space or enable compact asset packing.");}
   PlayerCrouchProgramCode.VerifyBaseline(rom.Bytes);Route(rom,target,true,run);EngineStorage.Allocate(rom,target,free,PlayerCrouchProgramCode.Build(0x1e0010,objects),EngineStorage.CrouchKind,30,PlayerCrouchProgramCode.PointerSites);RefreshWater(rom,target);
  }
 }
}
