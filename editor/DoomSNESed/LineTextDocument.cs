using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public sealed class LineTextBinding {public int Slot,Line,Message,StartX,StartY,EndX,EndY;public LineTextActivation Activation;}
 public sealed class LineTextMessageSpec {public LineTextStyle Style;public bool Once;public int Duration;}
 // Version1 remains readable. Version2 adds per-line activation, independent
 // message display settings and a standalone secret notification.
 public sealed class LineTextDocument {
  public const int Action=255;public const string SecretText="A secret is revealed!";public int Version=1,SecretMessage,RevealRevision;public LineTextOptions Options=new LineTextOptions();
  public List<string> Texts=new List<string>();public List<LineTextBinding> Bindings=new List<LineTextBinding>();public List<LineTextMessageSpec> Messages=new List<LineTextMessageSpec>();
  public static bool IsAction(int type){return type>=252&&type<=255;}
  public static LineTextActivation ModeForType(int type){Bin.Require(IsAction(type),"Choose a text linedef action.");return(LineTextActivation)(256-type);}
  public static int TypeForMode(LineTextActivation mode){Bin.Require(mode>=LineTextActivation.W1&&mode<=LineTextActivation.SR,"Choose W1, WR, S1 or SR.");return 256-(int)mode;}
  public static LineTextActivation Mode(Wall wall,LineTextOptions options){return wall.TextActivation.HasValue&&wall.TextActivation!=LineTextActivation.Legacy?wall.TextActivation.Value:wall.Type!=Action?ModeForType(wall.Type):(options.Once?LineTextActivation.W1:LineTextActivation.WR);}
  public static bool IsOnce(LineTextActivation mode){return mode==LineTextActivation.W1||mode==LineTextActivation.S1;}
  public static bool IsUse(LineTextActivation mode){return mode==LineTextActivation.S1||mode==LineTextActivation.SR;}
  public bool HasUse{get{return Version>=2&&Bindings.Any(b=>IsUse(b.Activation));}}
  public bool RenderEnabled{get{return Options.Enabled||SecretMessage!=0;}}
  public LineTextMessageSpec Spec(int index){return Version==1?new LineTextMessageSpec{Style=Options.Style,Once=Options.Once,Duration=Options.Duration}:Messages[index];}
  public LineTextLayout Layout(int index){return LineTextLayout.Create(Texts[index],Spec(index).Style);}
  public int TotalDuration(int index){var spec=Spec(index);return spec.Duration+(Version>=2&&spec.Style==LineTextStyle.StoryOverlay?Layout(index).CharacterCount*LineTextReveal.FramesPerCharacter:0);}
  public void Validate(){
   Bin.Require((Version==1||Version==2)&&Options!=null&&Texts!=null&&Bindings!=null&&Texts.Count<=255&&Bindings.Count<=65535&&RevealRevision>=0&&RevealRevision<=1,"Incomplete linedef text document.");Options.Validate();
   Bin.Require(Version==1?SecretMessage==0&&Texts.Distinct(StringComparer.Ordinal).Count()==Texts.Count:Messages!=null&&Messages.Count==Texts.Count,"Linedef message settings differ from their text records.");
   if(Version==2)Bin.Require(SecretMessage>=0&&SecretMessage<=Texts.Count&&(SecretMessage!=0)==(Options.SecretNotification!=SecretTextNotification.Disabled),"Secret notification identity differs from its settings.");
   for(int i=0;i<Texts.Count;i++){var spec=Spec(i);Bin.Require(spec!=null&&Enum.IsDefined(typeof(LineTextStyle),spec.Style)&&spec.Duration>=1&&spec.Duration<=32767&&TotalDuration(i)<=32767,"Text reveal and hold duration exceed the native timer. Reduce the hold duration.");Layout(i);}
   var lines=new HashSet<string>();foreach(var b in Bindings){Bin.Require(b!=null&&b.Slot>=0&&b.Slot<27&&b.Line>=0&&b.Line<=65535&&b.Message>=1&&b.Message<=Texts.Count&&new[]{b.StartX,b.StartY,b.EndX,b.EndY}.All(v=>v>=Int16.MinValue&&v<=Int16.MaxValue)&&lines.Add(b.Slot+":"+b.Line),"Invalid or duplicate linedef text binding.");if(Version==2)Bin.Require(b.Activation>=LineTextActivation.W1&&b.Activation<=LineTextActivation.SR&&IsOnce(b.Activation)==Spec(b.Message-1).Once&&b.Message!=SecretMessage,"Text activation differs from its message record.");}
   Bin.Require(Enumerable.Range(1,Texts.Count).All(id=>id==SecretMessage||Bindings.Any(b=>b.Message==id)),"Linedef text document contains an unbound message.");
   if(Version==2&&SecretMessage!=0){var spec=Spec(SecretMessage-1);Bin.Require(Texts[SecretMessage-1]==SecretText&&!spec.Once&&spec.Duration==Options.SecretDuration&&spec.Style==(Options.SecretNotification==SecretTextNotification.Centered?LineTextStyle.RedCentered:LineTextStyle.RedUpperLeft),"Secret notification text/style differs from its settings.");}
  }
  public static LineTextDocument Capture(LineTextOptions options,IEnumerable<Map> maps){
   Bin.Require(maps!=null,"Choose the maps for linedef text.");var result=new LineTextDocument{Version=2,RevealRevision=1};if(options!=null)result.Options=ProjectJson.Create().Deserialize<LineTextOptions>(ProjectJson.Create().Serialize(options));
   var ids=new Dictionary<string,int>(StringComparer.Ordinal);Func<string,LineTextMessageSpec,int> add=(text,spec)=>{string key=ProjectJson.Create().Serialize(new{text,spec});int id;if(!ids.TryGetValue(key,out id)){id=result.Texts.Count+1;ids.Add(key,id);result.Texts.Add(text);result.Messages.Add(spec);}return id;};
   foreach(Map map in maps.OrderBy(m=>m.Slot))for(int i=0;i<map.Walls.Count;i++){Wall wall=map.Walls[i];if(!IsAction(wall.Type))continue;Bin.Require(wall.TextTrigger!=null,"Line "+i+" in "+map.Name+" uses a private text action without tool-authored text.");Bin.Require(wall.Start>=0&&wall.Start<map.Vertices.Count&&wall.End>=0&&wall.End<map.Vertices.Count,"Text trigger has invalid endpoints.");var mode=Mode(wall,result.Options);int id=add(wall.TextTrigger,new LineTextMessageSpec{Style=result.Options.Style,Once=IsOnce(mode),Duration=result.Options.Duration});Point a=map.Vertices[wall.Start],z=map.Vertices[wall.End];result.Bindings.Add(new LineTextBinding{Slot=map.Slot,Line=i,Message=id,Activation=mode,StartX=a.X,StartY=a.Y,EndX=z.X,EndY=z.Y});}
   if(result.Options.SecretNotification!=SecretTextNotification.Disabled)result.SecretMessage=add(SecretText,new LineTextMessageSpec{Style=result.Options.SecretNotification==SecretTextNotification.Centered?LineTextStyle.RedCentered:LineTextStyle.RedUpperLeft,Once=false,Duration=result.Options.SecretDuration});
   result.Validate();return result;
  }
  public void Restore(Map map){
   Validate();var pending=new List<KeyValuePair<Wall,LineTextBinding>>();foreach(var b in Bindings.Where(b=>b.Slot==map.Slot)){Bin.Require(b.Line<map.Walls.Count,"Linedef text metadata refers to a missing line.");Wall wall=map.Walls[b.Line];Bin.Require(wall.Start>=0&&wall.Start<map.Vertices.Count&&wall.End>=0&&wall.End<map.Vertices.Count,"Linedef text endpoints are invalid.");Point a=map.Vertices[wall.Start],z=map.Vertices[wall.End];Bin.Require(wall.Type==Action&&wall.Tag==b.Message&&a.X==b.StartX&&a.Y==b.StartY&&z.X==b.EndX&&z.Y==b.EndY,"Linedef text metadata differs from this ROM's native line.");pending.Add(new KeyValuePair<Wall,LineTextBinding>(wall,b));}
   foreach(var pair in pending){var binding=pair.Value;var mode=Version==1?(Options.Once?LineTextActivation.W1:LineTextActivation.WR):binding.Activation;pair.Key.TextTrigger=Texts[binding.Message-1];pair.Key.TextActivation=mode;pair.Key.Type=TypeForMode(mode);}
  }
 }
}
