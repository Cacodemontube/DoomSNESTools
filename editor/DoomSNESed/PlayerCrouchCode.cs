using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Pure native crouch policy prototype. Collision/eye/input integration pending.
 public static class PlayerCrouchCode {
  public const int Size=96;
  static int Branch(List<byte> c,int op){int p=c.Count;c.Add((byte)op);c.Add(0);c.Add(1);return p;}
  static void Target(List<byte> c,int p,int t){int d=t-p-2;Bin.Require(d>=-128&&d<=127,"Crouch branch exceeds native range.");c[p+1]=(byte)d;}
  public static byte[] Build(){var c=new List<byte>{0x3d,0xa0,0x16,0xa2,1,0x3f,0x62};int dead=Branch(c,6);c.AddRange(new byte[]{0x3d,0xa1,0xc6,0x21,0xb1});int absent=Branch(c,9);c.AddRange(new byte[]{0x3d,0xa0,0xf8,0xf2,0,0x80,0x72});int held=Branch(c,8);c.AddRange(new byte[]{0x3d,0xa0,0x18,0xa2,22,0x3f,0x62});int standing=Branch(c,6);c.AddRange(new byte[]{0xa0,0x24,0x51,0x12,0x40,0xa0,0x0e,0x51,0x13,0x40,0xb2,0x63,0xa2,56,0x3f,0x62});int low=Branch(c,7);int normal=c.Count;c.AddRange(new byte[]{0xa0,0,0x9b,1});int crouch=c.Count;c.AddRange(new byte[]{0xa0,1,0x9b,1});Target(c,dead,normal);Target(c,absent,normal);Target(c,standing,normal);Target(c,held,crouch);Target(c,low,crouch);Bin.Require(c.Count<=Size,"Crouch policy exceeds bounded payload.");while(c.Count<Size)c.Add(1);return c.ToArray();}
 }
}
