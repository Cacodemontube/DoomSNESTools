using System;
namespace DoomSNESed {
 // rltrace.a: clip projected visible-segment endpoints to one trace strip.
 // Upstream endpoints must use the same units as the selected workspace.
 // Prototype only; does not register an export profile or own the VSeg list.
 public static class RendererSegmentClipCode {
  public const int RetailHook=0x484e,RetailPC=0xc84e,Size=92;
  static readonly byte[] native=Convert.FromBase64String("+0JxPaxrLD5WPaoGPakFqP8CoEQrULtsCToXSys+ZreeagYtuLfAaQcnuLcRnrFpCgRQKRFg9VCdJVC7Plq1MCfAt2oHBCe65ydh1ydNJ8G3Bb878MTIqAA9mAE=");
  public static byte[] Build(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(pc>=0&&pc+Size<=65536&&workspace!=null&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid segment clip graph layout.");
   Bin.Require(native.Length==Size,"Invalid segment clipping template.");var b=(byte[])native.Clone();
   symbols.RemapWordInstruction(b,3,EngineRamLayout.Retail,false,12,"VSegListEnd");
   foreach(int raw in new[]{0x4857,0x485a}){int at=raw-RetailHook;string name=raw==0x4857?"RLMaxPixX":"RLMinPixX";int reg=raw==0x4857?10:9;Bin.Require(Bin.Matches(b,at,EngineRamLayout.Retail.WordInstruction(false,reg,name)),"Unmapped segment clipping edge.");Buffer.BlockCopy(symbols.WordInstruction(false,reg,workspace.HighDetail?name+"2":name),0,b,at,3);}
   int clip=0x4884-RetailHook;Bin.Require(Bin.Matches(b,clip,new byte[]{0xf5,0x50,0x9d}),"Unmapped segment clipping workspace.");Bin.W16(b,clip+1,workspace.ClipRange);
   int exit=0x48a2-RetailHook;Bin.Require(Bin.Matches(b,exit,new byte[]{0xf0,0xc4,0xc8,0xa8,0,0x3d,0x98,1}),"Unmapped segment clipping continuation.");Bin.W16(b,exit+1,nextPC);b[exit+4]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){if(PwadStripGuard.Installed(rom))return;Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,RendererWorkspaceLayout.Retail,EngineRamLayout.Retail,0xc8c4,0)),"Unmapped segment clipping graph.");}
 }
}
