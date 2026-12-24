using System;
using System.IO;
using System.Threading.Tasks;
namespace DoomSNESed {
 public sealed partial class EditorForm {
  sealed class LoadedEditorRom {internal Rom Rom;internal string Notice;internal bool Restored;}
  static LoadedEditorRom ReadEditorRom(string path,string data,string patchDirectory){var loaded=new Rom(path,data);string notice;bool restored=EditorProjectRecovery.TryRestore(loaded,patchDirectory,out notice);return new LoadedEditorRom{Rom=loaded,Notice=notice,Restored=restored};}
  void AcceptLoadedRom(LoadedEditorRom loaded){rom=loaded.Rom;sharedProject=null;actorPlacement.Clear();Context.Rom=rom;canvas.Rom=scene.Rom=rom;projectPath=null;dirty=false;undo.Clear();redo.Clear();RefreshMaps(rom.Project.CampaignSlots==null?0:rom.Project.CampaignSlots[0],"");lastSnapshot=Snapshot();Status(loaded.Restored?"Your applied project has been restored.":loaded.Notice??"ROM verified. Choose New map to draw, or edit a level from the list.");}
  async Task LoadRomAsync(string path){bool enabled=Enabled;Enabled=false;UseWaitCursor=true;Status("Loading ROM, maps and project recovery...");string data=Path.Combine(root,"editor-data"),patchDirectory=patchRoot;
   try{var loaded=await Task.Run(()=>ReadEditorRom(path,data,patchDirectory));if(!IsDisposed)AcceptLoadedRom(loaded);}
   finally{if(!IsDisposed){UseWaitCursor=false;Enabled=enabled;}}
  }
 }
}
