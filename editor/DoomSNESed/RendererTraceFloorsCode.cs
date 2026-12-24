using System;
namespace DoomSNESed {
 // Complete bounded floor tracing graph; still an unregistered profile primitive.
 public static class RendererTraceFloorsCode {
  public const int RetailHook=0x4e1c,RetailPC=0xce1c;
  static readonly byte[] native=Convert.FromBase64String("8OKdPqB4YD6gd/pCcT2sa/vLzgKbJbUgCBYe9fAAPaF75eVFILAJIyAVPmRAYQjxET1FtGEGBrQ9NQVRtNURPUWxZAZQtD01BULlPaB4ET5UsTUgFT2gezXV1WA1tRE+WqUloP8x0eUI+9E9pXigVlWQJT5WPaB7EQM+cVDQ0FFAPaETYTW0TVTl5TW0VFU+WL4wmwFU5VU+WBFA0QkEAf86zr6QmwHwxsyoAD2YAaQ+KlS6bAnwSiawC/UUnibAPaAFJGCgBFodQKAcWkARUD6hedGgDFqjABlAPqF6IwUIEuYJytQpPloYSdgJ9OihIL1xCSa5PlQXQLjAP2cGAiAXuJ63P2AHErcRTSIVPat6Pqt7lP8xzsElEqFAvXEJwbk+VhdAuJ63P2AGAiAXuMA/ZwetEU0nECMVPat5Pqt7lP8xzsElE///zuY=");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(workspace!=null&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid floor tracing layout/continuation.");
   int allocator=RendererAddFloorCode.RetailHook-RetailHook;
   byte[] add=RendererAddFloorCode.Build(pc+allocator,workspace,symbols);int delta=add.Length-146;
   Bin.Require(pc>=0&&pc+native.Length+delta<=65536,"Floor tracing graph crosses its code bank.");
   byte[] code=new byte[native.Length+delta];Buffer.BlockCopy(native,0,code,0,allocator);Buffer.BlockCopy(add,0,code,allocator,add.Length);Buffer.BlockCopy(native,allocator+146,code,allocator+add.Length,native.Length-allocator-146);
   Func<int,int> moved=old=>old+(old>=allocator+91?delta:0);
   for(int p=0;p<native.Length;){int op=native[p],size=Length(op),at=moved(p);Bin.Require(p+size<=native.Length,"Partial floor tracing instruction.");
    if(p<allocator||p>=allocator+146){
     if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Floor tracing branch escapes graph.");int d=moved(target)-at-2;Bin.Require(d>=-128&&d<=127,"Floor tracing branch exceeds range.");code[at+1]=(byte)d;}
     else if(op==0xfb||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown floor tracing jump.");Bin.W16(code,at+1,pc+moved(target));}
    }p+=size;
   }
   Action<int,bool,int,string> bind=(raw,store,reg,name)=>symbols.RemapWordInstruction(code,moved(raw-RetailHook),EngineRamLayout.Retail,store,reg,name);
   bind(0x4e1f,true,0,"TRFloorsEnd");bind(0x4e23,true,0,"TRFloors");bind(0x4e29,false,12,"VSegListEnd");
   // Low-detail RLMinPixX already counts half-resolution columns. High detail
   // explicitly uses the source's RLMinPixX2 field, not the shifted old symbol.
   int origin=moved(0x4edc-RetailHook);Bin.Require(Bin.Matches(code,origin,EngineRamLayout.Retail.WordInstruction(false,0,"RLMinPixX")),"Unmapped floor tracing origin.");Buffer.BlockCopy(symbols.WordInstruction(false,0,workspace.HighDetail?"RLMinPixX2":"RLMinPixX"),0,code,origin,3);
   bind(0x4eec,true,1,"TRFloorKey");bind(0x4ef7,true,1,"TRCeilingKey");bind(0x4f2a,false,11,"TRCeilingKey");bind(0x4f2d,true,11,"TRFloorCeilingKey");bind(0x4f57,false,11,"TRFloorKey");bind(0x4f5a,true,11,"TRFloorCeilingKey");
   Bin.Require(code[0]==0xf0&&Bin.U16(code,1)==RendererWorkspaceLayout.Retail.Floors,"Unmapped floor tracing initialization.");Bin.W16(code,1,workspace.Floors);
   int exit=moved(0x4ec3-RetailHook);Bin.Require(Bin.Matches(code,exit,new byte[]{0xf0,0xc6,0xcc,0xa8,0,0x3d,0x98,1}),"Unmapped floor tracing continuation.");Bin.W16(code,exit+1,nextPC);code[exit+4]=(byte)nextBank;
   return code;
  }
  public static void VerifyRetail(byte[] rom){RendererAddFloorCode.VerifyRetail(rom);Bin.Require(PwadViewSafety.Matches(rom,RetailHook,native)&&PwadViewSafety.Matches(rom,RetailHook,Build(RetailPC,RendererWorkspaceLayout.Retail,EngineRamLayout.Retail,0xccc6,0)),"Unmapped complete floor tracing graph.");}
 }
}
