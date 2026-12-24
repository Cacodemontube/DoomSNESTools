using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
namespace DoomSNESed {
 // Registered owned format boundary under development. Coordinated compaction
 // is handled by EnemyBlastLayout; public creation policy is unfinished. Boost uses a private
 // validation copy; the live image retains its combined queue producer.
 public sealed class EnemyBlastAllocation {
  public const int Kind=28,Prefix=32,Radius=Prefix,Birth=Radius+EnemyBlastRadiusProgramCode.Size,Explosion=Birth+EnemyBlastBirthProgramCode.Size,Cleanup=Explosion+EnemyBlastExplosionProgramCode.Size,PayloadSize=Cleanup+EnemyBlastCleanupProgramCode.Size,Size=16+PayloadSize;
  static readonly byte[] tag=Encoding.ASCII.GetBytes("DSTBFG01"),header=Encoding.ASCII.GetBytes("DSTENG01");
  public int Address{get;private set;}public int PayloadAddress{get{return Address+16;}}public int BoostPayload{get;private set;}
  public EnemyBlastPolicy Policy{get;private set;} public ActorBlastPolicy ActorPolicy{get;private set;}public bool AllProjectiles{get;private set;}internal bool PlayerRetirement{get;private set;}public bool TrackAll{get;private set;}
  public const int PolicySize=Size+512+EnemyBlastPolicy.Size;
  public int AllocatedSize{get{return Data(Address,BoostPayload,Policy,ActorPolicy,AllProjectiles,PlayerRetirement,TrackAll).Length;}}
  static int Shift(EnemyBlastPolicy policy){return policy==null?0:512;}
  static void Range(byte[] rom,int address,int size=Size){Bin.Require(rom!=null&&rom.Length>=0x200000&&(address&1)==0&&address>=0x1e0000&&address+size<=0x1f0000,"Enemy BFG allocation exceeds native bank5e.");}
  static void Copy(byte[] b,int p,byte[] data){Buffer.BlockCopy(data,0,b,p,data.Length);}
  static byte[] Data(int address,int boost,EnemyBlastPolicy policy=null,ActorBlastPolicy actors=null,bool allProjectiles=false,bool playerRetirement=false,bool trackAll=false){
   if(allProjectiles)return ActorProjectileModule.Build(address,boost,actors,playerRetirement,trackAll).Data;
   if(actors!=null)return ActorBlastModule.Build(address,boost,actors).Data;
   int p=address+16,shift=Shift(policy),size=policy==null?PayloadSize:PolicySize-16;var data=new byte[size];Copy(data,0,tag);Bin.W16(data,8,policy==null?1:2);Bin.W16(data,10,boost==0?0:1);Bin.W16(data,12,boost);Bin.W16(data,14,boost>>16);Bin.W16(data,16,p);Bin.W16(data,18,size);
   Copy(data,Radius,policy==null?EnemyBlastRadiusProgramCode.Build(p+Radius):EnemyBlastRadiusProgramCode.BuildWithPolicy(p+Radius,policy.Docile,policy.Friends,policy.Targets));Copy(data,Birth+shift,policy==null?EnemyBlastBirthProgramCode.Build(p+Birth):EnemyBlastBirthProgramCode.BuildWithSpecies(p+Birth+shift));
   Copy(data,Explosion+shift,policy!=null?EnemyBlastExplosionProgramCode.BuildWithSpecies(p+Explosion+shift,boost!=0):boost==0?EnemyBlastExplosionProgramCode.Build(p+Explosion):EnemyBlastExplosionProgramCode.BuildAfterQueue(p+Explosion));Copy(data,Cleanup+shift,policy==null?EnemyBlastCleanupProgramCode.Build(p+Cleanup):EnemyBlastCleanupProgramCode.BuildWithSpecies(p+Cleanup+shift));
   if(policy!=null){var settings=policy.Data();Copy(data,PayloadSize+shift,settings);uint hash=2166136261;foreach(byte value in settings)hash=unchecked((hash^value)*16777619);Bin.W16(data,20,(int)(hash&65535));Bin.W16(data,22,(int)(hash>>16));}
   return EngineStorage.Wrap(data,Kind,30);
  }
  static SortedDictionary<int,byte[]> Hooks(int address,int boost,EnemyBlastPolicy policy=null,ActorBlastPolicy actors=null,bool allProjectiles=false,bool playerRetirement=false,bool trackAll=false){
   if(allProjectiles)return ActorProjectileModule.Build(address,boost,actors,playerRetirement,trackAll).Hooks();
   if(actors!=null)return ActorBlastModule.Build(address,boost,actors).Hooks(address,boost);
   int p=address+16,shift=Shift(policy);var hooks=new SortedDictionary<int,byte[]>{{EnemyBlastRadiusProgramCode.Hook,EnemyBlastRadiusProgramCode.Bridge(p+Radius)},{EnemyBlastBirthProgramCode.Hook,EnemyBlastBirthProgramCode.Bridge(p+Birth+shift)},{EnemyBlastCleanupProgramCode.Hook,EnemyBlastCleanupProgramCode.Bridge(p+Cleanup+shift)}};
   hooks.Add(PlayerBoostSplashQueueCode.Hook,boost==0?EnemyBlastExplosionProgramCode.Bridge(p+Explosion+shift):PlayerBoostSplashQueueCode.Bridge(boost+PlayerBoostProgramCode.Queue));
   hooks.Add(PlayerBoostSplashQueueCode.ReturnHook,PlayerBoostSplashQueueCode.ReturnBridge());
   if(boost!=0)hooks.Add(boost+PlayerBoostProgramCode.Queue,PlayerBoostSplashQueueChainCode.Build(boost+PlayerBoostProgramCode.Queue,p+Explosion+shift));return hooks;
  }
  static EnemyBlastAllocation Structure(byte[] rom,int address){
   Range(rom,address);int p=address+16,boost=Bin.U16(rom,p+12)|(Bin.U16(rom,p+14)<<16);
   int version=Bin.U16(rom,p+8);if(version==4||version==5){var module=ActorProjectileModule.ReadImage(rom,address,false);return new EnemyBlastAllocation{Address=address,BoostPayload=module.Boost,ActorPolicy=module.Policy,AllProjectiles=true,PlayerRetirement=module.PlayerBirth!=0,TrackAll=module.TrackAll};}Bin.Require(version==1||version==2||version==3,"Unknown enemy BFG allocation version.");Range(rom,address,version==3?16+Bin.U16(rom,p+18):version==1?Size:PolicySize);
   var policy=version==2?EnemyBlastPolicy.Read(rom,p+PayloadSize+512):null;var actors=version==3?ActorBlastModule.ReadPolicy(rom,address):null;int size=actors!=null?ActorBlastModule.Build(address,boost,actors).Data.Length:policy==null?Size:PolicySize;
   Bin.Require(boost==0||boost>=0x1e0010&&boost+PlayerBoostProgramCode.Size<=0x1f0000,"Enemy BFG boost link exceeds its native bank.");
   Bin.Require(Bin.Matches(rom,address,Data(address,boost,policy,actors)),"Enemy BFG ownership metadata or code was changed.");
   foreach(var hook in Hooks(address,boost,policy,actors))Bin.Require(Bin.Matches(rom,hook.Key,hook.Value),"Enemy BFG linked hook does not match its allocation.");
   if(boost!=0)Bin.Require(address+size<=boost-16||address>=boost+PlayerBoostProgramCode.Size,"Enemy BFG allocation overlaps linked boosts.");
   return new EnemyBlastAllocation{Address=address,BoostPayload=boost,Policy=policy,ActorPolicy=actors};
  }
  public static EnemyBlastAllocation Read(byte[] rom,int address){
   var result=Structure(rom,address);if(result.BoostPayload!=0){var owned=PlayerBoostAllocation.Find(LegacyBoostImage(rom,result.BoostPayload));Bin.Require(owned!=null&&owned.PayloadAddress==result.BoostPayload,"Enemy BFG link does not identify a verified boost allocation.");}return result;
  }
  internal static byte[] LegacyBoostImage(byte[] rom,int boost){
   byte[] legacy=PlayerBoostSplashQueueCode.Build(boost+PlayerBoostProgramCode.Queue);
   if(Bin.Matches(rom,boost+PlayerBoostProgramCode.Queue,legacy))return rom;
   int address=Locate(rom);Bin.Require(address>=0,"Unrecognized combined boost producer.");var owned=Structure(rom,address);Bin.Require(owned.BoostPayload==boost,"Combined boost producer has a different owned link.");
   var normalized=(byte[])rom.Clone();Copy(normalized,boost+PlayerBoostProgramCode.Queue,legacy);if(owned.AllProjectiles)Copy(normalized,ActorProjectileImpactCode.Hook,ActorProjectileImpactCode.Native);if(owned.PlayerRetirement)ActorProjectilePlayerBirthCode.RestoreHooks(normalized,boost);return normalized;
  }
  static int Locate(byte[] rom){
   int h=EnemyBlastRadiusProgramCode.Hook;
   if(rom==null||rom.Length<0x200000)return -1;if(rom[h]!=0x29||rom[h+1]!=0xb8||rom[h+2]!=0xf0||rom[h+5]!=0xa8||rom[h+6]!=0x5e)return ActorProjectileModule.Locate(rom);
   int address=0x1e0000+Bin.U16(rom,h+3)-Radius-16;
   if(address<0x1e0000||address+Size>0x1f0000)return -1;
   return Bin.Matches(rom,address+16,tag)||Bin.Matches(rom,address,header)&&Bin.U16(rom,address+8)==Kind?address:-1;
  }
  public static EnemyBlastAllocation Find(byte[] rom){int address=Locate(rom);return address<0?null:Read(rom,address);}
  public EngineBlob Blob(){return new EngineBlob{InitialAddress=Address,RequiredBank=30,Kind=Kind,Data=Data(Address,BoostPayload,Policy,ActorPolicy,AllProjectiles,PlayerRetirement,TrackAll),Pointers=AllProjectiles?new[]{ActorProjectileRadiusCode.Hook+3,EnemyBlastBirthProgramCode.Hook+1,ActorProjectileImpactCode.Hook+1,EnemyBlastCleanupProgramCode.Hook+1,PlayerBoostSplashQueueCode.Hook+4}.Concat(PlayerRetirement?new[]{PlayerBoostProjectileTagCode.Hook+1}:new int[0]).ToArray():new[]{EnemyBlastRadiusProgramCode.Hook+3,EnemyBlastBirthProgramCode.Hook+1,EnemyBlastCleanupProgramCode.Hook+1,PlayerBoostSplashQueueCode.Hook+4}};}
  internal static byte[] DetachedImage(byte[] rom){
   var current=Find(rom);Bin.Require(current!=null,"No owned enemy BFG allocation to detach.");var staged=(byte[])rom.Clone();
   if(current.PlayerRetirement)ActorProjectilePlayerBirthCode.RestoreHooks(staged,current.BoostPayload);
   if(current.AllProjectiles){Copy(staged,ActorProjectileRadiusCode.Hook,ActorProjectileRadiusCode.Native);Copy(staged,ActorProjectileImpactCode.Hook,ActorProjectileImpactCode.Native);}else Copy(staged,EnemyBlastRadiusProgramCode.Hook,EnemyBlastRadiusProgramCode.Native);Copy(staged,EnemyBlastBirthProgramCode.Hook,EnemyBlastBirthProgramCode.Native);Copy(staged,EnemyBlastCleanupProgramCode.Hook,EnemyBlastCleanupProgramCode.Native);
   if(current.BoostPayload!=0)Copy(staged,current.BoostPayload+PlayerBoostProgramCode.Queue,PlayerBoostSplashQueueCode.Build(current.BoostPayload+PlayerBoostProgramCode.Queue));
   else{Copy(staged,PlayerBoostSplashQueueCode.Hook,new byte[]{0x37,0xd7,0xd7,0xbc,0x3e,0x58,0x40,0x37,0xd7,0xd7,0xbc});Copy(staged,PlayerBoostSplashQueueCode.ReturnHook,new byte[6]);}
   return staged;
  }
  internal static void WriteReserved(byte[] rom,int address,int boost,EnemyBlastPolicy policy=null,ActorBlastPolicy actors=null,bool allProjectiles=false,bool playerRetirement=false,bool trackAll=false){byte[] data=Data(address,boost,policy,actors,allProjectiles,playerRetirement,trackAll);Range(rom,address,data.Length);Copy(rom,address,data);foreach(var hook in Hooks(address,boost,policy,actors,allProjectiles,playerRetirement,trackAll))Copy(rom,hook.Key,hook.Value);}
  internal static int CopyInstalledHooks(byte[] from,byte[] to){var owned=Find(from);Bin.Require(owned!=null,"Missing enemy BFG hooks to copy.");int changed=0;foreach(var hook in Hooks(owned.Address,owned.BoostPayload,owned.Policy,owned.ActorPolicy,owned.AllProjectiles,owned.PlayerRetirement,owned.TrackAll).Where(v=>v.Key<0x8000))for(int i=0;i<hook.Value.Length;i++){if(to[hook.Key+i]!=hook.Value[i])changed++;to[hook.Key+i]=hook.Value[i];}return changed;}
  static void Free(byte[] rom,int address,int size=Size){Range(rom,address,size);Bin.Require(Enumerable.Range(address,size).All(i=>rom[i]==255),"Enemy BFG destination must be reserved free ROM space.");foreach(var blob in EngineStorage.Owned(rom))Bin.Require(address+size<=blob.InitialAddress||address>=blob.InitialAddress+blob.Data.Length,"Enemy BFG destination overlaps owned Engine data.");var boost=PlayerBoostAllocation.Find(rom);if(boost!=null)Bin.Require(address+size<=boost.Address||address>=boost.Address+PlayerBoostAllocation.Size,"Enemy BFG destination overlaps boost data.");}
  public static EnemyBlastAllocation Install(byte[] rom,int address){return InstallWithPolicy(rom,address,null);}
  public static EnemyBlastAllocation InstallWithActorPolicy(byte[] rom,int address,ActorBlastPolicy actors){
   return InstallActorPolicy(rom,address,actors,false);
  }
  internal static EnemyBlastAllocation InstallWithProjectilePolicy(byte[] rom,int address,ActorBlastPolicy actors,bool playerRetirement=false,bool trackAll=false){return InstallActorPolicy(rom,address,actors,true,playerRetirement,trackAll);}
  static EnemyBlastAllocation InstallActorPolicy(byte[] rom,int address,ActorBlastPolicy actors,bool allProjectiles,bool playerRetirement=false,bool trackAll=false){
   Bin.Require(actors!=null&&Find(rom)==null,"Missing actor policy or BFG support already installed.");
   var boost=PlayerBoostAllocation.Find(rom);int linked=boost==null?0:boost.PayloadAddress;
   if(playerRetirement&&linked==0)PlayerBoostProjectileTagCode.ValidateLayout(rom);byte[] data=Data(address,linked,null,actors,allProjectiles,playerRetirement,trackAll);Free(rom,address,data.Length);if(allProjectiles){ActorProjectileImpactCode.ValidateLayout(rom);Bin.Require(Bin.Matches(rom,ActorProjectileRadiusCode.Hook,ActorProjectileRadiusCode.Native),"Unmapped native projectile radius context.");}
   // Existing installer verifies every native hook and its surrounding code
   // on a disposable image before the coordinated version3 image is written.
   var validation=(byte[])rom.Clone();Install(validation,address);
   var staged=(byte[])rom.Clone();WriteReserved(staged,address,linked,null,actors,allProjectiles,playerRetirement,trackAll);
   var result=Read(staged,address);Copy(rom,0,staged);return result;
  }
  public static EnemyBlastAllocation InstallWithPolicy(byte[] rom,int address,EnemyBlastPolicy policy){
   Bin.Require(Find(rom)==null,"Enemy BFG support is already installed.");Free(rom,address,policy==null?Size:PolicySize);var boost=PlayerBoostAllocation.Find(rom);int linked=boost==null?0:boost.PayloadAddress,p=address+16;
   var staged=(byte[])rom.Clone();EnemyBlastRadiusProgramCode.InstallPrototype(staged,p+Radius);EnemyBlastBirthProgramCode.InstallPrototype(staged,p+Birth);EnemyBlastCleanupProgramCode.InstallPrototype(staged,p+Cleanup);
   if(linked==0)EnemyBlastExplosionProgramCode.InstallPrototype(staged,p+Explosion);
   Copy(staged,address,Data(address,linked,policy));foreach(var hook in Hooks(address,linked,policy))Copy(staged,hook.Key,hook.Value);
   var result=Read(staged,address);Copy(rom,0,staged);return result;
  }
  public static EnemyBlastAllocation Relocate(byte[] rom,int destination){
   var current=Find(rom);Bin.Require(current!=null,"No owned enemy BFG allocation.");if(destination==current.Address)return current;
   Range(rom,destination,current.AllocatedSize);Bin.Require(destination+current.AllocatedSize<=current.Address||destination>=current.Address+current.AllocatedSize,"Enemy BFG relocation ranges overlap.");
   Free(rom,destination,current.AllocatedSize);
   var staged=(byte[])rom.Clone();for(int i=0;i<current.AllocatedSize;i++)staged[current.Address+i]=255;
   Copy(staged,destination,Data(destination,current.BoostPayload,current.Policy,current.ActorPolicy,current.AllProjectiles,current.PlayerRetirement,current.TrackAll));foreach(var hook in Hooks(destination,current.BoostPayload,current.Policy,current.ActorPolicy,current.AllProjectiles,current.PlayerRetirement,current.TrackAll))Copy(staged,hook.Key,hook.Value);
   var result=Read(staged,destination);Copy(rom,0,staged);return result;
  }
  public static EnemyBlastAllocation UpdatePolicy(byte[] rom,EnemyBlastPolicy policy){
   Bin.Require(policy!=null,"Missing enemy blast policy.");var current=Find(rom);
   Bin.Require(current!=null&&current.Policy!=null,"Blast policy editing requires a version2 allocation.");
   var staged=(byte[])rom.Clone();WriteReserved(staged,current.Address,current.BoostPayload,policy);
   var result=Read(staged,current.Address);Copy(rom,0,staged);return result;
  }
 }
}
