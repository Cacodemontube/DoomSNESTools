using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Retail FD/FE/FF wait64/128/256 score ticks without attacking or releasing.
 // A normal rest or EA must release the old note before these delay commands.
 public static class NativeMusicWait {
  public static void VerifyDriver(byte[] rom){byte[] b=NativeMusicGate.Driver(rom);Bin.Require(Bin.U16(b,0x1c37-0x700+29*2)==0x1a9c&&Bin.U16(b,0x1c37-0x700+30*2)==0x1aa4&&Bin.U16(b,0x1c37-0x700+31*2)==0x1aa8&&Bin.Matches(b,0x1a8f-0x700,new byte[]{0x2d,0x3f,0x94,0x17,0xae,0xd4,0xb5,0x3f,0xf0,0x1b,0x5f,0xf7,0x16,0xe8,0x40,0x2f,0xf4,0xe8,0x20,0x2f,0xf0,0xe8,0x80,0x2f,0xec,0xe8,0,0x2f,0xe8}),"This SPC driver has unsupported long waits. Disable shared-pattern packing to use ordinary rest commands.");}
  static void Wait(List<byte> b,int ticks){while(ticks>=256){b.Add(0xff);ticks-=256;}if(ticks>=128){b.Add(0xfe);ticks-=128;}if(ticks>=64){b.Add(0xfd);ticks-=64;}while(ticks>0){int n=Math.Min(32,ticks);b.Add((byte)(191+n));ticks-=n;}}
  public static byte[] Rest(int ticks){Bin.Require(ticks>=0,"Invalid native rest.");if(ticks==0)return new byte[0];int first=(ticks-1)%32+1;var normal=new List<byte>{(byte)(191+first)};Wait(normal,ticks-first);var release=new List<byte>{0xea};Wait(release,ticks);return release.Count<normal.Count?release.ToArray():normal.ToArray();}
 }
}
