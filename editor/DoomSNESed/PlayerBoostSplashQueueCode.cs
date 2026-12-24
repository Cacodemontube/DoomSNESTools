using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development explosion producer. Preserve native damage/X/Y and removal;
 // store launch factor-1 separately in owner bytes22..35, one per queue entry.
 // Native animation registers R5..R14 remain live and must be preserved.
 public static class PlayerBoostSplashQueueCode {
  public const int Hook=0x10de,ReturnHook=0xda6,Size=512,Queue=0x2b80,Count=14,Tags=22;
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Splash queue branch exceeds range.");c[p+1]=(byte)d;}
  static void Native(List<byte> c){c.AddRange(new byte[]{0x24,0xb8});Word(c,0,0x8da6);c.AddRange(new byte[]{0xa8,0,0x3d,0x98,1});}
  static void Require(List<byte> c,int condition){int pass=Branch(c,condition);Native(c);Target(c,pass,c.Count);}
  static void Address(List<byte> c,int source,int offset){c.AddRange(new byte[]{0xa0,(byte)offset,(byte)(0xb0+source),0x50});}
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Splash queue helper must fit bank5e.");return new byte[]{0x37,0x24,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};}
  public static byte[] ReturnBridge(){return new byte[]{0x28,0xb4,0xff,0xfd,0x90,1};}
  public static void ValidateLayout(byte[] b){PickupMagnetPoolCode.ValidateLayout(b);Bin.Require(Bin.Matches(b,0x10ca,new byte[]{0xf0,0xd4,0x2b,0x67,0xa0,0x1e,9,0x2b,0x5c,0x40,0xa1,0x0d,0x2e,0x12,0x1e,0x51,0xef,0xde,0x3d,0xef})&&Bin.Matches(b,Hook,new byte[]{0x37,0xd7,0xd7,0xbc,0x3e,0x58,0x40,0x37,0xd7,0xd7,0xbc,0x3e,0x5c,0x40,0x37,0x22,0x1e,0xd7,5,0x0b,0xd7})&&Bin.Matches(b,0x10fd,new byte[]{0xa0,0x16,0x5c,0x3d,0x40,0x3f,0x8e})&&Bin.Matches(b,ReturnHook,new byte[6]),"Unmapped native explosion queue/removal or return padding.");}
  public static byte[] Build(int p){Bridge(p);var c=new List<byte>{0x28,0xb4,0xd7,0xd7,0xbc,0x3e,0x58,0x40,0x37,0xd7,0xd7,0xbc,0x3e,0x5c,0x40,0x37,0x22,0x1e,0xd7,0xd7};
   // The bridge already stored native damage. Finish X/Y and restore the
   // animation pointer before borrowing R2 for owner lookup.
   Word(c,0,Queue+6);c.AddRange(new byte[]{0xb7,0x3f,0x60});Require(c,6);Word(c,0,Queue+Count*6+1);c.AddRange(new byte[]{0xb7,0x3f,0x60});Require(c,7);
   c.AddRange(new byte[]{0x3d,0xa0,0xb9,0xa1,2,0x3f,0x61});Require(c,6);c.AddRange(new byte[]{0xa1,100,0x3f,0x61});Require(c,7);
   Word(c,3,0x5ab4);c.AddRange(new byte[]{0xa4,99,0xa2,0});int scan=c.Count;var next=new List<int>();c.AddRange(new byte[]{0x43,0x20,0xb0});next.Add(Branch(c,8));
   int[] offsets={2,4,14,16,18,20};int[] values={0,0x40,0x5344,0x4254,0x3030,0x2131};for(int i=0;i<offsets.Length;i++){Address(c,3,offsets[i]);c.Add(0x40);Word(c,1,values[i]);c.AddRange(new byte[]{0x3f,0x61});next.Add(Branch(c,8));}
   c.AddRange(new byte[]{0x20,0xb2});Require(c,9);c.AddRange(new byte[]{0x22,0xb3});int advance=c.Count;foreach(int branch in next)Target(c,branch,advance);c.AddRange(new byte[]{0xa1,38,0x23,0x51,0xe4});int again=Branch(c,8);Target(c,again,scan);c.AddRange(new byte[]{0x20,0xb2});Require(c,8);
   Word(c,0,Queue+6);c.AddRange(new byte[]{0xb7,0x13,0x60,0xa4,0,0xa1,6});int divide=c.Count;c.AddRange(new byte[]{0x20,0xb3});int aligned=Branch(c,9);c.AddRange(new byte[]{0x23,0x61});Require(c,10);c.Add(0xd4);int repeat=Branch(c,5);Target(c,repeat,divide);Target(c,aligned,c.Count);
   c.AddRange(new byte[]{0xa0,Tags,0xb2,0x11,0x50,0x21,0x54,0xa3,0});Address(c,12,4);c.AddRange(new byte[]{0x14,0x40,0xb4,0xc0,0xa2,0x40,0x3f,0x62});int low=Branch(c,7);c.AddRange(new byte[]{0xa2,0x45,0x3f,0x62});int high=Branch(c,6);Word(c,2,0xc0);c.AddRange(new byte[]{0xb4,0x72,0x3f,0x62});int inactive=Branch(c,8);c.AddRange(new byte[]{0xa2,6,0xb4,0x72,3,0x23,0xb0});int write=c.Count;foreach(int branch in new[]{low,high,inactive})Target(c,branch,write);
   c.AddRange(new byte[]{0xb3,0x3d,0x31});Native(c);Bin.Require(c.Count<=Size,"Splash queue helper exceeds allocation ("+c.Count+").");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
