using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Project adapter. Dictionary/config getters do not perform ROM
 // scanning. Allocation and validation happen only during compilation.
 public static class PlayerBoostSettings {
  const string Prefix="pickup.boosts.";
  public static string Key(int type,int field){Bin.Require(type>=27&&type<=48&&field>=0&&field<4,"Unknown pickup boost setting.");return Prefix+type+"."+field;}
  public static bool Resolve(string key){int type,field;string[] parts=(key??"").Split('.');return parts.Length==4&&parts[0]=="pickup"&&parts[1]=="boosts"&&int.TryParse(parts[2],out type)&&type>=27&&type<=48&&int.TryParse(parts[3],out field)&&field>=0&&field<4&&key==Key(type,field);}
  public static PlayerBoostConfig Load(EngineSettings settings,PlayerBoostConfig basis){
   Bin.Require(settings!=null&&basis!=null,"Missing pickup boost settings or baseline.");var rows=basis.Snapshot();
   if(settings.Values!=null)foreach(var value in settings.Values){if(!value.Key.StartsWith(Prefix,StringComparison.Ordinal))continue;Bin.Require(Resolve(value.Key),"Unknown pickup boost key: "+value.Key);string[] parts=value.Key.Split('.');rows[int.Parse(parts[2])-27,int.Parse(parts[3])]=value.Value;}
   return new PlayerBoostConfig(rows);
  }
  public static void Set(EngineSettings settings,PlayerBoostConfig basis,int type,int effect,int factor,int duration){
   var next=Load(settings,basis);next.Set(type,effect,factor,duration);int field=effect*2;
   if(settings.Values==null)settings.Values=new System.Collections.Generic.Dictionary<string,int>();
   if(factor==basis.Factor(type,effect)&&duration==basis.Duration(type,effect)){settings.Values.Remove(Key(type,field));settings.Values.Remove(Key(type,field+1));}
   else{settings.Values[Key(type,field)]=factor;settings.Values[Key(type,field+1)]=duration;}
  }
  static void Account(Rom rom,byte[] target,PlayerBoostAllocation owned){
   int frame=Bin.U16(target,owned.PayloadAddress+PlayerBoostProgramCode.Settings+12);
   int retained=EngineStorage.Owned(target).Where(v=>v.Kind!=EngineStorage.CrouchKind&&v.Kind!=EngineStorage.JumpKind&&v.Kind!=EnemyBlastAllocation.Kind).Where(v=>v.Pointers.Length>0||v.Kind==NativeProjectileCatalog.Kind||frame!=0&&v.Kind==EngineStorage.PickupMagnetKind&&v.InitialAddress+16==0x1e0000+frame).Where(v=>!rom.EngineBlocks.Any(block=>block.InitialAddress==v.InitialAddress)).Sum(v=>v.Data.Length)+PlayerBoostAllocation.Size;
   rom.Budget.EngineAllocated+=retained;rom.Budget.Capacity+=retained;
  }
  internal static int Reserve(List<Section> free,int bytes){var space=free.Where(s=>s.Start>=0x1e0000&&s.Start<=0x1f0000-bytes&&s.Size>=bytes).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(space!=null,"Pickup boosts need "+bytes+" contiguous bytes in ROM bank 1E. Free campaign map space in that bank; the campaign will not be changed automatically.");int address=space.Start;space.Start+=bytes;space.Size-=bytes;return address;}
  static void Create(Rom rom,byte[] target,List<Section> free){
   var config=Load(rom.Project.Engine,new PlayerBoostConfig());if(!config.Enabled)return;
   bool needsReward=!EngineStorage.Owned(target).Any(v=>v.Kind==EngineStorage.PickupRewardsKind&&v.Pointers.Length>0)&&!rom.EngineBlocks.Any(v=>v.Kind==EngineStorage.PickupRewardsKind);int[] required=needsReward?new[]{PlayerBoostAllocation.Size,PickupRewardsCode.Size+16}:new[]{PlayerBoostAllocation.Size};var trial=free.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();bool fits=true;try{foreach(int size in required)Reserve(trial,size);}catch(System.IO.InvalidDataException){fits=false;}if(!fits)EngineBankReservation.TryPack(rom,target,free,required);
   var available=free.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();int address=Reserve(available,PlayerBoostAllocation.Size);var owned=EngineStorage.Owned(target);var rewards=owned.Find(v=>v.Kind==EngineStorage.PickupRewardsKind&&v.Pointers.Length>0);int rp=rewards==null?Reserve(available,PickupRewardsCode.Size+16)+16:rewards.InitialAddress+16;
   var attraction=owned.Find(v=>v.Kind==EngineStorage.PickupMagnetKind&&v.Pointers.Length==2);int frame=attraction==null?0:attraction.InitialAddress+16;var rows=PickupRewards.BoostRows(rom.Project.Engine,target,config);bool droppedClips=true;int[] caps={Bin.U16(target,0x323f),target[0x3265],target[0x328a],Bin.U16(target,0x32b1)};
   if(rewards!=null){int version=Bin.U16(target,rp+PickupRewardsCode.Caps+10);Bin.Require(version<3,"Unknown pickup continuation prevents first boost installation.");droppedClips=version%2==0;for(int i=0;i<4;i++)caps[i]=Bin.U16(target,rp+PickupRewardsCode.Caps+i*2);}
   var blast=EnemyBlastAllocation.Find(target);Bin.Require(blast==null||blast.BoostPayload==0,"First boost installation already has a BFG boost link.");var staged=blast==null?(byte[])target.Clone():EnemyBlastAllocation.DetachedImage(target);byte[] rewardData=EngineStorage.Wrap(PickupRewardsCode.Build(rp,rows,caps,droppedClips,address+16+PlayerBoostProgramCode.Eligibility),EngineStorage.PickupRewardsKind,30);Buffer.BlockCopy(rewardData,0,staged,rp-16,rewardData.Length);byte[] bridge=PickupRewardsCode.Bridge(rp);Buffer.BlockCopy(bridge,0,staged,PickupRewardsCode.Hook,bridge.Length);var result=PlayerBoostAllocation.Install(staged,address,config,frame,frame==0?0:frame+PickupMagnetProgramCode.Collection);if(blast!=null){EnemyBlastAllocation.WriteReserved(staged,blast.Address,result.PayloadAddress,blast.Policy,blast.ActorPolicy,blast.AllProjectiles,blast.PlayerRetirement);EnemyBlastAllocation.Read(staged,blast.Address);result=PlayerBoostAllocation.Read(staged,address);}
   for(int i=0;i<target.Length;i++)if(target[i]!=staged[i])rom.Budget.EnginePatched++;Buffer.BlockCopy(staged,0,target,0,target.Length);for(int i=0;i<free.Count;i++){free[i].Start=available[i].Start;free[i].Size=available[i].Size;}Account(rom,target,result);rom.Budget.Capacity-=PlayerBoostAllocation.Size+(rewards==null?PickupRewardsCode.Size+16:0);
  }
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   var owned=PlayerBoostAllocation.Find(rom.Bytes);if(rom.Project.Engine==null||rom.Project.Engine.Values==null||!rom.Project.Engine.Values.Keys.Any(Resolve)){if(owned!=null)Account(rom,target,owned);return;}
   if(owned==null){Create(rom,target,free);return;}
   var before=EngineStorage.Owned(target).Find(v=>v.Kind==EngineStorage.PickupRewardsKind&&v.Pointers.Length>0);byte[] boostBefore=Bin.Slice(target,owned.Address,PlayerBoostAllocation.Size);
   PlayerBoostAllocation.Update(target,owned.Address,Load(rom.Project.Engine,owned.Config));
   for(int i=0;i<boostBefore.Length;i++)if(boostBefore[i]!=target[owned.Address+i])rom.Budget.EnginePatched++;
   if(before!=null)for(int i=0;i<before.Data.Length;i++)if(before.Data[i]!=target[before.InitialAddress+i])rom.Budget.EnginePatched++;
   Account(rom,target,owned);
  }
 }
}

