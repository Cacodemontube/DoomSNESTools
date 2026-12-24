using System.Collections.Generic;
namespace DoomSNESed {
 // Development scanline edge interpolation. R4/R5 unsigned ratio inputs,
 // R7 signed startX, R8 unsigned |endX-startX|, R3 direction(0 add,1 subtract).
 // R9 receives startX +/- floor(magnitude*saturatedQ15ratio/32768).
 // Handles the complete65535-unit endpoint distance without signed overflow.
 // R0/R4/R6/R9/R10/flags scratch. Other registers/selectors and RAM preserved.
 public static class AutomapSectorEdgeCode {
  public const int Ratio=128,Size=Ratio+AutomapSectorRatioCode.Size;
  static void Word(List<byte> c,int r,int v){c.AddRange(new byte[]{(byte)(0xf0+r),(byte)v,(byte)(v>>8)});}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int delta=target-p-2;Bin.Require(delta>=-128&&delta<=127,"Sector edge branch exceeds range.");c[p+1]=(byte)delta;}
  public static byte[] Build(int address){return Build(address,false);}
  public static byte[] Build(int address,bool cached){
   Bin.Require(address>=0&&address+Size<=65536,"Sector edge helper must fit one program bank.");
   var c=new List<byte>{0x2a,0xbb};int continuation=c.Count;Word(c,11,0);Word(c,15,address+Ratio);c.Add(1);
   c[continuation+1]=(byte)(address+c.Count);c[continuation+2]=(byte)((address+c.Count)>>8);
   c.AddRange(new byte[]{0xb8,0x19,0x9f,0x29,0x04,0x20,0xb8});int positive=Branch(c,10);
   // LMULT is signed. Correct its high half when magnitude has bit15 set.
   c.AddRange(new byte[]{0x29,0x56,0x29,0x56});Target(c,positive,c.Count);
   c.AddRange(new byte[]{0x20,0xb3});int add=Branch(c,9);c.AddRange(new byte[]{0xb7,0x19,0x69});int done=Branch(c,5);
   Target(c,add,c.Count);c.AddRange(new byte[]{0xb7,0x19,0x59});Target(c,done,c.Count);c.AddRange(new byte[]{0x2b,0xba,0x9b,1});
   Bin.Require(c.Count<=Ratio,"Sector edge entry exceeds ratio offset.");while(c.Count<Ratio)c.Add(1);c.AddRange(AutomapSectorRatioCode.Build(cached));return c.ToArray();
  }
 }
}
