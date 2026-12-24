using System;using System.Linq;using System.Collections.Generic;using System.Security.Cryptography;
namespace DoomSNESed {
 // Retarget the verified retail ReadJOY
 // routine to either socket and a separate five-byte CPU state. This preserves
 // Linden's detection, sensitivity negotiation and sign/magnitude motion bytes.
 // Entry X16/DPR0/DBR00 (or real IO mirror80), exit A16 and native RTS. Bank7E
 // is WRAM, not an IO mirror. The loader initializes State+2 to FF.
 public static class MousePortReaderCode {
  public const int Source=0x1c0816,Length=136,Wram=0x6400,State=0xca;
  const string Digest="1768F3E93A6DAA7A908512F1CDF959E6F8B38D6A2ABC6B908FCE10551F2B9D61";
  static int Instruction(byte op){switch(op){case 0xad:case 0xae:case 0x8d:case 0x8e:case 0x9c:case 0x2c:case 0x2e:case 0xa0:case 0xa2:return 3;case 0xe2:case 0xc2:case 0xa9:case 0x29:case 0xc9:case 0xd0:case 0xf0:case 0x90:case 0x80:case 0x10:return 2;case 0x8a:case 0x4a:case 0x3a:case 0x88:case 0xca:case 0x2a:case 0x60:return 1;default:throw new System.IO.InvalidDataException("Unknown native ReadJOY instruction.");}}
  static bool Absolute(byte op){return op==0xad||op==0xae||op==0x8d||op==0x8e||op==0x9c||op==0x2c||op==0x2e;}
  public static byte[] Build(byte[] rom,int port){Bin.Require(port==1||port==2,"Choose controller socket 1 or 2.");Bin.Require(rom!=null&&rom.Length>=Source+Length,"Native ReadJOY source is truncated.");byte[] data=Bin.Slice(rom,Source,Length);using(var sha=SHA256.Create())Bin.Require(string.Concat(sha.ComputeHash(data).Select(v=>v.ToString("X2")))==Digest,"Native ReadJOY differs from the verified retail source.");var starts=new HashSet<int>();var targets=new List<int>();
   // All A-immediate operands in this guarded routine are eight-bit; REP20
   // appears only before its RTS. The next physical block is reached by an
   // A8 branch, not by falling through that return. Index immediates are X16.
   for(int p=0;p<data.Length;){starts.Add(p);byte op=data[p];int size=Instruction(op);Bin.Require(p+size<=data.Length,"Truncated ReadJOY instruction.");if(op==0xd0||op==0xf0||op==0x90||op==0x80||op==0x10)targets.Add(p+2+(sbyte)data[p+1]);if(Absolute(op)){int value=Bin.U16(data,p+1),mapped=value;if(value==0x4218)mapped+=2*(port-1);else if(value==0x4016){if(op==0xad||op==0x2c)mapped+=port-1;else Bin.Require(op==0x8d||op==0x9c,"Unknown shared controller latch access.");}else if(value==0x6b1)mapped=State;else if(value==0x6b3)mapped=State+2;else if(value==0x6b4)mapped=State+3;else if(value==0x6b5)mapped=State+4;else Bin.Require(false,"Unexpected ReadJOY memory operand.");Bin.W16(data,p+1,mapped);}p+=size;}
   Bin.Require(targets.All(starts.Contains),"ReadJOY branch leaves its verified relocatable instruction block.");return data;
  }
 }
}
