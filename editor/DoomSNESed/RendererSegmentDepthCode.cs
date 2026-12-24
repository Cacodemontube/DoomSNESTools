using System;
namespace DoomSNESed {
 // rlvsegs.a: face metadata and reciprocal-depth interpolation.
 // Unregistered prototype. Physical-column inputs must come from a matching producer.
 public static class RendererSegmentDepthCode {
  public const int RetailHook=0x41d4,RetailPC=0xc1d4,Entry=8;
  static readonly byte[] native=Convert.FromBase64String("8BPDqAA9mAH6VnECoCoqUD2ga2oJ6aB+PUA/30oePlXa2hFKsZaQKj5U794VPUolVdraJWEZPe/eEUoqPlYcStra794SShs97yo+aD2gSitQuzqgND/f8ACAHlHh4f3Nwu/eIcAJBRb9v8IWPe8iUvEAgLEeUuLi794iwBI97wgJshOWogAiBQeXE8AiniJNvFweUeDgKj5euToU796hfhE9QSQ977E/3yseJBvACAm7HJarACsFB5ccwCueK00iayM9bLIDnxIEIz2fKj5W794/jvaAMFY6JFQjBNra7z+OVjoiVCM/UC0fIsCznk0SwiPAI5UiUiMEKj5msjq6ET5SKj5mJrWzCRYxsgM9n7QZVASzET2fVJYplytZLD1Quzra2iwQ/+DBOg==");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,bool physical,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid segment depth layout.");
   Bin.Require(!physical||symbols.Kind==EngineRamLayoutKind.HighDetailPrototype,"Physical depth inputs require high-detail layout.");
   int bank=symbols.Address("EMBSP")+2,delta=bank>127?1:0,first=0x41ea-RetailHook,second=0x4272-RetailHook;
   Bin.Require(pc+native.Length+2*delta<=65536&&bank<=255,"Segment depth graph crosses bank.");Func<int,int> moved=p=>p+(p>=first+2?delta:0)+(p>=second+2?delta:0);
   var b=new byte[native.Length+2*delta];for(int p=0;p<native.Length;){int op=native[p],n=Length(op),at=moved(p);Bin.Require(p+n<=native.Length,"Partial segment depth instruction.");Buffer.BlockCopy(native,p,b,at,n);
    // The first IBT is a branch delay slot: keep it two bytes, then double on fallthrough.
    if(p==first){b[at+1]=(byte)(delta==0?bank:bank/2);if(delta!=0){Bin.Require((bank&1)==0,"Depth bank pointer must be even.");b[at+2]=0x50;}}
    else if(p==second){b[at]=(byte)(delta==0?0xa1:0xf1);if(delta==0)b[at+1]=(byte)bank;else Bin.W16(b,at+1,bank);}
    // Encoded branch targets use opcode + 2; a multi-byte delay can consume a target byte.
    else if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=-1&&target<native.Length,"Depth branch escapes graph.");int d=moved(target)-at-2;Bin.Require(d>=-128&&d<=127,"Depth branch exceeds range.");b[at+1]=(byte)d;}
    else if(op==0xfd||op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unmapped depth code target.");Bin.W16(b,at+1,pc+moved(target));}p+=n;
   }
   symbols.RemapWordInstruction(b,moved(0x41e4-RetailHook),EngineRamLayout.Retail,false,0,"VSegListEnd");symbols.RemapWordInstruction(b,moved(0x4220-RetailHook),EngineRamLayout.Retail,false,0,"EMFACES");
   // Duplicate FROM R1 preserves the unshifted X0 for SBK; self-copy R5 omits X1 doubling.
   if(physical){b[moved(0x41f9-RetailHook)]=0xb1;b[moved(0x4204-RetailHook)]=0xb5;
    // The clipping offset is already in physical columns: omit the legacy division by two.
    b[moved(0x42ec-RetailHook)]=1;b[moved(0x42ee-RetailHook)]=1;}
   Bin.W16(b,1,nextPC);b[4]=(byte)nextBank;return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,false,0xc313,0)),"Unmapped segment depth graph.");}
 }
}