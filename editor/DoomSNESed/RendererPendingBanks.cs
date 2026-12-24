using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Reserve requested constrained helpers before placing bank-flexible renderer
 // modules. These are temporary free extents, not additional retained ROM data.
 internal static class RendererPendingBanks {
  public static KeyValuePair<int,int>[] Read(Rom rom,byte[] target){
   var result=new List<KeyValuePair<int,int>>();var s=rom.Project.Engine;int requested;bool mouseTurnReserved=false;
   // The motion helper is part of every enabled renderer, including a plain
   // high-detail-only export. Reserve it before artwork repacking decides fit.
   if(ProjectileMotionAllocation.Find(target)==null)result.Add(new KeyValuePair<int,int>(ProjectileMotionAllocation.Size,-1));
   // Mouse input is independent of title-menu access. Reserve both constrained
   // owners before the flexible renderer can fragment their CPU helper bank.
   if(s!=null&&s.Values!=null&&s.Values.Keys.Any(k=>k==NativeMouseSettings.Key||MouseActionProfile.Resolve(k))&&(NativeMouseSettings.Get(s,rom.Bytes)||!MouseActionProfile.Get(s,rom.Bytes).SequenceEqual(MouseActionCode.Default))){
    if(MouseLoaderFormat.Find(target)==null)result.Add(new KeyValuePair<int,int>(MouseLoaderFormat.Size,31));
    if(CircleStrafeAllocation.Find(target)==null){result.Add(new KeyValuePair<int,int>(CircleStrafeAllocation.Size,31));mouseTurnReserved=true;}
   }
   if(s==null||s.Values==null)return result.ToArray();
   bool list=s.Values.TryGetValue(XbandRoulette.Key,out requested)&&requested==1;
   if(!list&&(!s.Values.TryGetValue(TitleMenuSettings.Key,out requested)||requested!=1))return result.ToArray();
   var owned=EngineStorage.Owned(target);Action<int,int> add=(size,bank)=>result.Add(new KeyValuePair<int,int>(size,bank));
   
   if(TitleMenuAllocation.Find(target)==null)add(list?TitleMenuAllocation.XbandSize:TitleMenuAllocation.SizeBytes,31);
   if(!list&&!owned.Any(b=>b.Kind==EngineStorage.MenuKind))add(MenuVisibility.Size+16,31);
   if(s.Values.TryGetValue(PlayerJumpSettings.Key,out requested)&&requested==1&&!owned.Any(b=>b.Kind==EngineStorage.JumpKind))add(PlayerJumpProgramCode.Size+16,31);
   if(s.Values.TryGetValue(PlayerCrouchSettings.Key,out requested)&&requested==1&&!owned.Any(b=>b.Kind==EngineStorage.CrouchKind))add(PlayerCrouchProgramCode.Size+16,30);
   if(s.Values.TryGetValue(CircleStrafeSettings.Key,out requested)&&requested==1&&CircleStrafeAllocation.Find(target)==null&&!mouseTurnReserved)add(CircleStrafeAllocation.Size,31);
   if(s.Values.TryGetValue(AutomapOverlay.Key,out requested)&&requested!=0&&!owned.Any(b=>b.Kind==EngineStorage.AutomapOverlayKind))add(AutomapOverlayCode.Build(requested).Length+16,31);
   if(s.Values.Keys.Any(PlayerSurfaceFrictionSettings.Resolve)&&PlayerSurfaceFrictionAllocation.Find(target)==null){var rules=Enumerable.Range(0,256).Select(i=>PlayerSurfaceFrictionSettings.Get(s,rom.Bytes,i)).ToArray();if(rules.Any(v=>v>=0))add(PlayerSurfaceFrictionAllocation.Encode(0x1f0010,PlayerMomentum.Get(s,rom.Bytes,PlayerMomentum.RetentionKey),PlayerCoasting.Get(s,rom.Bytes,false),PlayerCoasting.Get(s,rom.Bytes,true)!=0,rules).Length,31);}
   if(s.Values.Keys.Any(k=>PlayerSurfaceEyeSettings.Resolve(k)||k==PlayerSurfaceEyeSettings.HeightKey)&&PlayerSurfaceEyeAllocation.Find(target)==null){var depths=Enumerable.Range(0,256).Select(i=>PlayerSurfaceEyeSettings.Get(s,rom.Bytes,i)).ToArray();int height=PlayerSurfaceEyeSettings.Height(s,rom.Bytes);if(height!=42||depths.Any(v=>v!=0))add(PlayerSurfaceEyeAllocation.Encode(0x1f0010,depths,PlayerCrouchSettings.Get(s,rom.Bytes),height).Length,31);}
   if(s.Values.TryGetValue(AutomapSectorSettings.Key,out requested)&&requested==1&&AutomapSectorAllocation.Find(target)==null){int[] slots=rom.Project.CampaignSlots??rom.Project.Maps.Select(m=>m.Slot).ToArray();if(slots.Length>0&&slots[0]!=0)slots=new[]{0}.Concat(slots).ToArray();var plan=AutomapSectorStoragePlan.ForProject(rom,target,slots);add(plan.CodeBytes,30);foreach(var group in plan.Groups)add(group[0].Data.Length+16,-1);}
   return result.ToArray();
  }
 }
}

