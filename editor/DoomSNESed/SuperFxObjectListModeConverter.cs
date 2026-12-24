using System;using System.ComponentModel;using System.Globalization;
namespace DoomSNESed {
 public sealed class SuperFxObjectListModeConverter:EnumConverter {
  public SuperFxObjectListModeConverter():base(typeof(SuperFxObjectListMode)){}
  static string Label(SuperFxObjectListMode value){return value==SuperFxObjectListMode.Revision2?"Revision 2 ordering (retail)":"Revision 1 / 1A ordering (source workaround)";}
  public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type destination){
   if(destination==typeof(string)&&value is SuperFxObjectListMode)return Label((SuperFxObjectListMode)value);
   return base.ConvertTo(context,culture,value,destination);
  }
  public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){
   var text=value as string;if(text!=null)foreach(SuperFxObjectListMode mode in Enum.GetValues(typeof(SuperFxObjectListMode)))if(string.Equals(text,Label(mode),StringComparison.OrdinalIgnoreCase))return mode;
   return base.ConvertFrom(context,culture,value);
  }
 }
}
