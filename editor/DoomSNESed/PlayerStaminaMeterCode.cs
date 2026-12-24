using System;
namespace DoomSNESed {
 // Formats the current separately-owned state into the existing HUD buffer.
 // Lookup only: drawing never allocates state or advances either timer.
 // Called from HUD bank5F with R11 return; all draw registers are scratch.
 public static class PlayerStaminaMeterCode {
  public const int Size=384;
  static void Char(AutomapSectorPolygonCode.Code c,int value){c.Emit(0xa0,(byte)value,0x3d,0x31,0xd1);}
  static void Digit(AutomapSectorPolygonCode.Code c,int register){c.Emit(0xa0,48,(byte)(0xb0+register),0x10,0x50,0x3d,0x31,0xd1);}
  public static byte[] Build(int p,int storage,int capacity,bool enabled){Bin.Require(p>=0x1e0010&&p+Size<=0x1f0000&&storage>=0x1e0010&&storage+PlayerConditionStorageCode.Size<=0x1f0000&&capacity>=1&&capacity<=18000,"Invalid stamina meter layout.");var c=new AutomapSectorPolygonCode.Code(p&65535,p&65535);c.Emit(0x2a,0xbb);c.Word(1,GameplayHudLayout.Buffer);c.Emit(0xa0,0,0x3d,0x31);if(enabled){c.Emit(0x3d,0xa0,0x16,0x20,0xb0);c.If(8,"done");c.Emit(0xa7,0);c.WordLabel(11,"lookedUp");c.Word(13,storage);c.Emit(0x9d,1);c.Mark("lookedUp");c.Emit(0x20,0xb8);c.If(9,"done");c.Emit(0xa0,6,0xb8,0x11,0x50,0x14,0x41);c.Word(3,capacity);c.Emit(0xb4,0x3f,0x63);c.If(12,"bounded");c.Emit(0x24,0xb3);c.Mark("bounded");c.Emit(0xa7,0,0xa5,0,0xa6,100);c.Mark("percent");c.Emit(0x27,0x54,0xb7,0x3f,0x63);c.If(12,"noCarry");c.Emit(0x27,0x63,0xd5);c.Mark("noCarry");c.Emit(0xe6);c.If(8,"percent");c.Word(1,GameplayHudLayout.Buffer);foreach(char ch in "STAMINA ")Char(c,ch);c.Emit(0xa3,100,0xb5,0x3f,0x63);c.If(12,"under100");Char(c,'1');Char(c,'0');Char(c,'0');c.Jump("suffix");c.Mark("under100");c.Emit(0x22,0xb5,0xa9,0,0xa3,10);c.Mark("tens");c.Emit(0xb2,0x3f,0x63);c.If(12,"digits");c.Emit(0x22,0x63,0xd9);c.Jump("tens");c.Mark("digits");c.Emit(0x29,0xb9);c.If(9,"units");Digit(c,9);c.Mark("units");Digit(c,2);c.Mark("suffix");Char(c,'%');Char(c,0);}c.Mark("done");c.Emit(0xa8,0x5f,0xba,0x3d,0x98,1);Bin.Require(c.Bytes.Count<=Size,"Stamina text formatter exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();}
 }
}
