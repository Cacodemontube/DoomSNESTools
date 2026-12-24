using System;
using System.Collections.Generic;
namespace DoomSNESed {
 // Private low-detail composition. CPU publication and allocation ownership
 // must be installed as one coordinated feature before this graph is exported.
 public sealed class NativeLookLowProgram {
  public readonly RendererSessionBlock[] Blocks;
  public readonly int Bank,PC,Length;
  public NativeLookLowProgram(int bank,int pc,int horizonWord=0x1fa,int? fixedOffset=null){
   Bin.Require(bank>=0x40&&bank<=0x5f&&pc>=0&&pc<=65535,"Invalid low-detail look code placement.");
   Bin.Require(horizonWord>=EngineRamLayout.Retail.Bytes&&horizonWord<=510&&(horizonWord&1)==0&&horizonWord!=0x1fc,"Low-detail look horizon overlaps live renderer state.");
   if(fixedOffset.HasValue)NativeLookProjectionCode.Validate(fixedOffset.Value);
   Bank=bank;PC=pc;var blocks=new List<RendererSessionBlock>();int at=pc;
   Action<int,byte[]> add=(hook,code)=>{Bin.Require(at+code.Length<=65536,"Low-detail look graph crosses its code bank.");blocks.Add(new RendererSessionBlock(bank,at,code));blocks.Add(new RendererSessionBlock(0,hook+0x8000,Bridge(bank,at)));at=pc+((at+code.Length-pc+1)&~1);};
   var ws=RendererWorkspaceLayout.Retail;var symbols=EngineRamLayout.Retail;
   byte[] b=RendererPreWallsCode.Build(at,ws,symbols,0xcb46,0,false,fixedOffset??0);if(!fixedOffset.HasValue)b=NativeLookProjectionCode.Dynamic(b,at,horizonWord,0x5a,0x88);add(RendererPreWallsCode.RetailHook,b);
   b=RendererWallPlotsCode.Build(at,ws,symbols,0xd159,0,fixedOffset??0);if(!fixedOffset.HasValue)b=NativeLookProjectionCode.Dynamic(b,at,horizonWord,0xab);add(RendererWallPlotsCode.RetailHook,b);
   b=RendererObjectTraceCode.Build(at,ws,symbols,0xd393,0,fixedOffset??0);if(!fixedOffset.HasValue)b=NativeLookProjectionCode.Dynamic(b,at,horizonWord,0x35);add(RendererObjectTraceCode.RetailHook,b);
   add(NativeLookLowFloorCode.Hook,NativeLookLowFloorCode.Build(at,horizonWord));
   Blocks=blocks.ToArray();Length=at-pc;
  }
  static byte[] Bridge(int bank,int pc){return new byte[]{0xf0,(byte)pc,(byte)(pc>>8),0xa8,(byte)bank,0x3d,0x98,1};}
  public static void VerifyRetail(byte[] rom){RendererPreWallsCode.VerifyRetail(rom);RendererWallPlotsCode.VerifyRetail(rom);RendererObjectTraceCode.VerifyRetail(rom);NativeLookLowFloorCode.VerifyRetail(rom);}
 }
}
