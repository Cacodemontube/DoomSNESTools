namespace DoomSNESed {
 // Development live-eye producer. Enter after native FPS step calculation;
 // R6=step, R7=crouch target when requested. Reads/stores PlayerHeight itself,
 // so the sector lookup's RAM-buffer address never reaches native SBK.
 // Volatile R0..R8; preserves R9..R14/banks when returning through R11.
 // Native-return mode restores program bank0 and continues at raw394,
 // leaving the original shared death-path SBK at393 untouched.
 public static class PlayerSurfaceEyeProgramCode {
  public const int Hook=0x38a,Continue=0x8394;
  public static byte[] Bridge(int payload){Bin.Require(payload>=0x1f0010&&payload<0x200000,"Surface eye code must use bank5F.");return new byte[]{0xf0,(byte)payload,(byte)(payload>>8),0xa8,0x5f,0x3d,0x98,1};}
  public static void InstallPrototype(byte[] bytes,int payload,int[] depths,bool crouchTarget){
   Bin.Require(bytes!=null&&bytes.Length>=0x200000&&!RomLayout.SourceBuilt(bytes),"Unsupported surface eye source.");
   byte[] original=crouchTarget?new byte[]{0x21,0xb7,0x56,0x3f,0x61,7,2,1}:new byte[]{0xa1,42,0x56,0x3f,0x61,7,2,1};
   Bin.Require(Bin.Matches(bytes,Hook,original)&&Bin.Matches(bytes,0x392,new byte[]{0xb1,0x90,0x3d,0xa0,0x16}),"Surface eye native hook differs.");
   PlayerSurfaceLookupCode.VerifyRetail(bytes);byte[] bridge=Bridge(payload),code=Build(payload&65535,depths,crouchTarget,true);
   Bin.Require(payload+code.Length<=0x200000,"Surface eye code exceeds bank5F.");for(int i=0;i<code.Length;i++)Bin.Require(bytes[payload+i]==255,"Surface eye prototype destination is occupied.");
   System.Buffer.BlockCopy(code,0,bytes,payload,code.Length);System.Buffer.BlockCopy(bridge,0,bytes,Hook,bridge.Length);
  }
  public static byte[] Build(int address,int[] depths,bool crouchTarget,bool nativeReturn=false,int viewHeight=42,bool clampToCeiling=false){
   Bin.Require(viewHeight>=1&&viewHeight<=127,"Player view height must be 1..127 units.");var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(EngineRamLayout.Retail.WordInstruction(false,4,"PlayerHeight"));c.Emit(0x25,0xb6);if(!crouchTarget)c.Word(7,42);
   int start=address+c.Bytes.Count,length=PlayerGroundedEyeTargetCode.Build(start,depths,0).Length;
   c.Emit(PlayerGroundedEyeTargetCode.Build(start,depths,start+length));
   // Apply camera offset after the native stance/surface target. The shared
   // death path bypasses this hook; physical collision height is unchanged.
   if(viewHeight>42){c.Word(1,viewHeight-42);c.Emit(0x27,0x51);}
   else if(viewHeight<42){c.Word(1,42-viewHeight);c.Emit(0xb7,0x3f,0x61);c.If(12,"heightFloor");c.If(9,"heightFloor");c.Emit(0x27,0x61);c.Jump("heightReady");c.Mark("heightFloor");c.Word(7,1);c.Mark("heightReady");}
   if(clampToCeiling){
    // C2 is the resolved ceiling; Z is the physical player position.
    // Keep one unit below it, including while easing or moving in the air.
    c.Word(1,0x5ab2);c.Emit(0x41,0x23,0xb0);c.Word(1,0x5a9c);c.Emit(0x41,0xb3,0x13,0x60,0xe3);
    c.If(11,"ceilingFloor");c.If(9,"ceilingFloor");c.Jump("ceilingReady");
    c.Mark("ceilingFloor");c.Word(3,1);c.Mark("ceilingReady");
    c.Emit(0xb7,0x3f,0x63);c.If(12,"targetSafe");c.If(9,"targetSafe");c.Emit(0x27,0xb3);c.Mark("targetSafe");
   }
   c.Emit(0x20,0xb4,0x26,0xb5);
   start=address+c.Bytes.Count;length=PlayerEyeApproachCode.Build(start,0).Length;c.Emit(PlayerEyeApproachCode.Build(start,start+length));
   if(clampToCeiling){c.Emit(0xb0,0x3f,0x63);c.If(12,"eyeSafe");c.If(9,"eyeSafe");c.Emit(0x20,0xb3);c.Mark("eyeSafe");}
   c.Emit(EngineRamLayout.Retail.WordInstruction(true,0,"PlayerHeight"));
   if(nativeReturn){c.Word(0,Continue);c.Emit(0xa8,0,0x3d,0x98,1);}else c.Emit(0x9b,1);
   c.Finish();Bin.Require(address>=0&&address+c.Bytes.Count<=65536,"Surface eye program exceeds code bank.");return c.Bytes.ToArray();
  }
 }
}
