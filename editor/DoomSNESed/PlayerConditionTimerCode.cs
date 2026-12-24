using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Standalone native primitive; installer/owned state are not published yet.
 // R8 points to a separately signed inactive movable record (not boost state).
 // word6=stamina ticks, word10=stun ticks; R3=elapsed active VBlanks,
 // R7=run requested. R0 returns effective run permission, R4 remaining stun.
 // R3/R7/R8/R9..14 and ROM/RAM banks are preserved. Other registers/flags scratch.
 public static class PlayerConditionTimerCode {
  public const int Size=192,Energy=6,Stun=10;
  static void Word(List<byte> c,int r,int n){c.AddRange(new[]{(byte)(0xf0+r),(byte)n,(byte)(n>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new[]{(byte)op,(byte)0,(byte)1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Condition timer branch exceeds native range.");c[p+1]=(byte)d;}
  static void Address(List<byte> c,int offset){c.AddRange(new[]{(byte)0xa0,(byte)offset,(byte)0xb8,(byte)0x12,(byte)0x50});}
  public static byte[] Build(int capacity){Bin.Require(capacity>=1&&capacity<=18000,"Stamina capacity must be1..18000 native ticks.");var c=new List<byte>();Word(c,5,capacity);
   // Bound elapsed to capacity. All additions then fit an unsigned word;
   // capacities above 16383 still require unsigned comparisons after addition.
   c.AddRange(new byte[]{0xb3,0x3f,0x65});int elapsedBelow=Branch(c,0x0c);c.AddRange(new byte[]{0x26,0xb5});int elapsedDone=Branch(c,5);Target(c,elapsedBelow,c.Count);c.AddRange(new byte[]{0x26,0xb3});Target(c,elapsedDone,c.Count);
   Address(c,Stun);c.AddRange(new byte[]{0x11,0x42,0xb1,0x3f,0x63});int expired=Branch(c,0x0c);c.AddRange(new byte[]{0x21,0x63});int stunDone=Branch(c,5);Target(c,expired,c.Count);c.AddRange(new byte[]{0xa1,0});Target(c,stunDone,c.Count);c.AddRange(new byte[]{0xb1,0x32,0x24,0xb1});
   Address(c,Energy);c.AddRange(new byte[]{0x11,0x42,0xb1,0x3f,0x65});int energyBelow=Branch(c,0x0c);c.AddRange(new byte[]{0x21,0xb5});Target(c,energyBelow,c.Count);
   c.AddRange(new byte[]{0x20,0xb4});int regenerateStunned=Branch(c,8);c.AddRange(new byte[]{0x20,0xb7});int regenerateReleased=Branch(c,9);
   c.AddRange(new byte[]{0xb1,0x3f,0x66});int exhausted=Branch(c,0x0c);c.AddRange(new byte[]{0x21,0x66});int drainDone=Branch(c,5);Target(c,exhausted,c.Count);c.AddRange(new byte[]{0xa1,0});Target(c,drainDone,c.Count);c.AddRange(new byte[]{0xb1,0x32,0x20,0xb1});int zero=Branch(c,9);c.AddRange(new byte[]{0xa0,1,0x9b,1});Target(c,zero,c.Count);c.AddRange(new byte[]{0xa0,0,0x9b,1});
   Target(c,regenerateStunned,c.Count);Target(c,regenerateReleased,c.Count);c.AddRange(new byte[]{0x21,0x56,0xb1,0x3f,0x65});int regenBelow=Branch(c,0x0c);c.AddRange(new byte[]{0x21,0xb5});Target(c,regenBelow,c.Count);c.AddRange(new byte[]{0xb1,0x32,0xa0,0,0x9b,1});Bin.Require(c.Count<=Size,"Condition timer exceeds its native allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
