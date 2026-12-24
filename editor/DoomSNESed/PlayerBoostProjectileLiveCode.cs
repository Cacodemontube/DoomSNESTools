using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development read-only query for outstanding boosted projectiles. Keeps the
 // shared state alive after effect expiry so future splash metadata has an
 // owner. R0=bool; scratch R0..R4, preserves R5..R14, RAM and bank selectors.
 public static class PlayerBoostProjectileLiveCode {
  public const int Size=160;
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Live projectile branch exceeds range.");c[p+1]=(byte)d;}
  public static byte[] Build(){var c=new List<byte>{0x3d,0xa0,0xb9,0xa1,2,0x3f,0x61};int tooFew=Branch(c,7);c.AddRange(new byte[]{0xa1,100,0x3f,0x61});int corrupt=Branch(c,6);Word(c,2,0x5ab4);c.AddRange(new byte[]{0xa3,99});int scan=c.Count;
   var next=new List<int>();c.AddRange(new byte[]{0x42,0xd0});next.Add(Branch(c,9));c.AddRange(new byte[]{0xa0,4,0xb2,0x11,0x50,0x14,0x41});Word(c,1,0xc0);c.AddRange(new byte[]{0xb4,0x71,0x3f,0x61});next.Add(Branch(c,8));
   c.AddRange(new byte[]{0xa1,6,0xb4,0x71});next.Add(Branch(c,9));c.AddRange(new byte[]{0xb4,0xc0,0xa1,0x40,0x3f,0x61});next.Add(Branch(c,7));c.AddRange(new byte[]{0xa1,0x45,0x3f,0x61});next.Add(Branch(c,6));c.AddRange(new byte[]{0xa0,1,0x9b,1});
   int advance=c.Count;foreach(int branch in next)Target(c,branch,advance);c.AddRange(new byte[]{0xa1,38,0x22,0x51,0xe3});int again=Branch(c,8);Target(c,again,scan);int finish=c.Count;Target(c,tooFew,finish);Target(c,corrupt,finish);c.AddRange(new byte[]{0xa0,0,0x9b,1});Bin.Require(c.Count<=Size,"Live projectile query exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
