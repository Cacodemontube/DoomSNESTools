using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development frame continuation. Lookup only: ordinary frames never allocate
 // state. Tick both effects by native elapsed VBlanks, then free neutral state.
 // Next is the native player handoff or an existing attraction frame helper.
 // Not installed by EnginePatches yet. All frame-entry registers are scratch.
 public static class PlayerBoostFrameCode {
  public const int Size=320;
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Boost frame branch exceeds range.");c[p+1]=(byte)d;}
  static void Require(List<byte> c,List<int> done,int condition){int pass=Branch(c,condition);done.Add(c.Count);Word(c,13,0);c.AddRange(new byte[]{0x9d,1});Target(c,pass,c.Count);}
  static void Call(List<byte> c,int p,int target){int at=c.Count;Word(c,11,0);Word(c,13,target);c.AddRange(new byte[]{0x9d,1});c[at+1]=(byte)(p+c.Count);c[at+2]=(byte)((p+c.Count)>>8);}
  static void Address(List<byte> c,int into,int offset){c.AddRange(new byte[]{0xa0,(byte)offset,0xb8,(byte)(0x10+into),0x50});}
  public static byte[] Build(int p,int storage,int timer,int attractionContinuation=0){return Build(p,storage,timer,attractionContinuation,0);}
  public static byte[] Build(int p,int storage,int timer,int attractionContinuation,int projectiles){
   Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000&&storage>=0x1e0010&&storage+PlayerBoostStorageCode.Size<=0x1f0000&&timer>=0x1e0010&&timer+PlayerBoostTimerCode.Size<=0x1f0000,"Boost frame helpers must fit bank5e.");
   Bin.Require(attractionContinuation==0||attractionContinuation>=0x1e0010&&attractionContinuation+PickupMagnetFrameCode.Size<=0x1f0000,"Invalid attraction frame continuation.");
   Bin.Require(projectiles==0||projectiles>=0x1e0010&&projectiles+PlayerBoostProjectileLiveCode.Size<=0x1f0000,"Invalid live projectile query.");
   var c=new List<byte>();var done=new List<int>();
   c.AddRange(new byte[]{0x3d,0xa0,0xc6});Word(c,1,0x5a8e);c.AddRange(new byte[]{0x3f,0x61});Require(c,done,9);
   c.AddRange(new byte[]{0x3d,0xa0,0x16,0x20,0xb0});Require(c,done,9);
   c.AddRange(new byte[]{0x3d,0xa0,4,0x20,0xb0});Require(c,done,8);
   Word(c,1,0x5aae);c.AddRange(new byte[]{0x41,0x20,0xb0});Require(c,done,10);Require(c,done,8);
   c.AddRange(new byte[]{0x3d,0xa0,0xf7,0x20,0xb0});Require(c,done,10);Require(c,done,8);
   c.AddRange(new byte[]{0xa7,0});Call(c,p,storage);c.AddRange(new byte[]{0x20,0xb8});Require(c,done,8);
   c.AddRange(new byte[]{0x3d,0xa3,0xf7});Address(c,2,PlayerBoostStorageCode.Damage);Call(c,p,timer);Address(c,2,PlayerBoostStorageCode.Speed);Call(c,p,timer);
   foreach(int offset in new[]{PlayerBoostStorageCode.Damage,PlayerBoostStorageCode.Speed}){Address(c,1,offset);c.AddRange(new byte[]{0x41,0xa1,1,0x3f,0x61});Require(c,done,9);}
   if(projectiles!=0){Call(c,p,projectiles);c.AddRange(new byte[]{0x20,0xb0});Require(c,done,9);}
   // Both effects expired. The owned record has never entered any sector or
   // processing list, so only its allocation and payload need to be released.
   c.AddRange(new byte[]{0x21,0xb8,0xa2,19,0xa0,0});int clear=c.Count;c.AddRange(new byte[]{0x31,0xd1,0xd1,0xe2});int again=Branch(c,8);Target(c,again,clear);
   Word(c,0,65535);c.AddRange(new byte[]{0x38});Address(c,1,4);c.AddRange(new byte[]{0xa0,0x40,0x31,0x3d,0xa0,0xb9,0xe0,0x90});
   int finish=c.Count;foreach(int word in done){c[word+1]=(byte)(p+finish);c[word+2]=(byte)((p+finish)>>8);}
   if(attractionContinuation==0)c.AddRange(PickupMagnetFrameCode.NativeHandoff);else{Word(c,13,attractionContinuation);c.AddRange(new byte[]{0x9d,1});}
   Bin.Require(c.Count<=Size,"Boost frame exceeds allocation ("+c.Count+").");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
