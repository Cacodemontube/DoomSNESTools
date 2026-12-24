using System;using System.Linq;using System.Collections.Generic;using System.Text;
namespace DoomSNESed {
 // Registered version4 kind28 graph. Automatic new creation is not enabled yet.
 // The complete code/policy/link graph is regenerated when reading or rebasing;
 // accepting the policy hash alone would not authenticate any executable bytes.
 internal sealed class ActorProjectileModule {
  internal readonly int Address,Boost,Radius,Birth,Impact,Explosion,Cleanup,PlayerBirth;
  internal readonly bool TrackAll;internal readonly byte[] Data;internal readonly ActorBlastPolicy Policy;
  static readonly byte[] Tag=Encoding.ASCII.GetBytes("DSTBFG01"),Header=Encoding.ASCII.GetBytes("DSTENG01");
  ActorProjectileModule(int address,int boost,byte[] data,ActorBlastPolicy policy,int radius,int birth,int impact,int explosion,int cleanup,int playerBirth,bool trackAll){Address=address;Boost=boost;Data=data;Policy=policy;Radius=radius;Birth=birth;Impact=impact;Explosion=explosion;Cleanup=cleanup;PlayerBirth=playerBirth;TrackAll=trackAll;}
  static void Copy(byte[] target,int address,byte[] data){Buffer.BlockCopy(data,0,target,address,data.Length);}
  static int Align(int value){return (value+1)&~1;}
  internal static ActorProjectileModule Build(int address,int boost,ActorBlastPolicy policy,bool playerRetirement=false,bool trackAll=false){
   Bin.Require(policy!=null&&(address&1)==0&&address>=0x1e0000&&address<=0x1f0000-48,"Invalid projectile graph address/policy.");Bin.Require(boost==0||boost>=0x1e0010&&boost<=0x1f0000-PlayerBoostProgramCode.Size,"Projectile graph boost link exceeds bank5E.");
   var snapshot=new ActorBlastPolicy(policy.State);var state=snapshot.State;int p=address+16,radius=EnemyBlastAllocation.Radius;byte[] r=ActorProjectileRadiusCode.Build(p+radius,state);int birth=Align(radius+r.Length);byte[] b=ActorProjectileBirthCode.Build(p+birth,state,trackAll);int impact=Align(birth+b.Length);byte[] i=ActorProjectileImpactCode.Build(p+impact,state);int explosion=Align(impact+i.Length);byte[] e=EnemyBlastExplosionProgramCode.BuildWithProjectiles(p+explosion,boost!=0);int cleanup=Align(explosion+e.Length);byte[] c=EnemyBlastOwnerCleanupCode.BuildWithProjectiles((p+cleanup)&65535,true);
   int playerBirth=playerRetirement?Align(cleanup+c.Length):0;byte[] player=playerRetirement?ActorProjectilePlayerBirthCode.Build(p+playerBirth,boost==0?0:boost+PlayerBoostProgramCode.Projectile):new byte[0];int settings=playerRetirement?Align(playerBirth+player.Length):Align(cleanup+c.Length);byte[] values=snapshot.Data();int size=settings+values.Length;Bin.Require(p+size<=0x1f0000,"Projectile graph exceeds native bank5E.");Bin.Require(boost==0||address+16+size<=boost-16||address>=boost+PlayerBoostProgramCode.Size,"Projectile graph overlaps its boost dependency.");
   var data=new byte[size];Copy(data,0,Tag);Bin.W16(data,8,trackAll?5:4);Bin.W16(data,30,trackAll?1:0);Bin.W16(data,10,boost==0?0:1);Bin.W16(data,12,boost);Bin.W16(data,14,boost>>16);Bin.W16(data,16,p);Bin.W16(data,18,size);uint hash=2166136261;foreach(byte value in values)hash=unchecked((hash^value)*16777619);Bin.W16(data,20,(int)hash);Bin.W16(data,22,(int)(hash>>16));Bin.W16(data,24,settings);Bin.W16(data,26,values.Length);Bin.W16(data,28,playerBirth);
   // Field28 is an optional player-retirement entry; field30 remains zero.
   // Only the retail short-page layout is supported
   // by this foundation; a future layout binding must be explicit and checked.
   Copy(data,radius,r);Copy(data,birth,b);Copy(data,impact,i);Copy(data,explosion,e);Copy(data,cleanup,c);if(playerRetirement)Copy(data,playerBirth,player);Copy(data,settings,values);
   return new ActorProjectileModule(address,boost,EngineStorage.Wrap(data,EnemyBlastAllocation.Kind,30),snapshot,p+radius,p+birth,p+impact,p+explosion,p+cleanup,playerRetirement?p+playerBirth:0,trackAll);
  }
  internal SortedDictionary<int,byte[]> Hooks(){
   var hooks=new SortedDictionary<int,byte[]>{{ActorProjectileRadiusCode.Hook,ActorProjectileRadiusCode.Bridge(Radius)},{EnemyBlastBirthProgramCode.Hook,ActorProjectileBirthCode.Bridge(Birth)},{ActorProjectileImpactCode.Hook,ActorProjectileImpactCode.Bridge(Impact)},{ActorProjectileImpactCode.Hook+ActorProjectileImpactCode.Native.Length,EngineRamLayout.Retail.WordInstruction(false,12,"MVRObj")},{EnemyBlastCleanupProgramCode.Hook,EnemyBlastCleanupProgramCode.Bridge(Cleanup)},{PlayerBoostSplashQueueCode.Hook,Boost==0?EnemyBlastExplosionProgramCode.Bridge(Explosion):PlayerBoostSplashQueueCode.Bridge(Boost+PlayerBoostProgramCode.Queue)},{PlayerBoostSplashQueueCode.ReturnHook,PlayerBoostSplashQueueCode.ReturnBridge()}};
   if(PlayerBirth!=0){hooks.Add(PlayerBoostProjectileTagCode.Hook,PlayerBoostProjectileTagCode.Bridge(PlayerBirth));hooks.Add(PlayerBoostProjectileTagCode.ReturnHook,PlayerBoostProjectileTagCode.ReturnBridge());}if(Boost!=0)hooks.Add(Boost+PlayerBoostProgramCode.Queue,PlayerBoostSplashQueueChainCode.Build(Boost+PlayerBoostProgramCode.Queue,Explosion));return hooks;
  }
  internal static ActorProjectileModule ReadData(byte[] data,int address){
   Bin.Require(data!=null&&data.Length>=48&&(address&1)==0&&address>=0x1e0000&&address<=0x1f0000-data.Length,"Truncated/out-of-bank projectile graph.");Bin.Require(Bin.Matches(data,0,Header)&&Bin.U16(data,8)==EnemyBlastAllocation.Kind&&Bin.U16(data,10)==data.Length-16&&Bin.U16(data,12)==30&&Bin.U16(data,14)==1&&Bin.Matches(data,16,Tag)&&(Bin.U16(data,24)==4||Bin.U16(data,24)==5),"Unknown projectile graph wrapper/version.");
   int size=Bin.U16(data,34),settings=Bin.U16(data,40),length=Bin.U16(data,42),boost=Bin.U16(data,28)|(Bin.U16(data,30)<<16);Bin.Require(size==data.Length-16&&settings>=32&&length>=16&&settings<=size-length&&settings+length==size,"Invalid projectile policy extent.");var policy=ActorBlastPolicy.Read(data,16+settings,length);var result=Build(address,boost,policy,Bin.U16(data,44)!=0,Bin.U16(data,24)==5);Bin.Require(data.SequenceEqual(result.Data),"Projectile graph metadata, policy or code differs from its canonical format.");return result;
  }
  internal static ActorProjectileModule ReadImage(byte[] rom,int address,bool verifyBoost=true){
   Bin.Require(rom!=null&&rom.Length>=0x200000&&address>=0x1e0000&&address<=0x1f0000-48,"Projectile graph is outside the ROM.");int length=16+Bin.U16(rom,address+10);Bin.Require(length>=48&&length<=0x1f0000-address,"Projectile graph extent exceeds bank5E.");var result=ReadData(Bin.Slice(rom,address,length),address);foreach(var hook in result.Hooks())Bin.Require(Bin.Matches(rom,hook.Key,hook.Value),"Projectile graph linked hook/continuation differs.");
   if(verifyBoost&&result.Boost!=0){var normalized=(byte[])rom.Clone();Copy(normalized,result.Boost+PlayerBoostProgramCode.Queue,PlayerBoostSplashQueueCode.Build(result.Boost+PlayerBoostProgramCode.Queue));Copy(normalized,ActorProjectileImpactCode.Hook,ActorProjectileImpactCode.Native);if(result.PlayerBirth!=0)ActorProjectilePlayerBirthCode.RestoreHooks(normalized,result.Boost);var dependency=PlayerBoostAllocation.Read(normalized,result.Boost-16);Bin.Require(dependency.PayloadAddress==result.Boost,"Projectile graph boost dependency differs.");}return result;
  }
  internal ActorProjectileModule Rebase(int address,int boost){return Build(address,boost,Policy,PlayerBirth!=0,TrackAll);}
  internal static int Locate(byte[] rom){
   if(rom==null||rom.Length<0x200000)return -1;int h=ActorProjectileRadiusCode.Hook;
   if(rom[h]==0x29&&rom[h+1]==0xb8&&rom[h+2]==0xf0&&rom[h+5]==0xa8&&rom[h+6]==0x5e){int address=0x1e0000+Bin.U16(rom,h+3)-EnemyBlastAllocation.Radius-16;if(address>=0x1e0000&&address<=0x1f0000-48&&(Bin.Matches(rom,address+16,Tag)||Bin.Matches(rom,address,Header)&&Bin.U16(rom,address+8)==EnemyBlastAllocation.Kind))return address;}
   // A damaged primary bridge must not make a still-linked allocation vanish.
   // Skip scanning untouched retail ROMs; legacy discovery runs before this.
   int[] anchors={EnemyBlastBirthProgramCode.Hook,ActorProjectileImpactCode.Hook,EnemyBlastCleanupProgramCode.Hook};if(!anchors.Any(p=>rom[p]==0xf0&&rom[p+3]==0xa8&&rom[p+4]==0x5e))return -1;int found=-1;
   for(int address=0x1e0000;address<=0x1f0000-48;address+=2){if(!Bin.Matches(rom,address,Header)||Bin.U16(rom,address+8)!=EnemyBlastAllocation.Kind||!Bin.Matches(rom,address+16,Tag)||(Bin.U16(rom,address+24)!=4&&Bin.U16(rom,address+24)!=5))continue;ActorProjectileModule module;try{int size=16+Bin.U16(rom,address+10);if(size<48||address+size>0x1f0000)continue;module=ReadData(Bin.Slice(rom,address,size),address);}catch(System.IO.InvalidDataException){continue;}var hooks=module.Hooks();if(!anchors.Any(p=>Bin.Matches(rom,p,hooks[p])))continue;Bin.Require(found<0,"Ambiguous projectile graph anchors.");found=address;}return found;
  }
 }
}
