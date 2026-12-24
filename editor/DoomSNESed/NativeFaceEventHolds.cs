using System;using System.Collections.Generic;
namespace DoomSNESed {
 // Upgrade only the old ten-tick defaults. Explicit frame/legacy timing
 // settings and previously customized ROM durations retain their values.
 public static class NativeFaceEventHolds {
  static bool Eligible(EngineSettings s,byte[] source,int list){return source[NativeFaceAnimations.Starts[list]+1]==10&&(s.Values==null||!s.Values.ContainsKey(NativeFaceAnimations.Prefix+list+".0.ticks")&&!s.Values.ContainsKey(NativeFeedbackTiming.Prefix+(list+2)));}
  static int Hold(int list){return list>=6&&list<=10?120:60;}
  public static void Stage(EngineSettings s,byte[] source){NativeFaceAnimations.Validate(source);for(int list=1;list<=15;list++)if(Eligible(s,source,list))NativeFaceAnimations.Set(s,source,list,0,true,Hold(list));}
  public static int Apply(EngineSettings s,byte[] source,byte[] target){int changes=0;for(int list=1;list<=15;list++)if(Eligible(s,source,list)){int p=NativeFaceAnimations.Starts[list]+1;byte value=(byte)Hold(list);if(target[p]!=value)changes++;target[p]=value;}return changes;}
 }
}
