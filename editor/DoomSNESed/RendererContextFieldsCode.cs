using System.Collections.Generic;
namespace DoomSNESed {
 // Field migration uses named source layouts; byte copies also preserve odd-byte
 // fields (LightAdjust) and the bank byte of long level pointers.
 public static class RendererContextFieldsCode {
  static readonly string[] inputs={"EMBSP","EMBSPR","EMAREAS","EMSEGS","EMVERTEXES","EMNUMVERTEXES","EMFACES","EMSECTORS","ViewAngle","ViewX","ViewY","ViewZ","RLFrame","RLCount","LightAdjust","InvulnerableCount","AutoMapMode","EMNUM","Anim2Frame","PTTRO2SPlayer","EMNUMLINES","EMNUMSECTORS"};
  static readonly int[] sizes={3,2,2,2,2,2,2,3,2,2,2,2,2,2,1,2,2,2,2,2,2,2};
  public static byte[] BuildInputs(int pc,RendererWorkspaceLayout workspace,EngineRamLayout renderer,int nextPC){
   Bin.Require(workspace!=null&&workspace.OriginalContext>=512&&renderer!=null,"Missing renderer input context.");
   return Build(pc,EngineRamLayout.Retail,workspace.OriginalContext,renderer,0,inputs,sizes,nextPC);
  }
  // R11 is the continuation supplied by the phase wrapper. The byte-copy graph
  // uses only R0/R1/R2, so all entry phases can share one input migration body.
  public static byte[] BuildInputsReturning(int pc,RendererWorkspaceLayout workspace,EngineRamLayout renderer,bool storePhaseReturn=false){
   byte[] body=BuildInputs(pc,workspace,renderer,0);var result=new List<byte>();for(int i=0;i<body.Length-4;i++)result.Add(body[i]);if(storePhaseReturn)result.AddRange(new byte[]{0x3e,0xa3,0xfe});result.AddRange(new byte[]{0x9b,1});return result.ToArray();
  }
  // Run after Leave: the render snapshot is still available while the original
  // game short page has already been restored. Visible-object metadata is also
  // returned: rlweapons3.a reads VObjListStart to build the next target list.
  public static byte[] BuildOutputs(int pc,RendererWorkspaceLayout workspace,EngineRamLayout renderer,int nextPC){
   Bin.Require(workspace!=null&&workspace.RenderContext>=512&&renderer!=null,"Missing renderer output context.");
   return Build(pc,renderer,workspace.RenderContext,EngineRamLayout.Retail,0,new[]{"RLSin","RLCos","RLCount","VObjListStart","VObjListEnd","VObjListMaxY","VObjMaxY"},new[]{2,2,2,2,2,2,2},nextPC);
  }
  static byte[] Build(int pc,EngineRamLayout source,int sourceBase,EngineRamLayout destination,int destinationBase,string[] names,int[] bytes,int nextPC){
   Bin.Require(pc>=0&&nextPC>=0&&nextPC<=65535,"Invalid field migration target.");var code=new List<byte>();
   var copies=new List<System.Tuple<int,int,int>>();for(int i=0;i<names.Length;i++)for(int j=0;j<bytes[i];){int s=sourceBase+source.Address(names[i])+j,d=destinationBase+destination.Address(names[i])+j;bool word=j+1<bytes[i]&&(s&1)==0&&(d&1)==0;Bin.Require(s>=0&&s+(word?1:0)<=65535&&d>=0&&d+(word?1:0)<=65535,"Field migration exceeds cartridge RAM.");copies.Add(System.Tuple.Create(s,d,word?2:1));j+=word?2:1;}
   copies.Sort((a,b)=>a.Item1.CompareTo(b.Item1));int previousSource=-65536,previousDestination=-65536;
   foreach(var copy in copies){int delta=copy.Item1-previousSource;if(delta>=0&&delta<3){for(int k=0;k<delta;k++)code.Add(0xd1);}else code.AddRange(new byte[]{0xf1,(byte)copy.Item1,(byte)(copy.Item1>>8)});
    delta=copy.Item2-previousDestination;if(delta>=0&&delta<3){for(int k=0;k<delta;k++)code.Add(0xd2);}else code.AddRange(new byte[]{0xf2,(byte)copy.Item2,(byte)(copy.Item2>>8)});
    if(copy.Item3==2)code.AddRange(new byte[]{0x41,0x32});else code.AddRange(new byte[]{0x3d,0x41,0x3d,0x32});previousSource=copy.Item1;previousDestination=copy.Item2;
   }
   code.AddRange(new byte[]{0xff,(byte)nextPC,(byte)(nextPC>>8),1});Bin.Require(pc+code.Count<=65536,"Field migration crosses code bank.");return code.ToArray();
  }
 }
}
