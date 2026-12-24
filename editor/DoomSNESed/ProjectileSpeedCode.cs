using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Native projectile birth scaling and bounded horizontal movement.
 public static class ProjectileSpeedCode {
  public const int Size=512,PlayerHook=0xb6d,EnemyHook=0x1b4e,MotionHook=0x1337,MotionEntry=208,Table=500;
  public static readonly byte[] Native={0x23,0x3e,0x54,0x60,0x33,0xba,0x13,0x3e,0x58,0xbc,0x12,0x3e,0x56};
  public static readonly byte[] MotionNative={0xa0,0x4a,0x3f,0xdf,0xa2,0x14,0x22,0x5c,0x42,3,3,3,3};
  static readonly int[] Definitions={0xdb26,0xdb41,0xdb5c,0xdb77,0xdb92,0xdbad};
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Projectile speed branch exceeds native range.");c[p+1]=(byte)d;}
  static void Word(List<byte> c,int op,int value){c.AddRange(new byte[]{(byte)op,(byte)value,(byte)(value>>8)});}
  public static byte[] Bridge(int payload,bool motion=false){Bin.Require(payload>=0x1f0000&&payload+48<=0x200000,"Projectile speed entry must fit bank5f.");return new byte[]{0x24,0xb8,0xf0,(byte)payload,(byte)(payload>>8),0xa8,0x5f,0x3d,0x98,0x28,0xb4,(byte)(motion?0x20:1),(byte)(motion?0xb1:1)};}
  static byte[] Entry(int[] halfSpeeds,int hook){var c=new List<byte>{0xb4,0x23,0x3e,0x54,0x60,0x33,0x23,0xb1,0xa0,30,0x5c,0x11,0x40};var matches=new List<int>();
   for(int i=0;i<6;i++){Word(c,0xf0,Definitions[i]);c.AddRange(new byte[]{0x21,0x3f,0x60});int skip=Branch(c,8);Word(c,0xf6,halfSpeeds[i]*32);Word(c,0xf1,i<2?128:64);matches.Add(Branch(c,5));Target(c,skip,c.Count);}Word(c,0xf6,256);Word(c,0xf1,128);foreach(int p in matches)Target(c,p,c.Count);
   // VZ uses exact Q8 multiplication, including full-precision negative values.
   // Non-fast types reserve one bit for the native first-step doubling.
   c.AddRange(new byte[]{0xa0,32,0x12,0x5c,0x42,0x3d,0x9f,0x3f,0x61});int upper=Branch(c,6);c.AddRange(new byte[]{0x21,0x4f,0xd1,0x3f,0x61});int lower=Branch(c,7);c.AddRange(new byte[]{0x9e,0x4d,0x24,0xc0,0xc4});int inRange=Branch(c,5);
   Target(c,upper,c.Count);c.AddRange(new byte[]{0x20,0xb1,0xe0,0x4d});Word(c,0xf1,255);c.Add(0xc1);int saturated=Branch(c,5);Target(c,lower,c.Count);c.AddRange(new byte[]{0x20,0xb1,0x4d});Word(c,0xf1,0xff00);c.Add(0x71);Target(c,inRange,c.Count);Target(c,saturated,c.Count);c.Add(0x32);
   // Birth VXY has the native8000 tag; its low bits are half the initial speed.
   c.AddRange(new byte[]{0x20,0xb6,3,3,3,3,3});Word(c,0xf1,0x8000);c.AddRange(new byte[]{0xc1,0xd2,0xd2,0x32,0x21,0xb3,0xba,0x13,0x3e,0x58,0xbc,0x12,0x3e,0x56,0x24,0xb8});Word(c,0xf0,0x8000+hook+10);c.AddRange(new byte[]{0xa8,0,0x3d,0x98,0x28});Bin.Require(c.Count<=MotionEntry,"Projectile birth speed code exceeds bounded block.");while(c.Count<256)c.Add(1);return c.ToArray();
  }
  static byte[] Motion(){var c=new List<byte>{0xb4,0xf0,0xfe,0,0x26,0x3f,0x60};int keep=Branch(c,7);c.AddRange(new byte[]{0x26,0xb0});Target(c,keep,c.Count);c.AddRange(MotionNative);c.AddRange(new byte[]{0x21,0xb0,0x24,0xb8});Word(c,0xf0,0x8000+MotionHook+10);c.AddRange(new byte[]{0xa8,0,0x3d,0x98,0x28});Bin.Require(c.Count<=48,"Projectile motion helper exceeds reused block tail.");return c.ToArray();}
  public static byte[] Build(int[] halfSpeeds){Bin.Require(halfSpeeds!=null&&halfSpeeds.Length==6,"Six projectile speeds are required.");foreach(int value in halfSpeeds)Bin.Require(value>=2&&value<=32,"Initial half-speed must be2..32.");var result=new byte[Size];Buffer.BlockCopy(Entry(halfSpeeds,PlayerHook),0,result,0,256);Buffer.BlockCopy(Entry(halfSpeeds,EnemyHook),0,result,256,256);byte[] motion=Motion();Buffer.BlockCopy(motion,0,result,MotionEntry,motion.Length);for(int i=0;i<6;i++)Bin.W16(result,Table+i*2,halfSpeeds[i]);return result;}
  public static int[] Read(byte[] bytes,int payload){Bin.Require(payload>=0x1f0010&&payload+Size<=0x200000,"Projectile speed payload outside native bank.");int[] speeds=Enumerable.Range(0,6).Select(i=>Bin.U16(bytes,payload+Table+i*2)).ToArray();Bin.Require(Bin.Matches(bytes,payload,Build(speeds)),"Projectile speed helper differs from verified code.");return speeds;}
  public static bool Live(byte[] bytes,int payload){return Bin.Matches(bytes,PlayerHook,Bridge(payload))&&Bin.Matches(bytes,EnemyHook,Bridge(payload+256))&&Bin.Matches(bytes,MotionHook,Bridge(payload+MotionEntry,true));}
 }
}
