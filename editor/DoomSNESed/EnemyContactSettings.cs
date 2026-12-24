using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public static class EnemyContactSettings {
  internal static bool Type(int type){return type>=6&&type<=14||type>=70&&type<=255;}
  internal static string Key(int type){Bin.Require(Type(type),"Choose an original enemy or added actor.");return "enemyContact."+type+".enabled";}
  public static bool Resolve(string key){if(key==null)return false;var p=key.Split('.');int type;return p.Length==3&&p[0]=="enemyContact"&&int.TryParse(p[1],out type)&&Type(type)&&p[2]=="enabled"&&key==Key(type);}
  public static bool Get(EngineSettings settings,byte[] rom,int type){string key=Key(type);int value;if(settings.Values!=null&&settings.Values.TryGetValue(key,out value)){Bin.Require(value==0||value==1,"Contact death must be enabled or disabled.");return value!=0;}var owner=EnemyContactAllocation.Find(rom);return owner!=null&&owner.Types.Contains(type);}
  public static void Set(EngineSettings settings,byte[] rom,int type,bool enabled){string key=Key(type);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(enabled==Get(new EngineSettings(),rom,type))settings.Values.Remove(key);else settings.Values[key]=enabled?1:0;}
  internal static int[] Entries(EngineSettings settings,byte[] rom){var owner=EnemyContactAllocation.Find(rom);var types=new HashSet<int>(owner==null?new int[0]:owner.Types);if(settings.Values!=null)foreach(string key in settings.Values.Keys.Where(Resolve))types.Add(int.Parse(key.Split('.')[1]));return types.Where(type=>Get(settings,rom,type)).OrderBy(v=>v).ToArray();}
  internal static void AfterRemovingActor(EngineSettings settings,byte[] rom,int removed){Bin.Require(removed>=70&&removed<=255,"Choose an added actor to remove.");var active=Entries(settings,rom).Where(t=>t>=removed).ToArray();var owner=EnemyContactAllocation.Find(rom);var baseline=owner==null?new int[0]:owner.Types;foreach(string key in settings.Values.Keys.Where(Resolve).ToArray())if(int.Parse(key.Split('.')[1])>=removed)settings.Values.Remove(key);foreach(int type in baseline.Where(t=>t>=removed))settings.Values[Key(type)]=0;foreach(int type in active.Where(t=>t>removed)){if(baseline.Contains(type-1))settings.Values.Remove(Key(type-1));else settings.Values[Key(type-1)]=1;}}
 }
}
