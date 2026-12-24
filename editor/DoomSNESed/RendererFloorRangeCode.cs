using System;
using System.Collections.Generic;
namespace DoomSNESed {
 // rltracef.a _RLAF4800 plus the TRFloorsEnd advance. Primitive only;
 // the complete renderer must use the same column count and record stride.
 public static class RendererFloorRangeCode {
  public const int RetailHook=0x4e7d,RangeOffset=12;
  public static byte[] Build(int columns,int stride,EngineRamLayout layout){
   Bin.Require(layout!=null&&columns>=1&&columns<127&&stride==RangeOffset+(columns+1)*2,"Floor range count and stride disagree.");
   var code=new List<byte>{0xa5,(byte)(columns+1),0xa0,0xff,0x31,0xd1,0xe5,8,0xfb,0xd1};code.AddRange(layout.WordInstruction(false,5,"TRFloorsEnd"));
   if(stride<=127)code.AddRange(new byte[]{0xa0,(byte)stride});else code.AddRange(new byte[]{0xf0,(byte)stride,(byte)(stride>>8)});
   code.AddRange(new byte[]{0x55,0x90});return code.ToArray();
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,RetailHook,Build(36,86,EngineRamLayout.Retail))&&Bin.Matches(rom,RetailHook+17,new byte[]{0x25,0x3e,0x56,0x3d,0xa0,0x7b}),"Unmapped floor-range initializer or height continuation.");}
 }
}
