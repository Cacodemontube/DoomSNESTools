using System.ComponentModel;
namespace DoomSNESed {
 public static class IntermissionBehavior {
  public const string Key="screens.intermission.showLocation";
  public const int Results=0x1f5a1e,Story=0x1f5a88;
  static readonly byte[] ResultNative={0x4c,0xc4,0x5a},StoryNative={0xad,0xd1,6},Skip={0x4c,0x8f,0x5a};
  public static bool Read(byte[] b){
   Bin.Require(!RomLayout.SourceBuilt(b),"Intermission transitions for relocated engines are not verified.");
   Bin.Require(Bin.Matches(b,Results-10,new byte[]{0xae,0x18,0x42,0xd0,0xfb,0xae,0x18,0x42,0xf0,0xfb})&&Bin.Matches(b,Story-10,new byte[]{0xae,0x18,0x42,0xd0,0xfb,0xae,0x18,0x42,0xf0,0xfb})&&Bin.Matches(b,Story+3,new byte[]{0xc9,0x1b,0xd0,5,0xc2,0x20,0x4c,0x76,0x5c})&&Bin.Matches(b,0x1f5c76,new byte[]{0xa9,0x24,0,0xa0,1,2,0x22,0x6e,0x31,0x5c,0x5c,0xc2,0xff,0x52}),"Unsupported native intermission transitions.");
   bool show=Bin.Matches(b,Results,ResultNative)&&Bin.Matches(b,Story,StoryNative);Bin.Require(show||Bin.Matches(b,Results,Skip)&&Bin.Matches(b,Story,Skip),"Inconsistent intermission location-screen patches.");return show;
  }
  public static bool Get(EngineSettings s,byte[] b){bool original=Read(b);int v;return s.Values!=null&&s.Values.TryGetValue(Key,out v)?v!=0:original;}
  public static void Set(EngineSettings s,byte[] b,bool show){bool original=Read(b);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(show==original)s.Values.Remove(Key);else s.Values[Key]=show?1:0;}
  public static void Apply(Rom rom,byte[] target){int v;if(!rom.Project.Engine.Values.TryGetValue(Key,out v))return;Read(rom.Bytes);Bin.Require(v==0||v==1,"Invalid intermission location-screen setting.");foreach(int p in new[]{Results,Story}){byte[] bytes=v==0?Skip:p==Results?ResultNative:StoryNative;for(int i=0;i<3;i++){if(target[p+i]!=bytes[i])rom.Budget.EnginePatched++;target[p+i]=bytes[i];}}}
 }
 public sealed class IntermissionProperties {
  readonly EngineSettings settings;readonly byte[] bytes;
  public IntermissionProperties(EngineSettings s,byte[] b){settings=s;bytes=b;IntermissionBehavior.Read(b);}
  [Category("Intermission"),DisplayName("Show map results"),Description("Show ordinary map completion statistics. Turning this off preserves episode story text and the separate location-screen choice. Uses a shared 48-byte ROM reservation, retained when re-enabled.")]
  public bool Results{get{return IntermissionResults.Get(settings,bytes);}set{IntermissionResults.Set(settings,bytes,value);}}
  [Category("Episode endings"),DisplayName("Show episode ending screen"),Description("Show the episode background, story typing and confirmation. Turning this off skips that complete screen before its background is displayed. The separate you-are-here option still applies; episode progression and the final game-ending flow are preserved. Uses existing ROM bytes.")]
  public bool StoryScreen{get{return IntermissionStoryScreen.Get(settings,bytes);}set{IntermissionStoryScreen.Set(settings,bytes,value);}}
  [Category("Episode endings"),DisplayName("Show episode story text"),Description("Applies when Show episode ending screen is enabled. Type the episode-ending story and wait for confirmation. Turning this off skips typing and that confirmation while retaining background setup/fades and normal episode progression. The separate location-screen choice still applies. Uses existing ROM bytes.")]
  public bool StoryText{get{return IntermissionStory.Get(settings,bytes);}set{IntermissionStory.Set(settings,bytes,value);}}
  [Category("Intermission"),DisplayName("Show you-are-here screen"),Description("After map results or episode story text, show the native location map and blinking marker. Turning this off retains results and story text, then uses the native music-stop/fade exit to continue. Uses existing ROM bytes.")]
  public bool Location{get{return IntermissionBehavior.Get(settings,bytes);}set{IntermissionBehavior.Set(settings,bytes,value);}}
 }
}
