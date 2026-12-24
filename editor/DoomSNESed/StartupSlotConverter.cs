using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace DoomSNESed {
    public sealed class StartupSlotConverter : Int32Converter {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context){return true;}
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context){return true;}
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context){
            var page=context==null?null:context.Instance as NativeStartupFlowProperties;
            return new StandardValuesCollection(page==null?new[]{0}:page.Choices());
        }
        public override object ConvertTo(ITypeDescriptorContext context,CultureInfo culture,object value,Type type){
            var page=context==null?null:context.Instance as NativeStartupFlowProperties;
            if(page!=null&&value is int&&type==typeof(string)){
                int slot=(int)value;
                return slot.ToString(culture)+"  -  "+page.Label(slot);
            }
            return base.ConvertTo(context,culture,value,type);
        }
        public override object ConvertFrom(ITypeDescriptorContext context,CultureInfo culture,object value){
            string text=value as string;
            if(text!=null)value=text.Split(new[]{"  -  "},StringSplitOptions.None)[0];
            return base.ConvertFrom(context,culture,value);
        }
    }
}
