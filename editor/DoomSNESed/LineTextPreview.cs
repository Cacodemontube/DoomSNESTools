using System;using System.Collections.Generic;using System.Drawing;using System.Linq;
namespace DoomSNESed {
 public static class LineTextPreview {
  // Transparent gameplay-sized overlay; the simulation supplies the world
  // image below it. Both tools use these exact glyph positions and staged art.
  public static Bitmap Render(Rom rom,LineTextLayout layout,IEnumerable<GraphicReplacement> graphics){
   Bin.Require(rom!=null&&layout!=null,"Load a ROM to preview linedef text.");
   var changes=(graphics??Enumerable.Empty<GraphicReplacement>()).ToArray();
   var glyphs=layout.Glyphs.Select(g=>g.Character).Distinct().ToDictionary(c=>c,c=>LineTextDrawData.GlyphPixels(rom,layout.Style,c,changes));
   var image=new Bitmap(LineTextLayout.Width,LineTextLayout.Height);
   foreach(var glyph in layout.Glyphs)for(int y=0;y<8;y++)for(int x=0;x<8;x++){
    int colour=glyphs[glyph.Character][y*8+x];
    if(colour!=0)image.SetPixel(glyph.X+x,glyph.Y+y,AssetPreview.Palette(rom,colour));
   }
   return image;
  }
 }
}
