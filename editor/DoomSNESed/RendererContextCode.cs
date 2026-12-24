using System.Collections.Generic;
namespace DoomSNESed {
 // Caller selects cartridge RAM bank zero and flushes pixels before leaving.
 public static class RendererContextCode {
  public const int CpuInputStart=0x1ee;
  public static byte[] BuildResume(int pc,RendererWorkspaceLayout workspace,int nextPC){return BuildSwitch(pc,workspace,nextPC,true,512);}
  public static byte[] BuildLeave(int pc,RendererWorkspaceLayout workspace,int nextPC){return BuildSwitch(pc,workspace,nextPC,false,512);}
  static void VerifyPacket(){Bin.Require(EngineRamLayout.Retail.Address("RLGSUSNESXVars")==CpuInputStart&&EngineRamLayout.HighDetailPrototype.Address("RLGSUSNESXVars")==CpuInputStart&&EngineRamLayout.Retail.Bytes==0x1fa&&EngineRamLayout.HighDetailPrototype.Bytes==0x1fa,"Unmapped native CPU input packet.");}
  // Never restore over CPU-owned words: the CPU may update them during either
  // copy. The unused tail (1fa-1ff) holds the renderer's per-phase continuation,
  // assigned afresh by the input dispatcher after each resume.
  public static byte[] BuildLeavePreservingCpuInputs(int pc,RendererWorkspaceLayout workspace,int nextPC){VerifyPacket();return BuildSwitch(pc,workspace,nextPC,false,CpuInputStart);}
  public static byte[] BuildResumePreservingCpuInputs(int pc,RendererWorkspaceLayout workspace,int nextPC){VerifyPacket();return BuildSwitch(pc,workspace,nextPC,true,CpuInputStart);}
  public static byte[] BuildResumePreservingCpuInputsReturning(int pc,RendererWorkspaceLayout workspace){return Returning(BuildResumePreservingCpuInputs(pc,workspace,0));}
  public static byte[] BuildResumeReturning(int pc,RendererWorkspaceLayout workspace){return Returning(BuildResume(pc,workspace,0));}
  static byte[] Returning(byte[] body){var code=new byte[body.Length-2];System.Buffer.BlockCopy(body,0,code,0,body.Length-4);code[code.Length-2]=0x9b;code[code.Length-1]=1;return code;}
  public static byte[] BuildLookResumeReturning(int pc,RendererWorkspaceLayout workspace){VerifyPacket();return Returning(BuildSwitch(pc,workspace,0,true,CpuInputStart,true));}
  public static byte[] BuildLookLeave(int pc,RendererWorkspaceLayout workspace,int nextPC){VerifyPacket();return BuildSwitch(pc,workspace,nextPC,false,CpuInputStart,true);}
  static byte[] BuildSwitch(int pc,RendererWorkspaceLayout workspace,int nextPC,bool resume,int restoreBytes,bool track=false){
   Bin.Require(workspace!=null&&workspace.OriginalContext>=512&&workspace.RenderContext>=workspace.OriginalContext+512,"Renderer session has no independent context slots.");
   byte[] first=BuildCopy(pc,0,resume?workspace.OriginalContext:workspace.RenderContext,pc+19);
   byte[] marker=track?new byte[]{0xa0,(byte)(resume?3:2),0x3e,0xa0,0xff}:new byte[0];
   int secondPC=pc+19+(resume?marker.Length:0);byte[] second=BuildRange(secondPC,resume?workspace.RenderContext:workspace.OriginalContext,0,restoreBytes,nextPC);
   var code=new List<byte>();for(int i=0;i<first.Length-4;i++)code.Add(first[i]);if(resume)code.AddRange(marker);for(int i=0;i<second.Length-4;i++)code.Add(second[i]);if(!resume)code.AddRange(marker);for(int i=second.Length-4;i<second.Length;i++)code.Add(second[i]);return code.ToArray();
  }
  public static byte[] BuildCopy(int pc,int source,int destination,int nextPC){return BuildRange(pc,source,destination,RendererWorkspaceLayout.ContextBytes,nextPC);}
  static byte[] BuildRange(int pc,int source,int destination,int bytes,int nextPC){
   Bin.Require(pc>=0&&source>=0&&destination>=0&&(source&1)==0&&(destination&1)==0&&bytes>0&&(bytes&1)==0&&bytes<=65534&&source+bytes<=65536&&destination+bytes<=65536&&(source+bytes<=destination||destination+bytes<=source)&&nextPC>=0&&nextPC<=65535,"Invalid renderer context copy.");int words=bytes/2;
   var b=new List<byte>(new byte[]{0xf1,(byte)source,(byte)(source>>8),0xf2,(byte)destination,(byte)(destination>>8),0xfc,(byte)words,(byte)(words>>8),0xfd,0,0});int loop=b.Count;
   b.AddRange(new byte[]{0x41,0x32,0xd1,0xd1,0xd2,0x3c,0xd2,0xff,(byte)nextPC,(byte)(nextPC>>8),1});Bin.Require(pc+b.Count<=65536,"Renderer context copy crosses code bank.");b[10]=(byte)(pc+loop);b[11]=(byte)((pc+loop)>>8);return b.ToArray();
  }
 }
}
