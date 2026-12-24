using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Static low/high strip setup based on rlbuild.a. Dynamic detail switching
 // requires the rest of the renderer and is deliberately not exposed here.
 public static class RendererStripSetupCode {
  public static byte[] Build(int pc,int strip,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(pc>=0&&strip>=0&&strip<3&&workspace!=null&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid renderer strip setup.");
   var b=new List<byte>();int min=strip*workspace.ColumnsPerStrip,max=min+workspace.ColumnsPerStrip;
   b.AddRange(new byte[]{0xf3,(byte)min,(byte)(min>>8),0xf4,(byte)max,(byte)(max>>8)});
   b.AddRange(symbols.WordInstruction(false,0,"AutoMapMode"));
   b.AddRange(symbols.WordInstruction(true,3,"RLMinPixX"));b.AddRange(symbols.WordInstruction(true,4,"RLMaxPixX"));
   if(workspace.HighDetail){b.AddRange(symbols.WordInstruction(true,3,"RLMinPixX2"));b.AddRange(symbols.WordInstruction(true,4,"RLMaxPixX2"));}
   // DEC sets the automap gate flags; following immediate loads retain them.
   // BMI skips STOP and enters the original long-jump sequence.
   b.AddRange(new byte[]{0xe0,0xf0,(byte)nextPC,(byte)(nextPC>>8),0xa8,(byte)nextBank,0x0b,3,1,0,1,0x3d,0x98,1});
   Bin.Require(pc+b.Count<=65536,"Renderer strip setup crosses code bank.");return b.ToArray();
  }
  public static byte[] BuildBounds(int pc,int strip,RendererWorkspaceLayout workspace,int sharedPC){Bin.Require(workspace!=null&&workspace.HighDetail&&strip>=0&&strip<3,"Invalid compact strip bounds.");var b=new List<byte>();for(int i=0;i<2;i++){int value=(strip+i)*workspace.ColumnsPerStrip,reg=3+i;if(value<=127)b.AddRange(new[]{(byte)(0xa0+reg),(byte)value});else b.AddRange(new[]{(byte)(0xf0+reg),(byte)value,(byte)(value>>8)});}b.AddRange(new[]{(byte)0xff,(byte)sharedPC,(byte)(sharedPC>>8),(byte)1});Bin.Require(pc>=0&&sharedPC>=0&&sharedPC<=65535&&pc+b.Count<=65536,"Compact strip bounds cross bank.");return b.ToArray();}
  public static byte[] BuildShared(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank){var full=Build(pc-6,0,workspace,symbols,nextPC,nextBank);var result=new byte[full.Length-6];Buffer.BlockCopy(full,6,result,0,result.Length);return result;}
 }
}
