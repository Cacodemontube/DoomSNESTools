using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development primitive only: the caller must establish player ownership and
 // an active effect before calling. It is not installed by EnginePatches yet.
 // R4 = nonnegative damage; returns min(damage * factor,32767) in R4.
 // Corrupt negative damage returns zero. R0/flags are scratch; all other
 // registers, RAM and bank selectors are preserved. R11 is the return address.
 public static class PlayerBoostDamageCode {
  public const int Size=64;
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Damage boost branch exceeds range.");c[p+1]=(byte)d;}
  public static byte[] Build(int factor){
   Bin.Require(factor>=1&&factor<=4,"Damage multiplier must be 1..4.");
   var c=new List<byte>{0x20,0xb4};int negative=Branch(c,11);
   var overflow=new List<int>();for(int i=1;i<factor;i++){c.AddRange(new byte[]{0x24,0x50});overflow.Add(Branch(c,11));}
   c.AddRange(new byte[]{0x9b,1});int maximum=c.Count;c.AddRange(new byte[]{0xf4,255,127,0x9b,1});foreach(int p in overflow)Target(c,p,maximum);
   Target(c,negative,c.Count);c.AddRange(new byte[]{0xa4,0,0x9b,1});while(c.Count<Size)c.Add(1);Bin.Require(c.Count==Size,"Damage boost primitive exceeds allocation.");return c.ToArray();
  }
 }
}
