using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
namespace DoomSNESed {
    public static class EditorProcessLaunch {
        public static ProcessStartInfo Create(string executable,string source,string project,int slot){
            Bin.Require(slot>=0&&slot<27,"Invalid editor map slot.");
            return new ProcessStartInfo{FileName=executable,Arguments="--rom "+ConverterPlayback.Quote(source)+" --project "+ConverterPlayback.Quote(project)+" --map "+slot,WorkingDirectory=Path.GetDirectoryName(Path.GetFullPath(executable)),UseShellExecute=false};
        }
    }
    // Explicit editor sessions must not inherit the last F6 recovery project.
    public sealed partial class EditorForm {
        void SaveAndReturn(string source,string project){
            NeedRom();var original=new Rom(source,Path.Combine(root,"editor-data"));
            Bin.Require(rom.SourceHash==original.SourceHash,"Return to the original handoff ROM before saving back to DoomSNESconv.");
            if(ToolsProject.IsPath(project))SaveSharedProject(project);else rom.SaveProject(project);projectPath=Path.GetFullPath(project);dirty=false;Close();
        }
        public void OpenExactProject(string source,string project,int? slot){
            if(ToolsProject.IsPath(project)){OpenSharedProject(project);if(slot.HasValue&&rom!=null)RefreshMaps(slot.Value,"");return;}
            var loaded=new Rom(source,Path.Combine(root,"editor-data"));
            loaded.LoadProject(project);
            int selected=slot??(loaded.Project.CampaignSlots==null?0:loaded.Project.CampaignSlots[0]);
            Bin.Require(loaded.Project.Maps.Any(m=>m.Slot==selected),"The requested level is not in this project.");
            // Validate everything before replacing the current editor state.
            if(!CanDiscard())return;
            rom=loaded;actorPlacement.Clear();Context.Rom=rom;canvas.Rom=scene.Rom=rom;
            projectPath=Path.GetFullPath(project);dirty=false;undo.Clear();redo.Clear();
            RefreshMaps(selected,"");lastSnapshot=Snapshot();
            Status("Project opened at "+map.Name+". Ctrl+S saves edits back to this project.");
        }
    }
    public sealed class EditorLaunchArguments {
        public string Rom,Project;public int? Slot;
        public static EditorLaunchArguments Parse(string[] args){
            var result=new EditorLaunchArguments();
            if(args.Length==0)return result;
            if(args[0]!="--rom"){
                Bin.Require(args.Length==1&&!args[0].StartsWith("--",StringComparison.Ordinal),"Use --rom <ROM> [--project <SNED>] [--map <internal slot>].");
                result.Rom=args[0];return result;
            }
            Bin.Require(args.Length>=2,"--rom needs a ROM filename.");result.Rom=args[1];
            for(int i=2;i<args.Length;i+=2){
                Bin.Require(i+1<args.Length,"Missing value for "+args[i]+".");
                if(args[i]=="--project"){
                    Bin.Require(result.Project==null,"--project may only be specified once.");result.Project=args[i+1];
                }else if(args[i]=="--map"){
                    int slot;Bin.Require(!result.Slot.HasValue&&int.TryParse(args[i+1],out slot)&&slot>=0&&slot<27,"--map needs one internal level slot from 0 to 26.");
                    result.Slot=int.Parse(args[i+1]);
                }else throw new InvalidDataException("Unknown editor option: "+args[i]);
            }
            return result;
        }
    }
}
