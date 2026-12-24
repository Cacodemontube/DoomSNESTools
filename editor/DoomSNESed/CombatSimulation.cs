using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public sealed class CombatSampleEvent {public double Time,SoundDuration=1;public int Target=-1,Damage,Sound;public bool Program,Impact,Radius,Pain,Idle;}
 public sealed class CombatSampleFlight {public double Start,End;public WeaponProjectile Projectile;}
 // A three-visible-target reference scene. Native packed damage, animation
 // delays and rlradius.a's square radius/BFG rule; representative random rolls.
 // BSP occlusion, arbitrary game AI and the engine's global RNG are not run.
 public sealed class CombatSimulation {
  public readonly List<CombatSampleEvent> Events=new List<CombatSampleEvent>();
  public readonly List<CombatSampleFlight> Flights=new List<CombatSampleFlight>();
  public readonly int[] PoseTicks,PoseImages;public readonly int InitialHealth,CycleTicks,Shots,Spacing;
  public readonly WeaponDefinition Weapon;public readonly WeaponProjectile? Projectile;public readonly EnemyDefinition Enemy;
  public readonly double Duration;public readonly int DamageWord,RadiusDamageWord;public readonly bool BfgRadius;
  public readonly NativeProjectileProgram CustomProjectile;public readonly string CustomProjectileName;
  public readonly bool Melee,InReach;
  public readonly int Reach,HeightLimit,Distance,Elevation;
  public readonly bool IdleOnly,ChainsawReady;public readonly double ReadyLead;readonly int[] idleTicks,idleImages;
  public CombatSimulation(Rom rom,EngineSettings settings,WeaponDefinition weapon,WeaponProjectile? projectile,EnemyDefinition enemy,int spacing,bool automatic,AudioProject audio,bool idleOnly=false,bool includeReady=false,int distance=32,int elevation=0){
   Bin.Require(rom!=null&&settings!=null&&enemy!=null&&spacing>=16&&spacing<=128,"Invalid combat reference scene.");Weapon=weapon;Enemy=enemy;Spacing=spacing;InitialHealth=EnemyEngine.Get(settings,rom.Bytes,enemy,"health");Bin.Require(InitialHealth>=1,"Choose a living enemy for the combat preview.");
   Melee=MeleeReach.IsMelee(weapon)&&!projectile.HasValue;
   if(Melee){
    Distance=distance;Elevation=elevation;
    Reach=MeleeReach.Get(settings,rom.Bytes,weapon.Index==0?0:1);
    HeightLimit=MeleeReach.Get(settings,rom.Bytes,2);
    InReach=MeleeReach.Hits(Reach,HeightLimit,distance,elevation);
   }
   Projectile=projectile??(weapon!=null&&weapon.Index>=5?(WeaponProjectile?)((WeaponProjectile)WeaponProjectiles.Get(settings,rom.Bytes,weapon.Index)):null);
   if(weapon!=null&&weapon.Index>=5&&!projectile.HasValue){var draft=settings.Projectiles??NativeProjectileProject.Capture(rom);string key=draft.Assignments[weapon.Index-5];if(key!=null){var entry=draft.Entries.Single(e=>e.Key==key);CustomProjectile=entry.Program.Relocate(0x1f0010,256,120);CustomProjectileName=entry.Name;}}
   if(weapon!=null){int speed=WeaponEngine.Get(settings,rom.Bytes,weapon),mask=WeaponAnimation.Get(settings,rom.Bytes,weapon);PoseTicks=Enumerable.Range(0,weapon.Count).Select(i=>Math.Max(1,Math.Min(127,(rom.Bytes[weapon.First+i*6+2]*100+speed/2)/speed))).ToArray();PoseImages=Enumerable.Range(0,weapon.Count).Select(i=>((mask&(1<<i))!=0?WeaponEngine.OriginalFrame(weapon,i):WeaponEngine.ReadyFrame(rom.Bytes,weapon))/4).ToArray();}
   else{PoseTicks=new[]{30};PoseImages=new[]{0};}CycleTicks=PoseTicks.Sum();
   DamageWord=CustomProjectile!=null?CustomProjectile.Damage:Projectile.HasValue?(Projectile.Value==WeaponProjectile.BFG?BfgBlastSettings.ImpactDamage(settings,rom.Bytes):ProjectileEngine.Get(settings,rom.Bytes,Projectile.Value)):WeaponDamage.Get(settings,rom.Bytes,weapon.Index,false);
   bool blast=CustomProjectile!=null?CustomProjectile.DeathAction==0x90ca:Projectile.HasValue&&(Projectile.Value==WeaponProjectile.Rocket||Projectile.Value==WeaponProjectile.BFG);
   BfgRadius=blast&&(DamageWord>>8)==127;
   RadiusDamageWord=CustomProjectile==null&&BfgRadius&&BfgBlastSettings.Custom(settings,rom.Bytes)?BfgBlastSettings.Damage(settings,rom.Bytes):DamageWord;
   IdleOnly=idleOnly&&weapon!=null;ChainsawReady=weapon!=null&&weapon.Index==3&&(includeReady||IdleOnly);ReadyLead=ChainsawReady&&!IdleOnly?.8:0;
   if(ChainsawReady){idleTicks=new int[2];idleImages=new int[2];for(int i=0;i<2;i++){int p=weapon.First-12+i*6;idleTicks[i]=rom.Bytes[p+2];idleImages[i]=rom.Bytes[p+3]/4;Bin.Require(idleTicks[i]>0&&idleTicks[i]<128&&idleImages[i]<4,"Unsupported chainsaw ready animation.");}}
   double cycle=Math.Max(.02,CycleTicks/60.0);Shots=IdleOnly?0:automatic?Math.Max(1,Math.Min(256,(int)(10/cycle))):1;var random=new Random(19);int[] health=Enumerable.Repeat(InitialHealth,3).ToArray();
   int firePose=weapon==null?0:weapon.Index==2?1:weapon.Index==5?3:weapon.Index==7?2:0;
   var pending=new List<CombatSampleEvent>();
   for(int shot=0;shot<Shots;shot++){
    double fire=ReadyLead+shot*cycle+(weapon==null?0:PoseTicks.Take(firePose).Sum()/60.0);
    if(weapon!=null){
     int sound=WeaponSounds.GetDraft(settings,rom.Bytes,weapon.Index,audio==null?null:audio.Added);
     // _RLFG5800 suppresses the punch effect on a miss.
     if(!Melee||InReach||sound!=20)pending.Add(new CombatSampleEvent{Time=fire,Sound=sound,SoundDuration=ChainsawReady?cycle:1});
    }
    if(Melee&&!InReach)continue;
    double hit=fire;if(Projectile.HasValue){double speed=CustomProjectile!=null?1:ProjectileSpeed.Get(settings,rom.Bytes,Projectile.Value)/8.0;hit+=.9/speed;Flights.Add(new CombatSampleFlight{Start=fire,End=hit,Projectile=Projectile.Value});int program=CustomProjectile!=null?CustomProjectile.ImpactSound:Bin.U16(rom.Bytes,0x1f0000+(int)Projectile.Value+23);if(CustomProjectile!=null)AddCustomSound(pending,hit,program);else if(EnemySounds.IsProgram(program))pending.Add(new CombatSampleEvent{Time=hit,Sound=program,Program=true});if(weapon==null){int launch=Bin.U16(rom.Bytes,0x1f0000+(int)Projectile.Value+15);if(EnemySounds.IsProgram(launch))pending.Add(new CombatSampleEvent{Time=fire,Sound=launch,Program=true});}}
    if(CustomProjectile!=null)AddCustomSound(pending,fire,CustomProjectile.LaunchSound);
    pending.Add(new CombatSampleEvent{Time=hit,Target=0,Impact=true});
    if(blast)for(int target=0;target<3;target++)if(BfgRadius||NativeBlastSettings.ContainsTarget(settings,rom.Bytes,target*spacing,0,0x5ab4+target*38))pending.Add(new CombatSampleEvent{Time=hit+.2,Target=target,Radius=true});
   }
   foreach(var ev in pending.OrderBy(e=>e.Time)){
    if(ev.Target>=0){if(health[ev.Target]<=0)continue;int damage=ev.Radius?RadiusDamageWord:DamageWord;ev.Damage=(damage>>8)*((random.Next(256)&(damage&255))+1);health[ev.Target]=Math.Max(0,health[ev.Target]-ev.Damage);ev.Pain=health[ev.Target]>0&&ev.Damage>0&&random.Next(256)<EnemyEngine.Get(settings,rom.Bytes,enemy,"painChance");if(ev.Damage>0&&(health[ev.Target]==0||ev.Pain)){int sound=EnemyEngine.Get(settings,rom.Bytes,enemy,health[ev.Target]==0?"deathSound":"painSound");if(EnemySounds.IsProgram(sound))Events.Add(new CombatSampleEvent{Time=ev.Time,Sound=sound,Program=true});}}
    Events.Add(ev);
   }
   Duration=IdleOnly?6:Math.Max(ReadyLead+cycle*Shots,Events.Select(e=>e.Time).DefaultIfEmpty(0).Max())+2;
   if(ChainsawReady){int sound=WeaponSounds.ChainsawIdle(rom.Bytes,audio==null?null:audio.Added);if(IdleOnly)Events.Add(new CombatSampleEvent{Time=0,Sound=sound,Idle=true,SoundDuration=Duration});else{Events.Add(new CombatSampleEvent{Time=0,Sound=sound,Idle=true,SoundDuration=ReadyLead});double end=ReadyLead+cycle*Shots;Events.Add(new CombatSampleEvent{Time=end,Sound=sound,Idle=true,SoundDuration=Duration-end});}}
  }
  static void AddCustomSound(List<CombatSampleEvent> events,double time,int selector){if(selector==0||selector==(int)ActorVoice.None)return;bool direct=(selector&0xff00)==0xfe00;events.Add(new CombatSampleEvent{Time=time,Sound=direct?selector&255:selector,Program=!direct});}
  public int Health(int target,double seconds){return Math.Max(0,InitialHealth-Events.Where(e=>e.Target==target&&e.Time<=seconds).Sum(e=>e.Damage));}
  public double LastHit(int target,double seconds){return Events.Where(e=>e.Target==target&&e.Damage>0&&e.Time<=seconds).Select(e=>e.Time).DefaultIfEmpty(-100).Max();}
  public double LastPain(int target,double seconds){return Events.Where(e=>e.Target==target&&e.Pain&&e.Time<=seconds).Select(e=>e.Time).DefaultIfEmpty(-100).Max();}
  public double DeathTime(int target){int health=InitialHealth;foreach(var e in Events.Where(e=>e.Target==target)){health-=e.Damage;if(health<=0)return e.Time;}return double.PositiveInfinity;}
  public int WeaponImage(double seconds){if(Weapon==null)return 0;if(IdleOnly||seconds<ReadyLead||seconds>=ReadyLead+CycleTicks*Shots/60.0){if(!ChainsawReady)return 0;double start=seconds>=ReadyLead+CycleTicks*Shots/60.0?ReadyLead+CycleTicks*Shots/60.0:0;int idle=(int)(Math.Max(0,seconds-start)*60)%idleTicks.Sum();for(int i=0;i<idleTicks.Length;i++){if(idle<idleTicks[i])return idleImages[i];idle-=idleTicks[i];}return idleImages[0];}int tick=(int)((seconds-ReadyLead)*60)%CycleTicks;for(int i=0;i<PoseTicks.Length;i++){if(tick<PoseTicks[i])return PoseImages[i];tick-=PoseTicks[i];}return 0;}
 }
}
