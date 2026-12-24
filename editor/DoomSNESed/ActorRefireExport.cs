using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal static class ActorRefireExport {
  internal static bool DraftNeeds(Rom rom){var draft=rom.Project.ActorDraft;return draft!=null&&draft.Actors.Any(a=>ActorAttackProgram.RefireOperands(rom.Bytes,a.Program).Count>0);}
  internal static void Apply(Rom rom,byte[] target,List<Section> free){
   var actors=ActorModule.Find(target);if(actors==null||!actors.Actors.Any(a=>ActorAttackProgram.RefireOperands(target,a.Program).Count>0))return;
   if(ActorRefireOwnedFormat.Find(target)!=null)return;
   var behavior=ActorBehaviorOwnedFormat.Find(target);Bin.Require(behavior!=null,"Conditional actor attacks require general behavior ownership.");ActorRefireTargetQueueCode.Verify(target);
   var state=ActorBehaviorState.FromSource(target);int size=ActorRefireOwnedFormat.Build(0x1f0010,state).Length;
   Func<Section,bool> fits=s=>(s.Start>>16)==31&&s.Start+s.Size<=0x200000&&s.Size>=size;
   if(!free.Any(fits)){bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{size},new[]{31}),"Actor refire needs "+size+" bytes in native bank5F. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}}
   var span=free.Where(fits).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Actor refire does not fit its native ROM bank.");int address=span.Start;
   // The allocator owns this exact free extent; normalize retired contents,
   // rather than treating an arbitrary run of blank ROM as available storage.
   for(int p=address;p<address+size;p++)target[p]=255;
   var owner=ActorRefireOwnedFormat.Install(target,address);span.Start+=size;span.Size-=size;
   rom.EngineBlocks.RemoveAll(b=>b.Kind==ActorBehaviorOwnedFormat.Kind||b.Kind==ActorRefireOwnedFormat.Kind);rom.EngineBlocks.Add(ActorBehaviorOwnedFormat.Find(target));rom.EngineBlocks.Add(owner);EngineStorage.AccountRetained(rom,target);
  }
 }
}
