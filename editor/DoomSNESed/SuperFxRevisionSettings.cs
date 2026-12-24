using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 [System.ComponentModel.TypeConverter(typeof(SuperFxObjectListModeConverter))]
 public enum SuperFxObjectListMode {Revision2=0,Revision1Or1A=1}
 public static class SuperFxRevisionSettings {
  public const string Key="hardware.superfx.objectListCompatibility";
  public static int Get(EngineSettings settings,byte[] bytes){
   Bin.Require(!RomLayout.SourceBuilt(bytes),"GSU compatibility is not mapped for relocated engines.");
   bool compact=SuperFxCompactRevision.Find(bytes);var normal=SuperFxRevisionAllocation.Find(bytes);var renderer=RendererAllocation.Find(bytes);
   Bin.Require(!compact||normal==null,"Duplicate GSU compatibility implementations.");
   Bin.Require(!compact||renderer==null||renderer.LegacyObjectList,"Normal and high-detail GSU compatibility settings disagree.");
   Bin.Require(normal==null||renderer==null||normal.Legacy==renderer.LegacyObjectList,"Normal and high-detail GSU compatibility settings disagree.");
   int value;if(settings!=null&&settings.Values!=null&&settings.Values.TryGetValue(Key,out value)){
    Bin.Require(value==0||value==1,"Choose a supported object-list compatibility mode.");return value;
   }
   return compact?1:normal!=null?(normal.Legacy?1:0):renderer!=null&&renderer.LegacyObjectList?1:0;
  }
  public static void Set(EngineSettings settings,byte[] bytes,int value){
   Bin.Require(value==0||value==1,"Choose a supported object-list compatibility mode.");
   int original=Get(new EngineSettings(),bytes);SuperFxRevisionAllocation.VerifyContext(SuperFxCompactRevision.Normalize(bytes));
   if(settings.Values==null)settings.Values=new Dictionary<string,int>();
   if(value==original)settings.Values.Remove(Key);else settings.Values[Key]=value;
  }
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   var settings=rom.Project.Engine;bool requested=settings!=null&&settings.Values!=null&&settings.Values.ContainsKey(Key);
   if(RomLayout.SourceBuilt(rom.Bytes)){Bin.Require(!requested,"GSU compatibility requires the retail engine layout.");return;}
   bool compact=SuperFxCompactRevision.Find(target);var old=SuperFxRevisionAllocation.Find(target);var renderer=RendererAllocation.Find(target);
   if(!requested&&!compact&&old==null&&(renderer==null||!renderer.LegacyObjectList))return;
   bool legacy=Get(settings,rom.Bytes)!=0;var staged=(byte[])target.Clone();
   if(old!=null)SuperFxRevisionAllocation.RemovePrototype(staged);
   if(legacy&&!compact)SuperFxCompactRevision.InstallPrototype(staged);
   if(!legacy&&compact)SuperFxCompactRevision.RemovePrototype(staged);
   if(renderer!=null&&renderer.LegacyObjectList!=legacy)RendererAllocation.SetLegacyObjectList(staged,legacy);
   if(old!=null)free.Add(new Section{Start=old.Address,Size=SuperFxRevisionAllocation.Size});
   rom.EngineBlocks.RemoveAll(b=>b.Kind==SuperFxRevisionAllocation.Kind||b.Kind==SuperFxCompactRevision.Kind||b.Kind==RendererAllocation.DrawingKind||b.Kind==RendererAllocation.GeometryKind);
   if(legacy)rom.EngineBlocks.Add(SuperFxCompactRevision.Blob(staged));
   renderer=RendererAllocation.Find(staged);if(renderer!=null)rom.EngineBlocks.AddRange(renderer.Blobs());
   if(legacy&&!compact)rom.Budget.Capacity+=SuperFxCompactRevision.Size;
   rom.Budget.EngineAllocated+=(legacy?SuperFxCompactRevision.Size:0)-(compact?SuperFxCompactRevision.Size:0)-(old==null?0:SuperFxRevisionAllocation.Size);
   for(int i=0;i<target.Length;i++)if(target[i]!=staged[i])rom.Budget.EnginePatched++;
   Buffer.BlockCopy(staged,0,target,0,target.Length);
  }
  public static void SynchronizeRenderer(Rom rom,byte[] target){
   if(RomLayout.SourceBuilt(rom.Bytes))return;var renderer=RendererAllocation.Find(target);if(renderer==null)return;
   bool legacy=SuperFxCompactRevision.Find(target);if(renderer.LegacyObjectList==legacy)return;
   byte[] before=(byte[])target.Clone();renderer=RendererAllocation.SetLegacyObjectList(target,legacy);
   for(int i=0;i<target.Length;i++)if(target[i]!=before[i])rom.Budget.EnginePatched++;
   rom.EngineBlocks.RemoveAll(b=>b.Kind==RendererAllocation.DrawingKind||b.Kind==RendererAllocation.GeometryKind);rom.EngineBlocks.AddRange(renderer.Blobs());
  }
 }
}
