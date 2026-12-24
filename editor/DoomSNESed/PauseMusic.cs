using System;using System.Collections.Generic;using System.Linq;
namespace DoomSNESed {
 public static class PauseMusic {
  public const string Key="screens.menu.continueMusic";
  public static EngineBlob Blob(byte[] bytes){return EngineStorage.Owned(bytes).FirstOrDefault(b=>b.Kind==EngineStorage.PauseMusicKind&&b.Pointers.Length>0);}
  public static bool Original(byte[] bytes){Bin.Require(!RomLayout.SourceBuilt(bytes),"Pause-music mappings for relocated engines are not verified.");if(Bin.Matches(bytes,PauseMusicCode.Toggle,PauseMusicCode.NativeToggle)){Bin.Require(Bin.Matches(bytes,PauseMusicCode.EnterCommand,PauseMusicCode.DriverCall)&&Bin.Matches(bytes,PauseMusicCode.ExitCommand,PauseMusicCode.DriverCall),"Unsupported menu music commands.");return false;}var owned=Blob(bytes);Bin.Require(owned!=null,"Unsupported pause-music bridge or helper.");return PauseMusicCode.Read(bytes,owned.InitialAddress+16);}
  public static void Apply(Rom rom,byte[] target,List<Section> free){
   int value;bool changed=rom.Project.Engine!=null&&rom.Project.Engine.Values!=null&&rom.Project.Engine.Values.TryGetValue(Key,out value);if(!changed){var prior=Blob(target);if(prior!=null){rom.Budget.EngineAllocated+=prior.Data.Length;rom.Budget.Capacity+=prior.Data.Length;}return;}
   value=rom.Project.Engine.Values[Key];Bin.Require(value==0||value==1,"Invalid pause-music setting.");Original(rom.Bytes);if(value==0&&Blob(rom.Bytes)==null)return;EngineStorage.Allocate(rom,target,free,PauseMusicCode.Build(value!=0),EngineStorage.PauseMusicKind,31,PauseMusicCode.Toggle+1);
  }
 }
}
