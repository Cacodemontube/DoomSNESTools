using System;using System.IO;using System.Diagnostics;using System.Linq;
namespace DoomSNESed {
 public static class ConverterPlayback {
  internal static string Quote(string path){Bin.Require(!path.Contains("\""),"Invalid launch path.");return "\""+Path.GetFullPath(path)+"\"";}
  // The legacy patch reader knows the original level and asset ranges.
  // Inline edits to these routines, like a relocated helper, need the
  // validated ROM path. Check restored patches against the base as well.
  internal static bool HasDirectGameplayEdits(byte[] image){
   return image!=null&&image.Length>=0x200000&&!RomLayout.SourceBuilt(image)&&
    (WeaponChordAllocation.Find(image)!=null||SoloStartAllocation.Find(image)!=null||StockAmmo.Installed(image)||
     MeleeReach.Installed(image)||DistanceSound.Installed(image));
  }
  public static bool RequiresDirectImage(byte[] image){EnemyContactAllocation.Check(image);PlayerDamageEffectsAllocation.Check(image);var hud=GameplayHudSettings.Find(image);if(hud!=null&&(GameplayHudSettings.Mask(hud.Data,16)&4096)!=0)GameplayHudSettings.Check(image);var sector=AutomapSectorAllocation.Find(image);return CampaignStorage.HasOmittedMaps(image)||MirrorMode.Active(image)||XbandPractice.Active(image)||HasDirectGameplayEdits(image)||NativeFloorAllocation.Find(image)!=null||NativeCheatAllocation.Find(image)!=null||NativeSystemInfoAllocation.Find(image)!=null||NativeFaceControllerAllocation.Find(image)!=null||NativeSoundRulesAllocation.Find(image)!=null||NativeDamageRulesAllocation.Find(image)!=null||NativeSectorExitAllocation.Find(image)!=null||NativeSectorDamageTimerAllocation.Find(image)!=null||EnemyContactAllocation.Find(image)!=null||PlayerDamageEffectsAllocation.Find(image)!=null||PlayerConditionAllocation.Find(image)!=null||LineTextAllocation.Find(image)!=null||AutomapWeaponLayerAllocation.Find(image)!=null||AdditionalWeaponCatalog.Find(image)!=null||NativeProjectileCatalog.Find(image)!=null||AddedSoundCatalog.Find(image)!=null||(sector!=null&&(sector.Indexed||sector.Live))||Enumerable.Range(0,8).Any(w=>WeaponCutStorage.Find(image,w)>=0)||ActorModule.Find(image)!=null||SuperFxCompactRevision.Find(image)||SuperFxRevisionAllocation.Find(image)!=null||IntermissionStoryScreen.NeedsDirectPlayback(image)||RendererAllocation.Find(image)!=null||EnemyBlastAllocation.Find(image)!=null||EngineStorage.Owned(image).Any(b=>b.Kind==EngineStorage.ViewBobKind&&ViewBobCode.WalkingScale(image,b.InitialAddress+16)||b.Kind==SpriteCatalogFormat.Kind||b.Kind==ActorProjectileOwnedFormat.Kind||b.Kind==ActorBehaviorOwnedFormat.Kind||b.Kind==ActorSoundCode.Kind||b.Kind==MapObjectStorage.Kind||b.Kind==IntermissionResults.Kind||b.Kind==CircleStrafeAllocation.Kind||b.Kind==PlayerSurfaceFrictionAllocation.Kind||b.Kind==PlayerSurfaceEyeAllocation.Kind||b.Kind==TitleMenuAllocation.Kind||b.Kind==SculpturedIntroAllocation.CodeKind||b.Kind==NativeDemoAllocation.Kind||b.Kind==EngineStorage.JumpKind&&PlayerJumpGravityFormat.LiveObjectsPayload(Bin.Slice(image,b.InitialAddress+16,PlayerJumpProgramCode.Size),b.InitialAddress+16));}
  static ProcessStartInfo Direct(string executable,string path,Rom image){
   Bin.Require(!RomLayout.SourceBuilt(image.Bytes),"This relocated DoomFX engine exports for emulators or hardware. PreviewEngine requires the supported 1995 layout.");
   return new ProcessStartInfo{FileName=executable,Arguments="--modified-rom --rom "+Quote(path)+" --no-launcher",
    WorkingDirectory=GameIntegration.PreviewWorkingDirectory(executable),UseShellExecute=false};
  }
  internal static ProcessStartInfo Expanded(string emulator,string image){
   Bin.Require(emulator==GameIntegration.Mesen||Path.IsPathRooted(emulator)&&File.Exists(emulator),"Choose a compatible 4 MiB Super FX emulator. Mesen is recommended.");
   return new ProcessStartInfo{FileName=emulator,Arguments=Quote(image),
    WorkingDirectory=Path.GetDirectoryName(Path.GetFullPath(emulator)),UseShellExecute=false};
  }
  public static ProcessStartInfo Prepare(string executable,string selected,string baseRom,string resources){
   return Prepare(executable,selected,baseRom,resources,false);
  }
  // Recording needs the private host's native controller-poll hook. No tool
  // command-line flags, recording environment or patches are sent to Mesen.
  internal static ProcessStartInfo Prepare(string executable,string selected,string baseRom,string resources,bool recording){
   byte[] expanded;
   return Prepare(executable,selected,baseRom,resources,recording,out expanded);
  }
  internal static ProcessStartInfo Prepare(string executable,string selected,string baseRom,string resources,bool recording,out byte[] expanded){
   expanded=null;
   Bin.Require(!string.IsNullOrEmpty(selected),"Build or open a campaign first.");
   string extension=Path.GetExtension(selected);
   bool explicitImage=extension.Equals(".sfc",StringComparison.OrdinalIgnoreCase)||extension.Equals(".smc",StringComparison.OrdinalIgnoreCase);
   string image=explicitImage?selected:Path.ChangeExtension(selected,".sfc");
   string patch=Path.ChangeExtension(selected,".dse");
   Rom companion=null;
   byte[] expectedBase=null;
   if(File.Exists(image)){
    companion=new Rom(image,resources);
    if(!explicitImage&&extension.Equals(".dse",StringComparison.OrdinalIgnoreCase)&&File.Exists(selected)){
     using(var header=File.OpenRead(selected))
     using(var input=new BinaryReader(header)){
      header.Position=8;
      expectedBase=input.ReadBytes(32);
      Bin.Require(input.ReadBytes(32).SequenceEqual(Bin.Hash(companion.Cartridge)),
       "The .sfc and .dse belong to different builds. Select the intended ROM directly or keep this patch in a separate folder.");
     }
    }
    if(!recording&&companion.Bytes.Length==0x400000){
     expanded=companion.Cartridge;
     return Expanded(GameIntegration.Mesen,image);
    }
   }
   Bin.Require(File.Exists(executable),"The bundled PreviewEngine is missing. Restore the preview-runtime folder.");
   if(companion!=null){
    if(explicitImage||RequiresDirectImage(companion.Bytes))return Direct(executable,image,companion);
   }
   Bin.Require(File.Exists(patch),"The native .dse campaign sidecar is missing. Rebuild with this converter.");
   Bin.Require(File.Exists(baseRom),"Choose the base SNES ROM first.");
   var source=new Rom(baseRom,resources);
   Bin.Require(!RomLayout.SourceBuilt(source.Bytes),"This relocated DoomFX engine exports for emulators or hardware. PreviewEngine patches require the supported 1995 layout.");
   if(expectedBase!=null&&source.IsModified&&HasDirectGameplayEdits(source.Bytes)&&expectedBase.SequenceEqual(Bin.Hash(source.Cartridge)))
    return Direct(executable,image,companion);
   return new ProcessStartInfo{FileName=executable,
    Arguments=(source.IsModified?"--modified-rom ":"")+"--rom "+Quote(baseRom)+" --campaign "+Quote(patch),
    WorkingDirectory=GameIntegration.PreviewWorkingDirectory(executable),UseShellExecute=false};
  }
 }
}
