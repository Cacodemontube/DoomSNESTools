using System;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 public static class WeaponDamage {
  public static readonly int[] Addresses={0xbc1,0xbf6,0xc17,0xbd9,0xbe6};
  public static string Key(int weapon,bool berserk){return "weapon."+weapon+(berserk?".berserkDamage":".damage");}
  public static bool Resolve(string key,out int address){address=0;for(int i=0;i<Addresses.Length;i++)if(key==Key(i,false)){address=Addresses[i];return true;}if(key==Key(0,true)){address=0xbcd;return true;}return false;}
  static int Read(byte[] bytes,int weapon,bool berserk){WeaponEngine.Verify(bytes,WeaponEngine.Weapons[weapon]);int p=berserk?0xbcd:Addresses[weapon];Bin.Require(bytes[p-1]==0xf4,"Unsupported weapon damage instruction.");int value=Bin.U16(bytes,p);Validate(value);return value;}
  static void Validate(int value){int mask=value&255;Bin.Require(value>=0&&value<=32767&&(mask&(mask+1))==0,"Damage multiplier must be 0..127 and damage rolls a native power of two.");}
  public static int Get(EngineSettings s,byte[] b,int weapon,bool berserk){int original=Read(b,weapon,berserk),value;return s.Values!=null&&s.Values.TryGetValue(Key(weapon,berserk),out value)?value:original;}
  public static void Set(EngineSettings s,byte[] b,int weapon,bool berserk,int value){int original=Read(b,weapon,berserk);Validate(value);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(Key(weapon,berserk));else s.Values[Key(weapon,berserk)]=value;}
  public static void Apply(Rom rom,byte[] target){for(int weapon=0;weapon<5;weapon++)foreach(bool berserk in weapon==0?new[]{false,true}:new[]{false}){int value;if(!rom.Project.Engine.Values.TryGetValue(Key(weapon,berserk),out value))continue;Read(rom.Bytes,weapon,berserk);Validate(value);int p=berserk?0xbcd:Addresses[weapon];for(int i=0;i<2;i++)if(target[p+i]!=(byte)(value>>(i*8)))rom.Budget.EnginePatched++;Bin.W16(target,p,value);}}
 }
 public class WeaponDamageProperties:WeaponProperties,ISoundChoiceContext {
  readonly SoundChoiceCatalog soundChoices;SoundChoiceCatalog ISoundChoiceContext.SoundChoices{get{return soundChoices;}}
  readonly AddedSoundProject soundDraft;protected readonly EngineSettings damageSettings;protected readonly byte[] damageBytes;protected readonly int damageWeapon;
  public WeaponDamageProperties(EngineSettings s,byte[] b,WeaponDefinition w,AddedSoundProject added=null):base(s,b,w){soundDraft=added;damageSettings=s;damageBytes=b;damageWeapon=w.Index;soundChoices=SoundChoiceCatalog.For(b,added);}
  [Category("Sounds"),DisplayName("Firing sound"),Description("Native effect including its pitch and envelope. Replaces every firing callback, including the sustained chainsaw/second chaingun callback. Chainsaw idle and projectile sounds stay separate.")]
  [TypeConverter(typeof(SoundChoiceConverter))]
  public WeaponEffect Sound {get{return (WeaponEffect)WeaponSounds.GetDraft(damageSettings,damageBytes,damageWeapon,soundDraft);}set{WeaponSounds.SetDraft(damageSettings,damageBytes,damageWeapon,(int)value,soundDraft);}}
  int Get(){return WeaponDamage.Get(damageSettings,damageBytes,damageWeapon,false);}void Set(int value){WeaponDamage.Set(damageSettings,damageBytes,damageWeapon,false,value);}
  [Category("Damage"),DisplayName("Damage multiplier"),Description("Native attack damage multiplier, 0..127. The engine multiplies this by its random damage roll. Applies to this weapon's native melee or hitscan attack; pellet handling remains native.")]
  public int Damage {get{return Get()>>8;}set{Bin.Require(value>=0&&value<=127,"Damage multiplier must be 0..127.");Set((Get()&255)|(value<<8));}}
  [Category("Damage"),DisplayName("Damage rolls")]
  public DamageRolls Rolls {get{return (DamageRolls)(Get()&255);}set{Set((Get()&0xff00)|(int)value);}}
 }
 public sealed class FistDamageProperties:MeleeWeaponProperties {
  public FistDamageProperties(EngineSettings s,byte[] b,WeaponDefinition w,AddedSoundProject added=null):base(s,b,w,added){}
  [Category("Berserk damage"),DisplayName("Berserk multiplier")]
  public int BerserkDamage {get{return WeaponDamage.Get(damageSettings,damageBytes,0,true)>>8;}set{Bin.Require(value>=0&&value<=127,"Damage multiplier must be 0..127.");WeaponDamage.Set(damageSettings,damageBytes,0,true,(WeaponDamage.Get(damageSettings,damageBytes,0,true)&255)|(value<<8));}}
  [Category("Berserk damage"),DisplayName("Berserk damage rolls")]
  public DamageRolls BerserkRolls {get{return (DamageRolls)(WeaponDamage.Get(damageSettings,damageBytes,0,true)&255);}set{WeaponDamage.Set(damageSettings,damageBytes,0,true,(WeaponDamage.Get(damageSettings,damageBytes,0,true)&0xff00)|(int)value);}}
 }
}
