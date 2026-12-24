using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Native 4bpp weapon-row composition into the existing 8bpp view strip.
 // The paired automap layer owner installs this primitive with its draw lists.
 public static class AutomapWeaponRowCode {
  public const int Size=112;
  // R1/R2: strip x/y; R3: palette base; R4..7: four source bitplanes.
  // Normal rows use planes <<8, flipped rows use planes in the low byte.
  // R9..11/R14 and R2/R3 are preserved; R11 is the bank-local return PC.
  // R0/R4..8/R12/R13 are scratch. X always advances eight pixels.
  public static byte[] Build(int address,bool flip){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Weapon row helper must fit native bank5F.");
   var c=new List<byte>();Action<int> put=v=>c.Add((byte)v);
   Action<int,int> word=(op,n)=>{put(op);put(n);put(n>>8);};
   Func<int,int> branch=op=>{int at=c.Count;put(op);put(0);put(1);return at;};
   Action<int,int> target=(at,dest)=>{int d=dest-at-2;Bin.Require(d>=-128&&d<=127,"Weapon row branch exceeds range.");c[at+1]=(byte)d;};
   word(0xf8,144);put(0xb2);put(0x3f);put(0x68);int outsideY=branch(0x0d);
   put(0xa8);put(72);put(0xac);put(8);word(0xfd,address+c.Count+3);
   put(0xa0);put(0);
   for(int plane=7;plane>=4;plane--){put(0x20+plane);put(flip?0x03:0x50+plane);put(0x20);put(0x04);}
   put(0x20);put(0x3e);put(0x7f);int transparent=branch(9);
   put(0xb1);put(0x3f);put(0x68);int outsideX=branch(0x0d);
   put(0xb0);put(0x53);put(0x4e);put(0x4c);int plotted=branch(5);
   int skip=c.Count;put(0xd1);target(transparent,skip);target(outsideX,skip);
   target(plotted,c.Count);put(0x3c);put(1);int done=branch(5);
   target(outsideY,c.Count);put(0x21);put(0x3e);put(0x58);
   target(done,c.Count);put(0x3d);put(0x4c);put(0x9b);put(1);
   Bin.Require(c.Count<=Size,"Weapon row helper exceeds allocation.");while(c.Count<Size)put(1);return c.ToArray();
  }
 }
}
