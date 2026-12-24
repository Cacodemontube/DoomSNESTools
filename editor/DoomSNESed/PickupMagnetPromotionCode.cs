using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development-only transactional fixed->movable conversion. Not a live hook.
 // Caller must validate object-pool bounds and reserve a free slot before entry.
 // R7=fixed object, R8=free 38-byte movable slot, R9=sector first-object word;
 // R3/R4=integer XY, R5=floor Z, R6=sector | image<<8. R0=success.
 // Does not add a state-machine processing entry: native item AI has no state.
 // Tracked variants update native allocation counts; caller owns processing-list
 // exclusion, tracking, collision and accepted-pickup cleanup.
 // Clobbers R0/R1/R2/R10/R12/R13 and flags; returns through R11.
 public static class PickupMagnetPromotionCode {
  public const int Size=512,RecordSize=38,SourceOffset=32,MarkerOffset=34,OriginalFlagsOffset=36,Marker=0x4d47;
  static void Emit(List<byte> c,params byte[] b){c.AddRange(b);}
  static void Word(List<byte> c,int r,int v){Emit(c,(byte)(0xf0+r),(byte)v,(byte)(v>>8));}
  static int Branch(List<byte> c,int op){int at=c.Count;Emit(c,(byte)op,0,1);return at;}
  static void Target(List<byte> c,int at){int d=c.Count-at-2;Bin.Require(d>=-128&&d<=127,"Pickup promotion branch exceeds range.");c[at+1]=(byte)d;}
  static void Require(List<byte> c,int op){int valid=Branch(c,op);Emit(c,0xa0,0,0x9b,1);Target(c,valid);}
  static void Address(List<byte> c,int r,int offset){Emit(c,0xa1,(byte)offset,(byte)(0xb0+r),0x11,0x51);}
  static void Read(List<byte> c,int r,int offset,int into){Address(c,r,offset);Emit(c,(byte)(0x10+into),0x41);}
  static void Store(List<byte> c,int offset,int from){Address(c,8,offset);Emit(c,(byte)(0xb0+from),0x31);}
  static void CountGuard(List<byte> c,bool cleanup){Emit(c,0x3d,0xa0,0xb9,0xa1,(byte)(cleanup?2:1),0x3f,0x61);Require(c,13);Emit(c,0xa1,(byte)(cleanup?100:99),0x3f,0x61);Require(c,12);}
  // R8=promoted pickup, R9=sector head word. Call only after reward acceptance.
  // Caller must verify pool bounds. Tracked mode decrements allocated count.
 // Returns R0=success, clobbers additionally
  // R7 while checking origin metadata. Leaves original fixed pickup consumed.
  public static byte[] BuildCleanup(bool tracked=false){var c=new List<byte>();if(tracked)CountGuard(c,true);
   Read(c,8,MarkerOffset,2);Word(c,0,Marker);Emit(c,0xb2,0x3f,0x60);Require(c,9);
   Read(c,8,4,10);Word(c,2,0xc0);Emit(c,0xba,0x72);Word(c,1,0xc0);Emit(c,0x3f,0x61);Require(c,9);
   Address(c,8,5);Emit(c,0x3d,0x41,0xa1,27,0x3f,0x61);Require(c,6);Emit(c,0xa1,49,0x3f,0x61);Require(c,7);
   Read(c,8,SourceOffset,7);Emit(c,0x20,0xb7);Require(c,8);
   Read(c,8,OriginalFlagsOffset,12);Word(c,2,0xff47);Emit(c,0xbc,0x72,0x22,0xb0);Read(c,7,4,0);Emit(c,0x3f,0x62);Require(c,9);
   Read(c,8,0,12);Read(c,8,2,13);foreach(int link in new[]{12,13}){Emit(c,(byte)(0xb0+link),0x3f,0x68);Require(c,8);}
   Emit(c,0x20,0xbd);int head=Branch(c,9);Read(c,13,0,2);int previous=Branch(c,5);
   Target(c,head);Emit(c,0x12,0x49);Target(c,previous);Emit(c,0xb2,0x3f,0x68);Require(c,9);
   Emit(c,0x20,0xbc);int last=Branch(c,9);Read(c,12,2,2);Emit(c,0xb2,0x3f,0x68);Require(c,9);Target(c,last);
   Emit(c,0x20,0xbd);int first=Branch(c,9);Address(c,13,0);int linked=Branch(c,5);
   Target(c,first);Emit(c,0x21,0xb9);Target(c,linked);Emit(c,0xbc,0x31);
   Emit(c,0x20,0xbc);int end=Branch(c,9);Address(c,12,2);Emit(c,0xbd,0x31);Target(c,end);
   Emit(c,0x21,0xb8,0xa2,19,0xa0,0);int loop=c.Count;Emit(c,0x31,0xd1,0xd1,0xe2);int again=Branch(c,8);c[again+1]=(byte)(loop-again-2);
   Word(c,0,65535);Store(c,0,0);Emit(c,0xa0,0x40);Store(c,4,0);if(tracked)Emit(c,0x3d,0xa0,0xb9,0xe0,0x90);Emit(c,0xa0,1,0x9b,1);
   Bin.Require(c.Count<=Size,"Pickup cleanup code exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
  public static byte[] Build(bool tracked=false){var c=new List<byte>();if(tracked)CountGuard(c,false);
   // Entire preflight is read-only. A full slot or broken list cannot consume
   // the fixed pickup, unlike the barrel-specific native birth path.
   Emit(c,0xb7,0x3f,0x68);Require(c,8);Read(c,8,0,2);Word(c,0,65535);Emit(c,0xb2,0x3f,0x60);Require(c,9);
   Read(c,7,4,10);Word(c,2,0xd0);Emit(c,0xba,0x72);Word(c,1,0x90);Emit(c,0x3f,0x61);Require(c,9);
   Address(c,7,5);Emit(c,0x3d,0x41,0xa1,27,0x3f,0x61);Require(c,6);Emit(c,0xa1,49,0x3f,0x61);Require(c,7);
   Read(c,7,0,12);Read(c,7,2,13);foreach(int link in new[]{12,13}){Emit(c,(byte)(0xb0+link),0x3f,0x67);Require(c,8);Emit(c,(byte)(0xb0+link),0x3f,0x68);Require(c,8);}
   Emit(c,0x20,0xbd);int head=Branch(c,9);Read(c,13,0,2);int previous=Branch(c,5);
   Target(c,head);Emit(c,0x12,0x49);Target(c,previous);Emit(c,0xb2,0x3f,0x67);Require(c,9);
   Emit(c,0x20,0xbc);int last=Branch(c,9);Read(c,12,2,2);Emit(c,0xb2,0x3f,0x67);Require(c,9);Target(c,last);
   // Initialize only the actual 38-byte native structure, not assumed padding.
   Emit(c,0x21,0xb8,0xa2,19,0xa0,0);int loop=c.Count;Emit(c,0x31,0xd1,0xd1,0xe2);int again=Branch(c,8);int back=loop-again-2;c[again+1]=(byte)back;
   Store(c,0,12);Store(c,2,13);Store(c,8,3);Store(c,12,4);Store(c,14,5);Store(c,22,6);
   Store(c,SourceOffset,7);Word(c,0,Marker);Store(c,MarkerOffset,0);Store(c,OriginalFlagsOffset,10);
   Word(c,2,0x40);Emit(c,0xba,0xc2);Store(c,4,0);
   // Atomically substitute the movable record for the fixed record in the
   // existing sector chain. There are no calls or failure paths after commit.
   Emit(c,0x20,0xbd);int first=Branch(c,9);Address(c,13,0);int linked=Branch(c,5);
   Target(c,first);Emit(c,0x21,0xb9);Target(c,linked);Emit(c,0xb8,0x31);
   Emit(c,0x20,0xbc);int end=Branch(c,9);Address(c,12,2);Emit(c,0xb8,0x31);Target(c,end);
   Word(c,2,0xff47);Emit(c,0xba,0x72);Address(c,7,4);Emit(c,0x31);if(tracked)Emit(c,0x3d,0xa0,0xb9,0xd0,0x90);Emit(c,0xa0,1,0x9b,1);
   Bin.Require(c.Count<=Size,"Pickup promotion code exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
