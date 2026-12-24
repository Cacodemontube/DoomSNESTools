using System;
namespace DoomSNESed {
 // Native impulse primitive called by the owned player damage wrapper.
 // R12=source object, R13=player, R7=impulse strength (0..127 native units).
 // R6=0 pushes away from the source's position; R6=1 uses source VX/VY,
 // so a projectile pushes in its travel direction even at coincident centers.
 // Uses the native integer-coordinate words and a normalized sixteen-direction
 // impulse, matching the engine's directional movement resolution. Adds to
 // signed8.8 VX/VY with saturation rather than wrapping at a large hit.
 // Scratch R0..6,R8,flags; preserves R7,R9..14 and all bank selectors.
 // Only the target's velocity words are written; no health or timers change.
 public static class PlayerDamageKnockbackCode {
  public const int Size=512;
  static void Load(AutomapSectorPolygonCode.Code c,int obj,int offset,int result){c.Emit(0xa0,(byte)offset,(byte)(0xb0+obj),0x50,(byte)(0x10+result),0x40);}
  static void Threshold(AutomapSectorPolygonCode.Code c,int coefficient,string accepted,string next){
   // R1/R2 are unsigned major/minor, reduced only if major exceeds32767.
   // Compare minor*256 with major*coefficient as two unsigned words.
   c.Word(6,coefficient);c.Emit(0xb1,0x3d,0x9f,0x23,0xb0,0x25,0xb4,0xb2,0xc0,0x3f,0x63);c.If(12,accepted);c.If(8,next);
   c.Word(6,0xff00);c.Emit(0xb2,0x4d,0x76,0x3f,0x65);c.If(12,accepted);c.Mark(next);
  }
  static void AddVelocity(AutomapSectorPolygonCode.Code c,int velocity,string suffix){
   c.Emit(0x43,(byte)(0x50+velocity));c.If(14,"store"+suffix);
   c.Emit(0x20,(byte)(0xb0+velocity));c.If(11,"minimum"+suffix);c.Word(0,32767);c.Jump("store"+suffix);
   c.Mark("minimum"+suffix);c.Word(0,32768);c.Mark("store"+suffix);c.Emit(0x33);
  }
  public static byte[] Build(int p){Bin.Require(p>=0&&p+Size<=65536,"Knockback helper exceeds its native code bank.");var c=new AutomapSectorPolygonCode.Code(p,p);
   c.Emit(0x20,0xb7);c.If(9,"done");c.Word(0,128);c.Emit(0xb7,0x3f,0x60);c.If(13,"done");c.Emit(0xa8,0,0x20,0xb6);c.If(8,"velocity");
   Load(c,13,8,1);Load(c,12,8,2);c.Emit(0xb1,0x3f,0x62);c.If(6,"positiveX");c.Emit(0xb2,0x11,0x61,0xa8,1);c.Jump("deltaX");c.Mark("positiveX");c.Emit(0x21,0x62);c.Mark("deltaX");
   Load(c,13,12,2);Load(c,12,12,3);c.Emit(0xb2,0x3f,0x63);c.If(6,"positiveY");c.Emit(0xb3,0x12,0x62,0x28,0x3e,0xc2);c.Jump("deltaY");c.Mark("positiveY");c.Emit(0x22,0x63);c.Jump("deltaY");
   c.Mark("velocity");Load(c,12,16,1);Load(c,12,18,2);c.Emit(0x21,0xb1);c.If(10,"velocityY");c.Emit(0x21,0x4f,0xd1,0xa8,1);c.Mark("velocityY");c.Emit(0x22,0xb2);c.If(10,"deltaY");c.Emit(0x22,0x4f,0xd2,0x28,0x3e,0xc2);c.Mark("deltaY");
   c.Emit(0xb1,0xc2);c.If(9,"done");c.Emit(0xb1,0x3f,0x62);c.If(13,"majorX");c.Emit(0x20,0xb1,0x21,0xb2,0x22,0xb0,0x28,0x3e,0xc4);c.Mark("majorX");
   // Signed LMULT accepts a positive major. A single shared right shift
   // retains seventeen-bit coordinate separation without signed overflow.
   c.Word(0,32768);c.Emit(0xb1,0x3f,0x60);c.If(12,"scaled");c.Emit(0x21,0x03,0x22,0x03);c.Mark("scaled");
   Threshold(c,51,"axis","secondThreshold");Threshold(c,171,"nearAxis","diagonal");
   c.Word(6,181);c.Emit(0xb7,0x3d,0x9f,0x21,0xb4,0x22,0xb4);c.Jump("impulses");
   c.Mark("axis");c.Word(6,256);c.Emit(0xb7,0x3d,0x9f,0x21,0xb4,0xa2,0);c.Jump("impulses");
   c.Mark("nearAxis");c.Word(6,237);c.Emit(0xb7,0x3d,0x9f,0x21,0xb4);c.Word(6,98);c.Emit(0xb7,0x3d,0x9f,0x22,0xb4);
   c.Mark("impulses");c.Emit(0xb8,0x3e,0x74);c.If(9,"axesReady");c.Emit(0x20,0xb1,0x21,0xb2,0x22,0xb0);c.Mark("axesReady");
   c.Emit(0xb8,0x3e,0x71);c.If(9,"signY");c.Emit(0x21,0x4f,0xd1);c.Mark("signY");c.Emit(0xb8,0x3e,0x72);c.If(9,"add");c.Emit(0x22,0x4f,0xd2);c.Mark("add");
   c.Emit(0xa0,16,0xbd,0x13,0x50);AddVelocity(c,1,"X");c.Emit(0xd3,0xd3);AddVelocity(c,2,"Y");c.Mark("done");c.Emit(0x9b,1);
   Func<int,int> map;var b=c.FinishCompacted(out map);Bin.Require(b.Length<=Size,"Knockback helper exceeds allocation ("+b.Length+").");Array.Resize(ref b,Size);for(int i=map(c.Bytes.Count);i<Size;i++)b[i]=1;return b;
  }
 }
}
