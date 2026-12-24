namespace DoomSNESed {
 public static class IntermissionStory {
  public const string Key="screens.intermission.showStoryText";public const int Hook=0x1f5a47;
  static readonly byte[] Native={0xa5,0x1c,0xcb},Skip={0x4c,0x88,0x5a};
  public static bool Read(byte[] b){
   IntermissionBehavior.Read(b);Bin.Require(Bin.Matches(b,Hook-5,new byte[]{0x85,0x1a,0xa0,0xff,0xff})&&Bin.Matches(b,Hook+3,new byte[]{0x3a,0x10,0xfc,0xc8,0xb7,0x18,0x30,0x2c,0xd0,0x0c}),"Unsupported episode-text typing context.");
   bool show=Bin.Matches(b,Hook,Native);Bin.Require(show||Bin.Matches(b,Hook,Skip),"Unsupported episode-text visibility patch.");return show;
  }
  public static bool Get(EngineSettings s,byte[] b){bool baseline=Read(b);int value;return s.Values!=null&&s.Values.TryGetValue(Key,out value)?value!=0:baseline;}
  public static void Set(EngineSettings s,byte[] b,bool show){bool baseline=Read(b);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(show==baseline)s.Values.Remove(Key);else s.Values[Key]=show?1:0;}
  public static void Apply(Rom rom,byte[] target){int value;if(!rom.Project.Engine.Values.TryGetValue(Key,out value))return;Read(rom.Bytes);Bin.Require(value==0||value==1,"Invalid episode-text visibility setting.");var code=value==1?Native:Skip;for(int i=0;i<3;i++){if(target[Hook+i]!=code[i])rom.Budget.EnginePatched++;target[Hook+i]=code[i];}}
 }
}
