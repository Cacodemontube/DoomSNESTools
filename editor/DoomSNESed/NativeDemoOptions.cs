using System;using System.Linq;
namespace DoomSNESed {
 public static class NativeDemoOptions {
  public static NativeDemoProject Current(EngineSettings settings,byte[] source){var draft=settings==null?null:settings.Demo;if(draft!=null&&(draft.Removed||draft.Data!=null||draft.Additional!=null&&draft.Additional.Count!=0))return draft.Clone();var original=NativeDemoProject.Import(source);if(draft==null)return original;if(original!=null){original.Enabled=draft.Enabled;return original;}return draft.Clone();}
  public static void SetRecording(EngineSettings settings,byte[] source,byte[] bytes,string name){var recording=NativeDemoRecording.Read(bytes,name);var current=Current(settings,source);var value=current??new NativeDemoProject();value.Removed=false;value.Name=recording.Name;value.Data=recording.Bytes;settings.Demo=value;}
  public static void SetEnabled(EngineSettings settings,byte[] source,bool enabled){Bin.Require(!RomLayout.SourceBuilt(source),"Automatic demo playback is not mapped for this relocated DoomFX engine.");var draft=Current(settings,source)??new NativeDemoProject();if(enabled){draft.Validate();draft.Read();if(NativeStartupFlow.Get(settings,source,1)==0)NativeStartupFlow.Set(settings,source,1,1);TitleBehavior.Set(settings,source,false);XbandRoulette.Set(settings,source,false);}draft.Enabled=enabled;settings.Demo=draft;}
  public static void DisableForTitle(EngineSettings settings,byte[] source){var draft=Current(settings,source);if(draft!=null&&draft.Enabled){draft.Enabled=false;settings.Demo=draft;}}
  internal static bool UsesMouse(EngineSettings settings,byte[] source){
   return MouseLoaderFormat.Find(source)!=null||NativeMouseSettings.Get(settings,source)||NativeLookSettings.Flags(settings,source)!=0||settings.Values!=null&&settings.Values.Keys.Any(MouseActionProfile.Resolve);
  }
  internal static int RecordingCost(NativeDemoProject project,NativeDemoEntry entry){
   return entry.Data.Length+(project.UsesPlaylist()?NativeDemoStreams.HeaderSize+NativeDemoPlaylistCode.RecordBytes:0);
  }
  public static int AllocationBytes(EngineSettings settings,byte[] source){
   var draft=Current(settings,source);
   if(draft==null||draft.Data==null)return 0;
   draft.Validate();
   return NativeDemoAllocation.CodeSize(draft,UsesMouse(settings,source))+(draft.UsesPlaylist()?draft.Entries().Sum(e=>e.Data.Length+NativeDemoStreams.HeaderSize):0);
  }
 }
}
