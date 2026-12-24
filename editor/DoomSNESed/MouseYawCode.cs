using System;using System.Linq;
namespace DoomSNESed {
 // Shared turning primitives. NativeMouseSettings coordinates CPU/GSU owners;
 // the packet occupies source-derived character padding after the HUD clock.
 public static class MouseYawCode {
  public const int Packet=MouseSharedRamLayout.Yaw,Helper=416,Size=512,MirrorWram=0x6800,InitWram=0x6900,ResetWram=0x6940;
  public static byte[] Build(int payload,int normal,int running,bool alwaysRun,bool runEnabled,bool circleEnabled,bool mirrored=false){
   var result=CircleStrafeProgramCode.Build(payload,normal,running,alwaysRun,runEnabled,circleEnabled,mirrored);int pc=payload&65535;byte[] restore=Bin.Slice(result,CircleStrafeProgramCode.Cleanup,9);var c=new AutomapSectorPolygonCode.Code(pc+Helper);c.Word(1,Packet);c.Emit(0x16,0x41,0x26,0xb6);c.If(9,"restore");c.Emit(CircleStrafeTurnCode.NativeRotation(mirrored));c.Mark("restore");c.Emit(restore);c.Finish();Bin.Require(Helper+c.Bytes.Count<=Size,"Mouse yaw overlaps the existing GSU turn allocation.");Buffer.BlockCopy(c.Bytes.ToArray(),0,result,Helper,c.Bytes.Count);var jump=new AutomapSectorPolygonCode.Code(pc+CircleStrafeProgramCode.Cleanup);jump.Word(15,pc+Helper);jump.Emit(1);Buffer.BlockCopy(jump.Bytes.ToArray(),0,result,CircleStrafeProgramCode.Cleanup,jump.Bytes.Count);return result;
  }
  // Called in the verified SNES-owns-SRAM transfer phase. Publish yaw before
  // the existing FPS transfer and optionally preserve the existing HUD mirror.
  public static byte[] Mirror(bool hud){var c=new TitleMenuInputCode.Code(MirrorWram);c.Emit(0x08,0xc2,0x20,0x48);c.Word(0xad,MouseMotionCode.Output+2);c.Emit(0x8f,(byte)(Packet&255),(byte)(Packet>>8),0x70,0x68,0x28);if(hud)c.Emit(0x22,0xc0,0x60,0x7e);else c.Emit(GameplayHudLayout.MirrorNative);c.Emit(0x6b);c.Finish();return c.Bytes.ToArray();}
  public static byte[] Initialize(){var c=new TitleMenuInputCode.Code(InitWram);c.Emit(0x08,0xc2,0x20,0x48);c.Word(0x9c,MousePortReaderCode.State);c.Word(0xa9,255);c.Word(0x8d,MousePortReaderCode.State+2);c.Word(0x9c,MousePortReaderCode.State+4);for(int i=0;i<6;i+=2)c.Word(0x9c,MouseMotionCode.Output+i);c.Emit(0x68,0x28,0x6b);c.Finish();Bin.Require(c.Bytes.Count<=64,"Mouse initialization exceeds its WRAM slot.");return c.Bytes.ToArray();}
  public static byte[] Reset(bool hud){var c=new TitleMenuInputCode.Code(ResetWram);c.Emit(0x22,0x00,0x69,0x7e);if(hud)c.Emit(0x22,0x80,0x60,0x7e);else c.Emit(GameplayHudLayout.ResetNative);c.Emit(0x6b);c.Finish();return c.Bytes.ToArray();}
 }
}
