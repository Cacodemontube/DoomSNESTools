using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Unified miscellaneous entry: late weapon composition runs independently
 // of the message timer. The counter then follows retail A/B/C semantics.
 // Installation requires coordinated ownership of the wider native hooks.
 public static class LineTextMiscCode {
  public const int Size=128,AfterWeapon=32,ReturnSize=64;
  public static byte[] Build(int address,int strip,int weaponEntry,int selectorEntry,int overlayMode){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size&&strip>=0&&strip<3&&weaponEntry>=0x1f0010&&weaponEntry<0x200000&&selectorEntry>=0x1f0010&&selectorEntry<0x200000&&overlayMode>=0&&overlayMode<=3,"Invalid text miscellaneous entry.");
   var c=new List<byte>();Action<int> p=n=>c.Add((byte)n);Action<int,int> w=(r,n)=>{p(0xf0+r);p(n);p(n>>8);};
   // The high-detail renderer enters these labels directly after restoring
   // the retail short page. Publish this actual strip for the shared weapon
   // return and HUD instead of trusting the restored previous continuation.
   w(0,new[]{0xe50d,0xe528,0xe549}[strip]);p(0x3e);p(0xa0);p(9);
   if(overlayMode!=2){p(0x3d);p(0xa0);p(0xf3);p(0x20);p(0xb0);p(8);p(AfterWeapon-c.Count-1);p(1);w(15,weaponEntry);p(1);}else{w(15,address+AfterWeapon);p(1);}
   while(c.Count<AfterWeapon)p(1);
   p(0x3d);p(0xa0);p(0x10);p(0xe0);p(0x0b);int noMessage=c.Count;p(0);p(1);p(0xd0);
   if(strip==2){p(0x3d);p(0xa2);p(0xf7);p(0x62);p(0x0a);p(2);p(1);p(0x60);p(0x3e);p(0xa0);p(0x10);}
   w(15,selectorEntry);p(1);c[noMessage]=(byte)(c.Count-noMessage-1);
   w(0,LineTextMessageCode.Returns[strip]);p(0xa8);p(0);p(0xb0);p(0x3d);p(0x98);p(1);
   Bin.Require(c.Count<=Size,"Text miscellaneous entry exceeds reservation.");while(c.Count<Size)p(1);return c.ToArray();
  }
  public static byte[] ReturnCode(int address,int[] entries){
   Bin.Require(address>=0x1f0010&&address<=0x200000-ReturnSize&&entries!=null&&entries.Length==3&&Array.TrueForAll(entries,v=>v>=0x1f0010&&v<0x200000),"Invalid late weapon return table.");
   var c=new List<byte>();Action<int> p=n=>c.Add((byte)n);Action<int,int> w=(r,n)=>{p(0xf0+r);p(n);p(n>>8);};var branches=new List<int>();
   p(0x3d);p(0xa0);p(9);foreach(int pc in new[]{0xe528,0xe549}){w(8,pc);p(0xb0);p(0x3f);p(0x68);p(9);branches.Add(c.Count);p(0);p(1);}
   w(15,entries[0]+AfterWeapon);p(1);for(int i=1;i<3;i++){c[branches[i-1]]=(byte)(c.Count-branches[i-1]-1);w(15,entries[i]+AfterWeapon);p(1);}
   Bin.Require(c.Count<=ReturnSize,"Text weapon return table exceeds reservation.");while(c.Count<ReturnSize)p(1);return c.ToArray();
  }
 }
}
