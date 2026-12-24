using System.Collections.Generic;
namespace DoomSNESed {
 // Traverse native per-column linked heads using the single-pixel decoder.
 // Framebuffer/CMODE and initial ROM bank are caller-owned. Unregistered profile.
 public static class RendererWallStripCode {
  public static byte[] Build(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int colourBank,int continuation){
   Bin.Require(pc>=0&&workspace!=null&&symbols!=null&&colourBank>=0&&colourBank<=127&&continuation>=0&&continuation<=65535,"Invalid wall strip layout.");var b=new List<byte>(new byte[]{0xf0,(byte)workspace.WallPlots,(byte)(workspace.WallPlots>>8)});b.AddRange(symbols.WordInstruction(true,0,"DWPlotPtr"));b.AddRange(new byte[]{0xa1,0,0xa3,(byte)workspace.ColumnsPerStrip,0xa4,(byte)colourBank});int loop=b.Count;b.AddRange(symbols.WordInstruction(false,11,"DWPlotPtr"));int call=b.Count;b.AddRange(new byte[]{0xff,0,0,1});int resume=b.Count;b.AddRange(symbols.WordInstruction(false,0,"DWPlotPtr"));b.AddRange(new byte[]{0xd0,0xd0});b.AddRange(symbols.WordInstruction(true,0,"DWPlotPtr"));b.AddRange(new byte[]{0xd1,0xe3});int doneBranch=b.Count;b.AddRange(new byte[]{9,0,1,0xff,(byte)(pc+loop),(byte)((pc+loop)>>8),1});int done=b.Count;b.AddRange(new byte[]{0xff,(byte)continuation,(byte)(continuation>>8),1});int column=b.Count;b.AddRange(RendererWallColumnCode.Build(pc+column,pc+resume));Bin.Require(pc+b.Count<=65536,"Wall strip crosses code bank.");b[doneBranch+1]=(byte)(done-doneBranch-2);int entry=pc+column+RendererWallColumnCode.Entry;b[call+1]=(byte)entry;b[call+2]=(byte)(entry>>8);return b.ToArray();
  }
 }
}
