using System;
namespace DoomSNESed {
 // Timing shared by the preview and the planned native movement adapter.
 // Phase is elapsed ticks in a pause-then-move cycle. A cue is generated
 // only when the update includes the first actual moving tick.
 public sealed class SteppedMovementFrame {public int Phase,MovingTicks,SoundCues;}
 public static class SteppedMovementTiming {
  public static SteppedMovementFrame Advance(int phase,int pause,int moving,int elapsed){
   Bin.Require(pause>=1&&pause<=127&&moving>=1&&moving<=127&&phase>=0&&phase<pause+moving&&elapsed>=0&&elapsed<=39,"Invalid stepped movement timing.");
   var result=new SteppedMovementFrame{Phase=phase};for(int i=0;i<elapsed;i++){if(result.Phase==pause)result.SoundCues++;if(result.Phase>=pause)result.MovingTicks++;result.Phase++;if(result.Phase==pause+moving)result.Phase=0;}return result;
  }
 }
 // Native arithmetic primitive, not installed into the chase loop yet.
 // R0 phase, R1 pause, R2 moving ticks, R3 elapsed (0..39).
 // Returns R0 phase, R4 moving ticks, R5 cue count; R6/R7 scratch.
 // R1/R2/R3/R8..R14, banks and all RAM are preserved. Invalid inputs return
 // the original phase with zero movement and zero cues.
 public static class SteppedMovementTimingCode {
  public static byte[] Build(int address,int continuation=-1){Bin.Require(continuation>=-1&&continuation<=65535,"Stepped movement continuation exceeds code bank.");
   var c=new AutomapSectorPolygonCode.Code(address);c.Word(4,0);c.Word(5,0);
   foreach(int register in new[]{1,2}){c.Emit((byte)(0x20+register),(byte)(0xb0+register));c.If(9,"return");c.Word(7,128);c.Emit((byte)(0xb0+register),0x3f,0x67);c.If(13,"return");}
   c.Emit(0xb1,0x16,0x52);c.Emit(0xb0,0x3f,0x66);c.If(13,"return");c.Word(7,40);c.Emit(0xb3,0x3f,0x67);c.If(13,"return");c.Emit(0x27,0xb3);c.If(9,"return");
   c.Mark("tick");c.Emit(0xb0,0x3f,0x61);c.If(12,"advance");c.If(8,"moving");c.Emit(0xd5);c.Mark("moving");c.Emit(0xd4);
   c.Mark("advance");c.Emit(0xd0,0xb0,0x3f,0x66);c.If(8,"next");c.Word(0,0);c.Mark("next");c.Emit(0xe7);c.If(8,"tick");
   c.Mark("return");if(continuation<0)c.Emit(0x9b,1);else{c.Word(15,continuation);c.Emit(1);}c.Finish();Bin.Require(address>=0&&address+c.Bytes.Count<=65536,"Stepped movement code exceeds bank.");return c.Bytes.ToArray();
  }
 }
}
