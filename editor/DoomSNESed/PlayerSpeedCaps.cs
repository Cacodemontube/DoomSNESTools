using System;
namespace DoomSNESed {
 public static class PlayerSpeedCaps {
  public const string WalkKey="player.movement.walkCap",RunKey="player.movement.runCap";
  public static bool Resolve(string key){return key==WalkKey||key==RunKey;}
  static int Baseline(EngineSettings s,byte[] bytes,bool run){PlayerMovement.Verify(bytes);int scale=100;bool scaled=s.Values!=null&&s.Values.TryGetValue(PlayerMovement.SpeedKey,out scale);return scaled?Math.Max(1,Math.Min(127,(bytes[PlayerMovement.Caps[run?1:0]]*scale+50)/100)):bytes[PlayerMovement.Caps[run?1:0]];}
  public static int Get(EngineSettings s,byte[] bytes,bool run){int baseline=Baseline(s,bytes,run),value;return s.Values!=null&&s.Values.TryGetValue(run?RunKey:WalkKey,out value)?value:baseline;}
  public static void Set(EngineSettings s,byte[] bytes,bool run,int value){Bin.Require(value>=1&&value<=127,"Walking/running top speed must be 1..127 native velocity units.");int baseline=Baseline(s,bytes,run);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();string key=run?RunKey:WalkKey;if(value==baseline)s.Values.Remove(key);else s.Values[key]=value;}
  public static void Apply(Rom rom,byte[] target){for(int index=0;index<2;index++){int value;if(!rom.Project.Engine.Values.TryGetValue(index==0?WalkKey:RunKey,out value))continue;PlayerMovement.Verify(rom.Bytes);Bin.Require(value>=1&&value<=127,"Invalid native walking/running top speed.");int p=PlayerMovement.Caps[index];rom.Budget.EnginePatched+=(value!=rom.Bytes[p]?1:0)-(target[p]!=rom.Bytes[p]?1:0);target[p]=(byte)value;}}
 }
}
