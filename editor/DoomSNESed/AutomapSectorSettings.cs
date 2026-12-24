using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class AutomapSectorSettings {
  public const string Key="automap.sectors",ModeKey="automap.floorMode";
  internal static bool IndexedSource(Rom rom){var source=AutomapSectorAllocation.Find(rom.Bytes);return source!=null&&source.Indexed;}
  internal static AutomapSectorMapGeometry Geometry(byte[] bytes,int slot,bool indexed){var geometry=AutomapSectorGeometry.Build(bytes,slot);if(indexed)geometry.Data=AutomapSectorIndexedGeometry.Build(bytes,slot).Data;return geometry;}
  // Detach before rebuilding native tables: the old mesh may reference sectors
  // that no longer exist, and must not be interpreted against the new tables.
  internal static bool? PrepareMapChanges(Rom rom,byte[] target,List<Section> free){
   if(rom.Project.CampaignSlots==null&&!rom.Project.Maps.Any(m=>m.EditGeometry||m.NewRoom))return null;
   var owned=AutomapSectorAllocation.Find(rom.Bytes);if(owned==null||owned.Live)return null;
   Buffer.BlockCopy(AutomapSectorHookCode.Native,0,target,AutomapSectorHookCode.Hook,AutomapSectorHookCode.Native.Length);
   free.Add(new Section{Start=owned.Address,Size=owned.CodeSize});foreach(var g in owned.Geometry)free.Add(new Section{Start=g.Address,Size=g.Size});rom.Budget.Capacity+=owned.AllocatedBytes;return owned.Enabled;
  }
  public static void Apply(Rom rom,byte[] target,List<Section> free,bool? retainedEnabled=null){
   int mode;bool modeChanged=rom.Project.Engine.Values.TryGetValue(ModeKey,out mode);Bin.Require(!modeChanged||mode==0||mode==1,"Invalid floor drawing mode.");int requested=-1;bool changed=rom.Project.Engine!=null&&rom.Project.Engine.Values!=null&&rom.Project.Engine.Values.TryGetValue(Key,out requested);if(!changed)requested=-1;
   Bin.Require(!changed||requested==0||requested==1,"Invalid automap sector color setting.");var owned=AutomapSectorAllocation.Find(target);
   if(owned!=null&&(!owned.Live||owned.LiveVersion<5)&&(changed?requested==1:owned.Enabled)){
    var upgraded=AutomapLiveMigration.Convert(rom,target,free,true);if(modeChanged)upgraded=AutomapSectorAllocation.UpdateFloorMode(target,mode!=0);rom.Budget.Capacity+=owned.AllocatedBytes;rom.Budget.EngineAllocated+=upgraded.AllocatedBytes;return;
   }
   if(owned!=null){var renderer=RendererAllocation.Find(target);int workspace=renderer!=null&&renderer.Enabled?RendererWorkspaceLayout.HighDetailSessionPrototype.Floors:AutomapSectorWorkspace.Floors;if(owned.Workspace!=workspace)AutomapSectorAllocation.UpdateWorkspace(target,workspace);if(changed)AutomapSectorAllocation.UpdateEnabled(target,requested==1);if(modeChanged&&owned.LiveVersion==5)AutomapSectorAllocation.UpdateFloorMode(target,mode!=0);AutomapSectorAllocation.Account(rom,target);return;}
   if(requested!=1&&!retainedEnabled.HasValue)return;bool enabled=changed?requested==1:retainedEnabled.GetValueOrDefault(true);AutomapSectorHookCode.ValidateLayout(target);
   var installed=AutomapLiveMigration.Convert(rom,target,free,enabled);if(modeChanged)installed=AutomapSectorAllocation.UpdateFloorMode(target,mode!=0);
   rom.Budget.EngineAllocated+=installed.AllocatedBytes;
  }
 }
}


