using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class ActorWeaponFlowNode {
  public int Frame,Ticks,Next,Refire=-1;public ActorWeaponEvent Event;
 }
 // Address-independent control flow for the actor script compiler. A Plasma
 // trigger decision precedes its recovery-frame hold; accepting it jumps to
 // the firing state without consuming recovery ticks. Native actor trigger
 // eligibility/LOS and the conditional callback installer are separate work.
 public sealed class ActorWeaponFlow {
  public ActorWeaponFlowNode[] Nodes;
  public static ActorWeaponFlow Build(ActorWeaponPlan plan){
   Bin.Require(plan!=null&&plan.Frames!=null&&plan.Frames.Length>0&&plan.Frames.All(f=>f!=null&&f.Ticks>=1&&f.Ticks<=127&&Enum.IsDefined(typeof(ActorWeaponEvent),f.Event)),"Invalid weapon control-flow input.");
   var nodes=new List<ActorWeaponFlowNode>();for(int i=0;i<plan.Frames.Length;i++){
    var frame=plan.Frames[i];if(frame.Event==ActorWeaponEvent.ConditionalRefire)nodes.Add(new ActorWeaponFlowNode{Frame=i,Ticks=0,Event=frame.Event,Next=nodes.Count+1,Refire=0});
    nodes.Add(new ActorWeaponFlowNode{Frame=i,Ticks=frame.Ticks,Event=frame.Event==ActorWeaponEvent.ConditionalRefire?ActorWeaponEvent.None:frame.Event,Next=nodes.Count+1});
   }
   nodes[nodes.Count-1].Next=-1;return new ActorWeaponFlow{Nodes=nodes.ToArray()};
  }
 }
}
