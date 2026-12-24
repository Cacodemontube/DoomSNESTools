using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development post-roll radius handler. R4 already holds native damage.
 // Only R0/R2/R6/R14 and flags are scratch; radius traversal/target registers
 // remain live. No RAM writes. Entry restores R8 saved by the dispatch router.
 public static class PlayerBoostSplashDamageCode {
  public const int Size=512;
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Splash damage branch exceeds range.");c[p+1]=(byte)d;}
  static void Native(List<byte> c){c.AddRange(new byte[]{0x2e,0xb8});Word(c,0,0x8d60);c.AddRange(new byte[]{0xa8,0,0x3d,0x98,1});}
  static void Require(List<byte> c,int condition){int pass=Branch(c,condition);Native(c);Target(c,pass,c.Count);}
  static void Address(List<byte> c,int offset){c.AddRange(new byte[]{0xa0,(byte)offset,0xb2,0x50});}
  public static void ValidateLayout(byte[] b){PlayerBoostHitscanCode.ValidateLayout(b);PlayerBoostSplashQueueCode.ValidateLayout(b);Bin.Require(BfgBlastSettings.MatchesRadiusCaller(b),"Unmapped native radius damage caller/queue pointer.");}
  public static byte[] Build(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Splash damage handler must fit bank5e.");var c=new List<byte>{0x28,0xbe,0x3d,0xa0,0xb9};Word(c,14,2);c.AddRange(new byte[]{0x3f,0x6e});Require(c,6);Word(c,14,100);c.AddRange(new byte[]{0x3f,0x6e});Require(c,7);
   Word(c,2,0x5ab4);c.AddRange(new byte[]{0xa6,0});int scan=c.Count;Word(c,14,0x6966);c.AddRange(new byte[]{0xb2,0x3f,0x6e});int complete=Branch(c,6);c.AddRange(new byte[]{0x42,0x20,0xb0});var next=new List<int>();next.Add(Branch(c,8));
   int[] offsets={2,4,14,16,18,20};int[] values={0,0x40,0x5344,0x4254,0x3030,0x2131};for(int i=0;i<offsets.Length;i++){Address(c,offsets[i]);c.Add(0x40);Word(c,14,values[i]);c.AddRange(new byte[]{0x3f,0x6e});next.Add(Branch(c,8));}
   c.AddRange(new byte[]{0x20,0xb6});Require(c,9);c.AddRange(new byte[]{0x26,0xb2});int advance=c.Count;foreach(int branch in next)Target(c,branch,advance);Word(c,14,38);c.AddRange(new byte[]{0x22,0x5e});int again=Branch(c,5);Target(c,again,scan);Target(c,complete,c.Count);c.AddRange(new byte[]{0x20,0xb6});Require(c,8);
   c.AddRange(new byte[]{0x3d,0xa0,0xbf});Word(c,14,PlayerBoostSplashQueueCode.Queue+6);c.AddRange(new byte[]{0x3f,0x6e});Require(c,6);Word(c,14,PlayerBoostSplashQueueCode.Queue+PlayerBoostSplashQueueCode.Count*6+1);c.AddRange(new byte[]{0x3f,0x6e});Require(c,7);Word(c,14,PlayerBoostSplashQueueCode.Queue+6);c.AddRange(new byte[]{0x6e,0xa2,0,0xae,6});int divide=c.Count;c.AddRange(new byte[]{0x20,0xb0});int aligned=Branch(c,9);c.AddRange(new byte[]{0x20,0x6e});Require(c,10);c.Add(0xd2);int repeat=Branch(c,5);Target(c,repeat,divide);Target(c,aligned,c.Count);
   c.AddRange(new byte[]{0xa0,PlayerBoostSplashQueueCode.Tags,0xb6,0x50,0x20,0x52,0x3d,0x40});Word(c,14,1);c.AddRange(new byte[]{0x3f,0x6e});Require(c,6);Word(c,14,4);c.AddRange(new byte[]{0x3f,0x6e});Require(c,7);c.AddRange(new byte[]{0xa6,1,0x16,0x56});
   c.AddRange(new byte[]{0x20,0xb4});int negative=Branch(c,11);c.Add(0xe6);int multiply=c.Count;c.AddRange(new byte[]{0x24,0x50});int overflow=Branch(c,11);c.Add(0xe6);int more=Branch(c,8);Target(c,more,multiply);Native(c);Target(c,overflow,c.Count);Word(c,4,32767);Native(c);Target(c,negative,c.Count);c.AddRange(new byte[]{0xa4,0});Native(c);
   Bin.Require(c.Count<=Size,"Splash damage handler exceeds allocation ("+c.Count+").");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
