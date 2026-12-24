using System;
namespace DoomSNESed {
 // Complete rltraceo.a graph. High variant follows source conditional bindings;
 // upstream X-bound conventions and full profile integration remain unverified.
 public static class RendererObjectTraceCode {
  public const int RetailHook=0x5159,RetailPC=0xd159,Size=548;
  static readonly byte[] native=Convert.FromBase64String("PaqBYDra2vPYAPtW0gUXAQAAAAAAAAAAAOrqPqqC8JPTqAA9mAECm7g9n7QVVB4Etz2fJF6uR2AVZS49ZL2evmAH5L3AvhZg5gseYNb0+wA9RD2fJB7w+gA9QE0DPZ8kVAQlVD1evR7AsRZg5gu4sD062tq3ET2GvD06uJ8EUeALHr0Rntq+PToqPlW+EWElwLU9Oto/YQcCIRDQPTqb2uqb6qBZP98RQ7FR9FWGIVC0HlE9oQU+oH3v3hg9794X77USbNIsYflOndnZHUndCRDtsz5YFkA+VhE9QJT/gdEB4gjm3KAYU0BqCRa6kLg62tq3PTra2j2gfTra2tpgPTraoAoUPUCgDBY9QD2sbNPTQyOwCAQd/3LRQ6AWU7ow0NC9P2y6BucwsxE+WkHQlj9mBtvR0RVBtT9kB9K1P2YHA+YmFT9kBgIgJBzxUJ3wAI+1FGzUMdHkCPvR8kJxPa5rpD4iVLJuCARC//zRJrAL8rI+VEDxgIERcQnntheetsAYV+i4bAfbtWcH17IRPl5B0dFtQQcHbQbKIgVGAQZDsj5cFECyPlRA8QgGcbURCQRsJD5Y9lCdqwq3bOALCNAhYFAmBQlQCQZP0D2LJFC1aOALA9AhYEQ21iRb4Qr41v+60qA0UhFA0NAbQEHR0RZB29sRS7EWZhFDIWAhPZ/r6xZLJmCgNFJAJBvQ0ECzFD5WFES0YD2fK2QhPWALwv/70rI=");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank,int horizonOffset=0){
   Bin.Require(pc>=0&&pc+Size<=65536&&workspace!=null&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid object trace graph layout.");Bin.Require(native.Length==Size&&Bin.Matches(native,Size-4,new byte[]{0xff,0xfb,0xd2,0xb2}),"Missing object trace final delay slot.");var b=(byte[])native.Clone();
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op);Bin.Require(p+n<=native.Length,"Partial object trace instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Object trace branch escapes graph.");}else if(op==0xfb||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown object trace jump.");Bin.W16(b,p+1,pc+target);}p+=n;}
   NativeLookProjectionCode.BindHorizon(b,0x35,14,horizonOffset);
   Action<int,bool,int,string> bind=(raw,store,reg,name)=>symbols.RemapWordInstruction(b,raw-RetailHook,EngineRamLayout.Retail,store,reg,name);
   bind(0x5159,false,10,"TRWallPlotPtr");bind(0x5174,true,10,"TRObjPlotPtr");bind(0x520f,true,0,"TRPixScale");bind(0x5250,false,0,"TRPixScale");bind(0x5265,false,12,"VSegMaxY");bind(0x52b8,false,14,"VSegListEnd");
   int origin=0x520c-RetailHook;Bin.Require(Bin.Matches(b,origin,EngineRamLayout.Retail.WordInstruction(false,1,"RLMinPixX")),"Unmapped object trace origin.");Buffer.BlockCopy(symbols.WordInstruction(false,1,workspace.HighDetail?"RLMinPixX2":"RLMinPixX"),0,b,origin,3);
   foreach(int raw in new[]{0x525b,0x5260}){int at=raw-RetailHook;string name=raw==0x525b?"RLMinPixX":"RLMaxPixX";Bin.Require(b[at]==0xa0&&b[at+1]==EngineRamLayout.Retail.Address(name),"Unmapped object trace edge.");int address=symbols.Address(workspace.HighDetail?name+"2":name);Bin.Require(address<=127,"Object trace edge exceeds IBT.");b[at+1]=(byte)address;}
   Bin.Require(Bin.Matches(b,7,new byte[]{0xf3,0xd8,0}),"Unmapped visible object root.");Bin.W16(b,8,symbols.Address("VObjListStart")-2);
   foreach(int raw in new[]{0x51a6,0x51af}){int at=raw-RetailHook,plus=raw==0x51a6?1:0;Bin.Require(Bin.U16(b,at+1)==EngineRamLayout.Retail.Address("TRPixScale")+plus,"Unmapped object pixel-scale byte.");Bin.W16(b,at+1,symbols.Address("TRPixScale")+plus);}
   foreach(int raw in new[]{0x5220,0x52a5,0x530f}){int at=raw-RetailHook,minus=raw==0x5220?2:0;Bin.Require(Bin.U16(b,at+1)==RendererWorkspaceLayout.Retail.ClipRange-minus,"Unmapped object clipping scratch.");Bin.W16(b,at+1,workspace.ClipRange-minus);}
   int exit=0x5177-RetailHook;Bin.Require(Bin.Matches(b,exit,new byte[]{0xf0,0x93,0xd3,0xa8,0,0x3d,0x98,1}),"Unmapped object trace continuation.");Bin.W16(b,exit+1,nextPC);b[exit+4]=(byte)nextBank;return b;
  }
  // Requires an upstream producer storing BOTH Xs1/Xs2 in physical pixels.
  // Supplied retail rlvobjs.a stores asymmetric units and cannot use this entry.
  // This variant is intentionally not registered as an enabled export profile.
  public static byte[] BuildPhysical(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank,int horizonOffset=0){
   Bin.Require(workspace!=null&&workspace.HighDetail,"Physical object bounds require the wider renderer workspace.");var b=Build(pc,workspace,symbols,nextPC,nextBank,horizonOffset);int shift=0x5287-RetailHook;Bin.Require(Bin.Matches(b,shift,new byte[]{0xd0,0x96}),"Unmapped retail object left-bound rounding.");b[shift]=1;b[shift+1]=1;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,RendererWorkspaceLayout.Retail,EngineRamLayout.Retail,0xd393,0)),"Unmapped object trace graph.");}
 }
}
