using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // rlplayer2.a grounded friction; R2 points at VX. R1/R0 are dead on return.
 public static class PlayerCoastingCode {
  public const int Hook=0x418,Size=96;
  public static byte[] Bridge(int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Coasting helper must fit bank5f.");return new byte[]{0x21,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5f,0x3d,0x98,1,1,0x28,0xb1,1};}
  public static byte[] Build(int moving,int coasting,bool separate){Bin.Require(moving>=0&&moving<=32767&&coasting>=0&&coasting<=32767,"Invalid friction coefficient.");var c=new List<byte>{0x28,0xb1,0xf6,(byte)moving,(byte)(moving>>8)};
   // Dead players coast; forward/back input moves, horizontal input only moves
   // with a native strafe button. Turning alone must not select moving friction.
   c.AddRange(new byte[]{0x3d,0xa0,0x16,0x20,0xb0,8,0,1});int dead=10;
   c.AddRange(new byte[]{0x3d,0xa0,0xfa,0x20,0xb0,8,0,1});int forward=18;
   c.AddRange(new byte[]{0x3d,0xa0,0xf8,0xf1,0x30,0,0x71,9,0,1});int noStrafe=28;
   c.AddRange(new byte[]{0x3d,0xa0,0xf9,0x20,0xb0,8,0,1});int strafe=36;
   int stop=c.Count;c.AddRange(new byte[]{0xf6,(byte)(separate?coasting:moving),(byte)((separate?coasting:moving)>>8)});int body=c.Count;
   foreach(int p in new[]{dead,noStrafe})c[p+1]=(byte)(stop-p-2);foreach(int p in new[]{forward,strafe})c[p+1]=(byte)(body-p-2);
   c.AddRange(new byte[]{0x11,0x42,0xd2,0xd2,0x42,0x9f,4,0x90,0xb1,0x9f,4,0xe2,0xe2,0x32,0x21,0xb8,0xf0,0x23,0x84,0xa8,0,0x3d,0x98,1});
   while(c.Count<Size)c.Add(1);Bin.Require(c.Count==Size,"Coasting helper exceeds allocation.");byte[] b=c.ToArray();Bin.W16(b,90,moving);Bin.W16(b,92,coasting);Bin.W16(b,94,separate?1:0);return b;
  }
  public static int[] Read(byte[] b,int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Coasting helper outside bank5f.");int moving=Bin.U16(b,p+90),coasting=Bin.U16(b,p+92),separate=Bin.U16(b,p+94);Bin.Require(separate<=1&&Bin.Matches(b,p,Build(moving,coasting,separate!=0)),"Unrecognized coasting helper.");return new[]{moving,coasting,separate};}
 }
}
