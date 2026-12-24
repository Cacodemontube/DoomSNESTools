using System.Collections.Generic;
using System.Windows.Forms;
namespace DoomSNESed {
    internal static class WorkspaceDiagnostics {
        internal static void Configure(Form form){string value=System.Environment.GetEnvironmentVariable("DOOMSNESTOOLS_PREVIEW_SIZE");if(string.IsNullOrEmpty(value))return;var parts=value.Split('x');int width,height;if(parts.Length==2&&int.TryParse(parts[0],out width)&&int.TryParse(parts[1],out height)&&width>=640&&height>=480&&width<=4096&&height<=2160)form.Size=new System.Drawing.Size(width,height);}
        internal static IEnumerable<string> Layout(Control root){return Walk(root,"");}
        static IEnumerable<string> Walk(Control control,string indent){yield return indent+control.GetType().Name+" "+control.Name+" "+control.Bounds+" visible="+control.Visible+" dock="+control.Dock;foreach(Control child in control.Controls)foreach(string line in Walk(child,indent+"  "))yield return line;}
    }
}
