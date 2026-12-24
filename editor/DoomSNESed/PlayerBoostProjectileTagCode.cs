using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development player-launch hook. Snapshot active damage boost into projectile
 // flag bits1..2 (factor-1), preserving native fast bit0 and all other flags.
 // Only the player launch path calls this code. Impact/splash consumers follow.
 public static class PlayerBoostProjectileTagCode {
  public const int Hook=0xba9,ReturnHook=0xc01,Size=256;
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Projectile boost tag branch exceeds range.");c[p+1]=(byte)d;}
  static void Address(List<byte> c,int source,int into,int offset){c.AddRange(new byte[]{0xa0,(byte)offset,(byte)(0xb0+source),(byte)(0x10+into),0x50});}
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Projectile boost tag must fit bank5e.");return new byte[]{0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};}
  public static byte[] ReturnBridge(){return new byte[]{0xa0,0,0x3f,0xdf,0xff,0xb2,0x8b,1};}
  public static void ValidateLayout(byte[] b){PickupMagnetPoolCode.ValidateLayout(b);foreach(WeaponProjectile projectile in Enum.GetValues(typeof(WeaponProjectile)))ProjectileEngine.Verify(b,projectile);Bin.Require(Bin.Matches(b,Hook,new byte[]{0x94,0xff,0x3d,0x8d,1,0xa0,0,0x3f,0xdf})&&Bin.Matches(b,ReturnHook,new byte[8]),"Unmapped player projectile sector-link call/return padding.");}
  public static byte[] Build(int p,int storage){Bridge(p);Bin.Require(storage>=0x1e0010&&storage+PlayerBoostStorageCode.Size<=0x1f0000,"Projectile boost storage must fit bank5e.");var c=new List<byte>();var finish=new List<int>();
   c.AddRange(new byte[]{0xa7,0});int returned=c.Count;Word(c,11,0);Word(c,13,storage);c.AddRange(new byte[]{0x9d,1});c[returned+1]=(byte)(p+c.Count);c[returned+2]=(byte)((p+c.Count)>>8);
   c.AddRange(new byte[]{0x20,0xb8});finish.Add(Branch(c,9));Address(c,8,0,6);c.AddRange(new byte[]{0x13,0x40,0x20,0xb3,0xa1,2,0x3f,0x61});finish.Add(Branch(c,7));c.AddRange(new byte[]{0xa1,5,0x3f,0x61});finish.Add(Branch(c,6));
   Address(c,8,0,8);c.AddRange(new byte[]{0x40,0x20,0xb0});finish.Add(Branch(c,9));int finite=Branch(c,10);Word(c,1,65535);c.AddRange(new byte[]{0x3f,0x61});finish.Add(Branch(c,8));Target(c,finite,c.Count);
   Address(c,12,2,4);c.AddRange(new byte[]{0x42,0xa1,6,0x11,0x71,0x21,0xb1});finish.Add(Branch(c,8));
   // A previous/custom use of these bits is refused rather than overwritten.
   c.AddRange(new byte[]{0xe3,0x23,0x53,0x42,0xc3,0x32});
   int end=c.Count;foreach(int branch in finish)Target(c,branch,end);Word(c,11,0x8c01);Word(c,0,0x8d3d);c.AddRange(new byte[]{0xa8,0,0x3d,0x98,1});
   Bin.Require(c.Count<=Size,"Projectile boost tag exceeds allocation ("+c.Count+").");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
