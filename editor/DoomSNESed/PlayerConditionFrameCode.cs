using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Native player-entry wrapper. Runs downstream of the existing frame
 // handoff, so it need not replace pickup attraction/boost hooks. Installed by PlayerConditionAllocation.
 // Native frame-entry registers are scratch; native Joy/Dead prefix is replayed.
 public static class PlayerConditionFrameCode {
  public const int Hook=0x184,Size=512,WalkScale=384;
  public static readonly byte[] Native={0x3d,0xa9,0xf8,0x3d,0xa1,0x16,0xe1,0x0b,0x1f,1};
  static void Word(List<byte> c,int r,int n){c.AddRange(new[]{(byte)(0xf0+r),(byte)n,(byte)(n>>8)});}
  static int Branch(List<byte> c,int op){int at=c.Count;c.AddRange(new[]{(byte)op,(byte)0,(byte)1});return at;}
  static void Target(List<byte> c,int at,int p){int d=p-at-2;Bin.Require(d>=-128&&d<=127,"Condition frame branch exceeds native range.");c[at+1]=(byte)d;}
  static void Call(List<byte> c,int p,int target){int at=c.Count;Word(c,11,0);Word(c,13,target);c.AddRange(new byte[]{0x9d,1});c[at+1]=(byte)(p+c.Count);c[at+2]=(byte)((p+c.Count)>>8);}
  static void JumpNative(List<byte> c,int target){Word(c,0,target);c.AddRange(new byte[]{0xa8,0,0x3d,0x98,1});}
  static void Guard(List<byte> c,List<int> done,int pass){int yes=Branch(c,pass);done.Add(c.Count);Word(c,13,0);c.AddRange(new byte[]{0x9d,1});Target(c,yes,c.Count);}
  public static byte[] Build(int p,int storage,int timer,bool stamina,bool active,bool legacy=false){if(active)return BuildActive(p,storage,timer,stamina,legacy);var c=new List<byte>();c.AddRange(new byte[]{0x3d,0xa9,0xf8,0x3d,0xa1,0x16,0xe1});int alive=Branch(c,0x0b);JumpNative(c,0x818e);Target(c,alive,c.Count);JumpNative(c,legacy?0x81ad:0x81ac);while(c.Count<Size)c.Add(1);return c.ToArray();}
  public static byte[] Build(int p,int storage,int timer,bool stamina){return BuildActive(p,storage,timer,stamina,false);}
  static byte[] BuildActive(int p,int storage,int timer,bool stamina,bool legacy){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000&&storage>=0x1e0010&&storage+PlayerConditionStorageCode.Size<=0x1f0000&&timer>=0x1e0010&&timer+PlayerConditionTimerCode.Size<=0x1f0000,"Condition frame must fit bank5e.");var c=new List<byte>();var done=new List<int>();
   c.AddRange(new byte[]{0x3d,0xa0,0x16,0x20,0xb0});Guard(c,done,9);c.AddRange(new byte[]{0x3d,0xa0,0xc6});Word(c,1,0x5a8e);c.AddRange(new byte[]{0x3f,0x61});Guard(c,done,9);
   c.AddRange(new[]{(byte)0xa7,(byte)(stamina?1:0)});Call(c,p,storage);c.AddRange(new byte[]{0x20,0xb8});Guard(c,done,8);
   c.AddRange(new byte[]{0xa7,0});if(stamina){c.AddRange(new byte[]{0x3d,0xa0,0xf8});Word(c,1,0x8000);c.Add(0x71);int noRun=Branch(c,9);c.AddRange(new byte[]{0x3d,0xa0,0xfa,0x20,0xb0});int movingMouse=Branch(c,8);c.AddRange(new byte[]{0x3d,0xa0,0xf8});Word(c,1,0x0c30);c.Add(0x71);int noMove=Branch(c,9);Target(c,movingMouse,c.Count);c.AddRange(new byte[]{0xa7,1});Target(c,noRun,c.Count);Target(c,noMove,c.Count);}
   c.AddRange(new byte[]{0x3d,0xa3,0xf7});Call(c,p,timer);c.AddRange(new byte[]{0x3d,0xa9,0xf8});if(stamina){c.AddRange(new byte[]{0x27,0xb7});int notRunning=Branch(c,9);c.AddRange(new byte[]{0x20,0xb0});int allowed=Branch(c,8);c.AddRange(new byte[]{0x3d,0xa0,0xfa});Call(c,p,p+WalkScale);c.AddRange(new byte[]{0x3e,0xa0,0xfa});Word(c,1,0x30);c.AddRange(new byte[]{0xb9,0x71});int noStrafeScale=Branch(c,9);c.AddRange(new byte[]{0x3d,0xa0,0xf9});Call(c,p,p+WalkScale);c.AddRange(new byte[]{0x3e,0xa0,0xf9});Target(c,noStrafeScale,c.Count);Word(c,1,0x7fff);c.AddRange(new byte[]{0x29,0x71});Target(c,notRunning,c.Count);Target(c,allowed,c.Count);}
   c.AddRange(new byte[]{0x24,0xb4});int notStunned=Branch(c,9);c.AddRange(new byte[]{0xa0,0,0x3e,0xa0,0xfa});Word(c,1,0x30);c.AddRange(new byte[]{0xb9,0x71});int notStrafing=Branch(c,9);c.AddRange(new byte[]{0xa0,0,0x3e,0xa0,0xf9});Target(c,notStrafing,c.Count);Word(c,1,0x73cf);c.AddRange(new byte[]{0x29,0x71});Target(c,notStunned,c.Count);c.AddRange(new byte[]{0x3e,0xa9,0xf8});
   int finish=c.Count;foreach(int at in done){c[at+1]=(byte)(p+finish);c[at+2]=(byte)((p+finish)>>8);}c.AddRange(new byte[]{0x3d,0xa9,0xf8,0x3d,0xa1,0x16,0xe1});int alive=Branch(c,0x0b);JumpNative(c,0x818e);Target(c,alive,c.Count);JumpNative(c,legacy?0x81ad:0x81ac);Bin.Require(c.Count<=WalkScale,"Condition frame overlaps walking conversion.");while(c.Count<WalkScale)c.Add(1);c.AddRange(PlayerConditionWalkScaleCode.Build());Bin.Require(c.Count<=Size,"Condition frame exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
