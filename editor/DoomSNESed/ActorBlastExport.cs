using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal static class ActorBlastExport {
  static bool Fits(Section s,int size){int address=(s.Start+1)&~1;return address>=0x1e0000&&address<=0x1f0000-size&&address+size<=s.Start+s.Size;}
  static void Merge(List<Section> free){var sorted=free.Where(s=>s.Size>0).OrderBy(s=>s.Start).ToArray();free.Clear();foreach(var span in sorted){var last=free.LastOrDefault();if(last!=null&&last.Start+last.Size==span.Start&&(last.Start>>16)==(span.Start>>16))last.Size+=span.Size;else free.Add(new Section{Start=span.Start,Size=span.Size});}}
  static bool Needed(byte[] target){
   var actors=ActorModule.Find(target);if(actors==null)return false;var choices=ActorProjectileState.FromSource(target);int bfg=EnemyAttacks.Definition((int)EnemyAttack.BFG);
   for(int i=0;i<actors.Actors.Length;i++)foreach(var call in ActorAttackProgram.Calls(target,actors.Actors[i].Program))foreach(int offset in new[]{call.Primary,call.Secondary})if(offset>=0){int carrier=Array.IndexOf(EnemyAttacks.CarrierActions,Bin.U16(actors.Actors[i].Program.Bytes,offset));if(carrier>=0&&choices[(70+i)*4+carrier]==bfg)return true;}return false;
  }
  static bool ProjectilePolicyNeeded(byte[] target,ActorBehaviorState state){
   // Only actors with selective relationships and a queued projectile need
   // launch ownership. Hitscan-only friends and docile actors do not.
   Func<int,bool> selective=type=>state.Modes[type]==2;
   foreach(var enemy in EnemyEngine.Enemies)if(selective(6+enemy.Index))foreach(var call in EnemyAttacks.Calls(target,enemy))foreach(int offset in new[]{call.Primary,call.Secondary})if(offset>=0&&Array.IndexOf(EnemyAttacks.CarrierActions,Bin.U16(target,offset))>=0)return true;
   var actors=ActorModule.Find(target);if(actors!=null)for(int i=0;i<actors.Actors.Length;i++)if(selective(70+i))foreach(var call in ActorAttackProgram.Calls(target,actors.Actors[i].Program))foreach(int offset in new[]{call.Primary,call.Secondary})if(offset>=0&&Array.IndexOf(EnemyAttacks.CarrierActions,Bin.U16(actors.Actors[i].Program.Bytes,offset))>=0)return true;
   return false;
  }
  internal static void Apply(Rom rom,byte[] target,List<Section> free){
   var owned=EnemyBlastAllocation.Find(target);var state=ActorBehaviorState.FromSource(target);bool trackAll=PlayerDamageEffectsSettings.Entries(rom.Project.Engine,rom.Bytes).Any(e=>e.Definition<256);bool general=trackAll||ProjectilePolicyNeeded(target,state);if((owned==null||owned.ActorPolicy==null)&&!general&&!Needed(target))return;
   // Behavior export has already applied both original species property edits
   // and added actor edits. Snapshot the installed result, not a stale draft.
   var policy=new ActorBlastPolicy(state);bool allProjectiles=general||owned!=null&&owned.AllProjectiles;bool playerRetirement=allProjectiles;
   if(owned!=null&&owned.ActorPolicy!=null&&owned.AllProjectiles==allProjectiles&&owned.PlayerRetirement==playerRetirement&&owned.TrackAll==trackAll&&policy.Data().SequenceEqual(owned.ActorPolicy.Data()))return;
   int size=allProjectiles?ActorProjectileModule.Build(0x1e0000,0,policy,playerRetirement,trackAll).Data.Length:ActorBlastModule.Build(0x1e0000,0,policy).Data.Length;
   if(owned!=null&&size<=owned.AllocatedSize){
    int oldSize=owned.AllocatedSize;EnemyBlastAllocation.WriteReserved(target,owned.Address,owned.BoostPayload,null,policy,allProjectiles,playerRetirement,trackAll);
    if(size<oldSize){for(int i=owned.Address+size;i<owned.Address+oldSize;i++)target[i]=255;free.Add(new Section{Start=owned.Address+size,Size=oldSize-size});Merge(free);}
   }else{
    if(owned!=null){var detached=EnemyBlastAllocation.DetachedImage(target);Buffer.BlockCopy(detached,0,target,0,target.Length);for(int i=owned.Address;i<owned.Address+owned.AllocatedSize;i++)target[i]=255;free.Add(new Section{Start=owned.Address,Size=owned.AllocatedSize});}Merge(free);rom.EngineBlocks.RemoveAll(b=>b.Kind==EnemyBlastAllocation.Kind);
    if(!free.Any(s=>Fits(s,size))){bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{size+1}),"Enemy projectile targeting needs "+size+" bytes in bank5E. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}}
    var span=free.Where(s=>Fits(s,size)).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Enemy projectile targeting does not fit bank5E. Free map or asset space.");int address=(span.Start+1)&~1,used=address+size-span.Start;span.Start+=used;span.Size-=used;
    // The allocator owns this explicit free span; other export stages may
    // clear reclaimed storage to zero instead of the native FF fill byte.
    for(int i=address;i<address+size;i++)target[i]=255;
    if(allProjectiles)EnemyBlastAllocation.InstallWithProjectilePolicy(target,address,policy,playerRetirement,trackAll);else EnemyBlastAllocation.InstallWithActorPolicy(target,address,policy);
   }
   rom.EngineBlocks.RemoveAll(b=>b.Kind==EnemyBlastAllocation.Kind);rom.EngineBlocks.Add(EnemyBlastAllocation.Find(target).Blob());EngineStorage.AccountRetained(rom,target);
  }
 }
}
