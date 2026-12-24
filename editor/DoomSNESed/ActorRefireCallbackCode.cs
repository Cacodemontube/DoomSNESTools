using System;using System.Linq;
namespace DoomSNESed {
 // Private animation callback prototype, not an installed owned format.
 // Inline script operand is the owned 16-bit refire animation address.
 // Native VM has already reset R5 underflow. R4 is dead image scratch;
 // R5..R13 and banks survive, R14 becomes loop or operand+2 recovery cursor.
 public static class ActorRefireCallbackCode {
  public const int NearOffset=208,NearAddress=0x8000+EnemyLedges.Start+NearOffset,NearSize=14,Prefix=128;
  public static byte[] Near(int payload){
   Bin.Require(payload>=0x1f0010&&payload<0x200000,"Refire callback must fit bank5F.");
   return new byte[]{0x28,0x14,0xf0,(byte)payload,(byte)(payload>>8),0xa8,0x5f,0x3d,0x98,1,0x22,0x1b,0x9b,1};
  }
  public static byte[] InstallPrivateNear(byte[] existing,int payload){Bin.Require(existing!=null&&existing.Length==256&&existing.Skip(NearOffset).Take(NearSize).All(b=>b==1),"Refire callback near space is occupied.");var copy=(byte[])existing.Clone();Buffer.BlockCopy(Near(payload),0,copy,NearOffset,NearSize);return copy;}
  public static byte[] Build(int payload,ActorBehaviorState state){
   Bin.Require(payload>=0x1f0010&&payload<0x200000,"Refire callback must fit bank5F.");int address=payload&65535;byte[] eligible=ActorRefireEligibilityCode.Build(address+Prefix,state);int queue=(Prefix+eligible.Length+1)&~1;byte[] enqueue=ActorRefireTargetQueueCode.Build(address+queue);Bin.Require(payload+queue+enqueue.Length<=0x200000,"Refire callback exceeds bank5F.");var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(0x2b,0x18); // R8 now holds native R11; R4 holds original queue R8.
   c.Call("eligibility","eligible");c.Emit(0x20,0xb0);c.If(9,"recover");c.Call("queue","queued");c.Emit(0x20,0xb0);c.If(9,"recover");
   c.Emit(0xef,0x20,0x11,0xde,0xef,0x4d,0x20,0xc1,0x20,0x1e);c.Jump("return");
   c.Mark("recover");c.Emit(0xde,0xde);
   c.Mark("return");c.Emit(0x28,0x12,0x24,0x18);c.Word(0,NearAddress+10);c.Word(11,0);c.Emit(0x3d,0x9b,1);
   Bin.Require(c.Bytes.Count<=Prefix,"Refire callback overlaps eligibility predicate.");while(c.Bytes.Count<Prefix)c.Emit(1);c.Mark("eligibility");c.Emit(eligible);while(c.Bytes.Count<queue)c.Emit(1);c.Mark("queue");c.Emit(enqueue);c.Finish();return c.Bytes.ToArray();
  }
 }
}
