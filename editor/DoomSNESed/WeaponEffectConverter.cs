using System;using System.ComponentModel;using System.Globalization;
namespace DoomSNESed {
 public sealed class WeaponEffectConverter:EnumConverter {
  public WeaponEffectConverter():base(typeof(WeaponEffect)){}
  static string Label(WeaponEffect effect){string name=effect.ToString();int suffix=name.LastIndexOf('_');return (suffix>0?name.Substring(0,suffix).Replace('_',' '):name)+" ("+(int)effect+")";}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type destinationType){if(destinationType==typeof(string)&&value is WeaponEffect)return Label((WeaponEffect)value);return base.ConvertTo(context,culture,value,destinationType);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){var label=value as string;if(label!=null)foreach(WeaponEffect effect in Enum.GetValues(typeof(WeaponEffect)))if(label==Label(effect))return effect;return base.ConvertFrom(context,culture,value);}
 }
}
