using System.Collections.Generic;
namespace DoomSNESed {
 // Consecutive non-sky six-byte spans terminated by a zero count.
 // Input R11=stream, ROMBR=colour maps, framebuffer/CMODE already configured.
 // Sky dispatch is separate; this primitive is not a registered ROM profile.
 public static class RendererFloorNormalStreamCode {
  public static byte[] Build(int pc,int continuation){
   Bin.Require(pc>=0&&continuation>=0&&continuation<=65535,"Invalid normal floor stream placement.");var code=new List<byte>(new byte[]{0x4b,0x1c,0x9e,0x09,0,0x01});code.AddRange(RendererFloorNormalSpanCode.Build(pc+6,pc));int end=code.Count;code.AddRange(new byte[]{0xff,(byte)continuation,(byte)(continuation>>8),1});Bin.Require(pc+code.Count<=65536&&end-5<=127,"Normal floor stream exceeds bounded placement.");code[4]=(byte)(end-5);return code.ToArray();
  }
 }
}
