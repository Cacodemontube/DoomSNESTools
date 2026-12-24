using System.Collections.Generic;
namespace DoomSNESed {
 // Exact retail GSU entry hooks only. Original 65816 scheduler and STOP remain
 // intact; the caller still owns code-bank allocation and ROM export policy.
 public static class RendererPhaseHooks {
  public const int BuildB=0xc811,BuildC=0xc80a,DrawA=0xe4f4,DrawB=0xe4eb,DrawC=0xe4e2;
  public static RendererSessionBlock[] Build(byte[] rom,int drawingBank){return Build(rom,drawingBank,p=>p);}
  public static RendererSessionBlock[] Build(byte[] rom,RendererSessionProgram program){Bin.Require(program!=null,"Missing renderer program.");return Build(rom,program.DrawingBank,program.DrawingAddress);}
  public static RendererSessionBlock[] Expected(RendererSessionProgram program,int firstEntry){
   Bin.Require(program!=null&&firstEntry>=0&&firstEntry<=65535,"Missing owned renderer entry.");var blocks=Build(null,program.DrawingBank,program.DrawingAddress);for(int i=0;i<blocks.Length;i++)if(blocks[i].PC==RendererBspCode.RetailPC)blocks[i]=new RendererSessionBlock(0,RendererBspCode.RetailPC,RendererPhaseBridgeCode.BuildJump(RendererBspCode.RetailPC,firstEntry,program.DrawingBank));return blocks;
  }
  internal static RendererSessionBlock[] Original(){return Build(null,0x5f,p=>p,true);}
  static RendererSessionBlock[] Build(byte[] rom,int drawingBank,System.Func<int,int> address,bool original=false){
   Bin.Require(drawingBank>=0x40&&drawingBank<=0x5f,"Invalid renderer hook bank.");if(rom!=null){RendererBspCode.VerifyRetail(rom);RendererPhaseBridgeCode.VerifyRetail(rom);}var blocks=new List<RendererSessionBlock>();
   System.Action<int,byte[],byte[]> add=(raw,expected,code)=>{Bin.Require(code.Length==expected.Length&&(rom==null||Bin.Matches(rom,raw,expected)),"Unmapped original renderer phase entry at "+raw.ToString("x"));blocks.Add(new RendererSessionBlock(0,raw+0x8000,original?expected:code));};
   byte[] bsp=RendererBspCode.Build(RendererBspCode.RetailPC,EngineRamLayout.Retail,0xbc32,0);var head=new byte[8];System.Buffer.BlockCopy(bsp,0,head,0,8);
   add(RendererBspCode.RetailHook,head,RendererPhaseBridgeCode.BuildJump(RendererBspCode.RetailPC,address(RendererAutomapGateCode.FirstGate),drawingBank));
   // Four-byte local jumps fit the short original Build B/C entries. Verified
   // zero padding after the original STOP holds their separate bank bridges.
   add(0x4811,new byte[]{0xa3,0x24,0xa4,0x48},new byte[]{0xff,0x35,0xc8,1});
   add(0x480a,new byte[]{0xa3,0x48,0xa4,0x6c},new byte[]{0xff,0x3d,0xc8,1});
   add(0x4835,new byte[8],RendererPhaseBridgeCode.BuildJump(0xc835,address(RendererAutomapGateCode.SecondGate),drawingBank));
   add(0x483d,new byte[8],RendererPhaseBridgeCode.BuildJump(0xc83d,address(RendererAutomapGateCode.ThirdGate),drawingBank));
   add(0x64f4,new byte[]{0xf1,0x5d,0xe1,0xf2,0xd7,0xe9,0xa0,1},RendererPhaseBridgeCode.BuildJump(DrawA,address(RendererAutomapGateCode.DrawAGate),drawingBank));
   add(0x64eb,new byte[]{0xf1,0x57,0xe1,0xf2,0xce,0xe9,5,7},RendererPhaseBridgeCode.BuildJump(DrawB,address(RendererAutomapGateCode.DrawBGate),drawingBank));
   add(0x64e2,new byte[]{0xf1,0x51,0xe1,0xf2,0xc5,0xe9,5,0x10},RendererPhaseBridgeCode.BuildJump(DrawC,address(RendererAutomapGateCode.DrawCGate),drawingBank));
   var replay=new byte[13];System.Buffer.BlockCopy(bsp,0,replay,0,9);replay[9]=0xff;replay[10]=0x07;replay[11]=0xba;replay[12]=1;
   add(0x54f2,new byte[13],replay);
   add(0x54ff,new byte[6],new byte[]{0xa0,1,0xff,0xfc,0xe4,1});
   return blocks.ToArray();
  }
 }
}
