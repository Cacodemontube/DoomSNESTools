using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class AutomapEnemiesCode {
  public const int Hook=0x6d2e,Size=160;
  public static readonly byte[] Native={0xa0,0x4a,0x3f,0xdf,0x3d,0xa1,0x3c,0x3d,0xa0,0xbc,0xe0,5,0xc8,0x90,0x41,0xd1,0xd0,9,0xfb,0xd1};
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Automap enemy branch exceeds range.");c[p+1]=(byte)d;}
  static void Return(List<byte> c,int pc){c.AddRange(new byte[]{0xf0,(byte)pc,(byte)(pc>>8),0xa8,0,0x3d,0x98,1});}
  public static byte[] Bridge(int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Automap helper must fit bank5f.");var b=Enumerable.Repeat((byte)1,20).ToArray();byte[] jump={0xf0,(byte)p,(byte)(p>>8),0xa8,0x5f,0x3d,0x98,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);b[17]=0x20;b[18]=0xb4;return b;}
  public static byte[] Build(int color,bool enabled){Bin.Require(color>=0&&color<=255,"Invalid enemy arrow color.");var c=new List<byte>{0xa0,(byte)(enabled?1:0),0x20,0xb0};int off=Branch(c,9);int loop=c.Count;
   c.AddRange(new byte[]{0x3d,0xa0,0xbc,0x20,0xb0});int empty=Branch(c,9);c.AddRange(new byte[]{0xe0,0x90,0x3d,0xa1,0x3c});int search=c.Count;
   // Retail initializes exactly100 entries at70b6. Bound holes even if the
   // count is inconsistent, so drawing never walks beyond the native list.
   c.AddRange(new byte[]{0xf3,0x7e,0x71,0xb1,0x3f,0x63});int bound=Branch(c,6);c.AddRange(new byte[]{0x41,0xd1,0xd1,0xd0});int hole=Branch(c,9);Target(c,hole,search);
   c.AddRange(new byte[]{0x3e,0xa1,0x3c,0x24,0xb0,0x3e,0x55,0x3d,0x40,0xa3,6,0x3f,0x63});int notEnemy=Branch(c,7);c.AddRange(new byte[]{0xa3,15,0x3f,0x63});int projectile=Branch(c,6);
   c.AddRange(new byte[]{0xa3,32,0x23,0x54,0x43,0x20,0xb0});int dead=Branch(c,11),zero=Branch(c,9);
   c.AddRange(new byte[]{0xa0,(byte)color,0x4e,0xa0,0x4a,0x3f,0xdf});Return(c,0xed3f);int skip=c.Count;int again=Branch(c,5);Target(c,again,loop);foreach(int p in new[]{notEnemy,projectile,dead,zero})Target(c,p,skip);
   int done=c.Count;Return(c,0xed03);foreach(int p in new[]{off,empty,bound})Target(c,p,done);Bin.Require(c.Count<=156,"Automap helper exceeds allocation.");while(c.Count<Size)c.Add(1);byte[] bytes=c.ToArray();Bin.W16(bytes,156,color);Bin.W16(bytes,158,enabled?1:0);return bytes;
  }
  public static int[] Read(byte[] b,int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Automap helper outside native bank.");int color=Bin.U16(b,p+156),enabled=Bin.U16(b,p+158);Bin.Require(enabled<=1&&Bin.Matches(b,p,Build(color,enabled!=0)),"Unknown automap enemy helper.");return new[]{color,enabled};}
 }
}
