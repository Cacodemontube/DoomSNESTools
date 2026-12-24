using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Native button-action primitive. The loader/UI still use their original
 // conversion until versioned profile ownership is integrated and verified.
 public static class MouseActionCode {
  public static int[] Default{get{return new[]{1,2,5,4};}}
  // None, Fire, Use, Run, Weapon, Pause, Map, StrafeL/R, Forward/Back, TurnL/R.
  static readonly int[] Masks={0,0x4000,0x80,0x8000,0x40,0x1000,0x2000,0x20,0x10,0x800,0x400,0x200,0x100};
  public static void Validate(int[] actions){Bin.Require(actions!=null&&actions.Length==4&&actions.All(v=>v>=0&&v<Masks.Length),"Choose a native action or Disabled for each mouse button/gesture.");}
  public static int Mask(int action){Bin.Require(action>=0&&action<Masks.Length,"Unknown native mouse action.");return Masks[action];}
  sealed class Code {
   internal readonly List<byte> Bytes=new List<byte>();readonly Dictionary<string,int> labels=new Dictionary<string,int>();readonly List<KeyValuePair<int,string>> branches=new List<KeyValuePair<int,string>>();
   internal void Emit(params byte[] data){Bytes.AddRange(data);}internal void Word(byte op,int value){Emit(op,(byte)value,(byte)(value>>8));}internal void Mark(string name){labels.Add(name,Bytes.Count);}internal void Branch(byte op,string name){Emit(op,0);branches.Add(new KeyValuePair<int,string>(Bytes.Count-1,name));}
   internal void Finish(){foreach(var f in branches){int delta=labels[f.Value]-f.Key-1;Bin.Require(delta>=-128&&delta<=127,"Native mouse action branch exceeds its WRAM routine.");Bytes[f.Key]=(byte)(sbyte)delta;}}
  }
  public static byte[] Build(byte[] rom,int[] actions){Validate(actions);byte[] legacy=MouseMotionCode.Build(rom);if(actions.SequenceEqual(Default))return legacy;int buttons=-1;var signature=new byte[]{0xad,(byte)MousePortReaderCode.State,0,0xe2,0x20,0xa8};for(int p=9;p+signature.Length<=legacy.Length;p++)if(Bin.Matches(legacy,p,signature)){Bin.Require(buttons<0,"Ambiguous native mouse button conversion.");buttons=p;}Bin.Require(buttons>=9,"Native mouse velocity/button boundary differs.");
   var c=new Code();c.Word(0xad,MousePortReaderCode.State+2);c.Word(0x29,255);c.Emit(0x3a);c.Branch(0xd0,"invalid");c.Emit(legacy.Skip(9).Take(buttons-9).ToArray());
   // Select by physical buttons, before translating to logical actions.
   // A right-button backward gesture has its own action; both buttons wins.
   c.Word(0xad,MousePortReaderCode.State);c.Word(0x29,0xc0);c.Word(0xc9,0x80);c.Branch(0xd0,"index");c.Emit(0x9b);c.Branch(0x10,"index");c.Word(0xe0,0xf880);c.Branch(0xb0,"index");c.Word(0xa9,8);c.Branch(0x80,"read");c.Mark("index");c.Emit(0x4a,0x4a,0x4a,0x4a,0x4a);c.Mark("read");c.Emit(0xaa,0xbf,0,0,0x7e);int tablePointer=c.Bytes.Count-3;c.Word(0x8d,MouseMotionCode.Output);c.Emit(0x60);
   c.Mark("invalid");c.Word(0x9c,MouseMotionCode.Output);c.Word(0x9c,MouseMotionCode.Output+2);c.Word(0x9c,MouseMotionCode.Output+4);c.Emit(0x60);int table=MouseMotionCode.Wram+c.Bytes.Count;c.Bytes[tablePointer]=(byte)table;c.Bytes[tablePointer+1]=(byte)(table>>8);foreach(int value in new[]{0,Mask(actions[0]),Mask(actions[1]),Mask(actions[2]),Mask(actions[3])})c.Emit((byte)value,(byte)(value>>8));c.Finish();Bin.Require(c.Bytes.Count<=256,"Native mouse action conversion exceeds its WRAM slot.");return c.Bytes.ToArray();
  }
 }
}
