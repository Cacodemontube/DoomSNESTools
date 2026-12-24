using System;using System.Collections.Generic;
namespace DoomSNESed {
 // rltracef.a _RLAF4000 through _RLAF5000 return. Caller supplies the
 // previous link in R5, X in R4 and range word in R14. No export integration.
 public static class RendererCreateFloorCode {
  public const int RetailHook=0x4e67;
  public static byte[] Build(int columns,int stride,EngineRamLayout layout){
   Bin.Require(layout!=null,"Missing floor scalar layout.");var code=new List<byte>();code.AddRange(layout.WordInstruction(false,0,"TRFloorsEnd"));code.AddRange(new byte[]{0x11,0x3e,0x54,0xb1,0x35,0x20,0x15});code.AddRange(layout.WordInstruction(false,0,"TRFloorCeilingKey"));code.AddRange(new byte[]{0x35,0xd5,0xd5,0x60,0x35,0xb5,0x11,0x3e,0x5a});
   code.AddRange(RendererFloorRangeCode.Build(columns,stride,layout));code.AddRange(new byte[]{0x25,0x3e,0x56});code.AddRange(layout.WordInstruction(false,0,"TRFloorCeilingKey"));code.AddRange(new byte[]{0x11,3,0x3e,0x71,0x50,0xd0,0xd0,0x51,0x40});code.AddRange(layout.WordInstruction(false,1,"ViewZ"));code.AddRange(new byte[]{0x61,0x35,0xb4,0x4d,0x54,0xe5,0xe5,0x35,0xb4,0x54,0x55,0x3e,0x58,0xbe,0x30,0x9b,1});return code.ToArray();
  }
  public static void VerifyRetail(byte[] rom){RendererFloorRangeCode.VerifyRetail(rom);Bin.Require(Bin.Matches(rom,RetailHook,Build(36,86,EngineRamLayout.Retail)),"Unmapped native floor creation routine.");}
 }
}
