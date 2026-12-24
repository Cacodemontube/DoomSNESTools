using System.Collections.Generic;
namespace DoomSNESed {
 // Native state-selection primitive used by the Run-button crouch program.
 // R0=held,R4=previous crouch,R2=signed clearance,R3=dead.
 // Returns R0=active,R6=collision height,R7=eye target. Others/RAM preserved.
 public static class PlayerCrouchStateCode {
  public const int Size=64,StandingEye=42,CrouchingEye=21,StandingHeight=56,CrouchingHeight=28;
  static int Branch(List<byte> c,int op){int at=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return at;}
  static void Target(List<byte> c,int at,int target){int delta=target-at-2;Bin.Require(delta>=-128&&delta<=127,"Crouch branch exceeds range.");c[at+1]=(byte)delta;}
  public static byte[] Build(){
   var c=new List<byte>{0xa6,0,0xb3,0x3f,0x66};int dead=Branch(c,8);
   c.AddRange(new byte[]{0xb0,0x3f,0x66});int held=Branch(c,8);
   c.AddRange(new byte[]{0xb4,0x3f,0x66});int released=Branch(c,9);
   c.AddRange(new byte[]{0xb2,0x3f,0x66});int negative=Branch(c,11);
   c.AddRange(new byte[]{0xa6,56,0xb2,0x3f,0x66});int low=Branch(c,12);
   Target(c,dead,c.Count);Target(c,released,c.Count);c.AddRange(new byte[]{0xa0,0,0xa6,56,0xa7,StandingEye,0x9b,1});
   Target(c,held,c.Count);Target(c,negative,c.Count);Target(c,low,c.Count);c.AddRange(new byte[]{0xa0,1,0xa6,28,0xa7,CrouchingEye,0x9b,1});
   Bin.Require(c.Count<=Size,"Crouch selector exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
