using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Synchronous tail call for a frame-verified promoted pickup.
 // Native movement workspace is disposable before the normal player handoff.
 public static class PickupMagnetContactCode {
  public const int Size=320;
  public static readonly byte[] NativeResume={0x3d,0xa7,0x8f,0x3d,0xa8,0x90,0x3d,0xa0,0x8e,0x3e,0x58,0x19,0x40,0x3e,0x54,0x1a,0x40,0xa0,0x7e,0x3d,0x40,0x3f,0xdf,2,0xf4,0x22,1,0x14,0x3d,0x44,0x3d,0xab,0x94,0xa6,0x16,0x2b,0x56,0x12,0x4b,0xd2,9,0xb9,0xbb,0x3e,0x5b,0x3d,0x40,0x74,9,0xf2};
  public static void ValidateLayout(byte[] b){Bin.Require(Bin.Matches(b,0x2b08,NativeResume),"Unmapped native pickup movement continuation.");}
  static void Emit(List<byte> c,params byte[] b){c.AddRange(b);}
  static void Word(List<byte> c,int r,int v){Emit(c,(byte)(0xf0+r),(byte)v,(byte)(v>>8));}
  static void Address(List<byte> c,int offset){Emit(c,0xa1,(byte)offset,0xbc,0x11,0x51);}
  static int Branch(List<byte> c,int op){int p=c.Count;Emit(c,(byte)op,0,1);return p;}
  static void Target(List<byte> c,int p){int d=c.Count-p-2;Bin.Require(d>=-128&&d<=127,"Contact branch exceeds range.");c[p+1]=(byte)d;}
  public static byte[] Build(int p){Bin.Require(p>=0&&p<=65536-Size,"Contact helper outside bank5e.");var c=new List<byte>();var rejects=new List<int>();Emit(c,0x2d,0xbb); // R13 retains the bank5e caller.
   foreach(int offset in new[]{8,12,14}){
    Address(c,offset);Emit(c,0x12,0x41);Word(c,1,0x5a8e+offset);Emit(c,0x41,0x62); // R0=player-item.
    int valid=Branch(c,14);rejects.Add(c.Count+1);Word(c,11,0);Emit(c,0x9b,1);Target(c,valid);
    Emit(c,0x22,0xb0);int positive=Branch(c,10);Emit(c,0xa0,0,0x62);Target(c,positive); // absolute delta
    Word(c,1,17);Emit(c,0x3f,0x61);int near=Branch(c,12);rejects.Add(c.Count+1);Word(c,11,0);Emit(c,0x9b,1);Target(c,near);
   }
   // Retain the frame's next item pointer even if native collection frees all
   // of this record. Native pickup dispatch does not use MVCount/MVVX/MVVY.
   // The shared far-return bridge clobbers R13, so retain its value in MVVY.
   Address(c,20);Emit(c,0x41);Word(c,1,0x126);Emit(c,0x31);Word(c,1,0x12c);Emit(c,0xbc,0x31);
   Word(c,1,0x12e);Emit(c,0xbd,0x31);
   Word(c,1,0x11c);Word(c,0,0x5a8e);Emit(c,0x31);
   Word(c,1,0x11e);Word(c,0,65535);Emit(c,0x31); // empty move-list sentinel
   Word(c,1,0x128);Word(c,0,0x108);Emit(c,0x31); // sentinel minus rlmlSize22
   Word(c,1,0x11a);Word(c,0,PickupMagnetFrameCode.ReturnBridge);Emit(c,0x31);
   int resume=c.Count+1;Word(c,0,0);Emit(c,0x3e,0xa0,0xc1,0x22,0xbc);Word(c,0,0xac02);Emit(c,0xa8,0,0x3d,0x98,1);
   c[resume]=(byte)(p+c.Count);c[resume+1]=(byte)((p+c.Count)>>8);
   Word(c,1,0x12c);Emit(c,0x1c,0x41);Word(c,1,0x126);Emit(c,0x12,0x41);Address(c,20);Emit(c,0xb2,0x31);
   Word(c,1,0x12e);Emit(c,0x1d,0x41);
   int returned=p+c.Count;foreach(int at in rejects){c[at]=(byte)returned;c[at+1]=(byte)(returned>>8);}Emit(c,0x9d,1);
   Bin.Require(c.Count<=Size,"Attraction contact helper exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
