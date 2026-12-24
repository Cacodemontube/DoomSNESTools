using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development-only persistent boost state in a borrowed, inactive movable
 // record. Not linked into sectors or the native processing list. Allocation
 // uses Next!=ffff so native allocation cannot reuse it. Native pool reset
 // invalidates ownership. This costs one object slot, not extra global RAM.
 // R7=1 permits creation; otherwise lookup only. Returns R8=record or0.
 // Scratch R0..R6/R8/flags; preserves R7,R9..R14 and banks.
 public static class PlayerBoostStorageCode {
  public const int Size=384,Damage=6,Speed=10,Magic=14;
  public static readonly int[] Signature={0x5344,0x4254,0x3030,0x2131}; // DSTB001!
  static void Word(List<byte> c,int op,int value){c.AddRange(new byte[]{(byte)op,(byte)value,(byte)(value>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int at){int d=at-p-2;Bin.Require(d>=-128&&d<=127,"Boost state branch exceeds range.");c[p+1]=(byte)d;}
  static void Exit(List<byte> c,int continuation){if(continuation<0)c.AddRange(new byte[]{0x9b,1});else{Word(c,0xff,continuation);c.Add(1);}}
  static void Fail(List<byte> c,int continuation){c.AddRange(new byte[]{0xa8,0});Exit(c,continuation);}
  static void Guard(List<byte> c,int op,int continuation){int valid=Branch(c,op);Fail(c,continuation);Target(c,valid,c.Count);}
  static void Address(List<byte> c,int offset){c.AddRange(new byte[]{0xa0,(byte)offset,0xb8,0x10,0x50});}
  static void Store(List<byte> c,int offset,int value){Address(c,offset);Word(c,0xf1,value);c.AddRange(new byte[]{0xb1,0x30});}
  public static byte[] Build(){return BuildWithSignature(Signature,1,1);}
  public static byte[] BuildWithSignature(int[] signature,int initial6,int initial10,int continuation=-1,int dynamicSuffix=-1){
   return BuildState(signature,initial6,initial10,continuation,dynamicSuffix,false);
  }
  internal static byte[] BuildCompactWithSignature(int[] signature,int initial6,int initial10,int continuation,int dynamicSuffix){return BuildState(signature,initial6,initial10,continuation,dynamicSuffix,true);}
  static byte[] BuildState(int[] signature,int initial6,int initial10,int continuation,int dynamicSuffix,bool compact){
   Bin.Require(signature!=null&&signature.Length==4&&System.Array.TrueForAll(signature,v=>v>=0&&v<=65535)&&initial6>=0&&initial6<=65535&&initial10>=0&&initial10<=65535,"Invalid persistent state identity or initial fields.");
   Bin.Require(continuation>=-1&&continuation<=65535&&(dynamicSuffix==-1||dynamicSuffix==5),"Invalid state allocator continuation or identity register.");int size=continuation<0&&dynamicSuffix<0?Size:512;
   var c=new List<byte>{0x3d,0xa3,0xb9,0x20,0xb3,0xa1,1,0x3f,0x61};Guard(c,6,continuation);
   c.AddRange(new byte[]{0xa1,100,0xb3,0x3f,0x61});Guard(c,7,continuation);
   c.AddRange(new byte[]{0xa4,0,0xa6,0,0xa2,99});Word(c,0xf8,PickupMagnetPoolCode.MovableStart+38);int scan=c.Count;
   c.AddRange(new byte[]{0x48,0xd0});int occupied=Branch(c,8);
   c.AddRange(new byte[]{0x20,0xb4});int haveFree=Branch(c,8);c.AddRange(new byte[]{0x24,0xb8});int freeDone=Branch(c,5);
   Target(c,occupied,c.Count);c.Add(0xe0);int notZero=Branch(c,8);
   var mismatch=new List<int>();int[] offsets={2,4,14,16,18,20};int[] values={0,0x40,signature[0],signature[1],signature[2],signature[3]};
   for(int i=0;i<offsets.Length;i++){Address(c,offsets[i]);c.Add(0x40);if(i==5&&dynamicSuffix==5)c.AddRange(new byte[]{0x21,0xb5});else Word(c,0xf1,values[i]);c.AddRange(new byte[]{0x3f,0x61});mismatch.Add(Branch(c,8));}
   c.AddRange(new byte[]{0x20,0xb6});Guard(c,9,continuation);c.AddRange(new byte[]{0x26,0xb8});
   int next=c.Count;Target(c,haveFree,next);Target(c,freeDone,next);Target(c,notZero,next);foreach(int p in mismatch)Target(c,p,next);
   c.AddRange(new byte[]{0xa1,38,0x28,0x51,0xe2});int again=Branch(c,8);Target(c,again,scan);
   c.AddRange(new byte[]{0x20,0xb6});int absent=Branch(c,9);c.AddRange(new byte[]{0xa0,2,0xb3,0x3f,0x60});Guard(c,6,continuation);c.AddRange(new byte[]{0x28,0xb6});Exit(c,continuation);Target(c,absent,c.Count);
   c.AddRange(new byte[]{0xa0,1,0xb7,0x3f,0x60});Guard(c,9,continuation);
   c.AddRange(new byte[]{0xa0,99,0xb3,0x3f,0x60});Guard(c,7,continuation);
   c.AddRange(new byte[]{0x20,0xb4});Guard(c,8,continuation);
   c.AddRange(new byte[]{0x28,0xb4,0x21,0xb8,0xa2,19,0xa0,0});int clear=c.Count;c.AddRange(new byte[]{0x31,0xd1,0xd1,0xe2});int more=Branch(c,8);Target(c,more,clear);
   Store(c,4,0x40);Store(c,Damage,initial6);Store(c,Speed,initial10);for(int i=0;i<4;i++){if(i==3&&dynamicSuffix==5){Address(c,Magic+i*2);c.AddRange(new byte[]{0xb5,0x30});}else Store(c,Magic+i*2,signature[i]);}
   c.AddRange(new byte[]{0xd3,0x3e,0xa3,0xb9});Exit(c,continuation);Bin.Require(c.Count<=size,"Boost state exceeds allocation ("+c.Count+").");if(!compact)while(c.Count<size)c.Add(1);return c.ToArray();
  }
  // Pickup continuation variant: R6 is the result; R12 may be scratch because
  // the next native continuation reloads the actor from MVLine. Preserve the
  // outer collision loop's R5,R7,R8,R9,R10,R13 and permit creation internally.
  // Decode instruction boundaries before remapping registers; immediates and
  // branch displacements must never be interpreted as register opcodes.
  public static byte[] BuildPickup(){var code=Build();int mode=0;for(int p=0;p<code.Length;){
   if(p+5<=code.Length&&code[p]==0xa0&&code[p+1]==1&&code[p+2]==0xb7&&code[p+3]==0x3f&&code[p+4]==0x60){mode++;code[p]=0xb0;code[p+1]=0x60;code[p+2]=code[p+3]=code[p+4]=1;p+=5;continue;}
   int op=code[p],n=op&15,length=op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;
   bool register=op>=0x10&&op<=0x2f||op>=0x30&&op<=0x3b||op>=0x40&&op<=0x4b||op>=0x50&&op<=0x6f||op>=0xa0&&op<=0xbf||op>=0xd0&&op<=0xde||op>=0xe0&&op<=0xee||op>=0xf0;
   if(register&&(n==6||n==8)){int mapped=n==8?6:12;Bin.Require(!(op>=0x30&&op<=0x4b&&mapped>11),"Pickup state remapping requires an addressable register.");code[p]=(byte)((op&0xf0)|mapped);}p+=length;
  }Bin.Require(mode==1,"Pickup state creation guard differs from the verified layout.");return code;}
 }
}
