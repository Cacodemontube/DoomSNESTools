using System;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class PickupMagnetMoveProgram {public byte[] Code;public int NativeResume;public int[] NativeResumes;}
 // Development-only composed update in bank5e. R12 is a verified promoted
 // pickup; R11 is its bank5e caller. Reserves that item's unused MData30 during
 // the synchronous call, then clears it. State28 temporarily holds a new sector
 // while relinking; it is also cleared. No state-machine processing is active.
 public static class PickupMagnetMoveCode {
  public const int Size=320;
  public static void ValidateLayout(byte[] b){PickupMagnetFloorCode.ValidateLayout(b);PickupMagnetContactCode.ValidateLayout(b);
   Bin.Require(Bin.Matches(b,0x1281,new byte[]{0x3e,0xab,0xc1,0x94,0xff,0xcb,0x9f,1,0x3d,0xab,0xc1}),"Unmapped native movement return-address scratch.");
   Bin.Require(Bin.Matches(b,0xcc9,new byte[]{0x2b,0x1d,0x93,0xff,0xe3,0x8c,0x1e,0x3e,0x53,0x16,0xef,0x9d,1})&&
    Bin.Matches(b,0xd7f,new byte[]{0xa0,0x16,0x5c,0x3d,0x40,0x3f,0x8e,0xf1,0x8c,0x30,0x21,0x50,0x2c,0x12,0x12,0x42,2,0x41})&&
    Bin.Matches(b,0xd3d,new byte[]{0xa0,0x16,0x5c,0x3d,0x40,0x3f,0x8e,0xf1,0x8c,0x30,0x51,0x40,0xbc,0x90,0x2c,0x11,0x31,0x20}),"Unmapped native attraction sector utilities.");
  }
  static void Emit(List<byte> c,params byte[] b){c.AddRange(b);}
  static void Word(List<byte> c,int r,int v){Emit(c,(byte)(0xf0+r),(byte)v,(byte)(v>>8));}
  static void Address(List<byte> c,int offset){Emit(c,0xa1,(byte)offset,0xbc,0x11,0x51);}
  static int Call(List<byte> c,int target){int at=c.Count;Word(c,11,0);Word(c,13,target);Emit(c,0x9d,1);return at+1;}
  static void ReturnTo(List<byte> c,int at,int value){c[at]=(byte)value;c[at+1]=(byte)(value>>8);}
  static void NativeCall(List<byte> c,int target,int bridge,bool shared,int p){int continuation=-1;if(shared){continuation=c.Count+1;Word(c,0,0);Emit(c,0x3e,0xa0,0xc1);}Word(c,11,bridge);Word(c,0,target);Emit(c,0xad,0,0x3d,0x9d,1);if(shared)ReturnTo(c,continuation,p+c.Count);}
  public static byte[] NativeBridge(int resume){return new byte[]{0xf0,(byte)resume,(byte)(resume>>8),0xa8,0x5e,0x3d,0x98,1};}
  // Shared mode runs between native actor callbacks and the player handoff. It
  // reuses MOReturnAddress182; each native owner writes it before reading it.
  public static byte[] SharedNativeBridge(){return new byte[]{0x3d,0xa0,0xc1,0xad,0x5e,0x3d,0x9d,1,1};}
  public static PickupMagnetMoveProgram Build(int p,int motion,int collision,int floor,int nativeBridge,bool shared=false,bool passPlayer=false,int contact=-1){
   foreach(int address in new[]{p,motion,collision,floor})Bin.Require(address>=0&&address<=65535,"Attraction helper address outside bank5e.");Bin.Require(p+Size<=65536&&nativeBridge>=0x8000&&nativeBridge<=(shared?0xfff7:0xffe0),"Invalid attraction continuation bridge.");var c=new List<byte>();var resumes=new List<int>();
   Address(c,30);Emit(c,0xbb,0x31); // retain caller before native routines use R11
   Emit(c,0x3d,0xa0,0xc6,0xa1,8,0x11,0x51,0x19,0x41,0xd1,0xd1,0xd1,0xd1,0x1a,0x41);
   Address(c,8);Emit(c,0x17,0x41);Address(c,12);Emit(c,0x18,0x41);
   int afterMotion=Call(c,motion);ReturnTo(c,afterMotion,p+c.Count);
   Address(c,16);Emit(c,0xb5,0x31,0xd1,0xd1,0xb6,0x31);
   // Player-only collision exemption. Preserve all flag bits and
   // restore synchronously before sector/floor work or the player handoff.
   if(passPlayer){Word(c,1,0x5a92);Emit(c,0x12,0x41);Address(c,28);Emit(c,0xb2,0x31);Word(c,1,0xfff7);Emit(c,0xb2,0x71);Word(c,1,0x5a92);Emit(c,0x31);}
   int collisionReturn=-1;if(shared){collisionReturn=c.Count+1;Word(c,0,0);Emit(c,0x3e,0xa0,0xc1);}Word(c,11,nativeBridge);Word(c,13,collision);Emit(c,0x9d,1);int resume=p+c.Count;resumes.Add(resume);if(shared)ReturnTo(c,collisionReturn,resume);
   if(passPlayer){Address(c,28);Emit(c,0x12,0x41);Word(c,1,0x5a92);Emit(c,0xb2,0x31);}
   // Native collision can classify the sector using a previous Y coordinate.
   // Recheck actual stored XY and repair the chain before reading the floor.
   Address(c,8);Emit(c,0x17,0x41);Address(c,12);Emit(c,0x18,0x41);NativeCall(c,0x8cc9,nativeBridge+(shared?0:8),shared,p);resumes.Add(p+c.Count);
   Address(c,22);Emit(c,0x3d,0x41,0x3f,0x66);int same=c.Count;Emit(c,9,0,1);
   Address(c,28);Emit(c,0xb6,0x31);NativeCall(c,0x8d7f,nativeBridge+(shared?0:16),shared,p);resumes.Add(p+c.Count);
   Address(c,28);Emit(c,0x12,0x41);Address(c,22);Emit(c,0xb2,0x3d,0x31);NativeCall(c,0x8d3d,nativeBridge+(shared?0:24),shared,p);resumes.Add(p+c.Count);
   Bin.Require(c.Count-same-2<=127,"Attraction relink branch exceeds range.");c[same+1]=(byte)(c.Count-same-2);
   Address(c,28);Emit(c,0xa0,0,0x31);
   int afterFloor=Call(c,floor);ReturnTo(c,afterFloor,p+c.Count);
   Address(c,30);Emit(c,0x1b,0x41,0xa0,0,0x31);if(contact>=0){Word(c,13,contact);Emit(c,0x9d,1);}else Emit(c,0x9b,1);
   Bin.Require(c.Count<=Size,"Composed attraction movement exceeds allocation.");while(c.Count<Size)c.Add(1);return new PickupMagnetMoveProgram{Code=c.ToArray(),NativeResume=resume,NativeResumes=resumes.ToArray()};
  }
 }
}
