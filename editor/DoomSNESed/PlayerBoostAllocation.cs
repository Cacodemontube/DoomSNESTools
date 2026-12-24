using System;
namespace DoomSNESed {
 // Shared boost ownership/layout boundary for import, export and compaction.
 // Callers reserve/reclaim ROM space before installing a validated allocation.
 public sealed class PlayerBoostAllocation {
  public const int Kind=13,Size=PlayerBoostProgramCode.Size+16;
  public int Address{get;private set;}
  public int PayloadAddress{get{return Address+16;}}
  public PlayerBoostConfig Config{get;private set;}
  static void Copy(byte[] b,int p,byte[] part){Buffer.BlockCopy(part,0,b,p,part.Length);}
  static void CheckSpace(byte[] rom,int address){
   foreach(var other in EngineStorage.Owned(rom))Bin.Require(address+Size<=other.InitialAddress||address>=other.InitialAddress+other.Data.Length,"Boost allocation overlaps owned engine data.");
  }
  public static PlayerBoostAllocation Read(byte[] rom,int address){
   Bin.Require(rom!=null&&address>=0x1e0000&&address<=0x1f0000-Size&&address<=rom.Length-Size,"Boost allocation outside bank5e.");
   byte[] validated=EnemyBlastAllocation.LegacyBoostImage(rom,address+16);
   var config=PlayerBoostProgramCode.Read(validated,address+16);byte[] payload=Bin.Slice(validated,address+16,PlayerBoostProgramCode.Size),wrapped=EngineStorage.Wrap(payload,Kind,30);
   Bin.Require(Bin.Matches(validated,address,wrapped),"Invalid boost allocation ownership header.");PlayerBoostHooks.ValidateInstalled(validated,address+16);
   return new PlayerBoostAllocation{Address=address,Config=config};
  }
  public static PlayerBoostAllocation Find(byte[] rom){
   if(rom==null||rom.Length<0x200000||rom[PickupMagnetFrameCode.Hook]!=0xf0||rom[PickupMagnetFrameCode.Hook+3]!=0xa8||rom[PickupMagnetFrameCode.Hook+4]!=0x5e)return null;
   int payload=0x1e0000+Bin.U16(rom,PickupMagnetFrameCode.Hook+1),address=payload-16;
   if(address<0x1e0000||address>0x1f0000-Size)return null;
   if(Bin.Matches(rom,payload+PlayerBoostProgramCode.Settings,System.Text.Encoding.ASCII.GetBytes("DSTBST01"))||Bin.Matches(rom,address,System.Text.Encoding.ASCII.GetBytes("DSTENG01"))&&Bin.U16(rom,address+8)==Kind)return Read(rom,address);
   return null;
  }
  public static PlayerBoostAllocation Install(byte[] rom,int address,PlayerBoostConfig config,int attractionFrame=0,int attractionPickup=0){
   Bin.Require(rom!=null&&address>=0x1e0000&&address<=0x1f0000-Size&&address<=rom.Length-Size,"Boost allocation outside bank5e.");
   CheckSpace(rom,address);
   byte[] staged=(byte[])rom.Clone();Copy(staged,address,EngineStorage.Wrap(PlayerBoostProgramCode.Build(address+16,config,attractionFrame,attractionPickup),Kind,30));PlayerBoostHooks.Install(staged,address+16);var result=Read(staged,address);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
  public static PlayerBoostAllocation Relocate(byte[] rom,int address,int destination){
   var current=Read(rom,address);Bin.Require(destination>=0x1e0000&&destination<=0x1f0000-Size,"Boost allocation destination outside bank5e.");
   var blast=EnemyBlastAllocation.Find(rom);if(blast!=null&&blast.BoostPayload==current.PayloadAddress){EnemyBlastLayout.Repack(rom,blast.Address,destination);return Read(rom,destination);}
   CheckSpace(rom,destination);
   byte[] staged=(byte[])rom.Clone();PlayerBoostHooks.Relocate(staged,current.PayloadAddress,destination+16);Copy(staged,destination,EngineStorage.Wrap(Bin.Slice(staged,destination+16,PlayerBoostProgramCode.Size),Kind,30));var result=Read(staged,destination);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
  public static PlayerBoostAllocation Update(byte[] rom,int address,PlayerBoostConfig config){
   var blast=EnemyBlastAllocation.Find(rom);if(blast!=null&&blast.BoostPayload==address+16){var detached=EnemyBlastAllocation.DetachedImage(rom);Update(detached,address,config);EnemyBlastAllocation.WriteReserved(detached,blast.Address,address+16,blast.Policy,blast.ActorPolicy,blast.AllProjectiles,blast.PlayerRetirement);EnemyBlastAllocation.Read(detached,blast.Address);var updated=Read(detached,address);Copy(rom,0,detached);return updated;}
   var current=Read(rom,address);var rewards=EngineStorage.Owned(rom).Find(v=>v.Kind==EngineStorage.PickupRewardsKind&&v.Pointers.Length>0);Bin.Require(rewards!=null,"Editing boosts requires an owned pickup reward dispatcher.");
   int rp=rewards.InitialAddress+16;var rows=PickupRewards.BoostRows(new EngineSettings(),rom,config);int[] caps=new int[4];for(int i=0;i<4;i++)caps[i]=Bin.U16(rom,rp+PickupRewardsCode.Caps+i*2);int version=Bin.U16(rom,rp+PickupRewardsCode.Caps+10);
   Bin.Require(version<3||0x1e0000+Bin.U16(rom,rp+PickupRewardsCode.Caps+12)==current.PayloadAddress+PlayerBoostProgramCode.Eligibility,"Unknown pickup continuation cannot be replaced while editing boosts.");
   int frame=Bin.U16(rom,current.PayloadAddress+PlayerBoostProgramCode.Settings+12),pickup=Bin.U16(rom,current.PayloadAddress+PlayerBoostProgramCode.Settings+14);byte[] staged=(byte[])rom.Clone();
   Copy(staged,address,EngineStorage.Wrap(PlayerBoostProgramCode.Build(current.PayloadAddress,config,frame==0?0:0x1e0000+frame,pickup==0?0:0x1e0000+pickup),Kind,30));Copy(staged,rewards.InitialAddress,EngineStorage.Wrap(PickupRewardsCode.Build(rp,rows,caps,version%2==0,current.PayloadAddress+PlayerBoostProgramCode.Eligibility),EngineStorage.PickupRewardsKind,30));
   var result=Read(staged,address);PickupRewardsCode.Read(staged,rp);Buffer.BlockCopy(staged,0,rom,0,rom.Length);return result;
  }
 }
}
