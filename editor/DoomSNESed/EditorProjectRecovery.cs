using System;using System.IO;
namespace DoomSNESed {
 // Recovery is optional. A stale or damaged last-applied project must never
 // prevent opening a separately validated ROM, nor delete the saved project.
 public static class EditorProjectRecovery {
  public static bool TryRestore(Rom rom,string directory,out string notice){
   notice=null;string project=Path.Combine(directory,"active.sned");
   if(!File.Exists(Path.Combine(directory,"active.dse"))||!File.Exists(project))return false;
   try{rom.LoadProject(project);return true;}
   catch(Exception ex){
    if(!(ex is InvalidDataException||ex is IOException||ex is UnauthorizedAccessException||ex is ArgumentException||ex is InvalidOperationException||ex is FormatException))throw;
    notice="ROM opened. The last applied project could not be restored for this ROM; its saved files were kept. "+ex.Message;return false;
   }
  }
 }
}
