using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Reserve real bank1E space through the media packer before first installation.
 // Temporary reservation nodes emit no hooks and never become ROM allocations.
 internal static class EngineBankReservation {
  public static bool TryPack(Rom rom,byte[] target,List<Section> free,int[] sizes){
   return TryPack(rom,target,free,sizes,Enumerable.Repeat(30,sizes.Length).ToArray());
  }
  public static bool TryPackWorld(Rom rom,byte[] target,List<Section> free,int[] sizes,int[] banks,int[] minimums=null){return TryPackLayout(rom,target,free,sizes,banks,null,null,null,false,true,false,minimums)||TryPackLayout(rom,target,free,sizes,banks,null,null,null,false,true,true,minimums);}
  public static bool TryPack(Rom rom,byte[] target,List<Section> free,int[] sizes,int[] banks,Action<string> trace=null,IEnumerable<Section> reclaimed=null,ActorBehaviorState refireReplacement=null,bool upgradeRenderer=false){return TryPackLayout(rom,target,free,sizes,banks,trace,reclaimed,refireReplacement,upgradeRenderer,false);}
  static bool TryPackLayout(Rom rom,byte[] target,List<Section> free,int[] sizes,int[] banks,Action<string> trace,IEnumerable<Section> reclaimed,ActorBehaviorState refireReplacement,bool upgradeRenderer,bool world,bool reencodeColumns=false,int[] minimums=null){
   Bin.Require(sizes!=null&&banks!=null&&sizes.Length==banks.Length&&banks.All(b=>b>=-1&&b<32),"Invalid engine reservation banks.");Bin.Require(minimums==null||minimums.Length==sizes.Length&&minimums.All(p=>p>=0&&p<0x200000),"Invalid engine reservation address bounds.");
   if(!(rom.Project.RetailAssets||(rom.Project.Engine!=null&&rom.Project.Engine.Values!=null&&rom.Project.Engine.Values.Keys.Any(k=>NativeSystemInfoAllocation.Resolve(k)||NativeCheatAllocation.Resolve(k)))||LineTextAllocation.Needs(rom)||WeaponChordAllocation.Get(rom.Project.Engine,rom.Bytes)||SoloStartAllocation.Get(rom.Project.Engine,rom.Bytes)!=SoloPlayerStart.PlayerOne||rom.Project.CampaignSlots!=null||rom.ActorDraftChanged()||ActorBehaviorExport.Changed(rom)||ActorProjectileExport.Changed(rom)||MapObjectStorage.Needs(rom))||!rom.Project.CompactAssets||(target.Length!=0x200000&&target.Length!=0x400000))return false;
   byte[] staged=Enumerable.Repeat((byte)255,0x400000).ToArray();Buffer.BlockCopy(target,0,staged,0,target.Length);var available=free.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();if(target.Length==0x200000)available.Add(new Section{Start=0x200000,Size=0x200000});int priorNativeFree=free.Where(s=>s.Start<0x200000).Sum(s=>s.Size);var reusableInput=(reclaimed??Enumerable.Empty<Section>()).Concat(free.Where(s=>s.Start>=0&&s.Start+s.Size<=0x200000&&s.Size>0)).ToArray();var blocks=rom.EngineBlocks.Select(b=>b.Snapshot()).ToArray();var budget=ProjectJson.Create().Deserialize<StorageSummary>(ProjectJson.Create().Serialize(rom.Budget));var reservations=new List<EngineBlob>();bool committed=false;string failure=null;
   try{
    for(int i=0;i<sizes.Length;i++){int size=sizes[i];var choices=available.Where(s=>s.Start>=0x200000).ToList();if(!choices.Any(s=>s.Size>=size))return false;byte[] data=Enumerable.Repeat((byte)255,size).ToArray();int used=0,address=GraphicsAssets.Store(staged,data,choices,ref used);var reservation=new EngineBlob{InitialAddress=address,RequiredBank=banks[i],MinimumAddress=minimums==null?0:minimums[i],Kind=EngineStorage.ReservationKind,Data=data,Pointers=new int[0]};rom.EngineBlocks.Add(reservation);reservations.Add(reservation);}
    var reusable=new List<Section>();byte[] packed;if(!RomCompactor.TryCompactWithDiagnostics(rom,staged,out packed,trace,reusableInput,reusable,refireReplacement,upgradeRenderer,world||rom.NativeWorldColumnsRepacked||AutomapOverlay.Blob(staged)!=null||NativeMessageAllocation.Find(staged)!=null||RendererAllocation.Find(staged)!=null||RendererSettings.Get(rom.Project.Engine,staged),reencodeColumns)){failure=rom.Budget.EnginePackingError;return false;}
    // These are explicit unreferenced pool extents, not a scan for blank ROM bytes.
    foreach(var span in reusable)for(int p=span.Start;p<span.Start+span.Size;p++)packed[p]=255;WadConverter.Checksum(packed);
    var retained=EngineStorage.Owned(packed).Where(b=>b.Pointers.Length>0||b.Kind==NativeDemoReservation.Kind||b.Kind==NativeDemoStreams.Kind||b.Kind==NativeProjectileCatalog.Kind).ToArray();int imported=retained.Where(b=>!blocks.Any(old=>old.Kind==b.Kind)).Sum(b=>b.Data.Length);budget.EngineAllocated+=imported;budget.Capacity+=imported;var nextFree=ModifiedRom.Expansion(packed);nextFree.AddRange(reusable);foreach(var reservation in reservations)nextFree.Add(new Section{Start=reservation.InitialAddress,Size=reservation.Data.Length});
    nextFree=nextFree.Where(s=>s.Start>=0&&s.Start+s.Size<=target.Length).ToList();budget.Capacity+=nextFree.Where(s=>s.Start<0x200000).Sum(s=>s.Size)-priorNativeFree;
    Buffer.BlockCopy(packed,0,target,0,packed.Length);for(int i=packed.Length;i<target.Length;i++)target[i]=255;free.Clear();free.AddRange(nextFree);rom.EngineBlocks.Clear();rom.EngineBlocks.AddRange(retained);if(world)rom.NativeWorldColumnsRepacked=true;budget.EnginePackingError=null;committed=true;return true;
   }finally{if(!committed&&!string.IsNullOrEmpty(failure))budget.EnginePackingError=failure;rom.Budget=budget;if(!committed){rom.EngineBlocks.Clear();rom.EngineBlocks.AddRange(blocks);}}
  }
 }
}











