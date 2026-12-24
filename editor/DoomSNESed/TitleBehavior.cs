using System;using System.ComponentModel;
namespace DoomSNESed {
 public static class TitleBehavior {
  public const string Key="screens.title.waitForButton",IdleKey="screens.title.idleFrames";public const int Branch=0x1ff01e,IdleOperand=0x1ff015;
  static readonly byte[] Signature={0xad,0xf4,6,0xd0,0xfb,0xa2,0x67,1,0xad,0xf4,6,0xd0,4,0xcb,0xca,0x10,0xf7};
  public static bool Read(byte[] b){b=NativeDemoAllocation.UnwrapActive(b);Bin.Require(!RomLayout.SourceBuilt(b),"Title-loop mapping for relocated engines is not verified.");var allocation=TitleMenuAllocation.Find(b);bool owned=allocation!=null&&allocation.Enabled;for(int i=0;i<Signature.Length;i++){if(i==6||i==7||owned&&i>=8&&i<=10)continue;Bin.Require(i==15?(b[0x1ff00f+i]==0x10||b[0x1ff00f+i]==0x80):b[0x1ff00f+i]==Signature[i],"Unsupported title input/timeout loop.");}Bin.Require(Bin.U16(b,IdleOperand)<=32767,"Unsupported signed title countdown.");return b[Branch]==0x80&&!(owned&&allocation.Maps!=0&&!allocation.PostTitle);}
  public static int IdleFrames(EngineSettings s,byte[] b){Read(b);int value;return s.Values!=null&&s.Values.TryGetValue(IdleKey,out value)?value:Bin.U16(b,IdleOperand)+1;}
  public static void SetIdleFrames(EngineSettings s,byte[] b,int value){Read(b);Bin.Require(value>=1&&value<=32768,"Title idle delay must be 1..32768 video frames.");if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==Bin.U16(b,IdleOperand)+1)s.Values.Remove(IdleKey);else s.Values[IdleKey]=value;}
  public static bool Get(EngineSettings s,byte[] b){bool original=Read(b);if(TitleMenuSettings.Get(s,b))return true;int value;return s.Values!=null&&s.Values.TryGetValue(Key,out value)?value!=0:original;}
  public static void Set(EngineSettings s,byte[] b,bool value){bool original=Read(b);if(!value&&TitleMenuSettings.Get(s,b))TitleMenuSettings.Set(s,b,false);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(Key);else s.Values[Key]=value?1:0;}
  public static void Apply(Rom rom,byte[] target){int value,frames;bool wait=rom.Project.Engine.Values.TryGetValue(Key,out value),idle=rom.Project.Engine.Values.TryGetValue(IdleKey,out frames);if(!wait&&!idle)return;Read(rom.Bytes);if(idle){Bin.Require(frames>=1&&frames<=32768,"Invalid title idle delay.");int encoded=frames-1;for(int i=0;i<2;i++)if(target[IdleOperand+i]!=(byte)(encoded>>(i*8)))rom.Budget.EnginePatched++;Bin.W16(target,IdleOperand,encoded);}if(wait){Bin.Require(value==0||value==1,"Invalid title wait setting.");byte code=(byte)(TitleMenuSettings.Get(rom.Project.Engine,rom.Bytes)||value==1?0x80:0x10);if(target[Branch]!=code)rom.Budget.EnginePatched++;target[Branch]=code;}}
 }
 public sealed class TitleProperties {
  readonly EngineSettings settings;readonly byte[] bytes;public TitleProperties(EngineSettings s,byte[] b){settings=s;bytes=b;TitleBehavior.Read(b);}
  [Category("Title screen"),DisplayName("Wait for button"),Description("Keep the native title screen visible until a controller button is pressed. Existing release-before-press handling and dismissal/fade behavior are retained. Off restores the native timeout and disables the title-screen menu.")]
  public bool Wait {get{return TitleBehavior.Get(settings,bytes);}set{TitleBehavior.Set(settings,bytes,value);if(value)NativeDemoOptions.DisableForTitle(settings,bytes);}}
  [Category("Title screen"),DisplayName("Idle delay (seconds)"),Description("Native title countdown before continuing without a button. Default 6 seconds at 60 Hz. Rounded to one video frame; range 1 frame through 32768 frames (about 546 seconds). Ignored while Wait for button or Title-screen menu is enabled. Configured demo playback begins after this countdown; enable it under Demo playback.")]
  public decimal IdleSeconds {get{return TitleBehavior.IdleFrames(settings,bytes)/60m;}set{Bin.Require(value>0&&value<=32768m/60m,"Title idle delay must be positive and no longer than 32768 video frames.");TitleBehavior.SetIdleFrames(settings,bytes,(int)decimal.Round(value*60m,0,MidpointRounding.AwayFromZero));}}
  [Category("Title screen"),DisplayName("Title-screen menu"),Description("Start opens the title menu. Use the D-pad and A to choose New Game or toggle audio. B closes it. Uses 2,353 ROM bytes plus the shared 272-byte pause menu. This turns off the separate XBAND list. Turn on XBAND level select in XBAND practice for a map list after the title.")]
  public bool Menu {get{return TitleMenuSettings.Get(settings,bytes);}set{TitleMenuSettings.Set(settings,bytes,value);if(value)NativeDemoOptions.DisableForTitle(settings,bytes);}}
  [Category("Startup"),DisplayName("Show Sculptured Software logo"),Description("Show the original light-sweep logo animation after the company sequence. The company logo can be hidden separately. Enable Sculptured Software logo sound to play the original cue as the light moves across the logo. First installation uses 5,638 ROM bytes with or without sound. Use Analyze to check available space. Disabling retains its reservation for safe reopening and repacking.")]
  public bool SculpturedLogo{get{return SculpturedIntroSettings.Get(settings,bytes);}set{SculpturedIntroSettings.Set(settings,bytes,value);}}
  [Category("Startup"),DisplayName("Sculptured Software logo sound"),RefreshProperties(RefreshProperties.All),Description("Play the original logo1 sound effect as the light sweep begins. Turning this on also shows the Sculptured Software logo. It uses the existing sound bank and adds no space to the animation. Company music is independent.")]
  public bool SculpturedSound {get{return SculpturedIntroSettings.GetSound(settings,bytes);}set{SculpturedIntroSettings.SetSound(settings,bytes,value);}}
  [Category("Startup"),DisplayName("Show company logo"),Description("Show the Williams/company logo during startup. Turning this off preserves the copyright screen and retains all startup hardware/music initialization before continuing to the title. Uses existing ROM bytes.")]
  public bool Logo {get{return CompanyLogo.Get(settings,bytes);}set{CompanyLogo.Set(settings,bytes,value);}}
 }
}





