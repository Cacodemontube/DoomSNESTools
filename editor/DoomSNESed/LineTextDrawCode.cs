using System;using System.Collections.Generic;
namespace DoomSNESed {
 // R9 points at a bank-local command list: bank, signed x, y, glyph pointer.
 // Zero bank ends the list. Glyphs may cross a strip boundary and are clipped
 // by the shared primitive. Returns to a verified bank0 continuation.
 public static class LineTextDrawCode {
  public const int Size=160;
  public static byte[] Build(int address,int glyphEntry,int listBank,int continuation){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size&&glyphEntry>=0x1f0010&&glyphEntry<0x200000&&listBank>=0x40&&listBank<=0x5f&&continuation>=0x8000&&continuation<=0xffff,"Invalid native text draw context.");
   var c=new List<byte>();Action<int> p=n=>c.Add((byte)n);Action<int,int> w=(r,n)=>{p(0xf0+r);p(n);p(n>>8);};
   p(0xa0);p(listBank);p(0x3f);p(0xdf);p(0x29);p(0x1e);p(0xef);p(0x20);p(0xb0);p(9);int done=c.Count;p(0);p(1);
   p(0x20);p(0x14);p(0xde);p(0x11);p(0x3f);p(0xef);p(0xde);p(0x12);p(0xef);
   p(0xde);p(0xef);p(0xde);p(0x1a);p(0x3d);p(0xef);p(0xde);p(0x2e);p(0x19);
   p(0xb4);p(0x3f);p(0xdf);p(0x2a);p(0x1e);
   w(11,address+c.Count+7);w(15,glyphEntry);p(1);
   w(15,address);p(1);
   c[done]=(byte)(c.Count-done-1);
   p(0x3d);p(0x4c);w(0,continuation);p(0xad);p(0);p(0xb0);p(0x3d);p(0x9d);p(1);
   Bin.Require(c.Count<=Size,"Text list renderer exceeds reservation.");while(c.Count<Size)p(1);return c.ToArray();
  }
 }
}
