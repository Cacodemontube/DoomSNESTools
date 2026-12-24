using System;
namespace DoomSNESed {
 // rltracew3.a _RLBuildTraceWalls3 / _TRW3S1400. Width and workspace
 // must be changed together with the remaining renderer; no export setting.
 public static class RendererWallIndexCode {
  public const int RetailHook=0x4b46,RetailPC=0xcb46,Size=14;
  public static byte[] Build(int pc,int range,int columns){
   Bin.Require(pc>=0&&pc+Size+2<=0x10000,"Wall index initializer crosses its code bank.");Bin.Require(columns>=1&&columns<=127,"Invalid wall index dimensions.");Bin.Require(range>=0&&(range&1)==0&&range+columns*2<=0x10000,"Wall index crosses its RAM bank.");int loop=pc+10;
   return new byte[]{0xac,(byte)columns,0xfd,(byte)loop,(byte)(loop>>8),0xf1,(byte)range,(byte)(range>>8),0x60,2,0x31,0xd1,0x3c,0xd1};
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,RetailHook,Build(RetailPC,0x9d08,36)),"Unmapped retail wall index initializer.");}
 }
}
