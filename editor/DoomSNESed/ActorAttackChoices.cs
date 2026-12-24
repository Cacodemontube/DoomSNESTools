using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Logical attack choices compile into native actions plus per-actor carrier
 // remaps. Special menu values are never written into native state scripts.
 public static class ActorAttackChoices {
  static int Definition(ActorNativeAttack attack){return attack==ActorNativeAttack.BarrelExplosion?ActorBarrelBlast.Definition:attack==ActorNativeAttack.Plasma?EnemyAttacks.Definition((int)EnemyAttack.Plasma):attack==ActorNativeAttack.BFG?EnemyAttacks.Definition((int)EnemyAttack.BFG):EnemyAttacks.Definition((int)attack);}
  public static ActorNativeAttack Get(byte[] source,ActorProjectDraft draft,int index,bool secondary){
   var raw=ActorAttackProgram.Get(source,draft.Actors[index].Program,secondary);int carrier=Array.IndexOf(EnemyAttacks.CarrierActions,(int)raw);if(carrier<0)return raw;
   var choices=draft.Projectiles??ActorProjectileState.FromSource(source);int definition=choices[(70+index)*4+carrier];if(definition==0)return raw;
   if(definition==ActorBarrelBlast.Definition){ActorBarrelBlast.Verify(source);return ActorNativeAttack.BarrelExplosion;}if(definition==Definition(ActorNativeAttack.Plasma))return ActorNativeAttack.Plasma;if(definition==Definition(ActorNativeAttack.BFG))return ActorNativeAttack.BFG;
   int mapped=Array.IndexOf(EnemyProjectileQueueCode.Carriers,definition);Bin.Require(mapped>=0,"Unknown actor projectile definition.");return (ActorNativeAttack)EnemyAttacks.CarrierActions[mapped];
  }
  public static void Set(byte[] source,ActorProjectDraft draft,int index,bool secondary,ActorNativeAttack attack){
   Bin.Require(attack!=ActorNativeAttack.NotAvailable&&attack!=ActorNativeAttack.SoundOnly&&Enum.IsDefined(typeof(ActorNativeAttack),attack),"Choose an available actor attack.");
   if(attack==ActorNativeAttack.BarrelExplosion)ActorBarrelBlast.Verify(source);var program=draft.Actors[index].Program.Relocate(draft.Actors[index].Program.Address);bool split=ActorAttackProgram.Calls(source,program)[0].Secondary>=0;Bin.Require(!secondary||split,"This actor has one attack action.");
   var desired=new[]{Get(source,draft,index,false),split?Get(source,draft,index,true):ActorNativeAttack.NotAvailable};desired[secondary?1:0]=attack;
   var assignments=new Dictionary<int,int>();var used=new HashSet<int>();foreach(var choice in desired.Where(v=>v!=ActorNativeAttack.NotAvailable).Distinct()){int definition=Definition(choice),carrier=Array.IndexOf(EnemyProjectileQueueCode.Carriers,definition);if(carrier>=0){assignments[definition]=carrier;used.Add(carrier);}}
   foreach(var choice in desired.Where(v=>v==ActorNativeAttack.Plasma||v==ActorNativeAttack.BFG||v==ActorNativeAttack.BarrelExplosion).Distinct()){int carrier=Enumerable.Range(0,4).First(c=>!used.Contains(c));assignments[Definition(choice)]=carrier;used.Add(carrier);}
   int[] values=(int[])(draft.Projectiles??ActorProjectileState.FromSource(source)).Clone();for(int c=0;c<4;c++)values[(70+index)*4+c]=0;
   foreach(var pair in assignments)if(pair.Key!=EnemyProjectileQueueCode.Carriers[pair.Value])values[(70+index)*4+pair.Value]=pair.Key;
   for(int slot=0;slot<(split?2:1);slot++){int definition=Definition(desired[slot]);var native=definition==0?desired[slot]:(ActorNativeAttack)EnemyAttacks.CarrierActions[assignments[definition]];ActorAttackProgram.Set(source,program,slot==1,native);}
   ActorProjectileState.Validate(values);draft.Actors[index].Program=ActorWeaponProfile.Clear(program);draft.Projectiles=values;
  }
 }
}
