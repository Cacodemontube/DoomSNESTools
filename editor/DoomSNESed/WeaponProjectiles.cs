using System;using System.ComponentModel;using System.Linq;
namespace DoomSNESed {
 public enum WeaponProjectile {ImpFireball=0xdb26,CacodemonFireball=0xdb41,BaronFireball=0xdb5c,Rocket=0xdb77,BFG=0xdb92,Plasma=0xdbad}
 public static class WeaponProjectiles {
  public static readonly int[] Operands={0xa16,0xa2a,0xa4e};
  public static string Key(int weapon){return "weapon."+weapon+".projectile";}
  public static bool Resolve(string key,out int weapon){for(weapon=5;weapon<8;weapon++)if(key==Key(weapon))return true;return false;}
  static int Read(byte[] b,int weapon){WeaponEngine.Verify(b,WeaponEngine.Weapons[weapon]);int p=Operands[weapon-5];Bin.Require(b[p-1]==0xf7,"Unsupported native projectile launch instruction.");int value=Bin.U16(b,p);if(Enum.IsDefined(typeof(WeaponProjectile),value))return value;var catalog=NativeProjectileCatalog.Find(b);Bin.Require(catalog!=null&&catalog.Selected[weapon-5]>0&&catalog.Launcher(weapon-5)==value,"Unknown custom projectile launch definition.");return catalog.Native[weapon-5];}
  public static int Get(EngineSettings s,byte[] b,int weapon){int original=Read(b,weapon),value;return s.Values!=null&&s.Values.TryGetValue(Key(weapon),out value)?value:original;}
  public static void Set(EngineSettings s,byte[] b,int weapon,int value){int original=Read(b,weapon);Bin.Require(Enum.IsDefined(typeof(WeaponProjectile),value),"Choose a native projectile.");if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==original)s.Values.Remove(Key(weapon));else s.Values[Key(weapon)]=value;}
  public static void Apply(Rom rom,byte[] target){for(int weapon=5;weapon<8;weapon++){int value;if(!rom.Project.Engine.Values.TryGetValue(Key(weapon),out value))continue;Read(rom.Bytes,weapon);Bin.Require(Enum.IsDefined(typeof(WeaponProjectile),value),"Invalid native projectile.");ProjectileEngine.Verify(rom.Bytes,(WeaponProjectile)value);var catalog=NativeProjectileCatalog.Find(rom.Bytes);if(catalog!=null&&catalog.Selected[weapon-5]>0)continue;int p=Operands[weapon-5];for(int i=0;i<2;i++)if(target[p+i]!=(byte)(value>>(i*8)))rom.Budget.EnginePatched++;Bin.W16(target,p,value);}}
 }
 public sealed class ProjectileWeaponProperties:WeaponProperties,ISoundChoiceContext {
  readonly SoundChoiceCatalog soundChoices;SoundChoiceCatalog ISoundChoiceContext.SoundChoices{get{return soundChoices;}}
  readonly EngineSettings settings;readonly byte[] bytes;readonly int weapon;readonly AddedSoundProject soundDraft;
  public ProjectileWeaponProperties(EngineSettings s,byte[] b,WeaponDefinition w,AddedSoundProject added=null):base(s,b,w){soundDraft=added;settings=s;bytes=b;weapon=w.Index;soundChoices=SoundChoiceCatalog.For(b,added);}
  [Category("Firing"),DisplayName("Projectile"),Description("Projectile launched by this weapon. Keeps its own ammo cost, firing sequence and targeting. Projectile damage, movement and impact behavior come from the shared definition under Objects / Projectiles.")]
  public WeaponProjectile Projectile {get{return (WeaponProjectile)WeaponProjectiles.Get(settings,bytes,weapon);}set{WeaponProjectiles.Set(settings,bytes,weapon,(int)value);}}
  [Category("Ammunition"),DisplayName("Ammo per shot"),Description(StockAmmo.Description),RefreshProperties(RefreshProperties.All)]
  public int AmmoCost{get{return StockAmmo.Get(settings,bytes,weapon);}set{StockAmmo.Set(settings,bytes,weapon,value);}}
  [Category("Ammunition"),DisplayName("Full backpack"),Description("Number of attacks available at the configured backpack capacity. A shared ammo pool also feeds other weapons.")]
  public string Backpack{get{return StockAmmo.Shots(settings,bytes,weapon);}}
  [Category("Firing"),DisplayName("Muzzle flash light"),Description(WeaponFlashLight.Description)]
  public int FlashLight {get{return WeaponFlashLight.Get(settings,bytes,weapon);}set{WeaponFlashLight.Set(settings,bytes,weapon,value);}}
  [Category("Sounds"),DisplayName("Firing sound"),Description("Player firing effect. Projectile launch and impact effects are separate shared properties.")]
  [TypeConverter(typeof(SoundChoiceConverter))]
  public WeaponEffect Sound {get{return (WeaponEffect)WeaponSounds.GetDraft(settings,bytes,weapon,soundDraft);}set{WeaponSounds.SetDraft(settings,bytes,weapon,(int)value,soundDraft);}}
 }
 public static class ProjectileEngine {
  static readonly int[] Moves={0xdf7e,0xdf9a,0xdfb6,0xdfee,0xdfd2,0xe008},Anims={0xdf84,0xdfa0,0xdfbc,0xdff4,0xdfd8,0xe00e},Deaths={0xdf8b,0xdfa7,0xdfc3,0xdff9,0xdfdf,0xe013},Types={0x40,0x41,0x42,0x43,0x42,0x44};
  public static string Key(WeaponProjectile projectile){return "projectile."+(int)projectile+".damage";}
  public static bool Resolve(string key,out WeaponProjectile projectile){foreach(WeaponProjectile p in Enum.GetValues(typeof(WeaponProjectile)))if(key==Key(p)){projectile=p;return true;}projectile=0;return false;}
  public static void Verify(byte[] b,WeaponProjectile projectile){Bin.Require(!RomLayout.SourceBuilt(b)&&Enum.IsDefined(typeof(WeaponProjectile),projectile),"Unmapped projectile engine.");int p=0x1f0000+(int)projectile,i=((int)projectile-0xdb26)/27;Bin.Require(Bin.U16(b,p)==0&&Bin.U16(b,p+2)==0&&Bin.U16(b,p+4)==Moves[i]&&Bin.U16(b,p+6)==Anims[i]&&b[p+8]==0&&Bin.U16(b,p+9)==Deaths[i]&&Bin.U16(b,p+11)==0&&b[p+25]==(i<2?0xc1:0xc0)&&b[p+26]==Types[i],"Projectile definition differs from mapped native source.");}
  static void Validate(int value){int mask=value&255;Bin.Require(value>=0&&value<=32767&&(mask&(mask+1))==0,"Invalid native projectile damage.");}
  public static int Get(EngineSettings s,byte[] b,WeaponProjectile p){Verify(b,p);int value;return s.Values!=null&&s.Values.TryGetValue(Key(p),out value)?value:Bin.U16(b,0x1f0000+(int)p+13);}
  public static void Set(EngineSettings s,byte[] b,WeaponProjectile p,int value){Verify(b,p);Validate(value);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();if(value==Bin.U16(b,0x1f0000+(int)p+13))s.Values.Remove(Key(p));else s.Values[Key(p)]=value;}
  public static void Apply(Rom rom,byte[] target){foreach(WeaponProjectile projectile in Enum.GetValues(typeof(WeaponProjectile))){int value;if(!rom.Project.Engine.Values.TryGetValue(Key(projectile),out value))continue;Verify(rom.Bytes,projectile);Validate(value);int p=0x1f0000+(int)projectile+13;for(int i=0;i<2;i++)if(target[p+i]!=(byte)(value>>(i*8)))rom.Budget.EnginePatched++;Bin.W16(target,p,value);}}
 }
 public sealed class ProjectileProperties {
  readonly EngineSettings settings;readonly byte[] bytes;readonly WeaponProjectile projectile;
  internal bool BfgSecondary {get{return projectile==WeaponProjectile.BFG;}}
  public ProjectileProperties(EngineSettings s,byte[] b,WeaponProjectile p){settings=s;bytes=b;projectile=p;ProjectileEngine.Verify(b,p);}
  [Category("Player damage response"),DisplayName("Player knockback"),Description("Push the player in this projectile's travel direction on a direct hit. Strength0..127;0 disables it. Works with a zero damage multiplier, so a projectile can push without removing health. Blast behavior remains a separate setting.")]
  public int PlayerKnockback{get{return PlayerDamageEffectsSettings.Get(settings,bytes,(int)projectile,false);}set{PlayerDamageEffectsSettings.Set(settings,bytes,(int)projectile,false,value);}}
  [Category("Player damage response"),DisplayName("Player movement stun (seconds)"),Description("Direct-hit movement stun0..300seconds.0 disables it. Turning, firing and Use remain available. Native blast damage has its separate controls.")]
  public double PlayerMovementStun{get{return PlayerDamageEffectsSettings.Seconds(settings,bytes,(int)projectile);}set{PlayerDamageEffectsSettings.SetSeconds(settings,bytes,(int)projectile,value);}}
  [Category("Shared projectile"),DisplayName("Speed (%)"),Description("Initial speed 25..400%, rounded to 12.5% steps. Applies to every player/enemy using this definition; native first-step acceleration is preserved. Horizontal/vertical range limits prevent velocity reversal; very fast shots or low frame rates can reach these limits. Requires a 528-byte shared helper for all six types.")]
  public double Speed {get{return ProjectileSpeed.Get(settings,bytes,projectile)*12.5;}set{Bin.Require(!double.IsNaN(value)&&!double.IsInfinity(value)&&value>=25&&value<=400,"Projectile speed must be 25..400 percent.");ProjectileSpeed.Set(settings,bytes,projectile,(int)Math.Round(value/12.5,MidpointRounding.AwayFromZero));}}
  [Category("Shared projectile"),DisplayName("Damage multiplier"),Description("Shared by all enemies/weapons using this projectile.0..127. For BFG, edits its secondary blast independently while retaining its native type marker; retail direct impact remains unchanged. Other types use the shared native impact/splash word. Full BFG controls are under Objects / BFG secondary blast.")]
  public int Damage {get{return (projectile==WeaponProjectile.BFG?BfgBlastSettings.Damage(settings,bytes):ProjectileEngine.Get(settings,bytes,projectile))>>8;}set{Bin.Require(value>=0&&value<=127,"Damage multiplier must be 0..127.");if(projectile==WeaponProjectile.BFG)BfgBlastSettings.SetDamage(settings,bytes,(BfgBlastSettings.Damage(settings,bytes)&255)|(value<<8));else ProjectileEngine.Set(settings,bytes,projectile,(ProjectileEngine.Get(settings,bytes,projectile)&255)|(value<<8));}}
  [Category("Shared projectile"),DisplayName("Damage rolls"),TypeConverter(typeof(BlastDamageRollsConverter))]
  public DamageRolls Rolls {get{return (DamageRolls)((projectile==WeaponProjectile.BFG?BfgBlastSettings.Damage(settings,bytes):ProjectileEngine.Get(settings,bytes,projectile))&255);}set{Bin.Require(Enum.IsDefined(typeof(DamageRolls),value),"Choose native damage rolls.");if(projectile==WeaponProjectile.BFG)BfgBlastSettings.SetDamage(settings,bytes,(BfgBlastSettings.Damage(settings,bytes)&0xff00)|(int)value);else ProjectileEngine.Set(settings,bytes,projectile,(ProjectileEngine.Get(settings,bytes,projectile)&0xff00)|(int)value);}}
 }
}

