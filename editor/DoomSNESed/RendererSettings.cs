using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Existing owned renderers can switch modes without reallocating their graph.
 // Fresh installation is handled separately because it requires media packing.
 public static class RendererSettings {
  public const string Key="renderer.highDetail";
  public static bool Get(EngineSettings settings,byte[] rom){int value;var owner=RendererAllocation.Find(rom);return settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Key,out value)?value!=0:owner!=null&&owner.Enabled;}
  internal static bool TryPackWithReencodedArtwork(Rom rom,byte[] target,List<Section> free,int[] sizes,int[] banks){
   if(!rom.Project.RetailAssets||!rom.Project.CompactAssets||target.Length!=0x400000)return false;
   var saved=rom.Project.Graphics.ToArray();
   try{
    for(int sprite=0;sprite<2;sprite++)foreach(int id in sprite!=0?Enumerable.Range(0,232):Enumerable.Range(2,61).Select(i=>i*2)){
     bool isSprite=sprite!=0;if(rom.Project.Graphics.Any(existing=>existing.Sprite==isSprite&&existing.Id==id))continue;
     var asset=GraphicsAssets.Describe(target,isSprite,id);
     rom.Project.Graphics.Add(new GraphicReplacement{Sprite=isSprite,Id=id,Width=asset.Width,Height=asset.Height,Pixels=GraphicsAssets.Decode(target,asset)});
    }
    GraphicsAssets.Apply(rom,target,free);return EngineBankReservation.TryPack(rom,target,free,sizes,banks);
   }finally{rom.Project.Graphics.Clear();rom.Project.Graphics.AddRange(saved);}
  }
  public static void Set(EngineSettings settings,byte[] rom,bool enabled){var owner=RendererAllocation.Find(rom);Bin.Require(!enabled||!RomLayout.SourceBuilt(rom),"High-detail installation requires a retail-layout ROM.");if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(enabled==(owner!=null&&owner.Enabled))settings.Values.Remove(Key);else settings.Values[Key]=enabled?1:0;}
  static void Install(Rom rom,byte[] target,List<Section> free){
   Bin.Require((rom.Project.RetailAssets&&rom.Project.CompactAssets)||(rom.Project.CampaignSlots!=null&&rom.Project.CampaignSlots.Length>0),"High-detail installation requires a ROM asset build or a selected campaign.");var reclaimed=RendererPaddingReservation.Read(target);bool adaptive=PwadViewSafety.Enabled(rom);
   // A reopened conversion no longer has the omitted maps in Project.Maps.
   // Use the same verified ranges as the compactor. Never infer ownership
   // from padding or add a range twice when another installer has reserved it.
   if(adaptive&&rom.IsModified&&CampaignStorage.Routed(rom.Bytes)){
    foreach(var tail in CampaignStorage.ReusableFallbackTails(rom,target)){
     int end=tail.Start+tail.Size;
     if(tail.Start<0||tail.Size<=0||end>0x200000||
        free.Any(s=>s.Start<end&&s.Start+s.Size>tail.Start)||
        rom.EngineBlocks.Any(b=>b.InitialAddress<end&&b.InitialAddress+b.Data.Length>tail.Start))continue;
     free.Add(tail);
     rom.Budget.Capacity+=tail.Size;
    }
   }
   bool redraw=adaptive&&rom.Project.FastCrowdedViews!=true;
   int drawing=RendererAllocation.RequiredDrawingBytes+RendererAllocation.ProtectionSize(adaptive,adaptive,redraw),geometry=RendererAllocation.RequiredGeometryBytes;
   // Keep flexible renderer modules out of CPU-helper banks when adding title access.
   int title;bool protectCpuBanks=rom.Project.Engine!=null&&rom.Project.Engine.Values!=null&&((rom.Project.Engine.Values.TryGetValue(TitleMenuSettings.Key,out title)&&title==1)||(rom.Project.Engine.Values.TryGetValue(XbandRoulette.Key,out title)&&title==1));
   var pending=RendererPendingBanks.Read(rom,target);int[] sizes=new[]{drawing+2,geometry+2}.Concat(pending.Select(v=>v.Key)).ToArray(),banks=new[]{-1,-1}.Concat(pending.Select(v=>v.Value)).ToArray();
   var trial=free.Where(s=>s.Start>=0&&s.Start<0x200000).Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();bool packed=true;foreach(int length in new[]{drawing,geometry}){var section=trial.Where(s=>s.Size>=length+2&&(s.Start&65535)+length+2<=65536).OrderBy(s=>protectCpuBanks&&(s.Start>>16)>=30?1:0).ThenBy(s=>s.Size).FirstOrDefault();if(section==null){packed=false;break;}int consumed=((section.Start+1)&~1)-section.Start+length;section.Start+=consumed;section.Size-=consumed;}if(packed)foreach(var need in pending){var span=trial.Where(s=>s.Size>=need.Key&&(s.Start&65535)+need.Key<=65536&&(need.Value<0||(s.Start>>16)==need.Value)).OrderBy(s=>s.Size).FirstOrDefault();if(span==null){packed=false;break;}span.Start+=need.Key;span.Size-=need.Key;}if(!packed)packed=EngineBankReservation.TryPack(rom,target,free,sizes,banks,null,reclaimed);
   if(!packed&&rom.Project.RetailAssets&&rom.Project.CompactAssets&&target.Length==0x400000){var saved=rom.Project.Graphics.ToArray();try{for(int sprite=0;sprite<2;sprite++)foreach(int id in sprite!=0?Enumerable.Range(0,232):Enumerable.Range(2,61).Select(i=>i*2)){bool isSprite=sprite!=0;if(rom.Project.Graphics.Any(existing=>existing.Sprite==isSprite&&existing.Id==id))continue;var a=GraphicsAssets.Describe(target,isSprite,id);rom.Project.Graphics.Add(new GraphicReplacement{Sprite=isSprite,Id=id,Width=a.Width,Height=a.Height,Pixels=GraphicsAssets.Decode(target,a)});}GraphicsAssets.Apply(rom,target,free);packed=EngineBankReservation.TryPack(rom,target,free,sizes,banks,null,reclaimed);}finally{rom.Project.Graphics.Clear();rom.Project.Graphics.AddRange(saved);}}
   Bin.Require(packed,"Not enough reusable native ROM space for high-detail rendering. "+rom.Budget.EnginePackingError);
   Func<int,int> reserve=length=>{var section=free.Where(s=>s.Start>=0&&s.Start<0x200000&&s.Size>=length+2&&(s.Start&65535)+length+2<=65536).OrderBy(s=>protectCpuBanks&&(s.Start>>16)>=30?1:0).ThenBy(s=>s.Size).FirstOrDefault();Bin.Require(section!=null,"Renderer reservation was not preserved.");int address=(section.Start+1)&~1,used=address-section.Start+length;section.Start+=used;section.Size-=used;return address;};int d=reserve(drawing),g=reserve(geometry);var installed=RendererAllocation.InstallForCampaign(target,d,g,true,adaptive,redraw);rom.Budget.EngineAllocated+=installed.AllocatedBytes;rom.EngineBlocks.AddRange(installed.Blobs());
  }
  public static void FinalizeOverlay(Rom rom,byte[] target){
   var owner=RendererAllocation.Find(target);if(owner==null)return;
   var pending=rom.EngineBlocks.SingleOrDefault(b=>b.Kind==EngineStorage.AutomapOverlayKind&&b.InitialAddress>=0x200000&&b.Pointers.Contains(AutomapOverlayCode.Hook+1));
   int nativeMode;
   if(pending!=null){
    // Packing has not assigned this helper its final native address yet.
    // Validate the staged body and paths instead of following its placeholder.
    nativeMode=AutomapOverlay.Get(rom.Project.Engine??new EngineSettings(),rom.Bytes);
    var expected=EngineStorage.Wrap(AutomapOverlayCode.Build(nativeMode),EngineStorage.AutomapOverlayKind,31);
    Bin.Require(pending.Data.SequenceEqual(expected)&&pending.InitialAddress<=target.Length-expected.Length&&Bin.Matches(target,pending.InitialAddress,expected)&&Bin.Matches(target,AutomapOverlayCode.Hook,AutomapOverlayCode.Bridge(0x1f0010)),"Pending automap overlay allocation or bridge differs.");
    AutomapOverlay.ValidatePaths(target,nativeMode);
   }else nativeMode=AutomapOverlay.Get(new EngineSettings(),target);
   int mode=nativeMode==3?3:nativeMode==2?1:nativeMode==1?2:0;if(owner.OverlayMode==mode)return;
   byte[] before=(byte[])target.Clone();owner=RendererAllocation.SetOverlayMode(target,mode);
   for(int i=0;i<target.Length;i++)if(before[i]!=target[i])rom.Budget.EnginePatched++;
   rom.EngineBlocks.RemoveAll(b=>b.Kind==RendererAllocation.DrawingKind||b.Kind==RendererAllocation.GeometryKind);rom.EngineBlocks.AddRange(owner.Blobs());
  }
  public static void Apply(Rom rom,byte[] target,List<Section> free){var settings=rom.Project.Engine;int value;bool requested=settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Key,out value);if(requested){value=settings.Values[Key];Bin.Require(value==0||value==1,"Invalid high-detail renderer mode.");}else value=0;var owner=RendererAllocation.Find(target);if(owner==null){if(requested&&value==1){Install(rom,target,free);FrameTimingProtection.Apply(rom,target,free);ProjectileMotionSettings.Apply(rom,target,free);}return;}if(!owner.BoundedFloors&&(owner.Enabled||requested&&value==1)){bool compact=rom.Project.CompactAssets,retail=rom.Project.RetailAssets;try{rom.Project.CompactAssets=true;rom.Project.RetailAssets=true;Bin.Require(EngineBankReservation.TryPack(rom,target,free,new int[0],new int[0],upgradeRenderer:true),"Not enough reusable native ROM space to upgrade high-detail floors. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;rom.Project.RetailAssets=retail;}owner=RendererAllocation.Find(target);Bin.Require(owner!=null&&owner.BoundedFloors,"Renderer upgrade was not retained.");}if(!owner.DynamicWalls&&(owner.Enabled||requested&&value==1)){byte[] before=(byte[])target.Clone();owner=RendererAllocation.UpgradeWallArena(target);for(int i=0;i<target.Length;i++)if(target[i]!=before[i])rom.Budget.EnginePatched++;}if(!owner.CompactStrips&&(owner.Enabled||requested&&value==1)){var prior=owner;byte[] before=(byte[])target.Clone();owner=RendererAllocation.CompactSetup(target);for(int i=0;i<target.Length;i++)if(target[i]!=before[i])rom.Budget.EnginePatched++;free.Add(new Section{Start=owner.DrawingAddress+owner.DrawingSize,Size=prior.DrawingSize-owner.DrawingSize});rom.EngineBlocks.RemoveAll(b=>b.Kind==RendererAllocation.DrawingKind||b.Kind==RendererAllocation.GeometryKind);rom.EngineBlocks.AddRange(owner.Blobs());}if(requested&&owner.Enabled!=(value!=0)){byte[] before=(byte[])target.Clone();RendererAllocation.SetEnabled(target,value!=0);for(int i=0;i<target.Length;i++)if(target[i]!=before[i])rom.Budget.EnginePatched++;}rom.Budget.EngineAllocated+=owner.AllocatedBytes;if(owner.Enabled)FrameTimingProtection.Apply(rom,target,free);ProjectileMotionSettings.Apply(rom,target,free);
  }
 }
}






