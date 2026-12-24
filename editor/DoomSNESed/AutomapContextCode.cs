namespace DoomSNESed {
 // Generator-only optimization. A verified fixed workspace can use a direct
 // IWT address instead of rebuilding R13+offset for every context word.
 // Default dynamic generators retain their original instruction sequence.
 internal static class AutomapContextCode {
  // Direct LM/SM avoids rebuilding an address register at every fixed-context
  // access. Dynamic contexts retain their original pointer ABI.
  internal static void Load(AutomapSectorPolygonCode.Code c,int r,int offset){
   if(c.FixedContext>=0){Check(c,r,offset);c.Emit(0x3d);c.Word(r,c.FixedContext+offset);}
   else {Pointer(c,0,offset);c.Emit((byte)(0x10+r),0x40);}
  }
  internal static void Store(AutomapSectorPolygonCode.Code c,int r,int offset,int pointerRegister=0){
   if(c.FixedContext>=0){Check(c,r,offset);c.Emit(0x3e);c.Word(r,c.FixedContext+offset);}
   else {Pointer(c,pointerRegister,offset);c.Emit((byte)(0xb0+r),(byte)(0x30+pointerRegister));}
  }
  static void Check(AutomapSectorPolygonCode.Code c,int r,int offset){Bin.Require(r>=0&&r<15&&c.FixedContext+offset>=0&&c.FixedContext+offset<=65534,"Direct automap context access exceeds bank/register.");}
  internal static void Pointer(AutomapSectorPolygonCode.Code c,int r,int offset){
   if(c.FixedContext>=0){Bin.Require(c.FixedContext+offset>=0&&c.FixedContext+offset<=65534,"Fixed automap context exceeds RAM bank.");c.Word(r,c.FixedContext+offset);}
   else {c.Word(0,offset);c.Emit((byte)(0x10+r),0xbd,0x50);}
  }
 }
}
