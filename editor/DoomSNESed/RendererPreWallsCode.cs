using System;
namespace DoomSNESed {
 // Complete rltracew2.a prewall/vertical-clip graph. Prototype only.
 public static class RendererPreWallsCode {
  public const int RetailHook=0x4964,RetailPC=0xc964,Size=482;
  static readonly byte[] native=Convert.FromBase64String("/XDJrCTxUJ3wAI8CMdE80T2qhqBZP9/5QnH7JsoFHOoAAAAAAAAAAAAAAAAAAAAAPqp/8EbLqAA9mAEC2iIUmyAW4BQRZtG6Pm60ML09n7QXVBIEvsA9nyRSokdgF2ciPWThC9i8nrJgB9Hq6rY6JlG9PZ+0F1Tq6r46EQS+wD2f6uq9OuohVKRHYBdnJD1htGIGIOqzPTq8wLRg0AoU6uq8nrRgBwS8wE3EOurqRTrqm+raKj5YmwG5Pli6MKAiKWCkPj2haylUuWEIBEn/lMkjsAvzKT5UGEkpPlYXSdnZFUmgFilQuT5WugUUMCNN4yU+WLOevDUJviNN09fX1dUcR7w13Anm7PRVhtXVRRFQUR5U794dPe/e7x5NPqeFILgLCANNCya5BWA+DBe5PmIWQKEsLsFJlP+nySas/yIQ/ynLPSADDQ+4TQMMMpT/pMlJPqKKBRa5PlIWQKEsLsFJlP+nySY+pIouwC5NvJ6yYAcMvMDSP2IgBz0RTRzCuD50CBC4TQo2uT5ilP+kyUAiBRYRuT5iFkChMC7BPlZAlP+nySAiESQSvMCyP2AGDryesj9gBgQiov8iTRzCPaSKIRA9p4W8N9Dl5bURPlS0MdHR/1LKMQAAAAAAAAAAAAA=");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,RendererWorkspaceLayout workspace,EngineRamLayout symbols,int nextPC,int nextBank,bool trimPadding=false,int horizonOffset=0){
   Bin.Require(pc>=0&&pc+Size<=65536&&workspace!=null&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid prewall graph layout.");Bin.Require(native.Length==Size,"Invalid prewall template.");var b=(byte[])native.Clone();
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op);Bin.Require(p+n<=native.Length,"Partial prewall instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Prewall branch escapes graph.");}else if(op==0xfb||op==0xfd||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown prewall code reference.");Bin.W16(b,p+1,pc+target);}p+=n;}
   NativeLookProjectionCode.BindHorizon(b,0x5a,2,horizonOffset);NativeLookProjectionCode.BindHorizon(b,0x88,4,horizonOffset);
   Buffer.BlockCopy(RendererClipRangeCode.Build(pc,workspace.ClipRange,workspace.ColumnsPerStrip,144),0,b,0,16);
   Action<int,bool,int,string> bind=(raw,store,reg,name)=>symbols.RemapWordInstruction(b,raw-RetailHook,EngineRamLayout.Retail,store,reg,name);
   bind(0x4974,false,10,"TRClipZonePtr0");bind(0x4994,true,10,"TRPreWallPlotPtr0");bind(0x4a28,false,1,"VSegListEnd");bind(0x4a81,true,7,"TRClipRangePtr");bind(0x4ab7,true,2,"TRCeilingY");bind(0x4acb,true,4,"TRCeilingY");bind(0x4b23,false,4,"TRCeilingY");bind(0x4b28,false,7,"TRClipRangePtr");
   int exit=0x4997-RetailHook;Bin.Require(Bin.Matches(b,exit,new byte[]{0xf0,0x46,0xcb,0xa8,0,0x3d,0x98,1}),"Unmapped prewall continuation.");Bin.W16(b,exit+1,nextPC);b[exit+4]=(byte)nextBank;if(trimPadding){int end=Size-10;Bin.Require(Bin.Matches(b,end,new byte[10]),"Unknown prewall alignment tail.");for(int p=0;p<end;){int op=b[p],n=Length(op);Bin.Require(p+n<=end,"Prewall tail cuts an instruction.");if(op>=5&&op<=15)Bin.Require(p+2+(sbyte)b[p+1]<end,"Prewall branch enters removed alignment.");else if(op==0xfb||op==0xfd||op==0xff)Bin.Require(Bin.U16(b,p+1)<pc+end||Bin.U16(b,p+1)>=pc+Size,"Prewall address enters removed alignment.");p+=n;}Array.Resize(ref b,end);}return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(PwadProjection.Matches(rom,RetailHook,native)&&PwadProjection.Matches(rom,RetailHook,Build(RetailPC,RendererWorkspaceLayout.Retail,EngineRamLayout.Retail,0xcb46,0)),"Unmapped prewall graph.");}
 }
}
