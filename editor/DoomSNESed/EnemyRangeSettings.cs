using System;using System.Linq;using System.Collections.Generic;using System.ComponentModel;
namespace DoomSNESed {
 public static class EnemyRangeSettings {
  public static readonly string[] Keys={"enemy.range.sight","enemy.range.invisible","enemy.range.decision"};
  public static bool Resolve(string key){return Array.IndexOf(Keys,key)>=0;}
  static readonly byte[] Target={0xf1,0xb0,4,0x21,0x60,0x0b,0x10,0xda,0xa1,0x60,0x21,0x60,0x0a,0x0a,0xda,0x3d,0xa1,0xf5,0xe1,0x0b,3,1,0xea,0x60,0xff,0xf0,0x96,0x3a};
  static readonly byte[] Decision={0xa2,0x60,0xf3,0xff,0x7f,5,6,1,0xf2,0xb3,0,0x22,0x13,0xa1,0x22,0x21,0x5c,0x41,0xe0,0x0b,0x0c};
  static void Context(byte[] rom,int start,byte[] expected,int[] operands){for(int i=0;i<expected.Length;i++)if(!operands.Contains(i))Bin.Require(rom[start+i]==expected[i],"Native AI distance instruction context differs at "+(start+i).ToString("X6")+".");}
  public static void Verify(byte[] rom){
   Bin.Require(rom!=null&&rom.Length>=0x200000&&!RomLayout.SourceBuilt(rom),"AI distance mappings require a supported retail-layout ROM.");
   Context(rom,0x17d0,Target,new[]{1,2,9});Context(rom,0xf68,Decision,new[]{1,9,10});
   Bin.Require(Bin.U16(rom,0x17d1)<=32767&&Bin.U16(rom,0xf71)<=32767&&rom[0x17d9]<=127&&rom[0xf69]<=127,"Native AI distance operands exceed their verified signed ranges.");
   Bin.Require(rom[0x17d9]==rom[0xf69],"Native invisibility acquisition and attack distances differ; this combination is not mapped.");
  }
  public static int Get(EngineSettings settings,byte[] rom,int field){Verify(rom);Bin.Require(field>=0&&field<3,"Choose an AI distance.");int value;return settings.Values!=null&&settings.Values.TryGetValue(Keys[field],out value)?Checked(field,value):field==0?Bin.U16(rom,0x17d1):field==1?rom[0x17d9]:Bin.U16(rom,0xf71);}
  static int Checked(int field,int value){Bin.Require(value>=0&&value<=(field==1?127:32767),field==1?"Invisibility distance must be 0..127 native map units.":"AI distance must be 0..32767 native map units.");return value;}
  public static void Set(EngineSettings settings,byte[] rom,int field,int value){Get(settings,rom,field);Checked(field,value);int baseline=field==0?Bin.U16(rom,0x17d1):field==1?rom[0x17d9]:Bin.U16(rom,0xf71);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==baseline)settings.Values.Remove(Keys[field]);else settings.Values[Keys[field]]=value;}
  public static void Apply(Rom rom,byte[] target){
   var settings=rom.Project.Engine;if(settings==null||settings.Values==null||!settings.Values.Keys.Any(Resolve))return;Verify(rom.Bytes);Verify(target);
   for(int field=0;field<3;field++){int value;if(!settings.Values.TryGetValue(Keys[field],out value))continue;Checked(field,value);int[] addresses=field==0?new[]{0x17d1,0x17d2}:field==1?new[]{0x17d9,0xf69}:new[]{0xf71,0xf72};
    for(int i=0;i<addresses.Length;i++){byte b=(byte)(value>>(field==1?0:i*8));if(target[addresses[i]]!=b)rom.Budget.EnginePatched++;target[addresses[i]]=b;}
   }
  }
 }
 public sealed class EnemyRangeProperties {
  readonly EngineSettings settings;readonly byte[] rom;
  public EnemyRangeProperties(EngineSettings settings,byte[] rom){EnemyRangeSettings.Verify(rom);this.settings=settings;this.rom=rom;}
  [Category("Target acquisition"),DisplayName("Sight distance"),Description("Maximum native target-acquisition distance, using max(|dx|,|dy|), not a circular radius. 0..32767 map units; retail default1200. Native facing,line-of-sight and target eligibility checks still apply. Existing ROM bytes; no extra allocation.")]
  public int Sight {get{return EnemyRangeSettings.Get(settings,rom,0);}set{EnemyRangeSettings.Set(settings,rom,0,value);}}
  [Category("Target acquisition"),DisplayName("Invisibility distance"),Description("Close-distance allowance used by native acquisition and invisible-target attack decisions. The two existing byte operands change together. 0..127 map units; retail default96. This does not disable invisibility or set projectile travel distance.")]
  public int Invisible {get{return EnemyRangeSettings.Get(settings,rom,1);}set{EnemyRangeSettings.Set(settings,rom,1,value);}}
  [Category("Attack decisions"),DisplayName("Move / attack decision bound"),Description("Native distance/probability bound in the enemy move-versus-attack decision. 0..32767; retail default179. This is not a hard shooting range or projectile lifetime. Native random attack decisions and attack callbacks remain in place.")]
  public int Decision {get{return EnemyRangeSettings.Get(settings,rom,2);}set{EnemyRangeSettings.Set(settings,rom,2,value);}}
 }
}
