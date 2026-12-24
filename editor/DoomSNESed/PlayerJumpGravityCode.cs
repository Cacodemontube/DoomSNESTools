using System;
namespace DoomSNESed {
 // Installed nominal gravity hook plus a private magnitude-scaled extension.
 // Custom magnitudes still require ownership/export/validator integration.
 // The original bank0 clamp/store and return shim remain in use.
 public static class PlayerJumpGravityCode {
  public const int Size=2048,Storage=512,Step=1024;
  static void Address(AutomapSectorPolygonCode.Code c,int owner,int offset){c.Emit(0xa1,(byte)offset,(byte)(0xb0+owner),0x11,0x51);}
  static void Read(AutomapSectorPolygonCode.Code c,int owner,int offset,int into,bool narrow=false){Address(c,owner,offset);if(narrow)c.Emit(0x3d);c.Emit((byte)(0x10+into),0x41);}
  static void Store(AutomapSectorPolygonCode.Code c,int offset,int from){Address(c,8,offset);c.Emit((byte)(0xb0+from),0x31);}
  static void NativeStep(AutomapSectorPolygonCode.Code c,int magnitude){c.Emit(0xa6,(byte)magnitude,0xb3,0x3d,0x9f,0x9e,0x4d,0x24,0xc0,0x16,0xc4);}
  static void PlayerStep(AutomapSectorPolygonCode.Code c,int magnitude,bool inverted,string tag){
   NativeStep(c,magnitude);if(!inverted)return;
   // Match PlayerGravityCode's ceiling-limited inverse falling step. Inputs()
   // used R1 as an address, so reload current Z before the native calculation.
   Read(c,12,14,1);c.Emit(0xa0,0x24,0x5c,0x14,0x40,0xa0,0x38,0x24,0x60,0x24,0x61,0xb6,0x3f,0x64);c.If(7,tag+"keep");c.Emit(0x26,0xb4);c.Mark(tag+"keep");c.Emit(0x26,0x4f,0xd6);
  }
  static void Inputs(AutomapSectorPolygonCode.Code c,string tag){
   Read(c,12,5,0,true);c.Emit(0x20,0xb0);c.If(8,tag+"sector");Read(c,12,34,2);c.Jump(tag+"ratio");
   c.Mark(tag+"sector");Read(c,12,22,0,true);c.Emit(0x3f,0x8e);c.Word(1,0x3082);c.Emit(0x51,0x12,0x40);
   c.Mark(tag+"ratio");c.Word(1,8);c.Emit(0x13,0x41);
  }
  public static byte[] Build(int payload){return Build(payload,16);}
  public static byte[] Build(int payload,int gravityMagnitude){return Build(payload,gravityMagnitude,false);}
  public static byte[] Build(int payload,int gravityMagnitude,bool inverted){
   return Build(payload,gravityMagnitude,inverted,false);
  }
  public static byte[] Build(int payload,int gravityMagnitude,bool inverted,bool liveObjects){
   Bin.Require(payload>=0x1f0000&&payload<=0x200000-Size,"Jump gravity must fit bank5f.");Bin.Require(gravityMagnitude>=0&&gravityMagnitude<=127,"Jump gravity magnitude must be0..127.");Bin.Require(!inverted||gravityMagnitude>0,"Zero gravity has no inverted direction.");bool nominal=gravityMagnitude==16&&!inverted;int address=payload&65535;var c=new AutomapSectorPolygonCode.Code(address);
   c.Emit(0x2e,0xb4); // The entry bridge retained original R8 in R4.
   c.Word(0,0x5a8e);c.Emit(0xbc,0x3f,0x60);c.If(8,"fallback");c.Word(1,0x18c);c.Emit(0x41,0xbc,0x3f,0x60);c.If(8,"fallback");
   Read(c,12,5,0,true);c.Emit(0x20,0xb0);c.If(8,"fallback");
   c.Jump("storage");int continuation=address+c.Bytes.Count;c.Mark("afterStorage");c.Emit(0x28,0xb8);c.If(9,nominal?"fallback":"playerFallback");
   Inputs(c,"player");Store(c,24,2);PlayerStep(c,gravityMagnitude,inverted,"playerInverse");Store(c,26,6);Store(c,34,11);c.Call("step","afterStep");Read(c,8,34,11);Read(c,8,24,2);c.Jump("return");
   c.Mark("fallback");Inputs(c,"other");NativeStep(c,16);
   if(!nominal){c.Jump("return");c.Mark("playerFallback");Inputs(c,"noState");PlayerStep(c,gravityMagnitude,inverted,"fallbackInverse");}
   c.Mark("return");c.Emit(0x24,0xbe); // Restore original R8's saved value.
   Read(c,12,5,0,true);c.Emit(0x3f,0x85);if(liveObjects)c.Emit(LiveObjectPointerCode.Body());else{c.Word(1,0xfe9a);c.Emit(0x1e,0x51);} // Rebuild the live ObjData pointer in R14.
   c.Emit(0xa0,14,0x5c,0x11,0x40); // Restore R1/currentZ and SBK address last.
   c.Word(0,PlayerGravityCode.Shim);c.Emit(0xa8,0,0x3d,0x98,0x28);
   Bin.Require(c.Bytes.Count<=Storage,"Jump gravity wrapper exceeds entry allocation.");while(c.Bytes.Count<Storage)c.Emit(1);c.Mark("storage");c.Emit(PlayerJumpStorageCode.Build(address+Storage,continuation));c.Mark("step");c.Emit(PlayerJumpStepCode.Build(address+Step,gravityMagnitude,inverted));c.Finish();return c.Bytes.ToArray();
  }
  public static void InstallPrototype(byte[] rom,int payload){
   PlayerJumpProgramCode.InstallPrototype(rom,payload);
  }
 }
}
