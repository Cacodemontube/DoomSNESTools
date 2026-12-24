using System;using System.Collections.Generic;
namespace DoomSNESed {
 // One shared 8x8, 8bpp glyph primitive. R14/font bank selects existing font
 // pixels; callers can also use expanded story glyphs. Transparent pixels
 // leave the gameplay strip intact. Coordinates are local to its 72x144 view.
 // R1 advances8, R2 unchanged, R14 advances64; R9/R11 preserved. Other regs
 // are scratch. Return stays in code bank5F, at R11.
 public static class LineTextGlyphCode {
  public const int Size=112;
  public static byte[] Build(int address,bool mirrored=false){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Text glyph renderer must fit native bank5F.");
   var c=new List<byte>();Action<int> p=n=>c.Add((byte)n);Action<int,int> w=(r,n)=>{p(0xf0+r);p(n);p(n>>8);};
   Func<int,int> branch=op=>{p(op);int at=c.Count;p(0);p(1);return at;};Action<int,int> fix=(at,to)=>{int d=to-at-1;Bin.Require(d>=-128&&d<=127,"Glyph renderer branch exceeds range.");c[at]=(byte)d;};
   p(0x21);p(0x15);p(0x22);p(0x13);p(0xa7);p(8);p(0xa8);p(72);w(10,144);p(0xa0);p(0);p(0x3d);p(0x4e);
   int row=c.Count;p(0xa6);p(8);int pixel=c.Count;
   p(0xef);p(0xde);p(0x20);p(0xb0);int transparent=branch(9);
   p(0xb2);p(0x3f);p(0x6a);int outsideY=branch(0x0d);
   p(0xb1);p(0x3f);p(0x68);int outsideX=branch(0x0d);
   p(0xb0);p(0x4e);
   // Reflect the clipped pixel, then restore the cursor after PLOT increments it.
   if(mirrored){p(0xa0);p(71);p(0x11);p(0x61);}
   p(0x4c);if(mirrored){p(0xa0);p(73);p(0x11);p(0x61);}int plotted=branch(5);
   int skip=c.Count;p(0xd1);fix(transparent,skip);fix(outsideY,skip);fix(outsideX,skip);fix(plotted,c.Count);
   p(0xe6);int morePixels=branch(8);fix(morePixels,pixel);
   p(0xd2);p(0x25);p(0x11);p(0xe7);int moreRows=branch(8);fix(moreRows,row);
   p(0x25);p(0x11);p(0x21);p(0x3e);p(0x58);p(0x23);p(0x12);p(0x3d);p(0x4c);p(0x9b);p(1);
   Bin.Require(c.Count<=Size,"Text glyph renderer exceeds reservation.");while(c.Count<Size)p(1);return c.ToArray();
  }
 }
}
