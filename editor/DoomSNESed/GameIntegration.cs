using System;
using System.IO;
namespace DoomSNESed {
    public static class GameIntegration {
#if TOOLS_UNIX
        public const string Mesen="Mesen";
        internal const string OutputLibrary="DoomSNESMedia.dll";
        internal const string EmulatorFilter="Emulator executable|*";
        internal const string NodeBuilder="zdbsp";
        internal const string Runtime="PreviewEngine";
        internal static string EditorExecutable {
            get {
                var root=AppDomain.CurrentDomain.BaseDirectory;
                return Path.GetFullPath(Path.Combine(root,"..",Directory.Exists(Path.Combine(root,"..","MacOS"))?"MacOS":".","DoomSNESed"));
            }
        }
        // Keep generated files out of signed bundles and read-only installs.
        internal static string UserData {
            get {
                string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoomSNESTools");
                Directory.CreateDirectory(folder);
                return folder;
            }
        }
        public static string PatchDirectory {get{return Path.Combine(UserData,"preview-runtime","editor");}}
        internal static string PreviewWorkingDirectory(string exe){
            var dir=Path.Combine(UserData,"preview-runtime");
            Directory.CreateDirectory(dir);
            return dir;
        }
        internal static void RecordError(string name,Exception error) {
            Console.Error.WriteLine(error);
            try{File.WriteAllText(Path.Combine(UserData,name),error.ToString());}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
#else
        internal static string UserData {get{return AppDomain.CurrentDomain.BaseDirectory;}}
        public const string Mesen="Mesen.exe";
        internal const string OutputLibrary="winmm.dll";
        internal const string EmulatorFilter="Emulator application (*.exe)|*.exe";
        internal const string NodeBuilder="zdbsp.exe";
        internal const string Runtime="PreviewEngine.exe";
        internal static string EditorExecutable {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DoomSNESed.exe");}}
        public static string PatchDirectory {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview-runtime","editor");}}
        internal static string PreviewWorkingDirectory(string exe){return Path.GetDirectoryName(Path.GetFullPath(exe));}
        internal static void RecordError(string name,Exception error){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name),error.ToString());}
#endif
        // The user chooses an emulator only for an expanded ROM.
        public const string MesenPreviewNotice="Use an emulator with 4 MiB Super FX (FX3) support. Mesen is recommended. Speed may differ from original hardware.\r\n";
        public static string FindPreview(string toolsDirectory){
            string path=Path.GetFullPath(Path.Combine(toolsDirectory,"preview-runtime",Runtime));
            return File.Exists(path)?path:null;
        }
        public static string Preview {get{return FindPreview(AppDomain.CurrentDomain.BaseDirectory);}}
    }
}
