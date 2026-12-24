using System;
namespace DoomSNESed {
 // CPU input/exit/menu helpers use WRAM only. Title/return wrappers run with
 // the Super FX halted. No helper writes GSU-owned cartridge RAM.
 public static class NativeDemoControlCode {
  public const int Magic=0xd39a,Input=0x7200,Exit=0x7400,Menu=0x7480,OriginalConvert=0x7500;
  const int State=0x7e0000+NativeDemoWorkspace.State;
  static void Long(TitleMenuInputCode.Code c,int op,int address){c.Emit((byte)op,(byte)address,(byte)(address>>8),(byte)(address>>16));}
  static void Save(TitleMenuInputCode.Code c){c.Emit(0x08,0xc2,0x30,0x48,0xda,0x5a);}
  static void Restore(TitleMenuInputCode.Code c){c.Emit(0x7a,0xfa,0x68,0x28);}
  static void Store(TitleMenuInputCode.Code c,int offset,int value){c.Word(0xa9,value);Long(c,0x8f,State+offset);}
  static void Valid(TitleMenuInputCode.Code c,string otherwise){Long(c,0xaf,State+8);c.Word(0xc9,Magic);c.If(0xd0,otherwise);}
  static byte[] Finish(TitleMenuInputCode.Code c,int limit){c.Finish();Bin.Require(c.Bytes.Count<=limit,"Native demo control helper exceeds its allocation.");return c.Bytes.ToArray();}
  // JSR ABI: A16, arbitrary X width/DBR/DPR. Returns native ExitLevel or1;
  // preserves flags except the N/Z consumed by the existing BNE immediately after.
  public static byte[] BuildExit(){
   var c=new TitleMenuInputCode.Code(Exit);c.Emit(0x08);Valid(c,"native");Long(c,0xaf,State+6);c.Word(0xc9,1);c.If(0xd0,"status");
   // The original transfer already mirrors PlayerHealth into CPU WRAM0700.
   // Read that safe mirror rather than cartridge RAM while the GSU is running.
   Long(c,0xaf,0x7e0700);c.If(0xf0,"dead");c.If(0x10,"native");c.Mark("dead");Store(c,6,3);c.Jump("stop");
   c.Mark("status");c.Word(0xc9,2);c.If(0x90,"native");c.Mark("stop");c.Word(0xa9,1);c.Jump("done");
   c.Mark("native");Long(c,0xaf,0x7e0716);c.Mark("done");c.Emit(0x28);c.Word(0x09,0);c.Emit(0x60);return Finish(c,128);
  }
  // JSL ABI. Normal mode tail-calls the original menu without changing input
  // registers/flags. Demo menu/death requests cancel rather than waiting for input.
  public static byte[] BuildMenu(){
   var c=new TitleMenuInputCode.Code(Menu);Save(c);Valid(c,"native");Long(c,0xaf,State+6);c.If(0xf0,"native");Store(c,6,3);Store(c,2,0);Store(c,4,0);Restore(c);c.Emit(0x6b);
   c.Mark("native");Restore(c);Long(c,0x5c,0x5fa40f);return Finish(c,128);
  }
  // Replaces LDA PlayerJoy/BNE in native title polling. Own JSL return word is
  // eight bytes above S after saving P,A,X,Y; modifying it retains the caller's
  // stack and native WAI/DEX/BPL countdown. X==0 means the final timeout poll.
  public static byte[] BuildTitle(int address){
   var c=new TitleMenuInputCode.Code(address);Save(c);Long(c,0xaf,State+8);c.Word(0xc9,Magic);c.If(0xf0,"ready");
   foreach(int offset in new[]{0,2,4,6})Store(c,offset,0);Store(c,8,Magic);
   c.Mark("ready");Long(c,0xaf,0x7e06f4);c.If(0xf0,"idle");Store(c,6,0);c.Word(0xa9,0xf01f);c.Emit(0x83,8);c.Jump("done");
   c.Mark("idle");c.Word(0xe0,0);c.If(0xd0,"done");foreach(int offset in new[]{0,2,4})Store(c,offset,0);Store(c,6,1);
   c.Mark("done");Restore(c);c.Emit(0x6b);return Finish(c,256);
  }
  // Wraps the RAGE JSL native-main call (in bank5F). Redirect only after the
  // ordinary engine shutdown has returned. RTL consumes our own saved return;
  // jumping directly to the attract entry would leak stack bytes each cycle.
  public static byte[] BuildReturn(int address){
   var c=new TitleMenuInputCode.Code(address);Long(c,0x22,0x7e203c);Save(c);Valid(c,"done");Long(c,0xaf,State+6);c.If(0xf0,"done");
   foreach(int offset in new[]{0,2,4,6,8})Store(c,offset,0);c.Word(0xa9,0xfaae);c.Emit(0x83,8);
   c.Mark("done");Restore(c);c.Emit(0x6b);return Finish(c,256);
  }
  // JSR ABI matches the two native ConvertJOY call sites (A/X16,DPR0,DBR0).
  // Normal mode tail-calls the current entry, including owned mouse/look hooks.
  // Demo input deliberately calls the original pad converter, so recorded Run
  // combinations are not reinterpreted as run-button mouse-look actions.
  public static byte[] BuildInput(bool mouse){
   var c=new TitleMenuInputCode.Code(Input);Save(c);Valid(c,"native");Long(c,0xaf,State+6);c.If(0xf0,"native");c.Word(0xc9,1);c.If(0xd0,"convert");
   // A valid physical SNES pad has four zero identification bits. Disconnected
   // or mouse-shaped automatic-read packets must not masquerade as held keys.
   Long(c,0xaf,0x004218);c.Word(0x89,15);c.If(0xd0,"mouse");c.Word(0x29,0xfff0);c.If(0xd0,"cancel");
   c.Mark("mouse");if(mouse){foreach(int offset in new[]{0,2,4}){Long(c,0xaf,0x7e0000+MouseMotionCode.Output+offset);c.If(0xd0,"cancel");}}
   c.Jump("convert");c.Mark("cancel");Store(c,6,3);Store(c,2,0);Store(c,4,0);
   c.Mark("convert");c.Emit(0xd8);Long(c,0xaf,0x7e06b1);c.Emit(0x48);Long(c,0xaf,0x7e06b3);c.Emit(0x48);c.Word(0xa9,0);Long(c,0x8f,0x7e06b3);
   if(mouse)foreach(int offset in new[]{0,2,4})Long(c,0x8f,0x7e0000+MouseMotionCode.Output+offset);
   c.Word(0x20,NativeDemoWorkspace.Code);Long(c,0x8f,0x7e06b1);c.Word(0x20,OriginalConvert);
   Long(c,0xaf,State+6);c.Word(0xc9,1);c.If(0xf0,"restore");c.Word(0xa9,0);foreach(int offset in new[]{0,2,4})Long(c,0x8f,0x7e06f4+offset);
   c.Mark("restore");c.Emit(0x68);Long(c,0x8f,0x7e06b3);c.Emit(0x68);Long(c,0x8f,0x7e06b1);Restore(c);c.Emit(0x60);
   c.Mark("native");Restore(c);c.Word(0x4c,0x2914);return Finish(c,512);
  }
  public static byte[] BuildOriginalConvert(byte[] rom){
   byte[] prefix={0xad,0xb3,6,0x29,0xff,0};Bin.Require(Bin.Matches(rom,0x1c0914,prefix),"Unrecognized original controller conversion prefix.");
   var c=new TitleMenuInputCode.Code(OriginalConvert);c.Emit(prefix);Long(c,0x5c,0x7e291a);return Finish(c,32);
  }
 }
}
