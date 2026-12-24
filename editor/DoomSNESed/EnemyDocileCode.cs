using System;using System.Linq;
namespace DoomSNESed {
 // Native docile state routing in verified, relocated velocity storage.
 public static class EnemyDocileCode {
  public const int Offset=96,Size=144,TargetHook=0xf10,SleepHook=0xf42,Address=0x8000+EnemyLedges.Start+Offset,SleepEntry=6;
  public static readonly byte[] Native={0xa0,34,0x5c,0x40};
  public static byte[] Bridge(bool sleep){int p=Address+(sleep?SleepEntry:0);return new byte[]{0xff,(byte)p,(byte)(p>>8),1};}
  public static void VerifyHooks(byte[] rom,int mask){Bin.Require(Bin.Matches(rom,TargetHook,mask!=0?Bridge(false):Native)&&Bin.Matches(rom,SleepHook,mask!=0?Bridge(true):Native)&&Bin.Matches(rom,0xf14,new byte[]{0x20,0xb0,9,13,0xb4,0x3e,0x73,8,8,1,0xa1,15})&&Bin.Matches(rom,0xf46,new byte[]{0xe0,10,7,0x2e,0x3e,0x54,0xa6,90,0x9b,0x60,0xa6,70}),"Native docile target/sleep context differs from mapped source.");}
  public static byte[] Build(int mask){
   Bin.Require(mask>=0&&mask<=511,"Docile enemy mask must be0..511.");var c=new AutomapSectorPolygonCode.Code(Address);
   c.Emit(0xa3,0);c.Jump("classify");c.Emit(0xa3,1);c.Jump("classify");
   c.Mark("classify");c.Emit(0xa0,5,0x5c,0x3d,0x40,0xa1,6,0x61);c.If(11,"native");c.Emit(0xa1,9,0x3f,0x61);c.If(6,"native");
   c.Emit(0x21,0xb0);c.Word(2,mask);
   c.Mark("shift");c.Emit(0x21,0xb1);c.If(9,"bit");c.Emit(0x22,3,0xe1);c.Jump("shift");
   c.Mark("bit");c.Emit(0xb2,0x3e,0x71);c.If(9,"native");c.Emit(0x23,0xb3);c.If(8,"wake");
   // Do not queue a target. Native no-target movement redirects at walls and
   // cannot enter an attack; use a distance above the native stand-off limit.
   c.Emit(0xa1,34,0x21,0x5c,0xa0,0,0x31,0xd1,0xd1);c.Word(0,32767);c.Emit(0x31,0xa0,1,0x9b,1);
   c.Mark("wake");c.Word(15,0x8f50);c.Emit(1);
   c.Mark("native");c.Emit(0x23,0xb3);c.If(8,"nativeSleep");c.Emit(Native);c.Word(15,0x8000+TargetHook+4);c.Emit(1);
   c.Mark("nativeSleep");c.Emit(Native);c.Word(15,0x8000+SleepHook+4);c.Emit(1);c.Finish();
   Bin.Require(c.Bytes.Count<=Size,"Docile code overlaps owned metadata.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
