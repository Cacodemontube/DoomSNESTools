using System;using System.Linq;
namespace DoomSNESed {
 // Native queue selector backing friendly Plasma attacks and internal native
 // template remapping. Enemy BFG blast handling is not exposed by the UI.
 public static class EnemyProjectileQueueCode {
  public const int Hook=0x1a10,Size=1024,Settings=928,Table=944;
  public static readonly int[] Carriers={0xdb26,0xdb41,0xdb5c,0xdb77};
  public static readonly int[] Projectiles={0xdb26,0xdb41,0xdb5c,0xdb77,0xdb92,0xdbad};
  public static readonly byte[] Native={0x3d,0xa4,0xbe,0x34,0xd4,0xd4,0xbc,0x34,0xd4,0xd4,0xb1,0x34,0xd4,0xd4,0x3e,0xa4,0xbe,0xff,0x91,0x99,0xdb,0,0,0,0,0,0,0,0,0,0,0};
  static void Range(int p){Bin.Require(p>=0x1f0010&&p<=0x200000-Size,"Enemy projectile selector must fit GSU bank5F.");}
  public static byte[] Bridge(int p){Range(p);return new byte[]{0x3d,0xa4,0xbe,0xb8,0x34,0xd4,0xd4,0xbe,0x34,0xd4,0xd4,0xb1,0x34,0x2e,0xb0,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5f,0x3d,0x98,1,0xb4,0x3d,0xa4,0xbe,0xff,0x91,0x99,0xdb,1};}
  public static byte[] Build(int p,int[,] choices){
   Range(p);Bin.Require(choices!=null&&choices.GetLength(0)==9&&choices.GetLength(1)==4,"Nine enemy rows and four native projectile carriers required.");foreach(int value in choices)Bin.Require(value==0||Projectiles.Contains(value),"Unknown native enemy projectile definition.");
   var c=new AutomapSectorPolygonCode.Code(p&65535);
   // The bridge saves R8/R14/R1 in the six bytes that native queueing is about
   // to overwrite, and retains the original definition in R14. No global scratch
   // or ROMBR changes are needed; mapping uses immediate constants.
   c.Emit(0xa1,5,0xbc,0x11,0x51,0x3d,0x10,0x41);
   for(int enemy=0;enemy<9;enemy++){
    if(Enumerable.Range(0,4).All(i=>choices[enemy,i]==0))continue;
    c.Emit(0xa1,(byte)(enemy+6),0xb0,0x3f,0x61);c.If(8,"species"+enemy);
    for(int carrier=0;carrier<4;carrier++){if(choices[enemy,carrier]==0)continue;c.Word(1,Carriers[carrier]);c.Emit(0xbe,0x3f,0x61);c.If(8,"carrier"+enemy+"_"+carrier);c.Word(14,choices[enemy,carrier]);c.Jump("restore");c.Mark("carrier"+enemy+"_"+carrier);}
    c.Jump("restore");c.Mark("species"+enemy);
   }
   c.Mark("restore");c.Emit(0x11,0x44,0xe4,0xe4,0x18,0x44,0xe4,0xe4,0x10,0x44);
   c.Emit(0xbe,0x34,0xd4,0xd4,0xbc,0x34,0xd4,0xd4,0xb1,0x34,0xd4,0xd4,0x3e,0xa4,0xbe,0x2e,0xb8,0x24,0xb0);
   c.Word(0,0x9a27);c.Emit(0xa8,0,0x3d,0x98,0x28);c.Finish();Bin.Require(c.Bytes.Count<=Settings,"Enemy projectile selector exceeds code allocation.");while(c.Bytes.Count<Size)c.Emit(1);byte[] data=c.Bytes.ToArray();Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("DSTEMP01"),0,data,Settings,8);Bin.W16(data,Settings+8,1);for(int e=0;e<9;e++)for(int i=0;i<4;i++)Bin.W16(data,Table+(e*4+i)*2,choices[e,i]);return data;
  }
  public static int[,] Read(byte[] b,int p){Range(p);Bin.Require(b!=null&&b.Length>=p+Size,"Enemy selector outside ROM.");var choices=new int[9,4];for(int e=0;e<9;e++)for(int i=0;i<4;i++)choices[e,i]=Bin.U16(b,p+Table+(e*4+i)*2);Bin.Require(Bin.Matches(b,p,Build(p,choices)),"Enemy projectile selector differs from verified code.");return choices;}
 }
}
