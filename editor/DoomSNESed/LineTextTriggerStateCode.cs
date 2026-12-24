using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Eight-byte ROM records: duration (native VBlanks), flags (bit0 once),
 // reserved, renderer record offset (word), reserved (word). IDs are 1-based.
 // State reuses MsgDataA/B/C/Count; B=C=FFFF marks a custom message. This
 // routine must never be installed without the corresponding renderer hooks.
 public static class LineTextTriggerStateCode {
  public const int RecordBytes=8,Resume=0xab08,Size=160;
  public static byte[] Build(int address,int records,int count,bool enabled){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size&&records>=0&&records<0x200000&&count>=0&&count<=255&&(records&65535)+count*RecordBytes<=65536,"Text trigger state exceeds its native ROM bank.");
   var c=new List<byte>();var exits=new List<int>();Action<int> p=n=>c.Add((byte)n);Action<int,int> w=(r,n)=>{p(0xf0+r);p(n);p(n>>8);};
   Action<int> leave=op=>{p(op);exits.Add(c.Count);p(0);p(1);};
   if(enabled&&count>0){
    // Only the player can display text: an enemy crossing the same line must
    // not consume its one-shot flag or replace the player's current message.
    p(0x3d);p(0xa0);p(0x8e);p(0x3d);p(0xa1);p(0xc6);p(0xb0);p(0x3f);p(0x61);leave(8);
    p(0xb4);p(0xc0);p(0x20);p(0xb0);leave(9); // HIB; tag0 is unbound.
    w(1,count+1);p(0xb0);p(0x3f);p(0x61);leave(0x0d); // unsigned tag >= count+1
    p(0xb4);p(0xc0);p(0xe0);p(0x50);p(0x50);p(0x50);w(1,records);p(0x51);p(0x20);p(0x11);
    p(0xa0);p(0x40+(records>>16));p(0x3f);p(0xdf);p(0x21);p(0x1e);
    p(0xef);p(0xde);p(0x11);p(0x3d);p(0xef);p(0x20);p(0xb1);leave(9);
    p(0x3e);p(0xa1);p(0x10); // MsgCount
    p(0xde);p(0xef);p(0x3e);p(0x71); // once flag
    p(9);int repeat=c.Count;p(0);p(1);
    p(0x3d);p(0x43);p(0x3e);p(0xc4);p(0x3d);p(0x33); // LDB(R3), OR #4, STB(R3)
    c[repeat]=(byte)(c.Count-repeat-1);
    p(0xb4);p(0xc0);p(0x3e);p(0xa0);p(0x0d); // MsgDataA = tag
    w(0,0xffff);p(0x3e);p(0xa0);p(0x0e);p(0x3e);p(0xa0);p(0x0f);
   }
   int finish=c.Count;foreach(int at in exits){int d=finish-at-1;Bin.Require(d<=127,"Text trigger branch exceeds range.");c[at]=(byte)d;}
   p(0x3e);p(0xa4);p(0xa6); // restore authoritative packed type/tag in MVType
   w(0,Resume);p(0xad);p(0);p(0xb0);p(0x3d);p(0x9d);p(1);
   Bin.Require(c.Count<=Size,"Text trigger state exceeds reservation.");while(c.Count<Size)p(1);return c.ToArray();
  }
 }
}


