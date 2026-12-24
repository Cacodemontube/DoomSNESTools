using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Intercepts only the three gameplay message callers. HUD/map-name calls
 // to _RLText remain untouched. Existing counter checks/decrement stay native.
 public static class LineTextMessageCode {
  public const int Size=192;
  public static readonly int[] Hooks={0x6514,0x652f,0x655b},Returns={0xe520,0xe53c,0xe568};
  public static byte[] Original(int strip,bool mirrored=false){Bin.Require(strip>=0&&strip<3,"Unknown message strip.");var b=new List<byte>();if(strip==0)b.AddRange(new byte[]{0xa1,0});else b.AddRange(new byte[]{0xf1,0,0});b.AddRange(new byte[]{0xa2,0,0x3d,0xac,(byte)(13+(mirrored?2-strip:strip)),0x94,0xff,0x73,0xe5,1});return b.ToArray();}
  public static byte[] HookCode(int address,int strip){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Text message selector must fit bank5F.");byte[] b=new byte[Original(strip).Length];for(int i=0;i<b.Length;i++)b[i]=1;byte[] jump={0xf0,(byte)address,(byte)(address>>8),0xa8,0x5f,0x3d,0x98,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);return b;
  }
  public static byte[] Build(int address,int strip,int records,int count,int listBank,int drawEntry,bool recordPointer=false,bool mirrored=false){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size&&strip>=0&&strip<3&&records>=0&&records<0x200000&&count>=0&&count<=255&&(records&65535)+count*8<=65536&&listBank>=0x40&&listBank<=0x5f&&drawEntry>=0x1f0010&&drawEntry<0x200000,"Invalid message selection context.");
   var c=new List<byte>();var legacy=new List<int>();var finish=new List<int>();Action<int> p=n=>c.Add((byte)n);Action<int,int> w=(r,n)=>{p(0xf0+r);p(n);p(n>>8);};
   Action<int,List<int>> branch=(op,list)=>{p(op);list.Add(c.Count);p(0);p(1);};Action<List<int>> fix=list=>{foreach(int at in list){int d=c.Count-at-1;Bin.Require(d>=-128&&d<=127,"Message selector branch exceeds range.");c[at]=(byte)d;}};
   w(1,0xffff);foreach(int field in new[]{14,15}){p(0x3d);p(0xa0);p(field);p(0xb0);p(0x3f);p(0x61);branch(8,legacy);}
   p(0x3d);p(0xa0);p(13);p(0x20);p(0xb0);branch(9,finish);w(1,count+1);p(0xb0);p(0x3f);p(0x61);branch(0x0d,finish);
   p(0x3d);p(0xa0);p(13);p(0xe0);p(0x50);p(0x50);p(0x50);w(1,records+4);p(0x51);p(0x20);p(0x11);
   if(recordPointer){p(0x21);p(0x18);p(0xe8);p(0xe8);p(0xe8);p(0xe8);}
   p(0xa0);p(0x40+(records>>16));p(0x3f);p(0xdf);p(0x21);p(0x1e);p(0xef);p(0xde);p(0x11);p(0x3d);p(0xef);
   // R1 is the absolute directory pointer in listBank. Select this strip.
   int column=mirrored?2-strip:strip;w(0,column*2);p(0x21);p(0x50);p(0xa0);p(listBank);p(0x3f);p(0xdf);p(0x21);p(0x1e);p(0xef);p(0xde);p(0x19);p(0x3d);p(0xef);w(15,drawEntry);p(1);
   fix(finish);w(0,Returns[strip]);p(0xa8);p(0);p(0xb0);p(0x3d);p(0x98);p(1);
   fix(legacy);p(0xa1);p(0);p(0xa2);p(0);p(0x3d);p(0xac);p(13+column);w(11,Returns[strip]);w(0,0xe573);p(0xa8);p(0);p(0xb0);p(0x3d);p(0x98);p(1);
   Bin.Require(c.Count<=Size,"Message selector exceeds reservation.");while(c.Count<Size)p(1);return c.ToArray();
  }
 }
}
