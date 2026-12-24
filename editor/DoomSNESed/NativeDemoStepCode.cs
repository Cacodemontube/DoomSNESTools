using System;
namespace DoomSNESed {
 // Native 65C816 step routine. Playback reads only the selected WRAM stream.
 // JSR ABI: A/X16,DPR0, any DBR. Returns controller bits in A; preserves X/Y/P/DBR.
 // State words: byte index, ticks remaining, current buttons, status(1 active,
 // 2 EOF,3 cancelled,4 corrupt). Every access uses CPU WRAM, never cartridge ROM.
 public static class NativeDemoStepCode {
  public const int ProposedCode=0x7000,ProposedState=0x7f00,ProposedData=0x8000,StateBytes=8;
  static void Long(TitleMenuInputCode.Code c,int op,int address){c.Emit((byte)op,(byte)address,(byte)(address>>8),(byte)(address>>16));}
  public static byte[] Build(int bytes,bool suppressMenuButtons=true){return Build(ProposedCode,ProposedState,ProposedData,bytes,suppressMenuButtons);}
  public static byte[] Build(int code,int state,int data,int bytes,bool suppressMenuButtons,bool playlist=false){
   Bin.Require(code>=0x2000&&code+512<=65536&&state>=0x2000&&state+StateBytes<=65536&&data>=0x2000&&bytes>=4&&bytes<=NativeDemoRecording.MaximumBytes&&bytes%4==0&&data+bytes<=65536,"Native demo WRAM range is invalid.");
   Bin.Require((state+StateBytes<=code||state>=code+512)&&(data+bytes<=code||data>=code+512)&&(state+StateBytes<=data||state>=data+bytes),"Native demo code,state and recording overlap.");
   int pointer=0x7e0000+state,stream=0x7e0000+data;var c=new TitleMenuInputCode.Code(code);
   c.Emit(0x08,0xc2,0x30,0xda,0xd8);Long(c,0xaf,pointer+6);c.Word(0xc9,1);c.If(0xd0,"inactive");Long(c,0xaf,pointer+2);c.If(0xd0,"held");
   Long(c,0xaf,pointer);c.Word(0x89,3);c.If(0xd0,"corrupt");c.Word(0xc9,bytes);c.If(0xb0,"ended");
   if(playlist){Long(c,0xcf,pointer+NativeDemoPlaylistCode.LimitOffset);c.If(0xb0,"ended");}
   c.Emit(0xaa);
   Long(c,0xbf,stream);c.If(0xf0,"corrupt");Long(c,0x8f,pointer+2);Long(c,0xbf,stream+2);c.Word(0x89,15);c.If(0xd0,"corrupt");c.Word(0x29,suppressMenuButtons?0xcff0:0xfff0);Long(c,0x8f,pointer+4);
   c.Emit(0x8a,0x18);c.Word(0x69,4);Long(c,0x8f,pointer);
   c.Mark("held");Long(c,0xaf,pointer+2);c.Emit(0x3a);Long(c,0x8f,pointer+2);Long(c,0xaf,pointer+4);c.Word(0x29,suppressMenuButtons?0xcff0:0xfff0);c.Jump("return");
   c.Mark("ended");c.Word(0xa9,2);c.Jump("stop");c.Mark("corrupt");c.Word(0xa9,4);c.Mark("stop");Long(c,0x8f,pointer+6);c.Word(0xa9,0);Long(c,0x8f,pointer+2);Long(c,0x8f,pointer+4);c.Jump("return");
   c.Mark("inactive");c.Word(0xa9,0);c.Mark("return");c.Emit(0xfa,0x28,0x60);c.Finish();Bin.Require(c.Bytes.Count<=512,"Native demo step exceeds its proposed code slot.");return c.Bytes.ToArray();
  }
 }
}

