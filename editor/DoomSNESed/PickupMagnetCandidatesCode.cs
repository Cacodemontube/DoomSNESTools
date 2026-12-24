using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development read-only iterator for fixed pickup records. R12=start record
 // (0 starts the pool); returns R12=candidate or0 and R7/R8=item XY, R9/R10=
 // player XY. Caller must verify sector-chain membership before promotion and
 // advance past refused candidates. R11 preserved; other registers clobbered.
 // ROMB is selected internally and not preserved. No global cursor/RAM writes.
 public static class PickupMagnetCandidatesCode {
  public const int Size=768,Table=Size-22;
  static void Emit(List<byte> c,params byte[] b){c.AddRange(b);}
  static void Word(List<byte> c,int r,int value){Emit(c,(byte)(0xf0+r),(byte)value,(byte)(value>>8));}
  static int Branch(List<byte> c,int op){int p=c.Count;Emit(c,(byte)op,0,1);return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Attraction candidate branch exceeds range.");c[p+1]=(byte)d;}
  static void Require(List<byte> c,int op){int yes=Branch(c,op);Emit(c,0xac,0,0x9b,1);Target(c,yes,c.Count);}
  static void SkipUnless(List<byte> c,List<int> next,int op){int yes=Branch(c,op);next.Add(c.Count+1);Word(c,13,0);Emit(c,0x9d,1);Target(c,yes,c.Count);}
  static void Address(List<byte> c,int offset){Emit(c,0xa1,(byte)offset,0xbc,0x11,0x51);}
  static void Delta(List<byte> c,List<int> next,int player,int item,int result,int radius){Emit(c,(byte)(0xb0+player),(byte)(0x10+result),(byte)(0x60+item));SkipUnless(c,next,14);Emit(c,(byte)(0x20+result),(byte)(0xb0+result));int positive=Branch(c,10);Emit(c,0xa0,0,(byte)(0x10+result),(byte)(0x60+result));Target(c,positive,c.Count);Word(c,0,radius+1);Emit(c,(byte)(0xb0+result),0x3f,0x60);SkipUnless(c,next,12);}
  public static byte[] Build(int p,int radius,int enabledTypes){Bin.Require(p>=0x1e0010&&p<=0x1f0000-Size&&radius>=0&&radius<=1024&&enabledTypes>=0&&enabledTypes<=0x3fffff,"Invalid attraction candidate allocation/radius/type mask.");var c=new List<byte>();var next=new List<int>();
   Emit(c,0x3d,0xa0,0x16,0x20,0xb0);Require(c,9);Emit(c,0x3d,0xa0,4,0x20,0xb0);Require(c,8);
   Emit(c,0x3d,0xa0,0xc6);Word(c,1,0x5a8e);Emit(c,0x3f,0x61);Require(c,9);
   Emit(c,0xa1,32,0x11,0x51,0x41,0x20,0xb0);Require(c,10);Require(c,8);
   Emit(c,0x3d,0xa0,0xc6,0xa1,8,0x11,0x51,0x19,0x41,0xd1,0xd1,0xd1,0xd1,0x1a,0x41);
   if(radius==0||enabledTypes==0){Emit(c,0xac,0,0x9b,1);}else{
    Emit(c,0x2c,0xbc);int hasStart=Branch(c,8);Word(c,12,0x6966);Target(c,hasStart,c.Count);
    Word(c,1,0x6966);Emit(c,0xbc,0x3f,0x61);Require(c,13);Word(c,1,0x6f06);Emit(c,0xbc,0x3f,0x61);Require(c,12);
    Word(c,1,0x6966);Emit(c,0xbc,0x61,0xa1,7,0x71);Require(c,9);
    int loop=c.Count;Word(c,1,0x6f06);Emit(c,0xbc,0x3f,0x61);Require(c,12);
    Address(c,4);Emit(c,0x12,0x41);Word(c,1,0xd0);Emit(c,0xb2,0x71);Word(c,1,0x90);Emit(c,0x3f,0x61);SkipUnless(c,next,9);
    Emit(c,0xb2,0xc0,0xa1,27,0x3f,0x61);SkipUnless(c,next,13);Emit(c,0xa1,49,0x3f,0x61);SkipUnless(c,next,12);
    Emit(c,0xa1,27,0x61,0xa1,0x5e,0xb1,0x3f,0xdf);Word(c,1,p+Table);Emit(c,0x1e,0x51,0xef,0x20,0xb0);SkipUnless(c,next,8);
    Word(c,0,0x98);Emit(c,0x3d,0x40,0x3f,0xdf);Address(c,6);Emit(c,0x41);Word(c,1,0xfffd);Emit(c,0x3f,0x61);SkipUnless(c,next,12);
    Emit(c,0x2e,0xb0,0xef,0xde,0x3d,0xef,0x27,0xb0,0xde,0xef,0xde,0x3d,0xef,0x28,0xb0);
    Delta(c,next,9,7,1,radius);Delta(c,next,10,8,2,radius);
    Emit(c,0xb1,0x3f,0x62);int yMajor=Branch(c,7);Emit(c,0xb2,0x10,3,0x20,0x51);int measured=Branch(c,5);Target(c,yMajor,c.Count);Emit(c,0xb1,0x10,3,0x20,0x52);Target(c,measured,c.Count);
    Word(c,1,radius+1);Emit(c,0x3f,0x61);SkipUnless(c,next,12);Emit(c,0x9b,1);
    int skip=p+c.Count;foreach(int at in next){c[at]=(byte)skip;c[at+1]=(byte)(skip>>8);}Emit(c,0xa1,8,0x2c,0x51);Word(c,13,p+loop);Emit(c,0x9d,1);
   }
   Bin.Require(c.Count<=Table,"Attraction candidate code exceeds allocation.");while(c.Count<Size)c.Add(1);for(int i=0;i<22;i++)c[Table+i]=(byte)((enabledTypes>>i)&1);return c.ToArray();
  }
 }
}
