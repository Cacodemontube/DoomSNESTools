using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Keep an imported version2 blast policy aligned with edits made through the
 // ordinary Objects/enemies behavior properties. No allocation is created here.
 public static class EnemyBlastPolicySettings {
  // Internal creation switch used by attack planning; not a user-facing toggle.
  public const string Key="enemy.bfgSupport";
  static EnemyBlastPolicy Policy(Rom rom){
   var settings=rom.Project.Engine;
   int docile=0,friends=0;
   foreach(var enemy in EnemyEngine.Enemies){var mode=EnemyBehaviorSettings.GetMode(settings,rom.Bytes,enemy);if(mode==EnemyBehaviorMode.Docile)docile|=1<<enemy.Index;else if(mode==EnemyBehaviorMode.Friendly)friends|=1<<enemy.Index;}
   int[] targets=EnemyBehaviorFormat.InstalledSize(rom.Bytes)==EnemySpeciesBehaviorFormat.Size?EnemyBehaviorSettings.TargetMasks(rom.Bytes):Enumerable.Repeat(511&~friends,9).ToArray();
   foreach(var enemy in EnemyEngine.Enemies){int mask;if(settings.Values.TryGetValue(EnemyEngine.Key(enemy,"targetMask"),out mask))targets[enemy.Index]=mask;}
   return new EnemyBlastPolicy(docile,friends,targets);
  }
  public static void CreateRequested(Rom rom,byte[] target,List<Section> free){
   int requested=0;var settings=rom.Project.Engine;
   if(settings==null||settings.Values==null)return;bool explicitRequest=settings.Values.TryGetValue(Key,out requested);
   bool attackRequest=settings.Values.Any(v=>(v.Key.EndsWith(".primaryAttack")||v.Key.EndsWith(".secondaryAttack"))&&v.Value==(int)EnemyAttack.BFG);
   if(!explicitRequest&&!attackRequest)return;if(!explicitRequest)requested=1;
   Bin.Require(requested==1,"Invalid enemy BFG support request.");var current=EnemyBlastAllocation.Find(target);
   if(current!=null){Bin.Require(current.Policy!=null||current.ActorPolicy!=null,"Existing legacy enemy BFG support needs a format upgrade before new attack creation.");return;}
   var policy=Policy(rom);var available=free.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();
   bool fits=available.Any(s=>s.Start>=0x1e0000&&s.Start<=0x1f0000-EnemyBlastAllocation.PolicySize&&s.Size>=EnemyBlastAllocation.PolicySize+((s.Start&1)!=0?1:0));
   if(!fits)EngineBankReservation.TryPack(rom,target,free,new[]{EnemyBlastAllocation.PolicySize+1});
   available=free.Select(s=>new Section{Start=s.Start,Size=s.Size}).ToList();
   var space=available.Where(s=>s.Start>=0x1e0000&&s.Start<=0x1f0000-EnemyBlastAllocation.PolicySize&&s.Size>=EnemyBlastAllocation.PolicySize+((s.Start&1)!=0?1:0)).OrderBy(s=>s.Size).FirstOrDefault();
   Bin.Require(space!=null,"Enemy BFG support needs "+EnemyBlastAllocation.PolicySize+" contiguous bytes in ROM bank 1E. Free campaign map space or reduce assets; maps will not be removed automatically.");
   int address=(space.Start+1)&~1,used=address+EnemyBlastAllocation.PolicySize-space.Start;space.Start+=used;space.Size-=used;
   var staged=(byte[])target.Clone();EnemyBlastAllocation.InstallWithPolicy(staged,address,policy);
   for(int i=0;i<target.Length;i++)if(target[i]!=staged[i])rom.Budget.EnginePatched++;
   Buffer.BlockCopy(staged,0,target,0,target.Length);free.Clear();free.AddRange(available);rom.Budget.EngineAllocated+=EnemyBlastAllocation.PolicySize;
  }
  public static void ApplyExisting(Rom rom,byte[] target){
   var settings=rom.Project.Engine;
   if(settings==null||settings.Values==null||!settings.Values.Keys.Any(k=>k.EndsWith(".docile")||k.EndsWith(".friendly")||k.EndsWith(".targetMask")))return;
   var owned=EnemyBlastAllocation.Find(target);if(owned==null||owned.Policy==null)return;
   EnemyBlastAllocation.UpdatePolicy(target,Policy(rom));
  }
 }
}
