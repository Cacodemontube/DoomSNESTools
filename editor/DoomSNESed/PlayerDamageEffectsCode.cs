using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed class PlayerDamageEffect {
  // Low selectors are stable actor types, independent of program relocation.
  // High selectors identify a stock projectile's native MData definition.
  public int Definition,Strength,StunTicks;public bool Projectile;
  public void Validate(){Bin.Require((Definition>=0x8000&&Definition<65536||!Projectile&&(Definition>=6&&Definition<=14||Definition>=70&&Definition<=255))&&Strength>=0&&Strength<=127&&StunTicks>=0&&StunTicks<=18000,"Invalid native player damage effect.");}
 }
 // Native damage-target wrapper installed by PlayerDamageEffectsAllocation.
 // Exact generic-dispatch hook; preserves R6..R13, including ceiling task
 // state. No-profile, dead, invulnerable and non-player targets stay native.
 // All temporary saves occupy the separate inactive condition record.
 // A verified, unreachable12-byte bank0 alignment slot restores R8 after
 // the bank transition; no caller's task pointer is sacrificed for LJMP.
 public static class PlayerDamageEffectsCode {
  public const int Hook=0x11ef,Relay=0x1373,RelaySize=12;
  public static readonly byte[] Native={0x3d,0xa0,0xc6,0x6d,0x08,0x05,0xbd,0xff,0x01,0x85,0x01};
  public static byte[] Bridge(int p){Bin.Require(p>=0x1e0010&&p<0x1f0000,"Damage wrapper must fit native bank5e.");return new byte[]{0x22,0xb8,0xf0,(byte)p,(byte)(p>>8),0xa8,0x5e,0x3d,0x98,1,1};}
  public static byte[] RelayBytes(){return new byte[]{0x28,0xb2,0xff,0x01,0x85,1,0x28,0xb2,0xff,0xfa,0x91,0xbd};}
  public static void ValidateLayout(byte[] rom){Bin.Require(rom!=null&&rom.Length>=0x200000&&!RomLayout.SourceBuilt(rom)&&Bin.Matches(rom,Hook,Native)&&Bin.Matches(rom,Relay-4,new byte[]{0xff,0xc8,0x9f,0x32})&&(Bin.Matches(rom,Relay,new byte[12])&&(Bin.Matches(rom,Relay+12,new byte[8])||EnemyContactAllocation.Find(rom)!=null)&&NativeFaceControllerAllocation.RelayAvailable(rom))&&Bin.Matches(rom,Relay+26,new byte[]{0xf0,0x5c,0x94,0xa8,0,0x3d,0x98,1}),"Native damage dispatcher or unreachable return-relay alignment differs.");PickupMagnetPoolCode.ValidateLayout(rom);}
  static void Address(AutomapSectorPolygonCode.Code c,int obj,int offset,int result){c.Emit(0xa0,(byte)offset,(byte)(0xb0+obj),(byte)(0x10+result),0x50);}
  static void Save(AutomapSectorPolygonCode.Code c,int offset,int register){Address(c,9,offset,0);c.Emit((byte)(0xb0+register),0x30);}
  static void Load(AutomapSectorPolygonCode.Code c,int offset,int register){Address(c,9,offset,0);c.Emit((byte)(0x10+register),0x40);}
  static void NativeReturn(AutomapSectorPolygonCode.Code c,bool player){c.Emit(0x22,0xb8);c.Word(0,0x8000+Relay+(player?0:6));c.Emit(0xa8,0,0x3d,0x98,1);}
  static void ProfileLookup(AutomapSectorPolygonCode.Code c,IList<PlayerDamageEffect> effects,string prefix,bool select){
   Address(c,12,30,0);c.Emit(0x13,0x40);Address(c,12,5,0);c.Emit(0x12,0x3d,0x40);
   for(int i=0;i<effects.Count;i++){c.Word(1,effects[i].Definition);c.Emit((byte)(effects[i].Definition<256?0xb2:0xb3),0x3f,0x61);c.If(9,select?"effect"+i:prefix);}
  }
  public static byte[] Build(int p,int storage,int knockback,IList<PlayerDamageEffect> effects,int owners=0,bool custom=false){Bridge(p);Bin.Require(storage>=0x1e0010&&storage+PlayerConditionDamageStorageCode.Size<=0x1f0000&&knockback>=0x1e0010&&knockback+PlayerDamageKnockbackCode.Size<=0x1f0000&&effects!=null&&effects.Count<=256&&(owners==0||owners>=0x1e0010&&owners+PlayerDamageOwnerCode.Size<=0x1f0000),"Invalid damage helper dependencies.");foreach(var effect in effects)effect.Validate();Bin.Require(effects.Select(v=>v.Definition).Distinct().Count()==effects.Count,"Duplicate native damage profiles.");bool inherit=owners!=0&&effects.Any(e=>e.Definition<256);var c=new AutomapSectorPolygonCode.Code(p&65535,p&65535);
   c.Emit(0x28,0xb2,0x3d,0xa0,0xc6,0x6d);c.If(8,"otherTarget");c.Word(1,0x5a8e);c.Emit(0xbd,0x3f,0x61);c.If(8,"nativePlayer");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"PlayerDead"));c.Emit(0x20,0xb0);c.If(8,"nativePlayer");c.Emit(EngineRamLayout.Retail.WordInstruction(false,0,"InvulnerableCount"));c.Emit(0xe0);c.If(10,"nativePlayer");
   c.Word(1,PickupMagnetPoolCode.MovableStart+38);c.Emit(0xbc,0x13,0x61);c.If(12,"nativePlayer");c.Word(1,PickupMagnetPoolCode.MovableEnd);c.Emit(0xbc,0x3f,0x61);c.If(13,"nativePlayer");c.Word(1,38);
   c.Mark("align");c.Emit(0x20,0xb3);c.If(9,"aligned");c.Emit(0x23,0x61);c.If(12,"nativePlayer");c.Jump("align");
   c.Mark("aligned");c.Emit(0x23,0xbc,0x43,0xd0);c.If(9,"nativePlayer");Address(c,12,4,0);c.Emit(0x3d,0x40);c.Word(1,0x40);c.Emit(0x71);c.If(9,"nativePlayer");ProfileLookup(c,effects,"hasEffect",false);if(custom){c.Word(1,64);c.Emit(0xb2,0x3f,0x61);c.If(12,"noCustomBefore");c.Word(1,69);c.Emit(0xb2,0x3f,0x61);c.If(13,"noCustomBefore");NativeProjectileResponseCode.Emit(c,"hasEffect","noCustomBefore");c.Mark("noCustomBefore");Address(c,12,5,0);c.Emit(0x12,0x3d,0x40);}if(inherit){c.Word(1,64);c.Emit(0xb2,0x3f,0x61);c.If(12,"nativePlayer");c.Word(1,69);c.Emit(0xb2,0x3f,0x61);c.If(12,"hasEffect");}c.Jump("nativePlayer");
   c.Mark("hasEffect");c.Emit(0x25,0xbb,0x2d,0xb4);c.WordLabel(11,"allocated");c.Word(15,storage);c.Emit(1);c.Mark("allocated");c.Emit(0x20,0xbe);c.If(9,"noState");Address(c,14,28,0);c.Emit(0xb9,0x30,0x29,0xbe);
   Save(c,12,13);Save(c,22,6);Save(c,24,7);Save(c,26,8);Save(c,30,10);Save(c,32,5);Save(c,34,12);c.Emit(EngineRamLayout.Retail.WordInstruction(false,13,"MPPlayerObject"));Save(c,36,13);
   ProfileLookup(c,effects,"",true);if(custom){c.Word(1,64);c.Emit(0xb2,0x3f,0x61);c.If(12,"noCustomAfter");c.Word(1,69);c.Emit(0xb2,0x3f,0x61);c.If(13,"noCustomAfter");NativeProjectileResponseCode.Emit(c,"customEffect","noCustomAfter");c.Mark("noCustomAfter");}if(inherit){c.WordLabel(11,"shooter");c.Word(15,owners);c.Emit(1);c.Mark("shooter");c.Emit(0x20,0xb0);c.If(9,"restore");c.Emit(0x3e,0x55,0x12,0x3d,0x40);for(int i=0;i<effects.Count;i++)if(effects[i].Definition<256){c.Word(1,effects[i].Definition);c.Emit(0xb2,0x3f,0x61);c.If(9,"inherited"+i);}}c.Jump("restore");
   for(int i=0;i<effects.Count;i++){var effect=effects[i];c.Mark("effect"+i);if(inherit){c.Word(6,effect.Projectile?1:0);c.Jump("apply"+i);if(effect.Definition<256){c.Mark("inherited"+i);c.Word(6,1);}c.Mark("apply"+i);}c.Word(10,effect.StunTicks);c.Word(7,effect.Strength);if(!inherit)c.Word(6,effect.Projectile?1:0);c.WordLabel(11,"impulse"+i);c.Word(15,knockback);c.Emit(1);c.Mark("impulse"+i);c.Jump("stun");}
   if(custom){c.Mark("customEffect");c.Emit(0x27,0xb1,0x2a,0xb2);c.Word(6,1);c.WordLabel(11,"customImpulse");c.Word(15,knockback);c.Emit(1);c.Mark("customImpulse");c.Jump("stun");}c.Mark("stun");Address(c,9,10,1);c.Emit(0x41,0x3f,0x6a);c.If(13,"restore");c.Emit(0xba,0x31);
   c.Mark("restore");Load(c,12,4);Load(c,22,6);Load(c,24,7);Load(c,26,8);Load(c,30,10);Load(c,32,11);Load(c,34,12);Load(c,36,13);Load(c,28,9);c.Jump("nativePlayer");
   c.Mark("noState");c.Emit(0x24,0xbd,0x2b,0xb5);c.Emit(EngineRamLayout.Retail.WordInstruction(false,13,"MPPlayerObject"));
   c.Mark("nativePlayer");NativeReturn(c,true);c.Mark("otherTarget");NativeReturn(c,false);
   Func<int,int> map;var b=c.FinishCompacted(out map);Bin.Require(p+b.Length<=0x1f0000,"Damage wrapper exceeds native bank5e.");return b;
  }
 }
}
