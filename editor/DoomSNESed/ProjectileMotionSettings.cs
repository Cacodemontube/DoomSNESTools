using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal static class ProjectileMotionSettings {
  static bool Fits(Section span){return span.Start>=0x10000&&span.Start<=0x200000-ProjectileMotionAllocation.Size&&span.Size>=ProjectileMotionAllocation.Size&&(span.Start&65535)+ProjectileMotionAllocation.Size<=65536;}
  internal static void Apply(Rom rom,byte[] target,List<Section> free){
   var renderer=RendererAllocation.Find(target);if(renderer==null)return;var owner=ProjectileMotionAllocation.Find(target);
   if(owner==null&&renderer.Enabled){
    if(!free.Any(Fits)){
     bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;
     try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{ProjectileMotionAllocation.Size},new[]{31}),"High-resolution projectile movement needs "+ProjectileMotionAllocation.Size+" bytes of native ROM space. Free map or asset space. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}
    }
    var span=free.Where(Fits).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"High-resolution projectile movement does not fit in the remaining native ROM space.");int address=span.Start;
    // This span came from the allocator; earlier stages may use zero fill.
    for(int p=address;p<address+ProjectileMotionAllocation.Size;p++)target[p]=255;
    owner=ProjectileMotionAllocation.Install(target,address);span.Start+=ProjectileMotionAllocation.Size;span.Size-=ProjectileMotionAllocation.Size;
   }
   if(owner!=null){rom.EngineBlocks.RemoveAll(b=>b.Kind==ProjectileMotionAllocation.Kind);rom.EngineBlocks.Add(owner.Blob());EngineStorage.AccountRetained(rom,target);}
  }
 }
}
