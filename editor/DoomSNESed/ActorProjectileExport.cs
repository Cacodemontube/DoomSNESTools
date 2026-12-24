using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal static class ActorProjectileExport {
  internal static bool Changed(Rom rom){var values=rom.Project.ActorDraft==null?null:rom.Project.ActorDraft.Projectiles;return values!=null&&!values.SequenceEqual(ActorProjectileState.FromSource(rom.Bytes));}
  internal static void Apply(Rom rom,byte[] target,List<Section> free){if(!Changed(rom))return;var choices=ActorProjectileState.Matrix(rom.Project.ActorDraft.Projectiles);var original=EnemyProjectileQueueSettings.Original(target);for(int e=0;e<9;e++)for(int c=0;c<4;c++)choices[e+6,c]=original[e,c];ApplyChoices(rom,target,free,choices);}
  internal static void ApplyChoices(Rom rom,byte[] target,List<Section> free,int[,] choices){
   int size=ActorProjectileOwnedFormat.Build(0x1f0010,choices).Length;var owner=ActorProjectileOwnedFormat.Find(target);var legacy=owner==null?EngineStorage.Owned(target).Where(b=>b.Kind==EngineStorage.EnemyProjectileQueueKind).ToArray():new EngineBlob[0];if(owner==null&&legacy.Length==0)EnemyProjectileQueueProgramCode.VerifyBaseline(target);
   bool reuse=owner!=null&&owner.Data.Length>=size;
   if(!reuse){foreach(var old in legacy.Concat(owner==null?Enumerable.Empty<EngineBlob>():new[]{owner})){Array.Clear(target,old.InitialAddress,old.Data.Length);free.Add(new Section{Start=old.InitialAddress,Size=old.Data.Length});}Buffer.BlockCopy(EnemyProjectileQueueCode.Native,0,target,EnemyProjectileQueueCode.Hook,EnemyProjectileQueueCode.Native.Length);rom.EngineBlocks.RemoveAll(b=>b.Kind==ActorProjectileOwnedFormat.Kind||b.Kind==EngineStorage.EnemyProjectileQueueKind);
    if(!free.Any(s=>(s.Start>>16)==31&&s.Start+s.Size<=0x200000&&s.Size>=size)){bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,new[]{size},new[]{31}),"Actor projectile selector needs "+size+" bytes in bank5F. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}}
   }
   int address;if(reuse)address=owner.InitialAddress;else{var span=free.Where(s=>(s.Start>>16)==31&&s.Start+s.Size<=0x200000&&s.Size>=size).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Actor projectile selector does not fit its native ROM bank.");address=span.Start;span.Start+=size;span.Size-=size;}
   if(reuse&&owner.Data.Length>size){Array.Clear(target,address+size,owner.Data.Length-size);free.Add(new Section{Start=address+size,Size=owner.Data.Length-size});}byte[] data=ActorProjectileOwnedFormat.Build(address+16,choices);Buffer.BlockCopy(data,0,target,address,data.Length);byte[] bridge=ActorProjectileQueueCode.Bridge(address+16);Buffer.BlockCopy(bridge,0,target,EnemyProjectileQueueCode.Hook,bridge.Length);rom.EngineBlocks.RemoveAll(b=>b.Kind==ActorProjectileOwnedFormat.Kind||b.Kind==EngineStorage.EnemyProjectileQueueKind);rom.EngineBlocks.Add(ActorProjectileOwnedFormat.Find(target));EngineStorage.AccountRetained(rom,target);
  }
 }
}
