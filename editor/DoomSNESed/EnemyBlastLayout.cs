using System;
using System.Collections.Generic;
using System.Linq;
namespace DoomSNESed {
 // Finalize a graph whose destination ranges the caller has reserved. Read
 // source ownership before writing; swaps and partial source overlap are safe.
 public static class EnemyBlastLayout {
  sealed class Placement {public int Old,Address,Size;}
  public static void Repack(byte[] rom,int blastAddress,int boostAddress=-1,int rewardAddress=-1,int attractionAddress=-1,ISet<int> movedEngine=null){
   var blast=EnemyBlastAllocation.Find(rom);Bin.Require(blast!=null,"Missing owned enemy BFG allocation.");var owned=EngineStorage.Owned(rom);
   var placements=new List<Placement>{new Placement{Old=blast.Address,Address=blastAddress,Size=blast.AllocatedSize}};
   var boost=PlayerBoostAllocation.Find(rom);Bin.Require((blast.BoostPayload!=0)==(boost!=null)&& (boost==null||boost.PayloadAddress==blast.BoostPayload),"Enemy BFG boost dependencies differ.");
   EngineBlob reward=null,attraction=null;
   if(boost!=null){
    if(boostAddress<0)boostAddress=boost.Address;reward=owned.SingleOrDefault(v=>v.Kind==EngineStorage.PickupRewardsKind&&v.Pointers.Length>0);
    int frame=Bin.U16(rom,boost.PayloadAddress+PlayerBoostProgramCode.Settings+12);attraction=frame==0?null:owned.SingleOrDefault(v=>v.Kind==EngineStorage.PickupMagnetKind&&v.InitialAddress+16==0x1e0000+frame);
    Bin.Require(frame==0||attraction!=null,"Missing linked attraction dependency.");
    if(reward!=null&&rewardAddress<0)rewardAddress=reward.InitialAddress;if(attraction!=null&&attractionAddress<0)attractionAddress=attraction.InitialAddress;
    Bin.Require((reward!=null)==(rewardAddress>=0)&&(attraction!=null)==(attractionAddress>=0),"Unexpected enemy BFG dependency destination.");
    placements.Add(new Placement{Old=boost.Address,Address=boostAddress,Size=PlayerBoostAllocation.Size});
    if(reward!=null)placements.Add(new Placement{Old=reward.InitialAddress,Address=rewardAddress,Size=reward.Data.Length});
    if(attraction!=null)placements.Add(new Placement{Old=attraction.InitialAddress,Address=attractionAddress,Size=attraction.Data.Length});
   }else Bin.Require(boostAddress<0&&rewardAddress<0&&attractionAddress<0,"Unlinked enemy BFG has no boost dependencies.");
   var replaced=new HashSet<int>(placements.Select(v=>v.Old));var others=owned.Where(v=>!replaced.Contains(v.InitialAddress)).Select(v=>new Placement{Address=v.InitialAddress,Size=v.Data.Length}).ToList();
   var sector=AutomapSectorAllocation.Find(rom);if(sector!=null){others.Add(new Placement{Address=sector.Address,Size=sector.CodeSize});others.AddRange(sector.Geometry.Select(g=>new Placement{Address=g.Address,Size=g.Size}));}
   Bin.Require((blastAddress&1)==0,"Enemy BFG code must be word aligned.");
   foreach(var p in placements){Bin.Require(p.Address>=0x1e0000&&p.Address+p.Size<=0x1f0000,"Enemy BFG dependency exceeds native bank5e.");foreach(var other in placements.Where(v=>v!=p).Concat(others.Where(v=>movedEngine==null||!movedEngine.Contains(v.Address))))Bin.Require(p.Address+p.Size<=other.Address||p.Address>=other.Address+other.Size,"Enemy BFG dependency destinations overlap.");}
   var staged=EnemyBlastAllocation.DetachedImage(rom);
   if(boost!=null)PlayerBoostLayout.Repack(staged,boostAddress,rewardAddress,attractionAddress,movedEngine);
   foreach(var old in placements)for(int i=old.Old;i<old.Old+old.Size;i++)if(!placements.Any(p=>i>=p.Address&&i<p.Address+p.Size))staged[i]=255;
   EnemyBlastAllocation.WriteReserved(staged,blastAddress,boost==null?0:boostAddress+16,blast.Policy,blast.ActorPolicy,blast.AllProjectiles,blast.PlayerRetirement,blast.TrackAll);
   var check=EnemyBlastAllocation.Read(staged,blastAddress);Bin.Require(check.BoostPayload==(boost==null?0:boostAddress+16),"Repacked enemy BFG link differs.");
   Buffer.BlockCopy(staged,0,rom,0,rom.Length);
  }
 }
}
