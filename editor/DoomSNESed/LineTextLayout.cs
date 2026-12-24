using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public enum LineTextStyle {RedUpperLeft,RedCentered,StoryOverlay}
 [System.ComponentModel.TypeConverter(typeof(LineTextActivationConverter))]public enum LineTextActivation {Legacy,W1,WR,S1,SR}
 public sealed class LineTextActivationConverter:System.ComponentModel.EnumConverter {
  public LineTextActivationConverter():base(typeof(LineTextActivation)){}
  public override StandardValuesCollection GetStandardValues(System.ComponentModel.ITypeDescriptorContext context){return new StandardValuesCollection(new[]{LineTextActivation.W1,LineTextActivation.WR,LineTextActivation.S1,LineTextActivation.SR});}
 }
 [System.ComponentModel.TypeConverter(typeof(FriendlyEnumConverter))]public enum SecretTextNotification {Disabled,Upper_left,Centered}
 public sealed class LineTextOptions {
  public bool Enabled;public LineTextStyle Style=LineTextStyle.RedUpperLeft;public int Duration=300;public bool Once=true;public SecretTextNotification SecretNotification;public int SecretDuration=180;
  public bool Any {get{return Enabled||Style!=LineTextStyle.RedUpperLeft||Duration!=300||!Once||SecretNotification!=SecretTextNotification.Disabled||SecretDuration!=180;}}
  public void Validate(){Bin.Require(Enum.IsDefined(typeof(LineTextStyle),Style),"Choose an available linedef text style.");Bin.Require(Duration>=1&&Duration<=32767,"Text duration must be 1..32767 native video frames.");Bin.Require(Enum.IsDefined(typeof(SecretTextNotification),SecretNotification)&&SecretDuration>=1&&SecretDuration<=32767,"Choose an available secret notification position and duration.");}
 }
 public sealed class LineTextGlyph {public int X,Y,Character,RevealIndex;}
 public sealed class LineTextLayout {
  public const int Width=216,Height=144;
  public const string Sample="Sample Text. Please go to DoomSNESed to modify the text for gameplay.";
  public string[] Lines;public LineTextStyle Style;public List<LineTextGlyph> Glyphs=new List<LineTextGlyph>();
  public int CharacterCount{get{return Lines==null?0:Lines.Sum(line=>line.Length);}}
  public static LineTextLayout Create(string text,LineTextStyle style){
   Bin.Require(Enum.IsDefined(typeof(LineTextStyle),style),"Choose an available linedef text style.");
   Bin.Require(text!=null,"Enter the linedef text.");
   text=text.Replace("\r\n","\n").Replace('\r','\n');
   Bin.Require(text.All(c=>c=='\n'||c>=32&&c<=126),"Linedef text uses printable ASCII characters and line breaks.");
   string visual=style==LineTextStyle.StoryOverlay?text:text.ToUpperInvariant();
   if(style!=LineTextStyle.StoryOverlay)Bin.Require(visual.All(c=>c=='\n'||c>=32&&c<=90),"The small red Doom font supports spaces, punctuation, numbers and letters through Z. Use story text for other punctuation.");
   int columns=style==LineTextStyle.StoryOverlay?26:27;var rows=new List<string>();
   foreach(string paragraph in visual.Split('\n')){
    string remaining=paragraph;
    while(remaining.Length>columns){
     int split=remaining.LastIndexOf(' ',columns,columns+1);
     if(split<=0){rows.Add(remaining.Substring(0,columns));remaining=remaining.Substring(columns);}
     else{rows.Add(remaining.Substring(0,split));remaining=remaining.Substring(split+1);}
    }
    rows.Add(remaining);
   }
   int maxRows=style==LineTextStyle.StoryOverlay?15:18;
   Bin.Require(rows.Count<=maxRows,"This message needs "+rows.Count+" rows; the selected style fits "+maxRows+". Shorten it or use fewer line breaks.");
   var result=new LineTextLayout{Style=style,Lines=rows.ToArray()};
   int top=style==LineTextStyle.RedCentered?(Height-rows.Count*8)/2:style==LineTextStyle.StoryOverlay?24:0;
   int revealIndex=0;for(int row=0;row<rows.Count;row++){
    int left=style==LineTextStyle.RedCentered?(Width-rows[row].Length*8)/2:style==LineTextStyle.StoryOverlay?4:0;
    for(int col=0;col<rows[row].Length;col++){revealIndex++;if(rows[row][col]!=' ')result.Glyphs.Add(new LineTextGlyph{X=left+col*8,Y=top+row*8,Character=rows[row][col],RevealIndex=revealIndex});}
   }
   return result;
  }
 }
}
