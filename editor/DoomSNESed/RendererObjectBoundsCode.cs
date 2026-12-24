using System;
namespace DoomSNESed {
 // rlvobjs.a screen-span visibility check. Upstream perspective produces
 // physical R4/R8 bounds; high detail must retain those units for BOTH fields.
 // Not registered for export: the complete producer still needs integration.
 public static class RendererObjectBoundsCode {
  public const int RetailHook=0x4732,Size=27;
  static readonly byte[] native={0x24,0x11,0xd1,0x21,0x96,0x28,0x96,0xb8,0x61,0x07,0x06,0xa0,0x6c,0xb1,0x60,0x07,0x04,0xb7};
  public static byte[] Build(int pc,bool high,int acceptPC,int rejectPC){
   Bin.Require(pc>=0&&pc+Size<=65536&&acceptPC>=0&&acceptPC<=65535&&rejectPC>=0&&rejectPC<=65535,"Invalid object bounds layout.");
   var b=new byte[Size];Buffer.BlockCopy(native,0,b,0,11);Buffer.BlockCopy(native,13,b,14,5);b[10]=7;b[11]=0xa0;b[12]=108;b[13]=high?(byte)0x50:(byte)1;
   if(high){for(int i=2;i<=6;i++)b[i]=1;}
   b[17]=5;b[19]=0xff;Bin.W16(b,20,rejectPC);b[22]=1;b[23]=0xff;Bin.W16(b,24,acceptPC);b[26]=1;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native),"Unmapped object bounds producer.");}
 }
}
