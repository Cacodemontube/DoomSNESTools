using System;
using System.IO;
using System.Windows.Forms;
namespace DoomSNESed {
    static class ToolsProjectDialogs {
        public const string Filter="DoomSNESTools shared project|*.sntproj";
        public static string ResolveRom(IWin32Window owner,ToolsProject document,string projectPath,string current){
            foreach(string path in new[]{current,document.BaseRomPath,string.IsNullOrEmpty(document.BaseRomPath)?null:Path.Combine(Path.GetDirectoryName(Path.GetFullPath(projectPath)),Path.GetFileName(document.BaseRomPath))})
                if(document.MatchesRom(path))return path;
            using(var dialog=new OpenFileDialog{Title="Locate this project's original Doom SNES ROM",Filter="Doom SNES ROM|*.sfc;*.smc"}){
                if(dialog.ShowDialog(owner)!=DialogResult.OK)return null;
                Bin.Require(document.MatchesRom(dialog.FileName),"This is a different base ROM. Select the original ROM used by this project, not its exported modified ROM.");
                return dialog.FileName;
            }
        }
    }
    public sealed partial class EditorForm {
        ToolsProject sharedProject;
        void OpenSharedProject(string path){
            var document=ToolsProject.Read(path);
            string source=ToolsProjectDialogs.ResolveRom(this,document,path,rom==null?null:rom.PathName);
            if(source==null)return;
            var loaded=document.OpenNative(source,Path.Combine(root,"editor-data"));
            if(!CanDiscard())return;
            rom=loaded;sharedProject=document;actorPlacement.Clear();Context.Rom=rom;canvas.Rom=scene.Rom=rom;
            projectPath=Path.GetFullPath(path);dirty=false;undo.Clear();redo.Clear();
            RefreshMaps(document.SelectedSlot,"");lastSnapshot=Snapshot();
            Status("Shared project opened. Save this same .sntproj to continue in DoomSNESconv.");
        }
        void SaveSharedProject(string path){
            NeedRom();
            Bin.Require(!string.Equals(Path.GetFullPath(path),rom.PathName,StringComparison.OrdinalIgnoreCase),"Choose a project filename, not the base ROM.");
            var document=sharedProject??new ToolsProject{BaseRomPath=rom.PathName,BaseRomSha256=rom.SourceHash};
            document.CaptureNative(rom);document.SelectedSlot=map.Slot;document.Save(path);sharedProject=document;
        }
    }
}
