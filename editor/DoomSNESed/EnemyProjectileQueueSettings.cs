using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 // Internal carrier representation. EnemyAttacks plans friendly primary /
 // secondary choices without exposing native carrier numbers in the UI.
 public static class EnemyProjectileQueueSettings {
  public static string Key(int enemy,int carrier){Bin.Require(enemy>=0&&enemy<9&&carrier>=0&&carrier<4,"Invalid enemy projectile carrier.");return "enemy.projectile."+enemy+"."+carrier;}
  public static bool Resolve(string key){for(int e=0;e<9;e++)for(int c=0;c<4;c++)if(key==Key(e,c))return true;return false;}
  public static int[,] Original(byte[] bytes){var general=ActorProjectileOwnedFormat.Find(bytes);if(general!=null){var all=ActorProjectileOwnedFormat.Read(general.Data,general.InitialAddress+16);var original=new int[9,4];for(int e=0;e<9;e++)for(int c=0;c<4;c++)original[e,c]=all[e+6,c];return original;}
   if(Bin.Matches(bytes,EnemyProjectileQueueCode.Hook,EnemyProjectileQueueCode.Native)){EnemyProjectileQueueProgramCode.VerifyBaseline(bytes);return new int[9,4];}
   var owned=EngineStorage.Owned(bytes).Where(b=>b.Kind==EngineStorage.EnemyProjectileQueueKind).ToArray();Bin.Require(owned.Length==1,"Unsupported enemy projectile selector ownership.");return EnemyProjectileQueueProgramCode.VerifyInstalled(bytes,owned[0].InitialAddress+16);
  }
  public static int Get(EngineSettings settings,byte[] bytes,int enemy,int carrier){string key=Key(enemy,carrier);int value;return settings.Values!=null&&settings.Values.TryGetValue(key,out value)?value:Original(bytes)[enemy,carrier];}
  public static void Set(EngineSettings settings,byte[] bytes,int enemy,int carrier,int definition){string key=Key(enemy,carrier);Bin.Require(definition==0||EnemyProjectileQueueCode.Projectiles.Contains(definition),"Choose a native projectile definition.");int original=Original(bytes)[enemy,carrier];if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(definition==original)settings.Values.Remove(key);else settings.Values[key]=definition;}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   if(!rom.Project.Engine.Values.Keys.Any(Resolve))return;var choices=Original(rom.Bytes);
   for(int e=0;e<9;e++)for(int c=0;c<4;c++){int value;if(rom.Project.Engine.Values.TryGetValue(Key(e,c),out value))choices[e,c]=value;}
   // Build validates all values before allocation or hook writes.
   ApplyChoices(rom,target,free,choices);
  }
  public static void ApplyChoices(Rom rom,byte[] target,List<Section> free,int[,] choices){var general=ActorProjectileOwnedFormat.Find(target);if(general!=null){var all=ActorProjectileOwnedFormat.Read(general.Data,general.InitialAddress+16);for(int e=0;e<9;e++)for(int c=0;c<4;c++)all[e+6,c]=choices[e,c];ActorProjectileExport.ApplyChoices(rom,target,free,all);return;}byte[] code=EnemyProjectileQueueCode.Build(0x1f0010,choices);EngineStorage.Allocate(rom,target,free,code,EngineStorage.EnemyProjectileQueueKind,31,EnemyProjectileQueueCode.Hook+16);}
 }
}


