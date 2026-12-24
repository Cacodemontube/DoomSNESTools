using System;using System.Collections.Generic;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 public enum ViewBobCycle {Fast=32,Normal=64,Slow=128,VerySlow=256}
 public static class ViewBob {
  public const string AmplitudeKey="player.viewBob.amplitude",CycleKey="player.viewBob.cycle";
  public static bool Resolve(string key){return key==AmplitudeKey||key==CycleKey;}
  static int[] Original(byte[] bytes){Bin.Require(!RomLayout.SourceBuilt(bytes),"Camera bob mappings for relocated source engines are not verified.");byte[] tail={0x42,0x3e,0xa0,0x14,0x22,0x3e,0x5c,0x42,0x3e,0xa0,0xe9};Bin.Require(Bin.Matches(bytes,0x55fc,tail),"Unsupported native camera continuation.");if(Bin.Matches(bytes,ViewBobCode.Hook,ViewBobCode.Native))return new[]{0,64};var blob=EngineStorage.Owned(bytes).FirstOrDefault(b=>b.Kind==EngineStorage.ViewBobKind&&b.Pointers.Length>0);Bin.Require(blob!=null,"Unsupported camera bob bridge.");return ViewBobCode.Read(bytes,blob.InitialAddress+16);}
  public static int Get(EngineSettings s,byte[] bytes,bool cycle){int[] prior=Original(bytes);int value;return s.Values!=null&&s.Values.TryGetValue(cycle?CycleKey:AmplitudeKey,out value)?value:prior[cycle?1:0];}
  public static void Set(EngineSettings s,byte[] bytes,bool cycle,int value){Bin.Require(cycle?Enum.IsDefined(typeof(ViewBobCycle),value):(value>=0&&value<=16),"Choose camera bob amplitude 0..16 or a native cycle.");int baseline=Original(bytes)[cycle?1:0];if(s.Values==null)s.Values=new Dictionary<string,int>();string key=cycle?CycleKey:AmplitudeKey;if(value==baseline)s.Values.Remove(key);else s.Values[key]=value;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){bool changed=rom.Project.Engine.Values.Keys.Any(Resolve),repair=ViewBobAim.NeedsRepair(rom.Bytes)||ViewBobCode.NeedsWalkingRepair(rom.Bytes);if(!changed&&!repair)return;int amplitude=Get(rom.Project.Engine,rom.Bytes,false),cycle=Get(rom.Project.Engine,rom.Bytes,true);byte[] code=ViewBobCode.Build(amplitude,cycle);if(amplitude==0&&!EngineStorage.Owned(rom.Bytes).Any(b=>b.Kind==EngineStorage.ViewBobKind&&b.Pointers.Length>0))return;ViewBobAim.VerifySites(rom.Bytes);int[] pointers=amplitude>0?new[]{ViewBobCode.Hook+3,ViewBobAimCode.ProjectileHook+3,ViewBobAimCode.MeleeHook+3}:new[]{ViewBobCode.Hook+3};EngineStorage.Allocate(rom,target,free,code,EngineStorage.ViewBobKind,31,pointers);}
 }
 public sealed class ViewBobProperties {
  readonly EngineSettings settings;readonly byte[] bytes;public ViewBobProperties(EngineSettings s,byte[] b){settings=s;bytes=b;ViewBob.Get(s,b,false);}
  [Category("Camera bob"),DisplayName("Enabled"),RefreshProperties(RefreshProperties.All),Description("Adds vertical walking camera motion. Does not change collision height, the stored eye-height value or weapon bob. Skips dead/airborne players and clamps below the ceiling. Camera and aim helpers share the existing 272-byte allocation. Camera offsets are canceled in native projectile/melee height checks.")]
  public bool Enabled {get{return ViewBob.Get(settings,bytes,false)>0;}set{ViewBob.Set(settings,bytes,false,value?Math.Max(1,Maximum==0?4:Maximum):0);}}
  [Category("Camera bob"),DisplayName("Maximum amplitude"),RefreshProperties(RefreshProperties.All),Description("Severity in native height units 0..16; zero disables bob. Actual motion scales with squared horizontal velocity, reaching the chosen peak at normal walking speed, independently of weapon bob. Ceiling/feet clearance limits the visible amplitude.")]
  public int Maximum {get{return ViewBob.Get(settings,bytes,false);}set{ViewBob.Set(settings,bytes,false,value);}}
  [Category("Camera bob"),DisplayName("Cycle speed"),Description("One full up/down cycle in 32, 64, 128 or 256 vertical blanks. Normal (64) is about 1.07 seconds on NTSC. Native simulation samples the motion; low frame rates can make it less smooth.")]
  public ViewBobCycle Cycle {get{return (ViewBobCycle)ViewBob.Get(settings,bytes,true);}set{ViewBob.Set(settings,bytes,true,(int)value);}}
 }
}


