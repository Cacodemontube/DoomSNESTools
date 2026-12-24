using System;using System.Linq;using System.ComponentModel;using System.Collections.Generic;
namespace DoomSNESed {
 public static class WeaponFlashLight {
  public const string Description="Native scene illumination from firing this player weapon, 0..127; 0 disables the lighting pulse. Does not hide the muzzle sprite or change sound, damage, ammo or animation. This is native brightness adjustment, not a geometry repair. Defaults come from the loaded ROM; no extra ROM allocation.";
  public static readonly int[] Weapons={1,2,4,5,6,7};
  public static readonly int[] Addresses={0xbfd,0xc1e,0xbed,0xa14,0xa28,0xa4c};
  public static string Key(int weapon){return "weapon."+weapon+".flashLight";}
  public static bool Resolve(string key){return Weapons.Any(w=>Key(w)==key);}
  static int Index(int weapon){int index=Array.IndexOf(Weapons,weapon);Bin.Require(index>=0,"This weapon has no native firing-light operand.");return index;}
  static int Read(byte[] rom,int weapon){
   int index=Index(weapon),p=Addresses[index];WeaponEngine.Verify(rom,WeaponEngine.Weapons[weapon]);
   Bin.Require(rom[p-5]==0xa3&&rom[p-3]==0xa5&&rom[p-1]==0xa0,"Native "+WeaponEngine.Weapons[weapon].Name+" firing-light argument context differs at "+p.ToString("X6")+".");
   if(weapon<5)Bin.Require(rom[p-8]==0xf4&&rom[p+1]==(weapon==2?0xf9:0x05),"Native gun-light instruction differs.");
   else Bin.Require(rom[p+1]==0xf7&&rom[p+4]==(weapon==7?0xa1:0x05),"Native projectile-light instruction differs.");
   Bin.Require(rom[p]<=127,"Native firing-light operand exceeds the verified signed range.");return rom[p];
  }
  static void Check(int value){Bin.Require(value>=0&&value<=127,"Muzzle flash light must be 0..127 native brightness units.");}
  public static int Get(EngineSettings settings,byte[] rom,int weapon){int original=Read(rom,weapon),value;if(settings.Values!=null&&settings.Values.TryGetValue(Key(weapon),out value)){Check(value);return value;}return original;}
  public static void Set(EngineSettings settings,byte[] rom,int weapon,int value){int original=Read(rom,weapon);Check(value);if(settings.Values==null)settings.Values=new Dictionary<string,int>();if(value==original)settings.Values.Remove(Key(weapon));else settings.Values[Key(weapon)]=value;}
  public static void Apply(Rom rom,byte[] target){
   if(rom.Project.Engine.Values==null)return;
   foreach(int weapon in Weapons){int value;if(!rom.Project.Engine.Values.TryGetValue(Key(weapon),out value))continue;Read(rom.Bytes,weapon);Read(target,weapon);Check(value);int p=Addresses[Index(weapon)];if(target[p]!=value)rom.Budget.EnginePatched++;target[p]=(byte)value;}
  }
 }
 public sealed class LitWeaponDamageProperties:WeaponDamageProperties {
  public LitWeaponDamageProperties(EngineSettings settings,byte[] rom,WeaponDefinition weapon,AddedSoundProject added=null):base(settings,rom,weapon,added){}
  [Category("Ammunition"),DisplayName("Ammo per shot"),Description(StockAmmo.Description),RefreshProperties(RefreshProperties.All)]
  public int AmmoCost{get{return StockAmmo.Get(damageSettings,damageBytes,damageWeapon);}set{StockAmmo.Set(damageSettings,damageBytes,damageWeapon,value);}}
  [Category("Ammunition"),DisplayName("Full backpack"),Description("Number of attacks available at the configured backpack capacity. A shared ammo pool also feeds other weapons.")]
  public string Backpack{get{return StockAmmo.Shots(damageSettings,damageBytes,damageWeapon);}}
  [Category("Firing"),DisplayName("Muzzle flash light"),Description(WeaponFlashLight.Description)]
  public int FlashLight {get{return WeaponFlashLight.Get(damageSettings,damageBytes,damageWeapon);}set{WeaponFlashLight.Set(damageSettings,damageBytes,damageWeapon,value);}}
 }
}
