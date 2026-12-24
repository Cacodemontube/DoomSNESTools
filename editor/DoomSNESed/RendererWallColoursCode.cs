using System;
namespace DoomSNESed {
 // Source rltracew4.a: isolated colour-map pass, not an exportable renderer.
 public static class RendererWallColoursCode {
  public const int RetailHook=0x4cc6,Size=148;
  static readonly byte[] native=Convert.FromBase64String("+0JxPaxrPa0gAqQ+oQ6mKLsbVLtsCXVL0An2u1YZQNDQGkC5P2oJ6isgYRhA2Bc9SKBnPUAnYAoEt6cAtxVXtcAJBAH1/wC1ZxY+aAoEuaYAuWoJtSk+Ve0LCN2g/ik+ZAUhEz1J4woQ2UmfBLVgP2UHAiC1P2cGAiC3AwMDod5RKT5lPTkpPl0Fx7nwac2oAD2YAQ==");
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&pc+Size<=65536&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid wall colour code placement/layout.");
   var code=(byte[])native.Clone();symbols.RemapWordInstruction(code,3,EngineRamLayout.Retail,false,12,"VSegListEnd");symbols.RemapWordInstruction(code,6,EngineRamLayout.Retail,false,13,"InvulnerableCount");
   int light=0x4cf7-RetailHook;Bin.Require(code[light]==0xa0&&code[light+1]==EngineRamLayout.Retail.Address("LightAdjust"),"Unmapped light adjustment access.");int address=symbols.Address("LightAdjust");Bin.Require(address>=0&&address<=127,"Light adjustment no longer fits native IBT.");code[light+1]=(byte)address;
   int exit=0x4d52-RetailHook;Bin.Require(Bin.Matches(code,exit,new byte[]{0xf0,0x69,0xcd,0xa8,0,0x3d,0x98,1}),"Unmapped wall colour continuation.");Bin.W16(code,exit+1,nextPC);code[exit+4]=(byte)nextBank;return code;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(0xccc6,EngineRamLayout.Retail,0xcd69,0)),"Unmapped wall colour graph.");}
 }
}
