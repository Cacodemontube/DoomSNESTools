using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development no-award continuation for PickupRewardsCode. Its live-player
 // guards have already run. Reserve/reuse effect state before accepting an
 // otherwise-full pickup; the post-feedback pickup hook applies the effect.
 public static class PlayerBoostEligibilityCode {
  public const int Size=256;
  static void Word(List<byte> c,int r,int value){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)value,(byte)(value>>8)});}
  static int Branch(List<byte> c,int op){int at=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return at;}
  static void Target(List<byte> c,int at,int target){int d=target-at-2;Bin.Require(d>=-128&&d<=127,"Boost eligibility branch exceeds range.");c[at+1]=(byte)d;}
  static void Native(List<byte> c,int pc){c.AddRange(new byte[]{0xa0,0,0x3f,0xdf});Word(c,0,pc);c.AddRange(new byte[]{0xac,0,0x3d,0x9c,1});}
  public static byte[] Build(int p,int storage,int table){
   Bin.Require(p>=0x1e0010&&p<=0x1f0000-Size&&storage>=0x1e0010&&storage<=0x1f0000-PlayerBoostStorageCode.Size&&table>=0x1e0010&&table<=0x1f0000-176,"Invalid boost eligibility addresses.");
   var c=new List<byte>{0x3d,0xa0,0xa6,0xa1,6,0x3f,0x61};int placed=Branch(c,8);c.AddRange(new byte[]{0xa0,28});Target(c,placed,c.Count);
   c.AddRange(new byte[]{0xa1,27,0x3f,0x61});int low=Branch(c,7);c.AddRange(new byte[]{0xa1,49,0x3f,0x61});int high=Branch(c,6);
   c.AddRange(new byte[]{0xa1,27,0x61,0x50,0x50,0x50});Word(c,1,table);c.AddRange(new byte[]{0x1e,0x51,0xef,0xde,0x3d,0xef,0xde,0x20,0xb0});int enabled=Branch(c,8);
   c.AddRange(new byte[]{0xde,0xde,0xef,0xde,0x3d,0xef,0x20,0xb0});int absent=Branch(c,9);Target(c,enabled,c.Count);
   int returned=c.Count;Word(c,11,0);Word(c,12,storage);c.AddRange(new byte[]{0x9c,1});c[returned+1]=(byte)(p+c.Count);c[returned+2]=(byte)((p+c.Count)>>8);
   c.AddRange(new byte[]{0x20,0xb6});int unavailable=Branch(c,9);Word(c,11,0xac1e);Native(c,0xe83b);
   int reject=c.Count;foreach(int at in new[]{low,high,absent,unavailable})Target(c,at,reject);Native(c,0xab08);
   Bin.Require(c.Count<=Size,"Boost eligibility exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
