using System;
namespace DoomSNESed {
 // E0 adds a signed16-bit offset to the voice's DSP pitch. Calibrate the
 // unbent pitch per sample/note before calling; hardware has14 pitch bits.
 public static class NativePitchBend {
  public static int Offset(int unbentPitch,double semitones){
   Bin.Require(unbentPitch>=1&&unbentPitch<=16383&&!double.IsNaN(semitones)&&!double.IsInfinity(semitones)&&Math.Abs(semitones)<=256,"Invalid native pitch or bend range.");
   double requested=unbentPitch*Math.Pow(2,semitones/12);int target=(int)Math.Round(Math.Max(1,Math.Min(16383,requested)),MidpointRounding.AwayFromZero);return target-unbentPitch;
  }
 }
}
