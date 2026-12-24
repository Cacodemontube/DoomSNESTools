using System;
namespace DoomSNESed {
 // rltracew2.a _RLBuildTraceWalls2 / _TRW2S1400. Renderer primitive only;
 // no standalone setting: width must agree with the complete renderer layout.
 public static class RendererClipRangeCode {
  public const int RetailHook=0x4964,RetailPC=0xc964,RetailRange=0x9d50,Size=16;
  public static byte[] Build(int pc,int range,int columns,int height){
   Bin.Require(pc>=0&&pc+Size+2<=0x10000,"Clip initializer crosses its code bank.");
   Bin.Require(columns>=1&&columns<=127&&height>=1&&height<=256,"Invalid clip dimensions.");
   Bin.Require(range>=0&&(range&1)==0&&range+columns*2<=0x10000,"Clip range crosses its RAM bank.");
   int loop=pc+12,bottom=(height-1)<<8;
   return new byte[]{0xfd,(byte)loop,(byte)(loop>>8),0xac,(byte)columns,0xf1,(byte)range,(byte)(range>>8),0xf0,(byte)bottom,(byte)(bottom>>8),2,0x31,0xd1,0x3c,0xd1};
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,RetailHook,Build(RetailPC,RetailRange,36,144))&&Bin.Matches(rom,RetailHook+Size,PwadProjection.ClipSuffix(rom)),"Unmapped retail wall clip initializer.");}
 }
}
