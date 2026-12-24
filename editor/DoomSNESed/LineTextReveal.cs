using System;
namespace DoomSNESed {
 public static class LineTextReveal {
  // score.a SCR2200 waits TextSpeed4 then DEC/BPL: five VBlanks per
  // character, including spaces. Address/newline commands add no delay.
  public const int FramesPerCharacter=5;
  public static int VisibleCharacters(LineTextLayout layout,int elapsedFrames){Bin.Require(layout!=null,"Choose the text layout.");return layout.Style!=LineTextStyle.StoryOverlay?layout.CharacterCount:Math.Min(layout.CharacterCount,Math.Max(0,elapsedFrames)/FramesPerCharacter);}
 }
}
