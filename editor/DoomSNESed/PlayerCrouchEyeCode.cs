using System;
namespace DoomSNESed {
 // Development aggregate: update state before the native eye-step calculation.
 // Collision/ceiling hooks and production ownership remain separate.
 public static class PlayerCrouchEyeCode {
  public const int Hook=0x361,Eye=0x38a,Size=1024,Frame=128;
  public static readonly byte[] Native={0x3d,0xa0,0xf8,0x3e,0xa0,0x15,0xa6,6};
  public static byte[] Bridge(int payload){Bin.Require(payload>=0x1e0010&&payload+Size<=0x1f0000,"Crouch eye code must fit bank5E.");return new byte[]{0xf0,(byte)payload,(byte)(payload>>8),0xa8,0x5e,0x3d,0x98,1};}
  public static byte[] Build(int payload){Bridge(payload);int address=payload&65535;var c=new AutomapSectorPolygonCode.Code(address);c.Call("frame","afterFrame");c.Emit(Native);c.Word(0,0x8369);c.Emit(0xa8,0,0x3d,0x98,1);while(c.Bytes.Count<Frame)c.Emit(1);c.Mark("frame");c.Emit(PlayerCrouchFrameCode.Build(address+Frame));while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();}
  public static void InstallPrototype(byte[] bytes,int payload){
   Bin.Require(!RomLayout.SourceBuilt(bytes)&&Bin.Matches(bytes,Hook,Native)&&Bin.Matches(bytes,Eye,new byte[]{0xa1,42})&&Bin.Matches(bytes,Hook+8,new byte[]{0x3d,0xa0,4,0x3d,0x9f}),"Unsupported native eye update ABI.");byte[] data=Build(payload);Buffer.BlockCopy(data,0,bytes,payload,data.Length);Buffer.BlockCopy(Bridge(payload),0,bytes,Hook,Native.Length);bytes[Eye]=0x21;bytes[Eye+1]=0xb7;
  }
 }
}
