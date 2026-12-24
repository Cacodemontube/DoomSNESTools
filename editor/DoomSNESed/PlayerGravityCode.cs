using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // Native player-only falling calculation; final native clamp/store stays intact.
 public static class PlayerGravityCode {
  public const int Hook=0x12bd,Shim=0x92c7,Size=128;
  static void Step(List<byte> code,int amount){code.AddRange(new byte[]{0xa6,(byte)amount,0xb3,0x3d,0x9f,0x9e,0x4d,0x24,0xc0,0x16,0xc4});}
  static int Branch(List<byte> code,int op){int p=code.Count;code.Add((byte)op);code.Add(0);code.Add(1);return p;}
  static void Target(List<byte> code,int p,int target){int offset=target-p-2;Bin.Require(offset>=-128&&offset<=127,"Gravity branch exceeds native range.");code[p+1]=(byte)offset;}
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0000&&address+Size<=0x200000,"Gravity helper must fit CPU/GSU bank5f.");return new byte[]{0x24,0xb8,0xf0,(byte)address,(byte)(address>>8),0xa8,0x5f,0x3d,0x98,0x28,0xb4};}
  public static int Read(byte[] bytes,int address){Bin.Require(address>=0x1f0000&&address+Size<=0x200000,"Gravity payload outside native bank.");int amount=Bin.S16(bytes,address+126);Bin.Require(Bin.Matches(bytes,address,Build(amount)),"Gravity helper differs from verified code.");return amount;}
  public static byte[] Build(int amount){Bin.Require(amount>=-127&&amount<=127,"Native gravity step must be -127..127.");var code=new List<byte>{0xb4,0x3d,0xa0,0xc6,0xbc,0x3f,0x60};int player=Branch(code,9);Step(code,16);int normalReturn=Branch(code,5);Target(code,player,code.Count);Step(code,Math.Abs(amount));
   if(amount<0){code.AddRange(new byte[]{0xa0,0x24,0x5c,0x14,0x40,0xa0,0x38,0x24,0x60,0x24,0x61,0xb6,0x3f,0x64});int keep=Branch(code,7);code.AddRange(new byte[]{0x26,0xb4});Target(code,keep,code.Count);code.AddRange(new byte[]{0x26,0x4f,0xd6});}
   Target(code,normalReturn,code.Count);code.AddRange(new byte[]{0xa0,0x0e,0x5c,0x40,0x24,0xb8,0xf0,(byte)(Shim&255),(byte)(Shim>>8),0xa8,0,0x3d,0x98,0x28});Bin.Require(code.Count<=126,"Native gravity helper exceeds payload.");while(code.Count<Size)code.Add(1);byte[] data=code.ToArray();Bin.W16(data,126,amount&65535);return data;
  }
 }
}
