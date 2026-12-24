using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development effect state primitive; not installed in a ROM. R2 points to
 // a caller-owned four-byte state (factor, remaining native fields). Factors
 // 2..4 are active, 1 is neutral; remaining 65535 means until level reset.
 // R3 supplies elapsed fields. Negative elapsed values are refused unchanged.
 // Expires finite effects without underflow. Caller resets state at level start.
 // Clobbers R0,R1,R4/flags. Preserves R2,R3,R5..R14, banks and unrelated RAM.
 public static class PlayerBoostTimerCode {
  public const int Size=128;
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Effect timer branch exceeds range.");c[p+1]=(byte)d;}
  static void TimerPointer(List<byte> c){c.AddRange(new byte[]{0xa0,2,0xb2,0x11,0x50});}
  public static byte[] Build(){
   var c=new List<byte>{0x20,0xb3};int invalidElapsed=Branch(c,11);
   c.AddRange(new byte[]{0x42,0xa4,2,0x3f,0x64});int neutral=Branch(c,7);
   c.AddRange(new byte[]{0xa4,5,0x3f,0x64});int corruptFactor=Branch(c,6);
   TimerPointer(c);c.AddRange(new byte[]{0x14,0x41,0x20,0xb4});int negative=Branch(c,11);int empty=Branch(c,9);
   c.AddRange(new byte[]{0x24,0x63});int expired=Branch(c,11),exact=Branch(c,9);
   c.AddRange(new byte[]{0xb4,0x31,0x9b,1});
   Target(c,negative,c.Count);c.Add(0xd0);int indefinite=Branch(c,9);
   int reset=c.Count;foreach(int p in new[]{neutral,corruptFactor,empty,expired,exact})Target(c,p,reset);
   c.AddRange(new byte[]{0xa0,1,0x32});TimerPointer(c);c.AddRange(new byte[]{0xa0,0,0x31});
   int finish=c.Count;Target(c,invalidElapsed,finish);Target(c,indefinite,finish);c.AddRange(new byte[]{0x9b,1});while(c.Count<Size)c.Add(1);Bin.Require(c.Count==Size,"Effect timer exceeds allocation.");return c.ToArray();
  }
 }
}
