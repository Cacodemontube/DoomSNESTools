using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class BfgEnemyChoice {
  public int Type {get;set;}public string Name {get;set;}public int Health {get;set;}public int Sprite {get;set;}
  public override string ToString(){return Name;}
 }
 public sealed class BfgEnemySlot {public int Type;public bool Enabled=true,ClearSight=true;}
 public sealed class BfgBlastOutcome {
  public int Slot,Type,InitialHealth,Damage,Health,RngIndex=-1;public string Name,State,DamageRangeResult;
 }
 // One player's secondary blast in an example arena. Cover is explicit input,
 // not a claim to have run a real map's BSP. Native RNG bytes are consumed in
 // slot order only for living, enabled targets with a clear line of sight.
 public sealed class BfgBlastModel {
  public readonly BfgEnemyChoice[] Choices;public readonly int DamageWord,MinimumDamage,MaximumDamage;public readonly bool Supported;public readonly string Limitation;
  readonly byte[] random;
  public BfgBlastModel(Rom rom,EngineSettings settings,ActorProjectDraft actors=null){
   Bin.Require(rom!=null&&settings!=null,"Choose a ROM for the BFG blast preview.");random=Bin.Slice(rom.Bytes,0,256);DamageWord=BfgBlastSettings.EffectiveDamage(settings,rom.Bytes);
   bool nativeType=(BfgBlastSettings.ImpactDamage(settings,rom.Bytes)>>8)==127;int mask=DamageWord&255;
   Supported=nativeType&&mask<=63;Limitation=!nativeType?"This loaded BFG word uses rocket/barrel targeting. Enable custom secondary damage to retain the native BFG type marker.":mask>63?"This loaded damage range can overflow native signed multiplication. Choose1..64 damage rolls to preview positive damage.":null;
   var choices=new List<BfgEnemyChoice>();foreach(var enemy in EnemyEngine.Enemies){var frames=EnemyAnimation.Read(rom.Bytes,enemy,EnemyPose.Idle);choices.Add(new BfgEnemyChoice{Type=6+enemy.Index,Name=enemy.Name,Health=EnemyEngine.Get(settings,rom.Bytes,enemy,"health"),Sprite=frames.First().Sprite});}
   actors=actors??rom.Project.ActorDraft;if(actors!=null)for(int i=0;i<actors.Actors.Count;i++){var actor=actors.Actors[i];choices.Add(new BfgEnemyChoice{Type=70+i,Name=string.IsNullOrWhiteSpace(actor.Name)?"Actor "+(70+i):actor.Name,Health=Bin.U16(actor.Program.Bytes,0),Sprite=ActorSpriteFrames.Frames(rom.Bytes,actor.Program,EnemyPose.Idle).First().Sprite});}
   Choices=choices.ToArray();var damage=random.Select(value=>NativeDamage(DamageWord,value)).ToArray();MinimumDamage=damage.Min();MaximumDamage=damage.Max();
  }
  public static int NativeDamage(int packed,int randomByte){int roll=((randomByte&255)&(packed&255))+1;return unchecked((sbyte)(packed>>8)*(sbyte)roll);}
  public BfgBlastOutcome[] Fire(IEnumerable<BfgEnemySlot> targets,int rngStart){
   Bin.Require(Supported,Limitation??"Unsupported BFG example.");Bin.Require(targets!=null&&rngStart>=0&&rngStart<=255,"Choose an RNG start0..255.");var slots=targets.ToArray();Bin.Require(slots.Length<=20,"The overhead BFG preview supports up to20 enemy slots.");var result=new List<BfgBlastOutcome>();int index=rngStart;
   for(int i=0;i<slots.Length;i++){
    var slot=slots[i];Bin.Require(slot!=null,"Missing BFG preview slot.");var choice=Choices.FirstOrDefault(c=>c.Type==slot.Type);Bin.Require(choice!=null,"Choose an enemy present in this ROM/project.");int health=Math.Max(0,choice.Health);var item=new BfgBlastOutcome{Slot=i,Type=choice.Type,Name=choice.Name,InitialHealth=health,Health=health,State=!slot.Enabled?"Disabled":health<=0?"Already dead":!slot.ClearSight?"Blocked":"Survives"};
    if(slot.Enabled&&slot.ClearSight&&health>0){item.RngIndex=index&255;item.Damage=NativeDamage(DamageWord,random[index++&255]);item.Health=Math.Max(0,health-item.Damage);if(item.Health==0)item.State="Killed";item.DamageRangeResult=health<=MinimumDamage?"Always killed by this damage range":health>MaximumDamage?"Always survives this damage range":"Survival depends on the damage roll";}result.Add(item);
   }
   return result.ToArray();
  }
 }
}
