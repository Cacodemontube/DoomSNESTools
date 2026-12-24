using System;using System.ComponentModel;using System.Globalization;
namespace DoomSNESed {
 [TypeConverter(typeof(PickupBoostMultiplierConverter))]
 public enum PickupBoostMultiplier {Unchanged=0,Double=2,Triple=3,Quadruple=4}
 public sealed class PickupBoostMultiplierConverter:EnumConverter {
  public PickupBoostMultiplierConverter():base(typeof(PickupBoostMultiplier)){}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type destination){if(destination==typeof(string)&&value is PickupBoostMultiplier){int factor=(int)(PickupBoostMultiplier)value;return factor==0?"No new boost":factor+"x";}return base.ConvertTo(context,culture,value,destination);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){string text=value as string;if(text=="No new boost")return PickupBoostMultiplier.Unchanged;if(text=="2x")return PickupBoostMultiplier.Double;if(text=="3x")return PickupBoostMultiplier.Triple;if(text=="4x")return PickupBoostMultiplier.Quadruple;return base.ConvertFrom(context,culture,value);}
 }
 public sealed class PickupBoostProperty:PropertyDescriptor {
  readonly EngineSettings settings;readonly PlayerBoostConfig basis;readonly int type,effect,field;
  PickupBoostProperty(EngineSettings settings,PlayerBoostConfig basis,int type,int effect,int field):base("boost"+effect+"_"+field,new Attribute[]{new DisplayNameAttribute(field==0?"Multiplier":field==1?"Duration (seconds)":"Until level ends"),new CategoryAttribute(effect==0?"Damage boost":"Movement speed boost"),new RefreshPropertiesAttribute(RefreshProperties.All),new DescriptionAttribute(field==0?"Grant a 2x, 3x or 4x effect. These controls work independently of Use combined rewards. No new boost leaves any existing effect alone. Collecting again replaces the factor and refreshes its duration. Boosts share 4,624 ROM bytes plus the shared 1,552-byte reward dispatcher; the build report explains if they do not fit.":field==1?"Choose a multiplier first. Duration uses native 60 Hz fields, up to 546.1167 seconds. Disabled while Until level ends is enabled.":"Keep this effect until the next level. Turning this off starts with a 30-second duration.")}){this.settings=settings;this.basis=basis;this.type=type;this.effect=effect;this.field=field;}
  public static PropertyDescriptor[] Create(EngineSettings settings,PlayerBoostConfig basis,int type){var result=new PropertyDescriptor[6];for(int effect=0;effect<2;effect++)for(int field=0;field<3;field++)result[effect*3+field]=new PickupBoostProperty(settings,basis,type,effect,field);return result;}
  PlayerBoostConfig Current{get{return PlayerBoostSettings.Load(settings,basis);}}
  public override Type ComponentType{get{return typeof(PickupRewardProperties);}}
  public override Type PropertyType{get{return field==0?typeof(PickupBoostMultiplier):field==1?typeof(double):typeof(bool);}}
  public override bool IsReadOnly{get{var config=Current;return field!=0&&(config.Factor(type,effect)==0||field==1&&config.Duration(type,effect)==PlayerBoostConfig.LevelLong);}}
  public override object GetValue(object component){var config=Current;int duration=config.Duration(type,effect);return field==0?(object)(PickupBoostMultiplier)config.Factor(type,effect):field==1?(object)(duration==PlayerBoostConfig.LevelLong?0.0:duration/60.0):(object)(duration==PlayerBoostConfig.LevelLong);}
  public override void SetValue(object component,object value){Bin.Require(!IsReadOnly,"Choose a multiplier and a timed duration before editing this property.");var config=Current;int factor=config.Factor(type,effect),duration=config.Duration(type,effect);if(field==0){factor=(int)(PickupBoostMultiplier)value;duration=factor==0?0:duration==0?1800:duration;}else if(field==1)duration=PlayerBoostConfig.SecondsToFields((double)value);else duration=(bool)value?PlayerBoostConfig.LevelLong:1800;PlayerBoostSettings.Set(settings,basis,type,effect,factor,duration);OnValueChanged(component,EventArgs.Empty);}
  public override bool CanResetValue(object component){return settings.Values!=null&&(settings.Values.ContainsKey(PlayerBoostSettings.Key(type,effect*2))||settings.Values.ContainsKey(PlayerBoostSettings.Key(type,effect*2+1)));}
  public override void ResetValue(object component){PlayerBoostSettings.Set(settings,basis,type,effect,basis.Factor(type,effect),basis.Duration(type,effect));OnValueChanged(component,EventArgs.Empty);}
  public override bool ShouldSerializeValue(object component){return CanResetValue(component);}
 }
}
