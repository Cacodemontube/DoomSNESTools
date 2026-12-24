using System;
namespace DoomSNESed {
 // rlsegs.a: mark each rotated vertex stale before building a frame.
 // Unregistered prototype; caller owns the vertex region and validates its count.
 public static class RendererVertexInitCode {
  public const int RetailHook=0x3c32,RetailPC=0xbc32,RetailVertexBase=0x3bb6,Entry=0,Size=28;
  static readonly byte[] native={0xf1,0xb3,0x3b,0xa2,4,0x3d,0xac,0x47,0xfd,0x41,0xbc,0xa0,0x80,2,0x21,0x52,0x3d,0x31,0x3c,0x21,0xf0,0x54,0xbc,0xa8,0,0x3d,0x98,1};
  public static byte[] Build(int pc,EngineRamLayout symbols,int vertexBase,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&pc+Size<=65536&&vertexBase>=4&&vertexBase<=65530&&(vertexBase&1)==0&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid vertex initialization layout.");var b=(byte[])native.Clone();Bin.W16(b,1,vertexBase-3);symbols.RemapWordInstruction(b,5,EngineRamLayout.Retail,false,12,"EMNUMVERTEXES");Bin.W16(b,9,pc+15);Bin.W16(b,21,nextPC);b[24]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,RetailVertexBase,0xbc54,0)),"Unmapped vertex initialization graph.");}
 }
}