using System;using System.Linq;using System.Text;
namespace DoomSNESed {
 // Source sys.a display flow, using the retail Legal font/setup and surviving
 // SystemText renderer. A separate native screen with no additional RAM.
 public static class NativeSystemInfoCode {
  public const int Size=1024,TableOffset=512;
  public static byte[] Bridge(int address){return new byte[]{0x22,(byte)address,(byte)(address>>8),0x5f};}
  static void Long(TitleMenuInputCode.Code c,int op,int address){c.Emit((byte)op,(byte)address,(byte)(address>>8),(byte)(address>>16));}
  static void Palette(TitleMenuInputCode.Code c,int shadow,int light){c.Emit(0xc2,0x20);c.Word(0xa9,shadow);c.Word(0x8d,0x059e);c.Word(0xa9,light);c.Word(0x8d,0x05a6);c.Emit(0xe2,0x20,0xa9,0x80);c.Word(0x8d,0x06b0);}
  static void Clear(TitleMenuInputCode.Code c,string label){c.Emit(0xe2,0x20,0xa9,0x80);c.Word(0x8d,0x2115);c.Emit(0xc2,0x30);c.Word(0xa2,0x2000);c.Word(0x8e,0x2116);c.Word(0xa2,1024);c.Mark(label);c.Word(0x9c,0x2118);c.Emit(0xca);c.ShortIf(0xd0,label);}
  static void Text(TitleMenuInputCode.Code c,int pointer){c.Emit(0xe2,0x20,0xc2,0x10);c.Word(0xa2,pointer);c.Emit(0xa9,0x5f);Long(c,0x22,0x5effb5);}
  public static byte[] Build(int address,bool enabled,bool copyright,int ticks){
   Bin.Require(address>=0x1f0000&&address+Size<=0x200000&&ticks>=1&&ticks<=600,"System information helper must fit bank5f; duration1..600 frames.");
   var c=new TitleMenuInputCode.Code(address&65535);c.Emit(0x08,0xc2,0x30,0x48,0xda,0x5a,0x8b,0xe2,0x20,0xa9,0,0x48,0xab);
   if(enabled){
    Clear(c,"clearInfo");Palette(c,0x1ce7,0x7fff);Text(c,address+TableOffset);Long(c,0x22,0x52ff82);c.Emit(0xc2,0x30);
    c.Mark("released");c.Word(0xad,0x4218);c.ShortIf(0xd0,"released");c.Word(0xa2,ticks-1);
    c.Mark("waiting");c.Word(0xad,0x4218);c.ShortIf(0xd0,"pressed");c.Emit(0xcb,0xca);c.ShortIf(0x10,"waiting");
    c.Mark("pressed");c.Word(0xad,0x4218);c.ShortIf(0xd0,"pressed");Long(c,0x22,0x52ffd4);
    Clear(c,"clearLegal");Palette(c,7,31);Text(c,0x1ff603);
   }
   if(copyright)Long(c,0x22,0x52ff82);
   c.Emit(0xc2,0x30,0xab,0x7a,0xfa,0x68,0x28,0x6b);c.Finish();Bin.Require(c.Bytes.Count<=TableOffset,"System information code exceeds its fixed layout.");
   var result=Enumerable.Repeat((byte)0xea,Size).ToArray();Buffer.BlockCopy(c.Bytes.ToArray(),0,result,0,c.Bytes.Count);
   string[] lines={"System Information","REALITY ENGINE","SNES RF5A22 (65816)","SUPER FX GRAPHICS PROCESSOR","WRAM 128 KiB / GSU RAM 64 KiB","DoomSNESTools native ROM","Press a button to continue"};
   int[] rows={3,7,10,12,15,19,24};int table=TableOffset,text=TableOffset+lines.Length*6+2;
   for(int i=0;i<lines.Length;i++){var bytes=Encoding.ASCII.GetBytes(lines[i]);Bin.Require(bytes.Length<=32,"System information text exceeds32 columns.");Bin.W16(result,table,0x2000+rows[i]*32+(32-bytes.Length)/2);Bin.W16(result,table+2,address+text);result[table+4]=0x5f;result[table+5]=(byte)bytes.Length;Buffer.BlockCopy(bytes,0,result,text,bytes.Length);text+=bytes.Length;table+=6;}
   Bin.W16(result,table,65535);Bin.Require(text<=Size,"System information text exceeds its allocation.");return result;
  }
 }
}
