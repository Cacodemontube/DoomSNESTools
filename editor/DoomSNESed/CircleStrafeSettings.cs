using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class CircleStrafeSettings {
  public const string Key="controls.turning.circleStrafe";
  public static bool Get(EngineSettings settings,byte[] bytes){var owned=CircleStrafeAllocation.Find(bytes);if(owned==null)CircleStrafeTurnCode.VerifyRetail(bytes);int value;if(settings.Values!=null&&settings.Values.TryGetValue(Key,out value)){Bin.Require(value==0||value==1,"Invalid circle-strafe setting.");return value!=0;}return owned!=null&&owned.Enabled;}
  public static void Set(EngineSettings settings,byte[] bytes,bool enabled){bool original=Get(new EngineSettings(),bytes);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(enabled==original)settings.Values.Remove(Key);else settings.Values[Key]=enabled?1:0;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   var settings=rom.Project.Engine;if(settings==null||settings.Values==null)return;var current=CircleStrafeAllocation.Find(target);
   bool requested=settings.Values.ContainsKey(Key),profile=settings.Values.Keys.Any(k=>k==ControlTurning.Key||k==PlayerMovement.RunKey||k==PlayerCrouchSettings.Key||k==PlayerJumpSettings.Key);
   if(!requested&&(current==null||!profile))return;bool enabled=Get(settings,rom.Bytes);if(current==null&&!enabled)return;
   ControlTurning.Verify(target);PlayerMovement.Verify(target);int normal=Bin.U16(target,ControlTurning.Addresses[2]),running=Bin.U16(target,ControlTurning.Addresses[4]);bool always=target[0x3b1]==0xc1,run=Bin.U16(target,0x1c097d)!=0;
   var staged=(byte[])target.Clone();
   if(current!=null)CircleStrafeAllocation.Update(staged,enabled,normal,running,always,run);
   else{
    Func<Section,bool> fit=s=>s.Start>=0x1f0000&&s.Start<=0x200000-CircleStrafeAllocation.Size&&s.Size>=CircleStrafeAllocation.Size;
    if(!free.Any(fit)){EngineBankReservation.TryPack(rom,target,free,new[]{CircleStrafeAllocation.Size},new[]{31});staged=(byte[])target.Clone();}
    var space=free.Where(fit).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(space!=null,"Circle strafing needs "+CircleStrafeAllocation.Size+" contiguous bytes in ROM bank 1F. Free campaign map space or reduce assets; maps will not be removed automatically.");
    CircleStrafeAllocation.Install(staged,space.Start,normal,running,always,run);space.Start+=CircleStrafeAllocation.Size;space.Size-=CircleStrafeAllocation.Size;rom.Budget.EngineAllocated+=CircleStrafeAllocation.Size;
   }
   for(int i=0;i<target.Length;i++)if(target[i]!=staged[i])rom.Budget.EnginePatched++;Buffer.BlockCopy(staged,0,target,0,target.Length);
  }
 }
}
