using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Undo the retail CPU's 1.5x running conversion: signed trunc(input*2/3).
 // Fixed16-step unsigned divide avoids input-dependent thousands of cycles.
 // R0 input/output; scratch R1,R2,R5,R6,R12,flags. Other registers/banks intact.
 public static class PlayerConditionWalkScaleCode {
  public const int Size=128;
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new[]{(byte)op,(byte)0,(byte)1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Walk scaling branch exceeds native range.");c[p+1]=(byte)d;}
  public static byte[] Build(){var c=new List<byte>{0xac,0,0x20,0xb0};int positive=Branch(c,10);c.AddRange(new byte[]{0xac,1,0x20,0x4f,0xd0});Target(c,positive,c.Count);c.AddRange(new byte[]{0xa1,3,0xa2,0,0xa5,0,0xa6,16});int loop=c.Count;c.AddRange(new byte[]{0x20,0x50,0x22,0x04,0x25,0x55,0xb2,0x3f,0x61});int below=Branch(c,12);c.AddRange(new byte[]{0x22,0x61,0xd5});Target(c,below,c.Count);c.Add(0xe6);int again=Branch(c,8);Target(c,again,loop);c.AddRange(new byte[]{0x25,0x55,0xa1,2,0xb2,0x3f,0x61});int noExtra=Branch(c,12);c.Add(0xd5);Target(c,noExtra,c.Count);c.AddRange(new byte[]{0x20,0xb5,0x2c,0xbc});int done=Branch(c,9);c.AddRange(new byte[]{0x20,0x4f,0xd0});Target(c,done,c.Count);c.AddRange(new byte[]{0x9b,1});Bin.Require(c.Count<=Size,"Walk scaling exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();}
 }
}
