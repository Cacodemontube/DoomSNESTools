using System;using System.Linq;
namespace DoomSNESed {
 // Address-independent state for the general actor behavior format. The
 // export/UI adapter will populate this from original and added actor edits.
 public sealed class ActorBehaviorState {
  public int OriginalLedges;public byte[] Modes=new byte[256];public byte[][] Targets=Enumerable.Range(0,256).Select(i=>new byte[32]).ToArray();
  public static ActorBehaviorState FromSource(byte[] source){var installed=ActorBehaviorOwnedFormat.State(source);if(installed!=null)return installed.Clone();EnemyLedges.Verify(source);var masks=EnemyBehaviorSettings.Original(source);var targets=EnemyBehaviorSettings.TargetMasks(source);var state=new ActorBehaviorState{OriginalLedges=masks[0]};for(int i=0;i<9;i++){state.Modes[6+i]=(byte)((masks[2]&(1<<i))!=0?2:(masks[1]&(1<<i))!=0?1:0);for(int target=0;target<9;target++)if((targets[i]&(1<<target))!=0)state.SetTarget(6+i,6+target,true);}return state;}
  public void Validate(){Bin.Require(OriginalLedges>=0&&OriginalLedges<=511&&Modes!=null&&Modes.Length==256&&Modes.All(m=>m<=2)&&Targets!=null&&Targets.Length==256&&Targets.All(b=>b!=null&&b.Length==32),"Expected256 valid actor behavior modes and target sets.");}
  public ActorBehaviorState Clone(){Validate();return new ActorBehaviorState{OriginalLedges=OriginalLedges,Modes=(byte[])Modes.Clone(),Targets=Targets.Select(b=>(byte[])b.Clone()).ToArray()};}
  public bool HasTarget(int actor,int target){ValidateType(actor);ValidateType(target);Validate();return (Targets[actor][target/8]&(1<<(target&7)))!=0;}
  public void SetTarget(int actor,int target,bool enabled){ValidateType(actor);ValidateType(target);Validate();if(enabled)Targets[actor][target/8]|=(byte)(1<<(target&7));else Targets[actor][target/8]&=(byte)~(1<<(target&7));}
  static void ValidateType(int type){Bin.Require(type>=0&&type<256,"Actor type must be0..255.");}
  public ActorBehaviorState RemoveAddedType(int type,int? replacement=null){
   Validate();Bin.Require(type>=70&&type<256&&(!replacement.HasValue||replacement.Value>=0&&replacement.Value<256&&replacement.Value!=type),"Choose a surviving replacement for the removed added actor.");
   var result=new ActorBehaviorState{OriginalLedges=OriginalLedges};for(int actor=0;actor<256;actor++){if(actor==type)continue;int mappedActor=actor>type?actor-1:actor;result.Modes[mappedActor]=Modes[actor];for(int target=0;target<256;target++)if((Targets[actor][target/8]&(1<<(target&7)))!=0){int mapped=target;if(target==type){if(!replacement.HasValue)continue;mapped=replacement.Value;}if(mapped>type)mapped--;result.Targets[mappedActor][mapped/8]|=(byte)(1<<(mapped&7));}}
   return result;
  }
 }
}


