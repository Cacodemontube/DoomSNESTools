using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 internal static class AutomapCycleCode {
  internal const int Hook=0x2b8,Size=64;
  internal static readonly byte[] Native={0x29,0x10,0xf1,0,0x20,0x61,8,0x0e,1,0x3d,0xa0,0x15,0x71,8,7,1,0x3d,0xa0,0xf3,0x3f,0xc1,0x90,0x3d,0xa0,0xf3,0x20,0xb0,9,0x45,1};
  internal static readonly byte[] CpuNative={0xad,0x14,7,0xc5,0x80,0xf0,0x13,0x85,0x80,0xa2,0x90,1,0xa4,0x6d,0x3a,0x30,6,0xa2,0x30,3,0xa0,0x7e,1,0x4c,0x27,0x25};
  internal static byte[] Cpu(){return new byte[]{0xad,0x14,7,0x4a,0xc5,0x80,0xf0,0x12,0x85,0x80,0xa2,0x90,1,0xa4,0x6d,0x3a,0x30,6,0xa2,0x30,3,0xa0,0x7e,1,0x80,0x18};}
  internal static byte[] Bridge(int address){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Automap cycle helper exceeds native bank5F.");
   // R1 is dead on both native continuations: each immediately reloads its
   // joystick mask. Save live R8 there, then restore it in the return stub.
   var c=new List<byte>{0x28,0x11,0xf0,(byte)address,(byte)(address>>8),0xa8,0x5f,0x3d,0x98,1,0x21,0x18,9,0x54,1,0xff,0xd6,0x82,1};while(c.Count<Native.Length)c.Add(1);return c.ToArray();
  }
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Automap cycle branch exceeds native range.");c[p+1]=unchecked((byte)d);}
  internal static byte[] Build(){
   var c=new List<byte>{0xf0,0,0x20,0xb9,0x3f,0x60};int other=Branch(c,8);
   c.AddRange(new byte[]{0x3d,0xa0,0x15,0xc0,3,3,3,3,3,3});int held=Branch(c,13);
   c.AddRange(new byte[]{0x3d,0xa0,0xf3,0x3e,0x62});int wrap=Branch(c,9);c.AddRange(new byte[]{0x3e,0x53});Target(c,wrap,c.Count);c.AddRange(new byte[]{0x3e,0xa0,0xf3});
   Target(c,other,c.Count);Target(c,held,c.Count);c.AddRange(new byte[]{0x3d,0xa0,0xf3,3,0xa8,0,0xf0,0xc2,0x82,0x3d,0x98,1});Bin.Require(c.Count<=Size,"Automap cycle exceeds helper budget.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
  internal static Dictionary<int,byte[]> Gates(){return new Dictionary<int,byte[]>{{0x4825,new byte[]{3}},{0x482b,new byte[]{9}},{0x6501,new byte[]{3}},{0x6504,new byte[]{9}},{0x661,new byte[]{3}},{0x6b4,new byte[]{3}}};}
  internal static void VerifyNative(byte[] rom){Bin.Require(Bin.Matches(rom,Hook,Native)&&Bin.Matches(rom,AutomapOverlay.CpuHook,CpuNative),"Automap cycle entry/CPU context differs from the verified native layout.");foreach(var pair in Gates())Bin.Require(rom[pair.Key]==(pair.Key==0x4825||pair.Key==0x6501?0xe0:pair.Key==0x661||pair.Key==0x6b4?0x95:0x0b),"Automap native mode gate differs.");}
 }
}
