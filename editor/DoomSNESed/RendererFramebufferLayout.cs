using System;
namespace DoomSNESed {
 // rle.i / rlram7.a / rlirq.a: physical strip tile layout and native IRQ transfer.
 // Padding is live engine memory, never framebuffer scratch.
 public static class RendererFramebufferLayout {
  public const int Start=0x400,Columns=9,ColumnBytes=18*64,ColumnStride=20*64,PaddingBytes=2*64,ActiveBytes=Columns*ColumnBytes,SpanBytes=(Columns-1)*ColumnStride+ColumnBytes;
  static readonly byte[] transfer=Convert.FromBase64String("jRYhqQBDW6IABIYCogAJhhKiAA6GIqIAE4YyogAYhnKiAB2ggASEBYQVhCWENYR1qRdw4iCNOjDrhXSpj40LQoYCogAihhKiACeGIqIALIYyhAWEFYQlhDWpD40LQqkfjTowqX+FdMIgqQAAW0wmJw==");
  public static int DestinationWords(int strip,int parity){Bin.Require(strip>=0&&strip<3&&parity>=0&&parity<2,"Invalid strip transfer destination.");return strip==2?0x2880:parity==0?strip*0x1440:0x3cc0+strip*0x1440;}
  public static void VerifyRetailTransfer(byte[] rom){Bin.Require(Bin.Matches(rom,0x1c02d1,transfer),"Unmapped native framebuffer transfer routine.");}
 }
}