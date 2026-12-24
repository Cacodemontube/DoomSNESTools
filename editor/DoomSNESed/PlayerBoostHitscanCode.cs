using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development native melee/hitscan damage wrapper. Keep the original random
 // roll, then boost the player weapon caller at8c9d or a tagged projectile at
 // the verified impact caller9d21. Other callers retain original damage.
 // Optional splash handler reads the separate per-entry metadata. These
 // development routines are not installed by EnginePatches yet.
 public static class PlayerBoostHitscanCode {
  public const int Hook=0x11d7,ReturnHook=0xd60,Size=768;
  public static readonly byte[] Random={0xa0,0x40,0x3f,0xdf,0xa0,2,0x1e,0x3d,0x40,0x2e,0x10,0xd0,0x90,0xef,0x74,0xd0,0x24,0x4d,0x24,0x80};
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Player hitscan boost branch exceeds range.");c[p+1]=(byte)d;}
  static void Native(List<byte> c){c.AddRange(new byte[]{0x2e,0xb8});Word(c,0,0x8d60);c.AddRange(new byte[]{0xa8,0,0x3d,0x98,1});}
  static void Require(List<byte> c,int condition){int pass=Branch(c,condition);Native(c);Target(c,pass,c.Count);}
  static void Address(List<byte> c,int source,int offset){c.AddRange(new byte[]{0xa0,(byte)offset,(byte)(0xb0+source),0x50});}
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Player hitscan boost must fit bank5e.");return new byte[]{0x2e,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};}
  // Restore R8 before returning to the original bank0 handoff. Reconstruct
  // the original random-table index in R14, including byte-index wraparound.
  public static byte[] ReturnBridge(){return new byte[]{0x28,0xbe,0xa0,2,0x1e,0x3d,0x40,0xee,0x2e,0x9e,0xff,0xeb,0x91,1};}
  public static void ValidateLayout(byte[] b){PickupMagnetPoolCode.ValidateLayout(b);Bin.Require(Bin.Matches(b,Hook,Random)&&Bin.Matches(b,Hook+20,new byte[]{0x3d,0xaf,0xd5,1})&&Bin.Matches(b,0xc98,new byte[]{0x94,0xff,0xd7,0x91,1})&&Bin.Matches(b,0x1d1c,new byte[]{0x94,0xff,0xc8,0x91,1,0x3d,0xac,0x8e})&&Bin.Matches(b,ReturnHook,new byte[14]),"Unmapped native player damage dispatcher or return padding.");}
  public static byte[] Build(int p){return Build(p,0);}
  public static byte[] Build(int p,int splash){Bridge(p);Bin.Require(splash==0||splash>=0x1e0010&&splash+PlayerBoostSplashDamageCode.Size<=0x1f0000,"Invalid splash damage handler.");var c=new List<byte>{0x28,0xbe};c.AddRange(Random);
   if(splash!=0){Word(c,14,0x9dc5);c.AddRange(new byte[]{0xbb,0x3f,0x6e});int other=Branch(c,8);c.AddRange(new byte[]{0x2e,0xb8});Word(c,8,splash);c.AddRange(new byte[]{0x98,1});Target(c,other,c.Count);}
   Word(c,14,0x8c9d);c.AddRange(new byte[]{0xbb,0x3f,0x6e});int projectile=Branch(c,8);int playerEntry=c.Count;Word(c,12,0);c.AddRange(new byte[]{0x9c,1});Target(c,projectile,c.Count);
   Word(c,14,0x9d21);c.AddRange(new byte[]{0xbb,0x3f,0x6e});Require(c,9);
   Word(c,14,0x5ab4);c.AddRange(new byte[]{0xbc,0x3f,0x6e});Require(c,6);Word(c,14,0x6966);c.AddRange(new byte[]{0xbc,0x3f,0x6e});Require(c,7);
   Address(c,12,4);c.Add(0x40);Word(c,14,0xc0);c.AddRange(new byte[]{0x16,0x7e,0xb6,0x3f,0x6e});Require(c,9);
   Word(c,14,6);c.AddRange(new byte[]{0x20,0x7e});Require(c,8);c.AddRange(new byte[]{3,0xa6,1,0x16,0x56});
   Address(c,12,5);c.AddRange(new byte[]{0x3d,0x40});Word(c,14,0x40);c.AddRange(new byte[]{0x3f,0x6e});Require(c,6);Word(c,14,0x45);c.AddRange(new byte[]{0x3f,0x6e});Require(c,7);
   Word(c,0,0x5ab4);c.AddRange(new byte[]{0xbc,0x12,0x60});Word(c,14,38);int alignment=c.Count;c.AddRange(new byte[]{0x20,0xb2});int aligned=Branch(c,9);c.AddRange(new byte[]{0x22,0x6e});Require(c,10);int alignAgain=Branch(c,5);Target(c,alignAgain,alignment);Target(c,aligned,c.Count);
   int projectileScale=c.Count;Word(c,12,0);c.AddRange(new byte[]{0x9c,1});int player=c.Count;c[playerEntry+1]=(byte)(p+player);c[playerEntry+2]=(byte)((p+player)>>8);
   c.AddRange(new byte[]{0x3d,0xa0,0x16,0x20,0xb0});Require(c,9);
   c.AddRange(new byte[]{0x3d,0xa0,0xc6});Word(c,14,0x5a8e);c.AddRange(new byte[]{0x3f,0x6e});Require(c,9);
   Word(c,0,0x5aae);c.AddRange(new byte[]{0x40,0x20,0xb0});Require(c,10);Require(c,8);
   c.AddRange(new byte[]{0x3d,0xa0,0xb9});Word(c,14,2);c.AddRange(new byte[]{0x3f,0x6e});Require(c,6);Word(c,14,100);c.AddRange(new byte[]{0x3f,0x6e});Require(c,7);
   Word(c,2,0x5ab4);c.AddRange(new byte[]{0xa6,99,0xac,0});int scan=c.Count;
   c.AddRange(new byte[]{0x42,0x20,0xb0});var mismatch=new List<int>();mismatch.Add(Branch(c,8));
   int[] offsets={2,4,14,16,18,20};int[] values={0,0x40,0x5344,0x4254,0x3030,0x2131};
   for(int i=0;i<offsets.Length;i++){Address(c,2,offsets[i]);c.Add(0x40);Word(c,14,values[i]);c.AddRange(new byte[]{0x3f,0x6e});mismatch.Add(Branch(c,8));}
   c.AddRange(new byte[]{0x20,0xbc});Require(c,9);c.AddRange(new byte[]{0x2c,0xb2});int next=c.Count;foreach(int branch in mismatch)Target(c,branch,next);
   Word(c,14,38);c.AddRange(new byte[]{0x22,0x5e,0xe6});int again=Branch(c,8);Target(c,again,scan);
   c.AddRange(new byte[]{0x20,0xbc});Require(c,8);Address(c,12,6);c.AddRange(new byte[]{0x16,0x40,0x20,0xb6});Word(c,14,2);c.AddRange(new byte[]{0x3f,0x6e});Require(c,6);Word(c,14,5);c.AddRange(new byte[]{0x3f,0x6e});Require(c,7);
   Address(c,12,8);c.AddRange(new byte[]{0x40,0x20,0xb0});Require(c,8);int finite=Branch(c,10);Word(c,14,65535);c.AddRange(new byte[]{0x3f,0x6e});Require(c,9);Target(c,finite,c.Count);
   int scale=c.Count;c[projectileScale+1]=(byte)(p+scale);c[projectileScale+2]=(byte)((p+scale)>>8);
   c.AddRange(new byte[]{0x20,0xb4});int negative=Branch(c,11);c.Add(0xe6);int multiply=c.Count;c.AddRange(new byte[]{0x24,0x50});int overflow=Branch(c,11);c.Add(0xe6);int more=Branch(c,8);Target(c,more,multiply);Native(c);
   Target(c,overflow,c.Count);Word(c,4,32767);Native(c);Target(c,negative,c.Count);c.AddRange(new byte[]{0xa4,0});Native(c);
   Bin.Require(c.Count<=Size,"Player hitscan boost exceeds allocation ("+c.Count+").");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
