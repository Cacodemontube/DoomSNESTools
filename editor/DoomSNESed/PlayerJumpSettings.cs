using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class PlayerJumpSettings {
  public const string Key="player.controls.jumpOnRun";
  public static EngineBlob Blob(byte[] bytes){return EngineStorage.Owned(bytes).SingleOrDefault(b=>b.Kind==EngineStorage.JumpKind&&b.Pointers.Length>0&&PlayerJumpProgramCode.Enabled(bytes,b.InitialAddress+16));}
  public static bool Original(byte[] bytes){var live=EngineStorage.Owned(bytes).SingleOrDefault(b=>b.Kind==EngineStorage.JumpKind&&b.Pointers.Length>0);if(live!=null)return PlayerJumpProgramCode.Enabled(bytes,live.InitialAddress+16);if(EngineStorage.Owned(bytes).Any(b=>b.Kind==EngineStorage.GravityKind&&b.Pointers.Length>0)){PlayerGravity.Get(new EngineSettings(),bytes);return false;}PlayerJumpProgramCode.VerifyBaseline(bytes);return false;}
  public static bool Get(EngineSettings settings,byte[] bytes){int value;if(settings.Values!=null&&settings.Values.TryGetValue(Key,out value)){Bin.Require(value==0||value==1,"Invalid jump setting.");return value!=0;}return Original(bytes);}
  public static void Set(EngineSettings settings,byte[] bytes,bool enabled){bool original=Original(bytes);if(enabled&&!original)PlayerJumpProgramCode.VerifyBaseline(bytes);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(enabled==original)settings.Values.Remove(Key);else settings.Values[Key]=enabled?1:0;}
  static void Write(Rom rom,byte[] target,int address,byte[] data){for(int i=0;i<data.Length;i++){if(target[address+i]!=data[i])rom.Budget.EnginePatched++;target[address+i]=data[i];}}
  static void Route(Rom rom,byte[] target,bool replaced,bool run){int mask=replaced&&!run?0:32768;Write(rom,target,0x1c097c,new byte[]{(byte)(run?9:0x29),(byte)mask,(byte)(mask>>8)});Write(rom,target,0x3af,new byte[]{(byte)mask,(byte)(mask>>8),(byte)(run?0xc1:0x71)});}
  public static void Validate(EngineSettings settings,byte[] bytes){if((settings.Values==null||!settings.Values.ContainsKey(Key))&&!EngineStorage.Owned(bytes).Any(b=>b.Kind==EngineStorage.JumpKind))return;bool jump=Get(settings,bytes);Bin.Require(!jump||!PlayerCrouchSettings.Get(settings,bytes),"Run cannot be assigned to jumping and crouching simultaneously.");}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   var reserved=EngineStorage.Owned(rom.Bytes).SingleOrDefault(b=>b.Kind==EngineStorage.JumpKind);int value=0;bool changed=rom.Project.Engine!=null&&rom.Project.Engine.Values!=null&&rom.Project.Engine.Values.TryGetValue(Key,out value);if(!changed&&reserved==null)return;
   Bin.Require(!changed||value==0||value==1,"Invalid jump setting.");bool enabled=changed?value!=0:Original(rom.Bytes);bool run=PlayerMovement.Get(rom.Project.Engine,rom.Bytes,true)!=0;
   var current=reserved==null?null:EngineStorage.Owned(target).SingleOrDefault(b=>b.Kind==EngineStorage.JumpKind);Bin.Require(reserved==null||current!=null,"An earlier engine edit invalidated the jump allocation.");
   int gravity=PlayerGravity.Get(rom.Project.Engine,rom.Bytes);
   if(!enabled&&(current==null||gravity==16)){
    if(current!=null){if(current.Pointers.Length>0)Write(rom,target,PlayerGravityCode.Hook,PlayerJumpProgramCode.Native);rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.JumpKind);rom.EngineBlocks.Add(new EngineBlob{InitialAddress=current.InitialAddress,RequiredBank=31,Kind=EngineStorage.JumpKind,Data=(byte[])current.Data.Clone(),Pointers=new int[0],JumpBodyAddress=current.InitialAddress+16});rom.Budget.EngineAllocated+=current.Data.Length;rom.Budget.Capacity+=current.Data.Length;}
    Route(rom,target,PlayerCrouchSettings.Get(rom.Project.Engine,rom.Bytes),run);return;
   }
   if(current==null)PlayerJumpProgramCode.VerifyBaseline(target);
   // The combined helper replaces an exact standalone gravity allocation.
   // Retire its header before reusing only that verified range; no orphan owner.
   var standalone=EngineStorage.Owned(target).SingleOrDefault(b=>b.Kind==EngineStorage.GravityKind&&b.Pointers.Length>0);
   if(standalone!=null){PlayerGravity.ReadStandalone(target);Write(rom,target,standalone.InitialAddress,new byte[16]);free.Add(new Section{Start=standalone.InitialAddress,Size=standalone.Data.Length});rom.Budget.Capacity+=standalone.Data.Length;rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.GravityKind);}
   bool liveObjects=ActorModule.Find(target)!=null||current!=null&&PlayerJumpGravityFormat.LiveObjectsPayload(Bin.Slice(target,current.InitialAddress+16,PlayerJumpProgramCode.Size),current.InitialAddress+16);
   if(current!=null){byte[] data=EngineStorage.Wrap(PlayerJumpGravityFormat.Build(current.InitialAddress+16,gravity,enabled,liveObjects),EngineStorage.JumpKind,31);Write(rom,target,current.InitialAddress,data);foreach(var hook in PlayerJumpProgramCode.Hooks(current.InitialAddress+16))Write(rom,target,hook.Key,hook.Value);rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.JumpKind);rom.EngineBlocks.Add(new EngineBlob{InitialAddress=current.InitialAddress,RequiredBank=31,Kind=EngineStorage.JumpKind,Data=data,Pointers=new[]{PlayerGravityCode.Hook+3},JumpBodyAddress=current.InitialAddress+16});rom.Budget.EngineAllocated+=data.Length;rom.Budget.Capacity+=data.Length;}
   else{EngineStorage.Allocate(rom,target,free,PlayerJumpGravityFormat.Build(0x1f0010,gravity,enabled,liveObjects),EngineStorage.JumpKind,31,PlayerGravityCode.Hook+3);}
   Route(rom,target,enabled||PlayerCrouchSettings.Get(rom.Project.Engine,rom.Bytes),run);
  }
 }
}
