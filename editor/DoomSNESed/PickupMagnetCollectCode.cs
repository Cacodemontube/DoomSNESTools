using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development post-reward hook, after native messages/sound. Not yet installed
 // in exported ROMs. Normal fixed pickups and dropped enemy items retain their
 // original branches. Only verified promoted pickup records are reclaimed.
 public static class PickupMagnetCollectCode {
  public const int Hook=0x2c5e,Size=1024;
  public static readonly byte[] Native={0x3d,0xac,0x95,0xbc,0x12,0x3e,0x54,0x11,0x3d,0x42,0xb1,0x4d,0x50,0x21,0x0a,0x0b,0x10,0xa1,0x10,0x3d,0x71,0x3d,0x32,0xff,8,0xab,1};
  static void Emit(List<byte> c,params byte[] b){c.AddRange(b);}
  static void Word(List<byte> c,int r,int v){Emit(c,(byte)(0xf0+r),(byte)v,(byte)(v>>8));}
  static int Branch(List<byte> c,int op){int at=c.Count;Emit(c,(byte)op,0,1);return at;}
  static void Target(List<byte> c,int at,int target){int d=target-at-2;Bin.Require(d>=-128&&d<=127,"Attraction collection branch exceeds range.");c[at+1]=(byte)d;}
  static void Require(List<byte> c,List<int> failures,int op){int yes=Branch(c,op);failures.Add(c.Count+1);Word(c,11,0);Emit(c,0x9b,1);Target(c,yes,c.Count);}
  static void Address(List<byte> c,int r,int offset){Emit(c,0xa1,(byte)offset,(byte)(0xb0+r),0x11,0x51);}
  static void Read(List<byte> c,int r,int offset,int into){Address(c,r,offset);Emit(c,(byte)(0x10+into),0x41);}
  static void JumpNative(List<byte> c,int pc){Emit(c,0xa0,0,0x3f,0xdf);Word(c,0,pc);Emit(c,0xab,0,0x3d,0x9b,1);}
  public static void ValidateContext(byte[] b){PickupMagnetMoveCode.ValidateLayout(b);int objects=ActorObjectTables.DefinitionBase(b);var expected=new byte[]{0xa0,GraphicsAssets.CpuBank(objects),0x3f,0xdf,0x3d,0xa0,0xa6,0x3f,0x85,0xf1,0,0};Bin.W16(expected,10,objects);Bin.Require(Bin.Matches(b,0x2c79,expected),"Unmapped native pickup counting continuation.");}
  public static void ValidateLayout(byte[] b){ValidateContext(b);Bin.Require(Bin.Matches(b,Hook,Native),"Unmapped native accepted-pickup continuation.");}
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000,"Attraction collection helper must fit bank5e.");var b=new byte[Native.Length];for(int i=0;i<b.Length;i++)b[i]=1;byte[] jump={0xf0,(byte)p,(byte)(p>>8),0xac,0x5e,0x3d,0x9c,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);return b;}
  public static byte[] Build(int p){Bridge(p);var c=new List<byte>();var failures=new List<int>();Emit(c,0x3d,0xac,0x95);
   Read(c,12,4,2);Word(c,1,0xd0);Emit(c,0xb2,0x71);Word(c,1,0xd0);Emit(c,0x3f,0x61);Require(c,failures,9);
   Emit(c,0xb2,0xc0,0xa1,27,0x3f,0x61);Require(c,failures,13);Emit(c,0xa1,49,0x3f,0x61);Require(c,failures,12);
   Word(c,1,0x5ab4);Emit(c,0xbc,0x3f,0x61);Require(c,failures,13);Word(c,1,0x6966);Emit(c,0xbc,0x3f,0x61);Require(c,failures,12);
   Word(c,1,0x5ab4);Emit(c,0xbc,0x61,0xa1,38);int align=c.Count;Emit(c,0x20,0xb0);int aligned=Branch(c,9);Emit(c,0x3f,0x61);Require(c,failures,13);Emit(c,0x61);int again=Branch(c,5);Target(c,again,align);Target(c,aligned,c.Count);
   Read(c,12,34,0);Word(c,1,0x4d47);Emit(c,0x3f,0x61);Require(c,failures,9);Read(c,12,32,6);
   Word(c,1,0x6966);Emit(c,0xb6,0x3f,0x61);Require(c,failures,13);Word(c,1,0x6f06);Emit(c,0xb6,0x3f,0x61);Require(c,failures,12);Word(c,1,0x6966);Emit(c,0xb6,0x61,0xa1,7,0x71);Require(c,failures,9);
   Read(c,12,36,11);Emit(c,0xa1,0x40,0xbb,0xc1,0x3f,0x62);Require(c,failures,9);
   Read(c,6,4,2);Word(c,1,0xff47);Emit(c,0xbb,0x71,0x3f,0x62);Require(c,failures,9);
   Emit(c,0x3d,0xa0,0xb9,0xa1,2,0x3f,0x61);Require(c,failures,13);Emit(c,0xa1,100,0x3f,0x61);Require(c,failures,12);
   Address(c,12,22);Emit(c,0x3d,0x41,0x3d,0xa1,0x4d,0x3f,0x61);Require(c,failures,12);Emit(c,0x22,0xb0);Word(c,0,206);Emit(c,0xb1,0x3f,0x60);Require(c,failures,12);Emit(c,0x20,0xb2,0x3f,0x8e);Word(c,1,0x308c);Emit(c,0x1e,0x51);
   Read(c,12,0,4);Read(c,12,2,3);foreach(int r in new[]{3,4}){Emit(c,(byte)(0x20+r),(byte)(0xb0+r));int empty=Branch(c,9);Word(c,0,0x5a8e);Emit(c,(byte)(0xb0+r),0x3f,0x60);Require(c,failures,13);Word(c,0,0x6f06);Emit(c,(byte)(0xb0+r),0x3f,0x60);Require(c,failures,12);Emit(c,(byte)(0xb0+r),0x3f,0x6c);Require(c,failures,8);Target(c,empty,c.Count);}
   Emit(c,0x23,0xb3);int first=Branch(c,9);Read(c,3,0,2);int previous=Branch(c,5);Target(c,first,c.Count);Emit(c,0x21,0xbe,0x12,0x41);Target(c,previous,c.Count);Emit(c,0xb2,0x3f,0x6c);Require(c,failures,9);
   Emit(c,0x24,0xb4);int last=Branch(c,9);Read(c,4,2,2);Emit(c,0xb2,0x3f,0x6c);Require(c,failures,9);Target(c,last,c.Count);
   // Commit: unlink, apply the original item-count flag, release allocation.
   Emit(c,0x23,0xb3);int head=Branch(c,9);Address(c,3,0);int linked=Branch(c,5);Target(c,head,c.Count);Emit(c,0x21,0xbe);Target(c,linked,c.Count);Emit(c,0xb4,0x31);
   Emit(c,0x24,0xb4);int end=Branch(c,9);Address(c,4,2);Emit(c,0xb3,0x31);Target(c,end,c.Count);
   // Only original pickup IDs27..48 pass the guards above. Version2 actor
   // modules validate their native-table mirror, so this legacy lookup stays
   // correct without expanding or changing the installed attraction format.
   Address(c,12,5);Emit(c,0x3d,0x41,0xa1,0x5b,0xb1,0x3f,0xdf,0x3f,0x85);Word(c,1,0xfe9a);Emit(c,0x1e,0x51,0xef,0xa1,0x20,0x71);int notCounted=Branch(c,9);Emit(c,0x3d,0xa0,0x25,0xd0,0x90);Target(c,notCounted,c.Count);
   Emit(c,0x21,0xbc,0xa2,19,0xa0,0);int zero=c.Count;Emit(c,0x31,0xd1,0xd1,0xe2);int more=Branch(c,8);Target(c,more,zero);
   Address(c,12,0);Word(c,0,65535);Emit(c,0x31);Address(c,12,4);Emit(c,0xa0,0x40,0x31,0x3d,0xa0,0xb9,0xe0,0x90);JumpNative(c,0xab08);
   int fallback=p+c.Count;foreach(int at in failures){c[at]=(byte)fallback;c[at+1]=(byte)(fallback>>8);}
   Emit(c,0xbc,0x12,0x3e,0x54,0x11,0x3d,0x42,0xb1,0x4d,0x50,0x21);int fixedItem=c.Count;Emit(c,10,0,0x10);Emit(c,0xa1,0x10,0x3d,0x71,0x3d,0x32);JumpNative(c,0xab08);Target(c,fixedItem,c.Count);JumpNative(c,0xac79);
   Bin.Require(c.Count<=Size,"Attraction collection helper exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
