using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Jump/gravity continuation adapter. Input R0=type*5 and R3=RAM[8]
 // (the native elapsed/ratio word). Output R14=current object definition,
 // ROMB=its actual bank. R0/R1/flags scratch; R2..R13 and all RAM preserved.
 // Read the verified CPU table operand, so no additional absolute pointer
 // inside this helper has to be rebased when an actor allocation moves.
 public static class LiveObjectPointerCode {
  public const int Size=64;
  public static byte[] Body(){return new byte[]{
   0x23,0xb0,                       // R3 = type*5 (temporarily).
   0xa0,0x5f,0xb0,0x3f,0xdf,       // CPU operand is in ROM bank5F.
   0xfe,0x8c,0x3a,                 // R14 = CPU ObjData operand.
   0x11,0xef,0xde,0x21,0x3d,0xef, // R1 = low16 object-table address.
   0xde,0x10,0xef,0xb0,0x3f,0xdf, // ROMB = its stored far bank.
   0x1e,0xb3,0x51,                 // R14 = address+type*5; fresh ROM buffer.
   0xa1,8,0x13,0x41                // Restore native ratio in R3.
  };}
  public static byte[] Build(){var code=new List<byte>(Body());code.AddRange(new byte[]{0x9b,1});while(code.Count<Size)code.Add(1);return code.ToArray();}
 }
}
