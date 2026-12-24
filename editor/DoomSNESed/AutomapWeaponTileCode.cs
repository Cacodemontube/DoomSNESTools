using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Bank-local tile compositor. R9 remains the outer descriptor cursor.
 // R1/R2 are the top-left bitmap position, R10 the first source row and
 // ROMBR its existing raw-tile bank. R3 contains palette | 0x0800 plus
 // native X/Y flip bits in bits14/15. The caller selects row7 for Y flip.
 public static class AutomapWeaponTileCode {
  public const int Size=256;
  public static byte[] Build(int address,int normalRow,int flippedRow,int continuation){
   foreach(int p in new[]{address,normalRow,flippedRow,continuation})Bin.Require(p>=0x1f0010&&p<0x200000,"Weapon tile code must remain in native bank5F.");
   var c=new List<byte>();Action<int> put=v=>c.Add((byte)v);Action<int,int> word=(op,n)=>{put(op);put(n);put(n>>8);};
   Func<int,int> branch=op=>{int at=c.Count;put(op);put(0);put(1);return at;};Action<int,int> target=(at,dest)=>{int d=dest-at-2;Bin.Require(d>=-128&&d<=127,"Weapon tile branch exceeds range.");c[at+1]=(byte)d;};
   int row=c.Count;put(0x2a);put(0x1e);put(0x14);put(0xef);put(0xde);put(0x15);put(0xef);
   put(0x2e);put(0x3e);put(0x5f);put(0x16);put(0xef);put(0xde);put(0x17);put(0xef);
   word(0xf8,0x4000);put(0xb3);put(0x78);int flip=branch(8);
   for(int r=4;r<=7;r++){put(0x20+r);put(0x4d);}int normalReturn=c.Count;word(0xfb,0);word(0xf8,normalRow);put(0x98);put(1);
   target(flip,c.Count);int flipReturn=c.Count;word(0xfb,0);word(0xf8,flippedRow);put(0x98);put(1);
   int returned=address+c.Count;
   put(0x21);put(0x3e);put(0x68);put(0xd2);word(0xf8,256);put(0x23);put(0x68);
   word(0xf8,0x0f00);put(0xb3);put(0x78);int done=branch(9);
   word(0xf8,0x8000);put(0xb3);put(0x78);int up=branch(8);put(0xda);put(0xda);int next=branch(5);target(up,c.Count);put(0xea);put(0xea);target(next,c.Count);int repeat=branch(5);target(repeat,row);
   target(done,c.Count);word(0xf8,continuation);put(0x98);put(1);
   Bin.Require(c.Count<=Size,"Weapon tile compositor exceeds allocation.");while(c.Count<Size)put(1);var bytes=c.ToArray();Bin.W16(bytes,normalReturn+1,returned);Bin.W16(bytes,flipReturn+1,returned);return bytes;
  }
 }
}
