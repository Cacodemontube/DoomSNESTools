using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development player movement wrapper. Extra XY sweeps precede the original
 // full movement/gravity call; native outer friction runs once afterwards.
 // Stored velocity is never multiplied, avoiding exponential acceleration and
 // signed8.8 overflow. Owner word36 holds only a synchronous sweep counter.
 public static class PlayerBoostMovementCode {
  public const int Hook=0x3fa,ReturnHook=0xa2f,Resume=256,Size=384;
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Movement boost branch exceeds range.");c[p+1]=(byte)d;}
  static void Address(List<byte> c,int offset){c.AddRange(new byte[]{0xa0,(byte)offset,0xb8,0x11,0x50});}
  static void Prepare(List<byte> c){Word(c,1,0x122);Word(c,0,0x84);c.AddRange(new byte[]{0x3d,0x31});Word(c,1,0x152);c.AddRange(new byte[]{0xa0,0x18,0x3d,0x31});}
  static void Move(List<byte> c,bool extra){Prepare(c);Word(c,11,extra?0x8a2f:0x8402);Word(c,0,0xa42f);Word(c,1,extra?0x9fcb:0x9281);c.AddRange(new byte[]{0xa8,0,0xb1,0x3d,0x98,1});}
  static void Require(List<byte> c,List<int> fallback,int condition){int pass=Branch(c,condition);fallback.Add(c.Count);Word(c,13,0);c.AddRange(new byte[]{0x9d,1});Target(c,pass,c.Count);}
  static void Lookup(List<byte> c,int p,int storage,List<int> fallback){c.AddRange(new byte[]{0xa7,0});int at=c.Count;Word(c,11,0);Word(c,13,storage);c.AddRange(new byte[]{0x9d,1});c[at+1]=(byte)(p+c.Count);c[at+2]=(byte)((p+c.Count)>>8);c.AddRange(new byte[]{0x20,0xb8});Require(c,fallback,8);}
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Movement boost must fit bank5e.");return new byte[]{0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};}
  public static byte[] ReturnBridge(int p){Bridge(p);return new byte[]{0xf0,(byte)(p+Resume),(byte)((p+Resume)>>8),0xa8,0x5e,0x3d,0x98,1};}
  public static void ValidateLayout(byte[] b){PickupMagnetMoveCode.ValidateLayout(b);Bin.Require(Bin.Matches(b,0x3e8,new byte[]{0xf1,0x22,1,0xf0,0x84,0,0x3d,0x31,0xf1,0x52,1,0xa0,0x18,0x3d,0x31,0x3d,0xac,0xc6,0xf0,0x2f,0xa4,0x94,0xff,0x81,0x92,1})&&Bin.Matches(b,ReturnHook,new byte[8]),"Unmapped native player movement call/masks or return padding.");}
  public static byte[] Build(int p,int storage){Bridge(p);Bin.Require(storage>=0x1e0010&&storage+PlayerBoostStorageCode.Size<=0x1f0000,"Movement boost lookup must fit bank5e.");var c=new List<byte>();var fallback=new List<int>();
   Word(c,1,0x5a8e);c.AddRange(new byte[]{0xbc,0x3f,0x61});Require(c,fallback,9);c.AddRange(new byte[]{0x3d,0xa0,0xc6,0x3f,0x61});Require(c,fallback,9);c.AddRange(new byte[]{0x3d,0xa0,0x16,0x20,0xb0});Require(c,fallback,9);Word(c,1,0x5aae);c.AddRange(new byte[]{0x41,0x20,0xb0});Require(c,fallback,10);Require(c,fallback,8);c.AddRange(new byte[]{0x3d,0xa0,4,0x20,0xb0});Require(c,fallback,8);
   Lookup(c,p,storage,fallback);Address(c,10);c.AddRange(new byte[]{0x13,0x41,0x20,0xb3,0xa1,2,0x3f,0x61});Require(c,fallback,6);c.AddRange(new byte[]{0xa1,5,0x3f,0x61});Require(c,fallback,7);Address(c,12);c.AddRange(new byte[]{0x41,0x20,0xb0});Require(c,fallback,8);int finite=Branch(c,10);Word(c,1,65535);c.AddRange(new byte[]{0x3f,0x61});Require(c,fallback,9);Target(c,finite,c.Count);Address(c,36);c.AddRange(new byte[]{0x41,0x20,0xb0});Require(c,fallback,9);c.AddRange(new byte[]{0xe3,0xb3,0x31});int extra=c.Count;Move(c,true);
   Bin.Require(c.Count<=Resume,"Movement boost entry exceeds resume offset ("+c.Count+").");while(c.Count<Resume)c.Add(1);
   Lookup(c,p,storage,fallback);Address(c,36);c.AddRange(new byte[]{0x13,0x41,0x20,0xb3,0xa0,1,0xb3,0x3f,0x60});Require(c,fallback,6);c.AddRange(new byte[]{0xa0,4,0xb3,0x3f,0x60});Require(c,fallback,7);c.AddRange(new byte[]{0xe3,0xb3,0x31,0x20,0xb3});int finished=Branch(c,9);Word(c,13,p+extra);c.AddRange(new byte[]{0x9d,1});Target(c,finished,c.Count);foreach(int at in fallback){c[at+1]=(byte)(p+c.Count);c[at+2]=(byte)((p+c.Count)>>8);}Move(c,false);
   Bin.Require(c.Count<=Size,"Movement boost exceeds allocation ("+c.Count+").");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
