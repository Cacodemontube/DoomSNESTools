using System;using System.Linq;using System.Collections.Generic;using System.ComponentModel;
namespace DoomSNESed {
 [TypeConverter(typeof(FriendlyEnumConverter))]public enum ActorFiringMode {WeaponDefault,ContinuousWhileVisible,FixedBurst}
 public static class ActorFiringPlan {
  public const int MaximumBurst=16;
  public static void Validate(ActorFiringMode mode,int count){Bin.Require(Enum.IsDefined(typeof(ActorFiringMode),mode)&&count>=1&&count<=MaximumBurst,"Choose a firing mode and1..16 attacks per burst.");}
  static ActorWeaponFrame Copy(ActorWeaponFrame f,bool removeRefire){return new ActorWeaponFrame{Source=f.Source,Function=f.Function,Ticks=f.Ticks,Sprite=f.Sprite,Sound=f.Sound,Event=removeRefire&&f.Event==ActorWeaponEvent.ConditionalRefire?ActorWeaponEvent.None:f.Event};}
  public static ActorWeaponPlan Apply(ActorWeaponPlan original,ActorFiringMode mode,int count){
   Validate(mode,count);Bin.Require(original!=null&&original.Frames!=null&&original.Frames.Length>0&&original.FireCount==1,"Firing options require a single-cycle native weapon plan.");if(mode==ActorFiringMode.WeaponDefault)return original;
   var frames=new List<ActorWeaponFrame>();int refire=Array.FindIndex(original.Frames,f=>f.Event==ActorWeaponEvent.ConditionalRefire);
   if(mode==ActorFiringMode.ContinuousWhileVisible){frames.AddRange(original.Frames.Select(f=>Copy(f,false)));if(refire<0){var last=original.Frames.Last();frames.Add(new ActorWeaponFrame{Source=last.Source,Function=last.Function,Ticks=1,Sprite=last.Sprite,Sound=-1,Event=ActorWeaponEvent.ConditionalRefire});}}
   else for(int burst=0;burst<count;burst++){int take=refire>=0&&burst+1<count?refire:original.Frames.Length;frames.AddRange(original.Frames.Take(take).Select(f=>Copy(f,true)));}
   var result=new ActorWeaponPlan{SoundCount=original.SoundCount,Weapon=original.Weapon,Damage=original.Damage,Sound=original.Sound,Attack=original.Attack,Frames=frames.ToArray()};Bin.Require(result.FireCount==(mode==ActorFiringMode.FixedBurst?count:1)&&result.Frames.Length<=128,"Native burst animation exceeds its bounded frame budget.");return result;
  }
  // Recover a single cycle's artwork before replacing a compiled burst. This
  // preserves custom actor sprites when repeatedly changing weapons/counts.
  internal static EnemyAnimationFrame[] CycleFrames(byte[] source,MarineActorProgram program){
   var frames=ActorAttackTiming.Frames(source,program);var preset=ActorWeaponProfile.Read(program);if(preset!=ActorWeaponPreset.Custom){int count=WeaponEngine.Weapons[(int)preset].Count;if(ActorWeaponProfile.FiringMode(program)==ActorFiringMode.FixedBurst&&preset==ActorWeaponPreset.Plasma&&ActorWeaponProfile.BurstCount(program)>1)return frames.Take(2).Concat(frames.Skip(Math.Max(2,frames.Count-2))).ToArray();return frames.Take(count).ToArray();}
   var calls=ActorAttackProgram.Calls(source,program);if(calls.Count>1){var first=frames.TakeWhile(f=>f.Address<calls[1].Primary).ToArray();if(first.Length>0)return first;}return frames.ToArray();
  }
 }
}
