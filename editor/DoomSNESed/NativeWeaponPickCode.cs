using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Initial selection routing for two additional weapon types. Requires the
 // separate state-bank dispatcher; ownership/graphics/cycling are not supplied.
 public static class NativeWeaponPickCode {
  public const int Hook=0x583,Size=96,Table=80;
  public static readonly byte[] Native={0xa0,0,0x3f,0xdf,0x3d,0xa0,0xf2,0x3e,0xa0,0xee,0x3f,0x85,0xf1,0x64,0x87,0x51,0x3e,0xa0,0x28};
  static void Address(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Weapon selection helper must fit bank 5F.");}
  public static byte[] Bridge(int p){Address(p);var b=Enumerable.Repeat((byte)1,Native.Length).ToArray();byte[] jump={0xf8,(byte)p,(byte)(p>>8),0xa9,0x5f,0xb8,0x3d,0x99,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);return b;}
  public static byte[] Build(int p,int first,int second){Address(p);Bin.Require(first>=0x1f0000&&first<=0x1ffff6&&second>=0x1f0000&&second<=0x1ffff6,"Added weapon tables must fit bank 5F.");
   var c=new List<byte>{0x3d,0xa0,0xf2,0x3e,0xa0,0xee,0xa1,16,0x3f,0x61};int custom=c.Count;c.AddRange(new byte[]{0x0a,0,1});
   c.AddRange(new byte[]{0x3f,0x85,0xf1,0x64,0x87,0x51,0xa1,0,0xb1,0x3f,0xdf});int done=c.Count;c.AddRange(new byte[]{5,0,1});c[custom+1]=(byte)(c.Count-custom-2);
   int table=p+Table;c.AddRange(new byte[]{0xa1,0x5f,0xb1,0x3f,0xdf,0xa1,16,0x61,0xf1,(byte)table,(byte)(table>>8),0x1e,0x51,0xef,0xde,0x3d,0xef});c[done+1]=(byte)(c.Count-done-2);
   c.AddRange(new byte[]{0x3e,0xa0,0x28});int back=0x8000+Hook+Native.Length;c.AddRange(new byte[]{0xf8,(byte)back,(byte)(back>>8),0xfa,0xb9,0x85,0xa9,0,0xba,0x3d,0x99,1});Bin.Require(c.Count<=Table,"Weapon selection code exceeds table boundary.");while(c.Count<Size)c.Add(1);var output=c.ToArray();Bin.W16(output,Table,first);Bin.W16(output,Table+2,second);return output;
  }
 }
}
