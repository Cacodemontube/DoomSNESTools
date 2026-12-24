using System;using System.Linq;using System.ComponentModel;
namespace DoomSNESed {
 // The projectile movement loop ends with JMP9CAF/NOP at9D3A. CACHEE emits
 // no data; the next module's align leaves16 unused bytes at9D3E..9D4D.
 // A14-byte near prelude keeps LINK's original9DC5 return, including the
 // caller identity used by the existing pickup damage-boost dispatcher.
 public static class BfgBlastSettings {
  public const string ModeKey="bfg.secondary.custom",DamageKey="bfg.secondary.damage";
  const int Stub=0x1d3e,Call=0x1dc0;
  static readonly byte[] Tail={0x3d,0xa0,0xbf,0x3e,0x64,0x13,0x40,0xd0,0xd0};
  public static bool Resolve(string key){return key==ModeKey||key==DamageKey;}
  public static byte[] Build(int packed){Validate(packed);return new byte[]{0xb4,0xc0,0xd0,0x4d,0x0a,4,1,0xf4,(byte)packed,(byte)(packed>>8),0xff,0xd7,0x91,1};}
  static void Validate(int packed){int mask=packed&255;Bin.Require(packed>=0&&packed<=32767&&(mask&(mask+1))==0&&mask<=63,"BFG secondary damage needs multiplier0..127 and1..64 rolls; larger rolls can overflow native signed multiplication.");}
  static void ValidateBaseline(int packed){int mask=packed&255;Bin.Require(packed>=0&&packed<=32767&&(mask&(mask+1))==0,"Invalid saved BFG projectile word.");}
  static void Boundaries(byte[] b){Bin.Require(b!=null&&b.Length>=0x200000&&!RomLayout.SourceBuilt(b)&&Bin.Matches(b,0x1d3a,new byte[]{0xff,0xaf,0x9c,1})&&Bin.Matches(b,0x1d4e,new byte[]{0xf0,0xfe,0x97,0xa8,0,0x3d,0x98,1}),"Unmapped projectile-loop alignment space for BFG secondary damage.");}
  public static int Original(byte[] b){
   Bin.Require(b!=null&&b.Length>=0x200000&&Bin.Matches(b,Call+5,Tail),"Unmapped native radius damage return.");
   if(Bin.Matches(b,Call,new byte[]{0x94,0xff,0xd7,0x91,1}))return -1;
   Bin.Require(Bin.Matches(b,Call,new byte[]{0x94,0xff,0x3e,0x9d,1}),"Unknown native radius damage call.");Boundaries(b);int value=Bin.U16(b,Stub+8);Bin.Require(Bin.Matches(b,Stub,Build(value)),"Unknown BFG secondary damage prelude.");ValidateBaseline(Bin.U16(b,Stub+14));return value;
  }
  internal static bool MatchesRadiusCaller(byte[] b){try{Original(b);return true;}catch(System.IO.InvalidDataException){return false;}}
  public static bool Custom(EngineSettings s,byte[] b){int value,original=Original(b);if(s.Values==null||!s.Values.TryGetValue(ModeKey,out value))return original>=0;Bin.Require(value==0||value==1,"Invalid BFG secondary damage mode.");return value!=0;}
  public static int Damage(EngineSettings s,byte[] b){int value;if(s.Values!=null&&s.Values.TryGetValue(DamageKey,out value)){Validate(value);return value;}int original=Original(b);return original>=0?original:ProjectileEngine.Get(s,b,WeaponProjectile.BFG);}
  public static int ImpactDamage(EngineSettings s,byte[] b){int original=Original(b),baseline=original>=0?Bin.U16(b,Stub+14):ProjectileEngine.Get(s,b,WeaponProjectile.BFG);return Custom(s,b)?(baseline&255)|0x7f00:baseline;}
  public static int EffectiveDamage(EngineSettings s,byte[] b){return Custom(s,b)?Damage(s,b):ImpactDamage(s,b);}
  public static void SetDamage(EngineSettings s,byte[] b,int value){Validate(value);Original(b);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();s.Values[DamageKey]=value;s.Values[ModeKey]=1;s.Values.Remove(ProjectileEngine.Key(WeaponProjectile.BFG));}
  public static void SetCustom(EngineSettings s,byte[] b,bool value){Original(b);if(s.Values==null)s.Values=new System.Collections.Generic.Dictionary<string,int>();s.Values[ModeKey]=value?1:0;}
  public static void Apply(Rom rom,byte[] target){
   var s=rom.Project.Engine;bool explicitChange=s.Values.ContainsKey(ModeKey)||s.Values.ContainsKey(DamageKey);if(!explicitChange)return;int original=Original(rom.Bytes);
   if(original<0&&!Custom(s,rom.Bytes))return;
   Boundaries(target);int current=Original(target);Bin.Require(current>=0||Enumerable.Range(Stub,16).All(p=>target[p]==0),"BFG secondary damage alignment space is already used by another ROM modification.");
   Action<int,byte[]> write=(p,data)=>{for(int i=0;i<data.Length;i++){if(target[p+i]!=data[i])rom.Budget.EnginePatched++;target[p+i]=data[i];}};
   int baseline=original>=0?Bin.U16(rom.Bytes,Stub+14):Bin.U16(rom.Bytes,0x1f0000+(int)WeaponProjectile.BFG+13);
   if(Custom(s,rom.Bytes)){
    write(Stub,Build(Damage(s,rom.Bytes)));write(Stub+14,new byte[]{(byte)baseline,(byte)(baseline>>8)});write(Call,new byte[]{0x94,0xff,0x3e,0x9d,1});ProjectileEngine.Verify(rom.Bytes,WeaponProjectile.BFG);
    // Keep127 as the native BFG type marker in the queued blast. Only the
    // already-classified radius caller receives the custom damage argument.
    write(0x1f0000+(int)WeaponProjectile.BFG+14,new byte[]{127});
   }else{write(Call,new byte[]{0x94,0xff,0xd7,0x91,1});write(Stub,new byte[16]);write(0x1f0000+(int)WeaponProjectile.BFG+13,new byte[]{(byte)baseline,(byte)(baseline>>8)});}
  }
 }
 public sealed class BfgBlastProperties {
  readonly EngineSettings settings;readonly byte[] bytes;
  public BfgBlastProperties(EngineSettings s,byte[] b){settings=s;bytes=b;BfgBlastSettings.Original(b);}
  [Category("BFG secondary blast"),DisplayName("Custom secondary damage"),RefreshProperties(RefreshProperties.All),Description("SNES Doom uses a line-of-sight secondary blast instead of PC Doom's40-ray tracer fan. Customize that secondary damage while retaining the native BFG type marker and player immunity. Uses an existing16-byte alignment slot; no extra asset allocation. Original projectile damage is saved and restored when this is turned off.")]
  public bool Custom {get{return BfgBlastSettings.Custom(settings,bytes);}set{BfgBlastSettings.SetCustom(settings,bytes,value);}}
  [Category("BFG secondary blast"),DisplayName("Damage multiplier"),RefreshProperties(RefreshProperties.All),Description("0..127, multiplied by one native random roll for each eligible visible target. Editing enables custom secondary damage. Retail direct impact remains unchanged. Modified projectile words use the native127 type marker while enabled; turning custom damage off restores their saved impact word.")]
  public int Damage {get{return BfgBlastSettings.Damage(settings,bytes)>>8;}set{Bin.Require(value>=0&&value<=127,"BFG damage must be0..127.");BfgBlastSettings.SetDamage(settings,bytes,(BfgBlastSettings.Damage(settings,bytes)&255)|(value<<8));}}
  [Category("BFG secondary blast"),DisplayName("Damage rolls"),RefreshProperties(RefreshProperties.All),TypeConverter(typeof(BlastDamageRollsConverter)),Description("Choose1..64 positive native damage rolls. Larger counts can overflow the engine's signed8-bit multiplication and are not offered for custom secondary damage.")]
  public DamageRolls Rolls {get{return (DamageRolls)(BfgBlastSettings.Damage(settings,bytes)&255);}set{Bin.Require(Enum.IsDefined(typeof(DamageRolls),value),"Choose native damage rolls.");BfgBlastSettings.SetDamage(settings,bytes,(BfgBlastSettings.Damage(settings,bytes)&0xff00)|(int)value);}}
 }
 public sealed class BlastDamageRollsConverter:EnumConverter {
  public BlastDamageRollsConverter():base(typeof(DamageRolls)){}
  public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){var projectile=context==null?null:context.Instance as ProjectileProperties;bool full=projectile!=null&&!projectile.BfgSecondary;return new StandardValuesCollection(Enum.GetValues(typeof(DamageRolls)).Cast<DamageRolls>().Where(v=>full||(int)v<=63).ToArray());}
 }
}
