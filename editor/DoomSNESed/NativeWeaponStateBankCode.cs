using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // State-data ROM-bank routing only. Not a complete additional-weapon patch.
 // R8/R9 are task scratch and is reloaded by the following sector dispatcher.
 public static class NativeWeaponStateBankCode {
  public const int Stride=64,Size=192;
  public static readonly int[] Hooks={0x5b0,0x5cf,0x5e9};
  public static readonly byte[][] Native={new byte[]{0xa1,0,0xb1,0x3f,0xdf,0x3d,0xa1,0x28,0x1e,0x51,0x3e,0xa0,0x29},new byte[]{0xa0,0,0x3f,0xdf,0x3d,0xa0,0x2a,0x1e,0x3e,0x54},new byte[]{0x3d,0xa0,0x2a,0x1e,0x3e,0x52,0xef,0xde,0x20,0xb0}};
  static void Address(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Weapon state-bank helper must fit bank 5F.");}
  public static byte[] Bridge(int address,int entry){Address(address);Bin.Require(entry>=0&&entry<3,"Unknown weapon bank entry.");int target=address+entry*Stride;var code=Enumerable.Repeat((byte)1,Native[entry].Length).ToArray();byte[] jump={0xf8,(byte)target,(byte)(target>>8),0xa9,0x5f,0xb8,0x3d,0x99,1};Buffer.BlockCopy(jump,0,code,0,jump.Length);if(entry==0){code[9]=0x20;code[10]=0xb0;code[11]=0x98;code[12]=1;}return code;}
  public static byte[] Build(int address){Address(address);var output=Enumerable.Repeat((byte)1,Size).ToArray();for(int i=0;i<3;i++){
   // Save the state index, select bank 0 for native types 0..14 and bank 5F
   // for added types 16+, then restore the index before the native operation.
   var code=new List<byte>{0x2e,0xb0,0x3d,0xa0,0xee,0xa1,16,0x3f,0x61,0x0a,6,1,0xa1,0,5,3,1,0xa1,0x5f,0xb1,0x3f,0xdf,0x20,0xbe};
   code.AddRange(Native[i].Skip(i==0?5:i==1?4:0));int back=0x8000+Hooks[i]+Native[i].Length;code.AddRange(new byte[]{0xf8,(byte)back,(byte)(back>>8),0xfa,0xb9,0x85,0xa9,0,0xba,0x3d,0x99,1});Bin.Require(code.Count<=Stride,"Weapon state-bank code exceeds its entry.");Buffer.BlockCopy(code.ToArray(),0,output,i*Stride,code.Count);
  }return output;}
 }
}

