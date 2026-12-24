using System;
namespace DoomSNESed {
 // Isolated input primitive; addresses are supplied by a future owning loader.
 // Input is the native signed mouse-Y velocity (128 units per mouse count).
 // Pitch retains quarter pixels, matching PreviewEngine's 0.25/count scale.
 // Native mode, DBR 00/80/7E WRAM mirror, initial pitch -168..168. DPR unused.
 public static class NativeLookInputCode {
  public static byte[] Build(int pc,int pitchWord,int motionWord,int horizonWord,int slopeIndexWord,bool invert){
   return BuildCore(pc,pitchWord,motionWord,horizonWord,slopeIndexWord,invert,false);
  }
  public static byte[] BuildQuarter(int pc,int pitchWord,int deltaWord,int horizonWord,int slopeIndexWord){return BuildCore(pc,pitchWord,deltaWord,horizonWord,slopeIndexWord,false,true);}
  static byte[] BuildCore(int pc,int pitchWord,int motionWord,int horizonWord,int slopeIndexWord,bool invert,bool quarter){
   int[] words={pitchWord,motionWord,horizonWord,slopeIndexWord};foreach(int p in words)Bin.Require(p>=0&&p<0x1fff&&(p+1<0x100||p>=0x200),"Native look input word leaves WRAM mirrors or overlaps the native stack.");for(int i=0;i<words.Length;i++)for(int j=0;j<i;j++)Bin.Require(Math.Abs(words[i]-words[j])>=2,"Native look input words overlap.");
   Bin.Require(pc>=0&&pc<=65536-256,"Native look input code crosses its bank.");foreach(int p in words)Bin.Require(p+1<pc||p>=pc+256,"Native look input state overlaps its code.");var c=new TitleMenuInputCode.Code(pc);c.Emit(0x08,0xc2,0x20,0x48,0xd8);c.Word(0xad,motionWord);
   if(!quarter)for(int i=0;i<7;i++){c.Word(0xc9,0x8000);c.Emit(0x6a);}if(invert){c.Word(0x49,65535);c.Emit(0x1a);}
   c.Emit(0x18);c.Word(0x6d,pitchWord);if(quarter){c.If(0x50,"noOverflow");c.If(0x30,"overflowPositive");c.Word(0xa9,65536-NativeLookProjectionCode.Limit*4);c.Jump("store");c.Mark("overflowPositive");c.Word(0xa9,NativeLookProjectionCode.Limit*4);c.Jump("store");c.Mark("noOverflow");}c.If(0x10,"positive");c.Word(0xc9,65536-NativeLookProjectionCode.Limit*4);c.If(0xb0,"store");c.Word(0xa9,65536-NativeLookProjectionCode.Limit*4);c.Jump("store");
   c.Mark("positive");c.Word(0xc9,NativeLookProjectionCode.Limit*4+1);c.If(0x90,"store");c.Word(0xa9,NativeLookProjectionCode.Limit*4);
   c.Mark("store");c.Word(0x8d,pitchWord);c.Word(0xc9,0);c.If(0x10,"roundPositive");c.Word(0x49,65535);c.Emit(0x1a,0x18);c.Word(0x69,2);c.Emit(0x4a,0x4a);c.Word(0x49,65535);c.Emit(0x1a);c.Jump("offset");
   c.Mark("roundPositive");c.Emit(0x18);c.Word(0x69,2);c.Emit(0x4a,0x4a);
   c.Mark("offset");c.Emit(0x18);c.Word(0x69,NativeLookProjectionCode.NativeHorizon);c.Word(0x8d,horizonWord);
   // Window offset is 2*(Limit-pitchPixels), equivalently
   // 2*(Limit+NativeHorizon-publishedHorizon).
   c.Word(0x49,65535);c.Emit(0x1a,0x18);c.Word(0x69,NativeLookProjectionCode.Limit+NativeLookProjectionCode.NativeHorizon);c.Emit(0x0a);c.Word(0x8d,slopeIndexWord);c.Emit(0x68,0x28,0x6b);c.Finish();Bin.Require(c.Bytes.Count<=256,"Native look input exceeds its slot.");return c.Bytes.ToArray();
  }
 }
}
