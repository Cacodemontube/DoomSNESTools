using System;using System.ComponentModel;
namespace DoomSNESed {
 public enum BlastRadiusMode {OriginalEngine=0,FixedMapUnits=1}
 public static class NativeBlastSettings {
  public const string ModeKey="blast.radius.mode",RadiusKey="blast.radius.units",BarrelKey="blast.barrel.damage";
  static readonly byte[] Native={0xc0,0xa1,0x28,0x21,0x50};
  public static bool Resolve(string key){return key==ModeKey||key==RadiusKey||key==BarrelKey;}
  public static int OriginalRadius(byte[] b){
   Bin.Require(!RomLayout.SourceBuilt(b)&&b[0x1d8e]==0xb4&&Bin.Matches(b,0x1d94,new byte[]{0xb3,0x67,0x0a,2,1,0x4f,0x61,6,0x43,0xb5,0x68}),"Unmapped native rocket/barrel radius test.");
   if(Bin.Matches(b,0x1d8f,Native))return -1;
   Bin.Require(b[0x1d8f]==0xf1&&b[0x1d92]==1&&b[0x1d93]==1&&Bin.U16(b,0x1d90)<=32767,"Unknown fixed-radius instruction.");return Bin.U16(b,0x1d90);
  }
  public static BlastRadiusMode Mode(EngineSettings s,byte[] b){int value;bool fixedRadius=OriginalRadius(b)>=0;if(s.Values==null||!s.Values.TryGetValue(ModeKey,out value))return fixedRadius?BlastRadiusMode.FixedMapUnits:BlastRadiusMode.OriginalEngine;Bin.Require(value==0||value==1,"Choose original or fixed blast radius.");return (BlastRadiusMode)value;}
  public static int Radius(EngineSettings s,byte[] b){int original=OriginalRadius(b),value;if(s.Values==null||!s.Values.TryGetValue(RadiusKey,out value))return original<0?128:original;Bin.Require(value>=0&&value<=32767,"Blast radius must be0..32767 map units.");return value;}
  public static void SetMode(EngineSettings s,byte[] b,BlastRadiusMode value){Bin.Require(Enum.IsDefined(typeof(BlastRadiusMode),value),"Choose original or fixed blast radius.");OriginalRadius(b);s.Values[ModeKey]=(int)value;}
  public static void SetRadius(EngineSettings s,byte[] b,int value){Bin.Require(value>=0&&value<=32767,"Blast radius must be0..32767 map units.");OriginalRadius(b);s.Values[RadiusKey]=value;s.Values[ModeKey]=1;}
  public static int Barrel(EngineSettings s,byte[] b){ActorBarrelBlast.Verify(b);int value;if(s.Values==null||!s.Values.TryGetValue(BarrelKey,out value))value=Bin.U16(b,0x1f0000+ActorBarrelBlast.Definition+13);ValidateDamage(value);return value;}
  internal static void ValidateDamage(int value){int mask=value&255;Bin.Require(value>0&&value<=32767&&(mask&(mask+1))==0,"Invalid native blast damage word.");}
  public static int NonzeroDamage(int value){if(value==0)value=1;ValidateDamage(value);return value;}
  public static void SetBarrel(EngineSettings s,byte[] b,int value){ActorBarrelBlast.Verify(b);Bin.Require((value&255)<=63,"Choose1..64 positive native blast damage rolls.");s.Values[BarrelKey]=NonzeroDamage(value);}
  internal static int TargetRadius(int fixedRadius,int nativeTargetAddress){
   Bin.Require(nativeTargetAddress>=0&&nativeTargetAddress<=65535,"Invalid native target slot.");
   return fixedRadius>=0?fixedRadius:(nativeTargetAddress>>8)+40;
  }
  internal static bool InRange(int radius,int dx,int dy){
   dx=unchecked((short)dx);dy=unchecked((short)dy);
   return dx> -radius&&dx<=radius&&dy> -radius&&dy<=radius;
  }
  public static bool ContainsTarget(EngineSettings s,byte[] b,int dx,int dy,int nativeTargetAddress){
   int value=Mode(s,b)==BlastRadiusMode.FixedMapUnits?Radius(s,b):-1;
   return InRange(TargetRadius(value,nativeTargetAddress),dx,dy);
  }
  public static void Apply(Rom rom,byte[] target){
   var s=rom.Project.Engine;Action<int,byte[]> write=(p,data)=>{for(int i=0;i<data.Length;i++){if(target[p+i]!=data[i])rom.Budget.EnginePatched++;target[p+i]=data[i];}};
   if(s.Values.ContainsKey(ModeKey)||s.Values.ContainsKey(RadiusKey)){
    int radius=Radius(s,rom.Bytes);byte[] body=Mode(s,rom.Bytes)==BlastRadiusMode.OriginalEngine?(byte[])Native.Clone():new byte[]{0xf1,(byte)radius,(byte)(radius>>8),1,1};
    // Both the retail branch and owned projectile routers enter at9D8F.
    // Keep that entry stable: IWT R1 replaces HIB/IBT/ADD, without a new hook.
    write(0x1d8f,body);
   }
   if(s.Values.ContainsKey(BarrelKey)){int value=Barrel(s,rom.Bytes);write(0x1f0000+ActorBarrelBlast.Definition+13,new byte[]{(byte)value,(byte)(value>>8)});}
  }
 }
 public sealed class NativeBlastProperties {
  readonly EngineSettings settings;readonly byte[] bytes;
  public NativeBlastProperties(EngineSettings s,byte[] b){settings=s;bytes=b;NativeBlastSettings.OriginalRadius(b);}
  [Category("Rocket and barrel splash"),DisplayName("Radius mode"),RefreshProperties(RefreshProperties.All),Description("OriginalEngine preserves the retail range calculation, which depends on the target object's RAM slot. FixedMapUnits uses the selected maximum X/Y distance, with native line-of-sight retained. Affects player/enemy rockets, original barrels and converted barrel deaths. BFG secondary blasts use a separate path.")]
  public BlastRadiusMode Mode {get{return NativeBlastSettings.Mode(settings,bytes);}set{NativeBlastSettings.SetMode(settings,bytes,value);}}
  [Category("Rocket and barrel splash"),DisplayName("Fixed radius (map units)"),RefreshProperties(RefreshProperties.All),Description("Editing this selects FixedMapUnits. Uses a square bound and native integer distance rounding: each target coordinate must be greater than origin-radius and at most origin+radius.0 disables rocket/barrel splash. Range0..32767. Existing ROM bytes; no extra allocation.")]
  public int Radius {get{return NativeBlastSettings.Radius(settings,bytes);}set{NativeBlastSettings.SetRadius(settings,bytes,value);}}
  [Category("Original barrel bursts"),DisplayName("Damage multiplier"),Description("Native barrel burst damage, shared by original barrels and actors that launch a barrel explosion attack. Converted actors exploding on death use their own ranged damage word. Rolls multiply this amount. Zero retains a nonzero native queue marker.")]
  public int BarrelDamage {get{return NativeBlastSettings.Barrel(settings,bytes)>>8;}set{Bin.Require(value>=0&&value<=127,"Barrel damage must be0..127.");NativeBlastSettings.SetBarrel(settings,bytes,(NativeBlastSettings.Barrel(settings,bytes)&255)|(value<<8));}}
  [Category("Original barrel bursts"),DisplayName("Damage rolls"),TypeConverter(typeof(BlastDamageRollsConverter))]
  public DamageRolls BarrelRolls {get{return (DamageRolls)(NativeBlastSettings.Barrel(settings,bytes)&255);}set{Bin.Require(Enum.IsDefined(typeof(DamageRolls),value),"Choose native damage rolls.");NativeBlastSettings.SetBarrel(settings,bytes,(NativeBlastSettings.Barrel(settings,bytes)&0xff00)|(int)value);}}
  [Category("Rocket damage"),DisplayName("Damage multiplier"),Description("Shared rocket impact and splash damage. Native definitions use one damage word for both; this changes all weapons and enemies that use the rocket definition.")]
  public int RocketDamage {get{return ProjectileEngine.Get(settings,bytes,WeaponProjectile.Rocket)>>8;}set{Bin.Require(value>=0&&value<=127,"Rocket damage must be0..127.");ProjectileEngine.Set(settings,bytes,WeaponProjectile.Rocket,NativeBlastSettings.NonzeroDamage((ProjectileEngine.Get(settings,bytes,WeaponProjectile.Rocket)&255)|(value<<8)));}}
  [Category("Rocket damage"),DisplayName("Damage rolls"),TypeConverter(typeof(BlastDamageRollsConverter))]
  public DamageRolls RocketRolls {get{return (DamageRolls)(ProjectileEngine.Get(settings,bytes,WeaponProjectile.Rocket)&255);}set{Bin.Require(Enum.IsDefined(typeof(DamageRolls),value)&&(int)value<=63,"Choose1..64 positive native blast damage rolls.");ProjectileEngine.Set(settings,bytes,WeaponProjectile.Rocket,NativeBlastSettings.NonzeroDamage((ProjectileEngine.Get(settings,bytes,WeaponProjectile.Rocket)&0xff00)|(int)value));}}
 }
}
