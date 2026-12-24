using System;
namespace DoomSNESed {
 // Private WRAM composition. Poll collects each native mouse packet; frame
 // publication consumes the accumulated motion exactly once while CPU owns SRAM.
 public static class NativeLookLifecycleCode {
  public const int AccumulateWram=0x6a00,PadWram=0x6b00,SampleWram=0x6b80,PublishWram=0x6c00,InitializeWram=0x6cc0,FrameWram=0x6d40,TableWram=0x6e00;
  public const int Pitch=0xd6,Horizon=0xd8,SlopeIndex=0xda,Delta=0xdc,Accumulated=0xde,Zero=0xe0,Flags=0x2b,Phase=0x2d;
  static void Begin(TitleMenuInputCode.Code c){c.Emit(0x08,0xc2,0x20,0x48,0xd8);}
  static byte[] End(TitleMenuInputCode.Code c,int maximum){c.Emit(0x68,0x28,0x6b);c.Finish();Bin.Require(c.Bytes.Count<=maximum,"Native look lifecycle helper exceeds its WRAM slot.");return c.Bytes.ToArray();}
  static void Running(TitleMenuInputCode.Code c,string stopped){c.Word(0xad,Flags);c.Word(0x89,0x4000);c.If(0xf0,stopped);c.Word(0xad,Phase);c.Word(0x29,255);c.Word(0xc9,8);c.If(0xf0,stopped);}
  public static byte[] Accumulate(bool mouseLook,bool runLook,bool invert,bool shortBranches=false){var c=new TitleMenuInputCode.Code(AccumulateWram);Begin(c);Action<byte,string> branch=shortBranches?(Action<byte,string>)c.ShortIf:c.If;Running(c,"clear");
   if(!mouseLook){if(runLook){c.Word(0xad,0x6b1);c.Word(0x89,0x8000);branch(0xf0,"done");}else c.Jump("clear");}
   c.Word(0xad,MouseMotionCode.Output+4);for(int i=0;i<7;i++){c.Word(0xc9,0x8000);c.Emit(0x6a);}if(invert){c.Word(0x49,65535);c.Emit(0x1a);}c.Emit(0x18);c.Word(0x6d,Accumulated);branch(0x50,"save");branch(0x30,"positive");c.Word(0xa9,0x8000);c.Jump("save");c.Mark("positive");c.Word(0xa9,0x7fff);c.Mark("save");c.Word(0x8d,Accumulated);c.Jump("done");c.Mark("clear");c.Word(0x9c,Accumulated);c.Mark("done");return End(c,128);
  }
  public static byte[] Initialize(){return Initialize(false);}
  public static byte[] Initialize(bool highContext){var c=new TitleMenuInputCode.Code(InitializeWram);Begin(c);foreach(int p in new[]{Pitch,Delta,Accumulated,Zero})c.Word(0x9c,p);c.Word(0xa9,71);c.Word(0x8d,Horizon);c.Word(0xa9,84);c.Word(0x8d,SlopeIndex);if(highContext){c.Word(0xa9,1);c.Word(0x8d,Zero);}return End(c,64);}
  public static byte[] Pad(bool runLook){var b=NativeLookControlsCode.Collect(PadWram,0x6b1,Zero,0x6f2,Delta,false,runLook,false);Bin.Require(b.Length<=128,"Native look pad collector overlaps its sampler.");return b;}
  public static byte[] Sample(){var b=NativeLookInputCode.BuildQuarter(SampleWram,Pitch,Delta,Horizon,SlopeIndex);Bin.Require(b.Length<=128,"Native look sampler overlaps publication code.");return b;}
  public static byte[] Publish(){return NativeLookPublicationCode.Build(PublishWram,Horizon,SlopeIndex,0x1fa,0x200,0x7e0000+TableWram);}
  public static byte[] Frame(){return Frame(false);}
  public static byte[] Frame(bool highContext){return Frame(highContext,false);}
  public static byte[] Frame(bool highContext,bool phasePublication,bool shortBranches=false){var c=new TitleMenuInputCode.Code(FrameWram);Begin(c);Action<byte,string> branch=shortBranches?(Action<byte,string>)c.ShortIf:c.If;if(highContext){c.Word(0xad,Zero);branch(0xf0,"context-ready");c.Word(0xa9,0);c.Emit(0x8f,0xfe,1,0x70);c.Word(0x9c,Zero);c.Mark("context-ready");}Running(c,"publish");if(highContext){c.Emit(0xaf,0xfe,1,0x70);c.Word(0x29,1);branch(0xf0,"native-dead");int saved=RendererWorkspaceLayout.HighDetailSessionPrototype.OriginalContext+EngineRamLayout.Retail.Address("PlayerDead");c.Emit(0xaf,(byte)saved,(byte)(saved>>8),0x70);c.Jump("dead-checked");c.Mark("native-dead");}c.Emit(0xaf,0x2c,0,0x70);if(highContext)c.Mark("dead-checked");branch(0xd0,"publish");c.Word(0x9c,Zero);c.Emit(0x22,0,0x6b,0x7e);c.Word(0xad,Delta);c.Emit(0x18);c.Word(0x6d,Accumulated);branch(0x50,"delta");branch(0x30,"positive");c.Word(0xa9,0x8000);c.Jump("delta");c.Mark("positive");c.Word(0xa9,0x7fff);c.Mark("delta");c.Word(0x8d,Delta);c.Emit(0x22,0x80,0x6b,0x7e);c.Mark("publish");c.Word(0x9c,Accumulated);c.Word(0x9c,Delta);if(highContext){c.Word(0xad,Horizon);c.Emit(0x8f,(byte)(NativeLookFrameLatchCode.Pending&255),(byte)(NativeLookFrameLatchCode.Pending>>8),0x70);c.Emit(0xaf,0xfe,1,0x70);branch(0xd0,"defer-publication");}if(!phasePublication)c.Emit(0x22,0,0x6c,0x7e);if(highContext)c.Mark("defer-publication");c.Emit(0x68,0x28,0x22,0,0x68,0x7e,0x6b);c.Finish();Bin.Require(c.Bytes.Count<=192,"Native look frame helper overlaps its staged slope table.");return c.Bytes.ToArray();}
  public static void VerifyRetail(byte[] rom){Bin.Require(!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,0x1c00da,new byte[]{0xa9,0,0x40,0x24,0x2b})&&Bin.Matches(rom,0x1c0118,new byte[]{0xa5,0x2d,0x05,0x2f}),"Native look pause/input lifecycle differs from the supported layout.");}
 }
}
