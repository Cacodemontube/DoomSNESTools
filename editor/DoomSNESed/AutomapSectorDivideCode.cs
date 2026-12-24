using System.Collections.Generic;
namespace DoomSNESed {
 // Exact unsigned32/16 division for incremental scanline edge setup.
 // Numerator R7:R4, denominator R5 -> quotient R6, remainder R7.
 // R0/R4/R6/R7/flags/cache window scratch; other registers/banks/RAM preserved.
 // Zero divisor returns0/0. Quotient overflow saturates65535, remainder0.
 public static class AutomapSectorDivideCode {
  public const int Size=192;
  public const int CompactSize=64;
  public static byte[] BuildCompact(){var b=Build();for(int i=CompactSize;i<b.Length;i++)Bin.Require(b[i]==1,"Compact divider would discard code.");var r=new byte[CompactSize];System.Array.Copy(b,r,r.Length);return r;}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Sector division branch exceeds range.");c[p+1]=(byte)d;}
  public static int EntryBytes {get;private set;}
  public static byte[] Build(){
   var c=new List<byte>{2,0xa6,0,0x20,0xb5};int valid=Branch(c,8);c.AddRange(new byte[]{0xa7,0,0x9b,1});Target(c,valid,c.Count);
   c.AddRange(new byte[]{0xb7,0x3f,0x65});int fits=Branch(c,12);c.AddRange(new byte[]{0xf6,255,255,0xa7,0,0x9b,1});Target(c,fits,c.Count);
   c.AddRange(new byte[]{0xa0,16});int loop=c.Count;c.AddRange(new byte[]{0x26,0x56,0x24,0x54,0x27,0x04});int overflow=Branch(c,13);
   c.AddRange(new byte[]{0xb7,0x3f,0x65});int less=Branch(c,12);Target(c,overflow,c.Count);c.AddRange(new byte[]{0x27,0x65,0xd6});Target(c,less,c.Count);
   c.Add(0xe0);int again=Branch(c,8);Target(c,again,loop);c.AddRange(new byte[]{0x9b,1});EntryBytes=c.Count;Bin.Require(c.Count<=Size,"Sector division exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}

