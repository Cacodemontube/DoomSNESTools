using System.Collections.Generic;
namespace DoomSNESed {
 // Dispatch in the original short-page layout, before taking any high-detail
 // snapshot. Automap jobs use the original graph and never restore stale high RAM.
 public static class RendererAutomapGateCode {
  public const int FirstGate=0xb000,SecondGate=0xb040,ThirdGate=0xb080,DrawAGate=0xb0c0,DrawBGate=0xb100,DrawCGate=0xb140;
  public const int BspReplay=0xd4f2,DrawReplay=0xd4ff;
  public static byte[] Build(int pc,int highPC,int highBank,byte[] originalSetup,int originalPC,byte[] highSetup=null){
   Bin.Require(originalSetup!=null,"Missing original automap setup.");var b=new List<byte>(EngineRamLayout.Retail.WordInstruction(false,0,"AutoMapMode"));
   // Match the original DEC/BMI automap gate; immediate loads preserve its flags.
   b.AddRange(new byte[]{0xe0,0x0b,0,1});b.AddRange(originalSetup);b.AddRange(RendererPhaseBridgeCode.BuildJump(pc+b.Count,originalPC,0));int high=b.Count;if(highSetup!=null)b.AddRange(highSetup);Bin.Require(highBank>=0x40&&highBank<=0x5f,"Invalid same-bank high renderer continuation.");b.AddRange(new byte[]{0xff,(byte)highPC,(byte)(highPC>>8),1});int displacement=high-4-2;Bin.Require(displacement<=127&&pc+b.Count<=65536,"Automap gate exceeds native branch range.");b[5]=(byte)displacement;return b.ToArray();
  }
 }
}
