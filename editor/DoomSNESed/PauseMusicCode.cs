using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 // CPU helper under development. Menu toggle keeps its native variable and
 // artwork path; only the music setting issues an immediate driver command.
 public static class PauseMusicCode {
  public const int Size=96,EnterCommand=0x1fa44a,ExitCommand=0x1fa65a,Toggle=0x1fa755;
  public static readonly byte[] NativeToggle={0xc8,0xc8,0xb7,0x82,0x85,0,0xb2,0,0x49,0xff,0xff,0x92,0};
  public static readonly byte[] DriverCall={0x22,0x4e,0x51,0x7e};
  public static byte[] Bridge(int payload){Bin.Require(payload>=0x1f0010&&payload+Size<=0x200000,"Pause music helper must fit CPU bank5F.");var bytes=Enumerable.Repeat((byte)0xea,NativeToggle.Length).ToArray();bytes[0]=0x20;bytes[1]=(byte)payload;bytes[2]=(byte)(payload>>8);return bytes;}
  public static byte[] Build(bool enabled=true){
   if(!enabled){var inactive=Enumerable.Repeat((byte)0xea,Size).ToArray();Buffer.BlockCopy(NativeToggle,0,inactive,0,NativeToggle.Length);inactive[NativeToggle.Length]=0x60;Bin.W16(inactive,94,0);return inactive;}
   var c=new List<byte>(NativeToggle);c.AddRange(new byte[]{0xda,0x5a,0xa5,0,0xc9,0x34,7,0xd0,0});int notMusic=c.Count-1;
   c.AddRange(new byte[]{0xb2,0,0xf0,0});int off=c.Count-1;
   c.AddRange(new byte[]{0xa9,6,0,0xac,0xbf,6,0x80,0});int send=c.Count-1;
   c[off]=(byte)(c.Count-off-1);c.AddRange(new byte[]{0xa9,26,0,0xa0,0,0});
   c[send]=(byte)(c.Count-send-1);c.AddRange(DriverCall);c[notMusic]=(byte)(c.Count-notMusic-1);c.AddRange(new byte[]{0x7a,0xfa,0x60});
   Bin.Require(c.Count<=94,"Pause music helper exceeds allocation.");while(c.Count<Size)c.Add(0xea);var result=c.ToArray();Bin.W16(result,94,1);return result;
  }
  public static bool Read(byte[] bytes,int payload){Bridge(payload);int enabled=Bin.U16(bytes,payload+94);Bin.Require(enabled<=1&&Bin.Matches(bytes,payload,Build(enabled!=0)),"Unrecognized pause-music helper.");return enabled!=0;}
  public static byte[] Command(bool enabled){return enabled?Enumerable.Repeat((byte)0xea,4).ToArray():(byte[])DriverCall.Clone();}
  public static bool Live(byte[] bytes,int payload){bool enabled=Read(bytes,payload);return Bin.Matches(bytes,Toggle,Bridge(payload))&&Bin.Matches(bytes,EnterCommand,Command(enabled))&&Bin.Matches(bytes,ExitCommand,Command(enabled));}
 }
}
