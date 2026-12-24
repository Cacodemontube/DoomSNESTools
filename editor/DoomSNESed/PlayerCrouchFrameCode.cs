namespace DoomSNESed {
 // Pre-eye-update frame primitive. R11 return; preserves R9/R12..R14/banks.
 // Volatile R0..R8/R10/R11. Returns R8 state or0,R7 eye target,R6 height.
 // Caller must run before native FPS eye-step calculation, not after it.
 public static class PlayerCrouchFrameCode {
  public const int Size=768,Storage=256,Selector=640,EyeTarget=22,CollisionHeight=24;
  public static byte[] Build(int address){
   Bin.Require(address>=0&&address+Size<=65536,"Crouch frame crosses its GSU code bank.");var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(0x2a,0xbb,0x3d,0xa1,0xc6);c.Word(0,0x5a8e);c.Emit(0xb1,0x3f,0x60);c.If(8,"normal");
   c.Emit(0xa7,1);c.Call("storage","afterStorage");c.Emit(0x20,0xb8);c.If(9,"normal");
   c.Emit(0xa0,6,0xb8,0x11,0x50,0x41,0x24,0xb0); // previous state
   c.Word(1,0x5ab2);c.Emit(0x41,0x22,0xb0);c.Word(1,0x5a9c);c.Emit(0x41,0x22,0x60);
   c.Emit(0x3d,0xa3,0x16,0x3d,0xa0,0xf8);c.Word(6,0x8000);c.Emit(0x20,0x76);
   c.Call("selector","afterSelector");c.Emit(0x25,0xb0);
   foreach(int field in new[]{6,EyeTarget,CollisionHeight}){c.Emit(0xa0,(byte)field,0xb8,0x11,0x50,(byte)(field==6?0xb5:field==EyeTarget?0xb7:0xb6),0x31);}
   c.Emit(0x9a,1);c.Mark("normal");c.Emit(0xa8,0,0xa7,42,0xa6,56,0x9a,1);
   Bin.Require(c.Bytes.Count<=Storage,"Crouch frame exceeds wrapper allocation.");while(c.Bytes.Count<Storage)c.Emit(1);c.Mark("storage");c.Emit(PlayerMovementStorageCode.Build());c.Mark("selector");c.Emit(PlayerCrouchStateCode.Build());while(c.Bytes.Count<Size)c.Emit(1);c.Finish();return c.Bytes.ToArray();
  }
 }
}
