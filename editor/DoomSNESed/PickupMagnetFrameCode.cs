using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development frame-hook mapping; not installed by the converter yet.
 public static class PickupMagnetFrameCode {
  public const int Hook=0x1a39,ReturnBridge=0x9a30,Size=1024;
  public static readonly byte[] NativeHandoff={0x3d,0xa0,0xcc,0xa8,0,0x3d,0x98,1};
  public static void ValidateContext(byte[] b){PickupMagnetMoveCode.ValidateLayout(b);Bin.Require(Bin.Matches(b,0x1a41,new byte[]{0xf6,0x80,0x26,0x46,0x2d,0xb0,9,0xf0,0xd6,0xd6,0x1a,0x46}),"Unmapped attraction frame continuation.");}
  public static void ValidateLayout(byte[] b){ValidateContext(b);var bytes=new byte[17];Buffer.BlockCopy(NativeHandoff,0,bytes,9,8);Bin.Require(Bin.Matches(b,Hook-9,bytes)&&Bin.Matches(b,0x1a41,new byte[]{0xf6,0x80,0x26,0x46,0x2d,0xb0,9,0xf0,0xd6,0xd6,0x1a,0x46}),"Unmapped attraction frame handoff/alignment bridge.");}
  static void Emit(List<byte> c,params byte[] b){c.AddRange(b);}
  static void Word(List<byte> c,int r,int v){Emit(c,(byte)(0xf0+r),(byte)v,(byte)(v>>8));}
  static int Branch(List<byte> c,int op){int at=c.Count;Emit(c,(byte)op,0,1);return at;}
  static void Target(List<byte> c,int at){int d=c.Count-at-2;Bin.Require(d>=-128&&d<=127,"Attraction frame branch exceeds range.");c[at+1]=(byte)d;}
  static void Require(List<byte> c,List<int> target,int op){int yes=Branch(c,op);target.Add(c.Count+1);Word(c,13,0);Emit(c,0x9d,1);Target(c,yes);}
  static void Address(List<byte> c,int r,int offset){Emit(c,0xa1,(byte)offset,(byte)(0xb0+r),0x11,0x51);}
  static void Read(List<byte> c,int r,int offset,int into){Address(c,r,offset);Emit(c,(byte)(0x10+into),0x41);}
  static void Patch(List<byte> c,List<int> sites,int value){foreach(int at in sites){c[at]=(byte)value;c[at+1]=(byte)(value>>8);}}
  static void Call(List<byte> c,int target,int p){int returned=c.Count+1;Word(c,11,0);Word(c,13,target);Emit(c,0x9d,1);c[returned]=(byte)(p+c.Count);c[returned+1]=(byte)((p+c.Count)>>8);}
  static void NativeSector(List<byte> c,int p){int returned=c.Count+1;Word(c,0,0);Emit(c,0x3e,0xa0,0xc1);Word(c,11,ReturnBridge);Word(c,0,0x8cc9);Emit(c,0xad,0,0x3d,0x9d,1);c[returned]=(byte)(p+c.Count);c[returned+1]=(byte)((p+c.Count)>>8);}
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p<=0x1f0000-Size,"Attraction frame helper must fit bank5e.");var b=new byte[17];Buffer.BlockCopy(PickupMagnetMoveCode.SharedNativeBridge(),0,b,0,9);byte[] jump={0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1};Buffer.BlockCopy(jump,0,b,9,8);return b;}
  // Update existing promoted items, then scan/promote new fixed pickups. Newly
  // promoted items move once here and join the mobile scan on the next frame.
  public static byte[] Build(int p,int move,bool enabled,int candidates=-1,int pool=-1,int promotion=-1){Bridge(p);Bin.Require(move>=0&&move<=65535,"Invalid attraction movement address.");bool provision=candidates>=0;Bin.Require(provision?candidates<=65535&&pool>=0&&pool<=65535&&promotion>=0&&promotion<=65535:pool<0&&promotion<0,"Invalid attraction promotion helpers.");var c=new List<byte>();var done=new List<int>();var next=new List<int>();var mobileEnd=new List<int>();if(enabled){
   Emit(c,0x3d,0xa0,0x16,0x20,0xb0);Require(c,done,9);Emit(c,0x3d,0xa0,4,0x20,0xb0);Require(c,done,8);
   Emit(c,0x3d,0xa0,0xc6);Word(c,1,0x5a8e);Emit(c,0x3f,0x61);Require(c,done,9);Emit(c,0xa1,32,0x11,0x51,0x41,0x20,0xb0);Require(c,done,10);Require(c,done,8);
   Emit(c,0x3d,0xa0,0xb9,0xa1,1,0x3f,0x61);Require(c,done,13);Emit(c,0xa1,100,0x3f,0x61);Require(c,done,12);Word(c,12,0x5ab4);
   int loop=c.Count;Word(c,1,0x6966);Emit(c,0xbc,0x3f,0x61);Require(c,mobileEnd,12);
   Read(c,12,4,2);Word(c,1,0xd0);Emit(c,0xb2,0x71);Word(c,1,0xd0);Emit(c,0x3f,0x61);Require(c,next,9);
   Emit(c,0xb2,0xc0,0xa1,27,0x3f,0x61);Require(c,next,13);Emit(c,0xa1,49,0x3f,0x61);Require(c,next,12);
   Read(c,12,34,0);Word(c,1,0x4d47);Emit(c,0x3f,0x61);Require(c,next,9);Read(c,12,32,6);
   Word(c,1,0x6966);Emit(c,0xb6,0x3f,0x61);Require(c,next,13);Word(c,1,0x6f06);Emit(c,0xb6,0x3f,0x61);Require(c,next,12);Word(c,1,0x6966);Emit(c,0xb6,0x61,0xa1,7,0x71);Require(c,next,9);
   Read(c,12,36,11);Emit(c,0xa1,0x40,0xbb,0xc1,0x3f,0x62);Require(c,next,9);Read(c,6,4,2);Word(c,1,0xff47);Emit(c,0xbb,0x71,0x3f,0x62);Require(c,next,9);
   Address(c,12,22);Emit(c,0x3d,0x41,0x3d,0xa1,0x4d,0x3f,0x61);Require(c,next,12);Emit(c,0x22,0xb0);Word(c,0,206);Emit(c,0xb1,0x3f,0x60);Require(c,next,12);Emit(c,0x20,0xb2,0x3f,0x8e);Word(c,1,0x308c);Emit(c,0x1e,0x51);
   Read(c,12,0,4);Read(c,12,2,3);foreach(int r in new[]{3,4}){Emit(c,(byte)(0x20+r),(byte)(0xb0+r));int empty=Branch(c,9);Word(c,0,0x5a8e);Emit(c,(byte)(0xb0+r),0x3f,0x60);Require(c,next,13);Word(c,0,0x6f06);Emit(c,(byte)(0xb0+r),0x3f,0x60);Require(c,next,12);Emit(c,(byte)(0xb0+r),0x3f,0x6c);Require(c,next,8);Target(c,empty);}
   Emit(c,0x23,0xb3);int first=Branch(c,9);Read(c,3,0,2);int previous=Branch(c,5);Target(c,first);Emit(c,0x21,0xbe,0x12,0x41);Target(c,previous);Emit(c,0xb2,0x3f,0x6c);Require(c,next,9);
   Emit(c,0x24,0xb4);int last=Branch(c,9);Read(c,4,2,2);Emit(c,0xb2,0x3f,0x6c);Require(c,next,9);Target(c,last);
   Emit(c,0xa1,38,0xbc,0x51);Address(c,12,20);Emit(c,0x31);int returned=c.Count+1;Word(c,11,0);Word(c,13,move);Emit(c,0x9d,1);c[returned]=(byte)(p+c.Count);c[returned+1]=(byte)((p+c.Count)>>8);
   Read(c,12,20,2);Emit(c,0xa0,0,0x31,0x2c,0xb2);Word(c,13,p+loop);Emit(c,0x9d,1);
   Patch(c,next,p+c.Count);Emit(c,0xa1,38,0x2c,0x51);Word(c,13,p+loop);Emit(c,0x9d,1);
   Patch(c,mobileEnd,p+c.Count);
   if(provision){var advance=new List<int>();Word(c,12,0x6966);int fixedLoop=c.Count;Call(c,candidates,p);Emit(c,0x2c,0xbc);Require(c,done,8);NativeSector(c,p);
    Word(c,1,205);Emit(c,0xb6,0x3f,0x61);Require(c,advance,12);Emit(c,0x3d,0xa1,0x4d,0xb6,0x3f,0x61);Require(c,advance,12);
    Emit(c,0xb6,0x3f,0x8e);Word(c,1,0x308c);Emit(c,0x19,0x51,0xa1,10,0xb9,0x11,0x61,0x15,0x41,0x23,0xb7,0x24,0xb8,0x27,0xbc);
    Call(c,pool,p);Emit(c,0x28,0xb8);Require(c,done,8);Call(c,promotion,p);Emit(c,0x2c,0xb7,0x20,0xb0);Require(c,advance,8);
    Emit(c,0xa1,8,0xb7,0x51,0x2c,0xb8);Address(c,12,20);Emit(c,0x31);Call(c,move,p);Read(c,12,20,2);Emit(c,0xa0,0,0x31,0x2c,0xb2);Word(c,13,p+fixedLoop);Emit(c,0x9d,1);
    Patch(c,advance,p+c.Count);Emit(c,0xa1,8,0x2c,0x51);Word(c,13,p+fixedLoop);Emit(c,0x9d,1);
   }
  }
  Patch(c,done,p+c.Count);c.AddRange(NativeHandoff);Bin.Require(c.Count<=Size,"Attraction frame loop exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();}
 }
}
