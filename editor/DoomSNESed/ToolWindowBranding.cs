using System;using System.Linq;using System.Drawing;using System.Reflection;using System.Runtime.CompilerServices;using System.Windows.Forms;
namespace DoomSNESed {
 internal static class ToolWindowBranding {
  sealed class Owned {internal Icon Icon;}
  static readonly ConditionalWeakTable<Form,Owned> Windows=new ConditionalWeakTable<Form,Owned>();
  static readonly Lazy<Icon> Source=new Lazy<Icon>(()=>{
#if DOOM_CONVERTER
   return ConverterBranding.LoadIcon();
#else
   return EditorIcon();
#endif
  });
  internal static Icon EditorIcon(){
#if TOOLS_UNIX
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("DoomSNESed.Icon.ico"))
    if(stream!=null)using(var icon=new Icon(stream,32,32))return (Icon)icon.Clone();
#endif
   return Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
  }
  static bool installed;
  internal static void Apply(Form form){if(!installed){installed=true;Application.Idle+=delegate{foreach(var window in Application.OpenForms.Cast<Form>().ToArray())Apply(window);};}Owned existing;if(form.IsDisposed||Windows.TryGetValue(form,out existing))return;var icon=Source.Value;if(icon==null)return;var state=new Owned{Icon=(Icon)icon.Clone()};Windows.Add(form,state);form.Icon=state.Icon;form.Disposed+=delegate{state.Icon.Dispose();Windows.Remove(form);};}
 }
}
