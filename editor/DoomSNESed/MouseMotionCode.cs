using System;using System.Linq;using System.Collections.Generic;using System.Security.Cryptography;
namespace DoomSNESed {
 // Native mouse conversion into independent CPU outputs.
 // X stays separate from controller X, whose meaning changes during strafing.
 public static class MouseMotionCode {
  public const int Source=0x1c089e,Length=118,Wram=0x6500,Output=0xd0;
  const string Digest="97553F8D3B14D89B68D02848CCB8859487A33BFC007F6BDBCB4E64E9696FC396";
  public static byte[] Build(byte[] rom){Bin.Require(rom!=null&&rom.Length>=Source+Length,"Native mouse conversion source is truncated.");byte[] data=Bin.Slice(rom,Source,Length);using(var sha=SHA256.Create())Bin.Require(string.Concat(sha.ComputeHash(data).Select(v=>v.ToString("X2")))==Digest,"Native mouse conversion differs from the verified retail source.");var starts=new HashSet<int>();var targets=new List<int>();bool m8=false;
   for(int p=0;p<data.Length;){starts.Add(p);byte op=data[p];int size=1;if(op==0xe2||op==0xc2){size=2;if((data[p+1]&0x20)!=0)m8=op==0xe2;}else if(op==0xad||op==0x8d||op==0x9c||op==0xe0)size=3;else if(op==0x29||op==0x49||op==0xc9||op==0xa9)size=m8?2:3;else if(op==0xd0||op==0xf0||op==0xb0||op==0x80||op==0x10){size=2;targets.Add(p+2+(sbyte)data[p+1]);}else Bin.Require(new byte[]{0x3a,0x0a,0xeb,0x4a,0x1a,0xaa,0xa8,0x98,0x9b,0x60}.Contains(op),"Unknown native mouse conversion instruction.");Bin.Require(p+size<=data.Length,"Truncated mouse conversion instruction.");if(op==0xad||op==0x8d||op==0x9c){int old=Bin.U16(data,p+1),value=old;if(old==0x6b1)value=MousePortReaderCode.State;else if(old==0x6b4)value=MousePortReaderCode.State+3;else if(old==0x6b5)value=MousePortReaderCode.State+4;else if(old==0x6f4)value=Output;else if(old==0x6f6)value=Output+2;else if(old==0x6f8)value=Output+4;else Bin.Require(false,"Unexpected native mouse conversion operand.");Bin.W16(data,p+1,value);}p+=size;}
   Bin.Require(targets.All(starts.Contains),"Mouse conversion branch leaves its verified block.");return new byte[]{0xad,(byte)(MousePortReaderCode.State+2),0,0x29,0xff,0}.Concat(data).ToArray();
  }
 }
 public static class DualDeviceCpuCode {
  public const int ConvertWram=0x6600,PollWram=0x6700;
  public static byte[] ConvertBridge(){return new byte[]{0x5c,0x00,0x66,0x7e,0xea,0xea};}
  public static byte[] PollBridge(){return new byte[]{0x22,0x00,0x67,0x7e,0xea,0xea};}
  // Entry A8/X16 at the common ReadJOY tail. Map physical pad first, then merge
  // logical mouse actions for gameplay/menus; preserve Y, flags and hidden B.
  public static byte[] Poll(bool mapped){var c=new TitleMenuInputCode.Code(PollWram);if(mapped)c.Emit(0x22,0x00,0x62,0x7e);else c.Emit(ControllerPollCode.Native);c.Emit(0x08,0xc2,0x30,0x48,0xda,0x5a);c.Word(0x20,MousePortReaderCode.Wram);c.Word(0x20,MouseMotionCode.Wram);
   // Native pause/menu code reads the primary raw pad, not ConvertJOY output.
   // Merge logical mouse actions after physical-pad mapping. Saved X/A must
   // describe the same virtual pad; saved Y/status and hidden B stay intact.
   c.Word(0xad,MouseMotionCode.Output);c.If(0xf0,"restore");c.Word(0xad,0x6b3);c.Word(0x29,255);c.If(0xf0,"primary");c.Word(0xa9,0);c.Jump("merge");c.Mark("primary");c.Word(0xad,0x6b1);c.Mark("merge");c.Word(0x0d,MouseMotionCode.Output);c.Word(0x8d,0x6b1);c.Emit(0x83,3,0xe2,0x20);c.Word(0x9c,0x6b3);c.Emit(0xc2,0x20,0xa3,5);c.Word(0x29,0xff00);c.Emit(0x83,5);c.Mark("restore");c.Emit(0x7a,0xfa,0x68,0x28,0x6b);c.Finish();return c.Bytes.ToArray();}
  // Entry A16/X16/DPR0/DBR00, binary arithmetic, native ConvertJOY RTS ABI.
  // Controller X remains wholly native. Independent mouse yaw at Output+2
  // is transferred separately by the shared mirror and owned GSU turn helper.
  public static byte[] Convert(byte[] rom,bool filterDirections=false){Bin.Require(Bin.Matches(rom,0x1c0914,new byte[]{0xad,0xb3,6,0x29,0xff,0}),"Unknown native ConvertJOY prefix.");var c=new TitleMenuInputCode.Code(ConvertWram);c.Word(0x20,0);if(filterDirections){c.Word(0xad,MouseMotionCode.Output);c.Word(0x29,0xf0ff);c.Word(0x0d,0x6f4);}else{c.Word(0xad,0x6f4);c.Word(0x0d,MouseMotionCode.Output);}c.Word(0x8d,0x6f4);c.Word(0xad,0x6f8);c.Emit(0x18);c.Word(0x6d,MouseMotionCode.Output+4);c.If(0x50,"safe");c.If(0x30,"positive");c.Word(0xa9,0x8000);c.Jump("safe");c.Mark("positive");c.Word(0xa9,0x7fff);c.Mark("safe");c.Word(0x8d,0x6f8);c.Emit(0x60);int original=ConvertWram+c.Bytes.Count;c.Emit(0xad,0xb3,6,0x29,0xff,0,0x5c,0x1a,0x29,0x7e);c.Bytes[1]=(byte)original;c.Bytes[2]=(byte)(original>>8);c.Finish();Bin.Require(c.Bytes.Count<=256,"Dual-device CPU conversion exceeds its WRAM slot.");return c.Bytes.ToArray();}
 }
}
