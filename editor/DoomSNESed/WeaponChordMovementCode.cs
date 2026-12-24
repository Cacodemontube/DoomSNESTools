using System;using System.Linq;
namespace DoomSNESed {
 // Grounded L+R freezes horizontal motion before strafe or yaw conversion.
 // Continue at _RLP5000 so use/fire and gravity still run.
 public static class WeaponChordMovementCode {
  public const int Hook=0x1c1,Return=0x81cb,Strafe=0x81da,Rotate=0x8228,Use=0x8296,Size=128;
  public static readonly byte[] Native={0x29,0x10,0xa1,0x20,0x71,9,7,1,0xf2,0,0x40,5,0x0c,1,0x29};
  // Mirror mode reverses both quarter-turn strafe constants. The movement
  // bridge covers the first one. Keep its exact bytes for disable and rebuild.
  internal static byte[] NativeFor(bool mirrored){
   if(!mirrored)return Native;
   byte[] original=(byte[])Native.Clone();original[10]=0xc0;return original;
  }
  public static byte[] Bridge(int address){Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Weapon modifier movement helper must fit bank5F.");return new byte[]{0x28,0x14,0xf0,(byte)address,(byte)(address>>8),0xa8,0x5f,0x3d,0x98,1,0x24,0x18,0x23,0x1f,1};}
  public static byte[] Build(int address,bool legacy=false,bool mirrored=false){
   Bin.Require(address>=0x1f0010&&address<=0x200000-Size,"Weapon modifier movement helper must fit bank5F.");var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Word(1,0x30);c.Emit(0xb9,0x71,0x3f,0x61);c.If(8,"native");c.Emit(0xa0,0,0x3e,0xa0,0xfa);
   if(legacy)c.Jump("rotate");
   else{
    // PlayerMouseX, MPPlayerObject->rloVX/rloVY. Do not retain momentum
    // from a previous strafe. Only the horizontal velocity words change.
    c.Emit(0x3e,0xa0,0xf9,0x3d,0xa1,0xc6,0xa0,16,0x11,0x51,0xa0,0,0x31,0xd1,0xd1,0x31);
    c.Word(0,Use);c.Jump("return");
   }
   c.Mark("native");c.Emit(0xa1,0x20,0xb9,0x71);c.If(9,"right");c.Word(2,mirrored?0xc000:0x4000);c.Jump("strafe");c.Mark("right");c.Emit(0xa1,0x10,0xb9,0x71);c.If(9,"rotate");c.Word(2,mirrored?0x4000:0xc000);
   c.Mark("strafe");c.Word(0,Strafe);c.Jump("return");c.Mark("rotate");c.Word(0,Rotate);c.Mark("return");c.Emit(0x20,0x13);c.Word(0,Return);c.Emit(0xa8,0,0x3d,0x98,1);
   Func<int,int> map;byte[] main=c.FinishCompacted(out map);Bin.Require(main.Length<=Size,"Weapon modifier movement code exceeds reservation.");var result=Enumerable.Repeat((byte)1,Size).ToArray();Buffer.BlockCopy(main,0,result,0,main.Length);return result;
  }
 }
}
