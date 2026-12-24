using System;
namespace DoomSNESed {
 // Called only while the SNES CPU owns cartridge SRAM. The GSU retains ROM
 // during this phase: stage the table in WRAM before gameplay, then publish
 // without a single cartridge-ROM read. This matters on physical hardware.
 // This primitive does not install a hook or claim ownership of supplied cells.
 public static class NativeLookPublicationCode {
  public const int WindowBytes=NativeLookProjectionCode.Height*2;
  static void TableWram(int table){int bank=table>>16,offset=table&65535;Bin.Require((bank==0x7e||bank==0x7f)&&offset<=65536-(NativeLookProjectionCode.Height+2*NativeLookProjectionCode.Limit)*2,"Native look slope table must fit a WRAM bank.");}
  static void Prologue(TitleMenuInputCode.Code c){c.Emit(0x08,0xc2,0x30,0x48,0xda,0x5a,0x8b,0xd8);}
  static void Epilogue(TitleMenuInputCode.Code c){c.Emit(0xab,0x7a,0xfa,0x68,0x28,0x6b);c.Finish();}
  // Startup-only staging, while the CPU owns ROM. Both banks are fixed and
  // the entire extended table fits, so MVN cannot wrap into a different bank.
  public static byte[] Stage(int pc,int tableRom,int tableWram){
   TableWram(tableWram);int bank=tableRom>>16,offset=tableRom&65535,length=(NativeLookProjectionCode.Height+2*NativeLookProjectionCode.Limit)*2;
   Bin.Require(pc>=0&&pc<=65536-96&&bank>=0x40&&bank<=0x5f&&offset<=65536-length,"Invalid native look startup table copy.");
   Bin.Require((tableWram>>16)!=0x7e||(tableWram&65535)+length<=pc||(tableWram&65535)>=pc+96,"Native look staging overwrites its code.");
   Bin.Require((tableWram>>16)!=0x7e||(tableWram&65535)+length<=0x100||(tableWram&65535)>=0x200,"Native look staging overwrites the native stack.");
   var c=new TitleMenuInputCode.Code(pc);Prologue(c);c.Word(0xa2,offset);c.Word(0xa0,tableWram);c.Word(0xa9,length-1);c.Emit(0x54,(byte)(tableWram>>16),(byte)bank);Epilogue(c);return c.Bytes.ToArray();
  }
  public static byte[] Build(int pc,int horizonCpu,int slopeIndexCpu,int horizonGsu,int slopeGsu,int tableWram){
   Bin.Require(pc>=0&&pc<=65536-96,"Native look publication code crosses its bank.");
   foreach(int p in new[]{horizonCpu,slopeIndexCpu})Bin.Require(p>=0&&p<0x1fff&&(p+1<0x100||p>=0x200)&&(p+1<pc||p>=pc+96),"Native look publication state leaves WRAM mirrors or overlaps stack/code.");
   Bin.Require(Math.Abs(horizonCpu-slopeIndexCpu)>=2&&horizonGsu>=0&&horizonGsu<=510&&(horizonGsu&1)==0&&slopeGsu>=512&&slopeGsu<=65536-WindowBytes&&(slopeGsu&1)==0,"Invalid native look publication layout.");
   TableWram(tableWram);int bank=tableWram>>16,offset=tableWram&65535,length=(NativeLookProjectionCode.Height+2*NativeLookProjectionCode.Limit)*2;
   if(bank==0x7e){Bin.Require(offset+length<=pc||offset>=pc+96,"Native look slope table overlaps its publication code.");foreach(int p in new[]{horizonCpu,slopeIndexCpu})Bin.Require(p+2<=offset||p>=offset+length,"Native look slope table overlaps its input state.");Bin.Require(offset+length<=0x100||offset>=0x200,"Native look slope table overlaps the native stack.");}
   var c=new TitleMenuInputCode.Code(pc);Prologue(c);
   c.Word(0xad,horizonCpu);c.Emit(0x8f,(byte)horizonGsu,(byte)(horizonGsu>>8),0x70);
   c.Word(0xad,slopeIndexCpu);c.Emit(0x18);c.Word(0x69,offset);c.Emit(0xaa);c.Word(0xa0,slopeGsu);c.Word(0xa9,WindowBytes-1);c.Emit(0x54,0x70,(byte)bank);
   Epilogue(c);Bin.Require(c.Bytes.Count<=96,"Native look publication exceeds its slot.");return c.Bytes.ToArray();
  }
 }
}
