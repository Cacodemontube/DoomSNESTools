using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal static class ActorDraftExport {
  static bool Fits(IEnumerable<Section> free,IEnumerable<int> sizes){var spans=free.Where(s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000).Select(s=>s.Size).ToList();foreach(int size in sizes.OrderByDescending(n=>n)){int index=spans.FindIndex(n=>n>=size);if(index<0)return false;spans[index]-=size;}return true;}
  static int Take(List<Section> free,int size){var span=free.Where(s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Size>=size).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Added actors need "+size+" bytes in bank5F. Free map/assets space or enable asset compaction.");int address=span.Start;span.Start+=size;span.Size-=size;return address;}
  static int NativeProfile(byte[] rom,byte[] table){foreach(int pointer in new[]{0x9b8f,0x9bcf,0x9c0f,0x9c4f})if(Bin.Slice(rom,pointer&32767,64).SequenceEqual(table))return pointer;return -1;}
  internal static void Apply(Rom rom,byte[] target,List<Section> free,AdditionalPickupDefinition[] requestedPickups=null){
   var draft=rom.Project.ActorDraft;var prior=ActorModule.Find(target);var previousPickups=prior==null?new AdditionalPickupDefinition[0]:prior.Pickups;var pickups=requestedPickups??previousPickups;bool pickupChanges=ProjectJson.Create().Serialize(pickups)!=ProjectJson.Create().Serialize(previousPickups);if(!rom.ActorDraftChanged()&&!pickupChanges&&(prior==null?0:prior.ActorCount)==draft.Actors.Count)return;var definitions=draft.Definitions();int soundCount=SoundChoiceCatalog.For(rom.Bytes,rom.Project.Audio.Added).Count;
   var old=ActorModule.Find(target);var vectors=ActorMovementAllocation.Find(target);var ledge=ActorLedgeOwnedFormat.Graph(target);int[] ledgeTypes=ledge==null?null:ActorLedgeExport.Types(ActorLedgeLayout.Validate(ledge),definitions);int ledgeSize=ledge==null?0:ActorLedgeOwnedFormat.Build((ledge.LedgePayload&0xff0000)+16,ledgeTypes).Length;
   int moduleBytes=definitions.Length+pickups.Length==0?0:ActorModule.Build(target,0x1f0000,definitions,draft.SpriteCount,soundCount,pickups).Length;
   bool independent=definitions.Length>0&&(target[EnemyEngine.MovementBankOperand]==0x5f||draft.Actors.Any(a=>NativeProfile(target,a.Movement)<0));
   int vectorBytes=independent?48+64*definitions.Length:0;
   var sizes=new List<int>();if(moduleBytes>0&&(old==null||old.Length<moduleBytes))sizes.Add(moduleBytes);if(vectorBytes>0&&(vectors==null||vectors.Length<vectorBytes))sizes.Add(vectorBytes);if(independent&&target[EnemyEngine.MovementBankOperand]==0)sizes.Add(592);
   int[] requestSizes=sizes.Concat(ledge!=null&&ledgeSize>ledge.Ledge.Length?new[]{ledgeSize}:new int[0]).ToArray(),requestBanks=Enumerable.Repeat(31,sizes.Count).Concat(ledge!=null&&ledgeSize>ledge.Ledge.Length?new[]{ledge.LedgePayload>>16}:new int[0]).ToArray();
   if(EngineStorage.RequiresPacking(rom)||!Fits(free,sizes)||ledge!=null&&ledgeSize>ledge.Ledge.Length){
    bool compact=rom.Project.CompactAssets;rom.Project.CompactAssets=true;try{Bin.Require(EngineBankReservation.TryPack(rom,target,free,requestSizes,requestBanks),"Added actor definitions cannot fit their native bank. "+rom.Budget.EnginePackingError);}finally{rom.Project.CompactAssets=compact;}
    old=ActorModule.Find(target);vectors=ActorMovementAllocation.Find(target);if(ledge!=null)ledge=ActorLedgeOwnedFormat.Graph(target);
   }
   int ledgeAddress=ledge==null?0:ledge.LedgePayload-16;if(ledge!=null&&ledgeSize>ledge.Ledge.Length){var span=free.Where(s=>(s.Start>>16)==(ledge.LedgePayload>>16)&&s.Start+s.Size<=((ledge.LedgePayload>>16)+1)*65536&&s.Size>=ledgeSize).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Updated actor ledge permissions do not fit.");ledgeAddress=span.Start;span.Start+=ledgeSize;span.Size-=ledgeSize;}
   int previousObjects=old==null?ActorObjectTables.NativeObjects:old.Objects;
   // Original species must keep their own valid vectors when the global bank
   // changes for a custom added-actor speed.
   if(independent&&target[EnemyEngine.MovementBankOperand]==0){var tables=EnemyEngine.Enemies.SelectMany(e=>Bin.Slice(target,EnemyEngine.MovementTable(target,Bin.U16(target,e.Address+2)),64)).ToArray();EngineStorage.Allocate(rom,target,free,tables,EngineStorage.MovementKind,31,EnemyEngine.Enemies.Select(e=>e.Address+2).ToArray());}
   int actorAddress=moduleBytes==0?0:old!=null&&old.Length>=moduleBytes?old.Address:Take(free,moduleBytes);
   int vectorAddress=vectorBytes==0?0:vectors!=null&&vectors.Length>=vectorBytes?vectors.Address:Take(free,vectorBytes);
   if(moduleBytes>0){
    for(int i=0;i<definitions.Length;i++)Bin.W16(definitions[i].Program.Bytes,2,independent?vectorAddress+48+i*64:NativeProfile(target,draft.Actors[i].Movement));
    byte[] data=ActorModule.Build(target,actorAddress,definitions,draft.SpriteCount,soundCount,pickups);Buffer.BlockCopy(data,0,target,actorAddress,data.Length);ActorObjectTables.Point(target,actorAddress);
    if(independent){data=ActorMovementFormat.Build(actorAddress,draft.Actors.Select(a=>(byte[])a.Movement.Clone()).ToArray());Buffer.BlockCopy(data,0,target,vectorAddress,data.Length);}
   }else ActorObjectTables.RestoreNative(target);
   if(old!=null){if(old.Address!=actorAddress){Array.Clear(target,old.Address,old.Length);free.Add(new Section{Start=old.Address,Size=old.Length});}else if(old.Length>moduleBytes){Array.Clear(target,old.Address+moduleBytes,old.Length-moduleBytes);free.Add(new Section{Start=old.Address+moduleBytes,Size=old.Length-moduleBytes});}}
   if(vectors!=null){if(vectors.Address!=vectorAddress){Array.Clear(target,vectors.Address,vectors.Length);free.Add(new Section{Start=vectors.Address,Size=vectors.Length});}else if(vectors.Length>vectorBytes){Array.Clear(target,vectors.Address+vectorBytes,vectors.Length-vectorBytes);free.Add(new Section{Start=vectors.Address+vectorBytes,Size=vectors.Length-vectorBytes});}}
   if(ledge!=null)ActorLedgeExport.WriteExisting(rom,target,free,ledge,ledgeAddress,ledgeTypes);
   RendererAllocation.RetargetObjects(target,previousObjects);
   rom.EngineBlocks.RemoveAll(b=>b.Kind==ActorObjectTables.Kind||b.Kind==ActorMovementFormat.Kind);
   if(moduleBytes>0){var actors=ActorModule.Find(target);rom.EngineBlocks.Add(ActorModule.Blob(target,actors));if(independent)rom.EngineBlocks.Add(ActorMovementAllocation.Blob(target,ActorMovementAllocation.Find(target)));
    foreach(var jump in EngineStorage.Owned(target).Where(b=>b.Kind==EngineStorage.JumpKind)){int p=jump.InitialAddress+16;byte[] payload=Bin.Slice(target,p,PlayerJumpProgramCode.Size);byte[] upgraded=EngineStorage.Wrap(PlayerJumpGravityFormat.Build(p,PlayerJumpGravityFormat.ReadPayload(payload,p),PlayerJumpGravityFormat.EnabledPayload(payload,p),true),EngineStorage.JumpKind,31);Buffer.BlockCopy(upgraded,0,target,jump.InitialAddress,upgraded.Length);rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.JumpKind);}
   }
   EngineStorage.AccountRetained(rom,target);
  }
 }
}



