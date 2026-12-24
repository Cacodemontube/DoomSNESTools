using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // rlmisc2.a camera-only helper. PlayerHeight and object coordinates stay native.
 public static class ViewBobCode {
  public const int Hook=0x55ef,Shim=0xd5f9,Size=256;
  public static readonly byte[] Native={0xd2,0xd2,0x42,0x3d,0xa1,0x18,0x51,0x3e,0xa0,0x13,0x22,0x3e,0x56};
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Camera bob branch exceeds native range.");c[p+1]=(byte)d;}
  static void Finish(List<byte> c){c.AddRange(new byte[]{0x20,0xb5,0x3e,0xa0,0x13,0x22,0x3e,0x56,0x24,0xb8,0xf0,0xf9,0xd5,0xa8,0,0x3d,0x98,0x28});}
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0000&&address+Size<=0x200000,"Camera helper must fit bank5f.");return new byte[]{0x24,0xb8,0xf0,(byte)address,(byte)(address>>8),0xa8,0x5f,0x3d,0x98,0x28,0xb4,1,1};}
  public static byte[] Build(int amplitude,int cycle,bool aims=true,bool walkingScale=true){Bin.Require(amplitude>=0&&amplitude<=16&&(cycle==32||cycle==64||cycle==128||cycle==256),"Invalid camera bob amplitude/cycle.");var c=new List<byte>{0xb4,0xd2,0xd2,0x42,0x3d,0xa1,0x18,0x51,0x25,0xb0,0xa0,(byte)amplitude,0x20,0xb0};int disabled=Branch(c,9);c.AddRange(new byte[]{0x3d,0xa0,0x16,0x20,0xb0});int dead=Branch(c,8);c.AddRange(new byte[]{0x3d,0xa0,0x19,0x20,0xb0});int airborne=Branch(c,9);int go=Branch(c,5);int noBob=c.Count;Finish(c);Target(c,disabled,noBob);Target(c,dead,noBob);Target(c,airborne,noBob);Target(c,go,c.Count);
   // Energy from signed integer velocity components, independent of weapon sway.
   c.AddRange(new byte[]{0x23,0xb2,0xd3,0xd3,0x43,0xc0,0x95,0x11,0x80,0xd3,0xd3,0x43,0xc0,0x95,0x80,0x51});
   // Normal walking settles near15 whole velocity units. /64 quantized the
   // default amplitude to zero. /4 reaches the configured peak at walking
   // speed; four NOPs retain the existing instruction/adapter addresses.
   for(int i=0;i<6;i++)c.Add((byte)(i<(walkingScale?2:6)?3:1));
   c.AddRange(new byte[]{0xa1,32,0x3f,0x61});int below=Branch(c,7);c.AddRange(new byte[]{0x20,0xb1});Target(c,below,c.Count);
   c.AddRange(new byte[]{0xa6,(byte)amplitude,0x86,3,3,3,3,3,0x16,0x50,0x3d,0xa0,0xfc,0xf1,(byte)(cycle-1),(byte)((cycle-1)>>8),0x71,0xa1,(byte)(2048/cycle),0x11,0x3d,0x81,0xa0,0x4a,0x3f,0xdf,0xf0,0xd1,0xe4,0x1e,0x51,0xef,0xde,0x3d,0xef,0x9f,0x55,0x25,0xb0});
   // Keep the camera between feet+4 and ceiling-4, including low ceilings.
   c.AddRange(new byte[]{0xa0,22,0x13,0x52,0x43,0x3e,0x64,0x25,0x3f,0x60});int upper=Branch(c,7);c.AddRange(new byte[]{0x25,0xb0});Target(c,upper,c.Count);c.AddRange(new byte[]{0x42,0x3e,0x54,0x25,0x3f,0x60});int lower=Branch(c,6);c.AddRange(new byte[]{0x25,0xb0});Target(c,lower,c.Count);Finish(c);Bin.Require(c.Count<=ViewBobAimCode.ProjectileEntry,"Camera bob helper exceeds bounded allocation.");while(c.Count<Size)c.Add(1);byte[] bytes=c.ToArray();if(aims){byte[] projectile=ViewBobAimCode.Active(false),melee=ViewBobAimCode.Active(true);Buffer.BlockCopy(projectile,0,bytes,ViewBobAimCode.ProjectileEntry,projectile.Length);Buffer.BlockCopy(melee,0,bytes,ViewBobAimCode.MeleeEntry,melee.Length);bytes[250]=0xa1;bytes[251]=1;}if(walkingScale)bytes[249]=2;Bin.W16(bytes,252,amplitude);Bin.W16(bytes,254,cycle);return bytes;
  }
  public static bool HasAims(byte[] bytes,int p){return bytes[p+250]==0xa1&&bytes[p+251]==1;}
  public static bool WalkingScale(byte[] bytes,int p){return bytes[p+249]==2;}
  public static bool NeedsWalkingRepair(byte[] bytes){var owned=EngineStorage.Owned(bytes).FirstOrDefault(b=>b.Kind==EngineStorage.ViewBobKind&&b.Pointers.Length>0);return owned!=null&&Bin.U16(bytes,owned.InitialAddress+16+252)>0&&!WalkingScale(bytes,owned.InitialAddress+16);}
  public static int[] Read(byte[] bytes,int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Camera payload outside native bank.");int amplitude=Bin.U16(bytes,p+252),cycle=Bin.U16(bytes,p+254);Bin.Require(Bin.Matches(bytes,p,Build(amplitude,cycle,HasAims(bytes,p),WalkingScale(bytes,p))),"Camera helper differs from verified code.");return new[]{amplitude,cycle};}
 }
}
