using System;using System.ComponentModel;
namespace DoomSNESed {
 public enum WeaponBobAxes {Horizontal=1,Vertical=2,Both=3}
 public enum WeaponBobCycle {VeryFast=16,Fast=32,Normal=64,Slow=128}
 public static class WeaponBob {
  public const string MaximumKey="player.weaponBob.maximum",CycleKey="player.weaponBob.cycle",InvertKey="player.weaponBob.inverted",AxesKey="player.weaponBob.axes";
  public static bool Resolve(string key){return key==MaximumKey||key==CycleKey||key==InvertKey||key==AxesKey;}
  public static void Verify(byte[] b){Bin.Require(!RomLayout.SourceBuilt(b),"Weapon bob mappings for relocated engines are not verified.");Bin.Require(b[0x48a]==0xa1&&b[0x48b]<=126&&(b[0x48b]&1)==0&&b[0x48c]==0x3f&&b[0x48d]==0x61&&b[0x492]==0x3e&&b[0x493]==0xa0&&b[0x494]==0x1a,"Unsupported native sway limit.");int cycle=b[0x67d]+1;Bin.Require(b[0x679]==0x3d&&b[0x67a]==0xa0&&b[0x67b]==0xfc&&b[0x67c]==0xa1&&b[0x67e]==0x71&&b[0x67f]==0xa1&&Enum.IsDefined(typeof(WeaponBobCycle),cycle)&&b[0x680]==2048/cycle&&b[0x681]==0x11&&b[0x682]==0x3d&&b[0x683]==0x81,"Unsupported native sway cycle.");}
  public static bool OriginalInverted(byte[] b){Verify(b);Bin.Require(b[0x697]==0xf4&&b[0x698]==0xd1&&(b[0x699]==0xe4||b[0x699]==0xe8),"Unsupported native vertical bob table.");return b[0x699]==0xe8;}
  public static bool NeedsBaselineRepair(byte[] b){return !RomLayout.SourceBuilt(b)&&OriginalInverted(b)&&b[0x561]==96&&b[0x48b]>0;}
  static void VerifyBaseline(byte[] b){Bin.Require(b[0x560]==0xa0&&b[0x562]==0x51&&Bin.Matches(b,0x563,new byte[]{0x3e,0xa0,0xf1})&&(b[0x561]==96||b[0x561]==96+(OriginalInverted(b)?b[0x48b]/2:0)),"Unsupported native weapon resting position.");}
  public static bool Inverted(EngineSettings s,byte[] b){bool original=OriginalInverted(b);int value;if(s.Values==null||!s.Values.TryGetValue(InvertKey,out value))return original;Bin.Require(value==0||value==1,"Invalid inverted weapon bob setting.");return value!=0;}
  public static void SetInverted(EngineSettings s,byte[] b,bool value){bool original=OriginalInverted(b);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(InvertKey);else s.Values[InvertKey]=value?1:0;}
  public static WeaponBobAxes Axes(EngineSettings s,byte[] b){int value;if(s.Values!=null&&s.Values.TryGetValue(AxesKey,out value)){Bin.Require(value>=1&&value<=3,"Choose horizontal,vertical or both bob axes.");return (WeaponBobAxes)value;}var blob=WeaponFireBob.Blob(b);return blob==null?WeaponBobAxes.Both:(WeaponBobAxes)WeaponFireBobCode.ReadConfig(b,blob.InitialAddress+16)[3];}
  public static void SetAxes(EngineSettings s,byte[] b,WeaponBobAxes value){Bin.Require(Enum.IsDefined(typeof(WeaponBobAxes),value),"Choose horizontal,vertical or both bob axes.");if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==Axes(new EngineSettings(),b))s.Values.Remove(AxesKey);else s.Values[AxesKey]=(int)value;}
  public static int Get(EngineSettings s,byte[] b,bool cycle){Verify(b);int value;return s.Values!=null&&s.Values.TryGetValue(cycle?CycleKey:MaximumKey,out value)?value:cycle?b[0x67d]+1:b[0x48b]/2;}
  public static void Set(EngineSettings s,byte[] b,bool cycle,int value){Verify(b);Bin.Require(cycle?Enum.IsDefined(typeof(WeaponBobCycle),value):(value>=0&&value<=63),"Choose a native bob cycle or maximum amplitude0..63.");int original=cycle?b[0x67d]+1:b[0x48b]/2;if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(cycle?CycleKey:MaximumKey);else s.Values[cycle?CycleKey:MaximumKey]=value;}
  public static void Apply(Rom rom,byte[] target){int maximum,cycle;bool hasMax=rom.Project.Engine.Values.TryGetValue(MaximumKey,out maximum),hasCycle=rom.Project.Engine.Values.TryGetValue(CycleKey,out cycle);bool hasInvert=rom.Project.Engine.Values.ContainsKey(InvertKey);if(!hasMax&&!hasCycle&&!hasInvert&&!WeaponFireBob.NeedsProfileUpgrade(rom)&&!rom.Project.Engine.Values.ContainsKey(AxesKey)&&!rom.Project.Engine.Values.ContainsKey(WeaponFireBob.Key))return;Verify(rom.Bytes);VerifyBaseline(rom.Bytes);Action<int,int> write=(p,value)=>{if(target[p]!=value)rom.Budget.EnginePatched++;target[p]=(byte)value;};bool inverted=Inverted(rom.Project.Engine,rom.Bytes);write(0x561,96);if(hasInvert)write(0x699,inverted?0xe8:0xe4);if(hasMax){Bin.Require(maximum>=0&&maximum<=63,"Invalid weapon bob amplitude.");write(0x48b,maximum*2);}if(hasCycle){Bin.Require(Enum.IsDefined(typeof(WeaponBobCycle),cycle),"Invalid weapon bob cycle.");write(0x67d,cycle-1);write(0x680,2048/cycle);}}
 }
 public sealed class WeaponBobProperties {
  readonly EngineSettings settings;readonly byte[] bytes;public WeaponBobProperties(EngineSettings s,byte[] b){settings=s;bytes=b;WeaponBob.Verify(b);}
  [RefreshProperties(RefreshProperties.All),Category("Weapon bob"),DisplayName("Enabled"),Description("Zeroes/restores the native maximum sway for ready-state and optional firing bob. Re-enabling uses the loaded ROM amplitude, or17 when the loaded amplitude is zero. The firing-bob option remains selected when amplitude is disabled.")]
  public bool Enabled {get{return WeaponBob.Get(settings,bytes,false)>0;}set{if(!value)WeaponBob.Set(settings,bytes,false,0);else if(!Enabled)WeaponBob.Set(settings,bytes,false,Math.Max(1,bytes[0x48b]==0?17:bytes[0x48b]/2));}}
  [RefreshProperties(RefreshProperties.All),Category("Weapon bob"),DisplayName("Maximum amplitude"),Description("Maximum native bob amplitude0..63. Sway still scales with player movement below this cap; zero disables it. Native default17.")]
  public int Maximum {get{return WeaponBob.Get(settings,bytes,false);}set{WeaponBob.Set(settings,bytes,false,value);}}
  [Category("Weapon bob"),DisplayName("Movement axes"),Description("Choose horizontal-only,vertical-only or both axes while walking/running. Bob while firing uses the same axes when enabled. Raising/lowering and non-bobbing firing retain their own positioning."),RefreshProperties(RefreshProperties.All)]
  public WeaponBobAxes Axes {get{return WeaponBob.Axes(settings,bytes);}set{WeaponBob.SetAxes(settings,bytes,value);}}
  [Category("Weapon bob"),DisplayName("Cycle speed"),Description("VeryFast16, Fast32, Normal64 or Slow128 vertical blanks per complete cycle. Native default64 (~1.07seconds at60Hz). Also updates the optional firing waveform.")]
  public WeaponBobCycle Cycle {get{return (WeaponBobCycle)WeaponBob.Get(settings,bytes,true);}set{WeaponBob.Set(settings,bytes,true,(int)value);}}
  [Category("Weapon bob"),DisplayName("Invert vertical bob"),Description("Reverse the vertical movement with a movement-dependent correction. Idle and non-bobbing firing return to native height; the hand never rises above its normal top position. Horizontal sway and weapon timing stay native.")]
  public bool Inverted {get{return WeaponBob.Inverted(settings,bytes);}set{WeaponBob.SetInverted(settings,bytes,value);}}
  [Category("Weapon bob"),DisplayName("Bob while firing"),RefreshProperties(RefreshProperties.All),Description("Continue the movement-based native sway while firing. Uses the same amplitude and cycle as ready-state bob. Raising/lowering offsets and firing actions remain native. Requires native ROM helper space, counted by the storage meter; disabling retains the helper for reuse.")]
  public bool WhileFiring {get{return WeaponFireBob.Get(settings,bytes);}set{WeaponFireBob.Set(settings,bytes,value);}}
 }
}





