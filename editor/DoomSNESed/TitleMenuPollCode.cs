using System;
namespace DoomSNESed {
 // Private input/audio integration with optional title-only dirty redraw.
 // No production setting or ownership registration yet.
 public static class TitleMenuPollCode {
  public const int Hook=0x1ff017,Size=2560,Input=64,Action=576,Redraw=1024;
  public static byte[] Build(int payload,bool traceActions=false,bool redraw=false,bool highContrast=false,int visibility=0){Bin.Require(payload>=0x1f0010&&payload+Size<=0x200000,"Title poll program must fit bank5F.");Bin.Require(!traceActions||!highContrast,"Palette backup and action tracing share native MenuData scratch.");var b=new byte[Size];for(int i=0;i<b.Length;i++)b[i]=0xea;var entry=new TitleMenuInputCode.Code(payload&65535);entry.Word(0xad,0x73a);entry.Word(0x29,3);entry.If(0xd0,"title");entry.Word(0xad,0x6f4);entry.Emit(0x60);entry.Mark("title");entry.Word(0x20,payload+Input);if(traceActions)entry.Emit(0x85,0x82);entry.Word(0x20,payload+Action);if(traceActions)entry.Emit(0x85,0x84);if(redraw){entry.Word(0xc9,1);entry.If(0xd0,"draw");entry.Emit(0x48);entry.Word(0xa9,0x4000);entry.Emit(0x85,0x86,0x68);entry.Mark("draw");entry.Emit(0x48);entry.Word(0x20,payload+Redraw);entry.Emit(0x68);}entry.Emit(0x60);entry.Finish();Bin.Require(entry.Bytes.Count<=Input,"Title poll entry overlaps input helper.");Buffer.BlockCopy(entry.Bytes.ToArray(),0,b,0,entry.Bytes.Count);byte[] input=TitleMenuInputCode.Build((payload+Input)&65535,visibility),action=TitleMenuActionCode.Build((payload+Action)&65535);Buffer.BlockCopy(input,0,b,Input,input.Length);Buffer.BlockCopy(action,0,b,Action,action.Length);if(redraw){byte[] drawing=TitleMenuRedrawCode.Build((payload+Redraw)&65535,highContrast,visibility);Buffer.BlockCopy(drawing,0,b,Redraw,drawing.Length);}return b;}
  public static void InstallPrototype(byte[] rom,int payload,bool traceActions=false,bool redraw=false,bool highContrast=false,int visibility=0){TitleBehavior.Read(rom);Bin.Require(Bin.Matches(rom,Hook,new byte[]{0xad,0xf4,6,0xd0,4,0xcb,0xca}),"Native title poll differs.");byte[] code=Build(payload,traceActions,redraw,highContrast,visibility);for(int i=0;i<code.Length;i++)Bin.Require(rom[payload+i]==255,"Title poll prototype destination occupied.");Buffer.BlockCopy(code,0,rom,payload,code.Length);rom[Hook]=0x20;Bin.W16(rom,Hook+1,payload);rom[TitleBehavior.Branch]=0x80;}
 }
}


