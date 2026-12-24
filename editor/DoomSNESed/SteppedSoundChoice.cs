using System;using System.Linq;using System.ComponentModel;using System.Globalization;
namespace DoomSNESed {
 [TypeConverter(typeof(SteppedSoundChoiceConverter))]public enum SteppedSound {None=-1}
 public sealed class SteppedSoundChoiceConverter:EnumConverter {
  public SteppedSoundChoiceConverter():base(typeof(SteppedSound)){}
  static SoundChoiceCatalog Choices(ITypeDescriptorContext context){var owner=context==null?null:context.Instance as ISoundChoiceContext;return owner==null?null:owner.SoundChoices;}
  static int Count(ITypeDescriptorContext context){var catalog=Choices(context);return catalog==null?107:catalog.Count;}
  static string Label(ITypeDescriptorContext context,int id){var catalog=Choices(context);return id<0?"None (silent)":catalog==null?((WeaponEffect)id).ToString():catalog.Label(id);}
  public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){return new StandardValuesCollection(Enumerable.Range(-1,Count(context)+1).Select(i=>(SteppedSound)i).ToArray());}
  public override bool IsValid(ITypeDescriptorContext context,object value){int id;try{id=Convert.ToInt32(value,CultureInfo.InvariantCulture);}catch{return false;}return id>=-1&&id<Count(context);}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type type){if(type==typeof(string)&&IsValid(context,value))return Label(context,Convert.ToInt32(value,CultureInfo.InvariantCulture));return base.ConvertTo(context,culture,value,type);}
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){var text=value as string;if(text!=null){for(int i=-1;i<Count(context);i++)if(string.Equals(text,Label(context,i),StringComparison.OrdinalIgnoreCase))return (SteppedSound)i;throw new FormatException("Choose a movement sound included in this ROM, or None.");}return base.ConvertFrom(context,culture,value);}
 }
}
