using System;
namespace DoomSNESed {
 // rlvobjs.a allocation/record/depth-list graph, entered after bounds pass.
 // Explicit Entry selects R7 in a jump delay slot before the native HIB.
 // Upstream object traversal/perspective and global profile remain separate.
 public static class RendererObjectListCode {
  public const int RetailHook=0x4743,RetailPC=0xc743,Entry=199,BodySize=199,Size=203;
  static readonly byte[] native=Convert.FromBase64String("t/8DyMAIJz2gcLlgBvMBPaFtoBrR0RFB4Aj60dEVQWCQ4eFBPqBwPqFvBQUlPaVuJRG5MSE+VLox0dG2MdHRPaByPaYTZjHR0bQx0dG4MdHRPaBzMdHRPaBxMdHRPaB0MdHRYD0xt8A9oHAlCQcWIT5WPqFuuWAHHD2gb7aQILAJBtDQtgUEMD6mbdbWYD6pcAUjNj2kbaEARGkGCCQR1NQUBfVEIbEIBtE+pm0FA9G2MdbWtDa3wAkHJ57gTSdQJz/f/zzGSg==");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC){
   Bin.Require(pc>=0&&pc+Size<=65536&&symbols!=null&&nextPC>=0&&nextPC<=65535,"Invalid object list graph layout.");Bin.Require(native.Length==BodySize,"Invalid object list template.");var b=new byte[Size];Buffer.BlockCopy(native,0,b,0,BodySize);
   for(int p=0;p<BodySize;){int op=native[p],n=Length(op);Bin.Require(p+n<=BodySize,"Partial object list instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<BodySize,"Object list branch escapes graph.");}if(op==0xff){int target=Bin.U16(native,p+1);if(target==0xc63c)Bin.W16(b,p+1,nextPC);else{target-=RetailPC;Bin.Require(target>=0&&target<BodySize,"Unknown object list jump.");Bin.W16(b,p+1,pc+target);}}p+=n;}
   string[] names={"VObjListStart","VObjListEnd","VObjListMaxY","VObjMaxY","VObjZ","ViewZ","VObjHeight","VObjSectorData","VObjImage"};
   for(int p=0;p<native.Length;){int op=native[p];if((op==0x3d||op==0x3e)&&p+2<native.Length&&native[p+1]>=0xa0&&native[p+1]<=0xaf){int address=native[p+2]*2;string found=null;foreach(string name in names)if(EngineRamLayout.Retail.Address(name)==address)found=name;Bin.Require(found!=null,"Unknown object list RAM reference.");symbols.RemapWordInstruction(b,p,EngineRamLayout.Retail,op==0x3e,native[p+1]-0xa0,found);p+=3;}else p+=Length(op);}
   b[BodySize]=0xff;Bin.W16(b,BodySize+1,pc+4);b[BodySize+3]=0xb7;return b;
  }
  static bool RetailIdentity(byte[] rom){var b=Build(RetailPC,EngineRamLayout.Retail,0xc63c);var body=new byte[BodySize];Buffer.BlockCopy(b,0,body,0,BodySize);return Bin.Matches(rom,RetailHook,body);}
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&RetailIdentity(rom),"Unmapped object allocation/list graph.");}
 }
}
