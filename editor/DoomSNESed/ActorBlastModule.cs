using System;using System.Collections.Generic;using System.Text;
namespace DoomSNESed {
 // Version3 payload for the registered kind28 allocation. Radius retains the
 // legacy prefix offset so existing ownership discovery remains unambiguous.
 internal sealed class ActorBlastModule {
  internal byte[] Data;internal int Birth,Explosion,Cleanup;
  static void Copy(byte[] target,int p,byte[] source){Buffer.BlockCopy(source,0,target,p,source.Length);}
  internal static ActorBlastModule Build(int address,int boost,ActorBlastPolicy policy){
   Bin.Require(policy!=null&&(address&1)==0&&address>=0x1e0000,"Invalid general blast allocation.");int p=address+16;
   byte[] radius=EnemyBlastRadiusProgramCode.BuildWithActorPolicy(p+EnemyBlastAllocation.Radius,policy.State);
   int birth=(EnemyBlastAllocation.Radius+radius.Length+1)&~1;byte[] b=EnemyBlastBirthProgramCode.BuildWithActorTypes(p+birth);
   int explosion=birth+b.Length;byte[] e=EnemyBlastExplosionProgramCode.BuildWithActorTypes(p+explosion,boost!=0);
   int cleanup=explosion+e.Length;byte[] c=EnemyBlastCleanupProgramCode.BuildWithActorTypes(p+cleanup);
   int settings=Math.Max(cleanup+c.Length,EnemyBlastAllocation.PayloadSize);byte[] values=policy.Data();int size=settings+values.Length;Bin.Require(p+size<=0x1f0000,"General BFG allocation exceeds bank5e.");
   byte[] data=new byte[size];Copy(data,0,Encoding.ASCII.GetBytes("DSTBFG01"));Bin.W16(data,8,3);Bin.W16(data,10,boost==0?0:1);Bin.W16(data,12,boost);Bin.W16(data,14,boost>>16);Bin.W16(data,16,p);Bin.W16(data,18,size);
   uint hash=2166136261;foreach(byte value in values)hash=unchecked((hash^value)*16777619);Bin.W16(data,20,(int)hash);Bin.W16(data,22,(int)(hash>>16));Bin.W16(data,24,settings);Bin.W16(data,26,values.Length);
   Copy(data,EnemyBlastAllocation.Radius,radius);Copy(data,birth,b);Copy(data,explosion,e);Copy(data,cleanup,c);Copy(data,settings,values);
   return new ActorBlastModule{Data=EngineStorage.Wrap(data,EnemyBlastAllocation.Kind,30),Birth=p+birth,Explosion=p+explosion,Cleanup=p+cleanup};
  }
  internal SortedDictionary<int,byte[]> Hooks(int address,int boost){
   var hooks=new SortedDictionary<int,byte[]>{{EnemyBlastRadiusProgramCode.Hook,EnemyBlastRadiusProgramCode.Bridge(address+16+EnemyBlastAllocation.Radius)},{EnemyBlastBirthProgramCode.Hook,EnemyBlastBirthProgramCode.Bridge(Birth)},{EnemyBlastCleanupProgramCode.Hook,EnemyBlastCleanupProgramCode.Bridge(Cleanup)},{PlayerBoostSplashQueueCode.Hook,boost==0?EnemyBlastExplosionProgramCode.Bridge(Explosion):PlayerBoostSplashQueueCode.Bridge(boost+PlayerBoostProgramCode.Queue)},{PlayerBoostSplashQueueCode.ReturnHook,PlayerBoostSplashQueueCode.ReturnBridge()}};
   if(boost!=0)hooks.Add(boost+PlayerBoostProgramCode.Queue,PlayerBoostSplashQueueChainCode.Build(boost+PlayerBoostProgramCode.Queue,Explosion));return hooks;
  }
  internal static ActorBlastPolicy ReadPolicy(byte[] rom,int address){
   int p=address+16,size=Bin.U16(rom,p+18),offset=Bin.U16(rom,p+24),length=Bin.U16(rom,p+26);
   Bin.Require(size>=32&&p+size<=0x1f0000&&offset>=32&&length>=16&&offset<=size-length&&offset+length==size,"Invalid general BFG policy extent.");return ActorBlastPolicy.Read(rom,p+offset,length);
  }
 }
}
