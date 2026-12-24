using System;using System.Linq;
namespace DoomSNESed {
 // Source-bound validation and coordinated weapon/pickup allocation.
 internal static class AdditionalWeaponCompile {
  internal static void ValidateDraft(Rom rom,EngineSettings settings,SpriteProjectDraft sprites,AudioProject audio){if(settings==null||settings.Weapons==null)return;var installed=SpriteCatalogHooks.FindDirectory(rom.Bytes);int count=sprites==null?(installed==null?232:installed.Count):sprites.Count;settings.Weapons.Validate(rom,settings.Projectiles,count);int sounds=SoundChoiceCatalog.For(rom.Bytes,audio==null?null:audio.Added).Count;Bin.Require(settings.Weapons.Entries.All(e=>e.Action.Sound<sounds),"An added weapon references a sound absent from this project.");}
  internal static void RemapSounds(byte[] source,byte[] target,EngineSettings settings,int oldCount,int stagedCount,int newCount,Func<int,string,int> oldMap,Func<int,string,int> stagedMap){
   var installed=AdditionalWeaponCatalog.Find(source);if(installed==null&&settings.Weapons==null)return;string hash=Bin.Hex(Bin.Hash(source));var json=ProjectJson.Create();if(settings.Weapons==null){settings.Weapons=json.Deserialize<AdditionalWeaponProject>(json.Serialize(installed.Project));settings.Weapons.SourceSha256=hash;}
   Bin.Require(settings.Weapons.SourceSha256==hash&&settings.Weapons.Entries!=null,"Weapon sound edits belong to another source ROM.");foreach(var entry in settings.Weapons.Entries)entry.Action.Sound=stagedMap(entry.Action.Sound,"Added weapon "+entry.Name+" firing");
   // Growing placeholder audio authorizes the mapped draft later. Do not write
   // new compiled sample IDs while only the smaller old catalog is installed.
   if(installed==null||newCount>oldCount)return;
   foreach(var entry in installed.Project.Entries)entry.Action.Sound=oldMap(entry.Action.Sound,"Compiled added weapon "+entry.Name+" firing");
   byte[] data=EngineStorage.Wrap(AdditionalWeaponModule.BuildCore(source,"",installed.Project,installed.Payload,installed.Types,new[]{(int)installed.Data[56],(int)installed.Data[57],Bin.U16(installed.Data,58)},target,installed.Version),AdditionalWeaponModule.Kind,31);Bin.Require(data.Length==installed.Data.Length,"Sound mapping changed the additional weapon allocation size.");Buffer.BlockCopy(data,0,target,installed.Address,data.Length);
  }
  internal static int RuntimeVersion(Rom rom,EngineSettings settings=null){settings=settings??rom.Project.Engine;var old=AdditionalWeaponCatalog.Find(rom.Bytes);return old!=null&&old.Version>=3||settings!=null&&settings.Messages!=null&&settings.Messages.Assignments.Keys.Any(k=>k.StartsWith("weapon:",StringComparison.Ordinal))?3:2;}
  internal static bool NeedsExport(Rom rom){
   var project=rom.Project.Engine==null?null:rom.Project.Engine.Weapons;if(project==null)return false;var old=AdditionalWeaponCatalog.Find(rom.Bytes);if(old==null)return project.Entries.Count>0;if(project.Entries.Count==0)return true;if(old.Version<3&&RuntimeVersion(rom)>=3)return true;
   if(rom.Project.Engine.Values!=null&&rom.Project.Engine.Values.Count>0||rom.Project.Engine.Projectiles!=null&&rom.Project.Engine.Projectiles.Entries.Count>0||rom.Project.Engine.Demo!=null&&(rom.Project.Engine.Demo.Enabled||rom.Project.Engine.Demo.Data!=null)||rom.Project.Graphics!=null&&rom.Project.Graphics.Count>0||rom.Project.CustomSprites!=null||rom.Project.Audio!=null&&rom.Project.Audio.Added!=null)return true;
   var actors=ActorModule.Find(rom.Bytes);if(rom.Project.ActorDraft!=null&&rom.Project.ActorDraft.Actors.Count!=(actors==null?0:actors.ActorCount))return true;
   return !AdditionalWeaponModule.Build(rom,project,old.Payload,old.Types,new[]{(int)old.Data[56],(int)old.Data[57],Bin.U16(old.Data,58)},null,old.Version).SequenceEqual(old.Data.Skip(16));
  }
  internal static void Prepare(Rom rom,byte[] target,System.Collections.Generic.List<Section> free){
   if(!NeedsExport(rom))return;var old=AdditionalWeaponCatalog.Find(target);if(old!=null){old.RemoveHooks(target);Array.Clear(target,old.Address,old.Data.Length);free.Add(new Section{Start=old.Address,Size=old.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==AdditionalWeaponModule.Kind);}var cycle=EngineStorage.Owned(target).SingleOrDefault(b=>b.Kind==EngineStorage.WeaponCycleKind&&b.Pointers.Length==2);if(cycle!=null){Buffer.BlockCopy(WeaponCycleOrderCode.Native,0,target,WeaponCycleOrderCode.Hook,WeaponCycleOrderCode.Native.Length);Buffer.BlockCopy(WeaponCycleOrderCode.CpuNative,0,target,WeaponCycleOrderCode.CpuHook,WeaponCycleOrderCode.CpuNative.Length);Array.Clear(target,cycle.InitialAddress,cycle.Data.Length);free.Add(new Section{Start=cycle.InitialAddress,Size=cycle.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==EngineStorage.WeaponCycleKind);}
  }
  // Called after engine, projectile and sprite staging. All changed allocations
  // are rebuilt from the source-bound draft; unchanged imports remain retained.
  internal static void Apply(Rom rom,byte[] target,System.Collections.Generic.List<Section> free){
   var project=rom.Project.Engine==null?null:rom.Project.Engine.Weapons;if(project==null)return;
   ValidateDraft(rom,rom.Project.Engine,rom.Project.CustomSprites,rom.Project.Audio);
   var old=AdditionalWeaponCatalog.Find(target);int[] startup=old==null?new[]{(int)target[0x1ffad8],(int)target[0x1ffad9],Bin.U16(target,0x1ffade)}:new[]{(int)old.Data[56],(int)old.Data[57],Bin.U16(old.Data,58)};
   // Retire the old hooks before allocating its replacement. Packing must not
   // interpret a partially rebuilt weapon graph as a valid retained catalog.
   if(old!=null){old.RemoveHooks(target);Array.Clear(target,old.Address,old.Data.Length);free.Add(new Section{Start=old.Address,Size=old.Data.Length});rom.EngineBlocks.RemoveAll(b=>b.Kind==AdditionalWeaponModule.Kind);}
   ActorDraftExport.Apply(rom,target,free,rom.WeaponPickups());
   if(project.Entries.Count==0){EngineStorage.AccountRetained(rom,target);return;}
   var objects=ActorModule.Find(target);Bin.Require(objects!=null&&objects.Pickups.Length==project.Entries.Count,"Additional weapon pickup definitions are missing.");
   var types=Enumerable.Range(8,2).Select(slot=>{int index=Array.FindIndex(objects.Pickups,p=>p.WeaponSlot==slot);return index<0?256:70+objects.ActorCount+index;}).ToArray();
   int size=16+AdditionalWeaponModule.Build(rom,project,0x1f0010,types,startup,target,RuntimeVersion(rom)).Length;
   if(!free.Any(s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Size>=size))Bin.Require(EngineBankReservation.TryPackWorld(rom,target,free,new[]{size},new[]{31}),"Additional weapons need "+size+" bytes in bank5F. "+rom.Budget.EnginePackingError);
   var span=free.Where(s=>s.Start>=0x1f0000&&s.Start+s.Size<=0x200000&&s.Size>=size).OrderBy(s=>s.Size).FirstOrDefault();Bin.Require(span!=null,"Additional weapon definitions cannot fit their native ROM bank.");int address=span.Start;span.Start+=size;span.Size-=size;
   byte[] data=EngineStorage.Wrap(AdditionalWeaponModule.Build(rom,project,address+16,types,startup,target,RuntimeVersion(rom)),AdditionalWeaponModule.Kind,31);Bin.Require(data.Length==size,"Additional weapon allocation changed during placement.");Buffer.BlockCopy(data,0,target,address,data.Length);var installed=AdditionalWeaponCatalog.ReadAllocation(target,data,address);installed.InstallHooks(target);rom.EngineBlocks.Add(installed.Blob(target));ValidateInstalled(target);EngineStorage.AccountRetained(rom,target);
  }
  internal static void ValidateInstalled(byte[] bytes){
   var catalog=AdditionalWeaponCatalog.Find(bytes);if(catalog==null)return;var objects=ActorModule.Find(bytes);Bin.Require(objects!=null&&objects.Pickups.Length==catalog.Project.Entries.Count,"Additional weapon pickups do not match the installed weapon catalog.");
   var sprites=SpriteCatalogHooks.FindDirectory(bytes);int spriteCount=sprites==null?232:sprites.Count;var sounds=AddedSoundCatalog.Find(bytes);int soundCount=sounds==null?107:107+sounds.Sounds.Length;
   foreach(var entry in catalog.Project.Entries){int index=Array.FindIndex(objects.Pickups,p=>p.Key==entry.Key&&p.WeaponSlot==entry.Slot);Bin.Require(index>=0&&catalog.Types[entry.Slot-8]==70+objects.ActorCount+index&&objects.Pickups[index].Definition[4]==entry.PickupSprite,"Additional weapon pickup identity, type or artwork differs.");Bin.Require(entry.PickupSprite<spriteCount&&entry.Action.Sound<soundCount,"Additional weapon references unavailable sprite or sound data.");}
  }

 }
}


