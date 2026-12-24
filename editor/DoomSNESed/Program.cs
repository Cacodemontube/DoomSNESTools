using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Reflection;
#if DOOM_CONVERTER
[assembly: AssemblyTitle("DoomSNESconv")]
[assembly: AssemblyProduct("DoomSNESconv")]
[assembly: AssemblyDescription("PWAD optimization and native SNES Doom campaign converter")]
#else
[assembly: AssemblyTitle("DoomSNESed")]
[assembly: AssemblyProduct("DoomSNESed")]
[assembly: AssemblyDescription("SNES Doom Reality Engine level editor")]
#endif
[assembly: AssemblyVersion(DoomSNESed.BuildVersion.Numeric)]
[assembly: AssemblyFileVersion(DoomSNESed.BuildVersion.Numeric)]
[assembly: AssemblyInformationalVersion(DoomSNESed.BuildVersion.Label)]
namespace DoomSNESed {
    internal static class BuildVersion {
        internal const string Numeric="1.0.0.0", Label="V1.0";
    }

    public static class Program {
        [STAThread]public static int Main(string[] args) {
            bool automated=args.Length>0 && args[0]=="--ui-smoke-test";
            try {
                if(args.Length>0 && args[0]=="--self-test")return SelfTest.Run(args.Skip(1).ToArray());
                bool capture=args.Length>=3 && args[0]=="--ui-smoke-test";
                var launch=capture?new EditorLaunchArguments{Rom=args[1]}:EditorLaunchArguments.Parse(args);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                ThemePreferences.Initialize(!automated);var form=new EditorForm(launch.Rom,launch.Project,launch.Slot);ThemePreferences.Style(form);WorkspaceDiagnostics.Configure(form);
                if(capture)form.Shown+=delegate {
                    form.PrepareSmoke(args.Length>3?args[3]:"2d");
                    var timer=new Timer {Interval=500};timer.Tick+=delegate {
                        timer.Stop();try {using(var bitmap=new System.Drawing.Bitmap(form.Width,form.Height)) {form.DrawToBitmap(bitmap,new System.Drawing.Rectangle(System.Drawing.Point.Empty,bitmap.Size));bitmap.Save(args[2]);}File.WriteAllLines(args[2]+".layout.txt",WorkspaceDiagnostics.Layout(form));form.Close();}finally{timer.Dispose();}
                    };timer.Start();
                };
                Application.Run(form);return 0;
            } catch(Exception e) {GameIntegration.RecordError("DoomSNESed-error.log",e);if(!automated)MessageBox.Show(e.ToString(),"DoomSNESed");return 1;}
        }
    }
}




