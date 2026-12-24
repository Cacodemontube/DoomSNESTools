namespace DoomSNESed {
 public static class CompanyLogo {
  public const string Key="screens.companyLogo.show";
  public const int Call=0x0eff6e,Timer=0x0eff75;
  static readonly byte[] ShowCall={0x22,0x9b,0xff,0x52},SkipCall={0xea,0xea,0xea,0xea};
  public static bool Read(byte[] b){
   Bin.Require(!RomLayout.SourceBuilt(b),"Startup-logo mapping for relocated engines is not verified.");
   Bin.Require((Bin.Matches(b,0x0effdf,new byte[]{0x22,0x70,0xf5,0x5f})&&(Bin.Matches(b,SculpturedIntroAllocation.Hook,SculpturedIntroAllocation.Native)||SculpturedIntroAllocation.Find(b)!=null)&&Bin.Matches(b,0xeffe7,new byte[]{0x4c,0xee,0xff}))&&Bin.Matches(b,0x0eff72,new byte[]{0xc2,0x30,0xa2})&&Bin.Matches(b,0x0eff77,new byte[]{0xcb,0xca,0x10,0xfc,0xa9,0x24,0,0xa0,1,2,0x22,0x6e,0x31,0x5c,0x5c,0xc2,0xff,0x52}),"Unsupported company-logo display sequence.");
   bool show=Bin.Matches(b,Call,ShowCall);Bin.Require((show&&Bin.U16(b,Timer)==179)||(Bin.Matches(b,Call,SkipCall)&&Bin.U16(b,Timer)==0),"Unsupported company-logo display/wait patch.");return show;
  }
  public static bool Get(EngineSettings s,byte[] b){bool original=Read(b);int v;return s.Values!=null&&s.Values.TryGetValue(Key,out v)?v!=0:original;}
  public static void Set(EngineSettings s,byte[] b,bool show){bool original=Read(b);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(original==show)s.Values.Remove(Key);else s.Values[Key]=show?1:0;}
  // Keep all original initialization and asset/music setup. Suppress ScreenOn
  // and reduce the display wait to one native field; retain the exit path.
  public static void Apply(Rom rom,byte[] target){int v;if(!rom.Project.Engine.Values.TryGetValue(Key,out v))return;Read(rom.Bytes);Bin.Require(v==0||v==1,"Invalid company-logo setting.");var code=v==1?ShowCall:SkipCall;for(int i=0;i<code.Length;i++){if(target[Call+i]!=code[i])rom.Budget.EnginePatched++;target[Call+i]=code[i];}int timer=v==1?179:0;for(int i=0;i<2;i++){byte value=(byte)(timer>>(i*8));if(target[Timer+i]!=value)rom.Budget.EnginePatched++;target[Timer+i]=value;}}
 }
}