using System.Collections.Generic;
namespace DoomSNESed {
 // Mixed normal/sky six-byte streams, single physical pixel output.
 // Framebuffer/CMODE and initial colour-map ROM bank are caller-owned.
 // Unregistered renderer primitive; complete ROM profile integration is separate.
 public static class RendererFloorStreamCode {
  public static byte[] Build(int pc,EngineRamLayout symbols,int colourBank,int continuation,int horizonWord=-1){
   Bin.Require(symbols!=null&&pc>=0&&continuation>=0&&continuation<=65535,"Invalid mixed floor stream placement.");
   var b=new List<byte>(new byte[]{0x4b,0x1c,0x9e,0x08,5,1,0xff,(byte)continuation,(byte)(continuation>>8),1,0xb0,0xc0,0x09,0,1});b.AddRange(RendererFloorNormalSpanCode.Build(pc+b.Count,pc));int sky=b.Count;Bin.Require(sky-14<=127,"Mixed floor dispatch exceeds branch range.");b[13]=(byte)(sky-14);b.AddRange(RendererFloorSkySpanCode.Build(pc+sky,symbols,colourBank,pc,horizonWord));Bin.Require(pc+b.Count<=65536,"Mixed floor stream crosses code bank.");return b.ToArray();
  }
 }
}
