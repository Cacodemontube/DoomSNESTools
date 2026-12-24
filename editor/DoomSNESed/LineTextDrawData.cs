using System;using System.Collections.Generic;using System.Drawing;using System.Linq;
namespace DoomSNESed {
 public sealed class LineTextDrawData {
  public byte[] Bytes;public int[] MessageOffsets;public int StoryGlyphBytes;
  public static byte ClosestColour(Rom rom,Color colour){int best=Int32.MaxValue,chosen=1;for(int i=1;i<256;i++){Color p=AssetPreview.Palette(rom,i);int d=(p.R-colour.R)*(p.R-colour.R)+(p.G-colour.G)*(p.G-colour.G)+(p.B-colour.B)*(p.B-colour.B);if(d<best){best=d;chosen=i;}}return(byte)chosen;}
  public static byte[] GlyphPixels(Rom rom,LineTextStyle style,int character,IEnumerable<GraphicReplacement> graphics){
   var changes=graphics??Enumerable.Empty<GraphicReplacement>();var pixels=new byte[64];
   if(style!=LineTextStyle.StoryOverlay){var replacement=changes.LastOrDefault(g=>g.Screen==20);byte[] atlas=replacement==null?PickupFont.Pixels(rom.Bytes):replacement.Pixels;int tile=character-33;Bin.Require(tile>=0&&tile<58&&atlas!=null&&atlas.Length==4096,"Invalid red text glyph.");for(int y=0;y<8;y++)for(int x=0;x<8;x++)pixels[y*8+x]=atlas[(tile/16*8+y)*128+tile%16*8+x];}
   else{var replacement=changes.LastOrDefault(g=>g.Screen==6);byte[] tiles=replacement==null?HudAssets.Data(rom.Bytes,6):HudAssets.Tiles(replacement);int tile=character-32;Bin.Require(tile>=0&&tile<95&&tiles.Length>=(tile+1)*32,"Invalid story text glyph.");byte white=ClosestColour(rom,Color.FromArgb(239,239,239)),black=ClosestColour(rom,Color.Black);for(int y=0;y<8;y++)for(int x=0;x<8;x++){int colour=0;for(int p=0;p<4;p++)colour|=(tiles[tile*32+p/2*16+y*2+p%2]>>(7-x)&1)<<p;pixels[y*8+x]=colour==0?(byte)0:colour==7?black:white;}}
   return pixels;
  }
  public static LineTextDrawData Build(Rom rom,IList<LineTextLayout> messages,int address,IEnumerable<GraphicReplacement> graphics,bool ordinals=false){
   Bin.Require(rom!=null&&messages!=null&&messages.Count<=255&&address>=0&&address<0x200000,"Invalid linedef message draw data.");
   var result=new LineTextDrawData{MessageOffsets=new int[messages.Count]};var data=new List<byte>();var fonts=new Dictionary<int,int>();var identical=new Dictionary<string,int>();
   foreach(int character in messages.Where(m=>m.Style==LineTextStyle.StoryOverlay).SelectMany(m=>m.Glyphs).Select(g=>g.Character).Distinct()){
    byte[] pixels=GlyphPixels(rom,LineTextStyle.StoryOverlay,character,graphics);string key=Convert.ToBase64String(pixels);int offset;if(!identical.TryGetValue(key,out offset)){offset=data.Count;identical.Add(key,offset);data.AddRange(pixels);}fonts.Add(character,address+offset);
   }
   result.StoryGlyphBytes=data.Count;
   Action<int,int> word=(at,n)=>{data[at]=(byte)n;data[at+1]=(byte)(n>>8);};
   for(int m=0;m<messages.Count;m++){
    result.MessageOffsets[m]=data.Count;int directory=data.Count;data.AddRange(new byte[6]);
    for(int strip=0;strip<3;strip++){
     word(directory+strip*2,address+data.Count);
     foreach(var glyph in messages[m].Glyphs.Where(g=>g.X<strip*72+72&&g.X+8>strip*72)){
      int font=messages[m].Style==LineTextStyle.StoryOverlay?fonts[glyph.Character]:RomLayout.At(rom.Bytes,PickupFont.Address)+(glyph.Character-33)*64;
      data.Add((byte)(0x40+(font>>16)));data.Add(unchecked((byte)(glyph.X-strip*72)));data.Add((byte)glyph.Y);data.Add((byte)font);data.Add((byte)(font>>8));if(ordinals){data.Add((byte)glyph.RevealIndex);data.Add((byte)(glyph.RevealIndex>>8));}
     }
     data.Add(0);
    }
   }
   Bin.Require((address&65535)+data.Count<=65536&&address+data.Count<=0x200000,"Text draw lists and shared story glyphs must fit one native ROM bank.");result.Bytes=data.ToArray();return result;
  }
 }
}
