namespace DoomSNESed {
 // Private high-renderer motion prototype. The native first/fast projectile
 // velocity can overflow when FPSRatio grows. Partition the ratio, not the
 // velocity, and stop further sweeps on native actor/wall contact. Native
 // fast-bit/velocity promotion and floor/ceiling/burst checks run afterward.
 // Six scratch bytes must be owned and dead across the complete call.
 internal static class ProjectileMotionStepCode {
  internal const int Hook=0x1cb7,ReturnHook=0x1cbf,After=256,Size=512;
  internal const int CompactAfter=96,CompactSize=212;
  internal static readonly byte[] Native={0x3e,0xab,0xbc,0x94,0xff,0x23,0x93,1};
  internal static readonly byte[] MovePrefix={0xa0,0x22,0x5c,0x40,0x16,0x50,0x3d,0xa0,4,0x3d,0x9f,0x24,0x54,4,0x9e,0x4d,0x24,0xc0,0x16,0xc4};
  internal static readonly byte[] Fast={0xbc,0x3e,0x54,0x40,3,0x0d,0x0f,0x50,0xd0,0x90,0xa0,0x22,0x5c,0x40,0x50,0x90,0xa0,0x20,0x5c,0x40,0x50,0x90};
  internal static byte[] Bridge(int address){return RendererPhaseBridgeCode.BuildJump(0,address&65535,0x40+(address>>16));}
  static void Store(AutomapSectorPolygonCode.Code c,int address){c.Word(1,address);c.Emit(0x31);}
  static void Load(AutomapSectorPolygonCode.Code c,int address){c.Word(1,address);c.Emit(0x41);}
  static void NativeMove(AutomapSectorPolygonCode.Code c){c.Word(11,0x9cbf);c.Word(0,0x9323);c.Word(8,0);c.Emit(0x3d,0x98,1);}
  internal static byte[] Build(int address,int scratch){
   return Build(address,scratch,After,Size);
  }
  internal static byte[] BuildCompact(int address,int scratch){return Build(address,scratch,CompactAfter,CompactSize);}
  static byte[] Build(int address,int scratch,int after,int size){
   Bin.Require(address>=0x10000&&address<=0x200000-size&&(address&65535)+size<=65536&&(scratch&1)==0&&scratch>=512&&scratch<=65530,"Invalid projectile motion code/scratch range.");
   var c=new AutomapSectorPolygonCode.Code(address&65535);
   c.Emit(EngineRamLayout.Retail.WordInstruction(true,11,"ENEnemy"));
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"FPSRatio"));Store(c,scratch);c.Emit(0x25,0xb0);
   c.Emit(0xa0,0);Store(c,scratch+4);
   c.Emit(0xa0,34,0xbc,0x50,0x40,0x16,0x50,0x26,0xb6);c.If(11,"ready");
   // Native LMULT gives R0=high/R4=low. Safe products fit positive15bits.
   c.Mark("test");c.Emit(0x20,0xb5,0x3d,0x9f,0x20,0xb0);c.If(8,"halve");c.Emit(0x24,0xb4);c.If(10,"ready");
   c.Mark("halve");c.Emit(0xb5,0x15,3);c.Jump("test");
   c.Mark("ready");c.Emit(0x20,0xb5);Store(c,scratch+2);Load(c,scratch);c.Emit(0x65);Store(c,scratch+4);c.Emit(0x20,0xb5);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"FPSRatio"));NativeMove(c);
   Bin.Require(c.Bytes.Count<=after,"Projectile motion entry exceeds return offset.");while(c.Bytes.Count<after)c.Emit(1);
   Load(c,scratch+4);c.Emit(0x20,0xb0);c.If(9,"finish");
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"MVIPercent"));c.Word(1,32767);c.Emit(0x3f,0x61);c.If(8,"finish");
   Load(c,scratch+4);c.Emit(0x23,0xb0);Load(c,scratch+2);c.Emit(0x25,0xb0,0xb3,0x3f,0x65);c.If(13,"takeStep");c.Emit(0x25,0xb3);
   c.Mark("takeStep");c.Emit(0xb3,0x65);Store(c,scratch+4);c.Emit(0x20,0xb5);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"FPSRatio"));NativeMove(c);
   c.Mark("finish");Load(c,scratch);c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"FPSRatio"));c.Emit(Fast);c.Word(0,0x9cd5);c.Word(8,0);c.Emit(0x3d,0x98,1);
   c.Finish();Bin.Require(c.Bytes.Count<=size,"Projectile motion helper exceeds allocation.");while(c.Bytes.Count<size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
