using System;using System.Linq;using System.Collections.Generic;using System.ComponentModel;
namespace DoomSNESed {
 public sealed class EnemyAnimationTarget {public EnemyDefinition Enemy;}
 public static class EnemyAnimationTiming {
  public static string Key(EnemyDefinition e,EnemyPose pose){return "enemy."+e.Key+".animation."+pose.ToString().ToLowerInvariant()+".percent";}
  public static bool Resolve(string key){return EnemyEngine.Enemies.Any(e=>Enum.GetValues(typeof(EnemyPose)).Cast<EnemyPose>().Any(p=>key==Key(e,p)));}
  public static int Get(EngineSettings s,EnemyDefinition e,EnemyPose pose){int value;return s.Values!=null&&s.Values.TryGetValue(Key(e,pose),out value)?value:100;}
  static int Scale(int ticks,int percent){Bin.Require(percent>=25&&percent<=400,"Animation speed is 25..400 percent of the loaded ROM.");int value=Math.Max(1,(ticks*100+percent/2)/percent);Bin.Require(value<=127,"This speed would exceed a native frame's127-tick limit. Choose a faster speed.");return value;}
  public static Dictionary<int,int> Plan(EngineSettings s,byte[] b){
   var result=new Dictionary<int,int>();if(s==null||s.Values==null)return result;
   foreach(var enemy in EnemyEngine.Enemies)foreach(EnemyPose pose in Enum.GetValues(typeof(EnemyPose))){int percent;if(!s.Values.TryGetValue(Key(enemy,pose),out percent))continue;
    foreach(var frame in EnemyAnimation.Read(b,enemy,pose)){int value=Scale(frame.Ticks,percent),prior;Bin.Require(!result.TryGetValue(frame.Address,out prior)||prior==value,"Two animation settings assign different timing to a shared frame. Use matching speeds for the linked poses.");result[frame.Address]=value;}
   }return result;
  }
  public static void Set(EngineSettings s,byte[] b,EnemyDefinition e,EnemyPose pose,int percent){Bin.Require(percent>=25&&percent<=400,"Animation speed is 25..400 percent of the loaded ROM.");var staged=new EngineSettings();foreach(var pair in s.Values??new Dictionary<string,int>())staged.Values[pair.Key]=pair.Value;if(percent==100)staged.Values.Remove(Key(e,pose));else staged.Values[Key(e,pose)]=percent;Plan(staged,b);if(s.Values==null)s.Values=new Dictionary<string,int>();if(percent==100)s.Values.Remove(Key(e,pose));else s.Values[Key(e,pose)]=percent;}
  public static List<EnemyAnimationFrame> Read(EngineSettings s,byte[] b,EnemyDefinition e,EnemyPose pose){var plan=Plan(s,b);var frames=EnemyAnimation.Read(b,e,pose);foreach(var frame in frames){int value;if(plan.TryGetValue(frame.Address,out value))frame.Ticks=value;}return frames;}
  public static void Apply(Rom rom,byte[] target){foreach(var pair in Plan(rom.Project.Engine,rom.Bytes))if(target[pair.Key]!=pair.Value){target[pair.Key]=(byte)pair.Value;rom.Budget.EnginePatched++;}}
 }
 public sealed class EnemyAnimationProperties {
  readonly EngineSettings settings;readonly byte[] rom;readonly EnemyDefinition enemy;
  public EnemyAnimationProperties(EngineSettings s,byte[] b,EnemyDefinition e){settings=s;rom=b;enemy=e;}
  int Get(EnemyPose p){return EnemyAnimationTiming.Get(settings,enemy,p);}void Set(EnemyPose p,int v){EnemyAnimationTiming.Set(settings,rom,enemy,p,v);}
  [Category("Animation speed (%)"),Description("Relative to the loaded ROM:200 is twice as fast;50 is half speed. Native frames have1..127 ticks. Uses existing ROM space. Imported ROM timing becomes its new100% baseline.")]
  public int Idle{get{return Get(EnemyPose.Idle);}set{Set(EnemyPose.Idle,value);}}
  [Category("Animation speed (%)")]
  public int Walk{get{return Get(EnemyPose.Walk);}set{Set(EnemyPose.Walk,value);}}
  [Category("Animation speed (%)"),Description("Changes attack frame delays and therefore attack-event timing. Preserves event order, attack types and range decisions.")]
  public int Attack{get{return Get(EnemyPose.Attack);}set{Set(EnemyPose.Attack,value);}}
  [Category("Animation speed (%)")]
  public int Pain{get{return Get(EnemyPose.Pain);}set{Set(EnemyPose.Pain,value);}}
  [Category("Animation speed (%)")]
  public int Death{get{return Get(EnemyPose.Death);}set{Set(EnemyPose.Death,value);}}
 }
}
