using System;using System.Linq;using System.Collections.Generic;using System.ComponentModel;
namespace DoomSNESed {
 public static class NativeDamageRulesSettings {
  public static readonly string[] Keys={"damage.rules.easyReceived","damage.rules.armorAbsorption"};public static bool Resolve(string key){return Array.IndexOf(Keys,key)>=0;}
  public static void Validate(byte[] bytes){Bin.Require(bytes!=null&&bytes.Length>=0x200000&&!RomLayout.SourceBuilt(bytes),"Damage rules require a supported retail-layout ROM.");Bin.Require(Bin.Matches(bytes,0x501,new byte[]{0x3d,0xa0,0x20,0xe0,0x0a,0x46,1,0x3d,0xa0,0x16,0xe0,9,0x3f,1})&&Bin.Matches(bytes,0x52c,new byte[]{0x3d,0xa0,0xed,0xd0,8,2,0xa0,8,0x90,0x94,0xff,0x2e,0xe8,1})&&Bin.Matches(bytes,0x54a,new byte[]{0x3d,0xab,0xaa,0x9b,1}),"Native damage guards, health/flash callback or return context differs.");Bin.Require(NativeDamageRulesAllocation.Find(bytes)!=null||Bin.Matches(bytes,NativeDamageRulesCode.Hook,NativeDamageRulesCode.Native),"Unknown native armor/skill damage code.");}
  static int Checked(int value){Bin.Require(value>=0&&value<=100,"Damage rule must be0..100 percent.");return value;}
  public static int Get(EngineSettings settings,byte[] bytes,int field){Bin.Require(field>=0&&field<Keys.Length,"Choose a damage rule.");Validate(bytes);int value;if(settings.Values!=null&&settings.Values.TryGetValue(Keys[field],out value))return Checked(value);var owner=NativeDamageRulesAllocation.Find(bytes);return owner==null?50:field==0?owner.Easy:owner.Armor;}
  public static void Set(EngineSettings settings,byte[] bytes,int field,int value){Checked(value);int original=Get(new EngineSettings(),bytes,field);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==original)settings.Values.Remove(Keys[field]);else settings.Values[Keys[field]]=value;}
 }
 public sealed class NativeDamageRulesProperties {
  readonly EngineSettings settings;readonly byte[] bytes;public NativeDamageRulesProperties(EngineSettings changes,byte[] source){settings=changes;bytes=source;NativeDamageRulesSettings.Validate(bytes);}
  [Category("Easiest skill"),DisplayName("Damage received (%)"),Description("0..100; native default50. Applies only to the easiest skill, before armor.100 removes the easy-skill reduction;0 blocks ordinary health/armor damage on that skill. Every percentage stage rounds down as native halves do. Other skills are unchanged. Existing knockback/stun can still apply and native pain/flash callbacks remain active.")]
  public int Easy{get{return NativeDamageRulesSettings.Get(settings,bytes,0);}set{NativeDamageRulesSettings.Set(settings,bytes,0,value);}}
  [Category("Armor"),DisplayName("Damage absorbed (%)"),Description("0..100; native default50. Share of incoming damage paid from remaining armor, capped at the points available. Applies to all armor: the native engine tracks one armor amount rather than separate armor grades.0 disables absorption without consuming armor;100 pays all damage from armor until it runs out. Invulnerability/death guards and instant-contact death retain their separate native rules.")]
  public int Armor{get{return NativeDamageRulesSettings.Get(settings,bytes,1);}set{NativeDamageRulesSettings.Set(settings,bytes,1,value);}}
 }
}
