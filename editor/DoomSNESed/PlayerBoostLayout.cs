using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Development finalization for addresses already reserved by a packer. Read
 // every source block before writing, so placement order and swaps are safe.
 public static class PlayerBoostLayout {
  sealed class Block {public int Kind,Address;public byte[] Data;}
  static void Copy(byte[] b,int p,byte[] data){Buffer.BlockCopy(data,0,b,p,data.Length);}
  public static void Repack(byte[] rom,int boostAddress,int rewardAddress=-1,int attractionAddress=-1,ISet<int> movedEngine=null){
   var boost=PlayerBoostAllocation.Find(rom);Bin.Require(boost!=null,"Missing owned boost allocation.");var owned=EngineStorage.Owned(rom);
   var rewards=owned.SingleOrDefault(v=>v.Kind==EngineStorage.PickupRewardsKind&&v.Pointers.Length>0);
   Bin.Require(rewards!=null||Bin.Matches(rom,PickupRewardsCode.Hook,PickupRewardsCode.Native),"Unowned pickup dispatcher in linked layout.");
   int frame=Bin.U16(rom,boost.PayloadAddress+PlayerBoostProgramCode.Settings+12);var attraction=frame==0?null:owned.SingleOrDefault(v=>v.Kind==EngineStorage.PickupMagnetKind&&v.InitialAddress+16==0x1e0000+frame);
   Bin.Require(frame==0||attraction!=null,"Missing indirectly owned attraction allocation.");
   Bin.Require((rewards!=null)==(rewardAddress>=0)&&(attraction!=null)==(attractionAddress>=0),"Linked allocation destinations do not match source dependencies.");
   var blocks=new List<Block>();int newFrame=attraction==null?0:attractionAddress+16,newPickup=attraction==null?0:newFrame+PickupMagnetProgramCode.Collection;
   if(attraction!=null)blocks.Add(new Block{Kind=EngineStorage.PickupMagnetKind,Address=attractionAddress,Data=EngineStorage.Wrap(PickupMagnetProgramCode.Rebase(Bin.Slice(attraction.Data,16,PickupMagnetProgramCode.Size),newFrame),EngineStorage.PickupMagnetKind,30)});
   blocks.Add(new Block{Kind=PlayerBoostAllocation.Kind,Address=boostAddress,Data=EngineStorage.Wrap(PlayerBoostProgramCode.Rebase(Bin.Slice(rom,boost.PayloadAddress,PlayerBoostProgramCode.Size),boostAddress+16,newFrame,newPickup),PlayerBoostAllocation.Kind,30)});
   if(rewards!=null){int rp=rewards.InitialAddress+16;var rows=PickupRewardsCode.Read(rom,rp);int[] caps=Enumerable.Range(0,4).Select(i=>Bin.U16(rom,rp+PickupRewardsCode.Caps+i*2)).ToArray();int version=Bin.U16(rom,rp+PickupRewardsCode.Caps+10),callback=version<3?0:0x1e0000+Bin.U16(rom,rp+PickupRewardsCode.Caps+12);if(callback==boost.PayloadAddress+PlayerBoostProgramCode.Eligibility)callback=boostAddress+16+PlayerBoostProgramCode.Eligibility;else Bin.Require(callback<boost.PayloadAddress||callback>=boost.PayloadAddress+PlayerBoostProgramCode.Size,"Unknown callback into boost allocation.");blocks.Add(new Block{Kind=EngineStorage.PickupRewardsKind,Address=rewardAddress,Data=EngineStorage.Wrap(PickupRewardsCode.Build(rewardAddress+16,rows,caps,version%2==0,callback),EngineStorage.PickupRewardsKind,30)});}
   foreach(var block in blocks){Bin.Require(block.Address>=0x1e0000&&block.Address<=0x1f0000-block.Data.Length,"Linked engine allocation outside bank5e.");foreach(var other in blocks)if(other!=block)Bin.Require(block.Address+block.Data.Length<=other.Address||block.Address>=other.Address+other.Data.Length,"Linked engine allocations overlap.");foreach(var other in owned)if(other!=rewards&&other!=attraction&&(movedEngine==null||!movedEngine.Contains(other.InitialAddress)))Bin.Require(block.Address+block.Data.Length<=other.InitialAddress||block.Address>=other.InitialAddress+other.Data.Length,"Linked allocation overlaps another engine allocation.");}
   var staged=PlayerBoostHooks.NativeHooks(rom,boost.PayloadAddress);foreach(var block in blocks)Copy(staged,block.Address,block.Data);
   if(attraction!=null){Copy(staged,PickupMagnetFrameCode.Hook-9,PickupMagnetFrameCode.Bridge(newFrame));Copy(staged,PickupMagnetCollectCode.Hook,PickupMagnetCollectCode.Bridge(newPickup));}
   if(rewards!=null)Copy(staged,PickupRewardsCode.Hook,PickupRewardsCode.Bridge(rewardAddress+16));
   PlayerBoostHooks.Install(staged,boostAddress+16);PlayerBoostAllocation.Read(staged,boostAddress);if(rewards!=null)PickupRewardsCode.Read(staged,rewardAddress+16);if(attraction!=null)PickupMagnetProgramCode.Read(staged,newFrame);Buffer.BlockCopy(staged,0,rom,0,rom.Length);
  }
 }
}
