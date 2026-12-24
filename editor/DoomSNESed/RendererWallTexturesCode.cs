using System;
namespace DoomSNESed {
 // rltracew5.a, including its leading task continuation. Entry is +8.
 // Unregistered codegen primitive; allocation/profile ownership is separate.
 public static class RendererWallTexturesCode {
  public const int RetailHook=0x4d61,Size=165,Entry=8;
  static readonly byte[] native=Convert.FromBase64String("8IbPqAA9mAH7QnE9rGsCpD6mKLsbVLtsCeZL0An2u1YZQNDQGkC5agnrK6A4WxJA0NATQNDQFUCgFlsXPUC5agnNKT5aPUlb0Bg9QNAdQN3doF0/39k9SVDxdNQeUe/ePe9iAwMDAwMDEVCgSj/f8NH2HlHv3hY977M9n54kwE0kUKBbP9+1ZFd4P4MeXbkRPmXv3j0x0e/ePTHh4Sk+U+89BZox");
  public static byte[] Build(int pc,EngineRamLayout symbols,bool high,int anglePC,int angleBank,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&pc+Size<=65536&&anglePC>=0&&anglePC+(high?432:216)<=65536&&angleBank>=0x40&&angleBank<=0x7f&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid wall texture graph/table placement.");
   byte[] code=(byte[])native.Clone();symbols.RemapWordInstruction(code,11,EngineRamLayout.Retail,false,12,"VSegListEnd");
   Bin.Require(Bin.Matches(code,0,new byte[]{0xf0,0x86,0xcf,0xa8,0,0x3d,0x98,1}),"Unmapped wall texture continuation.");Bin.W16(code,1,nextPC);code[4]=(byte)nextBank;
   int bank=0x4db2-RetailHook,table=0x4dba-RetailHook;Bin.Require(Bin.Matches(code,bank,new byte[]{0xa0,0x5d})&&Bin.Matches(code,table,new byte[]{0xf1,0x74,0xd4}),"Unmapped screen-angle table consumer.");code[bank+1]=(byte)angleBank;Bin.W16(code,table+1,anglePC);return code;
  }
  public static void VerifyRetail(byte[] rom){RendererScreenAngles.VerifyRetail(rom);Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(0xcd61,EngineRamLayout.Retail,false,RendererScreenAngles.RetailPC,RendererScreenAngles.RetailBank,0xcf86,0)),"Unmapped complete wall texture graph.");}
  // Opt-in compact high-detail lookup. R1 is the reflection mask; R4 is free
  // here and is replaced by the following native LMULT before it is consumed.
  internal static byte[] BuildMirrored(int pc,EngineRamLayout symbols,int anglePC,int angleBank,int nextPC,int nextBank,bool reuseEven=false){
   Bin.Require(anglePC>=0&&anglePC+(reuseEven?108:218)<=65536,"Mirrored screen angle table crosses code bank.");
   const int start=88,end=98;var original=Build(pc,symbols,true,0,angleBank,nextPC,nextBank);Bin.W16(original,90,anglePC);
   Bin.Require(Bin.Matches(original,start,new byte[]{0x50,0xf1,(byte)anglePC,(byte)(anglePC>>8),0x1e,0x51,0xef,0xde,0x3d,0xef}),"Unknown wall angle lookup.");
   var c=new AutomapSectorPolygonCode.Code(pc+start,0);
   c.Emit(0xa1,0,0xa4,109,0x3f,0x64);c.If(7,"index");
   c.Emit(0xa1,255);c.Word(4,216);c.Emit(0x24,0x60,0x20,0xb4);
   c.Mark("index");if(reuseEven){c.Emit(0x03);c.If(12,"even");c.Word(14,anglePC);c.Emit(0xa4,(byte)angleBank);c.Jump("fetch");c.Mark("even");c.Word(14,RendererScreenAngles.RetailPC);c.Emit(0xa4,(byte)RendererScreenAngles.RetailBank);c.Mark("fetch");c.Emit(0x50,0xb4,0x3f,0xdf);}else{c.Emit(0x50);c.Word(14,anglePC);}c.Emit(0x2e,0x50,0xef,0xde,0x3d,0xef,0x3d,0xc1);
   System.Func<int,int> unused;var lookup=c.FinishCompacted(out unused);int delta=lookup.Length-(end-start);
   var result=new byte[original.Length+delta+(reuseEven?2:0)];Buffer.BlockCopy(original,0,result,0,start);Buffer.BlockCopy(lookup,0,result,start,lookup.Length);Buffer.BlockCopy(original,end,result,end+delta,original.Length-end);if(reuseEven){Bin.Require(Bin.Matches(original,161,new byte[]{0x3d,5,0x9a,0x31}),"Unknown native wall loop tail.");int tail=161+delta;result[tail]=0x3d;result[tail+1]=0x31;result[tail+2]=0xff;Bin.W16(result,tail+3,pc+62);result[tail+5]=1;}
   System.Func<int,int> moved=old=>old>=end?old+delta:old;
   for(int p=0;p<original.Length;){int op=original[p],length=op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;
    if(p>=start&&p<end){p+=length;continue;}
    if(reuseEven&&p==162){p+=length;continue;}if(op>=5&&op<=15){int target=p+2+(sbyte)original[p+1];Bin.Require(target>=0&&target<original.Length&&(target<start||target>=end),"Wall texture branch enters replaced lookup.");int relative=moved(target)-moved(p)-2;Bin.Require(relative>=-128&&relative<=127,"Mirrored wall texture branch exceeds range.");result[moved(p)+1]=(byte)relative;}
    else if(op==0xff){int target=Bin.U16(original,p+1)-pc;Bin.Require(target>=0&&target<original.Length,"Unknown wall texture jump.");Bin.W16(result,moved(p)+1,pc+moved(target));}p+=length;
   }
   Bin.Require(pc+result.Length<=65536,"Mirrored wall textures cross code bank.");return result;
  }
 }
}



