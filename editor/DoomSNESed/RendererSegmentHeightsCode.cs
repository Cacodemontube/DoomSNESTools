using System;
namespace DoomSNESed {
 // rlvsegs2.a: derive flags and eye-relative heights from live sectors.
 // Coordinate-independent producer stage; no standalone export profile.
 public static class RendererSegmentHeightsCode {
  public const int RetailHook=0x430b,RetailPC=0xc30b,Entry=8,Size=218;
  static readonly byte[] native=Convert.FromBase64String("8PrDqAA9mAH6RnE9rWstPlo9pxMCoEQqULptCeMbPUqgEipQGEra2ti7EgMMN9hIE2fY2BVI2tqzOtraJWehHrU6KmGhUCtxK03wAYIiAw0FIbULBAGhIMEhswoEAaFAwVsFsTpIE2fY2BVIGErY2EgUZ9jYSNraszoWZ9raJWe1OtraoHB7HE0iAw0ktWYHEaEACREg8SKEtmMGArazBQ46BSFNILULBgH4IAEhyCzB2tq0YwcMoQAJDCDxDIC0BQQ6iCGeILMKBgH4wAAhyLzBoSIqYf8gwzo=");
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(pc>=0&&pc+Size<=65536&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid segment height graph layout.");Bin.Require(native.Length==Size,"Invalid segment height template.");var b=(byte[])native.Clone();
   symbols.RemapWordInstruction(b,0x4316-RetailHook,EngineRamLayout.Retail,false,13,"VSegListEnd");symbols.RemapWordInstruction(b,0x431c-RetailHook,EngineRamLayout.Retail,false,7,"ViewZ");
   int loop=0x43e1-RetailHook;Bin.Require(Bin.Matches(b,loop,new byte[]{0xff,0x20,0xc3,0x3a}),"Unmapped segment height loop delay.");Bin.W16(b,loop+1,pc+0x4320-RetailHook);
   Bin.Require(Bin.Matches(b,0,new byte[]{0xf0,0xfa,0xc3,0xa8,0,0x3d,0x98,1}),"Unmapped segment height continuation.");Bin.W16(b,1,nextPC);b[4]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,0xc3fa,0)),"Unmapped segment height graph.");}
 }
}