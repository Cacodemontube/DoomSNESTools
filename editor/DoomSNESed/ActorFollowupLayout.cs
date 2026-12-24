using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Private graph relocation primitive. Source snapshots are immutable and all
 // outputs are returned together; callers reserve/write their destinations.
 public static class ActorFollowupLayout {
  static void Disjoint(int[] payloads,int[] sizes){for(int i=0;i<payloads.Length;i++)for(int j=0;j<i;j++)Bin.Require(payloads[i]+sizes[i]-16<=payloads[j]-16||payloads[j]+sizes[j]-16<=payloads[i]-16,"Actor sound graph allocations overlap.");}
  public static void Rebase(byte[] near,byte[] behavior,int oldBehavior,byte[] sound,int oldSound,byte[] refire,int oldRefire,int newBehavior,int newSound,int newRefire,out byte[] movedNear,out byte[] movedBehavior,out byte[] movedSound,out byte[] movedRefire){
   var state=ActorBehaviorOwnedFormat.Read(near,behavior,oldBehavior);Bin.Require(behavior[72]>=4&&behavior[72]<=5&&ActorBehaviorOwnedFormat.FollowupPayload(behavior)==oldSound&&ActorBehaviorOwnedFormat.RefirePayload(behavior)==oldRefire,"Actor follow-up ownership graph differs.");var sounds=ActorFollowupOwnedFormat.Read(sound,oldSound);bool hasRefire=oldRefire!=0;Bin.Require(hasRefire==(refire!=null)&&hasRefire==(newRefire!=0),"Actor sound graph refire dependency differs.");
   if(hasRefire){var policy=ActorRefireOwnedFormat.Read(refire,oldRefire);Bin.Require(new ActorBlastPolicy(policy).Data().SequenceEqual(new ActorBlastPolicy(state).Data()),"Actor sound graph policies differ.");}
   var sizes=new List<int>{behavior.Length,sound.Length};var old=new List<int>{oldBehavior,oldSound};var next=new List<int>{newBehavior,newSound};if(hasRefire){sizes.Add(refire.Length);old.Add(oldRefire);next.Add(newRefire);}Disjoint(old.ToArray(),sizes.ToArray());Disjoint(next.ToArray(),sizes.ToArray());
   int version=(newSound>>16)==30?5:behavior[72],soundVersion=Bin.U16(sound,24)==4?4:(newSound>>16)==30?3:Bin.U16(sound,24);byte[] b=ActorBehaviorOwnedFormat.Build(newBehavior,state,version,newRefire,newSound),s=ActorFollowupOwnedFormat.Build(newSound,sounds,soundVersion,soundVersion>=3&&Bin.U16(sound,40)==1?Bin.U16(sound,32):0,soundVersion>=3&&Bin.U16(sound,40)==0,ActorFollowupOwnedFormat.Count(sound)),r=hasRefire?ActorRefireOwnedFormat.Build(newRefire,state):null,n=ActorBehaviorOwnedFormat.Near(newBehavior,state.OriginalLedges,version,newRefire,newSound);
   Bin.Require(b.Length==behavior.Length&&s.Length==sound.Length&&(!hasRefire||r.Length==refire.Length),"Actor sound graph relocation changed allocation sizes.");ActorBehaviorOwnedFormat.Read(n,b,newBehavior);ActorFollowupOwnedFormat.Read(s,newSound);if(hasRefire)ActorRefireOwnedFormat.Read(r,newRefire);
   movedNear=n;movedBehavior=b;movedSound=s;movedRefire=r;
  }
 }
}




