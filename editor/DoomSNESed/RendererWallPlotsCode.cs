using System;
namespace DoomSNESed {
 // rltracew3.a complete prewall->wall plot graph. Unregistered profile primitive.
 public static class RendererWallPlotsCode {
  public const int RetailHook=0x4b46,RetailPC=0xcb46;
  static readonly byte[] native=Convert.FromBase64String("rCT9UMvxCJ1gAjHRPNH5UqsFEwEAAAAAAAAAPqmB8FnRqAA9mAE9qGsCpD6mKvxCcShkuGwJ5EjQCfcoAbhWEUDg4BpAsWoJ6SgBuZA+oYA+qHXq6qAiWBNAFkrq6kocwBeet1ihFyFYET1BPUD0/AA9NE28GFDq6hxK6uo9ShRNJ8Q9pAVkUPQInSRQ6uobSurqSj6kg+rqHVAeRLw9n7QVVBIEuJ49nyRSpkdgZbYSPWS7FMCyZAcCJBImYr2eTQM9n7QVVARhvRHAIT2fVLgWwCieJgMmDQNWE0pj5nbWJmC5FD5YTbURwFE01NS4ET2GtzS8nwRRCAO50LkUPlK9NLsRnrIRYdE/YQcCILE9OSk+VLgRTSHCsTnZ2SJguxGevDkpPlayP2G+Bxw52bkePm09jZ5NJVDw/AA9QBY/caAAP1AmYAWZ2dk9pIA9qHU9oYOg8lkxtGoJBQH/mcsBoCpYuTD/cMsB");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank,int horizonOffset=0){
   Bin.Require(workspace!=null&&symbols!=null&&pc>=0&&pc+native.Length<=65536&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid wall plot graph layout.");var code=(byte[])native.Clone();
   for(int p=0;p<native.Length;){int op=native[p],size=Length(op);Bin.Require(p+size<=native.Length,"Partial wall plot instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Wall plot branch escapes graph.");}else if(op==0xfd||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown wall plot jump.");Bin.W16(code,p+1,pc+target);}p+=size;}
   NativeLookProjectionCode.BindHorizon(code,0xab,6,horizonOffset);
   Buffer.BlockCopy(RendererWallIndexCode.Build(pc,workspace.WallPlots,workspace.ColumnsPerStrip),0,code,0,14);
   Action<int,bool,int,string> bind=(raw,store,reg,name)=>symbols.RemapWordInstruction(code,raw-RetailHook,EngineRamLayout.Retail,store,reg,name);
   bind(0x4b61,true,9,"TRWallPlotPtr");bind(0x4b6c,false,8,"VSegListEnd");bind(0x4b93,true,1,"TRPreWallPlotPtr");bind(0x4b96,true,8,"TRVSeg");bind(0x4bda,true,4,"TRWallPlot");bind(0x4c92,false,4,"TRPreWallPlotPtr");bind(0x4c95,false,8,"TRVSeg");bind(0x4c98,false,1,"TRWallPlot");
   int origin=0x4bc9-RetailHook;Bin.Require(Bin.Matches(code,origin,EngineRamLayout.Retail.WordInstruction(false,4,"RLMinPixX")),"Unmapped wall plot origin.");Buffer.BlockCopy(symbols.WordInstruction(false,4,workspace.HighDetail?"RLMinPixX2":"RLMinPixX"),0,code,origin,3);
   foreach(int raw in new[]{0x4bb4,0x4c80}){int at=raw-RetailHook;Bin.Require(Bin.U16(code,at+1)==EngineRamLayout.Retail.Address("TRTextureHeight"),"Unmapped wall texture-height scalar.");Bin.W16(code,at+1,symbols.Address("TRTextureHeight"));}
   Bin.Require(Bin.Matches(code,14,new byte[]{0xf9,0x52,0xab})&&Bin.Matches(code,0x4bce-RetailHook,new byte[]{0xf4,8,0x9d}),"Unmapped wall plot workspace.");Bin.W16(code,15,workspace.Walls);Bin.W16(code,0x4bcf-RetailHook,workspace.WallPlots);
   int exit=0x4b64-RetailHook;Bin.Require(Bin.Matches(code,exit,new byte[]{0xf0,0x59,0xd1,0xa8,0,0x3d,0x98,1}),"Unmapped wall plot continuation.");Bin.W16(code,exit+1,nextPC);code[exit+4]=(byte)nextBank;return code;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(PwadViewSafety.Matches(rom,RetailHook,native)&&PwadViewSafety.Matches(rom,RetailHook,Build(RetailPC,RendererWorkspaceLayout.Retail,EngineRamLayout.Retail,0xd159,0)),"Unmapped complete wall plot graph.");}
 }
}
