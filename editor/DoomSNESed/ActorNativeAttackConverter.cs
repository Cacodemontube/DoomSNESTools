using System;using System.Linq;using System.ComponentModel;using System.Globalization;
namespace DoomSNESed {
 public sealed class ActorNativeAttackConverter:EnumConverter {
  public ActorNativeAttackConverter():base(typeof(ActorNativeAttack)){}
  static string Label(ActorNativeAttack value){switch(value){case ActorNativeAttack.BarrelExplosion:return "Barrel explosion (native blast)";case ActorNativeAttack.Hitscan:return "Hitscan shot";case ActorNativeAttack.BaronFireball:return "Baron fireball";case ActorNativeAttack.CacodemonFireball:return "Cacodemon fireball";case ActorNativeAttack.ImpFireball:return "Imp fireball";default:return value.ToString();}}
  public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){return new StandardValuesCollection(Enum.GetValues(typeof(ActorNativeAttack)).Cast<ActorNativeAttack>().Where(a=>a!=ActorNativeAttack.NotAvailable&&a!=ActorNativeAttack.SoundOnly).ToArray());}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type destination){if(destination==typeof(string)&&value is ActorNativeAttack)return Label((ActorNativeAttack)value);return base.ConvertTo(context,culture,value,destination);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){var text=value as string;if(text!=null)foreach(ActorNativeAttack attack in Enum.GetValues(typeof(ActorNativeAttack)))if(string.Equals(text,Label(attack),StringComparison.OrdinalIgnoreCase))return attack;return base.ConvertFrom(context,culture,value);}
 }
}
