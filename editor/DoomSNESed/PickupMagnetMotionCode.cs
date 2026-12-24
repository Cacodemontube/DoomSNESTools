using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development primitive, not yet installed in ROMs. Caller must supply movable
 // pickup state and run the result through native collision/sector maintenance.
 // R7/R8=item XY, R9/R10=player XY. Returns signed integer steps in R5/R6;
 // preserves R3,R4,R7..R14, RAM, ROMB and RAMB; clobbers R0..R2 and flags.
 public static class PickupMagnetMotionCode {
  public const int Size=192,TimedSize=384;
  static void Emit(List<byte> c,params byte[] bytes){c.AddRange(bytes);}
  static int Branch(List<byte> c,int op){int at=c.Count;Emit(c,(byte)op,0,1);return at;}
  static void Target(List<byte> c,int at){int delta=c.Count-at-2;Bin.Require(delta>=-128&&delta<=127,"Attraction branch out of range.");c[at+1]=(byte)delta;}
  static void Reject(List<byte> c){Emit(c,0xa5,0,0xa6,0,0x9b,1);}
  static void Axis(List<byte> c,int source,int item,int result,int absolute,int radius){
   Emit(c,(byte)(0xb0+source),(byte)(0x10+absolute),(byte)(0x60+item));int valid=Branch(c,14);Reject(c);Target(c,valid);
   Emit(c,(byte)(0x20+result),(byte)(0xb0+absolute),(byte)(0x20+absolute),(byte)(0xb0+absolute));int positive=Branch(c,10);
   Emit(c,0xa0,0,(byte)(0x10+absolute),(byte)(0x60+absolute));Target(c,positive);
   Emit(c,0xf0,(byte)(radius+1),(byte)((radius+1)>>8),(byte)(0xb0+absolute),0x3f,0x60);int near=Branch(c,12);Reject(c);Target(c,near);
  }
  static void Clamp(List<byte> c,int result,int absolute,int step){
   Emit(c,0xa0,(byte)step,(byte)(0xb0+absolute),0x3f,0x60);int small=Branch(c,12);
   Emit(c,0x20,(byte)(0xb0+result));int positive=Branch(c,10);
   Emit(c,0xa0,0,0xa1,(byte)step,(byte)(0x10+result),0x61);int done=Branch(c,5);
   Target(c,positive);Emit(c,(byte)(0xa0+result),(byte)step);Target(c,done);Target(c,small);
  }
  static void LimitVelocity(List<byte> c,int source,int item,int velocity){
   Emit(c,(byte)(0xb0+source),0x11,(byte)(0x60+item),0x21,0xb1);int positive=Branch(c,10);
   Emit(c,0xa0,0,0x11,0x61);Target(c,positive);Emit(c,0xf0,128,0,0xb1,0x3f,0x60);int far=Branch(c,13);
   Emit(c,0xb1,0x11,0x4d,0x23,(byte)(0xb0+velocity),0x23,0xb3);int forward=Branch(c,10);
   Emit(c,0xa0,0,0x13,0x63);Target(c,forward);Emit(c,0xb3,0x3f,0x61);int fits=Branch(c,12);
   Emit(c,0x20,(byte)(0xb0+velocity));int positiveVelocity=Branch(c,10);Emit(c,0xa0,0,(byte)(0x10+velocity),0x61);int done=Branch(c,5);
   Target(c,positiveVelocity);Emit(c,(byte)(0x20+velocity),0xb1);Target(c,done);Target(c,fits);Target(c,far);
  }
  // Native 8.8 VX/VY using FPSRatio at RAM8. Clamps excessive frame ratios to
  // 8x and clamps travel to the remaining integer XY distance. R3/R4 clobbered
  // by native LMULT; R7..R14, RAM and both banks remain unchanged.
  public static byte[] BuildTimed(int radius,int step){byte[] core=Build(radius,step);int last=Array.LastIndexOf(core,(byte)0x9b);var c=new List<byte>();for(int i=0;i<last;i++)c.Add(core[i]);
   Emit(c,0x22,0xb6,0x3d,0xa6,4,0xf1,0,8,0xb6,0x3f,0x61);int normal=Branch(c,12);Emit(c,0x26,0xb1);Target(c,normal);
   Emit(c,0xb5,0x3d,0x9f,0x25,0xb4,0xb2,0x3d,0x9f,0x26,0xb4);
   LimitVelocity(c,9,7,5);LimitVelocity(c,10,8,6);Emit(c,0x9b,1);
   Bin.Require(c.Count<=TimedSize,"Timed attraction motion exceeds allocation.");while(c.Count<TimedSize)c.Add(1);return c.ToArray();
  }
  public static byte[] Build(int radius,int step){
   Bin.Require(radius>=0&&radius<=1024&&step>=1&&step<=8,"Attraction radius must be0..1024 and step1..8.");var c=new List<byte>();
   if(radius==0)Reject(c);else{
    Axis(c,9,7,5,1,radius);Axis(c,10,8,6,2,radius);
    // Native Doom-style approximate distance: max(absX,absY)+min/2.
    Emit(c,0xb1,0x3f,0x62);int yMajor=Branch(c,7);
    Emit(c,0xb2,0x10,3,0x20,0x51);int measured=Branch(c,5);
    Target(c,yMajor);Emit(c,0xb1,0x10,3,0x20,0x52);Target(c,measured);
    Emit(c,0xf1,(byte)(radius+1),(byte)((radius+1)>>8),0x3f,0x61);int near=Branch(c,12);Reject(c);Target(c,near);
    // Recover absolute X; the distance comparison used R1 as a constant.
    Emit(c,0x21,0xb5,0x21,0xb1);int positive=Branch(c,10);Emit(c,0xa0,0,0x11,0x61);Target(c,positive);
    Clamp(c,5,1,step);Clamp(c,6,2,step);Emit(c,0x9b,1);
   }
   Bin.Require(c.Count<=Size,"Attraction motion primitive exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
