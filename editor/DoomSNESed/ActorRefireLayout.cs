using System;using System.Linq;
namespace DoomSNESed {
 // Rebuild both nodes from immutable source data before a compactor writes
 // either destination. This also handles destinations overlapping old nodes.
 public static class ActorRefireLayout {
  public static void Rebase(byte[] near,byte[] behavior,int oldBehaviorPayload,byte[] refire,int oldRefirePayload,int newBehaviorPayload,int newRefirePayload,out byte[] newNear,out byte[] newBehavior,out byte[] newRefire){
   var state=ActorBehaviorOwnedFormat.Read(near,behavior,oldBehaviorPayload);
   Bin.Require(behavior[72]==3&&0x1f0000+Bin.U16(behavior,48)==oldRefirePayload,"Actor refire ownership graph differs.");
   var refireState=ActorRefireOwnedFormat.Read(refire,oldRefirePayload);
   Bin.Require(new ActorBlastPolicy(state).Data().SequenceEqual(new ActorBlastPolicy(refireState).Data()),"Actor refire ownership policies differ.");
   byte[] b=ActorBehaviorOwnedFormat.Build(newBehaviorPayload,state,3,newRefirePayload),r=ActorRefireOwnedFormat.Build(newRefirePayload,state);
   Bin.Require(b.Length==behavior.Length&&r.Length==refire.Length,"Actor refire relocation changed allocation sizes.");
   Bin.Require(newBehaviorPayload+b.Length-16<=newRefirePayload-16||newRefirePayload+r.Length-16<=newBehaviorPayload-16,"Actor refire destinations overlap.");
   byte[] n=ActorBehaviorOwnedFormat.Near(newBehaviorPayload,state.OriginalLedges,3,newRefirePayload);
   ActorBehaviorOwnedFormat.Read(n,b,newBehaviorPayload);ActorRefireOwnedFormat.Read(r,newRefirePayload);
   newNear=n;newBehavior=b;newRefire=r;
  }
 }
}
