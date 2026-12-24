using System;using System.Linq;
namespace DoomSNESed {
 // Full-palette classifier. R1/R11 are disposable before native line
 // drawing/next-line setup; coordinates, R4/R6, ROMBR and R14 are preserved.
 public static class AutomapLineColorsCode {
  public const int Hook=0x6b01,Size=256,Settings=240;
  public static readonly byte[] Native={0xb6,0x3e,0x74,9,5,0xb6,0xa0,0xc2,5,0x1c,3,0x0c,3,0xa0,0xe1,5,0x15,0xb4,0x11,3,0x0c,5,0xa0,0x86,5,0x0d,0xeb,0,0x10,0x76,8,4,0x21,3,0x0c,0x0c,0xa0,0xf2,0xeb,0x0b,3,1,0xa0,6};
  static void Range(int p){Bin.Require(p>=0x1f0010&&p+Size<=0x200000,"Automap color helper must fit bank5F.");}
  public static byte[] Bridge(int p,int[] colors){Range(p);Validate(colors);byte[] b=(byte[])Native.Clone();byte[] jump={0x21,0xbb,0xf0,(byte)p,(byte)(p>>8),0xab,0x5f,0x3d,0x9b,1,1};Buffer.BlockCopy(jump,0,b,0,jump.Length);byte[] restore={0xb1,0xff,0x2d,0xeb,1};Buffer.BlockCopy(restore,0,b,0x6b10-Hook,restore.Length);b[0x6b0f-Hook]=(byte)colors[1];b[0x6b18-Hook]=(byte)colors[2];b[0x6b26-Hook]=(byte)colors[3];b[0x6b2c-Hook]=(byte)colors[4];return b;}
  static void Validate(int[] colors){Bin.Require(colors!=null&&colors.Length==5&&colors.All(v=>v>=0&&v<256),"Five native palette indices required: secret,wall,floor,ceiling,computer.");}
  public static byte[] Build(int p,int[] colors){
   Range(p);Validate(colors);var c=new AutomapSectorPolygonCode.Code(p&65535);
   c.Emit(0xb6,0x3e,0x74);c.If(8,"secret");c.Emit(0xb6,0x3e,0x71);c.If(8,"wall");c.Emit(0xb4,0x3e,0x71);c.If(8,"floor");c.Emit(0xab,0,0xb6,0x7b);c.If(8,"ceiling");c.Emit(0xb4,0x3e,0x72);c.If(8,"ceiling");c.Jump("skip");
   string[] labels={"secret","wall","floor","ceiling"};for(int i=0;i<labels.Length;i++){c.Mark(labels[i]);c.Emit(0xab,(byte)colors[i]);c.Jump("selected");}
   c.Mark("selected");c.Emit(0xb1,0xc1);c.If(9,"ready");c.Emit(0xab,(byte)colors[4]);c.Mark("ready");c.Emit(0x21,0xbb);c.Word(0,0xeb10);c.Emit(0xab,0,0x3d,0x9b,0x20);
   c.Mark("skip");c.Word(0,0xeb32);c.Emit(0xab,0,0x3d,0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=Settings,"Automap color classifier exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);byte[] data=c.Bytes.ToArray();Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("DSTAMC01"),0,data,Settings,8);for(int i=0;i<5;i++)data[Settings+8+i]=(byte)colors[i];return data;
  }
  public static int[] Read(byte[] b,int p){Range(p);Bin.Require(b!=null&&b.Length>=p+Size,"Color helper outside ROM.");int[] colors=Enumerable.Range(0,5).Select(i=>(int)b[p+Settings+8+i]).ToArray();Bin.Require(Bin.Matches(b,p,Build(p,colors)),"Unrecognized automap color classifier.");return colors;}
 }
}
