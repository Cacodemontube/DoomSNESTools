using System;using System.Text;using System.Collections.Generic;
namespace DoomSNESed {
 // Development-only display prototype. Called at title's existing SystemText
 // JSL while forced blank, using its already-loaded BG2 font/map and normal NMI.
 // Preserves the original SystemText return A/X/Y/P before drawing the overlay.
 // Static labels are not yet an interactive menu and are never auto-installed.
 public static class TitleMenuDisplayCode {
  public const int Hook=0x1ff005,Size=256,Table=64,Text=96;
  public static readonly byte[] NativeCall={0x22,0xb5,0xff,0x5e};
  public static byte[] Build(int payload,bool initializeMenu=false,bool highContrast=false,bool initiallyOpen=true){
   Bin.Require(payload>=0x1f0010&&payload+Size<=0x200000,"Title menu display must fit bank5F.");var data=new byte[Size];int table=payload+Table;
   var code=new TitleMenuInputCode.Code(payload&65535);code.Emit(0x22,0xb5,0xff,0x5e,0x08,0x48,0xda,0x5a);if(initializeMenu){if(!initiallyOpen){code.Word(0xad,0x73a);code.Word(0x29,3);code.If(0xd0,"normalInit");code.Emit(0x64,0x86,0x64,0x88);code.Jump("afterInit");code.Mark("normalInit");}if(highContrast)code.Emit(0xad,0x9e,5,0x85,0x82,0xad,0xa6,5,0x85,0x84);code.Emit(0xa9,0,(byte)(initiallyOpen?0xc0:0x40),0x85,0x86,0x64,0x88);if(!initiallyOpen)code.Mark("afterInit");}if(!initializeMenu||initiallyOpen)code.Emit(0xe2,0x20,0xa2,(byte)table,(byte)(table>>8),0xa9,0x5f,0x22,0xb5,0xff,0x5e);code.Emit(0x7a,0xfa,0x68,0x28,0x6b);code.Finish();Bin.Require(code.Bytes.Count<=Table,"Title display initializer overlaps its text table.");Buffer.BlockCopy(code.Bytes.ToArray(),0,data,0,code.Bytes.Count);
   string[] labels={"PAUSED","> NEW GAME","  MUSIC ON","  SOUNDS ON"};int[] rows={10,12,14,16},columns={13,10,10,10};int text=Text;
   for(int i=0;i<labels.Length;i++){byte[] bytes=Encoding.ASCII.GetBytes(labels[i]);int entry=Table+i*6;Bin.Require(text+bytes.Length<=Size,"Title menu labels exceed allocation.");Bin.W16(data,entry,0x7000+rows[i]*32+columns[i]);Bin.W16(data,entry+2,payload+text);data[entry+4]=0x5f;data[entry+5]=(byte)bytes.Length;Buffer.BlockCopy(bytes,0,data,text,bytes.Length);text+=bytes.Length;}Bin.W16(data,Table+labels.Length*6,65535);return data;
  }
  public static void InstallPrototype(byte[] rom,int payload,bool initializeMenu=false,bool highContrast=false,bool initiallyOpen=true){Bin.Require(rom!=null&&!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,Hook,NativeCall),"Native title text call differs.");TitleBehavior.Read(rom);byte[] code=Build(payload,initializeMenu,highContrast,initiallyOpen);for(int i=0;i<code.Length;i++)Bin.Require(rom[payload+i]==255,"Title menu display prototype destination occupied.");Buffer.BlockCopy(code,0,rom,payload,code.Length);rom[Hook]=0x22;Bin.W16(rom,Hook+1,payload);rom[Hook+3]=0x5f;}
 }
}



