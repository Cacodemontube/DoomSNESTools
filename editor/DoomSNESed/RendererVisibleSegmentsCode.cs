using System;
namespace DoomSNESed {
 // rlsegs4.a: visible segments and solid horizontal coverage from projected areas.
 // Unregistered prototype. Inputs must use the selected screen-coordinate contract.
 public static class RendererVisibleSegmentsCode {
  public const int RetailHook=0x3fbd,RetailPC=0xbfbd,Entry=0;
  static readonly byte[] native=Convert.FromBase64String("PaAK0JDxNJo+oWbyMJo+omWgbD6gZ/eAcRFNwQUSMqDzPaFqMT6na/DcwagAPZgBPaBhPqBioH49QD/f8IANPqBqAj2mYia2CdVG1tYURj6gYtai/wUG1qIAJj5eRiiwCfkm4And0NIIJR7UJB49oQrvP47ygDAiULI+WkCxkGEJDLg9oWqyMdHRPqFquB4+VLY+VhxA0NAUQBXvLj5VLBDQHZa0bRHv3tBQPqBp8HRNIT3vURE9QLE+dFBQJVC1PnQJArWxAyUELb0KAwGtAKBrP2QGAiAUPaJlowChAj1CP20GFCIT0tA/bQkF0hIF7kIiEyAaBWHq0iAaGT1CtGkGObUDDCrptGkIBtm9PTIFH+I9oWYgswgH0D6hZQUFvdCxML1NxDHR0bIx0dE+oWYkEC0R+xXA/1rBuCITvWkGEdMtESkQlP9ZweC1AwwDvT0yuj9kBh7SEkLSGT1C1LRpKhEHIOTRKRCU/1nB4OIaPUIF3tK1AwwJEkKyM+Pjuj0z/xXAJBCU/1nB0bUDDAjisjPj47Q9M/8VwLg319e4Hj5ZGU28Nyc+VCnBYdAR7965N/l0TSE97yFZIB49QT7CPTGpLilXthE+UkE519fR0dnZQTm2PloRQD2pabk319fQ0BlAtQM3Jz5Utz5SsTehMCdRtREDuQwIMD2gZ24JA5CbAf/cvwE=");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,bool physical,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid visible segment layout.");Bin.Require(!physical||symbols.Kind==EngineRamLayoutKind.HighDetailPrototype,"Physical visible segments require high-detail layout.");
   int bank=symbols.Address("EMBSP")+2,bankDelta=bank>127?1:0,widthDelta=physical?1:0,first=0x3fce-RetailHook,second=0x3ff3-RetailHook,third=0x408d-RetailHook;
   Func<int,int> moved=p=>p+(p>=first+2?widthDelta:0)+(p>=second+2?bankDelta:0)+(p>=third+2?widthDelta:0);Bin.Require(pc+native.Length+bankDelta+2*widthDelta<=65536,"Visible segment graph crosses bank.");var b=new byte[native.Length+bankDelta+2*widthDelta];
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op),at=moved(p);Bin.Require(p+n<=native.Length,"Partial visible segment instruction.");Buffer.BlockCopy(native,p,b,at,n);
    if(p==first||p==third){if(physical){b[at]=0xf0;Bin.W16(b,at+1,p==first?216:215);}}
    else if(p==second){b[at]=(byte)(bankDelta==0?0xa0:0xf0);if(bankDelta==0)b[at+1]=(byte)bank;else Bin.W16(b,at+1,bank);}
    else if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Visible segment branch escapes graph.");int d=moved(target)-at-2;Bin.Require(d>=-128&&d<=127,"Visible segment branch exceeds range.");b[at+1]=(byte)d;}
    else if(op==0xfb||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unmapped visible segment code target.");Bin.W16(b,at+1,pc+moved(target));}p+=n;
   }
   int[] offsets={0x3fbd,0x3fc5,0x3fcb,0x3fd0,0x3fde,0x3fe2,0x3fed,0x3ff0,0x3ffc,0x4000,0x400c,0x402b,0x4040,0x4047,0x4068,0x4095,0x40d0,0x40d8,0x40eb,0x4198,0x41b9};
   string[] names={"RLCount","SLClipZoneEnd","SLClipZoneStart","SLClipCount","SLVSecPtr","VSegListEnd","SLAreaPtr","SLAreaPtrP","SLVSecPtr","SLAreaPtrP","SLAreaPtrP","RLCount","SLVSecPtr","SLVSecPtr","SLXsRatioI","SLClipZoneStart","SLClipZoneEnd","SLClipZoneStart","SLClipZoneEnd","SLXsRatioI","SLClipCount"};
   for(int i=0;i<offsets.Length;i++){int at=offsets[i]-RetailHook;symbols.RemapWordInstruction(b,moved(at),EngineRamLayout.Retail,native[at]==0x3e,native[at+1]&15,names[i]);}
   if(physical){b[moved(0x405e-RetailHook)]=1;b[moved(0x405f-RetailHook)]=0x2d;b[moved(0x4060-RetailHook)]=0xb0;}
   int next=moved(0x3fe5-RetailHook);Bin.W16(b,next+1,nextPC);b[next+4]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){if(PwadVisibility.Installed(rom))return;Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,false,0xc1dc,0)),"Unmapped visible segment graph.");}
 }
}