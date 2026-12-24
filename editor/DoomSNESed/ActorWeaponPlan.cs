using System;using System.Linq;
namespace DoomSNESed {
 public enum ActorWeaponEvent {None,Fire,SoundOnly,ConditionalRefire}
 public sealed class ActorWeaponFrame {
  public int Source,Function,Ticks,Sprite,Sound;public ActorWeaponEvent Event;
 }
 // Verified player-weapon semantics used to build independent actor scripts.
 // This is a plan, not an installer: player-only view/trigger callbacks cannot
 // be copied directly into an enemy queue. See DoomFX rlweapons2.a/3.a.
 public sealed class ActorWeaponPlan {
  public int SoundCount=107;public int Weapon,Damage,Sound;public ActorNativeAttack Attack;public ActorWeaponFrame[] Frames;
  public int CycleTicks{get{return Frames.Sum(f=>f.Ticks);}}
  public int FireCount{get{return Frames.Count(f=>f.Event==ActorWeaponEvent.Fire);}}
  static readonly int[] FireFrames={0,0,1,0,0,3,0,2};
  static readonly ActorNativeAttack[] Actions={ActorNativeAttack.Melee,ActorNativeAttack.Hitscan,ActorNativeAttack.Hitscan,ActorNativeAttack.Melee,ActorNativeAttack.Hitscan,ActorNativeAttack.Rocket,ActorNativeAttack.Plasma,ActorNativeAttack.BFG};
  public static ActorWeaponPlan Read(byte[] source,EngineSettings settings,int weapon){var catalog=AddedSoundCatalog.Find(source);return Read(source,settings,weapon,catalog==null?107:107+catalog.Sounds.Length);}
  internal static ActorWeaponPlan Read(byte[] source,EngineSettings settings,int weapon,int soundCount,AddedSoundProject soundDraft=null){
   Bin.Require(soundCount>=107&&soundCount<=120,"Invalid actor weapon sound context.");
   Bin.Require(weapon>=0&&weapon<8,"Choose one of the eight native player weapons.");Bin.Require(settings!=null,"Missing weapon settings.");var definition=WeaponEngine.Weapons[weapon];WeaponEngine.Verify(source,definition);
   int speed=WeaponEngine.Get(settings,source,definition);Bin.Require(speed>=25&&speed<=400,"Weapon firing speed must be25..400 percent.");if(soundDraft!=null)Bin.Require(SoundChoiceCatalog.For(source,soundDraft).Count==soundCount,"Actor weapon draft count differs.");int sound=soundDraft==null?WeaponSounds.Get(settings,source,weapon,soundCount):WeaponSounds.GetDraft(settings,source,weapon,soundDraft);Bin.Require(sound>=0&&sound<soundCount,"Invalid weapon sound.");
   var result=new ActorWeaponPlan{SoundCount=soundCount,Weapon=weapon,Attack=Actions[weapon],Sound=sound,Damage=weapon<5?WeaponDamage.Get(settings,source,weapon,false):0,Frames=new ActorWeaponFrame[definition.Count]};
   for(int i=0;i<definition.Count;i++){
    int p=definition.First+i*6;var kind=i==FireFrames[weapon]?ActorWeaponEvent.Fire:(weapon==3||weapon==4)&&i==1?ActorWeaponEvent.SoundOnly:weapon==6&&i==2?ActorWeaponEvent.ConditionalRefire:ActorWeaponEvent.None;
    int effect=sound;if(kind==ActorWeaponEvent.SoundOnly){int changed;bool staged=settings.Values!=null&&settings.Values.TryGetValue(WeaponSounds.Key(weapon),out changed);effect=staged?settings.Values[WeaponSounds.Key(weapon)]:source[WeaponSounds.Addresses[weapon][1]];if(soundDraft!=null)effect=staged?soundDraft.MapReferenceEffect(effect):soundDraft.MapSourceEffect(effect);Bin.Require(effect>=0&&effect<soundCount,"Invalid secondary weapon sound.");}
    result.Frames[i]=new ActorWeaponFrame{Source=p,Function=Bin.U16(source,p),Sprite=source[p+3],Ticks=Math.Max(1,Math.Min(127,(source[p+2]*100+speed/2)/speed)),Event=kind,Sound=kind==ActorWeaponEvent.Fire||kind==ActorWeaponEvent.SoundOnly?effect:-1};
   }
   return result;
  }
 }
}
