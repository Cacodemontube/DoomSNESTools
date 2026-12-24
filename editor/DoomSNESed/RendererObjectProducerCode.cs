using System;
namespace DoomSNESed {
 // Complete rlvobjs.a traversal/perspective/image/culling/depth-list graph.
 // High path uses physical bounds; unregistered prototype, not an export profile.
 public static class RendererObjectProducerCode {
  public const int RetailHook=0x45fc,RetailPC=0xc5fc,Entry=8,BodySize=526;
  static readonly byte[] native=Convert.FromBase64String("8BjIqAA9mAE9ohE9oxI9rAc9rQjwmAA9QD/f9wAcF8dgPqBtPqBvPqBw+4AN8DCaPqBuAksaPlwLxts+oHHbSiqwCfC6ET5UPUFNCvJQChHRIT5TGEEhPlQZQSE+UgUVQdEeQe/eGD3v3u/eGT3vPaBxPlJAPqByLBYoYikRuJ8ZBLEeY76fEQQtFr6fBClQuT5kC6oB8P8baQejAbifBBhhoFs/37o+VT1AP4Xxm/4eUe8RPnQJCC6gF1o9BRFAPlM+cyEJB2GhBVERPUDvURFQoFo/3/AAgB5R8dCB79497x5RPq509gBAuZ8W795ZEVAhUCY97z6mcxbvoFk/3/BVhh5R794VPe/etZ8EHu++FD2GKBYYVLWfEQS+PZ8hVCRUFARkCB+gbFG4EQMYPVHoCxQUYSQR0SGWKJa4YQcGoGyxYAcEt/8DyMAIJz2gcLlgBvMBPaFtoBrR0RFB4Aj60dEVQWCQ4eFBPqBwPqFvBQUlPaVuJRG5MSE+VLox0dG2MdHRPaByPaYTZjHR0bQx0dG4MdHRPaBzMdHRPaBxMdHRPaB0MdHRYD0xt8A9oHAlCQcWIT5WPqFuuWAHHD2gb7aQILAJBtDQtgUEMD6mbdbWYD6pcAUjNj2kbaEARGkGCCQR1NQUBfVEIbEIBtE+pm0FA9G2MdbWtDa3wAkHJ57gTSdQJz/f/zzGSg==");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,bool high,int nextPC,int nextBank){
   int size=BodySize+(high?31:0);Bin.Require(pc>=0&&pc+size<=65536&&symbols!=null&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid object producer graph layout.");Bin.Require(native.Length==BodySize,"Invalid object producer template.");var b=new byte[size];Buffer.BlockCopy(native,0,b,0,BodySize);
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op);Bin.Require(p+n<=native.Length,"Partial object producer instruction.");if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"Object producer branch escapes graph.");}else if(op==0xff){int target=Bin.U16(native,p+1)-RetailPC;Bin.Require(target>=0&&target<native.Length,"Unknown object producer jump.");Bin.W16(b,p+1,pc+target);}p+=n;}
   string[] names={"ViewX","ViewY","RLSin","RLCos","VObjListStart","VObjListMaxY","VObjMaxY","VObjListEnd","VObjSectorData","VObjZ","VObjImage","VObjHeight","ViewZ"};
   for(int p=0;p<native.Length;){int op=native[p];if((op==0x3d||op==0x3e)&&p+2<native.Length&&native[p+1]>=0xa0&&native[p+1]<=0xaf){int address=native[p+2]*2;string found=null;foreach(string name in names)if(EngineRamLayout.Retail.Address(name)==address)found=name;Bin.Require(found!=null,"Unknown object producer RAM reference.");symbols.RemapWordInstruction(b,p,EngineRamLayout.Retail,op==0x3e,native[p+1]-0xa0,found);p+=3;}else p+=Length(op);}
   Bin.Require(Bin.U16(b,0x4611-RetailHook)==EngineRamLayout.Retail.Address("EMSECTORS")+2,"Unmapped producer sector bank.");Bin.W16(b,0x4611-RetailHook,symbols.Address("EMSECTORS")+2);
   int anim=0x46c4-RetailHook;Bin.Require(b[anim]==0xa1&&b[anim+1]==EngineRamLayout.Retail.Address("Anim2Frame")-1,"Unmapped producer animation frame.");int frame=symbols.Address("Anim2Frame")-1;Bin.Require(frame>=0&&frame<=127,"Producer frame exceeds IBT.");b[anim+1]=(byte)frame;
   Bin.W16(b,1,nextPC);b[4]=(byte)nextBank;
   if(high){int hook=0x4732-RetailHook,accept=pc+0x4747-RetailHook,reject=pc+0x4744-RetailHook,entry=pc+BodySize;var bounds=RendererObjectBoundsCode.Build(entry,true,entry+27,reject);Buffer.BlockCopy(bounds,0,b,BodySize,bounds.Length);b[BodySize+27]=0xff;Bin.W16(b,BodySize+28,accept);b[BodySize+30]=0xb7;for(int i=0;i<18;i++)b[hook+i]=1;b[hook]=0xff;Bin.W16(b,hook+1,entry);b[hook+17]=0xb7;}
   return b;
  }
  public static void VerifyRetail(byte[] rom){Bin.Require(PwadProjection.Matches(rom,RetailHook,native)&&PwadProjection.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,false,0xc818,0)),"Unmapped object producer graph.");}
 }
}