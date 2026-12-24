using System.Collections.Generic;
namespace DoomSNESed {
 // Development edge-intersection primitive, not installed by EnginePatches.
 // Unsigned R4 numerator/R5 denominator -> saturated Q15 ratio in R6.
 // floor(n*32768/d), capped32767. Zero denominator returns zero.
 // R0/R4/R6/flags scratch; R5 and all other registers/selectors preserved.
 // The polygon caller handles exact edge endpoints without approximation.
 public static class AutomapSectorRatioCode {
  public const int Size=384;
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int delta=target-p-2;Bin.Require(delta>=-128&&delta<=127,"Sector ratio branch exceeds range.");c[p+1]=(byte)delta;}
  public static byte[] Build(){return Build(false);}
  // Cached form intentionally replaces the caller's instruction-cache window.
  public static byte[] Build(bool cached){
   var c=new List<byte>();if(cached)c.Add(2);c.AddRange(new byte[]{0xa6,0,0x20,0xb5});int denominator=Branch(c,8);c.AddRange(new byte[]{0x9b,1});Target(c,denominator,c.Count);
   c.AddRange(new byte[]{0xb4,0x3f,0x65});int below=Branch(c,12);c.AddRange(new byte[]{0xf6,255,127,0x9b,1});Target(c,below,c.Count);
   if(cached)c.AddRange(new byte[]{0xa0,15});int loop=c.Count;
   for(int bit=0;bit<(cached?1:15);bit++){
    c.AddRange(new byte[]{0x26,0x56,0x24,0x54});int overflow=Branch(c,13);
    c.AddRange(new byte[]{0xb4,0x3f,0x65});int less=Branch(c,12);
    Target(c,overflow,c.Count);c.AddRange(new byte[]{0x24,0x65,0xd6});Target(c,less,c.Count);
   }
   if(cached){c.Add(0xe0);int repeat=Branch(c,8);Target(c,repeat,loop);}
   c.AddRange(new byte[]{0x9b,1});Bin.Require(c.Count<=Size,"Sector ratio exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
