using System;
namespace DoomSNESed {
 // rlbsp.a: BSP traversal, sight-box checks and reverse area/segment lists.
 // Unregistered prototype; fixed source scratch pools have no export ownership claim.
 public static class RendererBspCode {
  public const int RetailHook=0x39fe,RetailPC=0xb9fe,Entry=0,AreaBase=0x9ac0,StackBase=0x7180;
  static readonly byte[] native=Convert.FromBase64String("+sCa+YBx8ES6OdnZPahAoF0/3z2gFAMDAwMDA1BQUPFUs7EeUO/eEj3v3u/eEz3v3u/eFT3v3u/eFz3voH49QD/fKwUMaz6rYfAyvKgAPZgBAii4Ci89oEEeWD2hRBzv3rs6Khva2u/evjra2j3vUaEOPls67CoI+VHp6aEBSbE62iAf2qA+uB5Q7949oRI9794hYBbv3iY9794hPZ8kHO/ePaQRPe/etGAW794mPe/ePZ8sZCE9YAo//MG6/di6/zq7vjkY797Z2fDUujnZKD3v/1C62enpHkne3v3yur05/Oa6/zu77xjv3tnZKD3v/1G6KOnpH0kBArv9GbsuPlr/Oru+ORjv3tnZ8BW7OdkoPe//ULrZ6ekeSaASLmD9Nbu9Ofwpu/87u+8Y797Z2Sg97/9Ruijp6R9JAe/ePqlcGT3v3j6tX+/ePqteGz3v3j6sYO/ePqhbGD3v3u/ePawSPqpdGj3v3rtsBiy5bAYQPaARP2gHMQE/agYyKQUvG/AiAD9oBgUBKAUjGj9qBgQB/wi8KgUXGD2gET9oBw8BP2oGBCsFBxkpFCsZJBsiFrkRbCE9nyQdIxa4YD2fLWQhPWALFyU9oRG6YRE9nyQdIha7bD2fJG09YQo9JRa5bBk9nyQdJxY9oBEoYCg9ny1kKT1oChO6YBo9nyQdJRa7bD2fJG09agsRPahbPalcPapdPatePa9gAT2oWz2pXD2qXT2rXj2vXwE=");
  static int Length(int op){return op>=0xf0?3:op>=0xa0&&op<=0xaf||op>=5&&op<=15?2:1;}
  public static byte[] Build(int pc,EngineRamLayout symbols,int nextPC,int nextBank){
   Bin.Require(symbols!=null&&pc>=0&&nextPC>=0&&nextPC<=65535&&nextBank>=0&&nextBank<=127,"Invalid BSP layout.");int bank=0x3a3a-RetailHook,address=symbols.Address("EMBSP")+2,delta=address>127?1:0;Func<int,int> moved=p=>p+(p>=bank+2?delta:0);Bin.Require(pc+native.Length+delta<=65536,"BSP graph crosses code bank.");var b=new byte[native.Length+delta];
   for(int p=0;p<native.Length;){int op=native[p],n=Length(op),at=moved(p);Bin.Require(p+n<=native.Length,"Partial BSP instruction.");Buffer.BlockCopy(native,p,b,at,n);if(p==bank){b[at]=(byte)(delta==0?0xa0:0xf0);if(delta==0)b[at+1]=(byte)address;else Bin.W16(b,at+1,address);}
    else if(op>=5&&op<=15){int target=p+2+(sbyte)native[p+1];Bin.Require(target>=0&&target<native.Length,"BSP branch escapes graph.");int d=moved(target)-at-2;Bin.Require(d>=-128&&d<=127,"BSP branch exceeds range.");b[at+1]=(byte)d;}
    else if(op>=0xf0){int target=Bin.U16(native,p+1)-RetailPC;if(target>=0&&target<native.Length)Bin.W16(b,at+1,pc+moved(target));}p+=n;
   }
   int[] refs={0x3a0a,0x3a11,0x3a44,0x3a54,0x3a59,0x3a8a,0x3aa0,0x3b3c,0x3b43,0x3b48,0x3b4f,0x3b54,0x3b5d,0x3b60,0x3b6f,0x3b97,0x3bc5,0x3be6,0x3c08,0x3c0b,0x3c0e,0x3c11,0x3c14,0x3c18,0x3c1b,0x3c1e,0x3c21,0x3c24};
   string[] names={"EMBSPR","ViewAngle","SLAreaPtr","EMAREAS","EMSEGS","ViewY","ViewX","BBBSPStack","BBOutSightCode","BBAreaPtrP","BBInSightCode","BBBSPPtr","ViewY","BBAreaPtr","ViewX","ViewX","ViewX","ViewX","BBBSPPtr","BBBSPStack","BBAreaPtr","BBAreaPtrP","BBInSightCode","BBBSPPtr","BBBSPStack","BBAreaPtr","BBAreaPtrP","BBOutSightCode"};for(int i=0;i<refs.Length;i++){int at=refs[i]-RetailHook;symbols.RemapWordInstruction(b,moved(at),EngineRamLayout.Retail,native[at]==0x3e,native[at+1]&15,names[i]);}
   // These operands are consumed by instructions in branch delay slots.
   int hidden=0x3af7-RetailHook;Bin.Require(Bin.U16(native,hidden)==0xbb02,"Unmapped shared BSP code literal.");Bin.W16(b,moved(hidden),pc+moved(0x3b02-RetailHook));
   int baseWord=0x3a83-RetailHook;Bin.Require(native[baseWord]==0xa0&&native[baseWord+1]==EngineRamLayout.Retail.ShortWord("EMBSP"),"Unmapped shared BSP base load.");b[moved(baseWord)+1]=symbols.ShortWord("EMBSP");
   int viewWord=0x3b7f-RetailHook;Bin.Require(native[viewWord]==0xf0&&Bin.U16(native,viewWord+1)==EngineRamLayout.Retail.Address("ViewX"),"Unmapped long BSP ViewX load.");Bin.W16(b,moved(viewWord)+1,symbols.Address("ViewX"));
   int next=moved(0x3a47-RetailHook);Bin.W16(b,next+1,nextPC);b[next+4]=(byte)nextBank;return b;
  }
  public static byte[] BuildAtAreaBase(int pc,EngineRamLayout symbols,int nextPC,int nextBank,int areaBase){Bin.Require(areaBase>=0x200&&areaBase<=0xfffe&&(areaBase&1)==0,"Invalid BSP area workspace.");byte[] b=Build(pc,symbols,nextPC,nextBank);Bin.Require(b[0]==0xfa&&Bin.U16(b,1)==AreaBase,"Unmapped BSP area-list initializer.");Bin.W16(b,1,areaBase);return b;}
  public static void VerifyRetail(byte[] rom){Bin.Require(Bin.Matches(rom,RetailHook,native)&&Bin.Matches(rom,RetailHook,Build(RetailPC,EngineRamLayout.Retail,0xbc32,0)),"Unmapped BSP graph.");}
 }
}