using System;
namespace DoomSNESed {
 // rlsegs2.a: cached world vertex rotation and behind-plane area filtering.
 // Unregistered renderer prototype, independent of horizontal detail mode.
 public static class RendererSegmentRotationCode {
  public const int RetailHook=0x3c54,RetailPC=0xbc54,Entry=0;
  static readonly byte[] native=Convert.FromBase64String("oEo/3z2iQj2gFD2jEvHCAD6hYgMDAwMDA1A+oWPxAAKxYPH+BxFx8NHkHlHv3j3vPqAH8NHmHlHv3hU976B+PUA/3z6lCPHIAGA9BQ4xPaFjYDHwnr2oAD2YAQI9qmLxyAA9QeALCmA9MT2gY7qQujBKKrAJ2Co+aj6gYio+Xh5KLhDgCdbv3hc9794bRxjv3rvAlaGAKD3vYQg1tx5SPaARHe/ePaYHLT3v3i1gvZ8bBO/ePe8ZY7mfEQQlFrmfBCtQKz5kuzfX172fBGE35+ehgBxIvMCVYQg1uB5SPaARHe/ePaYHLT3v3i1gvZ8cBO/ePe8ZY7mfEQQlFrmfBCxQLD5kvDjY2L2fBGE46Oi7fAoNYCoRKj5eHkox/9a8LvHIAD1B0D0xuj5SKj5eHkq3MNDQuDD/1rwu");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid segment rotation layout.");int address=symbols.Address("EMBSP")+2,bank=0x3c91-RetailHook,delta=address>127?1:0;Bin.Require(pc+native.Length+delta<=65536,"Segment rotation crosses code bank.");Func<int,int> moved=p=>p+(p>=bank+2?delta:0);var b=new byte[native.Length+delta];
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op),at=moved(p);Bin.Require(p+n<=native.Length,"Partial rotation instruction.");Buffer.BlockCopy(native,p,b,at,n);if(p==bank){b[at]=(byte)(delta==0?0xa0:0xf0);if(delta==0)b[at+1]=(byte)address;else Bin.W16(b,at+1,address);}
    else if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Rotation branch escapes graph.");int d=moved(target)-at-2;Bin.Require(d>=-128&&d<=127,"Rotation branch exceeds range.");b[at+1]=(byte)d;}
    else if(op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unmapped rotation code target.");Bin.W16(b,at+1,pc+moved(target));}p+=n;
   }
   int[] refs={0x3c58,0x3c5b,0x3c5e,0x3c64,0x3c6e,0x3c84,0x3c97,0x3ca2,0x3cb0,0x3cbe,0x3ccd,0x3cf3,0x3cf9,0x3d32,0x3d38};string[] names={"EMVERTEXES","ViewAngle","ViewY","SLAreaPtrP","SLAreaPtrV","RLSin","RLCos","SLAreaPtrV","SLAreaPtrP","SLAreaPtrV","SLAreaPtrP","ViewX","RLSin","ViewX","RLSin"};for(int i=0;i<refs.Length;i++){int at=refs[i]-RetailHook;symbols.RemapWordInstruction(b,moved(at),EngineRamLayout.Retail,native[at]==0x3e,native[at+1]&15,names[i]);}
   foreach(int a in new[]{0x3c61,0x3c9a,0x3cb3,0x3d75}){int at=a-RetailHook;string name=a==0x3c61?"SLAreaPtr":"SLAreaSegCount";Bin.Require(b[moved(at)]==0xf1&&Bin.U16(b,moved(at)+1)==EngineRamLayout.Retail.Address(name),"Unmapped rotation literal.");Bin.W16(b,moved(at)+1,symbols.Address(name));}
   int next=moved(0x3ca7-RetailHook);Bin.W16(b,next+1,nextPC);b[next+4]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,0xbd9e,0)),"Unmapped segment rotation graph.");}
 }
}