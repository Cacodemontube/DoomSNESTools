using System;using System.Collections.Generic;using System.Linq;using System.Text;
namespace DoomSNESed {
 public static class AutomapOverlayCode {
  public const int Hook=0x63f7,Size=96;
  public static readonly byte[] Native={0x3d,0xa0,9,0xa8,0,0x3d,0x98,1,2};
  public static byte[] Bridge(int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Automap overlay helper must fit bank5f.");return new byte[]{0xf0,(byte)p,(byte)(p>>8),0xa8,0x5f,0x3d,0x98,1,2};}
  static int Branch(List<byte> c,int op){int p=c.Count;c.AddRange(new byte[]{(byte)op,0,1});return p;}
  static void Target(List<byte> c,int p,int target){int d=target-p-2;Bin.Require(d>=-128&&d<=127,"Automap overlay branch exceeds range.");c[p+1]=(byte)d;}
  public static byte[] Build(bool enabled){return Build(enabled?1:0);}
  public static byte[] Build(int mode){Bin.Require(mode>=0&&mode<=3,"Invalid automap overlay mode.");bool enabled=mode!=0;var c=new List<byte>{0xa0,(byte)(enabled?1:0),0x20,0xb0};int off=Branch(c,9);c.AddRange(new byte[]{0x3d,0xa0,0xf3});if(mode==3)c.Add(0xe0);c.AddRange(new byte[]{0x20,0xb0});int noMap=Branch(c,mode==3?8:9);c.AddRange(new byte[]{0x3d,0xa0,9,0xf1,0x49,0xe5,0x3f,0x61});int third=Branch(c,9);c.AddRange(new byte[]{0xf1,0x28,0xe5,0x3f,0x61});int second=Branch(c,9);c.AddRange(new byte[]{0xf0,0xd7,0xe9});int firstReturn=Branch(c,5);Target(c,third,c.Count);c.AddRange(new byte[]{0xf0,0xc5,0xe9});int thirdReturn=Branch(c,5);Target(c,second,c.Count);c.AddRange(new byte[]{0xf0,0xce,0xe9});int secondReturn=Branch(c,5);int native=c.Count;c.AddRange(new byte[]{0x3d,0xa0,9});Target(c,off,native);Target(c,noMap,native);int finish=c.Count;foreach(int p in new[]{firstReturn,thirdReturn,secondReturn})Target(c,p,finish);c.AddRange(new byte[]{0xa8,0,0x3d,0x98,1});Bin.Require(c.Count<=94,"Automap overlay helper exceeds allocation.");while(c.Count<Size)c.Add(1);byte[] b=c.ToArray();if(mode==2){b[7]=0xf0;b[8]=1;b[9]=0;}Bin.W16(b,94,mode);return mode==3?b.Concat(AutomapCycleCode.Build()).ToArray():b;}
  public static bool Read(byte[] b,int p){return ReadMode(b,p)!=0;}
  public static int ReadMode(byte[] b,int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Automap overlay payload outside native bank.");int enabled=Bin.U16(b,p+94);Bin.Require(enabled<=3&&p<=0x200000-Build(enabled).Length&&Bin.Matches(b,p,Build(enabled)),"Unknown automap overlay helper.");return enabled;}
  public static byte[] Clear(int color){Bin.Require(color>=0&&color<=255,"Invalid retained automap background.");var b=Enumerable.Repeat((byte)1,119).ToArray();byte[] code={0x3d,0x4c,0xa0,1,0x3d,0x4e,0xff,0x60,0xea,1};Buffer.BlockCopy(code,0,b,0,code.Length);Buffer.BlockCopy(Encoding.ASCII.GetBytes("DSTAMO01"),0,b,107,8);b[115]=(byte)color;b[116]=1;b[117]=b[118]=0;return b;}
 }
}

