using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Development raster primitive, not installed by EnginePatches yet.
 // R0=color, R1=left inclusive, R2=y, R3=right exclusive, R11=return.
 // Coordinates are signed local automap-strip pixels. Clips to72x144.
 // R0/R1/R4/flags are scratch; all other registers and selectors preserved.
 // Caller establishes the native8bpp plot mode, bitmap base and POR policy.
 public static class AutomapSectorSpanCode {
  public const int Size=96;
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int delta=target-p-2;Bin.Require(delta>=-128&&delta<=127,"Sector span branch exceeds range.");c[p+1]=(byte)delta;}
  public static byte[] Build(){return Build(false);}
  // Cached form intentionally replaces the caller's instruction-cache window.
  public static byte[] Build(bool cached){
   var c=new List<byte>();if(cached)c.Add(2);c.AddRange(new byte[]{0xb0,0x4e,0x20,0xb2});var done=new List<int>();done.Add(Branch(c,11));
   c.AddRange(new byte[]{0xf4,144,0,0xb2,0x3f,0x64});done.Add(Branch(c,6));
   c.AddRange(new byte[]{0x20,0xb1});int left=Branch(c,10);c.AddRange(new byte[]{0xa1,0});Target(c,left,c.Count);
   c.AddRange(new byte[]{0xa4,72,0xb3,0x3f,0x64});int right=Branch(c,7);
   // Preserve R3: use R4 as the clamped right endpoint instead.
   int clamped=Branch(c,5);Target(c,right,c.Count);c.AddRange(new byte[]{0x24,0xb3});Target(c,clamped,c.Count);
   c.AddRange(new byte[]{0xb1,0x3f,0x64});done.Add(Branch(c,6));
   c.AddRange(new byte[]{0x24,0x61,0xe4});int loop=c.Count;c.Add(0xe4);
   // The final pixel executes in the branch delay slot, including when the
   // branch falls through. This needs only three instructions per pixel.
   int more=Branch(c,10);c[more+2]=0x4c;Target(c,more,loop);
   c.AddRange(new byte[]{0x3d,0x4c});int finish=c.Count;c.AddRange(new byte[]{0x9b,1});foreach(int p in done)Target(c,p,finish);
   Bin.Require(c.Count<=Size,"Sector span exceeds allocation.");while(c.Count<Size)c.Add(1);return c.ToArray();
  }
 }
}
