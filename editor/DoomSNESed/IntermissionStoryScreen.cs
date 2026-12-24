namespace DoomSNESed {
 // Skip the episode-only transfer/fade/text path before its PHX. Re-enter the
 // native progression branch with the same 8-bit A / 16-bit index widths that
 // the text path normally leaves. The location option and E3 exit stay native.
 public static class IntermissionStoryScreen {
  public const string Key="screens.intermission.showStoryScreen";
  public const int Hook=0x1f5a21;
  static readonly byte[] Native={0xda,0xa2,0x72,0x5d,0xa9,0x5f,0};
  static readonly byte[] Skip={0xe2,0x20,0x4c,0x88,0x5a,0xea,0xea};
  internal static bool NeedsDirectPlayback(byte[] bytes){return Bin.Matches(bytes,Hook,Skip);}
  public static bool Read(byte[] bytes){
   IntermissionBehavior.Read(bytes);
   Bin.Require(Bin.Matches(bytes,Hook+7,new byte[]{0x22,0xb3,0xfd,0x49})&&
    Bin.Matches(bytes,0x1f5a3d,new byte[]{0xfa,0x86,0x18}),"Unsupported episode-screen transfer context.");
   bool show=Bin.Matches(bytes,Hook,Native);
   Bin.Require(show||Bin.Matches(bytes,Hook,Skip),"Unsupported episode-screen visibility patch.");return show;
  }
  public static bool Get(EngineSettings settings,byte[] bytes){bool baseline=Read(bytes);int value;
   return settings.Values!=null&&settings.Values.TryGetValue(Key,out value)?value!=0:baseline;
  }
  public static void Set(EngineSettings settings,byte[] bytes,bool show){bool baseline=Read(bytes);
   if(settings.Values==null)settings.Values=new System.Collections.Generic.Dictionary<string,int>();
   if(show==baseline)settings.Values.Remove(Key);else settings.Values[Key]=show?1:0;
  }
  public static void Apply(Rom rom,byte[] target){int value;
   if(!rom.Project.Engine.Values.TryGetValue(Key,out value))return;
   Read(rom.Bytes);Bin.Require(value==0||value==1,"Invalid episode-screen visibility setting.");
   byte[] code=value==1?Native:Skip;
   for(int i=0;i<code.Length;i++){if(target[Hook+i]!=code[i])rom.Budget.EnginePatched++;target[Hook+i]=code[i];}
  }
 }
}
