using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class ActorLedgeGraph {
  public byte[] Near,Behavior,Ledge,Sound,Refire;
  public int BehaviorPayload,LedgePayload,SoundPayload,RefirePayload;
 }
 // Private graph primitive: validate complete source ownership before building
 // all destinations. No source mutation, including swaps of old node ranges.
 public static class ActorLedgeLayout {
  static void Disjoint(ActorLedgeGraph g){var p=new List<int>{g.BehaviorPayload,g.LedgePayload};var n=new List<int>{g.Behavior.Length,g.Ledge.Length};if(g.Sound!=null){p.Add(g.SoundPayload);n.Add(g.Sound.Length);}if(g.Refire!=null){p.Add(g.RefirePayload);n.Add(g.Refire.Length);}for(int i=0;i<p.Count;i++)for(int j=0;j<i;j++)Bin.Require(p[i]+n[i]-16<=p[j]-16||p[j]+n[j]-16<=p[i]-16,"Actor ledge graph allocations overlap.");}
  public static ActorBehaviorState Validate(ActorLedgeGraph g){
   Bin.Require(g!=null&&g.Behavior!=null&&g.Ledge!=null,"Incomplete actor ledge graph.");var state=ActorBehaviorOwnedFormat.Read(g.Near,g.Behavior,g.BehaviorPayload);Bin.Require(g.Behavior[72]==6&&ActorBehaviorOwnedFormat.LedgePayload(g.Behavior)==g.LedgePayload&&ActorBehaviorOwnedFormat.FollowupPayload(g.Behavior)==g.SoundPayload&&ActorBehaviorOwnedFormat.RefirePayload(g.Behavior)==g.RefirePayload,"Actor ledge graph links differ.");var types=ActorLedgeOwnedFormat.Read(g.Ledge,g.LedgePayload);int mask=0;for(int i=0;i<9;i++)if(types.Contains(i+6))mask|=1<<i;Bin.Require(mask==state.OriginalLedges,"Original enemy ledge policy differs from behavior.");Bin.Require((g.Sound!=null)==(g.SoundPayload!=0)&&(g.Refire!=null)==(g.RefirePayload!=0),"Actor ledge graph dependency set differs.");if(g.Sound!=null)ActorFollowupOwnedFormat.Read(g.Sound,g.SoundPayload);if(g.Refire!=null)Bin.Require(new ActorBlastPolicy(ActorRefireOwnedFormat.Read(g.Refire,g.RefirePayload)).Data().SequenceEqual(new ActorBlastPolicy(state).Data()),"Actor ledge/refire policies differ.");Disjoint(g);return state;
  }
  internal static int[] Types(ActorLedgeGraph source,ActorBehaviorState state){return Enumerable.Range(6,9).Where(t=>(state.OriginalLedges&(1<<(t-6)))!=0).Concat(ActorLedgeOwnedFormat.Read(source.Ledge,source.LedgePayload).Where(t=>t>=70)).ToArray();}
  public static ActorLedgeGraph Rebase(ActorLedgeGraph source,int behavior,int ledge,int sound=0,int refire=0,ActorBehaviorState replacement=null){
   var state=Validate(source);if(replacement!=null){replacement.Validate();state=replacement.Clone();}Bin.Require((source.Sound!=null)==(sound!=0)&&(source.Refire!=null)==(refire!=0),"Relocation cannot change actor ledge dependencies.");var next=new ActorLedgeGraph{BehaviorPayload=behavior,LedgePayload=ledge,SoundPayload=sound,RefirePayload=refire};next.Behavior=ActorBehaviorOwnedFormat.Build(behavior,state,6,refire,sound,ledge);next.Near=ActorBehaviorOwnedFormat.Near(behavior,state.OriginalLedges,6,refire,sound,ledge);next.Ledge=ActorLedgeOwnedFormat.Build(ledge,Types(source,state));
   if(source.Sound!=null){int v=Bin.U16(source.Sound,24)==4?4:(sound>>16)==30?3:Bin.U16(source.Sound,24);next.Sound=ActorFollowupOwnedFormat.Build(sound,ActorFollowupOwnedFormat.Read(source.Sound,source.SoundPayload),v,v>=3&&Bin.U16(source.Sound,40)==1?Bin.U16(source.Sound,32):0,v>=3&&Bin.U16(source.Sound,40)==0,ActorFollowupOwnedFormat.Count(source.Sound));}if(source.Refire!=null)next.Refire=ActorRefireOwnedFormat.Build(refire,state);
   Bin.Require((replacement!=null||next.Behavior.Length==source.Behavior.Length&&next.Ledge.Length==source.Ledge.Length)&&(source.Sound==null||next.Sound.Length==source.Sound.Length)&&(replacement!=null||source.Refire==null||next.Refire.Length==source.Refire.Length),"Actor ledge relocation changed allocation sizes.");Validate(next);return next;
  }
 }
}


