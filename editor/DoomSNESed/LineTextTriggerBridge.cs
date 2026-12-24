using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Foundation only: allocation and the text action body are installed by a
 // separate owner. The normal route must reproduce the retail dispatcher.
 public static class LineTextTriggerBridge {
  public const int Hook=0x2bd9,HookSize=26,Return=0xabe5;
  public static readonly byte[] Original={0xef,0xde,0x14,0x3d,0xef,0x3e,0xa4,0xa6,0xa0,0x00,0x3f,0xdf,0xf1,0x03,0xad,0xb4,0x9e,0x50,0x1e,0x51,0xef,0xde,0x1f,0x3d,0xef,0x01};
  public static byte[] HookCode(int body){
   Bin.Require(body>=0x1f0010&&body<0x200000,"Text trigger bridge requires native bank5F.");
   // Spill R13 in MVType before the packed line type has been stored there.
   // R14 still points to Type/Tag in the source map bank. LJMP preserves ROMBR.
   return new byte[]{0x3e,0xad,0xa6,0xf0,(byte)body,(byte)(body>>8),0xad,0x5f,0xb0,0x3d,0x9d,1,
    0x3d,0xad,0xa6,0x3e,0xa4,0xa6,0xef,0xde,0x1f,0x3d,0xef,1,1,1};
  }
  public static byte[] Dispatch(int address,int action,int customEntry){
   Bin.Require(address>=0x1f0010&&address<0x1fffc0&&action>=99&&action<=255&&customEntry>=0x1f0010&&customEntry<0x200000,"Invalid private text dispatcher.");
   var c=new List<byte>();Action<int> p=n=>c.Add((byte)n);Action<int,int> w=(op,n)=>{p(op);p(n);p(n>>8);};
   // Read original map data before selecting a different ROM bank.
   p(0xef);p(0xde);p(0x14);p(0x3d);p(0xef);
   p(0xb4);p(0x9e);w(0xf1,action);p(0xb0);p(0x3f);p(0x61);
   p(8);int different=c.Count;p(0);p(1);
   w(0xf0,customEntry);p(0x20);p(0x1f);p(1);
   c[different]=(byte)(c.Count-different-1);
   // Repeat retail lookup arithmetic so flags/R0/R1/R14 agree exactly.
   p(0xa0);p(0);p(0x3f);p(0xdf);w(0xf1,0xad03);p(0xb4);p(0x9e);p(0x50);p(0x1e);p(0x51);
   // Back to bank0; return stub restores R13, stores MVType and executes
   // the original GETB / INC R14 / GETBH-to-PC sequence (including its NOP).
   w(0xf0,Return);p(0xad);p(0);p(0xb0);p(0x3d);p(0x9d);p(1);
   return c.ToArray();
  }
 }
}
