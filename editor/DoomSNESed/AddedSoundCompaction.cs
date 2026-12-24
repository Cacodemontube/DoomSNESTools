using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 internal sealed class AddedSoundPackingState {internal StorageSummary Budget;internal Section[] Remaining;internal EngineBlob[] EngineBlocks;internal Dictionary<int,int> ReservationAddresses;}
 // Transactional bridge: compact the plain native graph with explicit virtual
 // reservation nodes, then reinstall and seal the expanded sound catalog.
 internal static class AddedSoundCompaction {
  internal static bool TryCommit(Rom source,byte[] expanded,out byte[] packed,Action<string> trace,IEnumerable<Section> additionalFree,List<Section> reusableFree,ActorBehaviorState refireReplacement){
   AddedSoundPackingState state;if(!TryPackDetailed(source,expanded,out packed,out state,trace,additionalFree,refireReplacement)){if(source.Budget!=null&&state!=null)source.Budget.EnginePackingError=state.Budget.EnginePackingError;return false;}
   var callerReservations=source.EngineBlocks.Where(b=>b.Kind==EngineStorage.ReservationKind).ToArray();foreach(var reservation in callerReservations)reservation.InitialAddress=state.ReservationAddresses[reservation.InitialAddress];
   source.EngineBlocks.Clear();source.EngineBlocks.AddRange(state.EngineBlocks.Where(b=>b.Kind!=EngineStorage.ReservationKind));source.EngineBlocks.AddRange(callerReservations);source.Budget=state.Budget;
   if(reusableFree!=null){reusableFree.Clear();reusableFree.AddRange(state.Remaining.Select(s=>new Section{Start=s.Start,Size=s.Size}));}return true;
  }
  internal static bool TryPack(Rom source,byte[] expanded,out byte[] packed,Action<string> trace=null){
   AddedSoundPackingState state;return TryPackDetailed(source,expanded,out packed,out state,trace);
  }
  internal static bool TryPackDetailed(Rom source,byte[] expanded,out byte[] packed,out AddedSoundPackingState state,Action<string> trace=null,IEnumerable<Section> additionalFree=null,ActorBehaviorState refireReplacement=null){
   Bin.Require(source!=null&&expanded!=null&&expanded.Length==0x400000,"Stage a complete expanded ROM before packing added sounds.");
   var original=AddedSoundCatalog.Find(source.Bytes)==null?Rom.Stage(source,source.Bytes):AddedSoundSource.Open(source).Normalized;var staged=AddedSoundSource.Open(Rom.Stage(source,expanded));CopyContext(source,original);
   return TryPackNativeDetailed(original,staged.Normalized.Bytes,staged.Sounds,out packed,out state,trace,staged.Free.Concat(additionalFree??Enumerable.Empty<Section>()),refireReplacement,staged.Music,staged.CompactTables);
  }
  internal static void CopyContext(Rom source,Rom destination){foreach(var field in typeof(Project).GetFields())field.SetValue(destination.Project,field.GetValue(source.Project));destination.CustomSpriteColumnsPending=source.CustomSpriteColumnsPending;destination.EngineBlocks.Clear();destination.EngineBlocks.AddRange(source.EngineBlocks.Select(b=>b.Snapshot()));var json=ProjectJson.Create();destination.Budget=source.Budget==null?new StorageSummary():json.Deserialize<StorageSummary>(json.Serialize(source.Budget));}
  internal static bool TryPackNativeDetailed(Rom source,byte[] expanded,IEnumerable<AddedSoundDraft> entries,out byte[] packed,out AddedSoundPackingState state,Action<string> trace=null,IEnumerable<Section> additionalFree=null,ActorBehaviorState refireReplacement=null,IDictionary<int,List<ApuBlock>> finalMusic=null,bool compactTables=false){
   state=null;packed=null;Bin.Require(source!=null&&expanded!=null&&expanded.Length==0x400000&&entries!=null,"Stage native audio and added sounds before packing.");Bin.Require(AddedSoundCatalog.Find(source.Bytes)==null,"Normalize the source catalog before packing edited audio.");
   var nativeTarget=Rom.Stage(source,expanded);Bin.Require(AddedSoundCatalog.Find(expanded)==null,"Normalize the target catalog before packing edited audio.");var sounds=entries.ToArray();var expected=AddedSoundModules.Prepare(nativeTarget,sounds,finalMusic);
   var plain=Rom.Stage(source,source.Bytes);CopyContext(source,plain);var callerReservations=plain.EngineBlocks.Where(b=>b.Kind==EngineStorage.ReservationKind).Select(b=>new{Original=b.InitialAddress,Blob=b}).ToArray();
   var sizes=AddedSoundImage.ReservationSizes(nativeTarget,sounds,finalMusic,compactTables).ToList();
   var reservations=new List<EngineBlob>();int virtualAddress=0x400000;foreach(int size in sizes){var node=new EngineBlob{InitialAddress=virtualAddress,RequiredBank=-1,Kind=EngineStorage.ReservationKind,Data=Enumerable.Repeat((byte)255,size).ToArray(),Pointers=new int[0]};virtualAddress+=65536;plain.EngineBlocks.Add(node);reservations.Add(node);}
   var free=new List<Section>();byte[] compact;if(!RomCompactor.TryCompactWithDiagnostics(plain,expanded,out compact,trace,additionalFree,free,refireReplacement)){state=new AddedSoundPackingState{Budget=plain.Budget};return false;}
   free.AddRange(reservations.Select(b=>new Section{Start=b.InitialAddress,Size=b.Data.Length}));
   var destination=Rom.Stage(source,compact);var result=AddedSoundImage.Build(destination,sounds,free,finalMusic,compactTables);for(int module=0;module<48;module++)Bin.Require(AudioRom.Module(result.Image,module).SequenceEqual(expected[module].FinalRam),"Packed edited audio changed module "+module);
   int sampleBytes=AddedSoundCatalog.Find(result.Image).Sounds.GroupBy(s=>s.Address).Sum(g=>g.First().Length);var budget=plain.Budget;budget.EngineAllocated-=sizes.Sum();budget.Sounds+=sampleBytes-budget.AddedSoundSamples;budget.Music+=result.StoredBytes-sampleBytes-budget.AddedSoundMusic;budget.AddedSoundSamples=sampleBytes;budget.AddedSoundMusic=result.StoredBytes-sampleBytes;budget.LowerBanksPacked=true;budget.ReusableFree=result.Remaining.Sum(s=>s.Size);budget.Capacity=budget.Maps+budget.Graphics+budget.Music+budget.Sounds+budget.EngineAllocated+budget.ReusableFree;budget.EnginePackingError=null;
   state=new AddedSoundPackingState{Budget=budget,Remaining=result.Remaining,EngineBlocks=EngineStorage.Owned(result.Image).Concat(plain.EngineBlocks.Where(b=>b.Kind==EngineStorage.ReservationKind&&!reservations.Contains(b))).Select(b=>b.Snapshot()).ToArray(),ReservationAddresses=callerReservations.ToDictionary(b=>b.Original,b=>b.Blob.InitialAddress)};
   packed=result.Image;return true;
  }
 }
}
