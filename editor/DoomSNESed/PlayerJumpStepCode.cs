using System;
namespace DoomSNESed {
 // Native jump integration step. The default overload preserves the installed
 // format; custom magnitudes are a private extension until wrapper/export
 // ownership and validation support the combined gravity setting.
 // R8=verified state record, R12=player, R11=return. Scratch R0..R4/R6/flags;
 // other registers, banks and RAM outside the listed state fields are preserved.
 // State24=native floor,26=native gravity decrement (read-only inputs).
 // Outputs state28/R6=decrement for native clamp/store; does not write player Z.
 public static class PlayerJumpStepCode {
  public const int Size=1024,Active=6,PreviousJoy=8,Velocity=10,Fraction=12,Initialized=22,Floor=24,NativeStep=26,Result=28,Count=30,Position=32;
  public const int LaunchVelocity=1195,Acceleration=87,HalfAcceleration=44,TerminalVelocity=-32000;
  static void Address(AutomapSectorPolygonCode.Code c,int owner,int offset){c.Emit(0xa1,(byte)offset,(byte)(0xb0+owner),0x11,0x51);}
  static void Read(AutomapSectorPolygonCode.Code c,int owner,int offset,int into){Address(c,owner,offset);c.Emit((byte)(0x10+into),0x41);}
  static void Store(AutomapSectorPolygonCode.Code c,int offset,int from){Address(c,8,offset);c.Emit((byte)(0xb0+from),0x31);}
  static void Test(AutomapSectorPolygonCode.Code c,int r){c.Emit((byte)(0x20+r),(byte)(0xb0+r));}
  static void Coefficient(AutomapSectorPolygonCode.Code c,int value){if(value>=-128&&value<=127)c.Emit(0xa1,(byte)value);else c.Word(1,value);}
  public static byte[] Build(int address){return Build(address,16);}
  public static byte[] Build(int address,int gravityMagnitude){return Build(address,gravityMagnitude,false);}
  public static byte[] Build(int address,int gravityMagnitude,bool inverted){
   Bin.Require(address>=0&&address<=65536-Size,"Jump step crosses code bank.");Bin.Require(gravityMagnitude>=0&&gravityMagnitude<=127,"Jump gravity magnitude must be0..127.");Bin.Require(!inverted||gravityMagnitude>0,"Zero gravity has no inverted direction.");int acceleration=(Acceleration*gravityMagnitude+8)/16,halfAcceleration=(acceleration+1)/2,launch=inverted?-LaunchVelocity:LaunchVelocity,terminal=inverted?-TerminalVelocity:TerminalVelocity;int minimum=inverted?launch:terminal,maximum=inverted?terminal:launch;if(inverted){acceleration=-acceleration;halfAcceleration=-halfAcceleration;}var c=new AutomapSectorPolygonCode.Code(address);
   Read(c,8,NativeStep,6);Store(c,Result,6);
   c.Word(1,0x1f0);c.Emit(0x41);c.Word(1,0x8000);c.Emit(0x71,0x23,0xb0);Read(c,8,PreviousJoy,2);Store(c,PreviousJoy,3);
   Read(c,8,Initialized,0);Test(c,0);c.If(8,"initialized");c.Emit(0xa0,1);Store(c,Initialized,0);c.Jump("reset");
   c.Mark("initialized");c.Word(1,0x2c);c.Emit(0x41);Test(c,0);c.If(8,"reset");Read(c,12,32,0);Test(c,0);c.If(11,"reset");c.If(9,"reset");
   c.Word(1,8);c.Emit(0x41);Test(c,0);c.If(9,"freeze");c.Word(1,0x1ee);c.Emit(0x41);Test(c,0);c.If(9,"freeze");
   Read(c,12,36,6);c.Emit(0xa1,56,0xb6,0x16,0x61);c.If(15,"reset");Read(c,8,Floor,0);c.Emit(0xb6,0x3f,0x60);c.If(7,"reset");c.If(9,"reset");
   Read(c,8,Active,0);Test(c,0);c.If(8,"advance");Test(c,3);c.If(9,"return");Test(c,2);c.If(8,"return");
   Read(c,12,34,2);Read(c,12,14,4);
   if(inverted){c.Emit(0xb4,0x3f,0x66);c.If(7,"return");c.Emit(0xb4,0x3f,0x62);c.If(7,"return");c.If(9,"return");}
   else{c.Emit(0xb2,0x3f,0x64);c.If(7,"return");c.Emit(0xb6,0x3f,0x64);c.If(7,"return");c.If(9,"return");}
   c.Emit(0xa0,1);Store(c,Active,0);c.Word(0,launch);Store(c,Velocity,0);c.Emit(0xa0,0);Store(c,Fraction,0);Store(c,Position,4);
   c.Mark("advance");c.Word(1,0x1ee);c.Emit(0x41,0xa1,6,0x3f,0x61);c.If(12,"elapsed");c.Emit(0xa0,6);c.Mark("elapsed");Store(c,Count,0);
   Read(c,8,Position,4);Read(c,8,Velocity,2);Read(c,8,Fraction,3);
   c.Word(1,minimum);c.Emit(0xb2,0x3f,0x61);c.If(6,"velocityAboveMinimum");c.Word(2,minimum);c.Mark("velocityAboveMinimum");c.Word(1,maximum);c.Emit(0xb2,0x3f,0x61);c.If(7,"velocityBelowMaximum");c.Word(2,maximum);c.Mark("velocityBelowMaximum");
   c.Mark("loop");Coefficient(c,halfAcceleration);c.Emit(0xb2,0x61,0x53,0x23,0xb0,0x23,0x9e,0xc0,0x95,0x24,0x50);c.If(15,inverted?"overflow":"land");
   c.Mark("accelerate");Coefficient(c,acceleration);c.Emit(0xb2,0x61);c.If(15,"terminal");c.Word(1,terminal);c.Emit(0x3f,0x61);c.If(inverted?7:6,"velocity");c.Mark("terminal");c.Word(0,terminal);c.Mark("velocity");c.Emit(0x22,0xb0);
   Read(c,8,Count,0);c.Emit(0xe0);Store(c,Count,0);Test(c,0);c.If(8,"loop");
   // Recomp clamps after the complete elapsed interval, not each substep.
   if(inverted){
    Read(c,8,Floor,0);c.Emit(0xb4,0x3f,0x60);c.If(7,"floorHit");c.If(8,"aboveFloor");Test(c,3);c.If(9,"floorHit");c.Mark("aboveFloor");c.Emit(0xb4,0x3f,0x66);c.If(7,"finish");c.Jump("land");
    c.Mark("floorHit");Read(c,8,Floor,4);c.Emit(0xa3,0);Test(c,2);c.If(10,"finish");c.Emit(0xa2,0);c.Jump("finish");
    c.Mark("overflow");Test(c,2);c.If(11,"floorHit");c.Jump("land");
   }else{
    Read(c,8,Floor,0);c.Emit(0xb4,0x3f,0x60);c.If(7,"land");c.If(8,"aboveFloor");Test(c,3);c.If(9,"land");c.Mark("aboveFloor");
    c.Emit(0xb4,0x3f,0x66);c.If(7,"finish");c.If(8,"ceiling");Test(c,3);c.If(9,"finish");c.Mark("ceiling");c.Emit(0x24,0xb6,0xa3,0);Test(c,2);c.If(11,"finish");c.Emit(0xa2,0);c.Jump("finish");
   }
   c.Mark("land");if(inverted)c.Emit(0x24,0xb6);else Read(c,8,Floor,4);c.Emit(0xa0,0);Store(c,Active,0);c.Emit(0xa2,0,0xa3,0);
   c.Mark("finish");Store(c,Velocity,2);Store(c,Fraction,3);Store(c,Position,4);
   c.Word(1,128);c.Emit(0xb3,0x3f,0x61);c.If(12,"rounded");c.Emit(0xd4);c.Mark("rounded");Read(c,12,14,0);c.Emit(0x16,0x64);Store(c,Result,6);c.Jump("return");
   c.Mark("freeze");c.Emit(0xa0,0);Store(c,Result,0);c.Jump("return");
   c.Mark("reset");c.Emit(0xa0,0);foreach(int field in new[]{Active,Velocity,Fraction,Position})Store(c,field,0);
   c.Mark("return");Read(c,8,Result,6);c.Emit(0x9b,1);c.Finish();Bin.Require(c.Bytes.Count<=Size,"Jump state step exceeds allocation.");while(c.Bytes.Count<Size)c.Emit(1);return c.Bytes.ToArray();
  }
 }
}
