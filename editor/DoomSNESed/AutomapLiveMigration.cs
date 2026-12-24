using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Transactional installation/upgrade for automatic sector-color exports.
 // Only canonically validated old owners are reclaimed. Native map geometry,
 // media and unrelated engine allocations remain the asset packer's authority.
 internal static class AutomapLiveMigration {
  static List<Section> Merge(IEnumerable<Section> input){
   var split=new List<Section>();foreach(var s in input){Bin.Require(s!=null&&s.Start>=0&&s.Size>=0&&s.Start<=0x400000-s.Size,"Invalid automap migration free span.");int p=s.Start,end=p+s.Size;while(p<end){int size=Math.Min(end-p,65536-(p&65535));split.Add(new Section{Start=p,Size=size});p+=size;}}
   var result=new List<Section>();foreach(var s in split.OrderBy(s=>s.Start)){var last=result.LastOrDefault();if(last!=null&&(last.Start>>16)==(s.Start>>16)&&s.Start<=last.Start+last.Size)last.Size=Math.Max(last.Start+last.Size,s.Start+s.Size)-last.Start;else result.Add(s);}return result;
  }
  static Section Slot(List<Section> free,int size){return free.Where(s=>s.Start>=0x1e0000&&s.Start+s.Size<=0x1f0000&&s.Size>=size).OrderBy(s=>s.Size).FirstOrDefault();}
  internal static AutomapSectorAllocation Convert(Rom source,byte[] target,List<Section> free,bool enabled){
   Bin.Require(source!=null&&target!=null&&(target.Length==0x200000||target.Length==0x400000)&&free!=null,"Invalid automap migration target.");
   var staged=(byte[])target.Clone();var available=Merge(free);var old=AutomapSectorAllocation.Find(staged);var renderer=RendererAllocation.Find(staged);int workspace=renderer!=null&&renderer.Enabled?RendererWorkspaceLayout.HighDetailSessionPrototype.Floors:AutomapSectorWorkspace.Floors;
   if(old!=null&&old.Live&&old.LiveVersion==5){if(old.Workspace!=workspace)AutomapSectorAllocation.UpdateWorkspace(staged,workspace);if(old.Enabled!=enabled)AutomapSectorAllocation.UpdateEnabled(staged,enabled);var retained=AutomapSectorAllocation.Find(staged);Buffer.BlockCopy(staged,0,target,0,target.Length);return retained;}
   if(old!=null){
    AutomapSectorAllocation.ValidateReclaim(staged,old);if(old.Live&&FrameTimingProtection.Find(staged)==null)Buffer.BlockCopy(AutomapFrameTimingGuard.Native,0,staged,AutomapFrameTimingGuard.Hook,AutomapFrameTimingGuard.Native.Length);Buffer.BlockCopy(AutomapSectorHookCode.Native,0,staged,AutomapSectorHookCode.Hook,AutomapSectorHookCode.Native.Length);
    available.Add(new Section{Start=old.Address,Size=old.CodeSize});Array.Clear(staged,old.Address,16);
    foreach(var g in old.Geometry){available.Add(new Section{Start=g.Address,Size=g.Size});Array.Clear(staged,g.Address,16);}available=Merge(available);
   }
   AutomapSectorHookCode.ValidateLayout(staged);
   var savedBudget=ProjectJson.Create().Deserialize<StorageSummary>(ProjectJson.Create().Serialize(source.Budget));var savedBlocks=source.EngineBlocks.Select(b=>b.Snapshot()).ToArray();bool committed=false;
   try{
    int size=AutomapSectorAllocation.LiveSize;var span=Slot(available,size);
    if(span==null){
     bool packed=EngineBankReservation.TryPack(source,staged,available,new[]{size},new[]{30});
     if(!packed&&source.Project.RetailAssets&&source.Project.CompactAssets){
      var expanded=Enumerable.Repeat((byte)255,0x400000).ToArray();Buffer.BlockCopy(staged,0,expanded,0,staged.Length);var spans=available.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();if(staged.Length<expanded.Length)spans.Add(new Section{Start=staged.Length,Size=expanded.Length-staged.Length});
      packed=RendererSettings.TryPackWithReencodedArtwork(source,expanded,spans,new[]{size},new[]{30});
      if(packed){Buffer.BlockCopy(expanded,0,staged,0,staged.Length);available=spans.Where(s=>s.Start+s.Size<=staged.Length).ToList();}
     }
     Bin.Require(packed,"Discovery-aware sector colors need "+size+" native ROM bytes. No maps were removed. "+source.Budget.EnginePackingError);available=Merge(available);span=Slot(available,size);
    }
    Bin.Require(span!=null,"Native packer did not return the automap reservation.");int address=span.Start;span.Start+=size;span.Size-=size;
    var installed=AutomapSectorAllocation.InstallLive(staged,address,enabled,workspace);available=Merge(available);
    Bin.Require(!available.Any(s=>s.Start<address+size&&s.Start+s.Size>address),"Migration returned live code as reusable space.");
    Buffer.BlockCopy(staged,0,target,0,target.Length);free.Clear();free.AddRange(available);committed=true;return installed;
   }finally{if(!committed){source.Budget=savedBudget;source.EngineBlocks.Clear();source.EngineBlocks.AddRange(savedBlocks);}}
  }
 }
}
