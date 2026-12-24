using System;
namespace DoomSNESed {
 // rlvobjs.a _BOL6700: populate one already allocated visible-object record.
 // The caller owns allocation/linking and supplies R5, R9, R10, R6, R4, R8.
 public static class RendererObjectRecordCode {
  public const int RetailHook=0x4773,BodySize=54,Size=58;
  static readonly byte[] native=Convert.FromBase64String("JRG5MSE+VLox0dG2MdHRPaByPaYTZjHR0bQx0dG4MdHRPaBzMdHRPaBxMdHRPaB0MdHRYD0x");
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC){
   Bin.Require(pc>=0&&pc+Size<=65536&&symbols!=null&&nextPC>=0&&nextPC<=65535,"Invalid visible object record layout.");
   Bin.Require(native.Length==BodySize,"Invalid object record template.");var b=new byte[Size];Buffer.BlockCopy(native,0,b,0,BodySize);
   symbols.RemapWordInstruction(b,0x4782-RetailHook,EngineRamLayout.Retail,false,0,"VObjZ");
   symbols.RemapWordInstruction(b,0x4785-RetailHook,EngineRamLayout.Retail,false,6,"ViewZ");
   symbols.RemapWordInstruction(b,0x4794-RetailHook,EngineRamLayout.Retail,false,0,"VObjHeight");
   symbols.RemapWordInstruction(b,0x479a-RetailHook,EngineRamLayout.Retail,false,0,"VObjSectorData");
   symbols.RemapWordInstruction(b,0x47a0-RetailHook,EngineRamLayout.Retail,false,0,"VObjImage");
   b[BodySize]=0xff;Bin.W16(b,BodySize+1,nextPC);b[BodySize+3]=1;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native),"Unmapped visible object record writer.");}
 }
}
