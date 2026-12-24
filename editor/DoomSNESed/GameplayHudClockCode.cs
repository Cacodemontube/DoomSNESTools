using System;using System.Linq;
namespace DoomSNESed {
 // Private C0..C9 is beyond retail RAM0End and XBAND's two following words.
 // IRQ updates WRAM only; the existing safe transfer phase mirrors it to SRAM.
 public static class GameplayHudClockCode {
  public static byte[] Bootstrap(int payload){Bin.Require((payload>>16)==31,"Gameplay HUD CPU bootstrap must remain in bank5F.");var c=new TitleMenuInputCode.Code((payload+GameplayHudLayout.Bootstrap)&65535);c.Emit(GameplayHudLayout.LoaderNative.Take(GameplayHudLayout.LoaderNative.Length-1).ToArray());c.Emit(0x08,0x48,0xda,0x5a,0x8b);c.Word(0xa2,payload+GameplayHudLayout.Tick);c.Word(0xa0,GameplayHudLayout.WramTick);c.Word(0xa9,255);c.Emit(0x54,0x7e,0x5f,0xab,0x7a,0xfa,0x68,0x28,0x60);c.Finish();Bin.Require(c.Bytes.Count<=64,"Gameplay HUD bootstrap exceeds reservation.");return c.Bytes.ToArray();}
  static void Initialize(TitleMenuInputCode.Code c){for(int i=0;i<8;i+=2)c.Emit(0x64,(byte)(GameplayHudLayout.CpuClock+i));c.Word(0xa9,0x4844);c.Emit(0x85,0xc8);}
  public static byte[] Tick(int address){var c=new TitleMenuInputCode.Code(address&65535);c.Emit(0x08,0xc2,0x20,0x48,0xa5,0xc8);c.Word(0xc9,0x4844);c.If(0xf0,"valid");Initialize(c);c.Mark("valid");for(int i=0;i<3;i++){int p=GameplayHudLayout.CpuClock+i*2;c.Emit(0xe6,(byte)p,0xa5,(byte)p);c.Word(0xc9,60);c.If(0x90,"done");c.Emit(0x64,(byte)p);}c.Emit(0xe6,0xc6);c.Mark("done");c.Emit(0x68,0x28);c.Emit(GameplayHudLayout.TickNative);c.Emit(0x6b);c.Finish();Bin.Require(c.Bytes.Count<=128,"HUD IRQ clock exceeds reservation.");return c.Bytes.ToArray();}
  public static byte[] Reset(int address){var c=new TitleMenuInputCode.Code(address&65535);c.Emit(0x08,0xc2,0x20,0x48);Initialize(c);c.Emit(0x68,0x28);c.Emit(GameplayHudLayout.ResetNative);c.Emit(0x6b);c.Finish();Bin.Require(c.Bytes.Count<=64,"HUD clock reset exceeds reservation.");return c.Bytes.ToArray();}
  public static byte[] Mirror(int address){var c=new TitleMenuInputCode.Code(address&65535);c.Emit(0x08,0xc2,0x20,0x48);for(int i=0;i<8;i+=2)c.Emit(0xa5,(byte)(GameplayHudLayout.CpuClock+i),0x8f,(byte)(GameplayHudLayout.Clock+i),(byte)(GameplayHudLayout.Clock>>8),0x70);c.Emit(0x68,0x28);c.Emit(GameplayHudLayout.MirrorNative);c.Emit(0x6b);c.Finish();Bin.Require(c.Bytes.Count<=64,"HUD clock transfer exceeds reservation.");return c.Bytes.ToArray();}
 }
}
