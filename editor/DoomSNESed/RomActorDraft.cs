using System;using System.Linq;using System.Collections.Generic;
namespace DoomSNESed {
 public sealed partial class Rom {
  string[] actorCatalog;
  internal AdditionalPickupDefinition[] WeaponPickups(EngineSettings engine=null){var values=engine??Project.Engine;if(values!=null&&values.Weapons!=null){Bin.Require(values.Weapons.Entries!=null,"Missing weapon pickup definitions.");return values.Weapons.Entries.OrderBy(e=>e.Slot).Select(e=>new AdditionalPickupDefinition{Name=e.Name,Key=e.Key,WeaponSlot=e.Slot,Definition=new byte[]{0x10,0,64,16,(byte)e.PickupSprite}}).ToArray();}return AdditionalActors==null||AdditionalActors.Pickups==null?new AdditionalPickupDefinition[0]:AdditionalActors.Pickups;}
  bool IsWeaponPickupType(int type,int actorCount,EngineSettings engine=null){return type>=70+actorCount&&type<70+actorCount+WeaponPickups(engine).Length;}
  bool PlaceableType(int type,int actorCount,EngineSettings engine=null){return PlaceableActor(type,actorCount)||IsWeaponPickupType(type,actorCount,engine);}
  public bool IsWeaponPickup(int type){return IsWeaponPickupType(type,DraftActorCount);}
  public string[] ObjectNames {get{var draft=Project.ActorDraft;if(draft==null)return sourceObjectNames;Bin.Require(draft.Actors!=null,"Missing actor draft list.");var pickups=WeaponPickups();int count=70+draft.Actors.Count+pickups.Length;Bin.Require(count<=256,"Additional actors and weapon pickups exceed the 256 object types.");var names=sourceObjectNames.Take(70).Concat(draft.Actors.Select((a,i)=>(70+i)+" / "+a.Name)).Concat(pickups.Select((p,i)=>(70+draft.Actors.Count+i)+" / "+p.Name+" (weapon pickup)")).ToArray();if(actorCatalog==null||!actorCatalog.SequenceEqual(names))actorCatalog=names;return actorCatalog;}}
  int DraftActorCount {get{return Project.ActorDraft==null?(AdditionalActors==null?0:AdditionalActors.Actors.Length):Project.ActorDraft.Actors.Count;}}
  static bool PlaceableActor(int type,int count){return type>=0&&(type<64||type>=70&&type<70+count);}
  bool AssetMapMatches(Map map){var baseline=Read(map.Slot);if(Project.ActorDraft!=null)Project.ActorDraft.ApplySourceMaps(Bytes,new[]{baseline},ProjectSoundCount(Project.Audio));return MapState(map)==MapState(baseline);}
  internal void PromoteEditedAssetMaps(){
   if(Project.RetailAssets&&!Project.Maps.All(AssetMapMatches)){
    Project.RetailAssets=false;Project.PackedLevelAssets=true;
   }
  }
  int ProjectSoundCount(AudioProject audio){if(audio==null||audio.Added==null)return ActorSoundContext.Declared(Bytes);audio.Added.ValidateSource(this);return 107+(audio.Added.ReferenceKeys==null?audio.Added.Slots.Count:audio.Added.ReferenceKeys.Count);}
  void ValidateActorDraft(ActorProjectDraft draft,IEnumerable<Map> maps,AudioProject audio=null,EngineSettings engine=null) {
   Bin.Require(draft!=null,"Missing actor editing snapshot.");draft.Validate(Bytes,ProjectSoundCount(audio??Project.Audio));Bin.Require(70+draft.Actors.Count+WeaponPickups(engine).Length<=256,"Additional actors and weapon pickups exceed the 256 object types.");
   foreach(var map in maps){Bin.Require(map!=null&&map.Things!=null,"Missing map object list.");foreach(var thing in map.Things){Bin.Require(thing!=null&&PlaceableType(thing.Type,draft.Actors.Count,engine),"Map references an actor absent from this project.");if(IsWeaponPickupType(thing.Type,draft.Actors.Count,engine))Bin.Require((thing.Flags&0x40)==0,"Weapon pickups must use fixed-object slots.");else if(thing.Type>=70)Bin.Require((thing.Flags&0x40)!=0,"Additional actors require the native movable-object flag.");}}
  }
  internal bool ActorDraftChanged() {
   var draft=Project.ActorDraft;if(draft==null)return false;ValidateActorDraft(draft,Project.Maps);
   var original=ActorProjectDraft.Import(Bytes);bool same=draft.Actors.Count==original.Actors.Count;
   if(same&&draft.Actors.Count>0)same=ActorModule.Build(Bytes,0x1f0000,draft.Definitions(),draft.SpriteCount,ProjectSoundCount(Project.Audio)).SequenceEqual(ActorModule.Build(Bytes,0x1f0000,original.Definitions()))&&draft.Actors.SelectMany(a=>a.Movement).SequenceEqual(original.Actors.SelectMany(a=>a.Movement));
   return !same;
  }
 }
}

